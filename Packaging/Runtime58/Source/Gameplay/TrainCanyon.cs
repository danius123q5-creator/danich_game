using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed class TrainCanyon : MonoBehaviour
{
	private sealed class Ridge
	{
		public GameObject Root;

		public Mesh Mesh;

		public Mesh CollisionMesh;

		public MeshCollider Collider;

		public readonly int Rows;

		public readonly Vector3[] Vertices;

		public readonly Vector3[] Normals;

		public readonly Vector2[] Uv;

		public int[] Triangles;

		public Ridge(int rows)
		{
			Rows = rows;
			Vertices = new Vector3[rows * CrossSection.Length];
			Normals = new Vector3[Vertices.Length];
			Uv = new Vector2[Vertices.Length];
		}
	}

	private sealed class RidgePair
	{
		public Ridge Left;

		public Ridge Right;

		public Transform Ballast;

		public Transform Debris;

		public Transform Surface;

		public Transform Detail;

		public Mesh DebrisMesh;

		public Mesh OutcropCollisionMesh;
	}

	public const int ChunkLength = 320;

	private const int BaselineRows = 21;

	private const int WashRows = 41;

	private const int ErosionRows = 81;

	internal static readonly bool UseLegacyLook = OnlineProtocol.Argument("-graphicsCompare") != null && OnlineProtocol.Argument("-terrainBaseline") != null;

	internal static readonly bool Release565Look = !UseLegacyLook && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-release565VisualBaseline") == null);

	internal static readonly bool ErodedRoute = Release565Look && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-routeMaterialsBaseline") == null);

	internal static readonly bool ProfiledRailway = ErodedRoute && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-railwayLookBefore") == null);

	internal static readonly bool DetailedRollingStock = ProfiledRailway && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-rollingStockBefore") == null);

	internal static readonly bool SunlitMaterials = DetailedRollingStock && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-sunlitMaterialsBefore") == null);

	internal static readonly bool SculptedCliffs = SunlitMaterials && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-cliffDetailBefore") == null);

	internal static readonly bool DetailedTrackside = SculptedCliffs && (OnlineProtocol.Argument("-graphicsCompare") == null || OnlineProtocol.Argument("-tracksideBefore") == null);

	private static readonly float[] RegionStarts = new float[5] { 0f, 10000f, 24000f, 41500f, 55500f };

	private static readonly string[] RegionNames = new string[5] { "Песчаные дюны", "Красные каньоны", "Белые солончаки", "Базальтовые гряды", "Каменистые предгорья" };

	private static readonly Color[] RidgeColors = new Color[5]
	{
		new Color(0.96f, 0.88f, 0.71f),
		new Color(1f, 0.74f, 0.58f),
		new Color(0.83f, 0.86f, 0.87f),
		new Color(0.44f, 0.46f, 0.54f),
		new Color(0.8f, 0.8f, 0.66f)
	};

	private static readonly Color[] FloorColors = new Color[5]
	{
		new Color(1f, 0.93f, 0.77f),
		new Color(1f, 0.85f, 0.73f),
		new Color(0.95f, 0.99f, 1f),
		new Color(0.52f, 0.51f, 0.58f),
		new Color(0.75f, 0.78f, 0.68f)
	};

	private static readonly Color[] DayHaze = new Color[5]
	{
		new Color(0.73f, 0.6f, 0.43f),
		new Color(0.72f, 0.53f, 0.36f),
		new Color(0.66f, 0.73f, 0.75f),
		new Color(0.48f, 0.5f, 0.57f),
		new Color(0.61f, 0.59f, 0.5f)
	};

	private static readonly float[] RidgeScale = new float[5] { 0.72f, 1.18f, 0.29f, 0.74f, 0.94f };

	private static readonly float[] CrossSection = ((!SculptedCliffs) ? new float[23]
	{
		38f, 49f, 58f, 65f, 71f, 77f, 82f, 87f, 92f, 97f,
		102f, 109f, 116f, 124f, 135f, 151f, 173f, 205f, 250f, 320f,
		410f, 535f, 690f
	} : new float[46]
	{
		38f, 44f, 49f, 54f, 59f, 63f, 67f, 71f, 75f, 79f,
		83f, 86f, 89f, 92f, 95f, 98f, 101f, 104f, 107f, 110f,
		113f, 116f, 119f, 122f, 126f, 130f, 134f, 138f, 142f, 147f,
		152f, 158f, 166f, 175f, 188f, 205f, 225f, 250f, 280f, 320f,
		365f, 410f, 470f, 535f, 610f, 690f
	});

	private readonly Dictionary<int, RidgePair> active = new Dictionary<int, RidgePair>();

	private readonly Stack<RidgePair> spare = new Stack<RidgePair>();

	private readonly List<int> retire = new List<int>();

	private readonly HashSet<int> wanted = new HashSet<int>();

	private DeathTrain train;

	private Material rock;

	private Material gravel;

	private Material terrainSurface;

	private Material saltSurface;

	private Texture2D albedo;

	private Texture2D gravelTexture;

	private Texture2D sandTexture;

	private Texture2D saltTexture;

	private Texture2D rockNormal;

	private Texture2D sandNormal;

	private Texture2D gravelNormal;

	private bool enhancedTerrain;

	private Mesh ballastMesh;

	private Mesh bridgeBallastMesh;

	private Mesh terrainMesh;

	private int lastTrain = int.MinValue;

	private int lastPlayer = int.MinValue;

	private Material[] groundDetailMaterials;

	public void Initialize(DeathTrain owner)
	{
		train = owner;
		enhancedTerrain = !UseLegacyLook;
		Shader shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
		if (shader == null)
		{
			return;
		}
		rock = new Material(shader)
		{
			name = "Engineer Defense layered canyon sandstone",
			color = new Color(0.89f, 0.83f, 0.74f)
		};
		if (rock.HasProperty("_Glossiness"))
		{
			rock.SetFloat("_Glossiness", 0.075f);
		}
		string text = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-canyon-sandstone.png");
		if (enhancedTerrain)
		{
			string text2 = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-canyon-eroded.png");
			if (File.Exists(text2))
			{
				text = text2;
			}
		}
		if (ErodedRoute)
		{
			text = SurfaceAsset("canyon-sedimentary.png", text);
		}
		if (SunlitMaterials)
		{
			text = SurfaceAsset("canyon-weathered-beds.png", text);
		}
		if (File.Exists(text))
		{
			albedo = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true)
			{
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Trilinear,
				anisoLevel = 8
			};
			if (albedo.LoadImage(File.ReadAllBytes(text)))
			{
				rock.mainTexture = albedo;
			}
		}
		gravel = new Material(shader)
		{
			name = "Crushed railway ballast",
			color = new Color(0.76f, 0.7f, 0.64f)
		};
		if (gravel.HasProperty("_Glossiness"))
		{
			gravel.SetFloat("_Glossiness", 0.035f);
		}
		text = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-track-ballast.png");
		if (SunlitMaterials)
		{
			text = SurfaceAsset("crushed-stone-ballast.png", text);
		}
		if (File.Exists(text))
		{
			gravelTexture = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true)
			{
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Trilinear,
				anisoLevel = 8
			};
			if (gravelTexture.LoadImage(File.ReadAllBytes(text)))
			{
				gravel.mainTexture = gravelTexture;
			}
		}
		if (SunlitMaterials)
		{
			gravel.color = new Color(0.93f, 0.89f, 0.83f);
			gravelNormal = AttachSurfaceNormal(gravel, gravelTexture, 3.4f);
		}
		ballastMesh = BuildBallast();
		float num = Mathf.Floor(57.053123f) * 320f;
		bridgeBallastMesh = BuildBallast(18257f - num, 18319f - num);
		terrainSurface = new Material(shader)
		{
			name = "Terrain surface along the route"
		};
		if (terrainSurface.HasProperty("_Glossiness"))
		{
			terrainSurface.SetFloat("_Glossiness", 0.04f);
		}
		string text3 = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-desert-ground.png");
		if (ErodedRoute)
		{
			text3 = SurfaceAsset("canyon-alluvial-ground.png", text3);
		}
		if (SunlitMaterials)
		{
			text3 = SurfaceAsset("desert-scree-and-sand.png", text3);
		}
		if (File.Exists(text3))
		{
			sandTexture = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true)
			{
				wrapMode = TextureWrapMode.Repeat
			};
			if (Release565Look)
			{
				sandTexture.filterMode = FilterMode.Trilinear;
				sandTexture.anisoLevel = 8;
			}
			if (sandTexture.LoadImage(File.ReadAllBytes(text3)))
			{
				terrainSurface.mainTexture = sandTexture;
			}
		}
		saltTexture = BuildSaltCrust();
		saltSurface = new Material(terrainSurface)
		{
			name = "Cracked dry salt crust",
			mainTexture = saltTexture
		};
		if (ErodedRoute)
		{
			terrainSurface.mainTextureScale = new Vector2(9f / 32f, 9f / 32f);
		}
		if (enhancedTerrain)
		{
			InitializeGroundDetail(shader);
			rockNormal = AttachSurfaceNormal(rock, albedo, ErodedRoute ? 4.8f : 2.3f);
			sandNormal = AttachSurfaceNormal(terrainSurface, sandTexture, ErodedRoute ? 2f : 0.8f);
			if (Release565Look)
			{
				if (rock.HasProperty("_BumpScale"))
				{
					rock.SetFloat("_BumpScale", 0.72f);
				}
				if (terrainSurface.HasProperty("_BumpScale"))
				{
					terrainSurface.SetFloat("_BumpScale", 0.7f);
				}
			}
		}
		terrainMesh = BuildTerrainSurface();
		if (enhancedTerrain)
		{
			terrainMesh.RecalculateTangents();
		}
		UpdateChunks(0, 0);
	}

	private static string SurfaceAsset(string name, string fallback)
	{
		string text = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", name);
		if (!File.Exists(text))
		{
			return fallback;
		}
		return text;
	}

	private void LateUpdate()
	{
		if (!(train == null) && !(train.Consist == null) && !(rock == null))
		{
			int num = Mathf.FloorToInt(train.Consist.position.z / 320f);
			int atPlayer = ((train.Player == null) ? num : Mathf.FloorToInt(train.Player.transform.position.z / 320f));
			UpdateChunks(num, atPlayer);
		}
	}

	private void UpdateChunks(int atTrain, int atPlayer)
	{
		if (atTrain == lastTrain && atPlayer == lastPlayer)
		{
			return;
		}
		lastTrain = atTrain;
		lastPlayer = atPlayer;
		wanted.Clear();
		for (int i = -4; i <= 4; i++)
		{
			wanted.Add(atTrain + i);
		}
		for (int j = -1; j <= 1; j++)
		{
			wanted.Add(atPlayer + j);
		}
		retire.Clear();
		foreach (int key in active.Keys)
		{
			if (!wanted.Contains(key))
			{
				retire.Add(key);
			}
		}
		foreach (int item in retire)
		{
			RidgePair ridgePair = active[item];
			ridgePair.Left.Root.SetActive(value: false);
			ridgePair.Right.Root.SetActive(value: false);
			ridgePair.Ballast.gameObject.SetActive(value: false);
			ridgePair.Debris.gameObject.SetActive(value: false);
			ridgePair.Surface.gameObject.SetActive(value: false);
			if (ridgePair.Detail != null)
			{
				ridgePair.Detail.gameObject.SetActive(value: false);
			}
			active.Remove(item);
			spare.Push(ridgePair);
		}
		foreach (int item2 in wanted)
		{
			if (!active.ContainsKey(item2))
			{
				RidgePair ridgePair2 = ((spare.Count != 0) ? spare.Pop() : NewPair());
				BuildRidge(ridgePair2.Left, -1, item2, enhancedTerrain);
				BuildRidge(ridgePair2.Right, 1, item2, enhancedTerrain);
				ridgePair2.Ballast.localPosition = new Vector3(0f, 0f, item2 * 320);
				ridgePair2.Ballast.GetComponent<MeshFilter>().sharedMesh = ((item2 == Mathf.FloorToInt(57.053123f)) ? bridgeBallastMesh : ballastMesh);
				ridgePair2.Ballast.gameObject.SetActive(value: true);
				BuildDebris(ridgePair2, item2, enhancedTerrain);
				PaintRegion(ridgePair2, item2);
				if (ridgePair2.Detail != null)
				{
					BuildGroundDetail(ridgePair2, item2);
				}
				active.Add(item2, ridgePair2);
			}
		}
		Physics.SyncTransforms();
	}

	private RidgePair NewPair()
	{
		RidgePair ridgePair = new RidgePair
		{
			Left = NewRidge(-1),
			Right = NewRidge(1),
			Ballast = NewBallast(),
			Surface = NewTerrainSurface(),
			DebrisMesh = new Mesh
			{
				name = "Original fractured canyon rockfall"
			}
		};
		ridgePair.DebrisMesh.MarkDynamic();
		GameObject gameObject = new GameObject("Sandstone boulders and scree");
		ridgePair.Debris = gameObject.transform;
		ridgePair.Debris.SetParent(base.transform, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = ridgePair.DebrisMesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = rock;
		if (enhancedTerrain)
		{
			ridgePair.Detail = CreateGroundDetail();
			if (Release565Look)
			{
				ridgePair.OutcropCollisionMesh = new Mesh
				{
					name = "Weathered outcrop collision"
				};
			}
		}
		return ridgePair;
	}

	public static int RegionAt(float z)
	{
		return FieldWinterRoute.Region(z);
	}

	public static string RegionName(int index)
	{
		return RegionNames[index];
	}

	public static Color HazeAt(float z)
	{
		int from;
		int to;
		float t = RegionBlend(z, out from, out to);
		return Color.Lerp(DayHaze[from], DayHaze[to], t);
	}

	private static float RegionBlend(float z, out int from, out int to)
	{
		return FieldWinterRoute.Blend(z, out from, out to);
	}

	private Transform NewTerrainSurface()
	{
		GameObject obj = new GameObject("Regional sand and stone surface");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = terrainSurface;
		return obj.transform;
	}

	private static Mesh BuildTerrainSurface()
	{
		Mesh mesh = new Mesh();
		mesh.name = "Railway terrain surface strip";
		mesh.vertices = new Vector3[4]
		{
			new Vector3(-690f, -0.183f, 0f),
			new Vector3(-690f, -0.183f, 320f),
			new Vector3(690f, -0.183f, 0f),
			new Vector3(690f, -0.183f, 320f)
		};
		mesh.uv = new Vector2[4]
		{
			new Vector2(0f, 0f),
			new Vector2(0f, 64f),
			new Vector2(276f, 0f),
			new Vector2(276f, 64f)
		};
		mesh.triangles = new int[6] { 0, 1, 2, 2, 1, 3 };
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		return mesh;
	}

	private static Texture2D BuildSaltCrust()
	{
		Texture2D texture2D = new Texture2D(192, 192, TextureFormat.RGB24, mipChain: true)
		{
			wrapMode = TextureWrapMode.Repeat,
			name = "Original dried salt polygons",
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		Vector2[] array = new Vector2[36];
		System.Random random = new System.Random(82509);
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new Vector2(0.17f + (float)random.NextDouble() * 0.66f, 0.17f + (float)random.NextDouble() * 0.66f);
		}
		Color32[] array2 = new Color32[36864];
		for (int j = 0; j < 192; j++)
		{
			for (int k = 0; k < 192; k++)
			{
				float num = (float)k * 6f / 192f;
				float num2 = (float)j * 6f / 192f;
				int num3 = Mathf.FloorToInt(num);
				int num4 = Mathf.FloorToInt(num2);
				float num5 = 100f;
				float num6 = 100f;
				for (int l = -1; l <= 1; l++)
				{
					for (int m = -1; m <= 1; m++)
					{
						int num7 = num3 + m;
						int num8 = num4 + l;
						Vector2 vector = array[(num8 + 6) % 6 * 6 + (num7 + 6) % 6];
						float num9 = (float)num7 + vector.x - num;
						float num10 = (float)num8 + vector.y - num2;
						float num11 = num9 * num9 + num10 * num10;
						if (num11 < num5)
						{
							num6 = num5;
							num5 = num11;
						}
						else if (num11 < num6)
						{
							num6 = num11;
						}
					}
				}
				float num12 = Mathf.SmoothStep(0f, 1f, (num6 - num5) * 24f);
				float num13 = (float)random.NextDouble() * 0.047f;
				array2[j * 192 + k] = new Color(0.71f + num12 * 0.22f + num13, 0.72f + num12 * 0.22f + num13, 0.74f + num12 * 0.22f + num13);
			}
		}
		texture2D.SetPixels32(array2);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	private void PaintRegion(RidgePair pair, int id)
	{
		float z = ((float)id + 0.5f) * 320f;
		int from;
		int to;
		float t = RegionBlend(z, out from, out to);
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		Color value = Color.Lerp(RidgeColors[from], RidgeColors[to], t);
		materialPropertyBlock.SetColor("_Color", value);
		FieldWinterRoute.Paint(pair.Left.Root.GetComponent<MeshRenderer>(), materialPropertyBlock, id, floor: false);
		FieldWinterRoute.Paint(pair.Right.Root.GetComponent<MeshRenderer>(), materialPropertyBlock, id, floor: false);
		FieldWinterRoute.Paint(pair.Debris.GetComponent<MeshRenderer>(), materialPropertyBlock, id, floor: false);
		materialPropertyBlock.SetColor("_Color", Color.Lerp(FloorColors[from], FloorColors[to], t));
		pair.Surface.localPosition = new Vector3(0f, 0f, id * 320);
		MeshRenderer component = pair.Surface.GetComponent<MeshRenderer>();
		component.sharedMaterial = ((RegionAt(z) == 2) ? saltSurface : terrainSurface);
		FieldWinterRoute.Paint(component, materialPropertyBlock, id, floor: true);
		bool flag = (float)(id * 320) < 18351f && (float)((id + 1) * 320) > 18225f;
		pair.Surface.gameObject.SetActive(!flag);
	}

	private static void BuildDebris(RidgePair pair, int id, bool detailed)
	{
		System.Random random = new System.Random(9349 + id * 80737);
		List<Vector3> vertices = new List<Vector3>(3200);
		List<Vector2> list = new List<Vector2>(3200);
		List<int> list2 = new List<int>(3200);
		float num = id * 320;
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 8; j++)
			{
				float num2 = Mathf.Lerp(12f, 308f, ((float)j + 0.15f + Next(random) * 0.7f) / 8f);
				float num3 = Mathf.Lerp(53f, 68f, Next(random));
				int num4 = 2 + random.Next(4);
				for (int k = 0; k < num4; k++)
				{
					float num5 = num3 + (Next(random) - 0.5f) * 14f;
					float num6 = num2 + (Next(random) - 0.5f) * 16f;
					float num7 = ((k == 0) ? Mathf.Lerp(1.7f, 4.1f, Next(random)) : Mathf.Lerp(0.32f, 1.9f, Next(random)));
					float num8 = num7 * Mathf.Lerp(0.48f, 1.17f, Next(random));
					switch (RegionAt(num + num6))
					{
					case 2:
						num8 *= 0.26f;
						break;
					case 3:
						num8 *= 2.4f;
						num7 *= 0.67f;
						break;
					}
					float num9 = Mathf.Max(-0.2f, Height(num5, num + num6, i, detailed));
					float num10 = DeathTrain.BridgeRidgeSetback(num + num6);
					AddRock(new Vector3((float)i * (num5 + num10), num9 - num8 * 0.26f, num6), num7, num8, random, vertices, list, list2);
				}
			}
		}
		if (SculptedCliffs)
		{
			AddTalusBoulders(pair, id, vertices, list, list2);
		}
		pair.Debris.localPosition = new Vector3(0f, 0f, num);
		pair.DebrisMesh.Clear();
		pair.DebrisMesh.SetVertices(vertices);
		pair.DebrisMesh.SetUVs(0, list);
		pair.DebrisMesh.SetTriangles(list2, 0);
		pair.DebrisMesh.RecalculateNormals();
		if (detailed)
		{
			pair.DebrisMesh.RecalculateTangents();
		}
		pair.DebrisMesh.RecalculateBounds();
		MeshCollider obj = pair.Debris.GetComponent<MeshCollider>() ?? pair.Debris.gameObject.AddComponent<MeshCollider>();
		obj.sharedMesh = null;
		obj.sharedMesh = pair.DebrisMesh;
		pair.Debris.gameObject.SetActive(value: true);
	}

	private static void AddTalusBoulders(RidgePair pair, int id, List<Vector3> vertices, List<Vector2> uv, List<int> indices)
	{
		float num = id * 320;
		System.Random random = new System.Random(4211 + 38191 * id);
		for (int i = -1; i <= 1; i += 2)
		{
			Ridge ridge = ((i < 0) ? pair.Left : pair.Right);
			for (int j = 0; j < 6; j++)
			{
				float num2 = ((float)j + 0.32f + 0.36f * Next(random)) * 320f / 6f;
				float num3 = num + num2;
				if (num3 > 18050f && num3 < 18547f)
				{
					continue;
				}
				int num4 = RegionAt(num3);
				if (num4 != 2)
				{
					float a = Mathf.Lerp(66f, 95f, Next(random));
					for (int k = 0; k < 7; k++)
					{
						float num5 = Mathf.Lerp(a, 48f, (float)k / 6f);
						float z = num2 + (Next(random) - 0.5f) * (float)(4 + k * 3);
						float num6 = Mathf.Lerp(0.6f, (k < 2) ? 4.2f : 2.1f, Next(random));
						float num7 = num6 * Mathf.Lerp(0.5f, (num4 == 3) ? 1.9f : 1.25f, Next(random));
						float a2 = SampleRidgeFloor(ridge, num5 - num6 * 0.72f, z);
						float num8 = SampleRidgeFloor(ridge, num5, z);
						float y = Mathf.Min(a2, num8 - num7 * 0.27f);
						AddRock(new Vector3((float)i * num5, y, z), num6, num7, random, vertices, uv, indices);
					}
				}
			}
		}
	}

	private static float Next(System.Random random)
	{
		return (float)random.NextDouble();
	}

	private static void AddRock(Vector3 center, float radius, float height, System.Random random, List<Vector3> vertices, List<Vector2> uv, List<int> indices)
	{
		Vector3[] array = new Vector3[6];
		Vector3[] array2 = new Vector3[6];
		Vector3[] array3 = new Vector3[6];
		float num = Next(random) * MathF.PI * 2f;
		float num2 = Mathf.Lerp(0.58f, 1.2f, Next(random));
		Vector3 vector = new Vector3((Next(random) - 0.5f) * radius * 0.58f, height, (Next(random) - 0.5f) * radius * 0.67f);
		for (int i = 0; i < 6; i++)
		{
			float f = num + (float)i * MathF.PI * 2f / 6f + (Next(random) - 0.5f) * 0.24f;
			Vector3 vector2 = new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f)) * (radius * Mathf.Lerp(0.67f, 1.15f, Next(random)));
			array[i] = center + vector2 * 0.94f;
			array2[i] = center + vector2 + vector * (0.38f + Next(random) * 0.12f);
			array3[i] = center + vector2 * (0.38f + Next(random) * 0.27f) + vector * (0.79f + Next(random) * 0.24f);
		}
		for (int j = 0; j < 6; j++)
		{
			int num3 = (j + 1) % 6;
			Face(array[j], array2[j], array[num3], vertices, uv, indices);
			Face(array[num3], array2[j], array2[num3], vertices, uv, indices);
			Face(array2[j], array3[j], array2[num3], vertices, uv, indices);
			Face(array2[num3], array3[j], array3[num3], vertices, uv, indices);
			Face(array3[j], center + vector * 1.1f, array3[num3], vertices, uv, indices);
		}
	}

	private static void Face(Vector3 a, Vector3 b, Vector3 c, List<Vector3> vertices, List<Vector2> uv, List<int> indices)
	{
		int count = vertices.Count;
		vertices.Add(a);
		vertices.Add(b);
		vertices.Add(c);
		uv.Add(RockUv(a));
		uv.Add(RockUv(b));
		uv.Add(RockUv(c));
		indices.Add(count);
		indices.Add(count + 1);
		indices.Add(count + 2);
	}

	private static Vector2 RockUv(Vector3 point)
	{
		return new Vector2(point.z * 0.2f + point.x * 0.13f, point.y * 0.37f + point.x * 0.045f);
	}

	private Transform NewBallast()
	{
		GameObject obj = new GameObject("Railway gravel and sloped shoulder");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = ballastMesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = gravel;
		return obj.transform;
	}

	private static Mesh BuildBallast(float beforeGap = 320f, float afterGap = 320f)
	{
		Mesh mesh = new Mesh
		{
			name = "Profile of railway gravel embankment"
		};
		float[] array = new float[6] { -3.3f, -2.12f, -1.72f, 1.72f, 2.12f, 3.3f };
		float[] array2 = new float[6] { -0.23f, -0.065f, -0.035f, -0.035f, -0.065f, -0.23f };
		int num = array.Length;
		(float, float)[] obj = ((!(afterGap < 320f)) ? new(float, float)[1] { (0f, 320f) } : new(float, float)[2]
		{
			(0f, beforeGap),
			(afterGap, 320f)
		});
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<int> list3 = new List<int>();
		(float, float)[] array3 = obj;
		for (int i = 0; i < array3.Length; i++)
		{
			(float, float) tuple = array3[i];
			float item = tuple.Item1;
			float item2 = tuple.Item2;
			int num2 = ((!SunlitMaterials) ? 1 : Mathf.Max(1, Mathf.CeilToInt((item2 - item) / 1.25f)));
			for (int j = 0; j <= num2; j++)
			{
				float num3 = Mathf.Lerp(item, item2, (float)j / (float)num2);
				float num4 = num3 % 320f * (MathF.PI / 160f);
				for (int k = 0; k < num; k++)
				{
					float num5 = array[k];
					float num6 = array2[k];
					if (SunlitMaterials && (k <= 1 || k >= 4))
					{
						float num7 = Mathf.Sign(num5);
						float num8 = ((k == 0 || k == 5) ? 1f : 0.27f);
						float num9 = 0.23f + 0.2f * Mathf.Sin(num4 * 29f + num7 * 2f) + 0.19f * Mathf.Sin(num4 * 73f - num7 * 3f);
						num5 += num7 * num9 * num8;
						num6 += 0.023f * Mathf.Sin(num4 * 61f + num7) * num8;
					}
					int count = list.Count;
					list.Add(new Vector3(num5, num6, num3));
					list2.Add(new Vector2(num5 / 2f, num3 / 2f));
					if (j != num2 && k != num - 1)
					{
						list3.Add(count);
						list3.Add(count + num);
						list3.Add(count + 1);
						list3.Add(count + 1);
						list3.Add(count + num);
						list3.Add(count + num + 1);
					}
				}
			}
		}
		mesh.SetVertices(list);
		mesh.SetUVs(0, list2);
		mesh.SetTriangles(list3, 0);
		mesh.RecalculateNormals();
		if (SunlitMaterials)
		{
			mesh.RecalculateTangents();
		}
		return mesh;
	}

	private Ridge NewRidge(int side)
	{
		GameObject gameObject = new GameObject((side < 0) ? "Canyon west ridge" : "Canyon east ridge");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		Ridge ridge = new Ridge(SculptedCliffs ? 129 : (ErodedRoute ? 81 : (enhancedTerrain ? 41 : 21)))
		{
			Root = gameObject,
			Mesh = new Mesh
			{
				name = "Recycled canyon strip"
			}
		};
		ridge.Mesh.MarkDynamic();
		gameObject.AddComponent<MeshFilter>().sharedMesh = ridge.Mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = rock;
		ridge.Collider = gameObject.AddComponent<MeshCollider>();
		ridge.Mesh.vertices = ridge.Vertices;
		int num = CrossSection.Length;
		int[] array = new int[(ridge.Rows - 1) * (num - 1) * 6];
		int num2 = 0;
		for (int i = 0; i < ridge.Rows - 1; i++)
		{
			for (int j = 0; j < num - 1; j++)
			{
				int num3 = i * num + j;
				int num4 = num3 + 1;
				int num5 = num3 + num;
				int num6 = num5 + 1;
				array[num2++] = num3;
				array[num2++] = ((side > 0) ? num5 : num4);
				array[num2++] = ((side > 0) ? num4 : num5);
				array[num2++] = num4;
				array[num2++] = ((side > 0) ? num5 : num6);
				array[num2++] = ((side > 0) ? num6 : num5);
			}
		}
		ridge.Mesh.triangles = array;
		ridge.Triangles = array;
		return ridge;
	}

	private static void BuildRidge(Ridge ridge, int side, int id, bool detailed)
	{
		float num = (float)id * 320f;
		float num2 = 320f / ((float)ridge.Rows - 1f);
		int num3 = CrossSection.Length;
		for (int i = 0; i < ridge.Rows; i++)
		{
			for (int j = 0; j < num3; j++)
			{
				float num4 = CrossSection[j];
				float num5 = (float)i * num2;
				float num6 = num + num5;
				float num7 = Height(num4, num6, side, detailed);
				int num8 = i * num3 + j;
				ridge.Vertices[num8] = new Vector3((float)side * (num4 + DeathTrain.BridgeRidgeSetback(num6)), num7, num5);
				if (!SculptedCliffs)
				{
					float num9 = (Height(num4 + 2f, num6, side, detailed) - Height(num4 - 2f, num6, side, detailed)) * 0.25f;
					float num10 = (Height(num4, num6 + 4f, side, detailed) - Height(num4, num6 - 4f, side, detailed)) * 0.125f;
					ridge.Normals[num8] = new Vector3((float)(-side) * num9, 1f, 0f - num10).normalized;
				}
				ridge.Uv[num8] = (SculptedCliffs ? new Vector2(num6 * 0.027f + num4 * 0.018f, num7 * 0.044f + num4 * 0.0025f) : (ErodedRoute ? new Vector2(num6 * 0.033f + num4 * 0.031f, num7 * 0.035f + num4 * 0.008f) : (Release565Look ? new Vector2(num6 * 0.089f + num4 * 0.024f, num7 * 0.105f + num4 * 0.052f) : (detailed ? new Vector2(num6 * 0.156f + num4 * 0.049f, num7 * 0.151f + num4 * 0.085f) : new Vector2(num6 * 0.091f + num4 * 0.023f, num7 * 0.23f + num4 * 0.044f)))));
			}
		}
		if (SculptedCliffs)
		{
			CalculateCliffNormals(ridge, side, num, num2, detailed);
		}
		ridge.Root.transform.localPosition = new Vector3(0f, 0f, num);
		ridge.Mesh.vertices = ridge.Vertices;
		ridge.Mesh.uv = ridge.Uv;
		ridge.Mesh.normals = ridge.Normals;
		if (detailed)
		{
			ridge.Mesh.RecalculateTangents();
		}
		ridge.Mesh.RecalculateBounds();
		Mesh collisionMesh = ridge.CollisionMesh;
		ridge.CollisionMesh = new Mesh
		{
			name = "Canyon collision at " + id
		};
		ridge.CollisionMesh.vertices = ridge.Vertices;
		ridge.CollisionMesh.triangles = ridge.Triangles;
		ridge.Collider.enabled = false;
		ridge.Root.SetActive(value: true);
		ridge.Collider.sharedMesh = ridge.CollisionMesh;
		ridge.Collider.enabled = true;
		if (collisionMesh != null)
		{
			UnityEngine.Object.Destroy(collisionMesh);
		}
	}

	private static void CalculateCliffNormals(Ridge ridge, int side, float origin, float step, bool detailed)
	{
		int num = CrossSection.Length;
		for (int i = 0; i < ridge.Rows; i++)
		{
			for (int j = 0; j < num; j++)
			{
				int num2 = i * num + j;
				Vector3 rhs = ridge.Vertices[i * num + Mathf.Min(j + 1, num - 1)] - ridge.Vertices[i * num + Mathf.Max(j - 1, 0)];
				float x = CrossSection[j];
				Vector3 vector = ((i > 0) ? ridge.Vertices[num2 - num] : CliffEdgeVertex(x, origin, 0f - step, side, detailed));
				Vector3 vector2 = ((i < ridge.Rows - 1) ? ridge.Vertices[num2 + num] : CliffEdgeVertex(x, origin, 320f + step, side, detailed));
				ridge.Normals[num2] = (Vector3.Cross(vector2 - vector, rhs) * side).normalized;
			}
		}
	}

	private static Vector3 CliffEdgeVertex(float x, float origin, float localZ, int side, bool detailed)
	{
		float z = origin + localZ;
		return new Vector3((float)side * (x + DeathTrain.BridgeRidgeSetback(z)), Height(x, z, side, detailed), localZ);
	}

	private static float Height(float x, float z, int side, bool detailed)
	{
		float num = ((side < 0) ? 17.39f : 61.27f);
		float num2 = Mathf.PerlinNoise(z * 0.0045f, num);
		float num3 = Mathf.PerlinNoise(z * 0.017f, num + 7f) - 0.5f;
		float num4 = 89f + (num2 - 0.5f) * 22f + num3 * 8f;
		float num5 = x - num4;
		float num6 = Mathf.SmoothStep(0f, 1f, (x - CrossSection[0]) / 26f);
		float num7 = Mathf.SmoothStep(0f, 16f, (num5 + 1f) / 12f) + Mathf.SmoothStep(0f, 27f, (num5 - 16f) / 14f) + Mathf.SmoothStep(0f, 29f, (num5 - 39f) / 20f);
		float num8 = Mathf.Lerp(0.64f, 1.24f, Mathf.PerlinNoise(z * 0.0087f, num + 3f));
		float num9 = (Mathf.PerlinNoise(x * 0.074f + num, z * 0.036f) - 0.5f) * 4.4f;
		float num10 = Mathf.SmoothStep(0f, 24f, (x - 160f) / 310f) * Mathf.PerlinNoise(x * 0.009f + num, z * 0.006f);
		int from;
		int to;
		float num11 = RegionBlend(z, out from, out to);
		float num12 = Mathf.Lerp(RidgeScale[from], RidgeScale[to], num11);
		float num13 = (Mathf.Sin(x * 0.063f + z * 0.015f) * 0.5f + 0.5f) * num6 * 5.2f;
		float num14 = ((from == 0) ? (1f - num11) : ((to == 0) ? num11 : 0f));
		if (ErodedRoute)
		{
			float num15 = ((from == 1) ? (1f - num11) : 0f) + ((to == 1) ? num11 : 0f);
			if (num15 > 0f)
			{
				float num16 = Mathf.PerlinNoise(z * 0.0064f, num + 16f);
				num5 += (num16 - 0.5f) * 40f + Mathf.Sin(z * 0.009f + num) * 6f;
				float num17 = Mathf.SmoothStep(0f, 17f, (num5 + 9f) / 34f);
				float num18 = Mathf.PerlinNoise(z * 0.0175f + x * 0.012f, num + 28f);
				float num19 = Mathf.SmoothStep(0f, 1f, (num18 - 0.34f) * 2.5f);
				float num20 = Mathf.SmoothStep(0f, 28f + num19 * 21f, (num5 - 23f) / 12f);
				float num21 = Mathf.SmoothStep(0f, 18f, (num5 - 54f) / 21f);
				num7 = Mathf.Lerp(num7, num17 + num20 + num21, num15);
				num8 = Mathf.Lerp(num8, Mathf.Lerp(0.7f, 1.48f, num16), num15);
				float num22 = Mathf.PerlinNoise(z * 0.038f + x * 0.014f, num + 31f);
				num9 += num15 * (num19 * 9f - 12f * Mathf.Pow(1f - num22, 3f));
				if (SculptedCliffs)
				{
					float num23 = z + Mathf.PerlinNoise(x * 0.024f, num + z * 0.007f) * 42f;
					float num24 = Mathf.SmoothStep(0f, 1f, (Mathf.PerlinNoise(num23 * 0.023f, num + 39f) - 0.31f) * 2.65f);
					float num25 = Mathf.SmoothStep(0f, 1f, (0.55f - Mathf.PerlinNoise(num23 * 0.009f, num + 45f)) * 3.65f);
					float num26 = num5 + 14f * num24 - 13f * num25;
					float num27 = Mathf.SmoothStep(0f, 18f, (num26 + 17f) / 31f);
					float num28 = Mathf.SmoothStep(0f, 30f + 9f * num24, (num26 - 13f) / 8.5f);
					float num29 = Mathf.SmoothStep(0f, 23f + 8f * num24, (num26 - 37f) / 9f);
					float num30 = Mathf.SmoothStep(0f, 13f, (num26 - 67f) / 11f);
					float num31 = Mathf.SmoothStep(0f, 1f, (num26 - 15f) / 18f) * Mathf.SmoothStep(0f, 1f, (88f - num26) / 27f);
					num7 = Mathf.Lerp(num7, num27 + num28 + num29 + num30, num15 * 0.91f);
					num9 += num15 * num31 * ((num22 - 0.5f) * 11f - 13f * num25);
				}
			}
		}
		float num32 = 0f;
		if (detailed)
		{
			float num33 = Mathf.SmoothStep(0f, 1f, (num5 + 2f) / 28f) * Mathf.SmoothStep(0f, 1f, (134f - num5) / 75f);
			float num34 = Mathf.Pow(Mathf.Clamp01((Mathf.PerlinNoise((z + Mathf.PerlinNoise(x * 0.035f, z * 0.009f + num) * 30f + x * 0.32f) * 0.023f, num) - 0.32f) * 2f), 3f);
			float num35 = (Mathf.PerlinNoise(x * 0.058f + num, z * 0.011f) - 0.5f) * 12f;
			num32 = num33 * (num35 - 9f * num34);
		}
		return FieldWinterRoute.Relief(-0.22f + num12 * num6 * (num7 * num8 + num10 + Mathf.Clamp01((num5 + 10f) / 25f) * num9 + num32) + num13 * num14, x, z, side);
	}

	public bool AuditGeometry(out string detail, float minimumCrest = 36f)
	{
		int columns = CrossSection.Length;
		int num = 0;
		float num2 = 0f;
		bool flag = false;
		foreach (KeyValuePair<int, RidgePair> item in active)
		{
			RidgePair value = item.Value;
			flag |= value.Left.Vertices[0].x < 0f && value.Right.Vertices[0].x > 0f;
			if (!HasPhysicalContact(value.Left, -1) || !HasPhysicalContact(value.Right, 1))
			{
				detail = $"Missing canyon collision at {item.Key}: " + $"left={value.Left.Collider.sharedMesh != null} right={value.Right.Collider.sharedMesh != null}";
				return false;
			}
			Vector3[] vertices = value.Left.Vertices;
			for (int i = 0; i < vertices.Length; i++)
			{
				Vector3 vector = vertices[i];
				num2 = Mathf.Max(num2, vector.y);
			}
			vertices = value.Right.Vertices;
			for (int i = 0; i < vertices.Length; i++)
			{
				Vector3 vector2 = vertices[i];
				num2 = Mathf.Max(num2, vector2.y);
			}
			if (active.TryGetValue(item.Key + 1, out var value2))
			{
				if (!MatchingEdge(value.Left, value2.Left, columns) || !MatchingEdge(value.Right, value2.Right, columns))
				{
					detail = "Discontinuous rock seam between " + item.Key + " and " + (item.Key + 1);
					return false;
				}
				num += 2;
			}
		}
		detail = $"Canyon chunks {active.Count}, shared edges {num}, crest {num2:0.0} m, texture {albedo != null}";
		if (active.Count >= 9 && flag && num >= 16 && num2 > minimumCrest)
		{
			return albedo != null;
		}
		return false;
	}

	private static bool HasPhysicalContact(Ridge ridge, int side)
	{
		if (ridge.Collider.sharedMesh != ridge.CollisionMesh || !ridge.Collider.enabled || !ridge.Root.activeInHierarchy)
		{
			return false;
		}
		Ray ray = new Ray(ridge.Root.transform.TransformPoint(new Vector3(side * 108, 175f, 160f)), Vector3.down);
		if (ridge.Collider.Raycast(ray, out var hitInfo, 180f))
		{
			return hitInfo.point.y > -0.5f;
		}
		return false;
	}

	private static bool MatchingEdge(Ridge previous, Ridge next, int columns)
	{
		int num = (previous.Rows - 1) * columns;
		for (int i = 0; i < columns; i++)
		{
			int num2 = num + i;
			if ((previous.Vertices[num2] + previous.Root.transform.localPosition - next.Vertices[i] - next.Root.transform.localPosition).sqrMagnitude > 1E-06f || (previous.Normals[num2] - next.Normals[i]).sqrMagnitude > 1E-06f || (previous.Uv[num2] - next.Uv[i]).sqrMagnitude > 1E-06f)
			{
				return false;
			}
		}
		return true;
	}

	private void OnDestroy()
	{
		foreach (RidgePair value in active.Values)
		{
			Free(value);
		}
		foreach (RidgePair item in spare)
		{
			Free(item);
		}
		if (rock != null)
		{
			UnityEngine.Object.Destroy(rock);
		}
		if (albedo != null)
		{
			UnityEngine.Object.Destroy(albedo);
		}
		if (gravel != null)
		{
			UnityEngine.Object.Destroy(gravel);
		}
		if (gravelTexture != null)
		{
			UnityEngine.Object.Destroy(gravelTexture);
		}
		if (ballastMesh != null)
		{
			UnityEngine.Object.Destroy(ballastMesh);
		}
		if (bridgeBallastMesh != null)
		{
			UnityEngine.Object.Destroy(bridgeBallastMesh);
		}
		if (terrainMesh != null)
		{
			UnityEngine.Object.Destroy(terrainMesh);
		}
		if (terrainSurface != null)
		{
			UnityEngine.Object.Destroy(terrainSurface);
		}
		if (saltSurface != null)
		{
			UnityEngine.Object.Destroy(saltSurface);
		}
		if (sandTexture != null)
		{
			UnityEngine.Object.Destroy(sandTexture);
		}
		if (saltTexture != null)
		{
			UnityEngine.Object.Destroy(saltTexture);
		}
		if (rockNormal != null)
		{
			UnityEngine.Object.Destroy(rockNormal);
		}
		if (sandNormal != null)
		{
			UnityEngine.Object.Destroy(sandNormal);
		}
		if (gravelNormal != null)
		{
			UnityEngine.Object.Destroy(gravelNormal);
		}
		if (groundDetailMaterials != null)
		{
			Material[] array = groundDetailMaterials;
			for (int i = 0; i < array.Length; i++)
			{
				UnityEngine.Object.Destroy(array[i]);
			}
		}
	}

	internal void DetachWorldCollision()
	{
		foreach (RidgePair value in active.Values)
		{
			DetachCollision(value);
		}
		foreach (RidgePair item in spare)
		{
			DetachCollision(item);
		}
	}

	private static void DetachCollision(RidgePair pair)
	{
		DetachCollision(pair.Left.Collider);
		DetachCollision(pair.Right.Collider);
		if (pair.Detail != null)
		{
			DetachCollision(pair.Detail.GetComponent<MeshCollider>());
		}
	}

	private static void Free(RidgePair pair)
	{
		DetachCollision(pair);
		if (pair.Left.Mesh != null)
		{
			UnityEngine.Object.Destroy(pair.Left.Mesh);
		}
		if (pair.Right.Mesh != null)
		{
			UnityEngine.Object.Destroy(pair.Right.Mesh);
		}
		if (pair.Left.CollisionMesh != null)
		{
			UnityEngine.Object.Destroy(pair.Left.CollisionMesh);
		}
		if (pair.Right.CollisionMesh != null)
		{
			UnityEngine.Object.Destroy(pair.Right.CollisionMesh);
		}
		if (pair.DebrisMesh != null)
		{
			UnityEngine.Object.Destroy(pair.DebrisMesh);
		}
		if (pair.Detail != null)
		{
			UnityEngine.Object.Destroy(pair.Detail.GetComponent<MeshFilter>().sharedMesh);
		}
		if (pair.OutcropCollisionMesh != null)
		{
			UnityEngine.Object.Destroy(pair.OutcropCollisionMesh);
		}
	}

	private static void DetachCollision(MeshCollider collider)
	{
		if (!(collider == null))
		{
			collider.enabled = false;
			collider.sharedMesh = null;
		}
	}

	private void InitializeGroundDetail(Shader shader)
	{
		groundDetailMaterials = new Material[6]
		{
			DetailMaterial(shader, "Dry country pebbles", new Color(0.49f, 0.4f, 0.3f)),
			DetailMaterial(shader, "Weathered bunchgrass", new Color(0.55f, 0.49f, 0.29f)),
			DetailMaterial(shader, "Desert saltbush leaves", new Color(0.35f, 0.38f, 0.23f)),
			DetailMaterial(shader, "Sun-bleached rail utility timber", new Color(0.33f, 0.27f, 0.2f)),
			DetailMaterial(shader, "Weathered telegraph cable", new Color(0.2f, 0.18f, 0.16f)),
			DetailMaterial(shader, "Ceramic telegraph insulators", new Color(0.62f, 0.58f, 0.47f))
		};
	}

	private static Material DetailMaterial(Shader shader, string name, Color color)
	{
		Material material = new Material(shader)
		{
			name = name,
			color = color,
			enableInstancing = true
		};
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.04f);
		}
		return material;
	}

	private static void AddWeatheredOutcrops(RidgePair pair, float origin, System.Random random, List<Vector3> vertices, List<int> faces, List<int> seams)
	{
		if (FieldWinterRoute.HideWeatheredOutcrops(origin))
		{
			return;
		}
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 9; j++)
			{
				float num = ((float)j + 0.25f + Next(random) * 0.5f) * 320f / 9f;
				float num2 = origin + num;
				if ((num2 > 18070f && num2 < 18507f) || RegionAt(num2) == 2)
				{
					continue;
				}
				float num3 = Mathf.Lerp(110f, 143f, Next(random));
				Ridge ridge = ((i < 0) ? pair.Left : pair.Right);
				for (int k = 0; k < 3; k++)
				{
					float num4 = num3 + (float)k * 2.2f;
					float z = num + (float)(k - 1) * 2.3f;
					float num5 = SampleRidgeFloor(ridge, num4, z);
					Vector3 vector = new Vector3(num4 * (float)i, num5 - 1.25f, z);
					float num6 = Mathf.Lerp(2.2f, 5.2f, Next(random));
					float num7 = num6 * Mathf.Lerp(0.6f, 1.32f, Next(random));
					int count = vertices.Count;
					float num8 = Next(random) * 7f;
					for (int l = 0; l < 4; l++)
					{
						for (int m = 0; m < 7; m++)
						{
							float f = num8 + (float)(m * 2) * MathF.PI / 7f;
							float num9 = num6 * Mathf.Lerp(0.78f, 1.13f, Next(random)) * (1f - (float)l * 0.16f);
							vertices.Add(vector + new Vector3(Mathf.Cos(f) * num9 - (float)(i * l) * 0.39f, num7 * ((float)l / 3f + Next(random) * 0.13f), Mathf.Sin(f) * num9 * 0.73f));
						}
					}
					for (int n = 0; n < 3; n++)
					{
						for (int num10 = 0; num10 < 7; num10++)
						{
							int num11 = count + n * 7 + num10;
							int num12 = count + n * 7 + (num10 + 1) % 7;
							int item = num11 + 7;
							int item2 = num12 + 7;
							List<int> obj = ((n == 1 && num10 % 3 != 0) ? seams : faces);
							obj.Add(num11);
							obj.Add(item);
							obj.Add(num12);
							obj.Add(item);
							obj.Add(item2);
							obj.Add(num12);
						}
					}
					for (int num13 = 1; num13 < 6; num13++)
					{
						faces.Add(count + 21);
						faces.Add(count + 22 + num13);
						faces.Add(count + 21 + num13);
					}
				}
			}
		}
	}

	private Transform CreateGroundDetail()
	{
		if (Release565Look && groundDetailMaterials.Length == 6)
		{
			Shader shader = groundDetailMaterials[0].shader;
			Array.Resize(ref groundDetailMaterials, DetailedTrackside ? 12 : 8);
			groundDetailMaterials[6] = DetailMaterial(shader, "Weathered ferric rock faces", new Color(0.49f, 0.31f, 0.2f));
			groundDetailMaterials[7] = DetailMaterial(shader, "Sun-bleached sediment seams", new Color(0.69f, 0.52f, 0.36f));
			if (DetailedTrackside)
			{
				groundDetailMaterials[8] = DetailMaterial(shader, "Compacted sand on service road", new Color(0.88f, 0.77f, 0.63f));
				groundDetailMaterials[9] = DetailMaterial(shader, "Gravel in service road wheel ruts", new Color(0.71f, 0.63f, 0.53f));
				groundDetailMaterials[8].mainTexture = sandTexture;
				groundDetailMaterials[9].mainTexture = sandTexture;
				groundDetailMaterials[10] = DetailMaterial(shader, "Desert shrub branches", new Color(0.37f, 0.25f, 0.16f));
				groundDetailMaterials[11] = DetailMaterial(shader, "Sunlit creosote foliage", new Color(0.54f, 0.55f, 0.3f));
			}
		}
		GameObject gameObject = new GameObject("Rail corridor scrub and stones");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		Mesh mesh = new Mesh
		{
			name = "Batched rail corridor detail"
		};
		mesh.MarkDynamic();
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterials = groundDetailMaterials;
		if (Release565Look)
		{
			gameObject.AddComponent<MeshCollider>();
		}
		return gameObject.transform;
	}

	private void BuildGroundDetail(RidgePair pair, int id)
	{
		float num = id * 320;
		Transform detail = pair.Detail;
		detail.localPosition = new Vector3(0f, 0f, num);
		System.Random random = new System.Random(52723 + 43183 * id);
		List<Vector3> list = new List<Vector3>(12000);
		List<int>[] array = new List<int>[6]
		{
			new List<int>(3600),
			new List<int>(4800),
			new List<int>(4800),
			new List<int>(1024),
			new List<int>(1024),
			new List<int>(512)
		};
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 40; j++)
			{
				float num2 = ((float)j + Next(random)) * 320f / 40f;
				float num3 = Mathf.Lerp(5.5f, 36f, Next(random));
				float num4 = num + num2;
				if (num4 > 18090f && num4 < 18487f)
				{
					continue;
				}
				int num5 = RegionAt(num4);
				for (int k = 0; k < 6; k++)
				{
					float num6 = Mathf.Clamp(num3 + (Next(random) - 0.5f) * 6f, 5f, 37f);
					float z = Mathf.Clamp(num2 + (Next(random) - 0.5f) * 10f, 0.5f, 319.5f);
					Vector3 center = new Vector3(num6 * (float)i, -0.193f, z);
					float num7 = Next(random);
					if (k < 3 || num5 == 2)
					{
						float num8 = Mathf.Lerp(0.045f, 0.39f, num7 * num7);
						AddDetailStone(center, num8, (num5 == 3) ? (num8 * 1.05f) : (num8 * 0.47f), random, list, array[0]);
					}
					else if (k < 5 || num5 == 3)
					{
						AddBunchgrass(center, Mathf.Lerp(0.19f, 0.58f, num7), random, list, array[1]);
					}
					else
					{
						AddSaltbush(center, Mathf.Lerp(0.36f, 0.8f, num7), random, list, array[2]);
					}
				}
			}
		}
		AddCanyonScree(pair, num, random, list, array[0]);
		AddTelegraphLine(num, list, array);
		if (SunlitMaterials)
		{
			AddShoulderStones(id, num, list, array[0]);
		}
		if (SculptedCliffs)
		{
			AddDesertScrub(pair, id, list, array);
		}
		if (Release565Look)
		{
			Array.Resize(ref array, 8);
			array[6] = new List<int>(5200);
			array[7] = new List<int>(1800);
			int count = list.Count;
			AddWeatheredOutcrops(pair, num, random, list, array[6], array[7]);
			MeshCollider component = detail.GetComponent<MeshCollider>();
			Mesh outcropCollisionMesh = pair.OutcropCollisionMesh;
			component.sharedMesh = null;
			outcropCollisionMesh.Clear();
			if (list.Count > count)
			{
				outcropCollisionMesh.SetVertices(list, count, list.Count - count);
				List<int> list2 = new List<int>(array[6].Count + array[7].Count);
				foreach (int item in array[6])
				{
					list2.Add(item - count);
				}
				foreach (int item2 in array[7])
				{
					list2.Add(item2 - count);
				}
				outcropCollisionMesh.SetTriangles(list2, 0);
				component.sharedMesh = outcropCollisionMesh;
			}
		}
		if (DetailedTrackside)
		{
			Array.Resize(ref array, 12);
			for (int l = 8; l < array.Length; l++)
			{
				array[l] = new List<int>();
			}
			AddServiceRoad(num, list, array);
			AddTracksideShrubs(id, list, array);
		}
		Mesh sharedMesh = detail.GetComponent<MeshFilter>().sharedMesh;
		sharedMesh.Clear();
		sharedMesh.SetVertices(list);
		if (DetailedTrackside)
		{
			List<Vector2> list3 = new List<Vector2>(list.Count);
			foreach (Vector3 item3 in list)
			{
				list3.Add(new Vector2(item3.x * 0.21f, (num + item3.z) * 0.21f));
			}
			sharedMesh.SetUVs(0, list3);
		}
		sharedMesh.subMeshCount = array.Length;
		for (int m = 0; m < array.Length; m++)
		{
			sharedMesh.SetTriangles(array[m], m, calculateBounds: false);
		}
		sharedMesh.RecalculateNormals();
		sharedMesh.RecalculateBounds();
		detail.gameObject.SetActive(list.Count > 0);
	}

	private static void AddServiceRoad(float origin, List<Vector3> vertices, List<int>[] faces)
	{
		if (FieldWinterRoute.LakeAtChunkOrigin(origin) || (origin + 320f > 18040f && origin < 18537f))
		{
			return;
		}
		float[] array = new float[6] { -2.15f, -1.17f, -0.73f, 0.73f, 1.17f, 2.15f };
		int count = vertices.Count;
		for (int i = 0; i <= 64; i++)
		{
			float num = (float)i * 5f;
			float num2 = origin + num;
			float num3 = 12.5f + 1.7f * Mathf.Sin(num2 * 0.023f) + 0.71f * Mathf.Sin(num2 * 0.071f);
			float num4 = Mathf.Lerp(0.83f, 1.15f, Mathf.PerlinNoise(num2 * 0.064f, 1.37f));
			for (int j = 0; j < array.Length; j++)
			{
				vertices.Add(new Vector3(num3 + array[j] * num4, -0.168f, num));
				if (i != 64 && j != array.Length - 1)
				{
					int num5 = count + i * array.Length + j;
					List<int> obj = faces[(j == 1 || j == 3) ? 9 : 8];
					obj.Add(num5);
					obj.Add(num5 + array.Length);
					obj.Add(num5 + 1);
					obj.Add(num5 + 1);
					obj.Add(num5 + array.Length);
					obj.Add(num5 + array.Length + 1);
				}
			}
		}
	}

	private static void AddTracksideShrubs(int id, List<Vector3> vertices, List<int>[] faces)
	{
		if (FieldWinterRoute.WinterChunk(id))
		{
			return;
		}
		float num = id * 320;
		System.Random random = new System.Random(10333 + 45197 * id);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 13; j++)
			{
				float num2 = ((float)j + 0.25f + 0.5f * Next(random)) * 320f / 13f;
				float num3 = num + num2;
				if (num3 > 18040f && num3 < 18537f)
				{
					continue;
				}
				int num4 = RegionAt(num3);
				if (num4 != 2 && (num4 != 3 || j % 3 == 0))
				{
					float num5 = Mathf.Lerp((i < 0) ? 9 : 18, 31f, Next(random));
					float num6 = Mathf.Lerp(0.66f, 1.45f, Next(random));
					Vector3 vector = new Vector3(num5 * (float)i, -0.19f, num2);
					for (int k = 0; k < 6; k++)
					{
						float f = 2.399963f * (float)k + Next(random) * 0.44f;
						Vector3 vector2 = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
						Vector3 vector3 = vector + vector2 * num6 * 0.15f;
						Vector3 vector4 = vector + vector2 * num6 * (0.25f + Next(random) * 0.26f) + Vector3.up * num6 * (0.43f + Next(random) * 0.39f);
						AddUtilityBeam(vector3, vector4, num6 * 0.034f, vertices, faces[10]);
						AddDetailStone(vector4, num6 * 0.28f, num6 * 0.23f, random, vertices, faces[11]);
						AddDetailStone(Vector3.Lerp(vector3, vector4, 0.73f) + vector2 * num6 * 0.14f, num6 * 0.19f, num6 * 0.15f, random, vertices, faces[2]);
					}
					AddBunchgrass(vector + Vector3.forward * num6, 0.39f * num6, random, vertices, faces[1]);
					AddDetailStone(vector - Vector3.forward * num6, num6 * 0.39f, num6 * 0.18f, random, vertices, faces[0]);
				}
			}
		}
	}

	private static void AddDesertScrub(RidgePair pair, int id, List<Vector3> vertices, List<int>[] faces)
	{
		if (FieldWinterRoute.WinterChunk(id))
		{
			return;
		}
		float num = id * 320;
		System.Random random = new System.Random(9701 + id * 41651);
		for (int i = -1; i <= 1; i += 2)
		{
			Ridge ridge = ((i < 0) ? pair.Left : pair.Right);
			for (int j = 0; j < 15; j++)
			{
				float num2 = ((float)j + 0.25f + 0.5f * Next(random)) * 320f / 15f;
				float num3 = num + num2;
				if (num3 > 18075f && num3 < 18522f)
				{
					continue;
				}
				int num4 = RegionAt(num3);
				if (num4 == 2 || (num4 == 3 && j % 3 != 0))
				{
					continue;
				}
				float num5 = Mathf.Lerp(44f, 68f, Next(random));
				float num6 = Mathf.Lerp(0.42f, (num4 == 4) ? 1.4f : 0.95f, Next(random));
				for (int k = 0; k < 5; k++)
				{
					float num7 = num5 + (Next(random) - 0.5f) * 4.4f;
					float z = num2 + (Next(random) - 0.5f) * 6.8f;
					Vector3 center = new Vector3((float)i * num7, SampleRidgeFloor(ridge, num7, z) - 0.035f, z);
					if (k < 2)
					{
						AddSaltbush(center, num6, random, vertices, faces[2]);
					}
					else
					{
						AddBunchgrass(center, num6 * 0.57f, random, vertices, faces[1]);
					}
				}
			}
		}
	}

	private static void AddShoulderStones(int id, float origin, List<Vector3> vertices, List<int> faces)
	{
		if (FieldWinterRoute.LakeAtChunkOrigin(origin))
		{
			return;
		}
		System.Random random = new System.Random(7919 + id * 20261);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 28; j++)
			{
				float num = ((float)j + 0.2f + Next(random) * 0.6f) * 320f / 28f;
				if (!(origin + num > 18070f) || !(origin + num < 18507f))
				{
					float num2 = Mathf.Lerp(3.4f, 8.8f, Next(random) * Next(random));
					for (int k = 0; k < 6; k++)
					{
						float num3 = Mathf.Max(3.15f, num2 + (Next(random) - 0.5f) * 1.6f);
						float z = Mathf.Clamp(num + (Next(random) - 0.5f) * 4f, 0.4f, 319.6f);
						float num4 = Mathf.Lerp(0.045f, 0.22f, Next(random) * Next(random));
						AddDetailStone(new Vector3((float)i * num3, -0.19f, z), num4, num4 * 0.42f, random, vertices, faces);
					}
				}
			}
		}
	}

	private static void AddCanyonScree(RidgePair pair, float origin, System.Random random, List<Vector3> vertices, List<int> indices)
	{
		if (FieldWinterRoute.LakeAtChunkOrigin(origin))
		{
			return;
		}
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 13; j++)
			{
				float num = ((float)j + 0.17f + Next(random) * 0.64f) * 320f / 13f;
				if (!(origin + num > 18080f) || !(origin + num < 18497f))
				{
					float num2 = Mathf.Lerp(39f, 73f, Next(random));
					for (int k = 0; k < 9; k++)
					{
						float num3 = (float)k / 8f;
						float num4 = num2 - 14f * num3;
						float z = Mathf.Clamp(num + (Next(random) - 0.5f) * (3f + num3 * 12f), 0.5f, 319.5f);
						float num5 = SampleRidgeFloor((i < 0) ? pair.Left : pair.Right, num4, z);
						float num6 = Mathf.Lerp(0.12f, 0.73f, (1f - num3) * Next(random));
						AddDetailStone(new Vector3((float)i * num4, num5 - num6 * 0.1f, z), num6, num6 * Mathf.Lerp(0.41f, 0.82f, Next(random)), random, vertices, indices);
					}
				}
			}
		}
	}

	private static float SampleRidgeFloor(Ridge ridge, float x, float z)
	{
		if (x < CrossSection[0])
		{
			return -0.183f;
		}
		int i;
		for (i = 0; x > CrossSection[i + 1]; i++)
		{
		}
		int num = CrossSection.Length;
		float num2 = z * (float)(ridge.Rows - 1) / 320f;
		int num3 = Mathf.FloorToInt(num2);
		float num4 = Mathf.InverseLerp(CrossSection[i], CrossSection[i + 1], x);
		float num5 = num2 - (float)num3;
		int num6 = num3 * num + i;
		int num7 = num6 + 1;
		int num8 = num6 + num;
		int num9 = num8 + 1;
		float b = ((num4 + num5 <= 1f) ? (ridge.Vertices[num6].y + (ridge.Vertices[num7].y - ridge.Vertices[num6].y) * num4 + (ridge.Vertices[num8].y - ridge.Vertices[num6].y) * num5) : (ridge.Vertices[num9].y + (ridge.Vertices[num8].y - ridge.Vertices[num9].y) * (1f - num4) + (ridge.Vertices[num7].y - ridge.Vertices[num9].y) * (1f - num5)));
		return Mathf.Max(-0.183f, b);
	}

	private static void AddTelegraphLine(float origin, List<Vector3> vertices, List<int>[] indices)
	{
		for (int i = 10; i < 320; i += 40)
		{
			float num = origin + (float)i;
			if (num + 40f > 18080f && num < 18497f)
			{
				continue;
			}
			float num2 = TelegraphHeight(num);
			Vector3 vector = new Vector3(35.7f, num2, i);
			AddUtilityBeam(new Vector3(35.7f, -0.22f, i), vector + Vector3.up * 0.17f, 0.11f, vertices, indices[3]);
			AddUtilityBeam(vector + Vector3.left * 0.94f, vector + Vector3.right * 0.94f, 0.067f, vertices, indices[3]);
			for (int j = -1; j <= 1; j += 2)
			{
				Vector3 vector2 = vector + Vector3.right * ((float)j * 0.75f);
				AddUtilityBeam(vector2, vector2 + Vector3.up * 0.18f, 0.067f, vertices, indices[5]);
				vector2 += Vector3.up * 0.17f;
				Vector3 b = vector2 + new Vector3(0f, TelegraphHeight(num + 40f) - num2, 40f);
				Vector3 start = vector2;
				for (int k = 1; k <= 6; k++)
				{
					float num3 = (float)k / 6f;
					Vector3 vector3 = Vector3.Lerp(vector2, b, num3) - Vector3.up * (4f * num3 * (1f - num3) * 0.54f);
					AddUtilityBeam(start, vector3, 0.018f, vertices, indices[4]);
					start = vector3;
				}
			}
		}
	}

	private static float TelegraphHeight(float z)
	{
		return 4.68f + Mathf.PerlinNoise(z * 0.0081f, 0.93f) * 0.34f;
	}

	private static void AddUtilityBeam(Vector3 start, Vector3 end, float radius, List<Vector3> vertices, List<int> indices)
	{
		Vector3 normalized = (end - start).normalized;
		Vector3 vector = Vector3.Cross(rhs: (Mathf.Abs(normalized.y) > 0.98f) ? Vector3.forward : Vector3.up, lhs: normalized).normalized * radius;
		Vector3 vector2 = Vector3.Cross(normalized, vector);
		int count = vertices.Count;
		vertices.Add(start - vector - vector2);
		vertices.Add(start + vector - vector2);
		vertices.Add(start + vector + vector2);
		vertices.Add(start - vector + vector2);
		vertices.Add(end - vector - vector2);
		vertices.Add(end + vector - vector2);
		vertices.Add(end + vector + vector2);
		vertices.Add(end - vector + vector2);
		for (int i = 0; i < 4; i++)
		{
			int num = count + i;
			int num2 = count + (i + 1) % 4;
			int item = num + 4;
			int item2 = num2 + 4;
			indices.Add(num);
			indices.Add(num2);
			indices.Add(item);
			indices.Add(item);
			indices.Add(num2);
			indices.Add(item2);
		}
		indices.Add(count);
		indices.Add(count + 2);
		indices.Add(count + 1);
		indices.Add(count);
		indices.Add(count + 3);
		indices.Add(count + 2);
		indices.Add(count + 4);
		indices.Add(count + 5);
		indices.Add(count + 6);
		indices.Add(count + 4);
		indices.Add(count + 6);
		indices.Add(count + 7);
	}

	private static void AddDetailStone(Vector3 center, float radius, float height, System.Random random, List<Vector3> vertices, List<int> indices)
	{
		int count = vertices.Count;
		float num = Next(random) * MathF.PI * 2f;
		for (int i = 0; i < 6; i++)
		{
			float f = num + (float)i * MathF.PI / 3f;
			float num2 = radius * Mathf.Lerp(0.71f, 1.22f, Next(random));
			vertices.Add(center + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2));
		}
		vertices.Add(center + new Vector3((Next(random) - 0.5f) * radius, height, radius * 0.14f));
		for (int j = 0; j < 6; j++)
		{
			indices.Add(count + j);
			indices.Add(count + 6);
			indices.Add(count + (j + 1) % 6);
		}
	}

	private static void AddBunchgrass(Vector3 center, float height, System.Random random, List<Vector3> vertices, List<int> indices)
	{
		float num = Next(random) * MathF.PI * 2f;
		for (int i = 0; i < 9; i++)
		{
			float f = num + (float)i * 2.399963f;
			Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 vector2 = Vector3.Cross(vector, Vector3.up) * (height * 0.045f);
			Vector3 vector3 = center + vector * (height * Next(random) * 0.22f);
			Vector3 vector4 = vector3 + Vector3.up * (height * 0.53f) + vector * (height * 0.19f);
			Vector3 c = vector3 + Vector3.up * (height * Mathf.Lerp(0.63f, 1.16f, Next(random))) + vector * (height * Mathf.Lerp(0.31f, 0.79f, Next(random)));
			AddDoubleSidedFace(vector3 - vector2, vector3 + vector2, vector4, vertices, indices);
			AddDoubleSidedFace(vector4 - vector2 * 0.55f, vector4 + vector2 * 0.55f, c, vertices, indices);
		}
	}

	private static void AddSaltbush(Vector3 center, float height, System.Random random, List<Vector3> vertices, List<int> indices)
	{
		float num = Next(random) * MathF.PI * 2f;
		for (int i = 0; i < 11; i++)
		{
			float f = num + (float)i * 2.399963f;
			Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 vector2 = center + Vector3.up * (height * Mathf.Lerp(0.25f, 0.78f, Next(random))) + vector * (height * Mathf.Lerp(0.19f, 0.69f, Next(random)));
			Vector3 c = vector2 + Vector3.up * (height * 0.24f) + vector * (height * 0.19f);
			Vector3 vector3 = Vector3.Cross(vector, Vector3.up) * (height * 0.11f);
			AddDoubleSidedFace(center + vector3 * 0.18f, center - vector3 * 0.18f, vector2, vertices, indices);
			AddDoubleSidedFace(vector2 + vector3, vector2 - vector3, c, vertices, indices);
		}
	}

	private static void AddDoubleSidedFace(Vector3 a, Vector3 b, Vector3 c, List<Vector3> vertices, List<int> indices)
	{
		int count = vertices.Count;
		vertices.Add(a);
		vertices.Add(b);
		vertices.Add(c);
		indices.Add(count);
		indices.Add(count + 1);
		indices.Add(count + 2);
		vertices.Add(a);
		vertices.Add(c);
		vertices.Add(b);
		indices.Add(count + 3);
		indices.Add(count + 4);
		indices.Add(count + 5);
	}

	private static Texture2D AttachSurfaceNormal(Material material, Texture2D source, float strength)
	{
		if (source == null || !material.HasProperty("_BumpMap"))
		{
			return null;
		}
		Color32[] pixels = source.GetPixels32();
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true, linear: true)
		{
			name = material.name + " micro-relief",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		float[] array = new float[65536];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				Color32 color = pixels[i * source.height / 256 * source.width + j * source.width / 256];
				array[i * 256 + j] = ((float)(int)color.r * 0.21f + (float)(int)color.g * 0.72f + (float)(int)color.b * 0.07f) / 255f;
			}
		}
		Color32[] array2 = new Color32[65536];
		for (int k = 0; k < 256; k++)
		{
			for (int l = 0; l < 256; l++)
			{
				float num = array[k * 256 + (l + 1) % 256] - array[k * 256 + (l + 256 - 1) % 256];
				float num2 = array[(k + 1) % 256 * 256 + l] - array[(k + 256 - 1) % 256 * 256 + l];
				Vector3 normalized = new Vector3((0f - strength) * num, (0f - strength) * num2, 1f).normalized;
				array2[k * 256 + l] = new Color32(byte.MaxValue, PackNormal(normalized.y), byte.MaxValue, PackNormal(normalized.x));
			}
		}
		texture2D.SetPixels32(array2);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		material.SetTexture("_BumpMap", texture2D);
		material.EnableKeyword("_NORMALMAP");
		return texture2D;
	}

	private static byte PackNormal(float coordinate)
	{
		return (byte)Mathf.RoundToInt((coordinate * 0.5f + 0.5f) * 255f);
	}

	static TrainCanyon()
	{
		FieldWinterRoute.Extend(ref RegionNames, ref RidgeColors, ref FloorColors, ref DayHaze, ref RidgeScale);
	}
}
