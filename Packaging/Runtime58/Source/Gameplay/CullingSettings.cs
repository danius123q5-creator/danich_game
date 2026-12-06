using System;
using UnityEngine;

public static class CullingSettings
{
	private static float radius = -1f;

	private static float angle = -1f;

	public static bool Enabled
	{
		get
		{
			return !WorldCuller.Vyklyuchen;
		}
		set
		{
			WorldCuller.Vyklyuchen = !value;
			PlayerPrefs.Save();
		}
	}

	public static float Radius
	{
		get
		{
			if (radius < 0f)
			{
				radius = Mathf.Clamp(PlayerPrefs.GetFloat("cull_radius", 200f), 10f, 1000f);
			}
			return radius;
		}
		set
		{
			radius = Mathf.Clamp(value, 10f, 1000f);
			PlayerPrefs.SetFloat("cull_radius", radius);
		}
	}

	public static float ActiveAngle
	{
		get
		{
			if (angle < 0f)
			{
				angle = Mathf.Clamp(PlayerPrefs.GetFloat("cull_angle", 134f), 30f, 360f);
			}
			return angle;
		}
		set
		{
			angle = Mathf.Clamp(value, 30f, 360f);
			PlayerPrefs.SetFloat("cull_angle", angle);
		}
	}

	public static float BlindAngle
	{
		get
		{
			return 360f - ActiveAngle;
		}
		set
		{
			ActiveAngle = 360f - value;
		}
	}

	public static float Cosine => Mathf.Cos(ActiveAngle * 0.5f * (MathF.PI / 180f));

	public static float ReturnCosine => Mathf.Cos(Mathf.Min(180f, ActiveAngle * 0.5f + 3f) * (MathF.PI / 180f));

	public static bool InRange(Vector3 from, Vector3 position)
	{
		if (Enabled)
		{
			return (position - from).sqrMagnitude <= Radius * Radius;
		}
		return true;
	}
}
