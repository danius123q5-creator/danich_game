using System.Collections.Generic;
using UnityEngine;

public static class ZombieGrid
{
	private const float Cell = 8f;

	private static readonly Dictionary<long, List<Zombie>> cells = new Dictionary<long, List<Zombie>>();

	private static readonly Stack<List<Zombie>> pool = new Stack<List<Zombie>>();

	private static int builtFrame = -1;

	public static int Count
	{
		get
		{
			Ensure();
			int num = 0;
			foreach (KeyValuePair<long, List<Zombie>> cell in cells)
			{
				num += cell.Value.Count;
			}
			return num;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		cells.Clear();
		pool.Clear();
		builtFrame = -1;
	}

	private static long Key(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private static void Ensure()
	{
		if (builtFrame == Time.frameCount)
		{
			return;
		}
		builtFrame = Time.frameCount;
		foreach (KeyValuePair<long, List<Zombie>> cell in cells)
		{
			cell.Value.Clear();
			pool.Push(cell.Value);
		}
		cells.Clear();
		List<Zombie> all = Zombie.All;
		for (int i = 0; i < all.Count; i++)
		{
			Zombie zombie = all[i];
			if (!(zombie == null))
			{
				Vector3 position = zombie.transform.position;
				long key = Key(Mathf.FloorToInt(position.x / 8f), Mathf.FloorToInt(position.z / 8f));
				if (!cells.TryGetValue(key, out var value))
				{
					value = ((pool.Count > 0) ? pool.Pop() : new List<Zombie>(8));
					cells[key] = value;
				}
				value.Add(zombie);
			}
		}
	}

	public static void Near(Vector3 pos, float radius, List<Zombie> into)
	{
		into.Clear();
		Ensure();
		int num = Mathf.FloorToInt((pos.x - radius) / 8f);
		int num2 = Mathf.FloorToInt((pos.x + radius) / 8f);
		int num3 = Mathf.FloorToInt((pos.z - radius) / 8f);
		int num4 = Mathf.FloorToInt((pos.z + radius) / 8f);
		for (int i = num; i <= num2; i++)
		{
			for (int j = num3; j <= num4; j++)
			{
				if (cells.TryGetValue(Key(i, j), out var value))
				{
					into.AddRange(value);
				}
			}
		}
	}
}
