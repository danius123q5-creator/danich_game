using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Globalization;
using EngineerDefense.Coop;
using UnityEngine;

// Integration fixture only. Each participant runs in a separate Unity player and isolated save profile.
internal static class CoopSceneCheck
{
    sealed class Link : IPeerLink
    {
        readonly string path;
        int read,write;
        public ulong Local {get;private set;}
        public ulong Remote {get{return Local==11?22UL:11UL;}}
        public ulong Lobby {get{return 2701;}}
        public ulong Owner {get{return File.Exists(Path.Combine(path,"transferred"))?22UL:11UL;}}
        public bool PeerPresent {get{return true;}}
        internal Link(string folder,bool host){path=folder;Local=host?11UL:22UL;}
        public bool TransferOwnership(){if(Local!=Owner)return false;File.WriteAllText(Path.Combine(path,"transferred"),"22");return true;}
        string Packet(ulong from,int seq){return Path.Combine(path,from+"-"+seq.ToString("D7",CultureInfo.InvariantCulture)+".bin");}
        public bool Send(byte[] packet)
        {
            string file=Packet(Local,++write);File.WriteAllBytes(file+".part",packet);File.Move(file+".part",file);return true;
        }
        public void Receive(Action<ulong,byte[]> apply)
        {
            for(int i=0;i<64;i++)
            {
                string file=Packet(Remote,read+1);if(!File.Exists(file))return;
                byte[] bytes=File.ReadAllBytes(file);read++;apply(Remote,bytes);File.Delete(file);
            }
        }
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message);Debug.Log("COOP-SCENE PASS "+message);}
    static Buildable Place(int type,Vector3 point)
    {
        var b=Buildable.Create(type,point,Quaternion.identity,PlayerController.Me).GetComponent<Buildable>();
        b.LoadState(1,b.MaxHealth,0);b.RebuildVisual();return b;
    }
    // Optional source photographs for the cooperation loading screen, rendered from the checkpoint test.
    static void Photograph(string name, Buildable building, Vector3 offset)
    {
        string folder=OnlineProtocol.Argument("-coop-art");
        if(string.IsNullOrEmpty(folder))return;
        var go=new GameObject("Cooperative construction photo");
        var cam=go.AddComponent<Camera>();
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var previous=RenderTexture.active;
        Texture2D photo=null;
        try {
            cam.CopyFrom(Camera.main);cam.enabled=false;cam.targetTexture=rt;cam.rect=new Rect(0,0,1,1);
            cam.fieldOfView=49;cam.aspect=16f/9f;
            Vector3 center=building.transform.position+Vector3.up*1.6f;
            cam.transform.position=center+offset;cam.transform.LookAt(center);cam.Render();
            RenderTexture.active=rt;photo=new Texture2D(1280,720,TextureFormat.RGB24,false);
            photo.ReadPixels(new Rect(0,0,1280,720),0,0);photo.Apply();
            Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,name+".jpg"),photo.EncodeToJPG(95));
        } finally {
            cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
            if(photo)UnityEngine.Object.Destroy(photo);UnityEngine.Object.Destroy(go);
        }
    }
    internal static IEnumerator Run(Action<bool> start,string folder)
    {
        bool host=OnlineProtocol.Argument("-coop-check-role")=="host";
        bool loaded=SaveSystem.ApplySlotToPrefs(0);
        start(loaded);yield return null;
        // Both scenes are frozen while this fixture pumps packets across render frames.
        Time.timeScale=0;
        DefensePlayers roster=null;
        var sim=new DefenseSessionWorld(host?11UL:22UL,PlayerController.Me,(sender,cmd)=>{
            if(cmd.Verb!=PlayerVerb.Transfer || cmd.Amount!=4)throw new Exception("unexpected fixture input");
            var a=roster.ReadActor(sender);if(a==null || a.petrol<cmd.Amount)throw new Exception("invalid owner");
            a.petrol-=cmd.Amount;roster.StoreActor(a);
        },active=>{});
        roster=sim.Players;

        if(host)
        {
            var joining=PlayerController.Me.CaptureNetwork(22);
            joining.petrol=31;joining.metal=109;roster.StoreActor(joining);
        }
        bool crash=OnlineProtocol.Argument("-coop-check-exit")=="abrupt";
        string metadata=Path.Combine(folder,"fixture.txt");
        int seedCount=0;
        if(host)
        {
            seedCount=Buildable.All.Count;
            Vector3 tankSite=new Vector3(118,25,119);
            if(OnlineProtocol.Argument("-coop-art")!=null) {
                var existing=Buildable.All.FirstOrDefault(b=>b && b.Type==47);
                tankSite=(existing ? existing.transform.position : PlayerController.Me.transform.position)+new Vector3(5,0,4);
                tankSite.y=GameBootstrap.Hill(tankSite.x,tankSite.z);
            }
            var tank=Place(Petroleum.Tank,tankSite);tank.PetrolStock=173.5f;tank.Health=321;
            Photograph("host-tank",tank,new Vector3(-10,6,-14));
            var ore=OreMine.All.First();ore.RestoreState(true,123);
            var extra=Place(3,new Vector3(126,25,119));
            var cable=(ZipLine)Place(48,new Vector3(130,25,119));cable.SetSpan(new Vector3(130,31,119),new Vector3(150,31,119));
            cable.LoadConnection("130:31:119:130:31:139");
            var z=Zombie.Create(new Vector3(112,25,123),Zombie.Kind.Brute);z.BirdDropped=true;z.Freeze(19);z.TakeDamage(9);
            Bird.SpawnOver(PlayerController.Me);
            SamMissile.Launch(new Vector3(114,26,119),Bird.All.Last());
            Bomber.SpawnEnemy(new Vector3(95,20,111));
            var falling=new GameObject("test falling payload").AddComponent<FallingBomb>();
            falling.Init(new Vector3(90,80,111),new Vector3(92,20,111),4,new AirstrikeDamage{radius=4,damage=7}.Apply);
            Grenade.Launch(new Vector3(90,35,100),new Vector3(116,25,100),true,true);
            FpvDrone.Launch(new Vector3(97,29,100),z,4,95);
            PlayerGrenade.Throw(new Vector3(91,30,100),Vector3.forward);
            SupplyCrate.Drop(new Vector3(99,43,100),PlayerController.Me);
            GameBootstrap.Dig(new Vector3(3,0,3),12,2);
            File.WriteAllBytes(Path.Combine(folder,"terrain.bin"),new GameBootstrap.TerrainState().Capture());
            PlayerController.Me.Petrol=81;PlayerController.Me.Metal=472;
            File.WriteAllText(metadata,string.Join(",",new[]{tank.NetId,extra.NetId,cable.NetId,z.NetId,seedCount,GameManager.Instance.WaveNumber}));
        }
        else
        {
            foreach(var b in Buildable.All.ToArray())if(b)DefenseSceneState.Remove(b);
            foreach(var z in Zombie.All.ToArray())if(z)DefenseSceneState.Remove(z);
            PlayerController.Me.Petrol=3;
        }
        Link link=new Link(folder,host);var session=new CoopSession(link,sim,11,991);
        double startTime=Time.realtimeSinceStartupAsDouble;
        bool first=false,final=false;
        string received=Path.Combine(folder,"first-received");
        while(Time.realtimeSinceStartupAsDouble-startTime<100)
        {
            session.Tick(Time.realtimeSinceStartupAsDouble);
            if(host && !final && File.Exists(received) && roster.ReadActor(22).petrol==27)
            {
                var ids=File.ReadAllText(metadata).Split(',').Select(int.Parse).ToArray();
                DefenseSceneState.Remove(Buildable.All.First(b=>b.NetId==ids[1]));
                Buildable.All.First(b=>b.NetId==ids[0]).PetrolStock=211.25f;PlayerController.Me.Petrol=92;
                Debug.Log("COOP-SCENE SNAPSHOT raw="+session.LastSnapshotBytes+" wire="+session.LastTransferBytes);
                if(!crash)Require(session.BeginHandoff(),"host freezes final tick");
                final=true;
            }
            if(host && session.ReadyToLeave)
            {Debug.Log("COOP-SCENE HOST COMPLETE");yield break;}
            if(!host && session.HasCheckpoint)
            {
                var ids=File.ReadAllText(metadata).Split(',').Select(int.Parse).ToArray();
                var tank=Buildable.All.Single(b=>b.NetId==ids[0]);
                if(!first)
                {
                    Require(Buildable.All.Count>=ids[4],"saved base rebuilt in empty receiver scene: "+ids[4]);
                    Require(tank.Health==321 && tank.PetrolStock==173.5f,"building health and fractional fuel");
                    Require(GameManager.Instance.WaveNumber==ids[5] && OreMine.All.Any(m=>m.Captured && Mathf.Abs(m.Ore-123)<.01f),"wave and producing site");
                    Require(new GameBootstrap.TerrainState().Capture().SequenceEqual(File.ReadAllBytes(Path.Combine(folder,"terrain.bin"))),"terrain heights restored on a different process");
                    var z=Zombie.All.Single(x=>x.NetId==ids[3]);Require(z.BirdDropped && z.IsFrozenForArmor && z.kind==Zombie.Kind.Brute,"existing zombie resumes afflictions and origin");
                    var line=(ZipLine)Buildable.All.Single(x=>x.NetId==ids[2]);Require(line.Linked && line.GetComponentsInChildren<ExtraSpan>().Length==1,"pole and branch restored");
                    Require(Bird.All.Count>0 && Grenade.All.Count>0 && UnityEngine.Object.FindFirstObjectByType<FpvDrone>() && DroneTargets.IsClaimed(z),"airborne bird, grenade and drone tracking the same zombie");
                    Require(Bomber.All.Count>0 && UnityEngine.Object.FindFirstObjectByType<SamMissile>() && UnityEngine.Object.FindFirstObjectByType<FallingBomb>(),"bomber, active air defense and pending impact");
                    var pg=UnityEngine.Object.FindFirstObjectByType<PlayerGrenade>();
                    Require(pg && pg.GetComponent<Rigidbody>().linearVelocity.z>16 && UnityEngine.Object.FindFirstObjectByType<SupplyCrate>(),"rigidbody velocity and supply drop continue");
                    Require(PlayerController.Me.Petrol==31 && PlayerController.Me.Metal==109,"guest receives only their own inventory");
                    var original=roster.ReadActor(11);
                    Require(original.petrol==81 && original.metal==472,"original host inventory stays separate");
                    Require(session.Submit(new PlayerCommand{Verb=PlayerVerb.Transfer,Amount=4}),"guest input sent to authority");
                    first=true;File.WriteAllText(received,"ok");
                }
                if(crash && !session.IsAuthority && tank.PetrolStock==211.25f && !File.Exists(Path.Combine(folder,"crash-ready")))
                {
                    // Mimic a local display frame after receipt, before Steam confirms the successor.
                    tank.PetrolStock=0;PlayerController.Me.Petrol=3;
                    File.WriteAllText(Path.Combine(folder,"crash-ready"),"ok");
                }
                if(session.IsAuthority)
                {
                    Require(tank.PetrolStock==211.25f && !Buildable.All.Any(b=>b.NetId==ids[1]) && PlayerController.Me.Petrol==27 && roster.ReadActor(11).petrol==92,"successor keeps last applied creation, deletion and stock");
                    Vector3 wallSite=new Vector3(134,25,138);
                    if(OnlineProtocol.Argument("-coop-art")!=null) {
                        wallSite=tank.transform.position+new Vector3(4,0,4);
                        wallSite.y=GameBootstrap.Hill(wallSite.x,wallSite.z);
                        tank.RebuildVisual();
                    }
                    var b=Place(3,wallSite);Require(b.NetId>ids[2] && Buildable.All.Count(x=>x.NetId==b.NetId)==1,"successor allocates a fresh building ID");
                    Photograph("shared-base",b,new Vector3(13,7,17));
                    Photograph("peer-build",b,new Vector3(8,5,11));
                    var moving=UnityEngine.Object.FindFirstObjectByType<PlayerGrenade>();
                    var before=moving.transform.position;
                    Time.timeScale=1;
                    yield return new WaitForSeconds(.14f);
                    Require(moving && (moving.transform.position-before).sqrMagnitude>.01f && sim.Capture().Tick>0,"new host advances Unity physics and simulation clock");
                    Debug.Log("COOP-SCENE CLIENT COMPLETE");yield break;
                }
            }
            yield return null;
        }
        throw new TimeoutException("Peer did not finish checkpoint exchange.");
    }
}
