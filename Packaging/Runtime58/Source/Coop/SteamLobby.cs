using System;
using System.Globalization;
using Steamworks;

namespace EngineerDefense.Coop
{
    // Explicit entry points for a future caller. Call SteamAPI.RunCallbacks and Pump on the same thread.
    // The single-player game does not construct this class.
    public sealed class SteamLobby : IDisposable
    {
        const string SessionKey="ze-session-v2", HostKey="ze-initial-host";
        readonly ICoopWorld world;
        readonly CallResult<LobbyCreated_t> created;
        readonly CallResult<LobbyEnter_t> entered;
        CSteamID lobby;
        SteamPeer peer;
        bool pending, closed;
        public string Error {get;private set;}
        public CoopSession Session {get;private set;}
        public ulong Id {get{return lobby.m_SteamID;}}

        public SteamLobby(ICoopWorld world)
        {
            this.world=world??throw new ArgumentNullException("world");
            created=CallResult<LobbyCreated_t>.Create((result,failed)=>{
                pending=false;
                if(failed || result.m_eResult!=EResult.k_EResultOK) {Error="Steam lobby creation failed.";return;}
                lobby=new CSteamID(result.m_ulSteamIDLobby);
                ulong nonce;
                do {nonce=BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0);} while(nonce==0);
                if(!SteamMatchmaking.SetLobbyData(lobby,HostKey,SteamUser.GetSteamID().m_SteamID.ToString(CultureInfo.InvariantCulture))
                    || !SteamMatchmaking.SetLobbyData(lobby,SessionKey,nonce.ToString(CultureInfo.InvariantCulture))) Error="Steam lobby metadata unavailable.";
            });
            entered=CallResult<LobbyEnter_t>.Create((result,failed)=>{
                pending=false;
                if(failed || result.m_EChatRoomEnterResponse!=(uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess){Error="Steam lobby join failed.";return;}
                lobby=new CSteamID(result.m_ulSteamIDLobby);
            });
        }
        void Begin()
        {
            if(closed || pending || Id!=0)throw new InvalidOperationException("Lobby is already active.");
            Error=null;pending=true;
        }
        public void Create()
        {
            Begin();created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePrivate,2));
        }
        public void Join(ulong lobbyId)
        {
            if(lobbyId==0)throw new ArgumentException("Invalid lobby.");
            Begin();entered.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobbyId)));
        }
        public void Pump(double monotonicSeconds)
        {
            if(closed || Error!=null || Id==0)return;
            if(Session==null)
            {
                if(SteamMatchmaking.GetNumLobbyMembers(lobby)!=2)return;
                if(SteamMatchmaking.GetLobbyMemberLimit(lobby)!=2){Error="Expected a two-seat lobby.";return;}
                ulong host,nonce;
                if(!UInt64.TryParse(SteamMatchmaking.GetLobbyData(lobby,HostKey),out host)
                    || !UInt64.TryParse(SteamMatchmaking.GetLobbyData(lobby,SessionKey),out nonce) || nonce==0)return;
                ulong local=SteamUser.GetSteamID().m_SteamID;
                ulong other=SteamMatchmaking.GetLobbyMemberByIndex(lobby,0).m_SteamID;
                if(other==local)other=SteamMatchmaking.GetLobbyMemberByIndex(lobby,1).m_SteamID;
                if(other==0 || (host!=local && host!=other) || SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID!=host)return;
                peer=new SteamPeer(Id,other);Session=new CoopSession(peer,world,host,nonce);
            }
            Session.Tick(monotonicSeconds);
        }
        public void Dispose()
        {
            if(closed)return;closed=true;
            if(peer!=null)peer.Dispose();
            if(Id!=0)SteamMatchmaking.LeaveLobby(lobby);
            created.Dispose();entered.Dispose();
            world.SetAuthority(false);
        }
    }
}
