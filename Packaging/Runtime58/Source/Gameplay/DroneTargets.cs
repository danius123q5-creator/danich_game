using System.Collections.Generic;
using UnityEngine;

public static class DroneTargets
{
	private static readonly HashSet<Zombie> claimed = new HashSet<Zombie>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		claimed.Clear();
	}

	public static bool IsClaimed(Zombie z)
	{
		if (z != null)
		{
			return claimed.Contains(z);
		}
		return false;
	}

	public static void Claim(Zombie z)
	{
		if (z != null)
		{
			claimed.Add(z);
		}
	}

	public static void Release(Zombie z)
	{
		if (z != null)
		{
			claimed.Remove(z);
		}
	}
}
