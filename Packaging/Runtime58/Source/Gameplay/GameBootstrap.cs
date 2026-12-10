using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class GameBootstrap
{
	public struct MapDef
	{
		public string name;

		public float amp;

		public float freq;

		public float ridge;

		public bool channel;

		public float channelBed;

		public int waterPlane;

		public float water;

		public Color floor;

		public Color waterTint;

		public int trees;

		public int treeStyle;

		public Color ambient;

		public Color sun;

		public float sunInt;

		public Color fog;

		public float fogDensity;
	}

	public static Transform World;

	private static readonly Dictionary<(int, int, int, int, int, int), Material> _colorCache = new Dictionary<(int, int, int, int, int, int), Material>();

	private static readonly HashSet<Material> _cachedMats = new HashSet<Material>();

	private static readonly Dictionary<Material, Material> _origin = new Dictionary<Material, Material>();

	public static Light SunLight;

	public static Vector3 BaseSpawn;

	public static bool HasBaseSpawn;

	public static bool Night;

	public static bool ForceNight;

	public static bool ForceDay;

	public const float MapSize = 500f;

	public const float HillAmp = 3.5f;

	public const float RiverX = 40f;

	public const float RiverHalf = 10f;

	public const float WaterLevel = -0.8f;

	public static readonly MapDef[] Maps = new MapDef[8]
	{
		new MapDef
		{
			name = Lang.T("Лес", "Forest"),
			amp = 3.5f,
			freq = 0.025f,
			ridge = 0f,
			channel = true,
			channelBed = -2f,
			waterPlane = 1,
			water = -0.8f,
			floor = new Color(0.22f, 0.38f, 0.18f),
			waterTint = new Color(0.2f, 0.45f, 0.85f, 0.6f),
			trees = 950,
			treeStyle = 0,
			ambient = new Color(0.35f, 0.37f, 0.4f),
			sun = new Color(1f, 0.96f, 0.86f),
			sunInt = 1.1f,
			fog = new Color(0.6f, 0.7f, 0.6f),
			fogDensity = 0f
		},
		new MapDef
		{
			name = Lang.T("Холмы", "Hills"),
			amp = 9f,
			freq = 0.02f,
			ridge = 0f,
			channel = true,
			channelBed = -2f,
			waterPlane = 1,
			water = -0.8f,
			floor = new Color(0.25f, 0.42f, 0.2f),
			waterTint = new Color(0.2f, 0.45f, 0.85f, 0.6f),
			trees = 220,
			treeStyle = 0,
			ambient = new Color(0.35f, 0.37f, 0.4f),
			sun = new Color(1f, 0.96f, 0.86f),
			sunInt = 1.1f,
			fog = new Color(0.6f, 0.7f, 0.6f),
			fogDensity = 0f
		},
		new MapDef
		{
			name = Lang.T("Арена", "Arena"),
			amp = 0.5f,
			freq = 0.03f,
			ridge = 0f,
			channel = false,
			channelBed = 0f,
			waterPlane = 0,
			water = -0.8f,
			floor = new Color(0.55f, 0.5f, 0.32f),
			waterTint = new Color(0.2f, 0.45f, 0.85f, 0.6f),
			trees = 60,
			treeStyle = 0,
			ambient = new Color(0.4f, 0.4f, 0.42f),
			sun = new Color(1f, 0.97f, 0.9f),
			sunInt = 1.15f,
			fog = new Color(0.7f, 0.7f, 0.65f),
			fogDensity = 0f
		},
		new MapDef
		{
			name = Lang.T("Пустыня", "Desert"),
			amp = 4f,
			freq = 0.014f,
			ridge = 1.4f,
			channel = false,
			channelBed = 0f,
			waterPlane = 0,
			water = -0.8f,
			floor = new Color(0.8f, 0.69f, 0.42f),
			waterTint = new Color(0.2f, 0.45f, 0.85f, 0.6f),
			trees = 40,
			treeStyle = 2,
			ambient = new Color(0.52f, 0.46f, 0.34f),
			sun = new Color(1f, 0.92f, 0.72f),
			sunInt = 1.3f,
			fog = new Color(0.86f, 0.78f, 0.58f),
			fogDensity = 0.006f
		},
		new MapDef
		{
			name = Lang.T("Снег", "Snow"),
			amp = 4f,
			freq = 0.022f,
			ridge = 0.6f,
			channel = true,
			channelBed = -1.5f,
			waterPlane = 1,
			water = -0.8f,
			floor = new Color(0.86f, 0.89f, 0.93f),
			waterTint = new Color(0.6f, 0.78f, 0.85f, 0.6f),
			trees = 110,
			treeStyle = 1,
			ambient = new Color(0.55f, 0.58f, 0.62f),
			sun = new Color(0.85f, 0.9f, 1f),
			sunInt = 1f,
			fog = new Color(0.82f, 0.86f, 0.92f),
			fogDensity = 0.008f
		},
		new MapDef
		{
			name = Lang.T("Каньон", "Canyon"),
			amp = 6f,
			freq = 0.02f,
			ridge = 2.5f,
			channel = true,
			channelBed = -6f,
			waterPlane = 0,
			water = -5f,
			floor = new Color(0.56f, 0.34f, 0.22f),
			waterTint = new Color(0.2f, 0.45f, 0.85f, 0.6f),
			trees = 28,
			treeStyle = 3,
			ambient = new Color(0.45f, 0.38f, 0.32f),
			sun = new Color(1f, 0.88f, 0.7f),
			sunInt = 1.2f,
			fog = new Color(0.7f, 0.55f, 0.42f),
			fogDensity = 0.004f
		},
		new MapDef
		{
			name = Lang.T("Острова", "Islands"),
			amp = 3f,
			freq = 0.03f,
			ridge = 0.4f,
			channel = false,
			channelBed = 0f,
			waterPlane = 2,
			water = 0.9f,
			floor = new Color(0.2f, 0.46f, 0.24f),
			waterTint = new Color(0.15f, 0.5f, 0.7f, 0.55f),
			trees = 130,
			treeStyle = 4,
			ambient = new Color(0.42f, 0.48f, 0.5f),
			sun = new Color(1f, 0.97f, 0.85f),
			sunInt = 1.2f,
			fog = new Color(0.55f, 0.72f, 0.78f),
			fogDensity = 0.004f
		},
		new MapDef
		{
			name = Lang.T("Горы", "Mountains"),
			amp = 12f,
			freq = 0.015f,
			ridge = 3f,
			channel = true,
			channelBed = -2f,
			waterPlane = 1,
			water = -0.8f,
			floor = new Color(0.5f, 0.5f, 0.53f),
			waterTint = new Color(0.3f, 0.5f, 0.75f, 0.6f),
			trees = 80,
			treeStyle = 1,
			ambient = new Color(0.45f, 0.47f, 0.52f),
			sun = new Color(0.95f, 0.96f, 1f),
			sunInt = 1.05f,
			fog = new Color(0.7f, 0.74f, 0.8f),
			fogDensity = 0.005f
		}
	};

	public static int MapVariant = 0;

	private static Mesh terrainMesh;

	private static Vector3[] terrainVerts;

	private static MeshCollider terrainCol;

	private static int terrainVside;

	private static float terrainHalf;

	private static float terrainStep;

	private static readonly string[] _grassModels = new string[8] { "Grass/grass", "Grass/grass_large", "Grass/grass_leafs", "Grass/grass", "Grass/grass_leafs", "Grass/flower_yellowA", "Grass/flower_redA", "Grass/plant_bushSmall" };

	private static bool _grassFailed;

	private static readonly string[] _treeModels = new string[6] { "Trees/tree_default", "Trees/tree_oak", "Trees/tree_detailed", "Trees/tree_pineRoundA", "Trees/tree_pineDefaultA", "Trees/tree_fat" };

	private static bool _treeModelsFailed;

	private static Shader _std;

	public static MapDef Cur => Maps[Mathf.Clamp(MapVariant, 0, Maps.Length - 1)];

	public static int MapCount => Maps.Length;

	public static bool MapHasRiver => Cur.channel;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Boot()
	{
		if (!(UnityEngine.Object.FindFirstObjectByType<GameRoot>() != null))
		{
			Camera[] array = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
			for (int i = 0; i < array.Length; i++)
			{
				UnityEngine.Object.Destroy(array[i].gameObject);
			}
			AudioListener[] array2 = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
			for (int i = 0; i < array2.Length; i++)
			{
				UnityEngine.Object.Destroy(array2[i]);
			}
			if (Application.productName == "ZombieShooterModelViewer" || HasArg("-modelviewer"))
			{
				Debug.Log("BOOT: model viewer mode");
				new GameObject("ModelViewerApp").AddComponent<ModelViewerApp>();
			}
			else
			{
				Debug.Log("BOOT: game mode");
				new GameObject("GameRoot").AddComponent<GameRoot>();
			}
		}
	}

	private static bool HasArg(string name)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		for (int i = 0; i < commandLineArgs.Length; i++)
		{
			if (string.Equals(commandLineArgs[i], name, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	public static void BuildWorld()
	{
		if (World != null)
		{
			return;
		}
		World = new GameObject("World").transform;
		HasBaseSpawn = false;
		ModRuntime.Load();
		if (LanManager.Instance != null && LanManager.Instance.Active)
		{
			UnityEngine.Random.InitState(LanManager.Instance.WorldSeed);
		}
		MapDef cur = Cur;
		Night = false;
		GameObject gameObject = new GameObject("Sun");
		gameObject.transform.SetParent(World);
		Light light = (SunLight = gameObject.AddComponent<Light>());
		light.type = LightType.Directional;
		light.intensity = (Night ? 0.28f : cur.sunInt);
		light.color = (Night ? new Color(0.55f, 0.62f, 0.85f) : cur.sun);
		gameObject.transform.rotation = Quaternion.Euler(Night ? 62f : 50f, Night ? 20f : (-30f), 0f);
		RenderSettings.ambientLight = (Night ? new Color(cur.ambient.r * 0.22f + 0.03f, cur.ambient.g * 0.24f + 0.04f, cur.ambient.b * 0.3f + 0.07f) : cur.ambient);
		if (RenderSettings.fog = cur.fogDensity > 0f || Night)
		{
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = (Night ? new Color(0.04f, 0.05f, 0.1f) : cur.fog);
			RenderSettings.fogDensity = (Night ? Mathf.Max(cur.fogDensity, 0.006f) : cur.fogDensity);
		}
		VisualFx.Apply(World, light);
		MapLandscape.ApplyAtmosphere(World, light);
		GameMusic.Spawn(World);
		if (CustomMapRuntime.Document != null)
		{
			CustomMapRuntime.Build(World);
		}
		else
		{
			BuildTerrain();
			if (cur.waterPlane != 0)
			{
				BuildWater();
			}
			MapLandscape.Build(World);
			for (int i = 0; i < cur.trees; i++)
			{
				float f = (float)i * 2.39996f;
				float num = 12f + (float)(i % 30) * 8f;
				float num2 = Mathf.Cos(f) * num;
				float z = Mathf.Sin(f) * num;
				if ((!cur.channel || !(Mathf.Abs(num2 - 40f) < 12f)) && (cur.waterPlane != 2 || !(Hill(num2, z) < cur.water + 0.3f)) && MapVariant != 2 && !MapLandscape.ClearScenery(num2, z))
				{
					FieldLoad.TreeAt(new Vector3(num2, 0f, z), i, cur.treeStyle);
				}
			}
			ScatterGrass(cur);
			ScatterWreckage(cur);
		}
		GameObject gameObject2 = new GameObject("Player");
		gameObject2.transform.SetParent(World);
		gameObject2.transform.position = BaseSpawnPoint();
		gameObject2.AddComponent<PlayerController>();
		gameObject2.AddComponent<PlayerUpgrades>();
		
		GameObject gameObject3 = new GameObject("GameManager");
		gameObject3.transform.SetParent(World);
		gameObject3.AddComponent<GameManager>();
		GameObject gameObject4 = new GameObject("DebugOverlay");
		gameObject4.transform.SetParent(World);
		gameObject4.AddComponent<DebugOverlay>();
	}

	public static void DestroyWorld()
	{
		FieldGeometry.ClearBlasts();
		if (TravelerMode.Active != null)
		{
			TravelerMode.Active.ReleaseWorld();
		}
		if (DeathTrain.Active != null)
		{
			DeathTrain.Active.GetComponent<TrainCanyon>()?.DetachWorldCollision();
		}
		if (World != null)
		{
			UnityEngine.Object.Destroy(World.gameObject);
		}
		World = null;
		if (terrainMesh != null)
		{
			UnityEngine.Object.Destroy(terrainMesh);
		}
		terrainMesh = null;
		terrainCol = null;
		terrainVerts = null;
		HasBaseSpawn = false;
	}

	public static Vector3 PlayerSpawn()
	{
		if (!HasBaseSpawn)
		{
			return RandomSpawnPoint();
		}
		return BaseSpawn;
	}

	public static void BuildStarterBase(Vector3 nearSpawn, PlayerController owner)
	{
		BaseSpawn = nearSpawn;
		HasBaseSpawn = true;
		GameRoot.BaseLost = false;
		Vector3 vector = nearSpawn + new Vector3(0f, 0f, 6f);
		Dispenser dispenser = Place(1, vector, 0f) as Dispenser;
		if (dispenser != null)
		{
			dispenser.Critical = true;
		}
		float num = 4f;
		Place(3, vector + new Vector3(0f, 0f, num), 0f);
		Place(3, vector + new Vector3(num, 0f, 0f), 90f);
		Place(3, vector + new Vector3(0f - num, 0f, 0f), 90f);
		Buildable Place(int type, Vector3 p, float yaw)
		{
			GameObject gameObject = Buildable.Create(type, new Vector3(p.x, Hill(p.x, p.z), p.z), Quaternion.Euler(0f, yaw, 0f), owner);
			Buildable buildable = ((gameObject != null) ? gameObject.GetComponent<Buildable>() : null);
			if (buildable != null)
			{
				buildable.LoadState(1, 9999f, 0);
			}
			return buildable;
		}
	}

	public static float Hill(float x, float z)
	{
		return HeightFor(MapVariant, x, z);
	}

	public static float HeightFor(int map, float x, float z)
	{
		if (CustomMapRuntime.Document == null)
		{
			return MapLandscape.ShapeHeight(map, x, z, BaseHeight(map, x, z));
		}
		return CustomMapRuntime.Height(x, z);
	}

	public static float BaseHeight(int map, float x, float z)
	{
		MapDef mapDef = Maps[Mathf.Clamp(map, 0, Maps.Length - 1)];
		float num = (Mathf.PerlinNoise(x * mapDef.freq + 100f, z * mapDef.freq + 100f) - 0.5f) * 2f * mapDef.amp;
		if (mapDef.ridge > 0f)
		{
			float num2 = 1f - Mathf.Abs(Mathf.PerlinNoise(x * mapDef.freq * 2f + 500f, z * mapDef.freq * 2f + 500f) - 0.5f) * 2f;
			num += num2 * num2 * mapDef.ridge;
		}
		if (mapDef.channel)
		{
			float num3 = Mathf.Abs(x - 40f);
			if (num3 < 10f)
			{
				float b = Mathf.SmoothStep(mapDef.channelBed, num, num3 / 10f);
				num = Mathf.Min(num, b);
			}
		}
		return num;
	}

	public static Vector3 CenterSpawnPoint()
	{
		MapDef cur = Cur;
		float x = 0f;
		float z = 0f;
		if (cur.waterPlane == 2 && Hill(0f, 0f) < cur.water + 0.5f)
		{
			for (float num = 8f; num <= 140f; num += 8f)
			{
				for (int i = 0; i < 12; i++)
				{
					float f = (float)i * (MathF.PI / 6f);
					float num2 = Mathf.Cos(f) * num;
					float num3 = Mathf.Sin(f) * num;
					if (Hill(num2, num3) > cur.water + 0.5f)
					{
						x = num2;
						z = num3;
						num = 999f;
						break;
					}
				}
			}
		}
		return new Vector3(x, Hill(x, z) + 1.5f, z);
	}

	public static Vector3 BaseSpawnPoint()
	{
		if (CustomMapRuntime.Document != null)
		{
			return CustomMapRuntime.Document.playerSpawn;
		}
		int num = UnityEngine.Random.Range(0, 3);
		for (int i = 0; i < 60; i++)
		{
			float x;
			float z;
			switch (num)
			{
			case 0:
			{
				float f2 = UnityEngine.Random.Range(0f, MathF.PI * 2f);
				float num5 = UnityEngine.Random.Range(0f, 28f);
				x = Mathf.Cos(f2) * num5;
				z = Mathf.Sin(f2) * num5;
				break;
			}
			case 1:
			{
				float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
				float num4 = UnityEngine.Random.Range(60f, 140f);
				x = Mathf.Cos(f) * num4;
				z = Mathf.Sin(f) * num4;
				break;
			}
			default:
			{
				float num2 = UnityEngine.Random.Range(-180f, 180f);
				float num3 = UnityEngine.Random.Range(172f, 198f) * ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f);
				if (UnityEngine.Random.value < 0.5f)
				{
					x = num2;
					z = num3;
				}
				else
				{
					x = num3;
					z = num2;
				}
				break;
			}
			}
			if (MapLandscape.SpawnGround(x, z) && !MapSites.NearAny(x, z, 25f))
			{
				return new Vector3(x, Hill(x, z) + 1.5f, z);
			}
		}
		return OldBaseSpawnPoint();
	}

	private static Vector3 OldBaseSpawnPoint()
	{
		MapDef cur = Cur;
		float num = 200f;
		for (int i = 0; i < 40; i++)
		{
			float f = UnityEngine.Random.Range(0f, MathF.PI * 2f);
			float num2 = UnityEngine.Random.Range(48f, 66f);
			float num3 = Mathf.Cos(f) * num2;
			float num4 = Mathf.Sin(f) * num2;
			if (!(Mathf.Abs(num3) > num) && !(Mathf.Abs(num4) > num))
			{
				bool num5 = cur.channel && Mathf.Abs(num3 - 40f) < 13f;
				bool flag = cur.waterPlane == 2 && Hill(num3, num4) < cur.water + 0.5f;
				if (!(num5 || flag) && !MapLandscape.Reserved(num3, num4, 5f))
				{
					return new Vector3(num3, Hill(num3, num4) + 1.5f, num4);
				}
			}
		}
		return CenterSpawnPoint();
	}

	public static Vector3 RandomSpawnPoint()
	{
		if (CustomMapRuntime.Document != null)
		{
			return CustomMapRuntime.EnemySpawn();
		}
		MapDef cur = Cur;
		float num = 200f;
		float num2 = 0f;
		float z = 0f;
		for (int i = 0; i < 24; i++)
		{
			num2 = UnityEngine.Random.Range(0f - num, num);
			z = UnityEngine.Random.Range(0f - num, num);
			bool num3 = cur.channel && Mathf.Abs(num2 - 40f) < 11.5f;
			bool flag = cur.waterPlane == 2 && Hill(num2, z) < cur.water + 0.5f;
			if (!num3 && !flag && MapLandscape.SpawnGround(num2, z))
			{
				break;
			}
		}
		return new Vector3(num2, Hill(num2, z) + 1.5f, z);
	}

	public static void Dig(Vector3 p, float radius, float depth)
	{
		if (terrainMesh == null)
		{
			return;
		}
		float num = radius * radius;
		int num2 = Mathf.RoundToInt((p.x + terrainHalf) / terrainStep);
		int num3 = Mathf.RoundToInt((p.z + terrainHalf) / terrainStep);
		int num4 = Mathf.CeilToInt(radius / terrainStep) + 1;
		bool flag = false;
		for (int i = num3 - num4; i <= num3 + num4; i++)
		{
			for (int j = num2 - num4; j <= num2 + num4; j++)
			{
				if (j >= 0 && i >= 0 && j < terrainVside && i < terrainVside)
				{
					int num5 = i * terrainVside + j;
					Vector3 vector = terrainVerts[num5];
					float num6 = vector.x - p.x;
					float num7 = vector.z - p.z;
					float num8 = num6 * num6 + num7 * num7;
					if (!(num8 > num))
					{
						float num9 = 1f - Mathf.Sqrt(num8) / radius;
						float a = vector.y - depth * num9;
						terrainVerts[num5].y = Mathf.Max(a, -8f);
						flag = true;
					}
				}
			}
		}
		if (flag)
		{
			RefreshTerrainSurface();
		}
	}

	private static void BuildTerrain()
	{
		GameObject gameObject = new GameObject("Terrain");
		gameObject.transform.SetParent(World);
		MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		MeshRenderer meshRenderer2 = meshRenderer;
		MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
		int num = 161;
		Vector3[] array = new Vector3[num * num];
		Vector2[] array2 = new Vector2[array.Length];
		for (int i = 0; i <= 160; i++)
		{
			for (int j = 0; j <= 160; j++)
			{
				float x = -250f + (float)j * 3.125f;
				float z = -250f + (float)i * 3.125f;
				int num2 = i * num + j;
				array[num2] = new Vector3(x, Hill(x, z), z);
				array2[num2] = new Vector2((float)j / 160f, (float)i / 160f);
			}
		}
		int[] array3 = new int[153600];
		int num3 = 0;
		for (int k = 0; k < 160; k++)
		{
			for (int l = 0; l < 160; l++)
			{
				int num4 = k * num + l;
				array3[num3++] = num4;
				array3[num3++] = num4 + num;
				array3[num3++] = num4 + 1;
				array3[num3++] = num4 + 1;
				array3[num3++] = num4 + num;
				array3[num3++] = num4 + num + 1;
			}
		}
		Mesh mesh = new Mesh
		{
			indexFormat = IndexFormat.UInt32
		};
		mesh.vertices = array;
		mesh.uv = array2;
		mesh.triangles = array3;
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		meshFilter.sharedMesh = mesh;
		meshCollider.sharedMesh = mesh;
		terrainMesh = mesh;
		terrainVerts = array;
		terrainCol = meshCollider;
		terrainVside = num;
		terrainHalf = 250f;
		terrainStep = 3.125f;
		meshRenderer2.material = new Material(StdShader());
		SetColor(gameObject, Cur.floor);
		FieldForest.Ground(gameObject);
	}

	private static void BuildWater()
	{
		MapDef cur = Cur;
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
		FieldScene.Changed(gameObject);
		GameObject gameObject2 = gameObject;
		gameObject2.name = "Water";
		gameObject2.transform.SetParent(World);
		UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
		if (cur.waterPlane == 2)
		{
			gameObject2.transform.position = new Vector3(0f, cur.water, 0f);
			gameObject2.transform.localScale = new Vector3(50f, 1f, 50f);
		}
		else
		{
			gameObject2.transform.position = new Vector3(40f, cur.water, 0f);
			gameObject2.transform.localScale = new Vector3(2f, 1f, 50f);
		}
		MakeGhost(gameObject2, cur.waterTint);
		FieldForest.Water(gameObject2);
	}

	private static void ScatterGrass(MapDef m)
	{
		Transform transform = default(Transform);
		if (_grassFailed)
		{
			FieldCivilMaterials.NaturalGrass(transform);
			FieldMapCulling.Children(transform);
			return;
		}
		transform = new GameObject("Grass").transform;
		transform.SetParent(World);
		int num = ((MapVariant != 4) ? ((MapVariant == 2) ? 60 : ((MapVariant == 3 || MapVariant == 5) ? 75 : 500)) : 0);
		for (int i = 0; i < num; i++)
		{
			float f = (float)i * 2.39996f;
			float num2 = 5f + (float)(i % 42) * 1.8f;
			float num3 = Mathf.Cos(f) * num2;
			float z = Mathf.Sin(f) * num2;
			if ((m.channel && Mathf.Abs(num3 - 40f) < 11f) || MapLandscape.ClearScenery(num3, z))
			{
				continue;
			}
			float num4 = Hill(num3, z);
			if (!(num4 < m.water + 0.25f))
			{
				GameObject gameObject = Resources.Load<GameObject>(_grassModels[i * 7 % _grassModels.Length]);
				if (gameObject == null)
				{
					_grassFailed = true;
					FieldCivilMaterials.NaturalGrass(transform);
					FieldMapCulling.Children(transform);
					return;
				}
				GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, transform);
				FieldScene.Cloned(gameObject2);
				GameObject gameObject3 = gameObject2;
				gameObject3.transform.position = new Vector3(num3, num4, z);
				gameObject3.transform.rotation = Quaternion.Euler(0f, i * 53 % 360, 0f);
				gameObject3.transform.localScale = Vector3.one * (3f + (float)(i % 4));
				Renderer[] componentsInChildren = gameObject3.GetComponentsInChildren<Renderer>();
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					componentsInChildren[j].shadowCastingMode = ShadowCastingMode.Off;
				}
				Collider[] componentsInChildren2 = gameObject3.GetComponentsInChildren<Collider>();
				for (int j = 0; j < componentsInChildren2.Length; j++)
				{
					UnityEngine.Object.Destroy(componentsInChildren2[j]);
				}
			}
		}
		FieldCivilMaterials.NaturalGrass(transform);
		FieldMapCulling.Children(transform);
	}

	private static void ScatterWreckage(MapDef m)
	{
		Transform transform = new GameObject("Wreckage").transform;
		transform.SetParent(World);
		for (int i = 0; i < 16; i++)
		{
			float f = (float)i * 2.39996f + 0.5f;
			float num = 22f + (float)(i % 8) * 9f;
			float num2 = Mathf.Cos(f) * num;
			float z = Mathf.Sin(f) * num;
			if ((m.channel && Mathf.Abs(num2 - 40f) < 13f) || MapLandscape.ClearScenery(num2, z))
			{
				continue;
			}
			float num3 = Hill(num2, z);
			if (!(num3 < m.water + 0.3f))
			{
				Vector3 pos = new Vector3(num2, num3, z);
				float yaw = i * 67 % 360;
				switch (i % 3)
				{
				case 0:
					BuildCarWreck(transform, pos, yaw);
					break;
				case 1:
					BuildRubble(transform, pos, yaw, i);
					break;
				default:
					BuildPipes(transform, pos, yaw);
					break;
				}
			}
		}
		foreach(Transform wreck in transform) FieldGeometry.SceneryTransform(wreck);
		FieldMapCulling.Children(transform);
	}

	private static void WreckPiece(Transform parent, PrimitiveType t, Vector3 lp, Vector3 ls, Color c, Vector3 euler = default(Vector3))
	{
		GameObject gameObject = GameObject.CreatePrimitive(t);
		FieldScene.Changed(gameObject);
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = lp;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localScale = ls;
		SetColor(gameObject, c);
	}

	private static void BuildCarWreck(Transform parent, Vector3 pos, float yaw)
	{
		Transform transform = new GameObject("CarWreck").transform;
		transform.SetParent(parent);
		transform.position = pos;
		transform.rotation = Quaternion.Euler(UnityEngine.Random.Range(-5f, 5f), yaw, UnityEngine.Random.Range(-7f, 7f));
		Color c = new Color(0.42f, 0.26f, 0.17f);
		Color c2 = new Color(0.13f, 0.12f, 0.12f);
		WreckPiece(transform, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(2f, 0.7f, 4.2f), c);
		WreckPiece(transform, PrimitiveType.Cube, new Vector3(0f, 1.05f, -0.3f), new Vector3(1.8f, 0.6f, 2f), c2);
		WreckPiece(transform, PrimitiveType.Cylinder, new Vector3(-1f, 0.3f, 1.4f), new Vector3(0.5f, 0.18f, 0.5f), c2, new Vector3(0f, 0f, 90f));
		WreckPiece(transform, PrimitiveType.Cylinder, new Vector3(1f, 0.3f, 1.4f), new Vector3(0.5f, 0.18f, 0.5f), c2, new Vector3(0f, 0f, 90f));
		WreckPiece(transform, PrimitiveType.Cylinder, new Vector3(-1f, 0.3f, -1.6f), new Vector3(0.5f, 0.18f, 0.5f), c2, new Vector3(0f, 0f, 90f));
	}

	private static void BuildRubble(Transform parent, Vector3 pos, float yaw, int seed)
	{
		Transform transform = new GameObject("Rubble").transform;
		transform.SetParent(parent);
		transform.position = pos;
		transform.rotation = Quaternion.Euler(0f, yaw, 0f);
		Color color = new Color(0.48f, 0.46f, 0.43f);
		Color color2 = new Color(0.3f, 0.29f, 0.27f);
		WreckPiece(transform, PrimitiveType.Cube, new Vector3(0f, 1.2f, 0f), new Vector3(0.4f, 2.4f, 3f), color, new Vector3(0f, 0f, 14f));
		WreckPiece(transform, PrimitiveType.Cube, new Vector3(1.2f, 0.6f, 1f), new Vector3(0.4f, 1.2f, 1.6f), color, new Vector3(0f, 30f, -8f));
		for (int i = 0; i < 6; i++)
		{
			float f = seed * 13 + i * 61;
			Vector3 lp = new Vector3(Mathf.Cos(f) * 1.8f, 0.2f, Mathf.Sin(f) * 1.8f);
			WreckPiece(transform, PrimitiveType.Cube, lp, Vector3.one * UnityEngine.Random.Range(0.3f, 0.7f), (i % 2 == 0) ? color2 : color, new Vector3(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f)));
		}
	}

	private static void BuildPipes(Transform parent, Vector3 pos, float yaw)
	{
		Transform transform = new GameObject("Pipes").transform;
		transform.SetParent(parent);
		transform.position = pos;
		transform.rotation = Quaternion.Euler(0f, yaw, 0f);
		Color c = new Color(0.34f, 0.36f, 0.38f);
		Color c2 = new Color(0.4f, 0.27f, 0.18f);
		WreckPiece(transform, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.3f, 1.6f, 0.3f), c, new Vector3(90f, 0f, 0f));
		WreckPiece(transform, PrimitiveType.Cylinder, new Vector3(0.9f, 0.3f, 0.4f), new Vector3(0.28f, 1.3f, 0.28f), c2, new Vector3(90f, 22f, 0f));
		WreckPiece(transform, PrimitiveType.Cylinder, new Vector3(-0.7f, 0.5f, -0.4f), new Vector3(0.26f, 1f, 0.26f), c, new Vector3(68f, -15f, 0f));
	}

	public static void BuildTree(Vector3 pos, int seed, int style)
	{
		GameObject gameObject = new GameObject("Tree");
		gameObject.transform.SetParent(World);
		gameObject.transform.position = new Vector3(pos.x, Hill(pos.x, pos.z), pos.z);
		gameObject.transform.rotation = Quaternion.Euler(0f, seed * 57 % 360, 0f);
		float js = 0.85f + (float)(seed * 17 % 35) * 0.01f;
		switch (style)
		{
		case 1:
			BuildConifer(gameObject, seed, js);
			FieldForest.OtherTree(gameObject, seed, style);
			FieldGeometry.Scenery(gameObject);
			FieldMapCulling.Tree(gameObject, seed, style);
			break;
		case 2:
			BuildCactus(gameObject, seed, js);
			FieldForest.OtherTree(gameObject, seed, style);
			FieldGeometry.Scenery(gameObject);
			FieldMapCulling.Tree(gameObject, seed, style);
			break;
		case 3:
			BuildDeadTree(gameObject, seed, js);
			FieldForest.OtherTree(gameObject, seed, style);
			FieldGeometry.Scenery(gameObject);
			FieldMapCulling.Tree(gameObject, seed, style);
			break;
		case 4:
			BuildPalm(gameObject, seed, js);
			FieldForest.OtherTree(gameObject, seed, style);
			FieldGeometry.Scenery(gameObject);
			FieldMapCulling.Tree(gameObject, seed, style);
			break;
		default:
			BuildForestTree(gameObject, seed, js);
			FieldForest.OtherTree(gameObject, seed, style);
			FieldGeometry.Scenery(gameObject);
			FieldMapCulling.Tree(gameObject, seed, style);
			break;
		}
	}

	private static bool TrySpawnModelTree(GameObject root, int seed, float js)
	{
		if (_treeModelsFailed)
		{
			return false;
		}
		GameObject gameObject = Resources.Load<GameObject>(_treeModels[seed * 13 % _treeModels.Length]);
		if (gameObject == null)
		{
			_treeModelsFailed = true;
			return false;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(gameObject, root.transform, worldPositionStays: false);
		FieldScene.Cloned(gameObject2);
		gameObject2.transform.localPosition = Vector3.zero;
		gameObject2.transform.localScale = Vector3.one * (2.6f * js);
		Collider[] componentsInChildren = gameObject2.GetComponentsInChildren<Collider>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.Destroy(componentsInChildren[i]);
		}
		return true;
	}

	private static void BuildForestTree(GameObject root, int seed, float js)
	{
		FieldForest.Forest(root, seed, js);
	}

	private static void TreeTrunk(GameObject root, float height, float radius, Color c)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(gameObject);
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, height, 0f);
		gameObject.transform.localScale = new Vector3(radius, height, radius);
		SetColor(gameObject, c);
	}

	private static void TreeLeaf(GameObject root, Vector3 localPos, float scale, Color c, float flatY = 1f)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(gameObject);
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = localPos;
		gameObject.transform.localScale = new Vector3(scale, scale * flatY, scale);
		SetColor(gameObject, c);
	}

	private static void TreeLimb(GameObject root, Vector3 localPos, Vector3 scale, Vector3 euler, Color c)
	{
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(gameObject);
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = localPos;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localScale = scale;
		SetColor(gameObject, c);
	}

	private static void BuildConifer(GameObject root, int seed, float js)
	{
		FieldForest.Conifer(root, seed, js);
	}

	private static void BuildCactus(GameObject root, int seed, float js)
	{
		Color c = new Color(0.24f, 0.44f, 0.26f);
		TreeTrunk(root, 1.5f * js, 0.4f * js, c);
		if (seed % 3 != 0)
		{
			int num = ((seed % 2 == 0) ? 1 : (-1));
			TreeLimb(root, new Vector3(0.5f * js * (float)num, 1.5f * js, 0f), new Vector3(0.3f * js, 0.28f * js, 0.28f * js), Vector3.zero, c);
			TreeLimb(root, new Vector3(0.66f * js * (float)num, 2.1f * js, 0f), new Vector3(0.28f * js, 1f * js, 0.28f * js), Vector3.zero, c);
		}
	}

	private static void BuildDeadTree(GameObject root, int seed, float js)
	{
		Color c = new Color(0.34f, 0.27f, 0.2f);
		TreeTrunk(root, 1.8f * js, 0.26f * js, c);
		TreeLimb(root, new Vector3(0.45f * js, 3f * js, 0f), new Vector3(0.12f, 1.2f * js, 0.12f), new Vector3(0f, 0f, 52f), c);
		TreeLimb(root, new Vector3(-0.4f * js, 3.4f * js, 0.2f), new Vector3(0.1f, 1f * js, 0.1f), new Vector3(18f, 0f, -48f), c);
	}

	private static void BuildPalm(GameObject root, int seed, float js)
	{
		Color c = new Color(0.45f, 0.36f, 0.22f);
		Color c2 = new Color(0.2f, 0.5f, 0.22f);
		TreeTrunk(root, 3f * js, 0.22f * js, c);
		for (int i = 0; i < 6; i++)
		{
			TreeLimb(root, new Vector3(0f, 6f * js, 0f), new Vector3(0.18f, 0.08f, 2.4f * js), new Vector3(32f, (float)i * 60f, 0f), c2);
		}
	}

	public static void SetColor(GameObject go, Color c)
	{
		Renderer component = go.GetComponent<Renderer>();
		if (component == null)
		{
			return;
		}
		Material material = component.sharedMaterial;
		if (material != null && _colorCache.Count < 4096)
		{
			if (_cachedMats.Contains(material) && _origin.TryGetValue(material, out var value))
			{
				material = value;
			}
			(int, int, int, int, int, int) key = ((material.shader != null) ? material.shader.GetInstanceID() : 0, (material.mainTexture != null) ? material.mainTexture.GetInstanceID() : 0, Mathf.RoundToInt(c.r * 64f), Mathf.RoundToInt(c.g * 64f), Mathf.RoundToInt(c.b * 64f), Mathf.RoundToInt(c.a * 64f));
			if (!_colorCache.TryGetValue(key, out var value2) || value2 == null)
			{
				value2 = new Material(material);
				value2.enableInstancing = true;
				if (value2.HasProperty("_BaseColor"))
				{
					value2.SetColor("_BaseColor", c);
				}
				if (value2.HasProperty("_Color"))
				{
					value2.SetColor("_Color", c);
				}
				value2.color = c;
				if (value2.HasProperty("_Smoothness"))
				{
					value2.SetFloat("_Smoothness", 0.2f);
				}
				_colorCache[key] = value2;
				_cachedMats.Add(value2);
				_origin[value2] = material;
			}
			component.sharedMaterial = value2;
		}
		else
		{
			Material material2 = component.material;
			if (material2.HasProperty("_BaseColor"))
			{
				material2.SetColor("_BaseColor", c);
			}
			if (material2.HasProperty("_Color"))
			{
				material2.SetColor("_Color", c);
			}
			material2.color = c;
			if (material2.HasProperty("_Smoothness"))
			{
				material2.SetFloat("_Smoothness", 0.2f);
			}
		}
	}

	public static Shader LineShader()
	{
		return Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color") ?? StdShader();
	}

	public static Shader StdShader()
	{
		if (_std == null)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			FieldScene.Changed(gameObject);
			_std = gameObject.GetComponent<Renderer>().sharedMaterial.shader;
			UnityEngine.Object.Destroy(gameObject);
		}
		return _std;
	}

	public static void MakeGhost(GameObject go, Color c)
	{
		Collider[] componentsInChildren = go.GetComponentsInChildren<Collider>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.Destroy(componentsInChildren[i]);
		}
		Renderer[] componentsInChildren2 = go.GetComponentsInChildren<Renderer>();
		foreach (Renderer obj in componentsInChildren2)
		{
			Material material = new Material(LineShader());
			material.SetOverrideTag("RenderType", "Transparent");
			if (material.HasProperty("_Surface"))
			{
				material.SetFloat("_Surface", 1f);
			}
			if (material.HasProperty("_Blend"))
			{
				material.SetFloat("_Blend", 0f);
			}
			if (material.HasProperty("_SrcBlend"))
			{
				material.SetFloat("_SrcBlend", 5f);
			}
			if (material.HasProperty("_DstBlend"))
			{
				material.SetFloat("_DstBlend", 10f);
			}
			if (material.HasProperty("_ZWrite"))
			{
				material.SetFloat("_ZWrite", 0f);
			}
			if (material.HasProperty("_Mode"))
			{
				material.SetFloat("_Mode", 3f);
			}
			material.DisableKeyword("_SURFACE_TYPE_OPAQUE");
			material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
			material.EnableKeyword("_ALPHABLEND_ON");
			material.renderQueue = 3000;
			obj.material = material;
		}
		SetGhostColor(go, c);
	}

	public static void SetGhostColor(GameObject go, Color c)
	{
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material material = componentsInChildren[i].material;
			if (material.HasProperty("_BaseColor"))
			{
				material.SetColor("_BaseColor", c);
			}
			if (material.HasProperty("_Color"))
			{
				material.SetColor("_Color", c);
			}
			material.color = c;
		}
	}
}
