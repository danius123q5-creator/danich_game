using System.Collections.Generic;
using UnityEngine;

public static class MineGrid
{
	private const float Cell = 8f;

	public static readonly List<ProxyMine> All = new List<ProxyMine>();

	private static readonly Dictionary<long, List<ProxyMine>> cells = new Dictionary<long, List<ProxyMine>>();

	private static readonly Stack<List<ProxyMine>> pool = new Stack<List<ProxyMine>>();

	private static bool dirty = true;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		All.Clear();
		cells.Clear();
		pool.Clear();
		dirty = true;
	}

	public static void Poshevelili()
	{
		dirty = true;
	}

	private static long Key(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private static void Ensure()
	{
		if (!dirty)
		{
			return;
		}
		dirty = false;
		foreach (KeyValuePair<long, List<ProxyMine>> cell in cells)
		{
			cell.Value.Clear();
			pool.Push(cell.Value);
		}
		cells.Clear();
		for (int i = 0; i < All.Count; i++)
		{
			ProxyMine proxyMine = All[i];
			if (!(proxyMine == null))
			{
				Vector3 position = proxyMine.transform.position;
				long key = Key(Mathf.FloorToInt(position.x / 8f), Mathf.FloorToInt(position.z / 8f));
				if (!cells.TryGetValue(key, out var value))
				{
					value = ((pool.Count > 0) ? pool.Pop() : new List<ProxyMine>(4));
					cells[key] = value;
				}
				value.Add(proxyMine);
			}
		}
	}

	public static ProxyMine PodNogami(Vector3 pos)
	{
		if (All.Count == 0)
		{
			return null;
		}
		Ensure();
		int num = Mathf.FloorToInt(pos.x / 8f);
		int num2 = Mathf.FloorToInt(pos.z / 8f);
		for (int i = num - 1; i <= num + 1; i++)
		{
			for (int j = num2 - 1; j <= num2 + 1; j++)
			{
				if (!cells.TryGetValue(Key(i, j), out var value))
				{
					continue;
				}
				for (int k = 0; k < value.Count; k++)
				{
					ProxyMine proxyMine = value[k];
					if (!(proxyMine == null) && !proxyMine.Vzorvana && !proxyMine.Building)
					{
						Vector3 vector = proxyMine.transform.position - pos;
						vector.y = 0f;
						if (vector.sqrMagnitude < proxyMine.RadiusSrabatyvaniya * proxyMine.RadiusSrabatyvaniya)
						{
							return proxyMine;
						}
					}
				}
			}
		}
		return null;
	}
}
