using System;
using System.IO;
using System.Collections.Generic;

namespace EngineerDefense.Coop
{
    public enum PlayerVerb : byte { Move, Use, Build, Remove, Transfer, Fire, Repair, SystemAction }
    public struct PlayerCommand
    {
        public PlayerVerb Verb;
        public string ActionKey;
        public byte[] Payload;
        public long Target;
        public int Item, Amount;
        public float X, Y, Z, Yaw;
    }

    // Capture and install must describe the same simulation tick. Only the authority advances gameplay.
    public interface ICoopWorld
    {
        WorldCheckpoint Capture();
        void Install(WorldCheckpoint state);
        void SetAuthority(bool authoritative);
        // Validate ownership, inventory, costs and placement on the host before committing a command.
        void ApplyCommand(ulong player, PlayerCommand command);
    }

    public sealed class CoopSession
    {
        public const int PacketLimit = 32 * 1024;
        const int ChunkBytes = PacketLimit - 80;
        const int Magic = 0x3143455A;
        const byte Version = 2, Snapshot = 1, Receipt = 2, Input = 3;
        readonly IPeerLink link;
        readonly ICoopWorld world;
        readonly List<KeyValuePair<long,PlayerCommand>> unconfirmed = new List<KeyValuePair<long,PlayerCommand>>();
        readonly ulong initialOwner, sessionId;
        bool authority, leaving, transferred, promoted;
        long sent, committed, acknowledged, inputSeq, lastInput, pendingNumber, incomingNumber, incomingInput;
        byte[] outbound, incoming, committedImage;
        int outOffset, inOffset;
        double nextCapture, retryAt;
        bool pendingFinal;

        public int LastSnapshotBytes {get;private set;}
        public int LastTransferBytes {get;private set;}
        public bool IsAuthority { get { return authority; } }
        public bool HasCheckpoint { get { return committed > 0; } }
        public bool ReadyToLeave { get { return transferred && link.Owner == link.Remote; } }

        // Use a fresh nonzero nonce in lobby metadata for each new session.
        public CoopSession(IPeerLink link, ICoopWorld world, ulong initialHost, ulong nonce)
        {
            if (link == null || world == null || nonce == 0 || (initialHost != link.Local && initialHost != link.Remote))
                throw new ArgumentException("Invalid session.");
            this.link=link; this.world=world; initialOwner=initialHost; sessionId=nonce;
            authority = link.Owner == link.Local && initialHost == link.Local;
            world.SetAuthority(authority);
        }

        public void Tick(double now)
        {
            UpdateRole();
            link.Receive(Receive);
            UpdateRole();
            if ((!authority && !leaving) || transferred || link.Owner != link.Local || !link.PeerPresent) return;
            if (outbound == null && (leaving || now >= nextCapture))
            {
                int rawBytes;
                outbound=CheckpointPacket.Pack(world.Capture(),out rawBytes);capturedInput=lastInput;
                LastSnapshotBytes=rawBytes;LastTransferBytes=outbound.Length;
                pendingNumber=++sent; pendingFinal=leaving;
                outOffset=0; nextCapture=now+.25;
            }
            if (outbound == null) return;
            if (acknowledged == pendingNumber)
            {
                if (pendingFinal && !link.TransferOwnership()) return;
                if (pendingFinal) transferred=true;
                outbound=null;
                return;
            }
            if (outOffset == outbound.Length)
            {
                if (now < retryAt) return;
                outOffset=0;
            }
            // Limit queue growth and time spent in a single frame.
            for (int i=0; i<8 && outOffset<outbound.Length; i++)
            {
                int size=Math.Min(ChunkBytes,outbound.Length-outOffset);
                int offset=outOffset;
                if (!Send(Snapshot,w => {
                    w.Write(pendingNumber); w.Write(capturedInput); w.Write(outbound.Length); w.Write(offset);
                    w.Write(outbound,offset,size);
                })) break;
                outOffset+=size;
            }
            if (outOffset==outbound.Length) retryAt=now+2;
        }

        long capturedInput;
        void UpdateRole()
        {
            bool owns = link.Owner == link.Local;
            bool takingOver=owns && initialOwner!=link.Local && HasCheckpoint && !promoted;
            if(takingOver)
            {
                // Client-side visual interpolation or a local physics step may have moved objects after receipt.
                world.Install(CheckpointPacket.Unpack(committedImage));
                promoted=true;
            }
            bool active=owns && !leaving && (initialOwner==link.Local || promoted);
            if (active != authority) { authority=active; world.SetAuthority(active); }
            if(takingOver)
                { foreach(var input in unconfirmed) world.ApplyCommand(link.Local,input.Value); unconfirmed.Clear(); }
        }

        public bool BeginHandoff()
        {
            if (!authority || !link.PeerPresent || link.Owner != link.Local) return false;
            authority=false; leaving=true;
            world.SetAuthority(false);
            // Discard an in-flight periodic snapshot. The frozen world supplies a new final checkpoint.
            outbound=null;
            return true;
        }

        public bool Submit(PlayerCommand input)
        {
            if (unconfirmed.Count>=512 || authority || leaving || !HasCheckpoint || link.Owner!=link.Remote || !link.PeerPresent || !Valid(input)) return false;
            long seq=inputSeq+1;
            bool sentOk=Send(Input,w => {
                w.Write(seq); w.Write((byte)input.Verb); w.Write(input.Target); w.Write(input.Item); w.Write(input.Amount);
                w.Write(input.X); w.Write(input.Y); w.Write(input.Z); w.Write(input.Yaw);
                if(input.Verb==PlayerVerb.SystemAction)
                {
                    byte[] key=System.Text.Encoding.ASCII.GetBytes(input.ActionKey);
                    w.Write((byte)key.Length);w.Write(key);w.Write(input.Payload.Length);w.Write(input.Payload);
                }
            });
            if (sentOk)
            {
                inputSeq=seq;
                if(input.Payload!=null)input.Payload=(byte[])input.Payload.Clone();
                unconfirmed.Add(new KeyValuePair<long,PlayerCommand>(seq,input));
            }
            return sentOk;
        }

        static bool Valid(PlayerCommand c)
        {
            if(c.Verb==PlayerVerb.SystemAction && (!WorldSystems.ValidKey(c.ActionKey) || c.Payload==null || c.Payload.Length>PacketLimit-256)) return false;
            return (byte)c.Verb <= (byte)PlayerVerb.SystemAction && Finite(c.X) && Finite(c.Y) && Finite(c.Z) && Finite(c.Yaw);
        }
        static bool Finite(float f) { return !float.IsNaN(f) && !float.IsInfinity(f); }

        bool Send(byte kind, Action<BinaryWriter> put)
        {
            using (var s=new MemoryStream()) using (var w=new BinaryWriter(s))
            {
                w.Write(Magic); w.Write(Version); w.Write(link.Lobby); w.Write(sessionId); w.Write(kind); put(w);
                return link.Send(s.ToArray());
            }
        }

        void Receive(ulong sender, byte[] packet)
        {
            if (sender!=link.Remote || !link.PeerPresent || packet==null || packet.Length>PacketLimit) return;
            using (var s=new MemoryStream(packet)) using (var r=new BinaryReader(s))
            {
                try
                {
                    if (r.ReadInt32()!=Magic || r.ReadByte()!=Version || r.ReadUInt64()!=link.Lobby || r.ReadUInt64()!=sessionId) return;
                    byte kind=r.ReadByte();
                    long seq=r.ReadInt64();
                    if (seq<=0) return;
                    if (kind==Snapshot && link.Owner==sender && !leaving)
                    {
                        long applied=r.ReadInt64();
                        int total=r.ReadInt32(), offset=r.ReadInt32(), size=(int)(s.Length-s.Position);
                        if (applied<0 || total<=0 || total>CheckpointPacket.MaxBytes || offset<0 || size<=0 || size>ChunkBytes || offset>total-size) return;
                        if (seq<=committed)
                        {
                            if (seq==committed && offset+size==total) Send(Receipt,w=>w.Write(seq));
                            return;
                        }
                        if (offset==0 && seq>=incomingNumber)
                        {
                            incoming=new byte[total]; incomingNumber=seq; incomingInput=applied; inOffset=0;
                        }
                        if (incoming==null || seq!=incomingNumber || total!=incoming.Length || offset!=inOffset || applied!=incomingInput) return;
                        r.BaseStream.Read(incoming,offset,size); inOffset+=size;
                        if (inOffset!=total) return;
                        byte[] complete=incoming; incoming=null;
                        WorldCheckpoint state=CheckpointPacket.Unpack(complete);
                        world.Install(state); committed=seq; committedImage=complete;
                        unconfirmed.RemoveAll(input=>input.Key<=applied);
                        Send(Receipt,w=>w.Write(seq));
                    }
                    else if (kind==Receipt && link.Owner==link.Local && seq==pendingNumber && s.Position==s.Length) acknowledged=seq;
                    else if (kind==Input && authority && link.Owner==link.Local && seq==lastInput+1)
                    {
                        var c=new PlayerCommand { Verb=(PlayerVerb)r.ReadByte(),Target=r.ReadInt64(),Item=r.ReadInt32(),Amount=r.ReadInt32(),
                            X=r.ReadSingle(),Y=r.ReadSingle(),Z=r.ReadSingle(),Yaw=r.ReadSingle() };
                        if(c.Verb==PlayerVerb.SystemAction)
                        {
                            int length=r.ReadByte();
                            if(length<1 || length>128) return;
                            c.ActionKey=System.Text.Encoding.ASCII.GetString(r.ReadBytes(length));
                            int bytes=r.ReadInt32();
                            if(bytes<0 || bytes!=s.Length-s.Position || bytes>PacketLimit-256) return;
                            c.Payload=r.ReadBytes(bytes);
                        }
                        if (s.Position!=s.Length || !Valid(c)) return;
                        world.ApplyCommand(sender,c); lastInput=seq;
                    }
                }
                catch (EndOfStreamException) { }
                catch (InvalidDataException) { }
            }
        }
    }
}
