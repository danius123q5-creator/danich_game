using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EngineerDefense.Coop;
using UnityEngine;

// Bind each controller to its actual lobby member. Unbound actors keep their inventory and motion until spawned.
public sealed class DefensePlayers : IWorldSystem
{
    [Serializable] public sealed class Actor
    {
        public int[] skills;
        internal Actor Copy(){var a=(Actor)MemberwiseClone();a.skills=skills==null?null:(int[])skills.Clone();return a;}
        public ulong steam;public int metal,oil,petrol,score,deaths,ammo,tier,selection,lastWave;
        public float hp,maxHp,pitch,vSpeed,shotDelay,deathAge,coyote,jumpBuffer,zipProgress;
        public bool disarmed,ziplining;public Vector3 position,velocity,zipTop,zipBottom;public Quaternion rotation;
    }
    [Serializable] sealed class ListState {public Actor[] actors;}
    readonly Dictionary<ulong,PlayerController> live=new Dictionary<ulong,PlayerController>();
    Dictionary<ulong,Actor> checkpoint=new Dictionary<ulong,Actor>();
    public string Key {get{return "defense.players";}}
    public ushort Schema {get{return 1;}}
    // Host-side state for members without an input-owning Unity controller in this process.
    public Actor ReadActor(ulong steam)
    {
        PlayerController player;
        if(live.TryGetValue(steam,out player) && player)return player.CaptureNetwork(steam);
        Actor actor;
        return checkpoint.TryGetValue(steam,out actor)?Clone(actor):null;
    }
    static Actor Clone(Actor a){return a.Copy();}
    public void StoreActor(Actor a)
    {
        if(!Valid(a) || (!checkpoint.ContainsKey(a.steam) && checkpoint.Count>=2))throw new ArgumentException("Invalid session actor.");
        checkpoint[a.steam]=Clone(a);
        PlayerController player;if(live.TryGetValue(a.steam,out player) && player)player.RestoreNetwork(a);
    }
    static bool Valid(Actor a)
    {
        return a!=null && a.steam!=0 && a.tier>=0 && a.tier<6 && a.metal>=0 && a.oil>=0 && a.petrol>=0 && PlayerUpgrades.ValidLevels(a.skills) &&
            DefenseSceneState.Finite(a.position) && DefenseSceneState.Finite(a.rotation) && DefenseSceneState.Finite(a.velocity) &&
            DefenseSceneState.Finite(a.hp) && DefenseSceneState.Finite(a.maxHp);
    }
    public void Bind(ulong steamId,PlayerController player)
    {
        if(steamId==0 || !player || live.Any(p=>p.Key!=steamId && p.Value==player))throw new ArgumentException("Invalid player binding.");
        live[steamId]=player;
        Actor state;if(checkpoint.TryGetValue(steamId,out state))player.RestoreNetwork(state);
    }
    internal ulong IdOf(PlayerController player)
    {
        if(player)foreach(var pair in live)if(pair.Value==player)return pair.Key;
        return 0;
    }
    internal PlayerController Controller(ulong steam)
    {
        PlayerController player;return live.TryGetValue(steam,out player)?player:null;
    }
    public void Unbind(ulong steamId)
    {
        PlayerController player;
        if(live.TryGetValue(steamId,out player) && player)checkpoint[steamId]=player.CaptureNetwork(steamId);
        live.Remove(steamId);
    }
    public byte[] Capture()
    {
        foreach(var p in live)if(p.Value)checkpoint[p.Key]=p.Value.CaptureNetwork(p.Key);
        return DefenseWorldSystems.Pack(new ListState{actors=checkpoint.Values.OrderBy(a=>a.steam).ToArray()});
    }
    public Action PrepareRestore(byte[] bytes)
    {
        var v=DefenseWorldSystems.Unpack<ListState>(bytes);
        if(v==null || v.actors==null || v.actors.Length>2)throw new InvalidDataException("Invalid player roster.");
        var next=new Dictionary<ulong,Actor>();
        foreach(var a in v.actors)
        {
            if(!Valid(a) || next.ContainsKey(a.steam))
                throw new InvalidDataException("Invalid actor.");
            next.Add(a.steam,a);
        }
        return ()=>{checkpoint=next;foreach(var a in next){PlayerController p;if(live.TryGetValue(a.Key,out p) && p)p.RestoreNetwork(a.Value);}};
    }
}

public partial class PlayerController
{
    internal DefensePlayers.Actor CaptureNetwork(ulong id)
    {
        return new DefensePlayers.Actor{steam=id,skills=PlayerUpgrades.NetworkLevels(),metal=Metal,oil=Oil,petrol=Petrol,score=Score,deaths=Deaths,ammo=ammo,tier=gunTier,selection=SelectedBuild,
            lastWave=lastWave,hp=Health,maxHp=MaxHealth,pitch=pitch,vSpeed=vSpeed,shotDelay=nextShot-Time.time,deathAge=Time.time-deathTime,
            coyote=coyote,jumpBuffer=jumpBuffer,zipProgress=zipT,disarmed=Disarmed,ziplining=ziplining,position=transform.position,
            rotation=transform.rotation,velocity=hVel,zipTop=zipTop,zipBottom=zipBot};
    }
    internal void RestoreNetwork(DefensePlayers.Actor a)
    {
        transform.SetPositionAndRotation(a.position,a.rotation);
        PlayerUpgrades.InstallNetworkLevels(a.skills);
        Metal=a.metal;Oil=a.oil;Petrol=a.petrol;Score=a.score;Deaths=a.deaths;ammo=a.ammo;gunTier=a.tier;SelectedBuild=a.selection;
        lastWave=a.lastWave;Health=a.hp;MaxHealth=a.maxHp;pitch=a.pitch;vSpeed=a.vSpeed;hVel=a.velocity;nextShot=Time.time+a.shotDelay;
        deathTime=Time.time-a.deathAge;coyote=a.coyote;jumpBuffer=a.jumpBuffer;zipT=a.zipProgress;Disarmed=a.disarmed;
        ziplining=a.ziplining;zipTop=a.zipTop;zipBot=a.zipBottom;
    }
}
