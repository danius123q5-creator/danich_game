using System;
using System.Collections.Generic;
using UnityEngine;
using EngineerDefense.CivilUtilities;

public sealed class PetroleumBuilding : Buildable
{
    protected override void Awake()
    {
        MaxLevel = 1;
        BuildTime = 2f;
        base.Awake();
    }
    protected override void ApplyLevel() { Health = MaxHealth = Type == Petroleum.Pipe ? 220f : 650f; }
    public override string ExtraLabel => Type == Petroleum.Pipe || Type == Petroleum.Doser ? null :
        Lang.T("Бензин ", "Petrol ") + Mathf.FloorToInt(PetrolStock) + "/" + Petroleum.Capacity(Type);
}

public static partial class Petroleum
{
    public const int Processor = 59, Tank = 60, Pipe = 61, Doser = 28, Generator = 47;
    public const int Output = 25, Draw = 7, GeneratorSlots = 12;
    private static readonly List<Buildable> nearby = new List<Buildable>();
    private static readonly List<IOilSource> sources = new List<IOilSource>();
    private static readonly HashSet<Buildable> visited = new HashSet<Buildable>();
    private static readonly Queue<Buildable> pending = new Queue<Buildable>();
    private static readonly List<Buildable> cluster = new List<Buildable>();
    private static readonly List<Buildable> tanks = new List<Buildable>();
    private static readonly HashSet<Buildable> running = new HashSet<Buildable>();
    private static readonly HashSet<Buildable> nextRunning = new HashSet<Buildable>();
    private static Transform world;
    private static float nextTick;
    public static int Capacity(int type) { return type == Tank ? 8000 : 120; }
    public static bool Running(Buildable b) { return running.Contains(b); }
    public static int PocketMax => PlayerController.ResourceLimit(500);
    private static bool Terminal(int type) { return type == Doser || type == Generator; }
    private static bool ConnectedKind(int type) { return Terminal(type) || type == Pipe || type == Tank || type == Processor; }

    // Called before the electrical graph is rebuilt. Production uses the preceding
    // power sample, so fuel production never recursively rebuilds the electrical graph.
    public static void Step(Func<Buildable,bool> powered)
    {
        if (world != GameBootstrap.World) { world = GameBootstrap.World; running.Clear(); nextTick = 0; }
        if (Time.time < nextTick) return;
        nextTick = Time.time + 1f;
        visited.Clear(); nextRunning.Clear();
        foreach (Buildable b in Buildable.All)
        {
            if (!Usable(b) || b.Type != Pipe || !visited.Add(b)) continue;
            cluster.Clear(); tanks.Clear(); pending.Enqueue(b);
            while (pending.Count > 0)
            {
                Buildable here = pending.Dequeue();
                cluster.Add(here);
                if (Terminal(here.Type)) continue;
                Buildable.QueryNear(here.transform.position, 5f, nearby);
                foreach (Buildable other in nearby)
                {
                    if (!Usable(other) || !ConnectedKind(other.Type) || other.Team != here.Team ||
                        (other.Type != Pipe && here.Type != Pipe) || visited.Contains(other)) continue;
                    Vector3 delta = other.transform.position - here.transform.position;
                    // Vertical transitions are permitted between adjacent pipe ends.
                    if (Mathf.Abs(delta.y) > 7f || delta.x*delta.x + delta.z*delta.z > 16f) continue;
                    visited.Add(other); pending.Enqueue(other);
                }
            }
            cluster.Sort((a,b2) => a.NetId.CompareTo(b2.NetId));
            int slots = 0;
            float space = 0;
            foreach (Buildable node in cluster)
            {
                if (node.Type == Processor) slots += GeneratorSlots;
                if (node.Type != Processor && node.Type != Tank) continue;
                tanks.Add(node); space += Capacity(node.Type) - node.PetrolStock;
            }
            foreach (Buildable station in cluster)
            {
                if (station.Type != Processor || space < .001f || !powered(station)) continue;
                float made = Refine(station, Mathf.Min(space,12f));
                space -= made;
                foreach (Buildable tank in tanks)
                {
                    float add = Mathf.Min(made, Capacity(tank.Type) - tank.PetrolStock);
                    tank.PetrolStock += add; made -= add;
                    if (made <= 0) break;
                }
            }
            foreach (Buildable gen in cluster)
            {
                if (gen.Type != Generator || slots <= 0) continue;
                if (gen.PetrolStock < 1 && Available() >= 1) gen.PetrolStock += Take(1);
                if (gen.PetrolStock < 1) continue;
                gen.PetrolStock -= 1; slots--; nextRunning.Add(gen);
            }
            foreach (Buildable doser in cluster)
            {
                if (doser.Type != Doser) continue;
                foreach (PlayerController player in PlayerController.All)
                {
                    if (!player || player.IsDead || (player.transform.position-doser.transform.position).sqrMagnitude > 25f) continue;
                    int give = Mathf.Min(25, PocketMax-player.Petrol, Mathf.FloorToInt(Available()));
                    if (give > 0) player.Petrol += Mathf.RoundToInt(Take(give));
                }
            }
        }
        int stopped = 0;
        foreach (Buildable gen in running) if (Usable(gen) && !nextRunning.Contains(gen)) stopped++;
        if (stopped > 0 && PlayerController.Me) PlayerController.Me.Toast(Lang.T(
            $"Остановлено генераторов: {stopped}. Проверь бензин, трубы и лимит станций.",
            $"Generators stopped: {stopped}. Check petrol, pipes and processor capacity."));
        running.Clear(); running.UnionWith(nextRunning);
    }

    private static bool Usable(Buildable b) { return b && !b.Building && !b.IsPuppet && !b.BeingMoved && b.Health > 0; }
    private static float Available() { float sum=0; foreach(var tank in tanks) sum += tank.PetrolStock; return sum; }
    private static float Take(float want)
    {
        float left=want;
        foreach(var tank in tanks) { float amount=Mathf.Min(left,tank.PetrolStock); tank.PetrolStock-=amount; left-=amount; if(left<=0)break; }
        return want-left;
    }
    private static float Refine(Buildable station,float limit)
    {
        var pos=station.transform.position;
        // Query native crude-oil pipes only. A nearby well alone cannot feed a station.
        Buildable.QueryNear(pos,4f,nearby);
        float made=0;
        foreach(var b in nearby)
        {
            if (!(b is OilPipe) || !Usable(b)) continue;
            var p=FieldElevatedSupport.LogicalPosition(b.transform);
            if ((p-pos).sqrMagnitude>16) continue;
            OilPipe.CollectSources(p,sources);
            foreach(var source in sources)
            {
                if (source!=null && source.OilActive) made+=source.DrawOil(limit-made);
                if(made >= limit) return made;
            }
        }
        return made;
    }
    private static CivilFuelVisuals visuals;
    public static GameObject Model(int type)
    {
        if(visuals==null) visuals=new CivilFuelVisuals(0);
        if(type==Processor) return visuals.CreateProcessingStation(null,Vector3.zero);
        if(type==Tank) return visuals.CreatePetrolStorage(null,Vector3.zero);
        if(type==Doser) return visuals.CreateDispenser(null,Vector3.zero);
        var pipe=visuals.CreateRoute(null,new []{Vector3.back*1.5f,Vector3.forward*1.5f},CivilRouteKind.Petrol,false);
        pipe.name="PetrolPipeModel"; return pipe;
    }
}

