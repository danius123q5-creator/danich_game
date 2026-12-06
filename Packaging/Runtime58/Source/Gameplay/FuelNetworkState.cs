using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

public static partial class Petroleum
{
    [Serializable] internal sealed class NetworkFuel {public int[] running;public float delay;}
    internal static NetworkFuel CaptureNetwork(){return new NetworkFuel{running=running.Where(b=>b && b.NetId>0).Select(b=>b.NetId).OrderBy(id=>id).ToArray(),delay=nextTick-Time.time};}
    internal static void ValidateNetwork(NetworkFuel v,HashSet<int> ids)
    {
        if(v==null || v.running==null || v.running.Length>ids.Count || v.running.Any(id=>!ids.Contains(id)) ||
            float.IsNaN(v.delay) || float.IsInfinity(v.delay))throw new InvalidDataException("Invalid generator list.");
    }
    internal static void RestoreNetwork(NetworkFuel v,Dictionary<int,Buildable> buildings)
    {
        world=GameBootstrap.World;running.Clear();nextRunning.Clear();nextTick=Time.time+v.delay;
        foreach(int id in v.running)running.Add(buildings[id]);
        PowerGrid.InvalidateNetwork();
    }
}
