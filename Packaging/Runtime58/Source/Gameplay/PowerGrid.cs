using System.Collections.Generic;
using UnityEngine;

public static class PowerGrid
{
	public const int GenType = 47;

	public const int PoleType = 48;

	public const int HubType = 49;

	public const float GenRadius = 18f;

	public const float PoleRadius = 16f;

	public const float HubRadius = 32f;

	public const float LinkRange = 30f;

	public const float HubLink = 55f;

	public const int GenOutput = 25;

	public const float HubBonus = 0.3f;

	public const int MaxHubBonus = 3;

	private const float Rebuild = 0.5f;

	private static readonly List<Buildable> nodes = new List<Buildable>();

	private static readonly List<int> comp = new List<int>();

	private static readonly List<int> capacity = new List<int>();

	private static readonly List<int> load = new List<int>();

	private static readonly List<int> idleLoad = new List<int>();

	private static readonly List<int> activeLoad = new List<int>();

	private static float nextBuild;
	internal static void InvalidateNetwork(){nextBuild=float.NegativeInfinity;}

	private static bool anyGenerator;

	private static bool anyOverload;

	public const float DarkGrace = 3f;

	private static readonly List<bool> dark = new List<bool>();

	private static readonly Dictionary<int, float> overSince = new Dictionary<int, float>();

	private static readonly HashSet<int> liveKeys = new HashSet<int>();

	private static bool anyDark;

	private static Buildable _nlNode;

	private static int _nlVal;

	private static float _nlAt = -1f;

	private static readonly HashSet<long> wired = new HashSet<long>();

	public static bool AnyOverload
	{
		get
		{
			Refresh();
			return anyOverload;
		}
	}

	public static bool AnyDark
	{
		get
		{
			Refresh();
			return anyDark;
		}
	}

	public static bool Active
	{
		get
		{
			Refresh();
			return anyGenerator;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Hook()
	{
		nodes.Clear();
		comp.Clear();
		capacity.Clear();
		load.Clear();
		nextBuild = 0f;
		anyGenerator = false;
		anyOverload = false;
		PowerConsumer.PowerSource = (Buildable b) => IsPowered(b);
	}

	public static bool IsGenerator(int type) => type == GenType || type == FieldGameplay.WindTurbineId;
    public static bool IsNode(int type) => IsGenerator(type) || type == PoleType || type == HubType;

    private static float FeedRadius(int type)
	{
		return type switch
		{
			49 => 32f, 
			47 or FieldGameplay.WindTurbineId => 0f, 
			_ => 16f, 
		};
	}

	private static float LinkRadius(int type)
	{
		if (type != 49)
		{
			return 30f;
		}
		return 55f;
	}

	private static int CompAt(Vector3 p)
	{
		p.y = 0f;
		for (int i = 0; i < nodes.Count; i++)
		{
			Buildable buildable = nodes[i];
			if (!(buildable == null) && comp[i] >= 0)
			{
				float num = FeedRadius(buildable.Type);
				Vector3 position = buildable.transform.position;
				position.y = 0f;
				if ((position - p).sqrMagnitude <= num * num)
				{
					return comp[i];
				}
			}
		}
		return -1;
	}

	public static bool IsPowered(Buildable b)
	{
		if (b == null)
		{
			return true;
		}
		Refresh();
		if (!anyGenerator)
		{
			return true;
		}
		int num = CompAt(b.transform.position);
		if (num < 0)
		{
			return false;
		}
		if (capacity[num] <= 0)
		{
			return false;
		}
		if (num < dark.Count)
		{
			return !dark[num];
		}
		return true;
	}

	public static bool StatsAt4(Vector3 p, out int have, out int now, out int idle, out int active)
	{
		Refresh();
		have = (now = (idle = (active = 0)));
		int num = CompAt(p);
		if (num < 0)
		{
			return false;
		}
		have = capacity[num];
		now = load[num];
		idle = idleLoad[num];
		active = activeLoad[num];
		return true;
	}

	public static void Totals(out int now, out int idle, out int active, out int max, out bool anyOver, out bool combatShort)
	{
		Refresh();
		now = (idle = (active = (max = 0)));
		anyOver = false;
		combatShort = false;
		for (int i = 0; i < capacity.Count; i++)
		{
			if (capacity[i] > 0 || load[i] > 0)
			{
				now += load[i];
				idle += idleLoad[i];
				active += activeLoad[i];
				max += capacity[i];
				if (capacity[i] > 0 && load[i] > capacity[i])
				{
					anyOver = true;
				}
				if (activeLoad[i] > capacity[i])
				{
					combatShort = true;
				}
			}
		}
	}

	public static bool StatsAt(Vector3 p, out int have, out int need)
	{
		Refresh();
		have = 0;
		need = 0;
		int num = CompAt(p);
		if (num < 0)
		{
			return false;
		}
		have = capacity[num];
		need = load[num];
		return true;
	}

	public static Buildable FeederAt(Vector3 p)
	{
		Refresh();
		p.y = 0f;
		Buildable result = null;
		float num = float.MaxValue;
		for (int i = 0; i < nodes.Count; i++)
		{
			Buildable buildable = nodes[i];
			if (buildable == null || comp[i] < 0)
			{
				continue;
			}
			float num2 = FeedRadius(buildable.Type);
			if (!(num2 <= 0f))
			{
				Vector3 position = buildable.transform.position;
				position.y = 0f;
				float sqrMagnitude = (position - p).sqrMagnitude;
				if (sqrMagnitude <= num2 * num2 && sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = buildable;
				}
			}
		}
		return result;
	}

	public static int NodeLoad(Buildable node)
	{
		if (node == null)
		{
			return 0;
		}
		if (node == _nlNode && Time.time - _nlAt < 0.5f)
		{
			return _nlVal;
		}
		_nlNode = node;
		_nlAt = Time.time;
		int num = 0;
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.Building)
			{
				PowerConsumer component = item.GetComponent<PowerConsumer>();
				if (!(component == null) && component.ActiveDraw > 0 && !(FeederAt(item.transform.position) != node) && IsPowered(item))
				{
					num += component.Draw;
				}
			}
		}
		_nlVal = num;
		return num;
	}

	public static float LinkRadiusOf(int type)
	{
		if (!IsNode(type))
		{
			return 0f;
		}
		return LinkRadius(type);
	}

	public static float RadiusOf(int type)
	{
		if (!IsNode(type))
		{
			return 0f;
		}
		return FeedRadius(type);
	}

	private static long Pair(int x, int y)
	{
		if (x >= y)
		{
			return ((long)y << 32) | (uint)x;
		}
		return ((long)x << 32) | (uint)y;
	}

	private static int NodeNear(Vector3 p)
	{
		int result = -1;
		float num = 1f;
		for (int i = 0; i < nodes.Count; i++)
		{
			if (!(nodes[i] == null))
			{
				Vector3 vector = nodes[i].transform.position - p;
				vector.y = 0f;
				if (vector.sqrMagnitude < num)
				{
					num = vector.sqrMagnitude;
					result = i;
				}
			}
		}
		return result;
	}

	private static readonly Dictionary<long,float> lengths=new Dictionary<long,float>();
	public static int BilledLoss {get;private set;}
	public static float CableLoss {get; private set;}
	private static void Refresh()
	{
		if (Time.time < nextBuild)
		{
			return;
		}
		nextBuild = Time.time + 0.5f;
		Petroleum.Step();
		CableLoss=0; BilledLoss=0;
		nodes.Clear();
		comp.Clear();
		capacity.Clear();
		load.Clear();
		idleLoad.Clear();
		activeLoad.Clear();
		dark.Clear();
		anyGenerator = false;
		anyOverload = false;
		anyDark = false;
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.Building && IsNode(item.Type))
			{
				nodes.Add(item);
				comp.Add(-1);
				if (IsGenerator(item.Type))
				{
					anyGenerator = true;
				}
			}
		}
		if (nodes.Count==0)
		{
			return;
		}
		wired.Clear();
		lengths.Clear();
		foreach(ZipLine span in ZipLine.All) {
            if(span && span.PowerSpan(out var a,out var b)) {
                int first=NodeNear(a),second=NodeNear(b);
                if(first>=0 && second>=0 && first!=second) { long key=Pair(first,second); wired.Add(key); lengths[key]=Vector3.Distance(a,b); }
            }
        }
        List<int> list = new List<int>();
		int num3 = 0;
		for (int j = 0; j < nodes.Count; j++)
		{
			if (comp[j] >= 0 || nodes[j] == null)
			{
				continue;
			}
			comp[j] = num3;
			list.Clear();
			list.Add(j);
			for (int k = 0; k < list.Count; k++)
			{
				int num4 = list[k];
				Vector3 position = nodes[num4].transform.position;
				position.y = 0f;
				for (int l = 0; l < nodes.Count; l++)
				{
					if (comp[l] < 0 && !(nodes[l] == null))
					{
						Vector3 position2 = nodes[l].transform.position;
						position2.y = 0f;
						float num5 = Mathf.Max(LinkRadius(nodes[num4].Type), LinkRadius(nodes[l].Type));
						if ((position2 - position).sqrMagnitude <= num5 * num5 || wired.Contains(Pair(num4, l)))
						{
							comp[l] = num3;
							list.Add(l);
						}
					}
				}
			}
			num3++;
		}
		for (int m = 0; m < num3; m++)
		{
			capacity.Add(0);
			load.Add(0);
			idleLoad.Add(0);
			activeLoad.Add(0);
		}
		for (int n = 0; n < nodes.Count; n++)
		{
			if (nodes[n] != null && IsGenerator(nodes[n].Type) && comp[n] >= 0)
			{
				if (nodes[n].Type == FieldGameplay.WindTurbineId)
                    capacity[comp[n]] += WindTurbine.OutputWatts;
                else if (Petroleum.Running(nodes[n]))
                    capacity[comp[n]] += GenOutput;
			}
		}
        float[] meters = new float[num3];
        foreach(long edge in wired) {
            int first=(int)(edge>>32), second=(int)edge;
            meters[comp[first]] += lengths[edge];
        }
		if (Achievements.InOrdinaryDefense)
		{
			int[] array2 = (Achievements.HasAward("base-grid") ? null : new int[num3]);
			for (int num8 = 0; num8 < nodes.Count; num8++)
			{
				if (!(nodes[num8] == null) && nodes[num8].Type == 48)
				{
					Achievements.Unlock("base-power");
					int num9 = comp[num8];
					if (array2 != null && num9 >= 0 && capacity[num9] > 0 && ++array2[num9] >= 5)
					{
						Achievements.Unlock("base-grid");
						break;
					}
				}
			}
		}
		foreach (Buildable item2 in Buildable.All)
		{
			if (item2 == null || item2.Building)
			{
				continue;
			}
			PowerConsumer component = item2.GetComponent<PowerConsumer>();
			if (!(component == null) && component.ActiveDraw > 0)
			{
				int num10 = CompAt(item2.transform.position);
				if (num10 >= 0)
				{
					Buildable feeder=FeederAt(item2.transform.position);
                    if(feeder) {
                        Vector3 from=feeder.transform.position + Vector3.up*(feeder.Type==48?ZipLine.AnchorHeight(48):1.4f);
                        Vector3 to=item2.transform.position+Vector3.up*1.4f;
                        if(!(feeder is ZipLine z && z.CableEndsNear(to,.6f))) meters[num10]+=Vector3.Distance(from,to);
                    }
                    load[num10] += component.Draw;
					idleLoad[num10] += component.IdleDraw;
					activeLoad[num10] += component.ActiveDraw;
				}
			}
		}
		for(int c=0;c<meters.Length;c++) {
            float loss=meters[c]*.04f; CableLoss+=loss;
            int budget=Mathf.CeilToInt(loss); BilledLoss+=budget; load[c]+=budget; idleLoad[c]+=budget; activeLoad[c]+=budget;
        }
        for (int num11 = 0; num11 < num3; num11++)
		{
			if (capacity[num11] > 0 && load[num11] > capacity[num11])
			{
				anyOverload = true;
				break;
			}
		}
		int[] array3 = new int[num3];
		for (int num12 = 0; num12 < num3; num12++)
		{
			array3[num12] = int.MaxValue;
		}
		for (int num13 = 0; num13 < nodes.Count; num13++)
		{
			if (nodes[num13] != null && comp[num13] >= 0)
			{
				array3[comp[num13]] = Mathf.Min(array3[comp[num13]], nodes[num13].NetId);
			}
		}
		liveKeys.Clear();
		for (int num14 = 0; num14 < num3; num14++)
		{
			bool flag = false;
			if (capacity[num14] > 0 && load[num14] > capacity[num14])
			{
				if (!overSince.TryGetValue(array3[num14], out var value))
				{
					value = (overSince[array3[num14]] = Time.time);
				}
				flag = Time.time - value >= 3f;
				liveKeys.Add(array3[num14]);
			}
			dark.Add(flag);
			if (flag)
			{
				anyDark = true;
			}
		}
		if (overSince.Count <= liveKeys.Count)
		{
			return;
		}
		List<int> list2 = new List<int>();
		foreach (int key in overSince.Keys)
		{
			if (!liveKeys.Contains(key))
			{
				list2.Add(key);
			}
		}
		foreach (int item3 in list2)
		{
			overSince.Remove(item3);
		}
	}

	public static void AttachNew()
	{
		foreach (Buildable item in Buildable.All)
		{
			if (item != null && !item.Building)
			{
				PowerConsumer.Attach(item);
			}
		}
	}
}
