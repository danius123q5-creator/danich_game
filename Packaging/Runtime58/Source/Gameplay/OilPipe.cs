using System.Collections.Generic;
using UnityEngine;

public class OilPipe : Buildable
{
	public new static readonly List<OilPipe> All = new List<OilPipe>();

	public const float Link = 4f;

	private static float lastFlood = -999f;

	public static readonly LinkGraph Graph = new LinkGraph(4f);

	private static readonly HashSet<int> _comps = new HashSet<int>();

	private static readonly List<IOilSource> _supply = new List<IOilSource>();

	private static int _liveN;

	private static int _liveFrame = -1;

	private static readonly HashSet<OilPipe> _visited = new HashSet<OilPipe>();

	private static readonly Queue<OilPipe> _bfs = new Queue<OilPipe>();

	public bool Live { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetPipes()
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
		MaxHealth = 220f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
	}

	public static void Flood()
	{
		if (Time.time - lastFlood < 0.25f)
		{
			return;
		}
		lastFlood = Time.time;
		foreach (OilPipe item in All)
		{
			if (item != null)
			{
				item.Live = false;
			}
		}
		Graph.Ensure(All);
		_comps.Clear();
		foreach (IOilSource item2 in OilSources.All)
		{
			if (item2 != null && item2.OilActive && item2.OilTransform != null)
			{
				Graph.CompsNear(FieldElevatedLogistics.LogicPosition(item2.OilTransform), 4f, _comps);
			}
		}
		Graph.ForEachIn(_comps, delegate(Buildable b)
		{
			((OilPipe)b).Live = true;
		});
	}

	public static IOilSource SupplySource(Vector3 pos)
	{
		CollectSources(pos, _supply);
		IOilSource oilSource = null;
		foreach (IOilSource item in _supply)
		{
			if (item != null && item.OilActive)
			{
				if (item is OilHub)
				{
					return item;
				}
				if (oilSource == null)
				{
					oilSource = item;
				}
			}
		}
		return oilSource;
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
		foreach (OilPipe item in All)
		{
			if (item != null && item.Live)
			{
				num++;
			}
		}
		return _liveN = num;
	}

	public static bool PipeNear(Vector3 pos, float radius)
	{
		float num = radius * radius;
		foreach (OilPipe item in All)
		{
			if (item != null && !item.Building && (item.transform.position - pos).sqrMagnitude <= num)
			{
				return true;
			}
		}
		return false;
	}

	private static IOilSource NearSource(Vector3 pos, float range)
	{
		IOilSource result = null;
		float num = range * range;
		foreach (IOilSource item in OilSources.All)
		{
			if (item != null && item.OilActive && !(item.OilTransform == null))
			{
				float sqrMagnitude = (item.OilTransform.position - pos).sqrMagnitude;
				if (sqrMagnitude <= num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	public static void CollectStorages(Vector3 pos, List<OilStorage> into, float selfRadius = 0f)
	{
		into.Clear();
		float num = 4f + selfRadius;
		Graph.Ensure(All);
		_comps.Clear();
		Graph.CompsNear(pos, num, _comps);
		foreach (OilStorage item in OilStorage.All)
		{
			if (!(item == null) && !item.Building)
			{
				Vector3 position = item.transform.position;
				if ((position - pos).sqrMagnitude <= num * num || Graph.Touches(position, num, _comps))
				{
					into.Add(item);
				}
			}
		}
	}

	public static void CollectSources(Vector3 pos, List<IOilSource> into, IOilSource exclude = null, float selfRadius = 0f)
	{
		into.Clear();
		float r = 4f + selfRadius;
		Graph.Ensure(All);
		_comps.Clear();
		Graph.CompsNear(pos, r, _comps);
		foreach (IOilSource item in OilSources.All)
		{
			if (item != null && item.OilActive && !(item.OilTransform == null) && item != exclude)
			{
				Vector3 vector = FieldElevatedLogistics.LogicPosition(item.OilTransform);
				float num = 4f + ((item is OilStorage) ? 4f : 0f);
				bool flag = (vector - pos).sqrMagnitude <= (num + selfRadius) * (num + selfRadius);
				if (!flag)
				{
					flag = Graph.Touches(vector, num, _comps);
				}
				if (flag)
				{
					into.Add(item);
				}
			}
		}
	}
}
