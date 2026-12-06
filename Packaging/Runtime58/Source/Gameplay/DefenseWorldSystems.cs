using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using EngineerDefense.Coop;
using UnityEngine;

// Called by a future multiplayer entry point, or by the isolated in-player check.
public static class DefenseWorldSystems
{
    public static DefensePlayers Attach(SharedSimulation simulation)
    {
        GameManager gm=GameManager.Instance;
        if (!gm) throw new InvalidOperationException("Defense world has not started.");
        simulation.Systems.Register(gm);
        simulation.Systems.Register(new DefenseRulesState());
        var players=new DefensePlayers();
        simulation.Systems.Register(players);
        AirborneWorldSystems.Attach(simulation,players);
        simulation.Systems.Register(new GameBootstrap.TerrainState());
        simulation.Systems.Register(new DefenseSceneState.Objects());
        var sky=UnityEngine.Object.FindFirstObjectByType<DayNight>();
        if(sky) simulation.Systems.Register(sky);
        simulation.Systems.Register(new UnityState<UnityEngine.Random.State>("unity.random",()=>UnityEngine.Random.state, v=>UnityEngine.Random.state=v));
        simulation.Systems.Register(QuestSystem.NetworkState());
        simulation.Systems.Register(Rocket.NetworkState());
        foreach(var script in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(script!=gm && script!=sky && script is IWorldSystem)simulation.Systems.Register((IWorldSystem)script);
        return players;
    }

    internal static byte[] Pack<T>(T item) {return Encoding.UTF8.GetBytes(JsonUtility.ToJson(item));}
    internal static T Unpack<T>(byte[] bytes)
    {
        try {return JsonUtility.FromJson<T>(Encoding.UTF8.GetString(bytes));}
        catch(ArgumentException ex){throw new InvalidDataException("Invalid shared game data.",ex);}
    }
}

internal sealed class UnityState<T> : IWorldSystem
{
    public string Key {get;private set;}
    public ushort Schema {get{return 1;}}
    readonly Func<T> capture;
    readonly Action<T> install;
    internal UnityState(string key,Func<T> read,Action<T> write){Key=key;capture=read;install=write;}
    public byte[] Capture(){return DefenseWorldSystems.Pack(capture());}
    public Action PrepareRestore(byte[] bytes)
    {
        T data=DefenseWorldSystems.Unpack<T>(bytes);
        if((object)data==null)throw new InvalidDataException();
        return ()=>install(data);
    }
}

public partial class GameManager : IWorldSystem
{
    string IWorldSystem.Key {get{return "defense.wave";}}
    ushort IWorldSystem.Schema {get{return 1;}}
    [Serializable] struct WaveCheckpoint
    {
        public float FirstPrepTime;
        public float PrepTime;
        public float SpawnInterval;
        public float SpawnRadius;
        public float BirdInterval;
        public float noDispTimer;
        public float PhaseTimeLeft;
        public int MaxAlive;
        public int BaseZombies;
        public int PerWave;
        public int zombiesToSpawn;
        public int aliveCount;
        public int spawnQueue;
        public int clearStreak;
        public int WaveNumber;
        public bool LandscapeChanged;
        public bool IsPrep;
        public bool HadResourceSource;
        public float nextBird;
        public float nextSpawn;
        public float nextSourceCheck;
    }
    byte[] IWorldSystem.Capture()
    {
        return DefenseWorldSystems.Pack(new WaveCheckpoint
        {
            FirstPrepTime=FirstPrepTime,
            PrepTime=PrepTime,
            SpawnInterval=SpawnInterval,
            SpawnRadius=SpawnRadius,
            BirdInterval=BirdInterval,
            noDispTimer=noDispTimer,
            PhaseTimeLeft=PhaseTimeLeft,
            MaxAlive=MaxAlive,
            BaseZombies=BaseZombies,
            PerWave=PerWave,
            zombiesToSpawn=zombiesToSpawn,
            aliveCount=aliveCount,
            spawnQueue=spawnQueue,
            clearStreak=clearStreak,
            WaveNumber=WaveNumber,
            LandscapeChanged=LandscapeChanged,
            IsPrep=IsPrep,
            HadResourceSource=HadResourceSource,
            nextBird=nextBird-Time.time,
            nextSpawn=nextSpawn-Time.time,
            nextSourceCheck=nextSourceCheck-Time.time
        });
    }
    Action IWorldSystem.PrepareRestore(byte[] bytes)
    {
        var data=DefenseWorldSystems.Unpack<WaveCheckpoint>(bytes);
        if(data.WaveNumber<0 || data.aliveCount<0 || data.spawnQueue<0)throw new InvalidDataException("Invalid wave checkpoint.");
        return ()=>{
            FirstPrepTime=data.FirstPrepTime;
            PrepTime=data.PrepTime;
            SpawnInterval=data.SpawnInterval;
            SpawnRadius=data.SpawnRadius;
            BirdInterval=data.BirdInterval;
            noDispTimer=data.noDispTimer;
            PhaseTimeLeft=data.PhaseTimeLeft;
            MaxAlive=data.MaxAlive;
            BaseZombies=data.BaseZombies;
            PerWave=data.PerWave;
            zombiesToSpawn=data.zombiesToSpawn;
            aliveCount=data.aliveCount;
            spawnQueue=data.spawnQueue;
            clearStreak=data.clearStreak;
            WaveNumber=data.WaveNumber;
            LandscapeChanged=data.LandscapeChanged;
            IsPrep=data.IsPrep;
            HadResourceSource=data.HadResourceSource;
            nextBird=data.nextBird+Time.time;
            nextSpawn=data.nextSpawn+Time.time;
            nextSourceCheck=data.nextSourceCheck+Time.time;
        };
    }
}

public partial class DayNight : IWorldSystem
{
    string IWorldSystem.Key {get{return "environment.clock";}}
    ushort IWorldSystem.Schema {get{return 1;}}
    [Serializable] struct SkyTime {public float elapsed, darkness; public bool hint,night;}
    byte[] IWorldSystem.Capture(){return DefenseWorldSystems.Pack(new SkyTime{elapsed=Time.time-t0,darkness=Night01,hint=nightHintShown,night=GameBootstrap.Night});}
    Action IWorldSystem.PrepareRestore(byte[] bytes)
    {
        var v=DefenseWorldSystems.Unpack<SkyTime>(bytes);
        return ()=>{t0=Time.time-v.elapsed;Night01=v.darkness;nightHintShown=v.hint;GameBootstrap.Night=v.night;};
    }
}

public static partial class QuestSystem
{
    [Serializable] sealed class QuestState
    {
        public Quest[] board;
        public bool ready;
        public int day,pendingMetal,pendingOil,turrets,conveyors;
        public string[] notices;
    }
    internal static IWorldSystem NetworkState()
    {
        return new UnityState<QuestState>("defense.quests",()=>new QuestState{
            board=Board.ToArray(),ready=built,day=day,pendingMetal=PendingMetal,pendingOil=PendingOil,turrets=turretsBuilt,
            conveyors=conveyorsBuilt,notices=Notices.ToArray()},v=>{
            Board.Clear();Board.AddRange(v.board??new Quest[0]);built=v.ready;day=v.day;PendingMetal=v.pendingMetal;PendingOil=v.pendingOil;
            turretsBuilt=v.turrets;conveyorsBuilt=v.conveyors;Notices.Clear();foreach(var notice in v.notices??new string[0]) Notices.Enqueue(notice);
        });
    }
}

public partial class Rocket
{
    [Serializable] struct Flight {public long id;public Vector3 position,target;public Quaternion rotation;public float speed,radius,damage,age,puff;public bool cosmetic;}
    [Serializable] sealed class Flights {public long next;public Flight[] active;}
    static long nextNetId;
    long netId;
    internal static IWorldSystem NetworkState()
    {
        return new UnityState<Flights>("projectiles.rockets",()=>{
            var shots=new List<Flight>();
            foreach(var rocket in UnityEngine.Object.FindObjectsByType<Rocket>(FindObjectsSortMode.None))
            {
                if(!rocket.enabled)continue;
                if(rocket.netId==0)rocket.netId=++nextNetId;
                shots.Add(new Flight{id=rocket.netId,position=rocket.transform.position,rotation=rocket.transform.rotation,target=rocket.target,
                    speed=rocket.speed,radius=rocket.blastRadius,damage=rocket.blastDamage,age=rocket.life,puff=rocket.nextPuff-Time.time,cosmetic=rocket.cosmetic});
            }
            shots.Sort((a,b)=>a.id.CompareTo(b.id));
            return new Flights{next=nextNetId,active=shots.ToArray()};
        },v=>{
            var existing=new Dictionary<long,Rocket>();
            foreach(var r in UnityEngine.Object.FindObjectsByType<Rocket>(FindObjectsSortMode.None))
            {
                if(!r.enabled)continue;
                if(r.netId>0)existing.Add(r.netId,r);else{r.enabled=false;UnityEngine.Object.Destroy(r.gameObject);}
            }
            nextNetId=v.next;
            foreach(var f in v.active??new Flight[0])
            {
                Rocket r;
                if(!existing.TryGetValue(f.id,out r))r=Spawn(f.position,f.target,f.radius,f.damage,f.speed);
                else existing.Remove(f.id);
                r.netId=f.id;r.transform.SetPositionAndRotation(f.position,f.rotation);r.target=f.target;r.blastRadius=f.radius;
                r.blastDamage=f.damage;r.speed=f.speed;r.life=f.age;r.nextPuff=Time.time+f.puff;r.cosmetic=f.cosmetic;
            }
            foreach(var r in existing.Values){r.enabled=false;UnityEngine.Object.Destroy(r.gameObject);}
        });
    }
}
