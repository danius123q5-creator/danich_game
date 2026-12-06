using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EngineerDefense.Coop;
using UnityEngine;

internal static class DefenseSceneState
{
    [Serializable] internal struct Span { public Vector3 a,b; }
    [Serializable] internal sealed class Structure
    {
        public int id,kind,team,level,maxLevel,buildCost,upgradeCost,invested,funded,oilPaid,reserve,nextUpgradeWave;
        public float hp,maxHp,petrol,buildRemaining,upgradeRemaining,lastHitAgo,fuelFraction;
        public Vector3 pos; public Quaternion rot;
        public bool building,doorOpen,manual,linked;
        public Span main; public Span[] branches;
        public int[] missing;
        public byte[] machine;
    }
    [Serializable] internal sealed class Enemy
    {
        public int id,kind,team,target; public bool dropped,siege;
        public Vector3 pos; public Quaternion rot;
        public float hp,maxHp,speed,vertical,slowMul,slow,frozen,haste,attack,howl,rangedAt,scanAt;
        public float damage,attackRange,attackCooldown,range,rangeCooldown,rangeDamage;
        public bool ranged;
    }
    [Serializable] internal sealed class Site
    {
        public Vector3 pos; public bool captured; public float capture,control,stock; public int nearby;
    }
    [Serializable] sealed class Frame
    {
        public int map,nextBuilding,nextEnemy;
        public Structure[] structures;
        public Enemy[] enemies;
        public Site[] oil,metal;
        public Petroleum.NetworkFuel fuel;
    }

    internal sealed class Objects : IWorldSystem
    {
        public string Key {get{return "defense.objects";}}
        public ushort Schema {get{return 1;}}
        public byte[] Capture()
        {
            return DefenseWorldSystems.Pack(new Frame {
                map=GameBootstrap.MapVariant,nextBuilding=Buildable.NextNetworkId,nextEnemy=Zombie.NextNetworkId,
                structures=Buildable.All.Where(b=>b && b.NetId>0).Select(b=>b.CaptureNetwork()).OrderBy(r=>r.id).ToArray(),
                enemies=Zombie.All.Where(z=>z && !z.Defeated && z.NetId>0).Select(z=>z.CaptureNetwork()).OrderBy(r=>r.id).ToArray(),
                oil=Refinery.All.Where(r=>r).Select(r=>r.CaptureNetwork()).ToArray(),
                metal=OreMine.All.Where(m=>m).Select(m=>m.CaptureNetwork()).ToArray(),fuel=Petroleum.CaptureNetwork()
            });
        }
        public Action PrepareRestore(byte[] bytes)
        {
            var f=DefenseWorldSystems.Unpack<Frame>(bytes);
            if(f==null || f.map!=GameBootstrap.MapVariant || f.structures==null || f.enemies==null || f.oil==null || f.metal==null ||
                f.structures.Length>65536 || f.enemies.Length>65536 || f.nextBuilding<1 || f.nextEnemy<1)
                throw new InvalidDataException("Invalid defense scene or map.");
            var ids=new HashSet<int>();
            foreach(var b in f.structures)
            {
                if(b==null || b.id<=0 || b.id>=f.nextBuilding || !ids.Add(b.id) || b.kind<0 || b.kind>OilDispenser.BuildType || b.kind==50 || b.kind==51 ||
                    b.level<1 || !Finite(b.pos) || !Finite(b.rot) || !Finite(b.hp) || !Finite(b.petrol) || b.branches==null ||
                    b.branches.Length>4096 || b.missing==null || b.missing.Length>65536)throw new InvalidDataException("Invalid structure.");
                MachineFields.Validate(b.kind,b.machine);
                if(!Finite(b.main.a) || !Finite(b.main.b) || b.branches.Any(s=>!Finite(s.a) || !Finite(s.b)))throw new InvalidDataException("Invalid cable.");
            }
            Petroleum.ValidateNetwork(f.fuel,ids);
            ids.Clear();
            foreach(var z in f.enemies)
                if(z==null || z.id<=0 || z.id>=f.nextEnemy || !ids.Add(z.id) || !Enum.IsDefined(typeof(Zombie.Kind),z.kind)
                    || !Finite(z.pos) || !Finite(z.rot) || !Finite(z.hp))throw new InvalidDataException("Invalid zombie.");
            ValidateSites(f.oil);ValidateSites(f.metal);
            return ()=>Install(f);
        }
    }
    internal static bool Finite(float n){return !float.IsNaN(n) && !float.IsInfinity(n);}
    internal static bool Finite(Vector3 p){return Finite(p.x)&&Finite(p.y)&&Finite(p.z);}
    internal static bool Finite(Quaternion p){return Finite(p.x)&&Finite(p.y)&&Finite(p.z)&&Finite(p.w);}
    static void ValidateSites(Site[] sites)
    {
        var positions=new HashSet<Vector3>();
        if(sites.Length>8192)throw new InvalidDataException();
        foreach(var s in sites)if(s==null || !Finite(s.pos) || !positions.Add(s.pos) || !Finite(s.stock) || !Finite(s.control) || !Finite(s.capture))throw new InvalidDataException("Invalid resource site.");
    }
    internal static void Remove(Component c){c.gameObject.SetActive(false);UnityEngine.Object.Destroy(c.gameObject);}
    static void Install(Frame f)
    {
        var buildings=Buildable.All.Where(b=>b && b.NetId>0).ToDictionary(b=>b.NetId);
        var desired=f.structures.ToDictionary(r=>r.id);
        foreach(var item in buildings.ToArray())
        {
            Structure wanted;
            if(!desired.TryGetValue(item.Key,out wanted) || wanted.kind!=item.Value.Type){Remove(item.Value);buildings.Remove(item.Key);}
        }
        foreach(var r in f.structures)
        {
            Buildable b;
            if(!buildings.TryGetValue(r.id,out b))
            {
                b=Buildable.Create(r.kind,r.pos-Vector3.up*.02f,r.rot,PlayerController.Me).GetComponent<Buildable>();
                b.NetId=r.id; buildings.Add(r.id,b);
            }
            b.RestoreNetwork(r);
        }
        foreach(var r in f.structures){var line=buildings[r.id] as ZipLine;if(line)line.RestoreNetworkSpans(r);}
        Buildable.NextNetworkId=f.nextBuilding;
        SyncSites(f.oil,Refinery.All,Refinery.Create,(r,s)=>r.RestoreNetwork(s));
        SyncSites(f.metal,OreMine.All,OreMine.Create,(m,s)=>m.RestoreNetwork(s));
        Petroleum.RestoreNetwork(f.fuel,buildings);
        var enemies=Zombie.All.Where(z=>z && z.NetId>0).ToDictionary(z=>z.NetId);
        var wantedEnemies=f.enemies.ToDictionary(z=>z.id);
        foreach(var item in enemies.ToArray())
        {
            Enemy wanted;
            if(!wantedEnemies.TryGetValue(item.Key,out wanted) || wanted.kind!=(int)item.Value.kind || item.Value.Defeated)
            {Remove(item.Value);enemies.Remove(item.Key);}
        }
        foreach(var r in f.enemies)
        {
            Zombie z;
            if(!enemies.TryGetValue(r.id,out z)){z=Zombie.Create(r.pos,(Zombie.Kind)r.kind);z.NetId=r.id;}
            z.RestoreNetwork(r,buildings);
        }
        Zombie.NextNetworkId=f.nextEnemy;
    }
    static void SyncSites<T>(Site[] rows,List<T> live,Func<Vector3,T> create,Action<T,Site> restore) where T:Component
    {
        var at=live.Where(x=>x).ToDictionary(x=>x.transform.position);
        foreach(var row in rows){T site;if(!at.TryGetValue(row.pos,out site))site=create(row.pos);else at.Remove(row.pos);restore(site,row);}
        foreach(var site in at.Values)Remove(site);
    }
}

public partial class Buildable
{
    internal static int NextNetworkId {get{return nextNetId;}set{nextNetId=value;}}
    internal DefenseSceneState.Structure CaptureNetwork()
    {
        var voxel=GetComponent<VoxelWallDamage>();
        var r=new DefenseSceneState.Structure{id=NetId,kind=Type,team=Team,level=Level,maxLevel=MaxLevel,buildCost=BuildCost,upgradeCost=UpgradeCost,
            invested=Invested,funded=FundingPaid,oilPaid=OilPaid,reserve=Reserve,nextUpgradeWave=nextAutoUpgWave,hp=Health,maxHp=MaxHealth,petrol=PetrolStock,
            buildRemaining=buildEnd-Time.time,upgradeRemaining=upgReady-Time.time,lastHitAgo=Time.time-posledniyUdar,fuelFraction=oilChargeFrac,
            pos=transform.position,rot=transform.rotation,building=Building,doorOpen=this is Door d && d.IsOpen,
            missing=voxel ? voxel.MissingCells()??new int[0] : new int[0],branches=new DefenseSceneState.Span[0],machine=MachineFields.Write(this)};
        if(this is ZipLine line)line.CaptureNetworkSpans(r);
        return r;
    }
    internal void RestoreNetwork(DefenseSceneState.Structure r)
    {
        bool rebuild=visualLevel!=r.level;
        bool activate=Building && !r.building;
        Team=r.team;Level=r.level;MaxLevel=r.maxLevel;Building=r.building;dead=false;puppet=false;
        transform.SetPositionAndRotation(r.pos,r.rot);GridRefresh();
        if(rebuild){ApplyLevel();RebuildVisual();}
        if(activate)OnActivated();
        BuildCost=r.buildCost;UpgradeCost=r.upgradeCost;Invested=r.invested;FundingPaid=r.funded;OilPaid=r.oilPaid;Reserve=r.reserve;
        nextAutoUpgWave=r.nextUpgradeWave;MaxHealth=r.maxHp;Health=r.hp;PetrolStock=r.petrol;oilChargeFrac=r.fuelFraction;
        buildEnd=Time.time+r.buildRemaining;upgReady=Time.time+r.upgradeRemaining;posledniyUdar=Time.time-r.lastHitAgo;
        if(this is Door d)d.SetOpen(r.doorOpen);
        MachineFields.Read(this,r.machine);
        var voxel=GetComponent<VoxelWallDamage>();
        if(voxel || r.missing.Length>0)
        {
            if(!voxel)voxel=gameObject.AddComponent<VoxelWallDamage>();
            if(!(voxel.MissingCells()??new int[0]).SequenceEqual(r.missing))voxel.RestoreMissingCells(r.missing);
        }
    }
}

public partial class ZipLine
{
    internal void CaptureNetworkSpans(DefenseSceneState.Structure r)
    {
        r.manual=manual;r.linked=linked;r.main=new DefenseSceneState.Span{a=topPoint,b=botPoint};
        r.branches=GetComponentsInChildren<ExtraSpan>().Where(s=>s.Linked).Select(s=>new DefenseSceneState.Span{a=s.TopPoint,b=s.BotPoint}).ToArray();
    }
    internal void RestoreNetworkSpans(DefenseSceneState.Structure r)
    {
        if(linked!=r.linked || topPoint!=r.main.a || botPoint!=r.main.b)
        {linked=r.linked;topPoint=r.main.a;botPoint=r.main.b;DrawCable();}
        manual=r.manual;
        var current=GetComponentsInChildren<ExtraSpan>().ToList();
        foreach(var s in r.branches)
        {
            int i=current.FindIndex(x=>x.TopPoint==s.a && x.BotPoint==s.b);
            if(i>=0)current.RemoveAt(i);else StoreSpan(s.a,s.b);
        }
        foreach(var extra in current)DefenseSceneState.Remove(extra);
    }
}

public partial class Zombie
{
    internal static int NextNetworkId {get{return nextNetId;}set{nextNetId=value;}}
    internal DefenseSceneState.Enemy CaptureNetwork()
    {
        return new DefenseSceneState.Enemy{id=NetId,kind=(int)kind,team=team,target=nearBuildable?nearBuildable.NetId:0,dropped=BirdDropped,siege=Siege,
            pos=transform.position,rot=transform.rotation,hp=health,maxHp=MaxHealth,speed=MoveSpeed,vertical=vSpeed,slowMul=speedMul,
            slow=slowUntil-Time.time,frozen=frozenUntil-Time.time,haste=hasteUntil-Time.time,attack=lastAttack-Time.time,howl=nextHowl-Time.time,
            rangedAt=nextRanged-Time.time,scanAt=nextBScan-Time.time,damage=AttackDamage,attackRange=AttackRange,attackCooldown=AttackCooldown,
            range=shootRange,rangeCooldown=rangedCooldown,rangeDamage=rangedDamage,ranged=ranged};
    }
    internal void RestoreNetwork(DefenseSceneState.Enemy r,Dictionary<int,Buildable> buildings)
    {
        transform.SetPositionAndRotation(r.pos,r.rot);team=r.team;BirdDropped=r.dropped;Siege=r.siege;puppet=false;dead=false;
        buildings.TryGetValue(r.target,out nearBuildable);player=PlayerController.Me;
        health=r.hp;MaxHealth=r.maxHp;MoveSpeed=r.speed;vSpeed=r.vertical;speedMul=r.slowMul;
        slowUntil=Time.time+r.slow;frozenUntil=Time.time+r.frozen;hasteUntil=Time.time+r.haste;
        lastAttack=Time.time+r.attack;nextHowl=Time.time+r.howl;nextRanged=Time.time+r.rangedAt;nextBScan=Time.time+r.scanAt;
        AttackDamage=r.damage;AttackRange=r.attackRange;AttackCooldown=r.attackCooldown;shootRange=r.range;rangedCooldown=r.rangeCooldown;rangedDamage=r.rangeDamage;ranged=r.ranged;
    }
}
public partial class Refinery
{
    internal DefenseSceneState.Site CaptureNetwork(){return new DefenseSceneState.Site{pos=transform.position,captured=Captured,capture=Capture,control=Control,stock=Oil,nearby=NearZombies};}
    internal void RestoreNetwork(DefenseSceneState.Site r){Captured=r.captured;Capture=r.capture;Control=r.control;Oil=r.stock;NearZombies=r.nearby;}
}
public partial class OreMine
{
    internal DefenseSceneState.Site CaptureNetwork(){return new DefenseSceneState.Site{pos=transform.position,captured=Captured,capture=Capture,control=Control,stock=Ore,nearby=NearZombies};}
    internal void RestoreNetwork(DefenseSceneState.Site r){Captured=r.captured;Capture=r.capture;Control=r.control;Ore=r.stock;NearZombies=r.nearby;}
}
