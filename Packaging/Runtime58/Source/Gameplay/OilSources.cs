using System.Collections.Generic;
using UnityEngine;

public static class OilSources
{
	public static readonly List<IOilSource> All = new List<IOilSource>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		All.Clear();
	}

	public static void Add(IOilSource s)
	{
		if (s != null && !All.Contains(s))
		{
			All.Add(s);
		}
	}

	public static void Remove(IOilSource s)
	{
		All.Remove(s);
	}
}
