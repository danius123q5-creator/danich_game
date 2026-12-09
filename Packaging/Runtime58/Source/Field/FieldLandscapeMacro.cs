using UnityEngine;

public sealed class FieldLandscapeMacro : MonoBehaviour
{
	private Texture2D mapTexture;

	private static float Hash(int x, int z, int seed)
	{
		int num = x * 374761393 + z * 668265263 + seed * 69069;
		int num2 = (num ^ (num >>> 13)) * 1274126177;
		return (float)(uint)((num2 ^ (num2 >>> 16)) & 0xFFFF) / 65535f;
	}

	private static float Noise(float x, float z, int seed)
	{
		int num = Mathf.FloorToInt(x);
		int num2 = Mathf.FloorToInt(z);
		float num3 = x - (float)num;
		float num4 = z - (float)num2;
		num3 = num3 * num3 * (3f - 2f * num3);
		num4 = num4 * num4 * (3f - 2f * num4);
		return Mathf.Lerp(Mathf.Lerp(Hash(num, num2, seed), Hash(num + 1, num2, seed), num3), Mathf.Lerp(Hash(num, num2 + 1, seed), Hash(num + 1, num2 + 1, seed), num3), num4);
	}

	private static Color Palette(int map, float moisture, float slope, float patch, float height)
	{
		Color a;
		Color b;
		Color b2;
		switch (map)
		{
		case 0:
			a = new Color(0.23f, 0.37f, 0.32f);
			b = new Color(0.65f, 0.56f, 0.32f);
			b2 = new Color(0.39f, 0.29f, 0.22f);
			break;
		case 1:
			a = new Color(0.4f, 0.6f, 0.28f);
			b = new Color(0.72f, 0.66f, 0.38f);
			b2 = new Color(0.5f, 0.49f, 0.39f);
			break;
		case 2:
			a = new Color(0.43f, 0.45f, 0.46f);
			b = new Color(0.67f, 0.67f, 0.63f);
			b2 = new Color(0.37f, 0.38f, 0.4f);
			break;
		case 3:
			a = new Color(0.56f, 0.4f, 0.22f);
			b = new Color(0.79f, 0.65f, 0.42f);
			b2 = new Color(0.47f, 0.31f, 0.17f);
			break;
		case 4:
			a = new Color(0.74f, 0.83f, 0.92f);
			b = new Color(0.91f, 0.93f, 0.96f);
			b2 = new Color(0.36f, 0.43f, 0.52f);
			break;
		case 5:
			a = new Color(0.55f, 0.28f, 0.17f);
			b = new Color(0.77f, 0.49f, 0.3f);
			b2 = new Color(0.39f, 0.23f, 0.16f);
			break;
		case 6:
			a = new Color(0.37f, 0.55f, 0.37f);
			b = new Color(0.79f, 0.72f, 0.48f);
			b2 = new Color(0.57f, 0.5f, 0.33f);
			break;
		default:
			a = new Color(0.35f, 0.43f, 0.38f);
			b = new Color(0.72f, 0.72f, 0.64f);
			b2 = new Color(0.35f, 0.39f, 0.44f);
			break;
		}
		float t = Mathf.Clamp01(patch * 0.72f + (1f - moisture) * 0.28f);
		Color a2 = Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f,0.88f,t)));
		float num = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.19f, 0.66f, slope)) * (0.56f + 0.35f * patch);
		if (map == 4)
		{
			num *= 0.7f;
		}
		if (map == 7)
		{
			num = Mathf.Clamp01(num + 0.25f * Mathf.InverseLerp(4f, 18f, height));
		}
		if (map == 6)
		{
			a2 = Color.Lerp(a2, new Color(0.76f, 0.69f, 0.47f), Mathf.Clamp01(1f - height) * 0.55f);
		}
		if (map == 5)
		{
			float num2 = 0.5f + 0.5f * Mathf.Sin(height * 1.5f + patch * 3f);
			a2 *= 0.84f + 0.3f * num2;
		}
		if (map == 3)
		{
			a2 *= 0.84f + 0.3f * patch;
		}
		return Color.Lerp(a2, b2, num);
	}

	public static bool ValidRoad(Vector2 a, Vector2 b)
	{
		Vector2 vector = b - a;
		if (!float.IsNaN(vector.x) && !float.IsNaN(vector.y) && !float.IsInfinity(vector.x) && !float.IsInfinity(vector.y))
		{
			return vector.sqrMagnitude > 0.0001f;
		}
		return false;
	}

	public static Texture2D Build(GameObject terrain, int map)
	{
		MeshFilter meshFilter = (terrain ? terrain.GetComponent<MeshFilter>() : null);
		if (!meshFilter || !meshFilter.sharedMesh)
		{
			return null;
		}
		Mesh sharedMesh = meshFilter.sharedMesh;
		Vector3[] vertices = sharedMesh.vertices;
		int num = Mathf.RoundToInt(Mathf.Sqrt(vertices.Length));
		if (num < 2 || num * num != vertices.Length)
		{
			return null;
		}
		Bounds bounds = sharedMesh.bounds;
		float num2 = bounds.size.x / (float)(num - 1);
		float num3 = bounds.size.z / (float)(num - 1);
		if (num2 <= 0f || num3 <= 0f)
		{
			return null;
		}
		Color32[] array = new Color32[262144];
		int num4 = 18241 + map * 3643;
		GameBootstrap.MapDef cur = GameBootstrap.Cur;
		for (int i = 0; i < 512; i++)
		{
			for (int j = 0; j < 512; j++)
			{
				float num5 = (float)j / 511f;
				float num6 = (float)i / 511f;
				float num7 = num5 * (float)(num - 1);
				float num8 = num6 * (float)(num - 1);
				int num9 = Mathf.Min(num - 2, Mathf.FloorToInt(num7));
				int num10 = Mathf.Min(num - 2, Mathf.FloorToInt(num8));
				float t = num7 - (float)num9;
				float t2 = num8 - (float)num10;
				float y = vertices[num10 * num + num9].y;
				float y2 = vertices[num10 * num + num9 + 1].y;
				float y3 = vertices[(num10 + 1) * num + num9].y;
				float y4 = vertices[(num10 + 1) * num + num9 + 1].y;
				float num11 = Mathf.Lerp(Mathf.Lerp(y, y2, t), Mathf.Lerp(y3, y4, t), t2);
				float num12 = Mathf.Lerp(y2 - y, y4 - y3, t2) / num2;
				float num13 = Mathf.Lerp(y3 - y, y4 - y2, t) / num3;
				float slope = Mathf.Sqrt(num12 * num12 + num13 * num13);
				float num14 = Noise(num5 * 8.5f + 13f, num6 * 8.5f + 31f, num4);
				float num15 = Noise(num5 * 31f + 61f, num6 * 31f + 9f, num4 + 17);
				float num16 = Noise(num5 * 93f + 17f, num6 * 93f + 57f, num4 + 47);
				float patch = Mathf.Clamp01(0.6f * num14 + 0.29f * num15 + 0.11f * num16);
				float num17 = bounds.min.x + num5 * bounds.size.x;
				float num18 = Mathf.Clamp01(0.42f + 0.42f * (1f - num14) - 0.15f * num11);
				if (cur.waterPlane != 0)
				{
					float num19 = ((cur.waterPlane == 1) ? Mathf.Max(0f, Mathf.Abs(num17 - 40f) - 10f) : 0f);
					float b = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 2.6f, Mathf.Abs(num11 - cur.water) + num19 * 0.15f));
					num18 = Mathf.Max(num18, b);
				}
				Color color = Palette(map, num18, slope, patch, num11);
				float num20 = 0.92f + 0.16f * num16;
				array[i * 512 + j] = new Color(color.r * num20, color.g * num20, color.b * num20, 1f);
			}
		}
		Texture2D texture2D = new Texture2D(512, 512, TextureFormat.RGB24, mipChain: true)
		{
			name = "Unique terrain moisture and slope map " + map,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 4
		};
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		terrain.AddComponent<FieldLandscapeMacro>().mapTexture = texture2D;
		Debug.Log("FIELD LANDSCAPE MACRO map=" + map + " " + 512 + "x" + 512 + " source=" + num + "x" + num);
		return texture2D;
	}

	private void OnDestroy()
	{
		if ((bool)mapTexture)
		{
			Object.Destroy(mapTexture);
		}
	}
}
