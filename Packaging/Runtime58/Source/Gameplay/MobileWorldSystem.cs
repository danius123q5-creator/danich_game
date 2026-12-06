using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EngineerDefense.Coop;

internal sealed class CoopMobileId : MonoBehaviour {internal int value;}
[Serializable] internal class MovingState
{
    public int id;
    public Vector3 position;
    public Quaternion rotation;
}

// Spawning goes through the same factory as single-player. The host's clock supplies the age of each live effect.
internal sealed class MobileWorldSystem<T,R> : IWorldSystem where T:MonoBehaviour where R:MovingState
{
    [Serializable] sealed class Frame {public int next;public R[] rows;}
    int next=1;
    readonly Func<T,R> capture;
    readonly Func<R,T> spawn;
    readonly Action<T,R> restore;
    readonly Action<R> validate;
    public string Key{get;private set;}
    public ushort Schema{get{return 1;}}
    internal MobileWorldSystem(string key,Func<T,R> capture,Func<R,T> spawn,Action<T,R> restore,Action<R> validate=null)
    {Key=key;this.capture=capture;this.spawn=spawn;this.restore=restore;this.validate=validate;}
    static CoopMobileId Tag(T item){var tag=item.GetComponent<CoopMobileId>();return tag?tag:item.gameObject.AddComponent<CoopMobileId>();}
    public byte[] Capture()
    {
        var live=UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None);
        var rows=new List<R>();
        foreach(var item in live){var t=item.GetComponent<CoopMobileId>();if(t)next=Math.Max(next,t.value+1);}
        foreach(var item in live)
        {
            if(!item.enabled)continue;
            var tag=Tag(item);
            if(tag.value==0)tag.value=next++;
            else next=Math.Max(next,tag.value+1);
            var r=capture(item);r.id=tag.value;r.position=item.transform.position;r.rotation=item.transform.rotation;rows.Add(r);
        }
        rows.Sort((a,b)=>a.id.CompareTo(b.id));
        return DefenseWorldSystems.Pack(new Frame{next=next,rows=rows.ToArray()});
    }
    public Action PrepareRestore(byte[] bytes)
    {
        var f=DefenseWorldSystems.Unpack<Frame>(bytes);
        if(f==null || f.rows==null || f.rows.Length>65536 || f.next<=0)throw new InvalidDataException("Invalid mobile roster.");
        int last=0;
        foreach(var r in f.rows)
        {
            if(r==null || r.id<=last || r.id>=f.next || !DefenseSceneState.Finite(r.position) || !DefenseSceneState.Finite(r.rotation))throw new InvalidDataException("Invalid mobile entity.");
            last=r.id;if(validate!=null)validate(r);
        }
        return ()=>{
            var local=new Dictionary<int,T>();
            foreach(var item in UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if(!item.enabled)continue;
                var tag=item.GetComponent<CoopMobileId>();
                if(tag && tag.value>0)local.Add(tag.value,item);
                else DefenseSceneState.Remove(item);
            }
            foreach(var r in f.rows)
            {
                T item;
                if(local.TryGetValue(r.id,out item))local.Remove(r.id);
                else {item=spawn(r);Tag(item).value=r.id;}
                item.transform.SetPositionAndRotation(r.position,r.rotation);restore(item,r);
            }
            foreach(var obsolete in local.Values)DefenseSceneState.Remove(obsolete);
            next=f.next;
        };
    }
}

