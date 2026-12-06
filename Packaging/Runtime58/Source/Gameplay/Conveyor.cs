using System.Collections.Generic;
using UnityEngine;

public class Conveyor : Buildable
{
	public new static readonly List<Conveyor> All = new List<Conveyor>();

	public const float Link = 9f;

	public const float DirectPickup = 9f;

	private static float lastFlood = -999f;

	public static readonly LinkGraph Graph = new LinkGraph(9f);

	private static readonly HashSet<int> _comps = new HashSet<int>();

	private static int _liveN;

	private static int _liveFrame = -1;

	private static readonly HashSet<Conveyor> _visited = new HashSet<Conveyor>();

	private static readonly Queue<Conveyor> _bfs = new Queue<Conveyor>();

	public bool Live { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetConveyors()
	{
		All.Clear();
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		All.Remove(this);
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

	public static void Flood()
	{
		if (Time.time - lastFlood < 0.25f)
		{
			return;
		}
		lastFlood = Time.time;
		foreach (Conveyor item in All)
		{
			if (item != null)
			{
				item.Live = false;
			}
		}
		Graph.Ensure(All);
		_comps.Clear();
		foreach (IMetalSource item2 in MetalSources.All)
		{
			if (item2 != null && item2.MetalActive && item2.MetalTransform != null)
			{
				Graph.CompsNear(FieldElevatedLogistics.LogicPosition(item2.MetalTransform), 9f, _comps);
			}
		}
		Graph.ForEachIn(_comps, delegate(Buildable b)
		{
			((Conveyor)b).Live = true;
		});
	}

	public static int LiveCount()
	{
		if (_liveFrame == Time.frameCount)
		{
			return _liveN;
		}
		_liveFrame = Time.frameCount;
		Flood();
		int num = 0;
		foreach (Conveyor item in All)
		{
			if (item != null && item.Live)
			{
				num++;
			}
		}
		return _liveN = num;
	}

	public static IMetalSource SupplySource(Vector3 pos)
	{
		IMetalSource metalSource = NearSource(pos, 9f);
		if (metalSource != null)
		{
			return metalSource;
		}
		Flood();
		foreach (Conveyor item in All)
		{
			if (item != null && item.Live && (FieldElevatedLogistics.LogicPosition(item.transform) - pos).sqrMagnitude <= 81f)
			{
				return NearSource(pos, 99999f);
			}
		}
		return null;
	}

	private static IMetalSource NearSource(Vector3 pos, float range)
	{
		IMetalSource result = null;
		float num = range * range;
		foreach (IMetalSource item in MetalSources.All)
		{
			if (item != null && item.MetalActive && !(item.MetalTransform == null))
			{
				float sqrMagnitude = (item.MetalTransform.position - pos).sqrMagnitude;
				if (sqrMagnitude <= num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	public static void CollectStorages(Vector3 pos, List<MetalStorage> into)
	{
		into.Clear();
		Graph.Ensure(All);
		_comps.Clear();
		Graph.CompsNear(pos, 9f, _comps);
		foreach (MetalStorage item in MetalStorage.All)
		{
			if (!(item == null) && !item.Building)
			{
				Vector3 position = item.transform.position;
				if ((position - pos).sqrMagnitude <= 81f || Graph.Touches(position, 9f, _comps))
				{
					into.Add(item);
				}
			}
		}
	}

	public static void CollectSources(Vector3 pos, List<IMetalSource> into)
	{
		into.Clear();
		Graph.Ensure(All);
		_comps.Clear();
		Graph.CompsNear(pos, 9f, _comps);
		foreach (IMetalSource item in MetalSources.All)
		{
			if (item != null && item.MetalActive && !(item.MetalTransform == null))
			{
				Vector3 vector = FieldElevatedLogistics.LogicPosition(item.MetalTransform);
				bool flag = (vector - pos).sqrMagnitude <= 81f;
				if (!flag)
				{
					flag = Graph.Touches(vector, 9f, _comps);
				}
				if (flag)
				{
					into.Add(item);
				}
			}
		}
	}
}
