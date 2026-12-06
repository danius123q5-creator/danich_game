using System;
using System.Collections.Generic;
using EngineerDefense.Coop;

class CoopCheck
{
    class Lobby { public ulong Owner=11; public bool Connected=true; }
    class Link : IPeerLink
    {
        public Lobby Room; public Link Other; public ulong Local {get;set;}
        public ulong Remote {get{return Other.Local;}} public ulong Lobby {get{return 999;}}
        public ulong Owner {get{return Room.Owner;}} public bool PeerPresent {get{return Room.Connected;}}
        public readonly Queue<KeyValuePair<ulong,byte[]>> Q=new Queue<KeyValuePair<ulong,byte[]>>();
        public bool TransferOwnership(){ if(Owner!=Local || !PeerPresent)return false;Room.Owner=Remote;return true;}
        public bool Send(byte[] p){ if(!PeerPresent)return false;Other.Q.Enqueue(new KeyValuePair<ulong,byte[]>(Local,p));return true;}
        public void Receive(Action<ulong,byte[]> f){while(Q.Count>0){var p=Q.Dequeue();f(p.Key,p.Value);}}
    }
    class World : ICoopWorld
    {
        public WorldCheckpoint State=new WorldCheckpoint(); public int Applied,Installed; public bool Authority;
        public WorldCheckpoint Capture(){return State;}
        public void Install(WorldCheckpoint s){State=s;Installed++;}
        public void SetAuthority(bool active){Authority=active;}
        public void ApplyCommand(ulong sender,PlayerCommand cmd){if(sender!=22)throw new Exception(); Applied++;State.PlayerRows[0].Petrol-=cmd.Amount;}
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
    static void Run(bool abrupt)
    {
        var room=new Lobby(); var h=new Link{Local=11,Room=room}; var c=new Link{Local=22,Room=room}; h.Other=c;c.Other=h;
        var a=new World(); var b=new World(); var s=a.State; s.Tick=42;s.Wave=15;s.RandomState=377;s.NextEntityId=9999;
        s.BuildingRows=new[]{new BuildingState{Id=40,Kind=59,LinkA=15}};
        s.ResourceRows=new[]{new ResourceState{Id=2,To=40,Amount=60,Progress=.5f}};
        s.ZombieRows=new[]{new ZombieState{Id=3,Y=9,Health=115,Action=4}};
        s.MachineRows=new[]{new MachineState{Id=40,Fuel=100,Progress=.6f}};
        s.GridRows=new[]{new GridState{Id=40,Watts=7,MaxWatts=25,CableLoss=2}};
        s.PlayerRows=new[]{new PlayerState{SteamId=22,Petrol=50,Vx=2}};
        s.DamageRows=new[]{new DamageState{Id=1,Destroyed=true}};byte[] terrain=new byte[350000];new Random(12345).NextBytes(terrain);terrain[349999]=57;
        s.Systems.Add("terrain.deformation",new SystemState(7,terrain));
        var host=new CoopSession(h,a,11,123); var client=new CoopSession(c,b,11,123);
        host.Tick(0);client.Tick(0);Check(!client.HasCheckpoint,"partial snapshot stays invisible");
        host.Tick(.01);client.Tick(.01);host.Tick(.02);
        var x=b.State;
        Check(client.HasCheckpoint && a.Authority && !b.Authority && x.Tick==42 && x.Wave==15 && x.RandomState==377
            && x.NextEntityId==9999 && x.Systems["terrain.deformation"].Bytes[349999]==57 && x.BuildingRows[0].LinkA==15
            && x.ResourceRows[0].Amount==60 && x.ZombieRows[0].Action==4 && x.MachineRows[0].Fuel==100
            && x.GridRows[0].CableLoss==2 && x.PlayerRows[0].Vx==2 && x.DamageRows[0].Destroyed,"all seven systems replicate");
        Check(client.Submit(new PlayerCommand{Verb=PlayerVerb.Transfer,Amount=5}),"client submits input");
        var legitimate=h.Q.Dequeue();h.Q.Enqueue(new KeyValuePair<ulong,byte[]>(333,legitimate.Value));
        var stale=(byte[])legitimate.Value.Clone();stale[13]^=1;h.Q.Enqueue(new KeyValuePair<ulong,byte[]>(22,stale));
        host.Tick(.03);Check(a.Applied==0,"foreign sender and stale session ignored");
        h.Q.Enqueue(legitimate);h.Q.Enqueue(legitimate);host.Tick(.04);Check(a.Applied==1,"host applies an input once");
        s.BuildingRows=new BuildingState[0];s.Tick=55;
        if(abrupt)
        {
            host.Tick(.35);client.Tick(.35);host.Tick(.36);client.Tick(.36);
            s.Tick=88;host.Tick(.37);host.Tick(.7);client.Tick(.7);
            Check(client.Submit(new PlayerCommand{Verb=PlayerVerb.Transfer,Amount=3}),"client queues input just before disconnect");
            room.Connected=false;room.Owner=0;client.Tick(.71);Check(!client.IsAuthority,"partition cannot elect a host");
            room.Owner=22;client.Tick(.72);
        }
        else
        {
            Check(host.BeginHandoff() && !a.Authority,"quiesce old host");
            host.Tick(.05);client.Tick(.05);Check(room.Owner==11,"wait for final complete checkpoint");
            host.Tick(.06);client.Tick(.06);host.Tick(.07);client.Tick(.07);
            Check(host.ReadyToLeave,"final checkpoint acknowledged before transfer");
        }
        Check(b.Authority && b.State.Tick==55 && b.State.PlayerRows[0].Petrol==(abrupt?42:45) && b.State.BuildingRows.Length==0,
            abrupt?"successor resumes last complete tick after abrupt exit":"successor resumes final tick after graceful exit");
    }
    static void ArbitrarySystems()
    {
        var room=new Lobby();var h=new Link{Local=11,Room=room};var c=new Link{Local=22,Room=room};h.Other=c;c.Other=h;
        int customActions=0;
        var a=new SharedSimulation(new WorldCheckpoint(),(id,cmd)=>{if(cmd.ActionKey=="mod.deploy" && cmd.Payload[0]==7)customActions++;},v=>{});
        var b=new SharedSimulation(new WorldCheckpoint(),(id,cmd)=>{},v=>{});
        string[] dynamicKinds={"map.terrain","sky.clock","wave.spawn-queue","rocket.in-flight","event.pending","mission.script","mod.new-entity.v9"};
        foreach(string kind in dynamicKinds)a.Records.Put(kind,123,8,new byte[]{4,9,7});
        var host=new CoopSession(h,a,11,98);var client=new CoopSession(c,b,11,98);
        host.Tick(0);client.Tick(0);host.Tick(.01);
        SystemState state;
        Check(client.Submit(new PlayerCommand{Verb=PlayerVerb.SystemAction,ActionKey="mod.deploy",Payload=new byte[]{7}}),"dynamic gameplay action accepted");
        host.Tick(.015);Check(customActions==1,"custom action executed by host");
        foreach(string kind in dynamicKinds)Check(b.Records.TryRead(kind,123,out state) && state.Schema==8 && state.Bytes[1]==9,kind);
        a.Records.Remove("event.pending",123);
        a.Records.Put("mod.after-connect",777,2,new byte[]{17,21});
        host.BeginHandoff();host.Tick(.02);client.Tick(.02);host.Tick(.03);client.Tick(.03);
        Check(b.Authoritative && !b.Records.TryRead("event.pending",123,out state) && b.Records.TryRead("mod.after-connect",777,out state) && state.Bytes[1]==21,"new record type, consumed event and world survive handoff");
        var bad=new WorldCheckpoint();bad.Systems.Add("unsupported.module",new SystemState(1,new byte[0]));
        bool refused=false;try{b.Install(bad);}catch(System.IO.InvalidDataException){refused=true;}
        Check(refused && b.Records.TryRead("mod.after-connect",777,out state),"incompatible restore preserves committed world");
    }
    static void DamagedFrame()
    {
        var room=new Lobby();var h=new Link{Local=11,Room=room};var c=new Link{Local=22,Room=room};h.Other=c;c.Other=h;
        var a=new World();var b=new World();a.State.Systems.Add("map.bytes",new SystemState(1,new byte[24000]));
        var host=new CoopSession(h,a,11,42);var client=new CoopSession(c,b,11,42);
        host.Tick(0);Check(host.LastTransferBytes<host.LastSnapshotBytes/2,"repetitive complete frame is compressed");
        var original=c.Q.Dequeue();byte[] broken=(byte[])original.Value.Clone();
        // First byte of the frame checksum, after packet header, sequence, input cursor, length and chunk offset.
        broken[51]^=1;c.Q.Enqueue(new KeyValuePair<ulong,byte[]>(h.Local,broken));client.Tick(0);
        Check(!client.HasCheckpoint && b.Installed==0,"damaged frame cannot replace a committed world");
        c.Q.Enqueue(original);client.Tick(.1);Check(client.HasCheckpoint && b.Installed==1,"valid replacement frame installs");
    }
    public static void Main(){DamagedFrame();Run(false);Run(true);ArbitrarySystems();}
}
