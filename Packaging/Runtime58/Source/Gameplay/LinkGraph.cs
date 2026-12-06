using System;
using System.Collections.Generic;
using UnityEngine;

public class LinkGraph
{
	private readonly float link;

	private readonly List<Vector3> pos = new List<Vector3>();

	private readonly List<int> comp = new List<int>();

	private readonly List<Buildable> items = new List<Buildable>();

	private readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();

	private readonly List<int> parent = new List<int>();

	private float builtAt = -999f;

	private int builtCount = -1;

	private int builtReady = -1;

	public LinkGraph(float link)
	{
		this.link = link;
	}

	private long Key(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private int Cx(float v)
	{
		return Mathf.FloorToInt(v / link);
	}

	private int Find(int i)
	{
		while (parent[i] != i)
		{
			parent[i] = parent[parent[i]];
			i = parent[i];
		}
		return i;
	}

	public void Ensure<T>(List<T> list) where T : Buildable
	{
		int num = 0;
		foreach (T item in list)
		{
			if (item != null && !item.Building)
			{
				num++;
			}
		}
		if (list.Count == builtCount && num == builtReady && Time.time - builtAt < 1f)
		{
			return;
		}
		builtCount = list.Count;
		builtReady = num;
		builtAt = Time.time;
		pos.Clear();
		comp.Clear();
		items.Clear();
		parent.Clear();
		foreach (KeyValuePair<long, List<int>> cell in cells)
		{
			cell.Value.Clear();
		}
		foreach (T item2 in list)
		{
			if (!(item2 == null) && !item2.Building)
			{
				int count = items.Count;
				items.Add(item2);
				pos.Add(FieldElevatedLogistics.LogicPosition(item2.transform));
				parent.Add(count);
				comp.Add(count);
				long key = Key(Cx(pos[count].x), Cx(pos[count].z));
				if (!cells.TryGetValue(key, out var value))
				{
					value = (cells[key] = new List<int>());
				}
				value.Add(count);
			}
		}
		float num2 = link * link;
		for (int i = 0; i < items.Count; i++)
		{
			int num3 = Cx(pos[i].x);
			int num4 = Cx(pos[i].z);
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (!cells.TryGetValue(Key(num3 + j, num4 + k), out var value2))
					{
						continue;
					}
					foreach (int item3 in value2)
					{
						if (item3 > i && (pos[item3] - pos[i]).sqrMagnitude <= num2)
						{
							int num5 = Find(i);
							int num6 = Find(item3);
							if (num5 != num6)
							{
								parent[num5] = num6;
							}
						}
					}
				}
			}
		}
		for (int l = 0; l < items.Count; l++)
		{
			comp[l] = Find(l);
		}
	}

	public void CompsNear(Vector3 p, float r, HashSet<int> into)
	{
		int num = Mathf.CeilToInt(r / link);
		int num2 = Cx(p.x);
		int num3 = Cx(p.z);
		float num4 = r * r;
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num; j <= num; j++)
			{
				if (!cells.TryGetValue(Key(num2 + i, num3 + j), out var value))
				{
					continue;
				}
				foreach (int item in value)
				{
					if ((pos[item] - p).sqrMagnitude <= num4)
					{
						into.Add(comp[item]);
					}
				}
			}
		}
	}

	public bool Touches(Vector3 p, float r, HashSet<int> comps)
	{
		if (comps.Count == 0)
		{
			return false;
		}
		int num = Mathf.CeilToInt(r / link);
		int num2 = Cx(p.x);
		int num3 = Cx(p.z);
		float num4 = r * r;
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num; j <= num; j++)
			{
				if (!cells.TryGetValue(Key(num2 + i, num3 + j), out var value))
				{
					continue;
				}
				foreach (int item in value)
				{
					if (comps.Contains(comp[item]) && (pos[item] - p).sqrMagnitude <= num4)
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public void ForEachIn(HashSet<int> comps, Action<Buildable> act)
	{
		for (int i = 0; i < items.Count; i++)
		{
			if (comps.Contains(comp[i]) && items[i] != null)
			{
				act(items[i]);
			}
		}
	}
}
