using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.LowLevel;

public static class FieldPlayerLoopCheck
{
    sealed class Stage
    {
        public string name;
        public long start,ticks;
        public void Begin(){start=Stopwatch.GetTimestamp();}
        public void End(){ticks+=Stopwatch.GetTimestamp()-start;}
    }
    static readonly System.Collections.Generic.List<Stage> stages=new System.Collections.Generic.List<Stage>();
    public static void Start()
    {
        var loop=PlayerLoop.GetCurrentPlayerLoop();
        for(int i=0;i<loop.subSystemList.Length;i++) {
            var group=loop.subSystemList[i];var children=group.subSystemList;
            if(children==null) continue;
            var monitored=new PlayerLoopSystem[3*children.Length];
            for(int j=0;j<children.Length;j++){
                var stage=new Stage{name=children[j].type?.Name ?? group.type.Name};
                stages.Add(stage);
                monitored[3*j]=new PlayerLoopSystem{type=typeof(Stage),updateDelegate=stage.Begin};
                monitored[3*j+1]=children[j];
                monitored[3*j+2]=new PlayerLoopSystem{type=typeof(Stage),updateDelegate=stage.End};
            }
            group.subSystemList=monitored;loop.subSystemList[i]=group;
        }
        PlayerLoop.SetPlayerLoop(loop);
    }
    public static void Sample(bool slow)
    {
        Stage first=null,second=null;
        foreach(var s in stages) {
            if(first==null || s.ticks>first.ticks){second=first;first=s;}
            else if(second==null || s.ticks>second.ticks)second=s;
        }
        if(slow && second!=null)UnityEngine.Debug.Log("FRAME stages "+first.name+"="+(first.ticks*1000/Stopwatch.Frequency)+" "+second.name+"="+(second.ticks*1000/Stopwatch.Frequency));
        foreach(var s in stages)s.ticks=0;
    }
}
