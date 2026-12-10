using System.Collections.Generic;
using UnityEngine;

public class Conveyor : Buildable
{
	public new static readonly List<Conveyor> All = new List<Conveyor>();

	public const float Link = PlayerController.DragSegment + .85f;

	public const float DirectPickup = 9f;

	private static float lastFlood = -999f;

	public static readonly LinkGraph Graph = new LinkGraph(Link, true);

	private static readonly List<Transform> receivers = new List<Transform>();
    private static int _liveN, _liveFrame = -1;
    internal bool Carrying {get; private set;}
    private int direction = 1;
    private float travel;
    private Transform[] orePieces;
    internal float Travel => travel;
public bool Live { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetConveyors()
	{
		All.Clear(); InvalidateFlow();
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		if (!All.Contains(this))
		{
			All.Add(this); InvalidateFlow();
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		All.Remove(this); InvalidateFlow();
	}

	protected override void Awake()
	{
		BuildCost = 15;
		MaxLevel = 1;
		BuildTime = 1.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 240f;
		Health = MaxHealth;
	}

	    private static void InvalidateFlow()
    {
        lastFlood = -999f; _liveFrame = -1; Graph.Invalidate();
    }

    private static int Port(Transform tr) => Graph.Closest(FieldElevatedLogistics.LogicPosition(tr),DirectPickup);

    public static void Flood()
    {
        if(Time.time>=lastFlood && Time.time-lastFlood<.20f) return;
        lastFlood=Time.time;
        Graph.Ensure(All);
        receivers.Clear();
        foreach(var b in Buildable.All) {
            if(b && !b.Building && !b.BeingMoved && (b is MetalVat || b is OreHub || b is MetalStorage))
                receivers.Add(b.transform);
        }
        foreach(var d in MapDepot.All) if(d && !d.IsOil && d.Opened) receivers.Add(d.transform);
        foreach(var b in All) if(b) { b.Live=false; b.Carrying=false; }
        foreach(var source in MetalSources.All) {
            var tr=source.MetalTransform;
            if(!tr || !(source.MetalActive || (source is MetalDrill drill && drill.IsPuppet && !drill.Building)))continue;
            int inlet=Port(tr);
            if(inlet<0)continue;
            Graph.PathsFrom(inlet);
            foreach(var sink in receivers) {
                if(sink==tr || (source is MetalStorage && sink.GetComponent<MetalStorage>())) continue;
                Graph.TraceTo(Port(sink),FieldElevatedLogistics.LogicPosition(sink),MarkRoute);
            }
            // Preserve the production bonus for all belts supplied by a source.
            poweredComponents.Clear();
            Graph.CompsNear(FieldElevatedLogistics.LogicPosition(tr),DirectPickup,poweredComponents);
            Graph.ForEachIn(poweredComponents,MarkSupplied);
        }
    }
    private static readonly HashSet<int> poweredComponents=new HashSet<int>();
    private static void MarkSupplied(Buildable b) { ((Conveyor)b).Live=true; }
    private static void MarkRoute(Buildable node,Vector3 onward) {
        var b=(Conveyor)node;
        if(!b.Carrying) b.direction=Vector3.Dot(b.transform.forward,onward)<0 ? -1 : 1;
        b.Carrying=true;
    }
    private void LateUpdate()
    {
        if(Building || BeingMoved) return;
        Flood();
        if(!Carrying) return;
        if(orePieces==null) orePieces=ConveyorOre.Create(transform);
        travel=Mathf.Repeat(travel+direction*Time.deltaTime*1.35f,PlayerController.DragSegment);
        for(int i=0;i<orePieces.Length;i++) {
            float z=Mathf.Repeat(travel+i*1.5f,3f)-1.5f;
            orePieces[i].localPosition=new Vector3(i==0 ? -.14f : .1f,.69f,z);
        }
    }
    public static int LiveCount()
    {
        if(_liveFrame==Time.frameCount)return _liveN;
        _liveFrame=Time.frameCount; Flood(); _liveN=0;
        foreach(var b in All) if(b && b.Live)_liveN++;
        return _liveN;
    }
    private static bool SuppliedAt(Vector3 pos,int outlet,Transform source) {
        var point=FieldElevatedLogistics.LogicPosition(source);
        return (point-pos).sqrMagnitude<=DirectPickup*DirectPickup || Graph.Connected(outlet,Port(source));
    }
    public static IMetalSource SupplySource(Vector3 pos) {
        Graph.Ensure(All);
        int outlet=Graph.Closest(pos,DirectPickup);
        IMetalSource best=null;float nearest=float.PositiveInfinity;
        foreach(var src in MetalSources.All) {
            if(!src.MetalTransform || !src.MetalActive || !SuppliedAt(pos,outlet,src.MetalTransform)) continue;
            float d=(src.MetalTransform.position-pos).sqrMagnitude;
            if(d<nearest){nearest=d;best=src;}
        }
        return best;
    }
    public static void CollectStorages(Vector3 pos,List<MetalStorage> into) {
        into.Clear(); Graph.Ensure(All);
        int outlet=Graph.Closest(pos,DirectPickup);
        foreach(var s in MetalStorage.All) if(s && !s.Building && SuppliedAt(pos,outlet,s.transform))into.Add(s);
    }
    public static void CollectSources(Vector3 pos,List<IMetalSource> into) {
        into.Clear(); Graph.Ensure(All);
        int outlet=Graph.Closest(pos,DirectPickup);
        foreach(var s in MetalSources.All) if(s.MetalTransform && s.MetalActive && SuppliedAt(pos,outlet,s.MetalTransform))into.Add(s);
    }
}