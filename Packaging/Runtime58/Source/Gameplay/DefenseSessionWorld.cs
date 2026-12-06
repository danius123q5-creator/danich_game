using System;
using EngineerDefense.Coop;
using UnityEngine;

// Pass this world to SteamLobby after loading defense and obtaining the authenticated local Steam ID.
// Both native adapters and custom systems are captured at the same main-thread boundary.
public sealed class DefenseSessionWorld : ICoopWorld
{
    public readonly SharedSimulation Simulation;
    public readonly DefensePlayers Players;
    long originTick;
    double originFixedTime;

    public DefenseSessionWorld(ulong localMember,PlayerController controller,Action<ulong,PlayerCommand> applyInput,Action<bool> authorityChanged)
    {
        Simulation=new SharedSimulation(new WorldCheckpoint(),applyInput,authorityChanged);
        Players=DefenseWorldSystems.Attach(Simulation);
        Players.Bind(localMember,controller);
        originFixedTime=Time.fixedTimeAsDouble;
    }

    public WorldCheckpoint Capture()
    {
        var current=Simulation.Current;
        double elapsed=Math.Max(0,Time.fixedTimeAsDouble-originFixedTime);
        current.Tick=Math.Max(current.Tick,originTick+(long)Math.Round(elapsed/Time.fixedDeltaTime));
        current.Wave=GameManager.Instance.WaveNumber;
        current.WaveTime=GameManager.Instance.PhaseTimeLeft;
        return Simulation.Capture();
    }
    public void Install(WorldCheckpoint state)
    {
        Simulation.Install(state);originTick=state.Tick;originFixedTime=Time.fixedTimeAsDouble;
    }
    public void SetAuthority(bool active)
    {
        if(active){originTick=Simulation.Current.Tick;originFixedTime=Time.fixedTimeAsDouble;}
        Simulation.SetAuthority(active);
    }
    public void ApplyCommand(ulong member,PlayerCommand command){Simulation.ApplyCommand(member,command);}
}
