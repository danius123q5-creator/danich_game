using System;
using System.Runtime.InteropServices;
using Steamworks;

namespace EngineerDefense.Coop
{
    public interface IPeerLink
    {
        ulong Local { get; }
        ulong Remote { get; }
        ulong Lobby { get; }
        ulong Owner { get; }
        bool PeerPresent { get; }
        bool TransferOwnership();
        bool Send(byte[] packet);
        void Receive(Action<ulong, byte[]> reader);
    }

    // Construct on the Steam callback thread after both players enter the same two-seat lobby.
    // The caller owns SteamAPI initialization, callbacks and lobby lifetime.
    public sealed class SteamPeer : IPeerLink, IDisposable
    {
        const int Channel = 27431;
        readonly CSteamID lobby, other;
        readonly Callback<SteamNetworkingMessagesSessionRequest_t> requests;
        readonly IntPtr[] inbox = new IntPtr[32];
        bool closed;

        public ulong Local { get; private set; }
        public ulong Remote { get { return other.m_SteamID; } }
        public ulong Lobby { get { return lobby.m_SteamID; } }
        public ulong Owner { get { return SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID; } }
        public bool PeerPresent
        {
            get
            {
                if (closed || SteamMatchmaking.GetNumLobbyMembers(lobby) != 2) return false;
                ulong a = SteamMatchmaking.GetLobbyMemberByIndex(lobby, 0).m_SteamID;
                ulong b = SteamMatchmaking.GetLobbyMemberByIndex(lobby, 1).m_SteamID;
                return (a == Local && b == Remote) || (a == Remote && b == Local);
            }
        }

        public SteamPeer(ulong lobbyId, ulong peerId)
        {
            lobby = new CSteamID(lobbyId);
            other = new CSteamID(peerId);
            Local = SteamUser.GetSteamID().m_SteamID;
            if (Local == 0 || Local == Remote || Remote == 0 || SteamMatchmaking.GetLobbyMemberLimit(lobby) != 2 || !PeerPresent)
                throw new InvalidOperationException("Expected a two-player Steam lobby.");
            requests = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(request =>
            {
                if (request.m_identityRemote.GetSteamID64() == Remote && PeerPresent)
                    SteamNetworkingMessages.AcceptSessionWithUser(ref request.m_identityRemote);
            });
        }

        public bool TransferOwnership()
        {
            return PeerPresent && Owner == Local && SteamMatchmaking.SetLobbyOwner(lobby, other);
        }

        public bool Send(byte[] packet)
        {
            if (!PeerPresent || packet.Length > CoopSession.PacketLimit) return false;
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(Remote);
            var buffer = GCHandle.Alloc(packet, GCHandleType.Pinned);
            try
            {
                return SteamNetworkingMessages.SendMessageToUser(ref identity, buffer.AddrOfPinnedObject(), (uint)packet.Length,
                    Constants.k_nSteamNetworkingSend_Reliable, Channel) == EResult.k_EResultOK;
            }
            finally { buffer.Free(); }
        }

        public void Receive(Action<ulong, byte[]> reader)
        {
            if (closed) throw new ObjectDisposedException("SteamPeer");
            int count = SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel, inbox, inbox.Length);
            try
            {
                for (int i=0; i<count; i++)
                {
                    var msg = SteamNetworkingMessage_t.FromIntPtr(inbox[i]);
                    ulong from = msg.m_identityPeer.GetSteamID64();
                    if (from != Remote || !PeerPresent || msg.m_cbSize <= 0 || msg.m_cbSize > CoopSession.PacketLimit) continue;
                    byte[] bytes = new byte[msg.m_cbSize];
                    Marshal.Copy(msg.m_pData, bytes, 0, bytes.Length);
                    reader(from, bytes);
                }
            }
            finally { for (int i=0; i<count; i++) SteamNetworkingMessage_t.Release(inbox[i]); }
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            requests.Dispose();
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(Remote);
            SteamNetworkingMessages.CloseSessionWithUser(ref identity);
        }
    }
}
