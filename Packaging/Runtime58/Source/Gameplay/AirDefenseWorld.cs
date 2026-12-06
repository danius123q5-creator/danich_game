using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using EngineerDefense.Coop;
using UnityEngine;

internal static class FlightIdentity
{
    internal static int Get(Component entity)
    {
        if(!entity)return 0;
        var id=entity.GetComponent<CoopMobileId>();return id?id.value:0;
    }
    internal static T Find<T>(int id,IEnumerable<T> live) where T:Component
    {return id<=0?null:live.FirstOrDefault(x=>x && Get(x)==id);}
}

internal sealed class AirstrikeDamage
{
    internal float radius,damage;
    internal void Apply(Vector3 p)
    {
        float squared=radius*radius;
        foreach(var z in Zombie.All.ToArray())if(z && (z.transform.position-p).sqrMagnitude<squared)z.TakeDamage(damage,Lang.T("авиаудар","airstrike"));
    }
}

// Impact callbacks carry game data. Network peers never deserialize or invoke arbitrary delegates.
[Serializable] internal struct BombImpactState
{
    public int kind;public float radius,damage;
    internal static BombImpactState Of(Action<Vector3> action)
    {
        if(action==null)return new BombImpactState();
        if(action==Bomber.EnemyBombImpact)return new BombImpactState{kind=1};
        var friendly=action.Target as AirstrikeDamage;
        if(friendly!=null)return new BombImpactState{kind=2,radius=friendly.radius,damage=friendly.damage};
        throw new InvalidDataException("Unregistered airborne impact effect.");
    }
    internal Action<Vector3> Handler()
    {
        if(kind==0)return null;
        if(kind==1)return Bomber.EnemyBombImpact;
        if(kind==2)return new AirstrikeDamage{radius=radius,damage=damage}.Apply;
        throw new InvalidDataException("Invalid impact effect.");
    }
    internal bool Valid {get{return kind>=0 && kind<=2 && DefenseSceneState.Finite(radius) && DefenseSceneState.Finite(damage);}}
}

public partial class Bomber
{
    [Serializable] sealed class Saved : MovingState
    {
        public bool enemy,sam;public int dropped;public float radius,life,next,speed;
        public Vector3 pos,dir;public Vector3[] points;public int[] engaged;public BombImpactState impact;
    }
    internal static IWorldSystem NetworkFlight()
    {
        return new MobileWorldSystem<Bomber,Saved>("flight.bomber",b=>new Saved{
            enemy=b.enemy,sam=b.samEngaged,dropped=b.dropped,radius=b.radius,life=b.life,next=b.nextDrop,speed=b.speed,
            pos=b.pos,dir=b.dir,points=b.points.ToArray(),engaged=b.aaRolled.ToArray(),impact=BombImpactState.Of(b.onImpact)},
            v=>{
                var go=new GameObject("Bomber");go.transform.SetParent(GameBootstrap.World,false);var b=go.AddComponent<Bomber>();
                b.enemy=v.enemy;b.Init(v.position,new List<Vector3>(v.points),v.radius,v.impact.Handler());return b;
            },(b,v)=>{
                b.enemy=v.enemy;b.samEngaged=v.sam;b.dropped=v.dropped;b.radius=v.radius;b.life=v.life;b.nextDrop=v.next;b.speed=v.speed;b.pos=v.pos;b.dir=v.dir;
                b.points=new List<Vector3>(v.points);b.aaRolled.Clear();foreach(int id in v.engaged)b.aaRolled.Add(id);b.onImpact=v.impact.Handler();
            },v=>{if(!v.impact.Valid || v.points==null || v.points.Length>65536 || v.engaged==null || v.dropped<0 || v.dropped>v.points.Length)throw new InvalidDataException();});
    }
}

public partial class FallingBomb
{
    [Serializable] sealed class Saved : MovingState {public Vector3 from,to;public float radius,t,dur;public BombImpactState impact;}
    internal static IWorldSystem NetworkFlight()
    {
        return new MobileWorldSystem<FallingBomb,Saved>("flight.falling-bomb",b=>new Saved{from=b.from,to=b.to,radius=b.radius,t=b.t,dur=b.dur,impact=BombImpactState.Of(b.onImpact)},
        v=>{var go=new GameObject("Bomb");go.transform.SetParent(GameBootstrap.World,false);var b=go.AddComponent<FallingBomb>();b.Init(v.from,v.to-Vector3.up*.4f,v.radius,v.impact.Handler());return b;},
        (b,v)=>{b.from=v.from;b.to=v.to;b.radius=v.radius;b.t=v.t;b.dur=v.dur;b.onImpact=v.impact.Handler();},
        v=>{if(!v.impact.Valid || v.dur<=0)throw new InvalidDataException();});
    }
}

public partial class SamMissile
{
    [Serializable] sealed class Saved : MovingState {public int bird,plane;public Vector3 aim,vel;public bool miss;public float life;}
    internal static IWorldSystem NetworkFlight()
    {
        return new MobileWorldSystem<SamMissile,Saved>("flight.sam",m=>new Saved{bird=FlightIdentity.Get(m.target),plane=FlightIdentity.Get(m.bomber),
            aim=m.lastAim,vel=m.vel,miss=m.miss,life=m.life},v=>Create(v.position),(m,v)=>{
            m.target=FlightIdentity.Find(v.bird,Bird.All);m.bomber=FlightIdentity.Find(v.plane,Bomber.All);m.lastAim=v.aim;m.vel=v.vel;m.miss=v.miss;m.life=v.life;
        });
    }
}

public partial class BirdInterceptor
{
    [Serializable] sealed class Flight {public int pad,bird; public bool flying,returning;public Vector3 position;public Quaternion rotation;}
    [Serializable] sealed class Squadron {public Flight[] flights;}
    internal static IWorldSystem Patrols()
    {
        return new UnityState<Squadron>("flight.interceptor",()=>new Squadron{flights=All.OfType<BirdInterceptor>().Select(p=>new Flight{
            pad=p.NetId,bird=FlightIdentity.Get(p.target),flying=p.aircraft,returning=p.returning,position=p.aircraft?p.aircraft.position:p.transform.position,
            rotation=p.aircraft?p.aircraft.rotation:Quaternion.identity}).ToArray()},v=>{
            foreach(var f in v.flights)
            {
                var p=All.Find(b=>b.NetId==f.pad) as BirdInterceptor;if(!p)continue;
                p.target=FlightIdentity.Find(f.bird,Bird.All);p.returning=f.returning;
                if(f.flying){p.EnsureAircraft();p.aircraft.SetPositionAndRotation(f.position,f.rotation);}
                else if(p.aircraft){UnityEngine.Object.Destroy(p.aircraft.gameObject);p.aircraft=null;}
            }
        });
    }
}
