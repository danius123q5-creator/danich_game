using System;
using System.Linq;
using System.IO;
using EngineerDefense.Coop;
using UnityEngine;

internal sealed class DefenseRulesState : IWorldSystem
{
    [Serializable] sealed class Rules
    {
        public int difficulty;
        public bool infinite,hardcore,sandbox,baseLost,established;
        public float designationTime;
        public Vector3 designated;
    }
    public string Key {get{return "defense.flags";}}
    public ushort Schema {get{return 1;}}
    public byte[] Capture()
    {
        return DefenseWorldSystems.Pack(new Rules{difficulty=(int)GameRoot.Difficulty,infinite=GameRoot.Infinite,hardcore=GameRoot.Hardcore,
            sandbox=GameRoot.Sandbox,baseLost=GameRoot.BaseLost,established=Dispenser.BaseEstablished,
            designationTime=AirStrike.DesignatedUntil-Time.time,designated=AirStrike.Designated});
    }
    public Action PrepareRestore(byte[] bytes)
    {
        var v=DefenseWorldSystems.Unpack<Rules>(bytes);
        if(v==null || !Enum.IsDefined(typeof(GameRoot.Diff),v.difficulty) || !DefenseSceneState.Finite(v.designated) || !DefenseSceneState.Finite(v.designationTime))throw new InvalidDataException();
        return ()=>{
            GameRoot.Difficulty=(GameRoot.Diff)v.difficulty;GameRoot.Infinite=v.infinite;GameRoot.Hardcore=v.hardcore;GameRoot.Sandbox=v.sandbox;
            GameRoot.BaseLost=v.baseLost;Dispenser.BaseEstablished=v.established;AirStrike.Designated=v.designated;AirStrike.DesignatedUntil=Time.time+v.designationTime;
        };
    }
}

public partial class PlayerUpgrades
{
    internal static int[] NetworkLevels(){return Tree.Select(b=>b.Level).ToArray();}
    internal static bool ValidLevels(int[] levels)
    {
        if(levels==null || levels.Length!=Tree.Count)return false;
        for(int i=0;i<levels.Length;i++)if(levels[i]<0 || levels[i]>Tree[i].MaxLevel)return false;
        return true;
    }
    internal static void InstallNetworkLevels(int[] levels)
    {
        for(int i=0;i<levels.Length;i++)Tree[i].Level=levels[i];Recalc();
    }
}
