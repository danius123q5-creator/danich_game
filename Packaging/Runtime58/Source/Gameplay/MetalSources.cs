using System.Collections.Generic;
using UnityEngine;

public static class MetalSources
{
	public static readonly List<IMetalSource> All = new List<IMetalSource>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		All.Clear();
	}

	public static void Add(IMetalSource s)
	{
		if (s != null && !All.Contains(s))
		{
			All.Add(s);
		}
	}

	public static void Remove(IMetalSource s)
	{
		All.Remove(s);
	}
}
