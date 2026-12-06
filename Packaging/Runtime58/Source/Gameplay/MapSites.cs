using System;
using System.Collections.Generic;
using UnityEngine;

public static class MapSites
{
	public const int Refinery = 0;

	public const int Mine = 1;

	public const int OilDepot = 2;

	public const int MetalDepot = 3;

	private static readonly int[] Count = new int[4] { 5, 6, 5, 5 };

	private const float MinR = 95f;

	private const float Spacing = 48f;

	private static int legacyMap = -1;

	private static readonly List<Vector3> legacyPoints = new List<Vector3>();

	private static int cachedMap = -1;

	private static List<KeyValuePair<int, Vector3>> cachedSites;

	public static IEnumerable<Vector3> InnerRing()
	{
		for (int i = 0; i < 5; i++)
		{
			yield return LegacySite(i);
		}
	}

	public static Vector3 LegacySite(int index)
	{
		if (legacyMap != GameBootstrap.MapVariant || legacyPoints.Count != 5)
		{
			legacyPoints.Clear();
			legacyMap = GameBootstrap.MapVariant;
			float[] array = new float[5] { 90f, 205f, 330f, 150f, 30f };
			for (int i = 0; i < array.Length; i++)
			{
				float f = array[i] * (MathF.PI / 180f);
				float num = ((i < 3) ? 72 : 78);
				legacyPoints.Add(MapLandscape.ResourcePoint(Mathf.Cos(f) * num, Mathf.Sin(f) * num, legacyPoints));
			}
		}
		return legacyPoints[index];
	}

	private static Vector3 Polar(float deg, float r)
	{
		float f = deg * (MathF.PI / 180f);
		float x = Mathf.Cos(f) * r;
		float z = Mathf.Sin(f) * r;
		return MapLandscape.ResourcePoint(x, z);
	}

	public static bool Land(float x, float z, float margin)
	{
		GameBootstrap.MapDef cur = GameBootstrap.Cur;
		if (cur.channel && Mathf.Abs(x - 40f) < 10f + margin)
		{
			return false;
		}
		if (cur.waterPlane == 2)
		{
			float num = Mathf.Max(1f, margin);
			float[] array = new float[2]
			{
				0f - num,
				num
			};
			foreach (float num2 in array)
			{
				float[] array2 = new float[2]
				{
					0f - num,
					num
				};
				foreach (float num3 in array2)
				{
					if (GameBootstrap.Hill(x + num2, z + num3) < cur.water + 0.8f)
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	public static List<KeyValuePair<int, Vector3>> All()
	{
		if (cachedSites != null && cachedMap == GameBootstrap.MapVariant)
		{
			return cachedSites;
		}
		List<KeyValuePair<int, Vector3>> list = new List<KeyValuePair<int, Vector3>>();
		List<Vector3> list2 = new List<Vector3>(InnerRing());
		System.Random random = new System.Random(4747);
		float num = 220f;
		for (int i = 0; i < Count.Length; i++)
		{
			int num2 = 0;
			for (int j = 0; j < 3000; j++)
			{
				if (num2 >= Count[i])
				{
					break;
				}
				float num3 = (float)(random.NextDouble() * 2.0 - 1.0) * num;
				float num4 = (float)(random.NextDouble() * 2.0 - 1.0) * num;
				if (num3 * num3 + num4 * num4 < 9025f || !Land(num3, num4, 6f) || MapLandscape.Reserved(num3, num4, 8f))
				{
					continue;
				}
				Vector3 vector = new Vector3(num3, GameBootstrap.Hill(num3, num4), num4);
				bool flag = true;
				foreach (Vector3 item in list2)
				{
					if (new Vector2(item.x - num3, item.z - num4).sqrMagnitude < 2304f)
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					list2.Add(vector);
					list.Add(new KeyValuePair<int, Vector3>(i, vector));
					num2++;
				}
			}
		}
		cachedMap = GameBootstrap.MapVariant;
		cachedSites = list;
		return list;
	}

	public static List<Vector3> Of(int kind)
	{
		List<Vector3> list = new List<Vector3>();
		foreach (KeyValuePair<int, Vector3> item in All())
		{
			if (item.Key == kind)
			{
				list.Add(item.Value);
			}
		}
		return list;
	}

	public static bool NearAny(float x, float z, float r)
	{
		foreach (Vector3 item in InnerRing())
		{
			if (new Vector2(item.x - x, item.z - z).sqrMagnitude < r * r)
			{
				return true;
			}
		}
		foreach (KeyValuePair<int, Vector3> item2 in All())
		{
			if (new Vector2(item2.Value.x - x, item2.Value.z - z).sqrMagnitude < r * r)
			{
				return true;
			}
		}
		return false;
	}
}
