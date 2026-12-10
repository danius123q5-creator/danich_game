using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class FieldTerrainVegetation : MonoBehaviour
{
	private struct RoadTri
	{
		public Vector2 a;

		public Vector2 b;

		public Vector2 c;

		public RoadTri(Vector2 a, Vector2 b, Vector2 c)
		{
			this.a = a;
			this.b = b;
			this.c = c;
		}

		private static float Cross(Vector2 a, Vector2 b, Vector2 p)
		{
			return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
		}

		public bool Contains(Vector2 p)
		{
			float num = Cross(a, b, p);
			float num2 = Cross(b, c, p);
			float num3 = Cross(c, a, p);
			if (!(num >= 0f) || !(num2 >= 0f) || !(num3 >= 0f))
			{
				if (num <= 0f && num2 <= 0f)
				{
					return num3 <= 0f;
				}
				return false;
			}
			return true;
		}
	}

	private class Chunk
	{
		public GameObject root;

		public Mesh mesh;

		public MeshRenderer renderer;

		public int blades;

		public int pebbles;

		public int shrubs;

		public int outcrops;
	}

	private const int Cell = 12;

	private const int Radius = 2;

	public static readonly bool Disabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-realism-old") >= 0;

	private static Transform roadWorld;

	private static readonly Dictionary<Vector2Int, List<RoadTri>> roads = new Dictionary<Vector2Int, List<RoadTri>>();

	private readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();

	private readonly List<Vector2Int> remove = new List<Vector2Int>();

	private Collider ground;

	private Material material;

	private Texture2D palette;

	private int biome;

	private bool thermalHidden;

	private float lastNight = -1f;

	public int BladeCount { get; private set; }

	public int PebbleCount { get; private set; }

	public int ShrubCount { get; private set; }

	public int OutcropCount { get; private set; }

	public int ChunkCount => chunks.Count;

	public int RenderableChunkCount
	{
		get
		{
			int num = 0;
			foreach (Chunk value in chunks.Values)
			{
				if ((bool)value.renderer && value.renderer.enabled && value.root.activeInHierarchy)
				{
					num++;
				}
			}
			return num;
		}
	}

	public int VisibleChunkCount
	{
		get
		{
			int num = 0;
			foreach (Chunk value in chunks.Values)
			{
				if ((bool)value.renderer && value.renderer.enabled && value.root.activeInHierarchy && !value.renderer.forceRenderingOff)
				{
					num++;
				}
			}
			return num;
		}
	}

	public int VisibleBladeCount
	{
		get
		{
			int num = 0;
			foreach (Chunk value in chunks.Values)
			{
				if ((bool)value.renderer && value.renderer.enabled && value.root.activeInHierarchy && !value.renderer.forceRenderingOff)
				{
					num += value.blades;
				}
			}
			return num;
		}
	}

	private static Vector2Int Key(float x, float z)
	{
		return new Vector2Int(Mathf.FloorToInt(x / 12f), Mathf.FloorToInt(z / 12f));
	}

	private static void EnsureWorld()
	{
		if (roadWorld != GameBootstrap.World)
		{
			roadWorld = GameBootstrap.World;
			roads.Clear();
		}
	}

	private static bool Finite(Vector3 p)
	{
		if (!float.IsNaN(p.x) && !float.IsNaN(p.z) && !float.IsInfinity(p.x))
		{
			return !float.IsInfinity(p.z);
		}
		return false;
	}

	public static void RegisterRoad(GameObject road)
	{
		if (!road || Disabled || FieldCinematography.LegacyLight)
		{
			return;
		}
		EnsureWorld();
		MeshFilter component = road.GetComponent<MeshFilter>();
		if (!component || !component.sharedMesh)
		{
			return;
		}
		Vector3[] vertices = component.sharedMesh.vertices;
		int[] triangles = component.sharedMesh.triangles;
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			Vector3 p = road.transform.TransformPoint(vertices[triangles[i]]);
			Vector3 p2 = road.transform.TransformPoint(vertices[triangles[i + 1]]);
			Vector3 p3 = road.transform.TransformPoint(vertices[triangles[i + 2]]);
			if (!Finite(p) || !Finite(p2) || !Finite(p3))
			{
				continue;
			}
			Vector2Int vector2Int = Key(Mathf.Min(p.x, p2.x, p3.x), Mathf.Min(p.z, p2.z, p3.z));
			Vector2Int vector2Int2 = Key(Mathf.Max(p.x, p2.x, p3.x), Mathf.Max(p.z, p2.z, p3.z));
			if (vector2Int2.x - vector2Int.x > 12 || vector2Int2.y - vector2Int.y > 12)
			{
				continue;
			}
			RoadTri item = new RoadTri(new Vector2(p.x, p.z), new Vector2(p2.x, p2.z), new Vector2(p3.x, p3.z));
			for (int j = vector2Int.y; j <= vector2Int2.y; j++)
			{
				for (int k = vector2Int.x; k <= vector2Int2.x; k++)
				{
					Vector2Int key = new Vector2Int(k, j);
					if (!roads.TryGetValue(key, out var value))
					{
						roads.Add(key, value = new List<RoadTri>());
					}
					value.Add(item);
				}
			}
		}
	}

	private static bool OnRoad(Vector3 p)
	{
		if (!roads.TryGetValue(Key(p.x, p.z), out var value))
		{
			return false;
		}
		Vector2 p2 = new Vector2(p.x, p.z);
		foreach (RoadTri item in value)
		{
			if (item.Contains(p2))
			{
				return true;
			}
		}
		return false;
	}

	public static void Attach(GameObject terrain, int biome)
	{
		if ((bool)terrain && !Disabled && !FieldCinematography.LegacyLight)
		{
			EnsureWorld();
			FieldTerrainVegetation fieldTerrainVegetation = terrain.GetComponent<FieldTerrainVegetation>();
			if (!fieldTerrainVegetation)
			{
				fieldTerrainVegetation = terrain.AddComponent<FieldTerrainVegetation>();
			}
			fieldTerrainVegetation.biome = biome;
		}
	}

	private void Awake()
	{
		ground = GetComponent<Collider>();
	}

	private void MakeMaterial()
	{
		Shader shader = GameBootstrap.StdShader();
		if (!shader || !shader.isSupported)
		{
			return;
		}
		material = new Material(shader)
		{
			name = "Field572/3D meadow cover",
			enableInstancing = true
		};
		if (biome == 3 || biome == 5)
		{
			_ = 1;
		}
		else
			_ = biome == 7;
		Color a = ((biome == 7) ? new Color(0.22f, 0.25f, 0.13f) : ((biome == 3) ? new Color(0.34f, 0.23f, 0.11f) : ((biome == 5) ? new Color(0.31f, 0.17f, 0.08f) : ((biome == 6) ? new Color(0.12f, 0.3f, 0.13f) : new Color(0.11f, 0.23f, 0.055f)))));
		Color b = ((biome == 7) ? new Color(0.46f, 0.47f, 0.27f) : ((biome == 3) ? new Color(0.78f, 0.6f, 0.26f) : ((biome == 5) ? new Color(0.65f, 0.39f, 0.18f) : ((biome == 6) ? new Color(0.48f, 0.67f, 0.34f) : ((biome == 1) ? new Color(0.55f, 0.72f, 0.23f) : new Color(0.34f, 0.55f, 0.22f))))));
		palette = new Texture2D(64, 64, TextureFormat.RGB24, mipChain: true)
		{
			name = "Grass blade colour palette",
			wrapMode = TextureWrapMode.Clamp,
			filterMode = FilterMode.Bilinear
		};
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float t = (float)i / 63f;
				float num = 0.73f + 0.32f * Mathf.PerlinNoise((float)j * 0.13f, 12.1f);
				if (j < 45)
				{
					palette.SetPixel(j, i, Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)) * num);
					continue;
				}
				Color color = ((biome == 3) ? new Color(0.71f, 0.52f, 0.28f) : ((biome == 4) ? new Color(0.86f, 0.92f, 0.97f) : ((biome == 5) ? new Color(0.63f, 0.34f, 0.2f) : ((biome == 7) ? new Color(0.48f, 0.51f, 0.55f) : ((biome == 6) ? new Color(0.75f, 0.68f, 0.48f) : ((biome == 2) ? new Color(0.52f, 0.53f, 0.53f) : new Color(0.35f, 0.34f, 0.27f)))))));
				float num2 = 0.57f + 0.58f * Mathf.SmoothStep(0f, 1f, t) + 0.07f * Mathf.PerlinNoise((float)j * 0.31f, (float)i * 0.31f);
				palette.SetPixel(j, i, color * (num2 * num));
			}
		}
		palette.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		material.mainTexture = palette;
		if (material.HasProperty("_BaseMap"))
		{
			material.SetTexture("_BaseMap", palette);
		}
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.07f);
		}
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", 0f);
		}
	}

	private static float Next(System.Random r)
	{
		return (float)r.NextDouble();
	}

	private static void Blade(List<Vector3> verts, List<Vector3> normals, List<Vector2> uv, List<int> tris, Vector3 p, float height, float width, float angle, float hue, float bend)
	{
		Vector3 vector = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
		Vector3 vector2 = new Vector3(0f - vector.z, 0f, vector.x) * width;
		Vector3 vector3 = p + Vector3.up * (height * 0.56f) + vector * (height * bend * 0.22f);
		Vector3 item = p + Vector3.up * height + vector * (height * bend * 0.72f);
		Vector3 normalized = (Vector3.up + vector * 0.32f).normalized;
		int count = verts.Count;
		verts.Add(p - vector2);
		verts.Add(p + vector2);
		verts.Add(vector3 - vector2 * 0.54f);
		verts.Add(vector3 + vector2 * 0.54f);
		verts.Add(item);
		normals.Add(normalized);
		normals.Add(normalized);
		normals.Add(normalized);
		normals.Add(normalized);
		normals.Add(normalized);
		hue = 0.02f + 0.64f * hue;
		uv.Add(new Vector2(hue, 0f));
		uv.Add(new Vector2(hue, 0f));
		uv.Add(new Vector2(hue, 0.56f));
		uv.Add(new Vector2(hue, 0.56f));
		uv.Add(new Vector2(hue, 1f));
		tris.AddRange(new int[18]
		{
			count,
			count + 2,
			count + 1,
			count + 1,
			count + 2,
			count + 3,
			count + 2,
			count + 4,
			count + 3,
			count,
			count + 1,
			count + 2,
			count + 1,
			count + 3,
			count + 2,
			count + 2,
			count + 3,
			count + 4
		});
	}

	private static void RockFace(List<Vector3> verts, List<Vector3> normals, List<Vector2> uv, List<int> tris, Vector3 a, Vector3 b, Vector3 c, float hue, float y0, float y1, float y2)
	{
		Vector3 normalized = Vector3.Cross(b - a, c - a).normalized;
		if (!(normalized.sqrMagnitude < 0.5f))
		{
			int count = verts.Count;
			verts.Add(a);
			verts.Add(b);
			verts.Add(c);
			normals.Add(normalized);
			normals.Add(normalized);
			normals.Add(normalized);
			uv.Add(new Vector2(hue, y0));
			uv.Add(new Vector2(hue, y1));
			uv.Add(new Vector2(hue, y2));
			tris.Add(count);
			tris.Add(count + 1);
			tris.Add(count + 2);
		}
	}

	private static void Pebble(List<Vector3> verts, List<Vector3> normals, List<Vector2> uv, List<int> tris, Vector3 p, Vector3 normal, float width, float height, System.Random r)
	{
		Vector3[] array = new Vector3[6];
		Vector3[] array2 = new Vector3[6];
		float num = Next(r) * MathF.PI * 2f;
		float hue = 0.75f + 0.22f * Next(r);
		Quaternion quaternion = Quaternion.FromToRotation(Vector3.up, normal);
		float num2 = 0.62f + 0.68f * Next(r);
		for (int i = 0; i < 6; i++)
		{
			float f = num + (float)i * MathF.PI * 2f / 6f;
			float num3 = width * (0.7f + 0.3f * Next(r));
			Vector3 vector = new Vector3(Mathf.Cos(f) * num3, 0f, Mathf.Sin(f) * num3 * num2);
			array[i] = p + quaternion * (vector - Vector3.up * 0.025f);
			array2[i] = p + quaternion * (vector * (0.54f + 0.19f * Next(r)) + Vector3.up * height * (0.5f + 0.2f * Next(r)));
		}
		Vector3 b = p + quaternion * new Vector3((Next(r) - 0.5f) * width * 0.54f, height, (Next(r) - 0.5f) * width * 0.46f);
		for (int j = 0; j < 6; j++)
		{
			int num4 = (j + 1) % 6;
			RockFace(verts, normals, uv, tris, array[j], array2[j], array[num4], hue, 0.1f, 0.57f, 0.12f);
			RockFace(verts, normals, uv, tris, array[num4], array2[j], array2[num4], hue, 0.12f, 0.57f, 0.61f);
			RockFace(verts, normals, uv, tris, array2[j], b, array2[num4], hue, 0.57f, 0.94f, 0.61f);
		}
	}

	private static void BushLeaf(List<Vector3> verts, List<Vector3> normals, List<Vector2> uv, List<int> tris, Vector3 p, Vector3 direction, float length, float width, float tone)
	{
		Vector3 vector = direction.normalized * length;
		Vector3 vector2 = Vector3.Cross(direction, Vector3.up).normalized * width;
		Vector3 normalized = (Vector3.up + direction * 0.28f).normalized;
		int count = verts.Count;
		verts.Add(p - vector * 0.42f);
		verts.Add(p + vector * 0.08f - vector2 * 0.48f);
		verts.Add(p + vector * 0.52f);
		verts.Add(p + vector * 0.06f + vector2 * 0.48f);
		verts.Add(p + Vector3.up * width * 0.1f);
		for (int i = 0; i < 5; i++)
		{
			normals.Add(normalized);
		}
		float x = 0.05f + 0.55f * tone;
		uv.Add(new Vector2(x, 0.22f));
		uv.Add(new Vector2(x, 0.57f));
		uv.Add(new Vector2(x, 0.83f));
		uv.Add(new Vector2(x, 0.57f));
		uv.Add(new Vector2(x, 0.72f));
		for (int j = 0; j < 4; j++)
		{
			tris.Add(count + j);
			tris.Add(count + (j + 1) % 4);
			tris.Add(count + 4);
			tris.Add(count + j);
			tris.Add(count + 4);
			tris.Add(count + (j + 1) % 4);
		}
	}

	private static void Shrub(List<Vector3> verts, List<Vector3> normals, List<Vector2> uv, List<int> tris, Vector3 p, float size, System.Random random)
	{
		float num = Next(random) * MathF.PI * 2f;
		for (int i = 0; i < 34; i++)
		{
			float f = num + (float)i * 2.39996f;
			float num2 = Mathf.Sqrt(Next(random)) * size;
			float y = size * (0.17f + 0.58f * Mathf.Sqrt(Mathf.Clamp01(1f - num2 * num2 / (size * size))));
			Vector3 normalized = new Vector3(Mathf.Cos(f), 0.2f + Next(random) * 0.48f, Mathf.Sin(f)).normalized;
			Vector3 p2 = p + new Vector3(Mathf.Cos(f) * num2, y, Mathf.Sin(f) * num2 * 0.84f);
			float length = 0.11f + 0.12f * Next(random);
			BushLeaf(verts, normals, uv, tris, p2, normalized, length, 0.06f + 0.08f * Next(random), Next(random));
		}
	}

	private bool GroundPoint(float x, float z, out RaycastHit hit)
	{
		if (!ground.Raycast(new Ray(new Vector3(x, 250f, z), Vector3.down), out hit, 500f) || hit.normal.y < 0.48f)
		{
			return false;
		}
		Vector3 point = hit.point;
		if ((biome == 6 && point.y < 0.55f) || FieldForest.UnderWater(point) || OnRoad(point))
		{
			return false;
		}
		if (Physics.Raycast(point + Vector3.up * 2.2f, Vector3.down, out var hitInfo, 2.3f, -1, QueryTriggerInteraction.Ignore) && hitInfo.collider != ground)
		{
			return false;
		}
		return true;
	}

	private Chunk MakeChunk(Vector2Int key)
	{
		System.Random r = new System.Random((key.x * 73856093) ^ (key.y * 19349663) ^ 0xDFCB);
		Vector3 vector = new Vector3(key.x * 12, 0f, key.y * 12);
		List<Vector3> list = new List<Vector3>(9000);
		List<Vector3> normals = new List<Vector3>(9000);
		List<Vector2> list2 = new List<Vector2>(9000);
		List<int> list3 = new List<int>(27000);
		bool flag = biome == 3 || biome == 5 || biome == 7;
		int num = ((biome != 2 && biome != 4) ? ((biome == 7) ? 170 : ((biome == 3) ? 55 : ((biome == 5) ? 65 : ((biome == 6) ? 540 : ((biome == 1) ? 850 : 750))))) : 0);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		for (int i = 0; i < num; i++)
		{
			float num6 = vector.x + Next(r) * 12f;
			float num7 = vector.z + Next(r) * 12f;
			float num8 = Mathf.PerlinNoise(num6 * 0.16f + 54f, num7 * 0.16f + 31f);
			if (!(Next(r) > (flag ? (0.3f + 0.38f * num8) : (0.45f + 0.54f * num8))) && GroundPoint(num6, num7, out var hit))
			{
				Vector3 point = hit.point;
				float num9 = (flag ? 0.08f : 0.12f) + Next(r) * (flag ? 0.12f : 0.15f);
				int num10 = (flag ? 4 : 10);
				for (int j = 0; j < num10; j++)
				{
					float num11 = Next(r) * MathF.PI * 2f;
					Vector3 p = point - vector + new Vector3(Mathf.Cos(num11) * Next(r) * 0.22f, 0.014f, Mathf.Sin(num11) * Next(r) * 0.22f);
					Blade(list, normals, list2, list3, p, num9 * (0.76f + Next(r) * 0.64f), 0.005f + Next(r) * 0.008f, num11, Next(r), 0.32f + Next(r) * 0.4f);
					num2++;
				}
			}
		}
		System.Random r2 = new System.Random((key.x * 83492791) ^ (key.y * 297121507) ^ (biome * 1019) ^ 0x10693);
		int num12 = ((biome == 7 || biome == 5) ? 68 : ((biome == 2) ? 48 : ((biome == 4 || biome == 3) ? 22 : 34)));
		for (int k = 0; k < num12; k++)
		{
			float num13 = vector.x + Next(r2) * 12f;
			float num14 = vector.z + Next(r2) * 12f;
			float num15 = Mathf.PerlinNoise(num13 * 0.29f + 17f, num14 * 0.29f + 79f);
			if (!(Next(r2) > 0.28f + 0.69f * num15) && GroundPoint(num13, num14, out var hit2))
			{
				float num16 = ((biome == 7 || biome == 5) ? 0.085f : 0.055f) + Mathf.Pow(Next(r2), 2f) * ((biome == 7 || biome == 5) ? 0.28f : 0.16f);
				if (biome == 2 || biome == 4)
				{
					num16 *= 0.7f;
				}
				Pebble(list, normals, list2, list3, hit2.point - vector, hit2.normal, num16, num16 * (0.32f + 0.58f * Next(r2)), r2);
				num3++;
			}
		}
		System.Random random = new System.Random((key.x * 35719391) ^ (key.y * 12458671) ^ (biome * 883) ^ 0xE225);
		if (biome == 0 || biome == 1)
		{
			_ = 1;
		}
		else
			_ = biome == 6;
		int num17 = ((biome == 0) ? 22 : ((biome == 1) ? 8 : ((biome == 6) ? 16 : 0)));
		for (int l = 0; l < num17; l++)
		{
			float num18 = vector.x + Next(random) * 12f;
			float num19 = vector.z + Next(random) * 12f;
			float num20 = Mathf.PerlinNoise(num18 * 0.095f + 48f, num19 * 0.095f + 17f);
			if (!(Next(random) > 0.18f + 0.45f * num20) && GroundPoint(num18, num19, out var hit3))
			{
				float size = ((biome == 0) ? (0.3f + 0.32f * Next(random)) : (0.18f + 0.24f * Next(random)));
				Shrub(list, normals, list2, list3, hit3.point - vector, size, random);
				num4++;
			}
		}
		int num21 = ((biome == 7 || biome == 5) ? 11 : ((biome == 1 || biome == 3) ? 7 : ((biome == 0 || biome == 6) ? 4 : 0)));
		for (int m = 0; m < num21; m++)
		{
			float num22 = vector.x + Next(random) * 12f;
			float num23 = vector.z + Next(random) * 12f;
			if (!GroundPoint(num22, num23, out var hit4))
			{
				continue;
			}
			float num24 = Mathf.PerlinNoise(num22 * 0.11f + 56f, num23 * 0.11f + 21f);
			if (hit4.normal.y > 0.97f && num24 < 0.68f)
			{
				continue;
			}
			float num25 = 0.2f + 0.32f * Mathf.Pow(Next(random), 1.3f);
			Pebble(list, normals, list2, list3, hit4.point - vector, hit4.normal, num25, num25 * (0.43f + 0.38f * Next(random)), random);
			num5++;
			for (int n = 0; n < 2; n++)
			{
				float f = Next(random) * MathF.PI * 2f;
				float num26 = num25 * (0.8f + Next(random));
				if (GroundPoint(num22 + Mathf.Cos(f) * num26, num23 + Mathf.Sin(f) * num26, out var hit5))
				{
					float num27 = num25 * (0.37f + 0.28f * Next(random));
					Pebble(list, normals, list2, list3, hit5.point - vector, hit5.normal, num27, num27 * 0.56f, random);
				}
			}
		}
		System.Random r3 = new System.Random((key.x * 8349271) ^ (key.y * 17511) ^ (biome * 2519) ^ 0x144BB);
		int num28 = ((biome == 0) ? 9 : ((biome == 1) ? 14 : ((biome == 2) ? 12 : ((biome == 3) ? 10 : ((biome == 4) ? 11 : ((biome == 5) ? 16 : ((biome == 6) ? 17 : 15)))))));
		for (int num29 = 0; num29 < num28; num29++)
		{
			float num30 = vector.x + Next(r3) * 12f;
			float num31 = vector.z + Next(r3) * 12f;
			if (!GroundPoint(num30, num31, out var hit6))
			{
				continue;
			}
			Vector3 vector2 = hit6.point - vector;
			float num32 = Mathf.PerlinNoise(num30 * 0.085f + 41f, num31 * 0.085f + 17f);
			if (Next(r3) > 0.35f + 0.55f * num32)
			{
				continue;
			}
			if (biome == 0 || biome == 1 || biome == 6)
			{
				if (biome == 6 && hit6.point.y > 2.5f)
				{
					continue;
				}
				int num33 = ((biome == 0) ? 11 : ((biome == 1) ? 7 : 14));
				for (int num34 = 0; num34 < num33; num34++)
				{
					float num35 = Next(r3) * MathF.PI * 2f;
					Vector3 vector3 = new Vector3(Mathf.Cos(num35), 0.3f + Next(r3) * 0.8f, Mathf.Sin(num35));
					float num36 = ((biome == 6) ? (0.32f + 0.28f * Next(r3)) : (0.18f + 0.22f * Next(r3)));
					if (biome == 0)
					{
						BushLeaf(list, normals, list2, list3, vector2 + vector3.normalized * num36 * 0.6f, vector3, num36, 0.07f, Next(r3));
					}
					else
					{
						Blade(list, normals, list2, list3, vector2 + vector3 * 0.06f + Vector3.up * 0.017f, num36, 0.012f, num35, Next(r3), (biome == 6) ? 0.15f : 0.75f);
					}
				}
				num4++;
			}
			else
			{
				float num37 = ((biome == 4) ? (0.44f + 0.55f * Next(r3)) : ((biome == 5) ? (0.24f + 0.5f * Next(r3)) : (0.16f + 0.37f * Next(r3))));
				float height = num37 * ((biome == 4) ? 0.16f : ((biome == 3) ? 0.2f : ((biome == 5) ? 0.55f : ((biome == 7) ? 0.68f : 0.28f))));
				Pebble(list, normals, list2, list3, vector2, hit6.normal, num37, height, r3);
				num5++;
			}
		}
		if (list.Count == 0)
		{
			return new Chunk();
		}
		Mesh mesh = new Mesh
		{
			name = "Field terrain grass " + key.x + "," + key.y
		};
		if (list.Count > 65535)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.SetVertices(list);
		mesh.SetNormals(normals);
		mesh.SetUVs(0, list2);
		mesh.SetTriangles(list3, 0);
		mesh.RecalculateBounds();
		GameObject gameObject = new GameObject(mesh.name);
		gameObject.layer = 2;
		gameObject.transform.position = vector;
		gameObject.transform.SetParent(base.transform, worldPositionStays: true);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = true;
		meshRenderer.lightProbeUsage = LightProbeUsage.Off;
		meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		FieldMapCulling.GroundCover(gameObject);
		return new Chunk
		{
			root = gameObject,
			mesh = mesh,
			renderer = meshRenderer,
			blades = num2,
			pebbles = num3,
			shrubs = num4,
			outcrops = num5
		};
	}

	private void LateUpdate()
	{
		if (thermalHidden != DayNight.Thermal)
		{
			thermalHidden = DayNight.Thermal;
			foreach (Chunk value in chunks.Values)
			{
				if ((bool)value.root)
				{
					value.root.SetActive(!thermalHidden);
				}
			}
		}
		if (!ground || !GameBootstrap.World || GameRoot.InMenu || !GameRoot.IsPlaying || (bool)DeathTrain.Active || DayNight.Thermal)
		{
			return;
		}
		Camera main = Camera.main;
		if (!main)
		{
			return;
		}
		if (!material)
		{
			MakeMaterial();
			if (!material)
			{
				return;
			}
		}
		float num = Mathf.SmoothStep(0f, 1f, DayNight.Night01);
		if (Mathf.Abs(num - lastNight) > 0.004f)
		{
			lastNight = num;
			material.color = Color.Lerp(Color.white, new Color(0.24f, 0.31f, 0.43f), num);
		}
		Vector2Int vector2Int = Key(main.transform.position.x, main.transform.position.z);
		remove.Clear();
		foreach (KeyValuePair<Vector2Int, Chunk> chunk3 in chunks)
		{
			if (Mathf.Abs(chunk3.Key.x - vector2Int.x) > 3 || Mathf.Abs(chunk3.Key.y - vector2Int.y) > 3)
			{
				remove.Add(chunk3.Key);
			}
		}
		foreach (Vector2Int item in remove)
		{
			Chunk chunk = chunks[item];
			if ((bool)chunk.root)
			{
				UnityEngine.Object.Destroy(chunk.root);
			}
			if ((bool)chunk.mesh)
			{
				UnityEngine.Object.Destroy(chunk.mesh);
			}
			BladeCount -= chunk.blades;
			PebbleCount -= chunk.pebbles;
			ShrubCount -= chunk.shrubs;
			OutcropCount -= chunk.outcrops;
			chunks.Remove(item);
		}
		for (int i = 0; i <= 2; i++)
		{
			for (int j = -i; j <= i; j++)
			{
				for (int k = -i; k <= i; k++)
				{
					if (Mathf.Max(Mathf.Abs(k), Mathf.Abs(j)) == i)
					{
						Vector2Int key = vector2Int + new Vector2Int(k, j);
						if (!chunks.ContainsKey(key))
						{
							Chunk chunk2 = MakeChunk(key);
							chunks.Add(key, chunk2);
							BladeCount += chunk2.blades;
							PebbleCount += chunk2.pebbles;
							ShrubCount += chunk2.shrubs;
							OutcropCount += chunk2.outcrops;
							return;
						}
					}
				}
			}
		}
	}

	private void OnDestroy()
	{
		foreach (Chunk value in chunks.Values)
		{
			if ((bool)value.mesh)
			{
				UnityEngine.Object.Destroy(value.mesh);
			}
		}
		if ((bool)material)
		{
			UnityEngine.Object.Destroy(material);
		}
		if ((bool)palette)
		{
			UnityEngine.Object.Destroy(palette);
		}
	}
}
