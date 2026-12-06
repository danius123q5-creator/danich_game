using System;
using System.IO;
using System.Linq;
using UnityEngine;
using EngineerDefense.Coop;
using static AirborneWorldSystems;

internal static class AirborneWorldSystems
{
    internal static Zombie FindZombie(int id){return id>0?Zombie.All.Find(z=>z && z.NetId==id):null;}
    internal static void Attach(SharedSimulation world,DefensePlayers players)
    {
        world.Systems.Register(FpvDrone.FlightSystem(players));
        world.Systems.Register(ShahedDrone.FlightSystem(players));
        world.Systems.Register(VOneBomb.FlightSystem(players));
        world.Systems.Register(BallisticMissile.FlightSystem(players));
        world.Systems.Register(TankShell.FlightSystem(players));
        world.Systems.Register(Grenade.FlightSystem(players));
        world.Systems.Register(PlayerGrenade.FlightSystem(players));
        world.Systems.Register(Bird.FlightSystem(players));
        world.Systems.Register(Bomber.NetworkFlight());
        world.Systems.Register(FallingBomb.NetworkFlight());
        world.Systems.Register(SamMissile.NetworkFlight());
        world.Systems.Register(BirdInterceptor.Patrols());
        world.Systems.Register(EnemyDrone.FlightSystem(players));
        world.Systems.Register(SupplyCrate.FlightSystem(players));
        world.Systems.Register(SupplyPlane.FlightSystem(players));
    }
}

public partial class FpvDrone
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 launch,lastAim;
        public float blastR,dmg,life,flightTime;
        public int aim;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<FpvDrone,FlightState>("flight.fpv",x=>new FlightState{
            launch=x.launch,
            lastAim=x.lastAim,
            blastR=x.blastR,
            dmg=x.dmg,
            life=x.life,
            flightTime=x.flightTime,
            aim=x.target?x.target.NetId:0
        },v=>CreateShared(v.launch,FindZombie(v.aim),v.blastR,v.dmg),(x,v)=>{
            x.launch=v.launch;
            x.lastAim=v.lastAim;
            x.blastR=v.blastR;
            x.dmg=v.dmg;
            x.life=v.life;
            x.flightTime=v.flightTime;
            var aim=FindZombie(v.aim);if(x.target!=aim){DroneTargets.Release(x.target);x.target=aim;DroneTargets.Claim(aim);}
        });
    }
}

public partial class ShahedDrone
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 launch,lastAim;
        public float blastR,dmg,life,flightTime;
        public int aim;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<ShahedDrone,FlightState>("flight.shahed",x=>new FlightState{
            launch=x.launch,
            lastAim=x.lastAim,
            blastR=x.blastR,
            dmg=x.dmg,
            life=x.life,
            flightTime=x.flightTime,
            aim=x.target?x.target.NetId:0
        },v=>CreateShared(v.launch,FindZombie(v.aim),v.blastR,v.dmg),(x,v)=>{
            x.launch=v.launch;
            x.lastAim=v.lastAim;
            x.blastR=v.blastR;
            x.dmg=v.dmg;
            x.life=v.life;
            x.flightTime=v.flightTime;
            var aim=FindZombie(v.aim);if(x.target!=aim){DroneTargets.Release(x.target);x.target=aim;DroneTargets.Claim(aim);}
        });
    }
}

public partial class VOneBomb
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 launch,lastAim;
        public float blastR,dmg,life,flightTime;
        public int aim;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<VOneBomb,FlightState>("flight.vone",x=>new FlightState{
            launch=x.launch,
            lastAim=x.lastAim,
            blastR=x.blastR,
            dmg=x.dmg,
            life=x.life,
            flightTime=x.flightTime,
            aim=x.target?x.target.NetId:0
        },v=>CreateShared(v.launch,FindZombie(v.aim),v.blastR,v.dmg),(x,v)=>{
            x.launch=v.launch;
            x.lastAim=v.lastAim;
            x.blastR=v.blastR;
            x.dmg=v.dmg;
            x.life=v.life;
            x.flightTime=v.flightTime;
            var aim=FindZombie(v.aim);if(x.target!=aim){DroneTargets.Release(x.target);x.target=aim;DroneTargets.Claim(aim);}
        });
    }
}

public partial class BallisticMissile
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 launch,target;
        public float blastR,flightTime,arcHeight,nextPuff,life;
        public int aim;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<BallisticMissile,FlightState>("flight.ballistic",x=>new FlightState{
            launch=x.launch,
            target=x.target,
            blastR=x.blastR,
            flightTime=x.flightTime,
            arcHeight=x.arcHeight,
            nextPuff=x.nextPuff-Time.time,
            life=x.life,
            aim=x.targetZombie?x.targetZombie.NetId:0
        },v=>CreateShared(v.launch,v.target,v.blastR,FindZombie(v.aim)),(x,v)=>{
            x.launch=v.launch;
            x.target=v.target;
            x.blastR=v.blastR;
            x.flightTime=v.flightTime;
            x.arcHeight=v.arcHeight;
            x.nextPuff=Time.time+v.nextPuff;
            x.life=v.life;
            var aim=FindZombie(v.aim);if(x.targetZombie!=aim){x.Release();x.targetZombie=aim;if(aim)Reserved.Add(aim);}
        });
    }
}

public partial class TankShell
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 a,b;
        public float t,dur,radius,dmg;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<TankShell,FlightState>("flight.shell",x=>new FlightState{
            a=x.a,
            b=x.b,
            t=x.t,
            dur=x.dur,
            radius=x.radius,
            dmg=x.dmg
        },v=>CreateShared(v.a,v.b,v.radius,v.dmg),(x,v)=>{
            x.a=v.a;
            x.b=v.b;
            x.t=v.t;
            x.dur=v.dur;
            x.radius=v.radius;
            x.dmg=v.dmg;
        });
    }
}

public partial class Grenade
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 start,target;
        public float t;
        public bool claimed,collidesWithCover,birdDroppedSource;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<Grenade,FlightState>("flight.grenade",x=>new FlightState{
            start=x.start,
            target=x.target,
            t=x.t,
            claimed=x.claimed,
            collidesWithCover=x.collidesWithCover,
            birdDroppedSource=x.birdDroppedSource
        },v=>CreateShared(v.start,v.target,v.collidesWithCover,v.birdDroppedSource),(x,v)=>{
            x.start=v.start;
            x.target=v.target;
            x.t=v.t;
            x.claimed=v.claimed;
            x.collidesWithCover=v.collidesWithCover;
            x.birdDroppedSource=v.birdDroppedSource;
        });
    }
}

public partial class PlayerGrenade
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 velocity,angular;
        public float age;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<PlayerGrenade,FlightState>("flight.player-grenade",x=>new FlightState{
            velocity=x.GetComponent<Rigidbody>().linearVelocity,
            angular=x.GetComponent<Rigidbody>().angularVelocity,
            age=Time.time-x.born
        },v=>CreateShared(v.position,Vector3.forward),(x,v)=>{
            x.GetComponent<Rigidbody>().linearVelocity=v.velocity;
            x.GetComponent<Rigidbody>().angularVelocity=v.angular;
            x.born=Time.time-v.age;
        });
    }
}

public partial class Bird
{
    [Serializable] sealed class FlightState : MovingState
    {
        public int species;
        public Vector3 dir;
        public float speed,traveled,lastDistSq;
        public bool dropped,cosmetic;
        public ulong playerId;
        public int[] engaged;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<Bird,FlightState>("flight.bird",x=>new FlightState{
            species=(int)x.kind,
            dir=x.dir,
            speed=x.speed,
            traveled=x.traveled,
            lastDistSq=x.lastDistSq,
            dropped=x.dropped,
            cosmetic=x.cosmetic,
            playerId=players.IdOf(x.target),
            engaged=x.engagedBy.ToArray()
        },v=>Make(v.position,v.dir.sqrMagnitude>.001f?v.dir:Vector3.forward,(Kind)v.species),(x,v)=>{
            x.kind=(Kind)v.species;
            x.dir=v.dir;
            x.speed=v.speed;
            x.traveled=v.traveled;
            x.lastDistSq=v.lastDistSq;
            x.dropped=v.dropped;
            x.cosmetic=v.cosmetic;
            x.target=players.Controller(v.playerId);
            x.engagedBy.Clear();foreach(int id in v.engaged)x.engagedBy.Add(id);
        },v=>{if(!Enum.IsDefined(typeof(Kind),v.species) || v.engaged==null || v.engaged.Length>65536)throw new InvalidDataException("Invalid bird.");});
    }
}

public partial class EnemyDrone
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 target;
        public float life;
        public int tower;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<EnemyDrone,FlightState>("flight.enemy-drone",x=>new FlightState{
            target=x.target,
            life=x.life,
            tower=x.targetT && x.targetT.GetComponent<Buildable>()?x.targetT.GetComponent<Buildable>().NetId:0
        },v=>CreateShared(v.position),(x,v)=>{
            x.target=v.target;
            x.life=v.life;
            var target=Buildable.All.Find(b=>b && b.NetId==v.tower);x.targetT=target?target.transform:null;
        });
    }
}

public partial class SupplyCrate
{
    [Serializable] sealed class FlightState : MovingState
    {
        public float groundY,age;
        public bool landed;
        public ulong playerId;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<SupplyCrate,FlightState>("flight.supply-crate",x=>new FlightState{
            groundY=x.groundY,
            age=x.age,
            landed=x.landed,
            playerId=players.IdOf(x.target)
        },v=>CreateShared(v.position,players.Controller(v.playerId)),(x,v)=>{
            x.groundY=v.groundY;
            x.age=v.age;
            x.landed=v.landed;
            x.target=players.Controller(v.playerId);
            if(x.chute)x.chute.gameObject.SetActive(!v.landed);
        });
    }
}

public partial class SupplyPlane
{
    [Serializable] sealed class FlightState : MovingState
    {
        public Vector3 dir;
        public float speed,traveled,lastDistSq;
        public bool dropped;
        public ulong playerId;
    }
    static SupplyPlane CreateAt(FlightState v)
    {
        var obj=new GameObject("SupplyPlane");obj.transform.SetParent(GameBootstrap.World,false);
        var plane=obj.AddComponent<SupplyPlane>();plane.BuildModel();return plane;
    }
    internal static IWorldSystem FlightSystem(DefensePlayers players)
    {
        return new MobileWorldSystem<SupplyPlane,FlightState>("flight.supply-plane",x=>new FlightState{
            dir=x.dir,
            speed=x.speed,
            traveled=x.traveled,
            lastDistSq=x.lastDistSq,
            dropped=x.dropped,
            playerId=players.IdOf(x.target)
        },v=>CreateAt(v),(x,v)=>{
            x.dir=v.dir;
            x.speed=v.speed;
            x.traveled=v.traveled;
            x.lastDistSq=v.lastDistSq;
            x.dropped=v.dropped;
            x.target=players.Controller(v.playerId);
        });
    }
}

