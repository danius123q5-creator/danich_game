using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-180)]
public sealed class TravelerMode : MonoBehaviour
{
	private enum Family
	{
		Revolver,
		Submachine,
		Assault,
		Shotgun,
		Sniper,
		Machine
	}

	private sealed class Weapon
	{
		public readonly string Name;

		public readonly Family Kind;

		public readonly int Magazine;

		public readonly int Stock;

		public readonly int Pellets;

		public readonly float Damage;

		public readonly float Interval;

		public readonly float Spread;

		public readonly float Range;

		public readonly float Reload;

		public bool Automatic
		{
			get
			{
				if (Kind != Family.Submachine && Kind != Family.Assault)
				{
					return Kind == Family.Machine;
				}
				return true;
			}
		}

		public Weapon(string name, Family kind, int magazine, int stock, float damage, float interval, float spread, float range, float reload, int pellets = 1)
		{
			Name = name;
			Kind = kind;
			Magazine = magazine;
			Stock = stock;
			Damage = damage;
			Interval = interval;
			Spread = spread;
			Range = range;
			Reload = reload;
			Pellets = pellets;
		}
	}

	[Serializable]
	private sealed class Run
	{
		public int schema = 1;

		public int wood;

		public int grenades;

		public int equipped;

		public double elapsed;

		public Vector3 player;

		public float health;

		public float yaw;

		public float stamina;

		public bool won;

		public int[] supplies;

		public int[] trees;

		public int[] houseDamage;

		public int[] bulletHoles;

		public bool[] weapons;

		public int[] rounds;

		public int[] reserves;

		public WallSave[] walls;
	}

	[Serializable]
	private struct WallSave
	{
		public int pattern;

		public Vector3 position;

		public float yaw;

		public float hp;

		public int[] damage;
	}

	private sealed class TerrainLighting
	{
		private readonly Color ambientSky = RenderSettings.ambientSkyColor;

		private readonly Color ambientEquator = RenderSettings.ambientEquatorColor;

		private readonly Color ambientGround = RenderSettings.ambientGroundColor;

		private readonly Color fog = RenderSettings.fogColor;

		private readonly bool fogEnabled = RenderSettings.fog;

		private readonly float fogDensity = RenderSettings.fogDensity;

		private readonly FogMode fogMode = RenderSettings.fogMode;

		private readonly AmbientMode ambientMode = RenderSettings.ambientMode;

		private readonly Material priorSky = RenderSettings.skybox;

		private readonly Light priorSun = RenderSettings.sun;

		private readonly Light sun;

		private readonly Material sky;

		private readonly List<Light> switchedOff = new List<Light>();

		public TerrainLighting(Transform world)
		{
			Light[] array = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
			foreach (Light light in array)
			{
				if (light.enabled && light.type == LightType.Directional)
				{
					light.enabled = false;
					switchedOff.Add(light);
				}
			}
			GameObject gameObject = new GameObject("Traveler light");
			gameObject.transform.SetParent(world, worldPositionStays: false);
			sun = gameObject.AddComponent<Light>();
			sun.type = LightType.Directional;
			sun.shadows = LightShadows.Soft;
			RenderSettings.sun = sun;
			Shader shader = Shader.Find("Skybox/Procedural");
			if (shader != null && shader.isSupported)
			{
				sky = new Material(shader)
				{
					name = "Traveler moving sky"
				};
				sky.SetFloat("_SunSize", 0.046f);
				sky.SetColor("_GroundColor", new Color(0.33f, 0.29f, 0.24f));
				RenderSettings.skybox = sky;
			}
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
		}

		public float Apply(double elapsed)
		{
			float num = (float)(elapsed % 600.0);
			float num2 = ((num < 300f) ? (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(267f, 300f, num))) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(574f, 600f, num)));
			float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(num - 284f) / 29f);
			float b = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(Mathf.DeltaAngle(num * 0.6f, 354f)) / 13f);
			float num3 = Mathf.Max(a, b);
			RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.18f, 0.25f, 0.39f), new Color(0.62f, 0.71f, 0.83f), num2);
			RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.12f, 0.17f, 0.26f), Color.Lerp(new Color(0.45f, 0.51f, 0.49f), new Color(0.69f, 0.4f, 0.28f), num3), num2);
			RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.066f, 0.088f, 0.131f), new Color(0.33f, 0.29f, 0.21f), num2);
			RenderSettings.fogColor = Color.Lerp(new Color(0.07f, 0.105f, 0.17f), Color.Lerp(new Color(0.57f, 0.67f, 0.74f), new Color(0.77f, 0.45f, 0.31f), num3), num2);
			RenderSettings.fogDensity = Mathf.Lerp(0.0135f, 0.0032f, num2) + num3 * 0.0012f;
			sun.intensity = Mathf.Lerp(0.22f, 1.25f, num2);
			sun.color = Color.Lerp(new Color(0.48f, 0.63f, 1f), Color.Lerp(new Color(1f, 0.95f, 0.83f), new Color(1f, 0.54f, 0.27f), num3), num2);
			float b2 = 8f + 47f * Mathf.Sin(MathF.PI * Mathf.Clamp01(num / 300f));
			sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(23f, b2, num2), 105f + num * 0.6f, 0f);
			if (sky != null)
			{
				sky.SetColor("_SkyTint", Color.Lerp(new Color(0.14f, 0.2f, 0.33f), new Color(0.38f, 0.56f, 0.75f), num2));
				sky.SetColor("_GroundColor", Color.Lerp(new Color(0.1f, 0.14f, 0.22f), new Color(0.46f, 0.32f, 0.23f), num2));
				sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(0.52f, 1.16f, num2) + num3 * 0.2f);
				sky.SetFloat("_Exposure", Mathf.Lerp(0.24f, 1.23f, num2));
			}
			Camera main = Camera.main;
			if (main != null)
			{
				main.clearFlags = ((sky != null) ? CameraClearFlags.Skybox : CameraClearFlags.Color);
				main.backgroundColor = RenderSettings.fogColor;
			}
			return num2;
		}

		public void Restore()
		{
			RenderSettings.ambientMode = ambientMode;
			RenderSettings.ambientSkyColor = ambientSky;
			RenderSettings.ambientEquatorColor = ambientEquator;
			RenderSettings.ambientGroundColor = ambientGround;
			RenderSettings.fog = fogEnabled;
			RenderSettings.fogColor = fog;
			RenderSettings.fogDensity = fogDensity;
			RenderSettings.fogMode = fogMode;
			RenderSettings.skybox = priorSky;
			RenderSettings.sun = priorSun;
			if (sky != null)
			{
				UnityEngine.Object.Destroy(sky);
			}
			foreach (Light item in switchedOff)
			{
				if (item != null)
				{
					item.enabled = true;
				}
			}
		}
	}

	private sealed class PineStandMesh
	{
		public readonly List<Vector3> Vertices = new List<Vector3>();

		public readonly List<int>[] Faces = new List<int>[3]
		{
			new List<int>(),
			new List<int>(),
			new List<int>()
		};

		public void AddTree(Vector3 foot, float height, int seed, bool northern, bool distant)
		{
			if (distant)
			{
				AddStem(foot, height);
			}
			int num = (northern ? 7 : 6);
			float a = (northern ? 0.29f : 0.45f);
			float num2 = PineValue(seed) * MathF.PI * 2f;
			for (int i = 0; i < num; i++)
			{
				float t = (float)i / (float)num;
				float num3 = height * (northern ? 0.31f : 0.38f) * Mathf.Lerp(1f, 0.21f, t);
				float num4 = Mathf.Lerp(a, 0.995f, t) * height;
				int num5 = (distant ? 5 : 7) - ((i > num - 3) ? 1 : 0);
				for (int j = 0; j < num5; j++)
				{
					int num6 = seed * 191 + i * 73 + j * 419;
					float f = num2 + (float)i * 1.12f + ((float)j + PineValue(num6) * 0.34f) * MathF.PI * 2f / (float)num5;
					Vector3 direction = new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
					float reach = num3 * Mathf.Lerp(0.73f, 1.21f, PineValue(num6 + 3));
					float droop = height * Mathf.Lerp(0.021f, 0.071f, PineValue(num6 + 9)) * Mathf.Lerp(1f, 0.37f, t);
					Vector3 origin = foot + Vector3.up * (num4 + (PineValue(num6 + 14) - 0.5f) * height * 0.041f);
					AddLimb(origin, direction, reach, droop, height, (j + i) % 3 == 0);
				}
			}
			Vector3 origin2 = foot + Vector3.up * height * 0.88f;
			for (int k = 0; k < 3; k++)
			{
				float f2 = num2 + (float)k * MathF.PI * 2f / 3f;
				AddLimb(origin2, new Vector3(Mathf.Sin(f2), 0f, Mathf.Cos(f2)), height * 0.09f, (0f - height) * 0.11f, height, bright: true);
			}
		}

		private void AddStem(Vector3 foot, float height)
		{
			int count = Vertices.Count;
			for (int i = 0; i < 6; i++)
			{
				float f = (float)i * MathF.PI / 3f;
				Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
				Vertices.Add(foot + vector * 0.21f);
				Vertices.Add(foot + Vector3.up * (height * 0.91f) + vector * 0.051f);
			}
			for (int j = 0; j < 6; j++)
			{
				int num = count + j * 2;
				int num2 = count + (j + 1) % 6 * 2;
				Face(0, num, num + 1, num2);
				Face(0, num2, num + 1, num2 + 1);
			}
		}

		private void AddLimb(Vector3 origin, Vector3 direction, float reach, float droop, float height, bool bright)
		{
			int count = Vertices.Count;
			Vector3 vector = Vector3.Cross(Vector3.up, direction);
			Vector3 vector2 = origin + direction * (reach * 0.47f) - Vector3.up * (droop * 0.54f);
			float num = reach * 0.255f;
			Vertices.Add(origin);
			Vertices.Add(vector2 - vector * num);
			Vertices.Add(origin + direction * reach - Vector3.up * droop);
			Vertices.Add(vector2 + vector * (num * 0.8f) + direction * (reach * 0.1f));
			Vertices.Add(vector2 + Vector3.up * (height * 0.051f));
			Vertices.Add(vector2 - Vector3.up * (height * 0.035f));
			int material = ((!bright) ? 1 : 2);
			for (int i = 0; i < 4; i++)
			{
				int num2 = count + i;
				int num3 = count + (i + 1) % 4;
				Face(material, num2, num3, count + 4);
				Face(1, num3, num2, count + 5);
			}
		}

		private void Face(int material, int a, int b, int c)
		{
			Faces[material].Add(a);
			Faces[material].Add(b);
			Faces[material].Add(c);
		}

		private static float PineValue(int key)
		{
			uint num = (uint)(key * 747796405 + -1403630843);
			num = ((num >> (int)((num >> 28) + 4)) ^ num) * 277803737;
			return (float)((num ^ (num >> 22)) & 0xFFFF) / 65535f;
		}
	}

	private readonly struct HousePart
	{
		public readonly int Key;

		public readonly Renderer Visual;

		public readonly Collider Solid;

		public HousePart(int key, Renderer visual, Collider solid)
		{
			Key = key;
			Visual = visual;
			Solid = solid;
		}
	}

	private readonly struct SettlementLamp
	{
		public readonly Transform Anchor;

		public readonly bool Porch;

		public SettlementLamp(Transform anchor, bool porch)
		{
			Anchor = anchor;
			Porch = porch;
		}
	}

	private readonly struct TravelerAwardHouse
	{
		public readonly Transform Root;

		public readonly int Id;

		public readonly float HalfWidth;

		public readonly float HalfDepth;

		public readonly float Height;

		public TravelerAwardHouse(Transform root, int id, float width, float depth, float height)
		{
			Root = root;
			Id = id;
			HalfWidth = width * 0.5f;
			HalfDepth = depth * 0.5f;
			Height = height;
		}

		public bool Contains(Vector3 point)
		{
			Vector3 vector = Root.InverseTransformPoint(point);
			if (Mathf.Abs(vector.x) < HalfWidth - 0.14f && Mathf.Abs(vector.z) < HalfDepth - 0.19f && vector.y >= -0.22f)
			{
				return vector.y < Height;
			}
			return false;
		}
	}

	private static readonly Weapon[] Arsenal = new Weapon[12]
	{
		new Weapon("РВ-6 «Курьер»", Family.Revolver, 6, 36, 64f, 0.42f, 0.015f, 85f, 1.65f),
		new Weapon("РВ-8 «Рубеж»", Family.Revolver, 8, 32, 49f, 0.31f, 0.012f, 80f, 1.8f),
		new Weapon("ПП-24 «Рой»", Family.Submachine, 24, 120, 26f, 0.087f, 0.036f, 75f, 1.5f),
		new Weapon("ПП-36 «Стриж»", Family.Submachine, 36, 144, 21f, 0.073f, 0.047f, 64f, 1.55f),
		new Weapon("АВ-30 «Проводник»", Family.Assault, 30, 120, 37f, 0.13f, 0.023f, 150f, 1.95f),
		new Weapon("АВ-20 «Тропа»", Family.Assault, 20, 100, 48f, 0.17f, 0.018f, 175f, 1.85f),
		new Weapon("Д-5 «Сучкорез»", Family.Shotgun, 5, 30, 17f, 0.72f, 0.095f, 46f, 2.25f, 8),
		new Weapon("Д-8 «Скат»", Family.Shotgun, 8, 40, 12f, 0.42f, 0.111f, 43f, 2.05f, 9),
		new Weapon("СВ-5 «Часовой»", Family.Sniper, 5, 25, 145f, 1.05f, 0.003f, 260f, 2.45f),
		new Weapon("СВ-9 «Маяк»", Family.Sniper, 9, 36, 98f, 0.59f, 0.004f, 245f, 2.28f),
		new Weapon("ПЛ-64 «Шквал»", Family.Machine, 64, 192, 31f, 0.105f, 0.044f, 130f, 3.3f),
		new Weapon("ПЛ-90 «Вал»", Family.Machine, 90, 270, 24f, 0.082f, 0.055f, 110f, 3.6f)
	};

	private readonly bool[] owned = new bool[Arsenal.Length];

	private readonly int[] rounds = new int[Arsenal.Length];

	private readonly int[] reserves = new int[Arsenal.Length];

	private readonly RaycastHit[] rayHits = new RaycastHit[24];

	private Transform heldGun;

	private Transform reloadFeed;

	private Transform reloadAction;

	private Camera playerCamera;

	private Vector3 muzzle;

	private int selected;

	private int grenades = 3;

	private float fireAfter;

	private float reloadAt;

	private float recoil;

	private float normalFov;

	private static readonly float[] BarrelLength = new float[12]
	{
		0.3f, 0.45f, 0.36f, 0.48f, 0.63f, 0.54f, 0.73f, 0.59f, 0.95f, 0.78f,
		0.81f, 0.68f
	};

	private static readonly float[] ReceiverWidth = new float[12]
	{
		0.094f, 0.11f, 0.124f, 0.103f, 0.133f, 0.148f, 0.137f, 0.159f, 0.118f, 0.142f,
		0.184f, 0.166f
	};

	private static readonly string[] ModelFeatures = new string[12]
	{
		"Rounded grip heel", "Vented barrel spine", "Retractable stock rails", "Open skeleton stock", "Long curved magazine", "Rear magazine housing", "Ribbed pump handle", "Twin front profile", "Turn-bolt handle", "Wide objective hood",
		"Exposed belt feed", "Circular magazine"
	};

	private static readonly Color HudInk = new Color(0.089f, 0.085f, 0.075f, 1f);

	private static readonly Color HudFrame = new Color(0.089f, 0.085f, 0.075f, 0.6f);

	private static readonly Color HudPaper = new Color(0.951f, 0.921f, 0.836f, 0.67f);

	private static readonly Color HudMap = new Color(0.24f, 0.29f, 0.21f, 0.85f);

	private static readonly Color HudRoute = new Color(0.96f, 0.79f, 0.5f);

	private static readonly Color HudBridge = new Color(0.5f, 0.79f, 0.91f);

	private static readonly Color HudSettlement = new Color(0.97f, 0.64f, 0.34f);

	private GUIStyle hudLine;

	private GUIStyle hudStrong;

	private GUIStyle hudPrompt;

	private GUIStyle mapLabel;

	private GUIStyle mapHeading;

	private bool routeMapOpen;

	public const int PhaseSeconds = 300;

	private const int MaxWalls = 96;

	private readonly HashSet<int> looted = new HashSet<int>();

	private readonly HashSet<int> harvested = new HashSet<int>();

	private readonly List<global::TravelerCrate> crates = new List<global::TravelerCrate>();

	private readonly List<Zombie> waveEnemies = new List<Zombie>();

	private readonly List<TravelerWall> walls = new List<TravelerWall>();

	private TerrainLighting lighting;

	private float nextPack;

	private float announcementUntil;

	private string announcement;

	private int observedWave;

	private int buildPattern;

	private int buildYaw;

	private GameObject placementPreview;

	private bool advancedDuringFrame;

	private readonly int[] woodCosts = new int[3] { 8, 13, 18 };

	private readonly int[] wallTypes = new int[3] { 3, 16, 17 };

	private static readonly Vector3[] WallSizes = new Vector3[3]
	{
		new Vector3(2.2f, 1.48f, 0.36f),
		new Vector3(4.4f, 1.48f, 0.36f),
		new Vector3(2.2f, 4.5f, 0.4f)
	};

	private static readonly string[] WallNames = new string[3] { "Стена", "Баррикада", "Высокая стена" };

	private bool winded;

	private const int OriginalRouteMeters = 10291;

	public const int RouteMeters = 14491;

	private const int ChunkMeters = 192;

	private const int HalfWidth = 360;

	private const int WalkableHalfWidth = 344;

	private const int LateralStep = 8;

	private static readonly int[] Crossings = new int[6] { 1280, 3920, 6630, 8970, 11090, 13290 };

	private static readonly int[] Settlements = new int[16]
	{
		380, 860, 1570, 2350, 3100, 4320, 5020, 5840, 7100, 7840,
		9370, 9860, 10480, 11680, 12840, 13850
	};

	private static readonly string[] Regions = new string[7] { "Сосновая долина", "Красные скалы", "Речные низины", "Сухое плато", "Каменистое нагорье", "Северный бор", "Сланцевый перевал" };

	private static readonly Color[] GroundColors = new Color[7]
	{
		new Color(0.33f, 0.46f, 0.24f),
		new Color(0.58f, 0.32f, 0.22f),
		new Color(0.29f, 0.46f, 0.32f),
		new Color(0.6f, 0.49f, 0.33f),
		new Color(0.43f, 0.45f, 0.44f),
		new Color(0.24f, 0.42f, 0.28f),
		new Color(0.39f, 0.46f, 0.55f)
	};

	private readonly Dictionary<int, Transform> chunks = new Dictionary<int, Transform>();

	private readonly List<int> chunkRemoval = new List<int>();

	private readonly Dictionary<string, Material> surfaceMaterials = new Dictionary<string, Material>();

	private static readonly Color RoadColor = new Color(0.3f, 0.3f, 0.28f);

	private static readonly Color[] VergeColors = new Color[7]
	{
		new Color(0.36f, 0.53f, 0.19f),
		new Color(0.53f, 0.4f, 0.21f),
		new Color(0.31f, 0.53f, 0.25f),
		new Color(0.48f, 0.43f, 0.24f),
		new Color(0.39f, 0.46f, 0.31f),
		new Color(0.27f, 0.49f, 0.28f),
		new Color(0.34f, 0.46f, 0.37f)
	};

	private static readonly Color WoodColor = new Color(0.42f, 0.29f, 0.17f);

	private static readonly Color IronColor = new Color(0.24f, 0.28f, 0.28f);

	private int chunkCenter = int.MinValue;

	private Transform axe;

	private float axeUntil;

	private static readonly string[] SiteNames = new string[16]
	{
		"Сосновый кордон", "Старый хутор", "Ремонтный пост", "Каменоломня", "Красная слобода", "Речной пост", "Нижняя мельница", "Переправа", "Дальняя ферма", "Склад на плато",
		"Северный карьер", "Последняя застава", "Лесной кордон", "Ольховый хутор", "Горная мастерская", "Сланцевый склад"
	};

	private static readonly string[] SiteKinds = new string[4] { "Timber village", "Walled farm", "Service outpost", "Masonry depot" };

	private static readonly Color[] Facades = new Color[4]
	{
		new Color(0.67f, 0.53f, 0.36f),
		new Color(0.78f, 0.71f, 0.57f),
		new Color(0.48f, 0.55f, 0.52f),
		new Color(0.57f, 0.48f, 0.41f)
	};

	private static readonly Color[] Roofs = new Color[4]
	{
		new Color(0.33f, 0.36f, 0.27f),
		new Color(0.52f, 0.29f, 0.2f),
		new Color(0.34f, 0.41f, 0.46f),
		new Color(0.4f, 0.33f, 0.29f)
	};

	private readonly Dictionary<string, Texture2D> buildingTextures = new Dictionary<string, Texture2D>();

	private const int HousePartSlots = 64;

	private const int MaxDestructionDebris = 24;

	private const int MaxHouseBulletHoles = 16384;

	private readonly HashSet<int> destroyedHouseParts = new HashSet<int>();

	private readonly List<HousePart> houseParts = new List<HousePart>();

	private readonly Dictionary<int, HashSet<int>> houseBulletHoles = new Dictionary<int, HashSet<int>>();

	private readonly HashSet<global::TravelerBulletPanel> panelsHitThisShot = new HashSet<global::TravelerBulletPanel>();

	private int bulletHoleCount;

	private const int SettlementLampBudget = 4;

	private readonly Light[] settlementLights = new Light[4];

	private readonly int[] nearestSettlementLamps = new int[4];

	private readonly float[] nearestLampDistances = new float[4];

	private readonly List<SettlementLamp> settlementLampAnchors = new List<SettlementLamp>();

	private float nextSettlementLightRefresh;

	private readonly List<TravelerAwardHouse> achievementHouses = new List<TravelerAwardHouse>();

	private Transform achievementStartGate;

	private Transform achievementRelic;

	private float nextTravelAwardTick;

	private bool achievementTravelerWasNight;

	private Texture2D asphaltColor;

	private Texture2D asphaltNormal;

	private Texture2D soilColor;

	private Texture2D soilNormal;

	public static TravelerMode Active { get; private set; }

	private static string SavePath => Path.Combine(SaveSystem.BaseDir, "traveler-run.json");

	public static bool HasSavedRun => false;

	public PlayerController Player { get; private set; }

	public bool Won { get; private set; }

	public double Elapsed { get; private set; }

	public bool Night => Elapsed % 600.0 >= 300.0;

	public int Wave => (int)(Elapsed / 600.0) + (Night ? 1 : 0);

	public int Wood { get; private set; } = 36;

	public float Stamina { get; private set; } = 1f;

	private void GiveWeapon(int index)
	{
		if (owned[index])
		{
			reserves[index] = Mathf.Min(Arsenal[index].Stock * 2, reserves[index] + Arsenal[index].Magazine);
			return;
		}
		owned[index] = true;
		rounds[index] = Arsenal[index].Magazine;
		reserves[index] = Arsenal[index].Stock;
	}

	private void SelectWeapon(int direction)
	{
		for (int i = 1; i < Arsenal.Length; i++)
		{
			int num = (selected + direction * i + Arsenal.Length) % Arsenal.Length;
			if (owned[num])
			{
				selected = num;
				reloadAt = 0f;
				fireAfter = Time.time + 0.15f;
				BuildGunModel();
				break;
			}
		}
	}

	private void ScrollWeapon(float wheel)
	{
		if (wheel > 0.001f)
		{
			SelectWeapon(-1);
		}
		else if (wheel < -0.001f)
		{
			SelectWeapon(1);
		}
	}

	internal void HandlePlayer(Camera camera)
	{
		if (playerCamera == null)
		{
			playerCamera = camera;
			normalFov = camera.fieldOfView;
			BuildGunModel();
		}
		if (Input.GetKeyDown(KeyCode.M))
		{
			routeMapOpen = !routeMapOpen;
		}
		if (routeMapOpen)
		{
			if (reloadAt > 0f && Time.time >= reloadAt)
			{
				CompleteReload();
			}
			ClearBuildPreview();
			return;
		}
		bool constructionHeld = SharedGameInput.ConstructionHeld;
		if (Input.GetKeyDown(KeyCode.F) && !constructionHeld)
		{
			Chop(AimedTree(camera.transform));
		}
		bool flag = DrawAxe();
		heldGun.gameObject.SetActive(!constructionHeld && !flag);
		Weapon weapon = Arsenal[selected];
		bool flag2 = Input.GetMouseButton(1) && !constructionHeld;
		camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, flag2 ? ((float)((weapon.Kind == Family.Sniper) ? 30 : 52)) : normalFov, Time.deltaTime * 12f);
		if (constructionHeld)
		{
			HandleBuild(camera);
			return;
		}
		ClearBuildPreview();
		if (!flag)
		{
			ScrollWeapon(SharedGameInput.WeaponWheel);
			if (Input.GetKeyDown(KeyCode.G))
			{
				ThrowGrenade(camera.transform);
			}
			if (reloadAt > 0f && Time.time >= reloadAt)
			{
				CompleteReload();
			}
			if (Input.GetKeyDown(KeyCode.R))
			{
				StartReload();
			}
			weapon = Arsenal[selected];
			if (weapon.Automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0))
			{
				FireWeapon(camera.transform, flag2);
			}
			UpdateGunPose(weapon, flag2);
		}
	}

	private bool ThrowGrenade(Transform view)
	{
		if (grenades <= 0)
		{
			return false;
		}
		grenades--;
		PlayerGrenade.Throw(view.position + view.forward * 0.75f, view.forward);
		return true;
	}

	private bool StartReload()
	{
		if (reloadAt > 0f || reserves[selected] <= 0 || rounds[selected] >= Arsenal[selected].Magazine)
		{
			return false;
		}
		reloadAt = Time.time + Arsenal[selected].Reload;
		return true;
	}

	private void CompleteReload()
	{
		int num = Mathf.Min(Arsenal[selected].Magazine - rounds[selected], reserves[selected]);
		reserves[selected] -= num;
		rounds[selected] += num;
		reloadAt = 0f;
	}

	private void UpdateGunPose(Weapon gun, bool aimed)
	{
		recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 7f);
		float num = ((reloadAt > 0f) ? Mathf.Clamp01(1f - (reloadAt - Time.time) / gun.Reload) : 0f);
		float num2 = ReloadEnvelope(num, 0f, 0.23f, 0.72f, 1f);
		float num3 = ReloadEnvelope(num, 0.2f, 0.41f, 0.6f, 0.82f);
		float num4 = ReloadEnvelope(num, 0.71f, 0.8f, 0.85f, 0.94f);
		bool flag = gun.Kind == Family.Revolver;
		bool flag2 = selected == 6;
		bool flag3 = gun.Kind == Family.Machine && selected == 10;
		float num5 = (flag ? (-16) : (flag2 ? (-22) : (flag3 ? 7 : 13)));
		float num6 = (flag ? 34 : (flag2 ? (-22) : (flag3 ? 16 : (-27))));
		Vector3 a = (aimed ? new Vector3(0.03f, -0.18f, 0.39f) : new Vector3(0.265f, -0.192f, 0.44f));
		a = Vector3.Lerp(a, new Vector3(0.13f, -0.268f, 0.425f), num2);
		heldGun.localPosition = Vector3.Lerp(heldGun.localPosition, a - Vector3.forward * recoil * 0.073f, Time.deltaTime * 20f);
		heldGun.localRotation = Quaternion.Euler(num5 * num2 - recoil * 7f, -9f * num2, num6 * num2);
		if (reloadFeed != null)
		{
			reloadFeed.localPosition = (flag ? (new Vector3(-0.113f, -0.019f, 0f) * num3) : (flag2 ? (new Vector3(0f, 0f, -0.103f) * num4) : (new Vector3(-0.045f, -0.27f, 0.022f) * num3)));
			reloadFeed.localRotation = Quaternion.Euler(0f, 0f, (float)(flag ? 21 : (-11)) * num3);
			if (!flag && !flag2)
			{
				reloadFeed.gameObject.SetActive(!(num > 0.45f) || !(num < 0.59f));
			}
		}
		if (reloadAction != null)
		{
			reloadAction.localPosition = new Vector3(0f, 0f, -0.113f) * num4;
			reloadAction.localRotation = Quaternion.Euler(0f, 0f, (float)(flag3 ? 48 : (-48)) * num4);
		}
	}

	private static float ReloadEnvelope(float time, float start, float up, float down, float end)
	{
		float num = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, up, time));
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(down, end, time));
		return num * (1f - num2);
	}

	private bool FireWeapon(Transform view, bool aiming)
	{
		if (reloadAt > 0f || Time.time < fireAfter)
		{
			return false;
		}
		if (rounds[selected] <= 0)
		{
			StartReload();
			return false;
		}
		Weapon weapon = Arsenal[selected];
		rounds[selected]--;
		fireAfter = Time.time + weapon.Interval;
		recoil = 1f;
		Vector3 vector = ((heldGun != null) ? heldGun.TransformPoint(muzzle) : (view.position + view.forward * 0.8f));
		Vector3 position = view.position;
		for (int i = 0; i < weapon.Pellets; i++)
		{
			Vector2 vector2 = UnityEngine.Random.insideUnitCircle * weapon.Spread * (aiming ? 0.46f : 1f);
			Vector3 normalized = (view.forward + view.right * vector2.x + view.up * vector2.y).normalized;
			Vector3 b = position + normalized * weapon.Range;
			if (Trace(position, normalized, weapon.Range, out var closest))
			{
				b = closest.point;
				Zombie componentInParent = closest.collider.GetComponentInParent<Zombie>();
				if (componentInParent != null)
				{
					bool num = !componentInParent.Defeated;
					componentInParent.TakeDamage(weapon.Damage, weapon.Name);
					if (num && componentInParent.Defeated && weapon.Kind == Family.Shotgun && closest.distance <= 3f)
					{
						Achievements.Unlock("travel-shotgun");
					}
				}
				else
				{
					Buildable componentInParent2 = closest.collider.GetComponentInParent<Buildable>();
					if (componentInParent2 != null)
					{
						if (UISettings.RealisticDestruction) VoxelWallDamage.Hit(componentInParent2, closest.point, normalized, weapon.Damage);
						else componentInParent2.TakeDamage(weapon.Damage);
					}
					else
					{
						HitHouseWall(closest, normalized);
					}
				}
			}
			if (i == 0 || i == 3)
			{
				Effects.Tracer(vector, b);
			}
		}
		RebuildShotPanels();
		Effects.GunShot(position);
		Effects.MuzzleFlash(vector);
		return true;
	}

	private bool Trace(Vector3 origin, Vector3 direction, float distance, out RaycastHit closest)
	{
		int num = Physics.RaycastNonAlloc(origin, direction, rayHits, distance, -5, QueryTriggerInteraction.Ignore);
		float num2 = distance + 0.001f;
		closest = default(RaycastHit);
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = rayHits[i];
			if (!(raycastHit.collider == null) && !(raycastHit.distance >= num2) && !raycastHit.collider.transform.IsChildOf(Player.transform))
			{
				closest = raycastHit;
				num2 = raycastHit.distance;
			}
		}
		return closest.collider != null;
	}

	private void BuildGunModel()
	{
		if (heldGun != null)
		{
			heldGun.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(heldGun.gameObject);
		}
		Weapon weapon = Arsenal[selected];
		heldGun = new GameObject(weapon.Name + " viewmodel").transform;
		heldGun.SetParent(playerCamera.transform, worldPositionStays: false);
		heldGun.localPosition = new Vector3(0.265f, -0.192f, 0.44f);
		reloadFeed = new GameObject("Reload feed").transform;
		reloadFeed.SetParent(heldGun, worldPositionStays: false);
		reloadAction = null;
		Color color = new Color(0.24f, 0.27f, 0.28f);
		Color color2 = new Color(0.115f, 0.12f, 0.12f);
		Color color3 = new Color(0.46f, 0.46f, 0.41f);
		Color color4 = ((selected % 2 == 0) ? new Color(0.38f, 0.25f, 0.15f) : new Color(0.26f, 0.32f, 0.25f));
		bool flag = weapon.Kind == Family.Revolver;
		float num = BarrelLength[selected];
		float num2 = ReceiverWidth[selected];
		Block("Receiver", new Vector3(0f, 0f, 0.12f), new Vector3(num2, 0.113f, flag ? 0.24f : 0.37f), color);
		Block("Top plate", new Vector3(0f, 0.064f, 0.107f), new Vector3(num2 * 0.79f, 0.032f, 0.28f), color2);
		Block("Grip", new Vector3(0f, -0.12f, -0.018f), new Vector3(0.083f, 0.19f, 0.09f), color4);
		Block("Trigger", new Vector3(0f, -0.09f, 0.06f), new Vector3(0.026f, 0.046f, 0.019f), color3);
		Block("Trigger guard", new Vector3(0f, -0.133f, 0.068f), new Vector3(0.044f, 0.021f, 0.12f), color2);
		Block("Trigger bow", new Vector3(0f, -0.086f, 0.122f), new Vector3(0.04f, 0.074f, 0.021f), color2);
		Tube("Barrel", new Vector3(0f, 0.036f, (num + 0.17f) * 0.5f), flag ? 0.032f : 0.027f, num - 0.17f, color);
		Tube("Muzzle crown", new Vector3(0f, 0.036f, num), 0.033f, 0.046f, color2);
		Block("Rear sight", new Vector3(0f, 0.101f, 0.012f), new Vector3(num2 * 0.55f, 0.022f, 0.027f), color2);
		Block("Front sight", new Vector3(0f, 0.091f, num - 0.042f), new Vector3(0.016f, 0.052f, 0.032f), color3);
		muzzle = new Vector3(0f, 0.036f, num + 0.035f);
		if (flag)
		{
			Tube("Cylinder", new Vector3(0f, 0.005f, 0.141f), 0.066f, 0.102f, color3);
			for (int i = 0; i < weapon.Magazine; i++)
			{
				float f = (float)i * MathF.PI * 2f / (float)weapon.Magazine;
				Tube("Chamber", new Vector3(Mathf.Cos(f) * 0.046f, 0.005f + Mathf.Sin(f) * 0.046f, 0.192f), 0.009f, 0.014f, color2);
			}
			Block("Hammer", new Vector3(0f, 0.078f, -0.017f), new Vector3(0.029f, 0.056f, 0.06f), color3);
		}
		else
		{
			if (selected != 2 && selected != 3)
			{
				Block("Stock", new Vector3(0f, -0.018f, -0.17f), new Vector3(num2 * 0.65f, 0.092f, 0.29f), color4);
				Block("Butt plate", new Vector3(0f, -0.028f, -0.3f), new Vector3(num2 * 0.82f, 0.134f, 0.026f), color2);
			}
			float num3 = num * 0.34f;
			Block("Handguard", new Vector3(0f, 0.003f, 0.28f + num3 * 0.45f), new Vector3(num2 * 0.92f, 0.084f, num3), color4);
			for (int j = 0; j < 8; j++)
			{
				Block("Rail rib", new Vector3(0f, 0.081f, 0.12f + (float)j * 0.032f), new Vector3(0.054f, 0.021f, 0.015f), color3);
			}
			if (selected == 6)
			{
				Tube("Magazine tube", new Vector3(0f, -0.026f, 0.44f), 0.025f, 0.34f, color);
			}
			else if (selected != 5 && selected != 11)
			{
				Block((weapon.Kind == Family.Machine) ? "Belt box" : "Magazine", new Vector3(0.014f, -0.135f, 0.235f), (weapon.Kind == Family.Machine) ? new Vector3(0.19f, 0.16f, 0.19f) : new Vector3(0.081f, 0.177f, 0.077f), color2);
				for (int k = 0; k < 5; k++)
				{
					Block("Magazine rib", new Vector3((weapon.Kind == Family.Machine) ? 0.102f : 0.057f, -0.062f - (float)k * 0.025f, 0.236f), new Vector3(0.013f, 0.007f, 0.061f), color3);
				}
			}
			if (weapon.Kind == Family.Sniper)
			{
				Tube("Optic body", new Vector3(0f, 0.141f, 0.169f), 0.043f, 0.25f, color2);
				Tube("Objective lens", new Vector3(0f, 0.141f, 0.306f), 0.056f, 0.049f, new Color(0.27f, 0.44f, 0.5f));
			}
		}
		for (int l = 0; l < 5; l++)
		{
			Block("Receiver pin", new Vector3(num2 * 0.51f, 0.023f, 0.02f + (float)l * 0.039f), new Vector3(0.009f, 0.016f, 0.016f), color3);
		}
		DetailGun(Block, Tube, color, color2, color3, color4, num);
		if (!flag && selected != 6 && selected != 8)
		{
			reloadAction = new GameObject("Reload charging handle").transform;
			reloadAction.SetParent(heldGun, worldPositionStays: false);
			GunPart("Charging tab", new Vector3(num2 * 0.55f, 0.045f, 0.125f), new Vector3(0.051f, 0.023f, 0.046f), color3, PrimitiveType.Cube, Quaternion.identity, reloadAction);
		}
		void Block(string name, Vector3 p, Vector3 s, Color c)
		{
			object obj;
			switch (name)
			{
			default:
				obj = null;
				break;
			case "Magazine":
			case "Magazine rib":
			case "Belt box":
				obj = reloadFeed;
				break;
			}
			Transform parent = (Transform)obj;
			GunPart(name, p, s, c, PrimitiveType.Cube, Quaternion.identity, parent);
		}
		void Tube(string name, Vector3 p, float radius, float length, Color c)
		{
			Transform parent = ((name == "Cylinder" || name == "Chamber") ? reloadFeed : null);
			GunPart(name, p, new Vector3(radius * 2f, length * 0.5f, radius * 2f), c, PrimitiveType.Cylinder, Quaternion.Euler(90f, 0f, 0f), parent);
		}
	}

	private void DetailGun(Action<string, Vector3, Vector3, Color> box, Action<string, Vector3, float, float, Color> tube, Color steel, Color dark, Color polished, Color trim, float barrel)
	{
		string arg = ModelFeatures[selected];
		switch (selected)
		{
		case 0:
			box(arg, new Vector3(0f, -0.204f, -0.025f), new Vector3(0.086f, 0.047f, 0.104f), trim);
			break;
		case 1:
		{
			for (int m = 0; m < 5; m++)
			{
				box(arg, new Vector3(0f, 0.082f, 0.2f + (float)m * 0.038f), new Vector3(0.082f, 0.02f, 0.021f), steel);
			}
			box("Heavy underlug", new Vector3(0f, -0.019f, 0.311f), new Vector3(0.078f, 0.066f, 0.24f), dark);
			break;
		}
		case 2:
		{
			for (int k = -1; k <= 1; k += 2)
			{
				box(arg, new Vector3((float)k * 0.052f, 0.021f, -0.207f), new Vector3(0.015f, 0.02f, 0.34f), polished);
			}
			box("Retractable butt", new Vector3(0f, -0.009f, -0.374f), new Vector3(0.112f, 0.097f, 0.032f), dark);
			break;
		}
		case 3:
			box(arg, new Vector3(0f, 0.05f, -0.208f), new Vector3(0.055f, 0.026f, 0.31f), trim);
			box(arg, new Vector3(0f, -0.04f, -0.198f), new Vector3(0.055f, 0.024f, 0.31f), trim);
			box("Skeleton heel", new Vector3(0f, 0.005f, -0.361f), new Vector3(0.065f, 0.126f, 0.04f), steel);
			break;
		case 4:
			GunPart(arg, new Vector3(0.014f, -0.202f, 0.265f), new Vector3(0.072f, 0.169f, 0.083f), steel, PrimitiveType.Cube, Quaternion.Euler(-23f, 0f, 0f), reloadFeed);
			break;
		case 5:
		{
			GunPart(arg, new Vector3(0f, -0.109f, -0.158f), new Vector3(0.104f, 0.183f, 0.11f), dark, PrimitiveType.Cube, Quaternion.identity, reloadFeed);
			box("Carry arch", new Vector3(0f, 0.176f, 0.164f), new Vector3(0.067f, 0.034f, 0.21f), trim);
			for (int n = 0; n < 2; n++)
			{
				box("Carry arch support", new Vector3(0f, 0.116f, 0.081f + (float)n * 0.17f), new Vector3(0.059f, 0.1f, 0.036f), steel);
			}
			break;
		}
		case 6:
		{
			for (int l = 0; l < 7; l++)
			{
				GunPart(arg, new Vector3(0f, -0.019f, 0.325f + (float)l * 0.029f), new Vector3(0.148f, 0.104f, 0.014f), trim, PrimitiveType.Cube, Quaternion.identity, reloadFeed);
			}
			break;
		}
		case 7:
		{
			for (int j = -1; j <= 1; j += 2)
			{
				tube(arg, new Vector3((float)j * 0.046f, 0.034f, barrel - 0.11f), 0.026f, 0.25f, steel);
			}
			break;
		}
		case 8:
			reloadAction = new GameObject("Bolt pivot").transform;
			reloadAction.SetParent(heldGun, worldPositionStays: false);
			GunPart(arg, new Vector3(0.097f, 0.061f, 0.085f), new Vector3(0.075f, 0.023f, 0.022f), polished, PrimitiveType.Cube, Quaternion.identity, reloadAction);
			GunPart("Turn-bolt knob", new Vector3(0.139f, 0.053f, 0.077f), Vector3.one * 0.036f, steel, PrimitiveType.Sphere, Quaternion.identity, reloadAction);
			box("Cheek rest", new Vector3(0f, 0.062f, -0.205f), new Vector3(0.086f, 0.055f, 0.16f), trim);
			break;
		case 9:
			tube(arg, new Vector3(0f, 0.145f, 0.367f), 0.071f, 0.132f, dark);
			tube("Dark barrel sleeve", new Vector3(0f, 0.035f, barrel - 0.085f), 0.045f, 0.2f, steel);
			break;
		case 10:
		{
			for (int i = 0; i < 8; i++)
			{
				tube(arg, new Vector3(0.094f + (float)i * 0.018f, 0.028f - (float)i * 0.011f, 0.15f), 0.012f, 0.057f, new Color(0.65f, 0.49f, 0.27f));
			}
			break;
		}
		case 11:
			GunPart(arg, new Vector3(0.012f, -0.128f, 0.218f), new Vector3(0.223f, 0.052f, 0.223f), dark, PrimitiveType.Cylinder, Quaternion.Euler(0f, 0f, 90f), reloadFeed);
			box("Drum latch", new Vector3(0.071f, -0.11f, 0.215f), new Vector3(0.036f, 0.061f, 0.062f), polished);
			break;
		}
	}

	private void GunPart(string name, Vector3 point, Vector3 size, Color color, PrimitiveType primitive, Quaternion rotation, Transform parent = null)
	{
		GameObject obj = GameObject.CreatePrimitive(primitive);
		FieldScene.Changed(obj);
		obj.name = name;
		obj.transform.SetParent((parent != null) ? parent : heldGun, worldPositionStays: false);
		obj.transform.localPosition = point;
		obj.transform.localScale = size;
		obj.transform.localRotation = rotation;
		obj.GetComponent<Collider>().enabled = false;
		Renderer component = obj.GetComponent<Renderer>();
		component.sharedMaterial = Surface("gun:" + color, color);
		component.shadowCastingMode = ShadowCastingMode.Off;
	}

	internal static string FormatDistance(int metres)
	{
		return metres.ToString("N0", CultureInfo.InvariantCulture).Replace(',', ' ');
	}

	private static string Clock(float seconds)
	{
		int num = Mathf.CeilToInt(seconds);
		return (num / 60).ToString("00") + ":" + (num % 60).ToString("00");
	}

	private void OnGUI()
	{
		if (!GameRoot.IsPlaying || Player == null)
		{
			return;
		}
		UI.Begin();
		if (hudLine == null)
		{
			hudLine = new GUIStyle(GUI.skin.label)
			{
				fontSize = 19,
				alignment = TextAnchor.MiddleLeft,
				clipping = TextClipping.Clip
			};
			hudLine.normal.textColor = HudInk;
			hudStrong = new GUIStyle(hudLine)
			{
				fontSize = 23,
				fontStyle = FontStyle.Bold
			};
			hudPrompt = new GUIStyle(hudStrong)
			{
				alignment = TextAnchor.MiddleCenter,
				wordWrap = true
			};
			hudPrompt.normal.textColor = Color.white;
			mapLabel = new GUIStyle(hudLine);
			mapLabel.normal.textColor = new Color(0.96f, 0.95f, 0.89f);
			mapHeading = new GUIStyle(mapLabel)
			{
				fontSize = 30,
				fontStyle = FontStyle.Bold
			};
		}
		Vector3 position = Player.transform.position;
		if (routeMapOpen && !Won && !Player.IsDead)
		{
			DrawRouteMap(position);
			return;
		}
		float num = Mathf.Min(UI.W * 0.73f, Mathf.Max(740f, UI.W * 0.46f));
		float num2 = StatusHeight();
		float num3 = Mathf.Min(7f, num * 0.012f);
		float num4 = UI.W - num - 15f;
		float num5 = UI.H - num2 - 15f;
		float num6 = num * 0.375f;
		float num7 = num2 * 0.39f;
		Box(new Rect(num4, num5, num, num3), HudFrame);
		Box(new Rect(num4, num5 + num2 - num3, num, num3), HudFrame);
		Box(new Rect(num4, num5 + num3, num3, num2 - 2f * num3), HudFrame);
		Box(new Rect(num4 + num - num3, num5 + num3, num3, num2 - 2f * num3), HudFrame);
		Box(new Rect(num4 + num6 - num3 * 0.5f, num5 + num3, num3, num2 - 2f * num3), HudFrame);
		Box(new Rect(num4 + num3, num5 + num7 - num3 * 0.5f, num - 2f * num3, num3), HudFrame);
		Rect rect = new Rect(num4 + num3, num5 + num3, num6 - num3 * 1.5f, num7 - num3 * 1.5f);
		Rect rect2 = new Rect(num4 + num6 + num3 * 0.5f, num5 + num3, num - num6 - num3 * 1.5f, num7 - num3 * 1.5f);
		Rect rect3 = new Rect(rect.x, num5 + num7 + num3 * 0.5f, rect.width, num2 - num7 - num3 * 1.5f);
		Rect rect4 = new Rect(rect2.x, rect3.y, rect2.width, rect3.height);
		Box(rect, HudPaper);
		Box(rect2, HudPaper);
		Box(rect3, HudPaper);
		Box(rect4, HudPaper);
		string value = "Здоровье  " + Mathf.CeilToInt(Player.Health / Player.MaxHealth * 100f) + "%";
		Text(rect, 0, 2, value, strong: true);
		Text(rect, 1, 2, "Выносливость  " + Mathf.RoundToInt(Stamina * 100f) + "%");
		bool constructionHeld = SharedGameInput.ConstructionHeld;
		Text(rect2, 0, 2, constructionHeld ? "УКРЕПЛЕНИЕ" : "ОРУЖИЕ · КОЛЁСИКО");
		Text(rect2, 1, 2, constructionHeld ? (WallNames[buildPattern] + " · " + WoodPrice(buildPattern) + " дерева") : Arsenal[selected].Name, strong: true);
		Text(rect3, 0, 3, $"Патроны  {rounds[selected]} / {reserves[selected]}", strong: true);
		Text(rect3, 1, 3, $"Гранаты  {grenades}");
		Text(rect3, 2, 3, $"Дерево  {Wood}");
		float num8 = (float)(Elapsed % 600.0);
		float num9 = 14491f - Mathf.Clamp(position.z, 0f, 14491f);
		int num10 = (int)(Elapsed / 600.0);
		int num11 = Mathf.Max(0, (int)((Elapsed + (double)(num9 / 7f) - 300.0) / 600.0) + 1 - num10);
		if (Elapsed + (double)(num9 / 7f) < 300.0 || Won)
		{
			num11 = 0;
		}
		Text(rect4, 0, 4, "День " + Clock(Night ? 300f : (300f - num8)) + "    Ночь " + Clock(Night ? (600f - num8) : 300f));
		Text(rect4, 1, 4, "Волн пережито  " + num10 + "    Осталось ≈" + num11);
		Text(rect4, 2, 4, "Дистанция  " + FormatDistance(TravelerHudDistance(position.z)) + " / " + FormatDistance(14491) + " м", strong: true);
		Text(rect4, 3, 4, Regions[Region(position.z)] + ((reloadAt > 0f) ? " · перезарядка" : ""));
		Rect rect5 = MiniMapBounds();
		DrawMiniMap(rect5, position);
		GUI.Label(new Rect(rect5.x + 8f, rect5.y - 27f, rect5.width, 26f), "M · КАРТА", mapLabel);
		GUI.Label(new Rect(UI.W * 0.5f - 10f, UI.H * 0.5f - 13f, 20f, 26f), "+", hudPrompt);
		global::TravelerCrate travelerCrate = NearestCrate(position);
		global::TravelerTree travelerTree = ((playerCamera != null) ? AimedTree(playerCamera.transform) : null);
		string text = null;
		if (travelerCrate != null)
		{
			text = "E · " + ((travelerCrate.Weapon < 0) ? "забрать припасы" : Arsenal[travelerCrate.Weapon].Name);
		}
		else if (travelerTree != null && !harvested.Contains(travelerTree.Id))
		{
			text = "F · рубить дерево";
		}
		else if (constructionHeld)
		{
			text = "1/2/3 · тип    ПКМ · поворот    ЛКМ · поставить";
		}
		else if (Time.unscaledTime < announcementUntil)
		{
			text = announcement;
		}
		if (text != null)
		{
			Rect rect6 = PromptBounds(text);
			Box(rect6, HudFrame);
			GUI.Label(new Rect(rect6.x + 18f, rect6.y + 10f, rect6.width - 36f, rect6.height - 20f), text, hudPrompt);
		}
		if (Won || Player.IsDead)
		{
			EngineerUI.ModalBackdrop(Won ? "МАРШРУТ ЗАВЕРШЁН" : "ПУТЕШЕСТВЕННИК РАНЕН");
			Rect r = new Rect(UI.W / 2f - 365f, UI.H / 2f - 124f, 730f, 248f);
			EngineerUI.Panel(r, 0.97f);
			int metres = ((position.z < 10316f) ? 10291 : 14491);
			GUI.Label(new Rect(r.x + 25f, r.y + 28f, r.width - 50f, 88f), Won ? ("Бастион достигнут · " + FormatDistance(metres) + " м пройдено") : "Продолжите с последнего сохранения в главном меню.", hudPrompt);
			if (EngineerUI.Button(new Rect(r.center.x - 160f, r.y + 143f, 320f, 52f), "В главное меню"))
			{
				GameRoot.Instance.ExitToMenu();
			}
		}
	}

	private Rect PromptBounds(string hint)
	{
		GUIContent content = new GUIContent(hint);
		float num = Mathf.Clamp(hudPrompt.CalcSize(content).x + 54f, 500f, Mathf.Min(940f, UI.W - 40f));
		float num2 = Mathf.Max(56f, hudPrompt.CalcHeight(content, num - 36f) + 24f);
		float y = Mathf.Min(UI.H * 0.57f, UI.H - StatusHeight() - num2 - 31f);
		return new Rect((UI.W - num) * 0.5f, y, num, num2);
	}

	private static float StatusHeight()
	{
		return Mathf.Max(242f, UI.H * 0.229f);
	}

	private static Rect MiniMapBounds()
	{
		float num = Mathf.Min(UI.H * 0.25f, UI.W * 0.235f);
		return new Rect(15f, UI.H - num - 15f, num, num);
	}

	private void Text(Rect cell, int row, int count, string value, bool strong = false)
	{
		float num = cell.height / (float)count;
		GUI.Label(new Rect(cell.x + 10f, cell.y + num * (float)row, cell.width - 19f, num), value, strong ? hudStrong : hudLine);
	}

	private void DrawMiniMap(Rect rect, Vector3 player)
	{
		if (Event.current.type != EventType.Repaint)
		{
			return;
		}
		Box(rect, HudFrame);
		float num = 7f;
		float span = rect.width - num * 2f;
		GUI.BeginGroup(new Rect(rect.x + num, rect.y + num, span, span));
		Box(new Rect(0f, 0f, span, span), HudMap);
		float startZ = player.z - 92f;
		float mapRange = 340f;
		float centerX = player.x;
		for (int i = 1; i <= 5; i++)
		{
			float num2 = span * (float)i / 6f;
			Box(new Rect(num2, 0f, 1f, span), new Color(0.65f, 0.69f, 0.56f, 0.22f));
			Box(new Rect(0f, num2, span, 1f), new Color(0.65f, 0.69f, 0.56f, 0.22f));
		}
		for (int j = 0; j <= 32; j++)
		{
			float num3 = startZ + mapRange * (float)j / 32f;
			if (!(num3 < 0f) && !(num3 > 14499f))
			{
				Vector2 vector = Map(RoadX(num3), num3);
				Box(new Rect(vector.x - 1.7f, vector.y - 3.8f, 3.4f, 7.6f), HudRoute);
			}
		}
		int[] crossings = Crossings;
		foreach (int num4 in crossings)
		{
			Vector2 vector2 = Map(RoadX(num4), num4);
			Box(new Rect(0f, vector2.y - 2f, span, 4f), HudBridge);
			Box(new Rect(vector2.x - 3.5f, vector2.y - 4f, 7f, 8f), Color.white);
		}
		crossings = Settlements;
		foreach (int num5 in crossings)
		{
			Vector2 vector3 = Map(RoadX(num5) + 15f, num5);
			Box(new Rect(vector3.x - 3f, vector3.y - 3f, 6f, 6f), HudSettlement);
		}
		Vector2 pivot = Map(player.x, player.z);
		Matrix4x4 matrix = GUI.matrix;
		GUI.matrix = RotateMap(matrix, pivot, Player.transform.eulerAngles.y);
		Box(new Rect(pivot.x - 2.5f, pivot.y - 8f, 5f, 12f), Color.white);
		Box(new Rect(pivot.x - 5f, pivot.y - 5f, 10f, 4f), Color.white);
		GUI.matrix = matrix;
		GUI.EndGroup();
		Vector2 Map(float x, float z)
		{
			return new Vector2(span * (0.5f + (x - centerX) / mapRange), span * (1f - (z - startZ) / mapRange));
		}
	}

	private void DrawRouteMap(Vector3 player)
	{
		Rect plot;
		if (Event.current.type == EventType.Repaint)
		{
			Box(new Rect(0f, 0f, UI.W, UI.H), new Color(0.033f, 0.046f, 0.039f, 0.52f));
			Rect rect = new Rect(UI.W * 0.07f, UI.H * 0.055f, UI.W * 0.86f, UI.H * 0.89f);
			Box(rect, new Color(0.075f, 0.107f, 0.093f, 0.95f));
			GUI.Label(new Rect(rect.x + 24f, rect.y + 12f, rect.width * 0.72f, 36f), "Карта путешествия", mapHeading);
			int num = Mathf.Clamp(Mathf.RoundToInt(player.z), 0, 14491);
			GUI.Label(new Rect(rect.x + 24f, rect.y + 50f, rect.width * 0.72f, 27f), FormatDistance(num) + " / " + FormatDistance(14491) + " м · " + Regions[Region(player.z)], mapLabel);
			GUI.Label(new Rect(rect.xMax - 167f, rect.y + 17f, 150f, 26f), "M · закрыть", mapLabel);
			plot = new Rect(rect.x + 20f, rect.y + 86f, rect.width - 40f, rect.height - 126f);
			Box(plot, new Color(0.14f, 0.2f, 0.16f));
			for (int i = 1; i <= 14; i++)
			{
				float y = Plot(i * 1000, 0f).y;
				Box(new Rect(plot.x, y, plot.width, 1f), new Color(0.87f, 0.91f, 0.83f, 0.13f));
			}
			Vector2 vector = Plot(0f, RoadX(0f));
			for (int j = 1; j <= 160; j++)
			{
				float num2 = (float)(14491 * j) / 160f;
				Vector2 vector2 = Plot(num2, RoadX(num2));
				DrawMapLine(vector, vector2, (num2 <= (float)num) ? new Color(0.66f, 0.83f, 0.56f) : HudRoute, 3.5f);
				vector = vector2;
			}
			int[] crossings = Crossings;
			foreach (int num3 in crossings)
			{
				Vector2 vector3 = Plot(num3, RoadX(num3));
				Box(new Rect(vector3.x - 9f, vector3.y - 2f, 18f, 4f), HudBridge);
			}
			for (int l = 0; l < Settlements.Length; l++)
			{
				int num4 = Settlements[l];
				Vector2 vector4 = Plot(num4, RoadX(num4));
				Box(new Rect(vector4.x - 3.5f, vector4.y - 3.5f, 7f, 7f), HudSettlement);
				GUI.Label(new Rect((l % 2 == 0) ? (vector4.x + 14f) : Mathf.Max(plot.x + 6f, vector4.x - plot.width * 0.27f), vector4.y - 12f, plot.width * 0.27f - 14f, 24f), SiteNames[l], mapLabel);
			}
			Vector2 vector5 = Plot(0f, RoadX(0f));
			Vector2 vector6 = Plot(14491f, RoadX(14491f));
			GUI.Label(new Rect(vector5.x + 12f, vector5.y - 12f, plot.width * 0.26f, 24f), "Стартовый бастион", mapLabel);
			GUI.Label(new Rect(vector6.x + 12f, vector6.y - 12f, plot.width * 0.26f, 24f), "Конечный бастион", mapLabel);
			Vector2 vector7 = Plot(num, player.x);
			Box(new Rect(vector7.x - 5f, vector7.y - 5f, 10f, 10f), Color.white);
			float num5 = plot.yMax + 4f;
			Box(new Rect(rect.x + 24f, num5 + 9f, 8f, 8f), Color.white);
			GUI.Label(new Rect(rect.x + 39f, num5, 50f, 27f), "Вы", mapLabel);
			Box(new Rect(rect.x + 95f, num5 + 9f, 8f, 8f), HudSettlement);
			GUI.Label(new Rect(rect.x + 110f, num5, 118f, 27f), "Поселение", mapLabel);
			Box(new Rect(rect.x + 236f, num5 + 11f, 15f, 4f), HudBridge);
			GUI.Label(new Rect(rect.x + 256f, num5, 80f, 27f), "Мост", mapLabel);
		}
		Vector2 Plot(float z, float x)
		{
			return new Vector2(plot.center.x + (x - RoadX(z)) * plot.width / 780f + RoadX(z) * plot.width / 510f, Mathf.Lerp(plot.yMax - 14f, plot.y + 14f, Mathf.Clamp01(z / 14491f)));
		}
	}

	private static void DrawMapLine(Vector2 from, Vector2 to, Color color, float thickness)
	{
		Vector2 vector = to - from;
		Matrix4x4 matrix = GUI.matrix;
		GUI.matrix = RotateMap(matrix, from, Mathf.Atan2(vector.y, vector.x) * 57.29578f);
		Box(new Rect(from.x, from.y - thickness * 0.5f, vector.magnitude + 1f, thickness), color);
		GUI.matrix = matrix;
	}

	private static Matrix4x4 RotateMap(Matrix4x4 basis, Vector2 pivot, float angle)
	{
		return basis * Matrix4x4.TRS((Vector3)pivot, Quaternion.Euler(0f, 0f, angle), Vector3.one) * Matrix4x4.Translate((Vector3)(-pivot));
	}

	private static void Box(Rect rect, Color color)
	{
		Color color2 = GUI.color;
		GUI.color = color;
		GUI.DrawTexture(rect, Texture2D.whiteTexture);
		GUI.color = color2;
	}

	private int WoodPrice(int pattern)
	{
		return global::WaveBuildPrice.Scale(woodCosts[pattern], Wave);
	}

	private void Awake()
	{
		Active = this;
	}

	internal bool Initialize(bool resume)
	{
		Run run = null;
		if (resume)
		{
			try
			{
				run = JsonUtility.FromJson<Run>(File.ReadAllText(SavePath));
			}
			catch (Exception ex) when (ex is IOException || ex is ArgumentException)
			{
				Debug.LogWarning("Traveler save: " + ex.Message);
			}
			if (!Valid(run))
			{
				return false;
			}
		}
		GiveWeapon(0);
		Vector3 position = TrailPoint(0f) + Vector3.up * 1.03f;
		if (run != null)
		{
			Elapsed = run.elapsed;
			Wood = run.wood;
			grenades = run.grenades;
			Won = run.won;
			Stamina = run.stamina;
			selected = run.equipped;
			Array.Copy(run.weapons, owned, Arsenal.Length);
			Array.Copy(run.rounds, rounds, Arsenal.Length);
			Array.Copy(run.reserves, reserves, Arsenal.Length);
			int[] supplies = run.supplies;
			foreach (int item in supplies)
			{
				looted.Add(item);
			}
			if (run.trees != null)
			{
				supplies = run.trees;
				foreach (int item2 in supplies)
				{
					harvested.Add(item2);
				}
			}
			if (run.houseDamage != null)
			{
				supplies = run.houseDamage;
				foreach (int item3 in supplies)
				{
					destroyedHouseParts.Add(item3);
				}
			}
			if (run.bulletHoles != null)
			{
				supplies = run.bulletHoles;
				foreach (int num in supplies)
				{
					int num2 = num / 4096;
					if (!destroyedHouseParts.Contains(num2))
					{
						RecordBulletHole(num2, num % 4096);
					}
				}
			}
			position = run.player;
		}
		Stream(position.z);
		Transform transform = new GameObject("Traveler player").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.position = position;
		transform.rotation = Quaternion.Euler(0f, run?.yaw ?? 0f, 0f);
		Player = transform.gameObject.AddComponent<PlayerController>();
		if (run != null)
		{
			Player.Health = Mathf.Clamp(run.health, 1f, Player.MaxHealth);
			WallSave[] array = run.walls;
			for (int i = 0; i < array.Length; i++)
			{
				WallSave wallSave = array[i];
				PlaceWall(wallSave.position, Mathf.RoundToInt(wallSave.yaw), wallSave.pattern, wallSave.hp, wallSave.damage);
			}
		}
		lighting = new TerrainLighting(base.transform);
		RefreshSettlementLights(lighting.Apply(Elapsed));
		Physics.SyncTransforms();
		if (Won)
		{
			UnlockCursor();
		}
		return true;
	}

	private static bool Valid(Run data)
	{
		if (data == null || data.schema != 1 || !(data.elapsed >= 0.0) || !(data.elapsed <= 864000.0) || !ValidPosition(data.player) || !(data.player.z >= -95f) || !(data.player.z <= 14519f) || !(data.health > 0f) || !(data.health <= 10000f) || !(Mathf.Abs(data.yaw) <= 360f) || data.wood < 0 || data.wood > 240 || data.grenades < 0 || data.grenades > 12 || data.equipped < 0 || data.equipped >= Arsenal.Length || data.weapons?.Length != Arsenal.Length || data.rounds?.Length != Arsenal.Length || data.reserves?.Length != Arsenal.Length || !data.weapons[data.equipped] || data.supplies == null || data.supplies.Length > Settlements.Length * 3 || data.walls == null || data.walls.Length > 96)
		{
			return false;
		}
		int[] supplies = data.supplies;
		foreach (int num in supplies)
		{
			if (num < 0 || num >= Settlements.Length * 3)
			{
				return false;
			}
		}
		int num2 = Settlements.Length * 3 * 64;
		int[] houseDamage = data.houseDamage;
		if (houseDamage != null && houseDamage.Length > num2)
		{
			return false;
		}
		if (data.houseDamage != null)
		{
			supplies = data.houseDamage;
			foreach (int num3 in supplies)
			{
				if (num3 < 0 || num3 >= num2)
				{
					return false;
				}
			}
		}
		int[] bulletHoles = data.bulletHoles;
		if (bulletHoles != null && bulletHoles.Length > 16384)
		{
			return false;
		}
		if (data.bulletHoles != null)
		{
			supplies = data.bulletHoles;
			foreach (int num4 in supplies)
			{
				if (num4 < 0 || num4 >= num2 * 4096)
				{
					return false;
				}
			}
		}
		for (int j = 0; j < Arsenal.Length; j++)
		{
			if (data.rounds[j] < 0 || data.rounds[j] > Arsenal[j].Magazine || data.reserves[j] < 0 || data.reserves[j] > Arsenal[j].Stock * 2)
			{
				return false;
			}
		}
		WallSave[] array = data.walls;
		for (int i = 0; i < array.Length; i++)
		{
			WallSave wallSave = array[i];
			if (wallSave.pattern < 0 || wallSave.pattern > 2 || !ValidPosition(wallSave.position) || !(Mathf.Abs(wallSave.yaw) <= 360f) || !(wallSave.hp > 0f) || !(wallSave.hp <= 10000f) || (wallSave.damage != null && wallSave.damage.Length > 8000))
			{
				return false;
			}
		}
		if (data.stamina >= 0f && data.stamina <= 1f)
		{
			int[] trees = data.trees;
			if (trees == null || trees.Length <= 560)
			{
				return true;
			}
		}
		return false;
	}

	private static bool ValidPosition(Vector3 p)
	{
		if (Mathf.Abs(p.x - RoadX(p.z)) < 360f && Mathf.Abs(p.y) < 120f && p.z >= -190f)
		{
			return p.z < 14651f;
		}
		return false;
	}

	public void SaveRun()
	{
		if (Player == null || Player.IsDead || !advancedDuringFrame)
		{
			return;
		}
		List<WallSave> list = new List<WallSave>();
		foreach (TravelerWall wall in walls)
		{
			if (!(wall == null) && !(wall.Body.Health <= 0f))
			{
				VoxelWallDamage component = wall.GetComponent<VoxelWallDamage>();
				list.Add(new WallSave
				{
					pattern = wall.Pattern,
					position = wall.Foundation,
					yaw = wall.transform.eulerAngles.y,
					hp = wall.Body.Health,
					damage = ((component != null) ? component.MissingCells() : null)
				});
			}
		}
		Run run = new Run
		{
			elapsed = Elapsed,
			wood = Wood,
			grenades = grenades,
			equipped = selected,
			player = Player.transform.position,
			yaw = Player.transform.eulerAngles.y,
			health = Player.Health,
			stamina = Stamina,
			won = Won,
			supplies = new List<int>(looted).ToArray(),
			trees = new List<int>(harvested).ToArray(),
			houseDamage = new List<int>(destroyedHouseParts).ToArray(),
			bulletHoles = SaveBulletHoles(),
			weapons = owned,
			rounds = rounds,
			reserves = reserves,
			walls = list.ToArray()
		};
		if (!Valid(run))
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
			string text = SavePath + ".tmp";
			File.WriteAllText(text, JsonUtility.ToJson(run));
			if (File.Exists(SavePath))
			{
				try
				{
					File.Replace(text, SavePath, null, ignoreMetadataErrors: true);
				}
				catch (UnauthorizedAccessException)
				{
					File.Copy(text, SavePath, overwrite: true);
					File.Delete(text);
				}
			}
			else
			{
				File.Move(text, SavePath);
			}
			ResumeRouting.MarkTraveler();
		}
		catch (Exception ex2) when (ex2 is IOException || ex2 is UnauthorizedAccessException)
		{
			Debug.LogWarning("Traveler save: " + ex2.Message);
		}
	}

	private void Update()
	{
		if (!GameRoot.IsPlaying || Won || Player == null)
		{
			return;
		}
		if (Player.IsDead)
		{
			UnlockCursor();
			ClearBuildPreview();
			return;
		}
		Elapsed += Time.deltaTime;
		advancedDuringFrame = true;
		Vector3 position = Player.transform.position;
		if (position.y < -44f || Mathf.Abs(position.x - RoadX(position.z)) > 344f || position.z < -95f || position.z > 14519f)
		{
			float z = Mathf.Clamp(position.z, 0f, 14475f);
			PositionPlayer(TrailPoint(z) + Vector3.up * 1.15f);
			Player.TakeDamage(24f);
			Announce("Возвращение на дорогу");
			position = Player.transform.position;
		}
		Stream(position.z);
		RefreshSettlementLights(lighting.Apply(Elapsed));
		UpdateNight(position);
		ObserveTravelerAchievements(position);
		if (!routeMapOpen && SharedGameInput.InteractDown)
		{
			CollectNearest(position);
		}
		if (position.z >= 14491f && Mathf.Abs(position.x - RoadX(14491f)) < 3.55f && Mathf.Abs(position.y - Grade(14491f) - 0.9f) < 2f)
		{
			Won = true;
			Achievements.Unlock("travel-victory");
			ClearBuildPreview();
			UnlockCursor();
			SaveRun();
		}
	}

	private void PositionPlayer(Vector3 p)
	{
		CharacterController component = Player.GetComponent<CharacterController>();
		component.enabled = false;
		Player.transform.position = p;
		component.enabled = true;
		Physics.SyncTransforms();
	}

	private void UpdateNight(Vector3 p)
	{
		for (int num = waveEnemies.Count - 1; num >= 0; num--)
		{
			Zombie zombie = waveEnemies[num];
			if (zombie == null)
			{
				waveEnemies.RemoveAt(num);
			}
			else if (!Night || Vector3.SqrMagnitude(zombie.transform.position - p) > 15625f)
			{
				UnityEngine.Object.Destroy(zombie.gameObject);
				waveEnemies.RemoveAt(num);
			}
		}
		if (!Night)
		{
			return;
		}
		if (observedWave != Wave)
		{
			observedWave = Wave;
			nextPack = 0f;
			Announce("НОЧЬ · ВОЛНА " + Wave);
		}
		if (Time.time < nextPack)
		{
			return;
		}
		int wave = Wave;
		nextPack = Time.time + (float)(wave switch
		{
			2 => 38, 
			1 => 45, 
			_ => 30, 
		});
		int num2 = wave switch
		{
			2 => 10, 
			1 => 6, 
			_ => 26, 
		};
		int num3 = Mathf.Min(wave switch
		{
			2 => 6, 
			1 => 4, 
			_ => 5 + wave * 2, 
		}, num2 - waveEnemies.Count);
		float num4 = UnityEngine.Random.value * MathF.PI * 2f;
		for (int i = 0; i < num3; i++)
		{
			float f = num4 + (float)i * MathF.PI * 2f / (float)Mathf.Max(1, num3);
			float num5 = Mathf.Clamp(p.z + Mathf.Sin(f) * 35f, -65f, 14501f);
			float num6 = Mathf.Clamp(p.x + Mathf.Cos(f) * 38f, RoadX(num5) - 92f, RoadX(num5) + 92f);
			if (NearRiver(num5))
			{
				num5 += (float)((p.z < num5) ? (-33) : 33);
				num6 = RoadX(num5) + (float)((num6 < RoadX(num5)) ? (-10) : 10);
			}
			Vector3 pos = new Vector3(num6, Ground(num6, num5) + 1.3f, num5);
			Zombie.Kind kind = Zombie.Kind.Normal;
			if (wave >= 3)
			{
				kind = ((i % 7 == 2) ? Zombie.Kind.Pistol : ((i % 9 == 6) ? Zombie.Kind.Grenadier : ((i % 3 == 0) ? Zombie.Kind.Runner : Zombie.Kind.Normal)));
			}
			else if (wave == 2)
			{
				kind = i switch
				{
					0 => Zombie.Kind.Runner, 
					2 => Zombie.Kind.Pistol, 
					_ => Zombie.Kind.Normal, 
				};
			}
			waveEnemies.Add(Zombie.Create(pos, kind, wave));
		}
	}

	private void AddCrate(Transform root, int id, Vector3 point, int weapon)
	{
		GameObject gameObject = Shape(root, "Traveler supply crate", point, new Vector3(1f, 0.55f, 0.68f), new Color(0.44f, 0.55f, 0.27f));
		Shape(gameObject.transform, "Chest latch", point + new Vector3(0f, 0.055f, -0.345f), new Vector3(0.14f, 0.15f, 0.045f), new Color(0.76f, 0.66f, 0.4f), solid: false);
		global::TravelerCrate travelerCrate = gameObject.AddComponent<global::TravelerCrate>();
		travelerCrate.Id = id;
		travelerCrate.Weapon = weapon;
		crates.Add(travelerCrate);
	}

	private global::TravelerCrate NearestCrate(Vector3 p)
	{
		crates.RemoveAll((global::TravelerCrate item) => item == null);
		global::TravelerCrate result = null;
		float num = 10.240001f;
		foreach (global::TravelerCrate crate in crates)
		{
			float sqrMagnitude = (crate.transform.position - p).sqrMagnitude;
			if (!(sqrMagnitude >= num) && !looted.Contains(crate.Id))
			{
				result = crate;
				num = sqrMagnitude;
			}
		}
		return result;
	}

	private bool CollectNearest(Vector3 p)
	{
		global::TravelerCrate travelerCrate = NearestCrate(p);
		if (travelerCrate == null || !looted.Add(travelerCrate.Id))
		{
			return false;
		}
		int num = travelerCrate.Id / 3 * 3;
		int count = (looted.Contains(num) ? 1 : 0) + (looted.Contains(num + 1) ? 1 : 0) + (looted.Contains(num + 2) ? 1 : 0);
		Achievements.RecordObjective("travel-loot", count);
		Wood = Mathf.Min(240, Wood + 12);
		grenades = Mathf.Min(12, grenades + 1);
		Player.Heal(45f);
		for (int i = 0; i < Arsenal.Length; i++)
		{
			if (owned[i])
			{
				reserves[i] = Mathf.Min(Arsenal[i].Stock * 2, reserves[i] + Arsenal[i].Magazine);
			}
		}
		if (travelerCrate.Weapon >= 0)
		{
			GiveWeapon(travelerCrate.Weapon);
			Announce("Подобрано: " + Arsenal[travelerCrate.Weapon].Name + " и припасы");
		}
		else
		{
			Announce("Подобрано: патроны, граната, древесина и аптечка");
		}
		crates.Remove(travelerCrate);
		UnityEngine.Object.Destroy(travelerCrate.gameObject);
		SaveRun();
		return true;
	}

	private void HandleBuild(Camera camera)
	{
		walls.RemoveAll((TravelerWall item) => item == null || item.Body.Health <= 0f);
		if (Input.GetKeyDown(KeyCode.Alpha1))
		{
			buildPattern = 0;
		}
		if (Input.GetKeyDown(KeyCode.Alpha2))
		{
			buildPattern = 1;
		}
		if (Input.GetKeyDown(KeyCode.Alpha3))
		{
			buildPattern = 2;
		}
		if (Input.GetMouseButtonDown(1))
		{
			buildYaw = (buildYaw + 90) % 360;
		}
		Transform transform = camera.transform;
		if (!Trace(transform.position, transform.forward, 7f, out var closest))
		{
			ClearBuildPreview();
			return;
		}
		Vector3 vector = WallSizes[buildPattern];
		Quaternion quaternion = Quaternion.Euler(0f, buildYaw, 0f);
		Vector3 vector2 = closest.point + Vector3.up * (vector.y * 0.5f + 0.035f);
		bool flag = closest.normal.y > 0.78f && Wood >= WoodPrice(buildPattern) && walls.Count < 96 && !Physics.CheckBox(vector2, new Vector3(vector.x * 0.48f, vector.y * 0.48f, vector.z * 0.57f), quaternion, -5, QueryTriggerInteraction.Ignore);
		if (placementPreview == null)
		{
			placementPreview = Shape(base.transform, "Wall placement preview", vector2, vector, WoodColor, solid: false);
		}
		placementPreview.transform.SetPositionAndRotation(vector2, quaternion);
		placementPreview.transform.localScale = vector;
		placementPreview.GetComponent<Renderer>().sharedMaterial = (flag ? Surface("place-ok", new Color(0.32f, 0.62f, 0.38f)) : Surface("place-blocked", new Color(0.65f, 0.25f, 0.19f)));
		if (SharedGameInput.PlaceDown && flag && TryBuild(closest.point, buildYaw, buildPattern))
		{
			SaveRun();
		}
	}

	private bool TryBuild(Vector3 p, int yaw, int pattern)
	{
		walls.RemoveAll((TravelerWall item) => item == null || item.Body.Health <= 0f);
		int num = WoodPrice(pattern);
		if (walls.Count >= 96 || Wood < num)
		{
			return false;
		}
		PlaceWall(p, yaw, pattern, 240f);
		Wood -= num;
		ObserveBuiltFortification(p);
		return true;
	}

	private void PlaceWall(Vector3 p, int yaw, int pattern, float hp, int[] damage = null)
	{
		GameObject gameObject = Buildable.Create(wallTypes[pattern], p, Quaternion.Euler(0f, yaw, 0f), Player);
		TravelerWall travelerWall = gameObject.AddComponent<TravelerWall>();
		travelerWall.Body = gameObject.GetComponent<Buildable>();
		travelerWall.Pattern = pattern;
		travelerWall.Foundation = p;
		travelerWall.Body.LoadState(1, hp, 0);
		walls.Add(travelerWall);
		if (damage != null && damage.Length != 0)
		{
			travelerWall.Body.RestoreTravelerDamage(damage);
		}
	}

	internal GameObject WoodWall(int pattern)
	{
		Vector3 vector = WallSizes[pattern];
		GameObject gameObject = new GameObject(pattern switch
		{
			2 => "WallTallModel", 
			1 => "WallLongModel", 
			_ => "WallModel", 
		});
		int num = Mathf.RoundToInt(vector.y / 0.19f);
		float num2 = vector.y / (float)num;
		for (int i = 0; i < num; i++)
		{
			Shape(gameObject.transform, "Wooden plank", new Vector3(0f, ((float)i + 0.5f) * num2, 0f), new Vector3(vector.x, num2 - 0.014f, vector.z * 0.66f), WoodColor * (0.85f + (float)(i % 5) * 0.065f), solid: false);
		}
		for (int j = -1; j <= 1; j += 2)
		{
			Shape(gameObject.transform, "Timber post", new Vector3((float)j * vector.x * 0.41f, vector.y * 0.5f, -0.045f), new Vector3(0.18f, vector.y, vector.z), WoodColor * 0.77f, solid: false);
		}
		return gameObject;
	}

	private void ClearBuildPreview()
	{
		if (!(placementPreview == null))
		{
			UnityEngine.Object.Destroy(placementPreview);
			placementPreview = null;
		}
	}

	internal bool Sprint(bool requested)
	{
		bool flag = requested && !winded && Stamina > 0f;
		Stamina = Mathf.Clamp01(Stamina + Time.deltaTime * (flag ? (-0.095f) : 0.115f));
		if (Stamina <= 0.001f)
		{
			winded = true;
		}
		else if (Stamina >= 0.23f)
		{
			winded = false;
		}
		return flag;
	}

	private void Announce(string message)
	{
		announcement = message;
		announcementUntil = Time.unscaledTime + 4.5f;
	}

	private static void UnlockCursor()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	private void OnDestroy()
	{
		ReleaseWorld();
		foreach (Material value in surfaceMaterials.Values)
		{
			UnityEngine.Object.Destroy(value);
		}
		foreach (Texture2D value2 in buildingTextures.Values)
		{
			UnityEngine.Object.Destroy(value2);
		}
		UnityEngine.Object.Destroy(asphaltColor);
		UnityEngine.Object.Destroy(asphaltNormal);
		UnityEngine.Object.Destroy(soilColor);
		UnityEngine.Object.Destroy(soilNormal);
	}

	internal void ReleaseWorld()
	{
		if (!(Active != this))
		{
			Active = null;
			lighting?.Restore();
		}
	}

	internal static float RoadX(float z)
	{
		return 16f * Mathf.Sin(z / 196f) + 12f * Mathf.Sin(z / 460f);
	}

	private static int Region(float z)
	{
		if (z < 10291f)
		{
			return Mathf.Clamp(Mathf.FloorToInt(z / 2058.2f), 0, 4);
		}
		if (!(z < 12400f))
		{
			return 6;
		}
		return 5;
	}

	private static float Grade(float z)
	{
		return 2.5f * Mathf.Sin(z / 141f) + 4f * Mathf.Sin(z / 500f);
	}

	private static float Ground(float x, float z)
	{
		float value = Mathf.Abs(x - RoadX(z));
		float num = (Mathf.PerlinNoise(8f + x * 0.024f, 7f + z * 0.013f) - 0.3f) * Mathf.Lerp(6f, 19f, Mathf.PerlinNoise(z * 0.0008f, 0.6f));
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 53f, value));
		float num3 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(36f, 104f, value));
		float num4 = Region(z) switch
		{
			1 => 19, 
			4 => 16, 
			0 => 8, 
			2 => 5, 
			5 => 12, 
			6 => 24, 
			_ => 10, 
		};
		num += Mathf.Pow(Mathf.PerlinNoise(x * 0.0095f + 60f, z * 0.006f), 2f) * num4 * num3;
		float num5 = 0f;
		int[] crossings = Crossings;
		foreach (int num6 in crossings)
		{
			num5 = Mathf.Max(num5, 7.4f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 28f, Mathf.Abs(z - (float)num6)))));
		}
		return Grade(z) + num * num2 - num5 + WideRelief(x - RoadX(z), z);
	}

	private static float WideRelief(float across, float z)
	{
		float num = Mathf.Abs(across);
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(105f, 151f, num));
		if (num2 == 0f)
		{
			return 0f;
		}
		float num3 = ((across < 0f) ? 1 : (-1));
		float num4 = 258f + 26f * Mathf.Sin(z / 151f + num3) + 23f * Mathf.Sin(z / 389f - num3);
		float num5 = Mathf.Exp(0f - Mathf.Pow((num - num4) / 69f, 2f));
		float num6 = Mathf.PerlinNoise(43f + num3 * 3f, num * 0.004f + z * 0.0046f);
		float num7 = Mathf.PerlinNoise(13f + across * 0.023f, 18f + z * 0.014f);
		float num8 = Mathf.PerlinNoise(59f + across * 0.013f, 5f + z * 0.007f);
		float num9 = num5 * (24f + 51f * num6 + 16f * num7);
		float num10 = 169f + 18f * Mathf.Sin(z / 121f + num3) + 12f * Mathf.Sin(z / 51f);
		float num11 = Mathf.Exp(0f - Mathf.Pow((num - num10) / 32f, 2f)) * (9f + 9f * num6);
		float num12 = num10 + 11f * Mathf.Sin(z / 69f + num3);
		float num13 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 24f, Mathf.Abs(num - num12)));
		float num14 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.23f, 0.65f, Mathf.PerlinNoise(37f + num3 * 3f, z * 0.004f + 11f)));
		return num2 * (num9 + (num8 - 0.5f) * 11f - num11 - num13 * (8f + 11f * num14));
	}

	internal static Vector3 TrailPoint(float z)
	{
		return new Vector3(RoadX(z), Grade(z), z);
	}

	private void Stream(float z)
	{
		int num = Mathf.FloorToInt(z / 192f);
		if (num == chunkCenter)
		{
			return;
		}
		chunkCenter = num;
		for (int i = num - 2; i <= num + 3; i++)
		{
			if (i >= -1 && i <= Mathf.CeilToInt(76.30729f) && !chunks.ContainsKey(i))
			{
				chunks.Add(i, BuildChunk(i));
			}
		}
		chunkRemoval.Clear();
		foreach (KeyValuePair<int, Transform> chunk in chunks)
		{
			if (chunk.Key < num - 2 || chunk.Key > num + 3)
			{
				chunkRemoval.Add(chunk.Key);
			}
		}
		foreach (int item in chunkRemoval)
		{
			Transform retired = chunks[item];
			houseParts.RemoveAll((HousePart part) => part.Visual == null || part.Visual.transform.IsChildOf(retired));
			UnityEngine.Object.Destroy(retired.gameObject);
			chunks.Remove(item);
		}
	}

	private Transform BuildChunk(int index)
	{
		float num = index * 192;
		Transform transform = new GameObject("Traveler terrain " + index).transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		Vector3[] array = new Vector3[2275];
		Vector2[] array2 = new Vector2[array.Length];
		List<int>[] array3 = new List<int>[4]
		{
			new List<int>(),
			new List<int>(),
			new List<int>(),
			new List<int>()
		};
		for (int i = 0; i < 25; i++)
		{
			float num2 = num + (float)(i * 8);
			for (int j = 0; j < 91; j++)
			{
				float num3 = RoadX(num2) + (float)(j * 8) - 360f;
				int num4 = i * 91 + j;
				array[num4] = new Vector3(num3, Ground(num3, num2), num2);
				array2[num4] = new Vector2(num3 * 0.15f, num2 * 0.15f);
			}
		}
		for (int k = 0; k < 24; k++)
		{
			for (int l = 0; l < 90; l++)
			{
				int num5 = k * 91 + l;
				float z = num + (float)(k * 8) + 4f;
				float num6 = (array[num5].y + array[num5 + 1].y + array[num5 + 91].y + array[num5 + 91 + 1].y) * 0.25f - Grade(z);
				float num7 = Mathf.Abs(((float)l + 0.5f) * 8f - 360f);
				float num8 = ((Region(z) >= 5) ? 45 : 59);
				int num9 = ((!(num7 < 104f)) ? ((num6 > num8) ? 3 : ((num6 > 23f) ? 1 : ((num6 < -6f) ? 2 : 0))) : 0);
				List<int> obj = array3[num9];
				obj.Add(num5);
				obj.Add(num5 + 91);
				obj.Add(num5 + 1);
				obj.Add(num5 + 1);
				obj.Add(num5 + 91);
				obj.Add(num5 + 91 + 1);
			}
		}
		Mesh mesh = new Mesh
		{
			name = "Traveler terrain",
			vertices = array,
			uv = array2,
			subMeshCount = array3.Length
		};
		for (int m = 0; m < array3.Length; m++)
		{
			mesh.SetTriangles(array3[m], m, calculateBounds: false);
		}
		mesh.RecalculateBounds();
		mesh.RecalculateNormals();
		mesh.RecalculateTangents();
		transform.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		int num10 = Region(num + 96f);
		Color color = GroundColors[num10];
		MeshRenderer meshRenderer = transform.gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterials = new Material[4]
		{
			Surface("ground:" + num10, color),
			Surface("ground-ridge:" + num10, Color.Lerp(color, new Color(0.51f, 0.46f, 0.42f), 0.65f)),
			Surface("ground-ravine:" + num10, Color.Lerp(color, new Color(0.31f, 0.29f, 0.21f), 0.54f)),
			Surface("ground-summit", new Color(0.78f, 0.79f, 0.77f))
		};
		transform.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<int> list3 = new List<int>();
		for (int n = 0; n <= 48; n++)
		{
			float num11 = num + (float)(n * 4);
			Vector3 vector = TrailPoint(num11) + Vector3.up * 0.065f;
			int count = list.Count;
			list.Add(vector - Vector3.right * 3.5f);
			list.Add(vector + Vector3.right * 3.5f);
			list2.Add(new Vector2(0f, num11 * 0.17f));
			list2.Add(new Vector2(1f, num11 * 0.17f));
			if (n != 0)
			{
				list3.AddRange(new int[6]
				{
					count - 2,
					count,
					count - 1,
					count - 1,
					count,
					count + 1
				});
			}
			if (n % 4 == 1 && !NearRiver(num11))
			{
				Shape(transform, "Road marking", vector + Vector3.up * 0.019f, new Vector3(0.105f, 0.034f, 3.1f), new Color(0.66f, 0.57f, 0.36f), solid: false);
			}
		}
		Mesh mesh2 = new Mesh
		{
			name = "Road surface"
		};
		mesh2.SetVertices(list);
		mesh2.SetUVs(0, list2);
		mesh2.SetTriangles(list3, 0);
		mesh2.RecalculateNormals();
		mesh2.RecalculateTangents();
		Transform obj2 = new GameObject("Road surface").transform;
		obj2.SetParent(transform, worldPositionStays: false);
		obj2.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh2;
		MeshRenderer meshRenderer2 = obj2.gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer2);
		meshRenderer2.sharedMaterial = Surface("road", RoadColor);
		Mesh mesh3 = BuildVerge(transform, index, num, array, 91);
		transform.gameObject.AddComponent<global::TravelerMeshes>().Meshes = new Mesh[3] { mesh, mesh2, mesh3 };
		int[] crossings = Crossings;
		foreach (int num13 in crossings)
		{
			if ((float)num13 >= num && (float)num13 < num + 192f)
			{
				BuildBridge(transform, num13);
			}
		}
		for (int num14 = 0; num14 < Settlements.Length; num14++)
		{
			if ((float)Settlements[num14] >= num && (float)Settlements[num14] < num + 192f)
			{
				BuildSettlement(transform, num14);
			}
		}
		if (index == 0)
		{
			BuildBastion(transform, 9, destination: false);
		}
		if (14491f >= num && 14491f < num + 192f)
		{
			BuildBastion(transform, 14491, destination: true);
		}
		DressLandscape(transform, index, num);
		return transform;
	}

	private Mesh BuildVerge(Transform root, int index, float start, Vector3[] surface, int columns)
	{
		List<Vector3> list = new List<Vector3>();
		List<int>[] array = new List<int>[3]
		{
			new List<int>(),
			new List<int>(),
			new List<int>()
		};
		System.Random random = new System.Random(571 * index + 9411);
		int num = Region(start + 90f);
		int num2;
		switch (num)
		{
		default:
			num2 = 56;
			break;
		case 0:
			num2 = 74;
			break;
		case 2:
		case 5:
			num2 = 86;
			break;
		}
		int num3 = num2;
		for (int i = 0; i < num3; i++)
		{
			float center = start + 3f + VergeValue(random) * 186f;
			float num4 = (((i & 1) != 0) ? 1 : (-1));
			bool flag = Array.Exists(Settlements, (int site) => Mathf.Abs((float)site - center) < 36f);
			float num5 = ((i % 3 == 0) ? Mathf.Lerp(14f, 34f, VergeValue(random)) : Mathf.Lerp(4.1f, 8.5f, VergeValue(random)));
			bool flag2 = flag && i % 4 == 0;
			if (flag)
			{
				num5 = (flag2 ? Mathf.Lerp(32f, 38f, VergeValue(random)) : Mathf.Min(num5, 7.1f));
			}
			for (int num6 = 0; num6 < 6; num6++)
			{
				float num7 = Mathf.Clamp(center + (VergeValue(random) - 0.5f) * 8f, start + 0.12f, start + 192f - 0.12f);
				if (!NearRiver(num7) && !(num7 < 31f) && !(num7 > 14467f) && !NearHouseApproach(num7))
				{
					float num8 = Mathf.Max(3.94f, num5 + (VergeValue(random) - 0.5f) * 2.5f);
					if (flag && !flag2)
					{
						num8 = Mathf.Min(num8, 7.6f);
					}
					float x = RoadX(num7) + num4 * num8;
					float num9 = VergeHeight(surface, columns, start, x, num7);
					Vector3 foot = new Vector3(x, num9 - 0.029f, num7);
					if (num6 < 2 || num8 < 4.5f)
					{
						float radius = Mathf.Lerp(0.073f, (num8 < 5f) ? 0.18f : 0.39f, VergeValue(random));
						AddVergeStone(foot, radius, random, list, array[2]);
					}
					else
					{
						float height = Mathf.Lerp(0.17f, flag ? 0.35f : 0.58f, VergeValue(random));
						AddVergeTuft(foot, height, random, list, array[(i + num6) & 1]);
					}
				}
			}
		}
		Mesh mesh = new Mesh
		{
			name = "Roadside vegetation"
		};
		mesh.SetVertices(list);
		mesh.subMeshCount = array.Length;
		for (int num10 = 0; num10 < array.Length; num10++)
		{
			mesh.SetTriangles(array[num10], num10, calculateBounds: false);
		}
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		GameObject obj = new GameObject("Roadside vegetation");
		obj.transform.SetParent(root, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		MeshRenderer meshRenderer2 = meshRenderer;
		meshRenderer2.sharedMaterials = new Material[3]
		{
			Surface("verge:" + num, VergeColors[num]),
			Surface("verge-dry:" + num, Color.Lerp(VergeColors[num], new Color(0.62f, 0.53f, 0.34f), 0.46f)),
			Surface("verge-stone:" + num, Color.Lerp(GroundColors[num], new Color(0.6f, 0.57f, 0.53f), 0.58f))
		};
		meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
		return mesh;
	}

	private static float VergeValue(System.Random random)
	{
		return (float)random.NextDouble();
	}

	private static bool NearHouseApproach(float z)
	{
		for (int i = 0; i < Settlements.Length; i++)
		{
			float num = Settlements[i];
			if (Mathf.Abs(z - num) > 30f)
			{
				continue;
			}
			int style = i % SiteKinds.Length;
			for (int j = 0; j < 3; j++)
			{
				if (Mathf.Abs(z - SettlementHouseZ(num, style, j)) < 3.1f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static float VergeHeight(Vector3[] surface, int columns, float start, float x, float z)
	{
		float num = (z - start) / 8f;
		int num2 = Mathf.FloorToInt(num);
		float num3 = num - (float)num2;
		int num4 = num2 * columns;
		float num5 = Mathf.Lerp(surface[num4].x, surface[num4 + columns].x, num3);
		float num6 = (x - num5) / 8f;
		int num7 = Mathf.FloorToInt(num6);
		float num8 = num6 - (float)num7;
		int num9 = num4 + num7;
		int num10 = num9 + 1;
		int num11 = num9 + columns;
		int num12 = num11 + 1;
		float y = surface[num9].y;
		float y2 = surface[num10].y;
		float y3 = surface[num11].y;
		float y4 = surface[num12].y;
		if (!(num8 + num3 <= 1f))
		{
			return y4 + (y3 - y4) * (1f - num8) + (y2 - y4) * (1f - num3);
		}
		return y + (y2 - y) * num8 + (y3 - y) * num3;
	}

	private static void AddVergeTuft(Vector3 foot, float height, System.Random random, List<Vector3> points, List<int> faces)
	{
		float num = VergeValue(random) * MathF.PI * 2f;
		for (int i = 0; i < 4; i++)
		{
			float f = num + (float)i * 2.39996f;
			Vector3 vector = new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f));
			Vector3 vector2 = Vector3.Cross(Vector3.up, vector) * height * 0.08f;
			Vector3 item = foot + Vector3.up * (height * Mathf.Lerp(0.55f, 1f, VergeValue(random))) + vector * (height * 0.49f);
			int count = points.Count;
			points.Add(foot - vector2);
			points.Add(foot + vector2);
			points.Add(item);
			points.Add(foot - vector2);
			points.Add(item);
			points.Add(foot + vector2);
			for (int j = 0; j < 6; j++)
			{
				faces.Add(count + j);
			}
		}
	}

	private static void AddVergeStone(Vector3 foot, float radius, System.Random random, List<Vector3> points, List<int> faces)
	{
		int count = points.Count;
		float num = VergeValue(random) * MathF.PI * 2f;
		for (int i = 0; i < 5; i++)
		{
			float f = num + (float)i * MathF.PI * 0.4f;
			float num2 = radius * Mathf.Lerp(0.72f, 1.12f, VergeValue(random));
			points.Add(foot + new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2));
		}
		points.Add(foot + new Vector3(radius * 0.17f, radius * 0.65f, (0f - radius) * 0.22f));
		for (int j = 0; j < 5; j++)
		{
			faces.Add(count + j);
			faces.Add(count + 5);
			faces.Add(count + (j + 1) % 5);
		}
	}

	private static bool NearRiver(float z)
	{
		return Array.Exists(Crossings, (int c) => Mathf.Abs(z - (float)c) < 31f);
	}

	private void BuildBridge(Transform root, int z)
	{
		Shape(root, "River", new Vector3(RoadX(z), Grade(z) - 4.9f, z), new Vector3(270f, 0.06f, 30f), new Color(0.26f, 0.46f, 0.49f), solid: false);
		for (int i = -7; i <= 7; i++)
		{
			float num = z + i * 4;
			Vector3 vector = TrailPoint(num);
			GameObject gameObject = Shape(root, "Bridge span", vector - Vector3.up * 0.39f, new Vector3(8.4f, 0.78f, 4.16f), IronColor);
			gameObject.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(RoadX(num + 2f) - RoadX(num - 2f), 4f) * 57.29578f, 0f);
			for (int j = -1; j < 2; j += 2)
			{
				Shape(gameObject.transform, "Bridge guard", gameObject.transform.TransformPoint(new Vector3((float)j * 0.48f, 1.8f, 0f)), new Vector3(0.18f, 0.85f, 4.14f), WoodColor);
				if (i % 3 == 0)
				{
					Shape(root, "Bridge pier", vector + new Vector3((float)j * 3.1f, -4f, 0f), new Vector3(0.8f, 7.1f, 1.1f), IronColor);
				}
			}
		}
	}

	private void DressLandscape(Transform root, int index, float start)
	{
		System.Random random = new System.Random(9787 + index * 73);
		int num = Region(start + 90f);
		PineStandMesh pineStandMesh = (PineRegion(num) ? new PineStandMesh() : null);
		for (int i = 0; i < 7; i++)
		{
			int num2 = (index + 1) * 8 + i;
			float z = start + 12f + (float)i * 25f;
			if (!NearRiver(z) && !harvested.Contains(num2) && !Array.Exists(Settlements, (int s) => Mathf.Abs(z - (float)s) < 43f))
			{
				float x = RoadX(z) + (float)((i % 2 != 0) ? 1 : (-1)) * (13f + (float)random.NextDouble() * 11f);
				float height = 3.1f + (float)random.NextDouble() * 3.4f;
				PlantTree(root, num2, new Vector3(x, Ground(x, z), z), height, num);
			}
		}
		for (int num3 = 0; num3 < 31; num3++)
		{
			float z2 = start + 4f + (float)random.NextDouble() * 184f;
			int num4 = (((num3 & 1) != 0) ? 1 : (-1));
			float x2 = RoadX(z2) + (float)num4 * (38f + (float)random.NextDouble() * 65f);
			if (!NearRiver(z2))
			{
				float num5 = 2f + (float)random.NextDouble() * 5f;
				Vector3 vector = new Vector3(x2, Ground(x2, z2), z2);
				if (pineStandMesh != null)
				{
					pineStandMesh.AddTree(root.InverseTransformPoint(vector), num5, index * 31 + num3 + 1901, num == 5, distant: true);
				}
				else if (num == 2 && num3 % 3 != 0)
				{
					Shape(root, "Tree trunk", vector + Vector3.up * num5 * 0.38f, new Vector3(0.4f, num5 * 0.78f, 0.4f), WoodColor, solid: false);
					Shape(root, "Tree crown", vector + Vector3.up * num5 * 0.87f, new Vector3(num5 * 0.54f, num5 * 0.58f, num5 * 0.54f), new Color(0.23f, 0.35f, 0.24f), solid: false, PrimitiveType.Sphere);
				}
				else
				{
					Shape(root, "Weathered rock", vector + Vector3.up * num5 * 0.24f, new Vector3(num5 * 0.86f, num5 * 0.84f, num5 * 1.17f), GroundColors[num] * 0.78f, solid: false, PrimitiveType.Sphere).transform.rotation = Quaternion.Euler(0f, random.Next(360), random.Next(-35, 35));
				}
			}
		}
		if (pineStandMesh != null)
		{
			PlacePineMesh(root, pineStandMesh, num, "Layered distant pines");
		}
	}

	private void BuildBastion(Transform root, int z, bool destination)
	{
		Vector3 vector = TrailPoint(z);
		Color color = new Color(0.46f, 0.46f, 0.42f);
		for (int i = -1; i <= 1; i += 2)
		{
			Vector3 vector2 = vector + new Vector3(i * 13, 2.5f, 0f);
			Shape(root, "Bastion curtain wall", vector2, new Vector3(17f, 5f, 1.8f), color);
			Shape(root, "Bastion tower", vector + new Vector3((float)i * 5.7f, 3.9f, 0f), new Vector3(4.2f, 7.8f, 5.2f), color);
			Shape(root, "Tower cap", vector + new Vector3((float)i * 5.7f, 7.85f, 0f), new Vector3(5f, 0.5f, 6f), IronColor);
			for (int j = 0; j < 7; j++)
			{
				Shape(root, "Parapet", vector2 + new Vector3((float)(j - 3) * 2.3f, 2.75f, 0f), new Vector3(1.2f, 0.8f, 1.8f), color);
			}
			GameObject obj = new GameObject("Bastion beacon");
			obj.transform.SetParent(root, worldPositionStays: false);
			obj.transform.position = vector + new Vector3(i * 4, 5f, 1f);
			Light light = obj.AddComponent<Light>();
			light.color = (destination ? new Color(0.67f, 1f, 0.73f) : new Color(1f, 0.7f, 0.36f));
			light.range = 16f;
			light.intensity = 1.8f;
		}
		Shape(root, "Gate lintel", vector + Vector3.up * 5.95f, new Vector3(8f, 1.3f, 2f), IronColor);
		GameObject gameObject = Shape(root, "Gate identification", vector + new Vector3(0f, 5.9f, -1.12f), new Vector3(5.1f, 0.38f, 0.08f), destination ? new Color(0.3f, 0.72f, 0.4f) : new Color(0.75f, 0.53f, 0.23f), solid: false);
		if (!destination)
		{
			achievementStartGate = gameObject.transform;
		}
	}

	private Material Surface(string key, Color color)
	{
		if (!surfaceMaterials.TryGetValue(key, out var value))
		{
			Shader shader = ((GraphicsSettings.currentRenderPipeline == null) ? Shader.Find("Standard") : Shader.Find("Universal Render Pipeline/Lit"));
			surfaceMaterials.Add(key, value = new Material(shader)
			{
				color = color
			});
			if (key == "road" || key.StartsWith("ground", StringComparison.Ordinal))
			{
				ApplyTerrainFinish(value, key == "road");
			}
			if (value.HasProperty("_Glossiness"))
			{
				value.SetFloat("_Glossiness", 0.14f);
			}
			if (value.HasProperty("_Smoothness"))
			{
				value.SetFloat("_Smoothness", 0.14f);
			}
		}
		return value;
	}

	private GameObject Shape(Transform root, string name, Vector3 p, Vector3 size, Color color, bool solid = true, PrimitiveType primitive = PrimitiveType.Cube)
	{
		GameObject obj = GameObject.CreatePrimitive(primitive);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		gameObject.name = name;
		gameObject.transform.SetParent(root, worldPositionStays: true);
		gameObject.transform.position = p;
		Vector3 lossyScale = root.lossyScale;
		gameObject.transform.localScale = new Vector3(size.x / lossyScale.x, size.y / lossyScale.y, size.z / lossyScale.z);
		gameObject.GetComponent<Renderer>().sharedMaterial = Surface("shape:" + color, color);
		if (!solid)
		{
			gameObject.GetComponent<Collider>().enabled = false;
		}
		return gameObject;
	}

	private static bool PineRegion(int region)
	{
		if (region != 0)
		{
			return region == 5;
		}
		return true;
	}

	private void PlantTree(Transform chunk, int id, Vector3 position, float height, int region)
	{
		Transform transform = new GameObject("Harvestable tree").transform;
		transform.SetParent(chunk, worldPositionStays: false);
		transform.position = position;
		Shape(transform, "Tree trunk", position + Vector3.up * height * 0.42f, new Vector3(0.48f, height * 0.84f, 0.48f), WoodColor).transform.rotation = Quaternion.Euler(1f, 0f, 4f);
		if (PineRegion(region))
		{
			PineStandMesh pineStandMesh = new PineStandMesh();
			pineStandMesh.AddTree(Vector3.zero, height, id, region == 5, distant: false);
			PlacePineMesh(transform, pineStandMesh, region, "Pine whorls");
		}
		else
		{
			Color color = ((region == 3 || region == 4) ? new Color(0.36f, 0.39f, 0.23f) : new Color(0.22f, 0.37f, 0.27f));
			for (int i = 0; i < 3; i++)
			{
				Shape(transform, "Canopy", position + Vector3.up * height * (0.65f + (float)i * 0.14f), new Vector3(height * (0.62f - (float)i * 0.14f), height * 0.39f, height * (0.6f - (float)i * 0.12f)), color * (0.93f + 0.08f * (float)i), solid: false, PrimitiveType.Sphere);
			}
		}
		global::TravelerTree travelerTree = transform.gameObject.AddComponent<global::TravelerTree>();
		travelerTree.Id = id;
		travelerTree.Height = height;
	}

	private void PlacePineMesh(Transform parent, PineStandMesh stand, int region, string name)
	{
		if (stand.Vertices.Count != 0)
		{
			Mesh mesh = new Mesh
			{
				name = name
			};
			mesh.SetVertices(stand.Vertices);
			mesh.subMeshCount = stand.Faces.Length;
			for (int i = 0; i < stand.Faces.Length; i++)
			{
				mesh.SetTriangles(stand.Faces[i], i, calculateBounds: false);
			}
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			GameObject gameObject = new GameObject(name);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			FieldScene.Changed(meshRenderer);
			meshRenderer.sharedMaterials = new Material[3]
			{
				Surface("pine-bark", WoodColor),
				Surface("pine-shadow:" + region, (region == 5) ? new Color(0.15f, 0.31f, 0.24f) : new Color(0.19f, 0.35f, 0.22f)),
				Surface("pine-tips:" + region, (region == 5) ? new Color(0.25f, 0.47f, 0.34f) : new Color(0.33f, 0.53f, 0.3f))
			};
			gameObject.AddComponent<global::TravelerMeshes>().Meshes = new Mesh[1] { mesh };
		}
	}

	private global::TravelerTree AimedTree(Transform camera)
	{
		if (!Trace(camera.position, camera.forward, 4.15f, out var closest))
		{
			return null;
		}
		return closest.collider.GetComponentInParent<global::TravelerTree>();
	}

	private bool Chop(global::TravelerTree tree)
	{
		if (tree == null || harvested.Contains(tree.Id) || Time.time < axeUntil)
		{
			return false;
		}
		axeUntil = Time.time + 0.41f;
		if (axe == null)
		{
			BuildAxe();
		}
		tree.Hits++;
		EngineerDebris.Emit(tree.transform.position + Vector3.up * 1.05f, Player.transform.forward * 2f + Vector3.up, WoodColor, 4);
		if (tree.Hits < 3)
		{
			Announce("Рубка дерева · " + tree.Hits + "/3");
			return true;
		}
		harvested.Add(tree.Id);
		Achievements.Unlock("travel-tree");
		Wood = Mathf.Min(240, Wood + 18);
		Announce("+18 древесины");
		tree.transform.SetParent(base.transform, worldPositionStays: true);
		Rigidbody rigidbody = tree.gameObject.AddComponent<Rigidbody>();
		rigidbody.mass = 35f;
		Vector3 vector = tree.transform.position - Player.transform.position;
		vector.y = 0.12f;
		rigidbody.AddForceAtPosition(vector.normalized * 5.5f, tree.transform.position + Vector3.up * tree.Height * 0.8f, ForceMode.VelocityChange);
		UnityEngine.Object.Destroy(tree.gameObject, 8f);
		SaveRun();
		return true;
	}

	private void BuildAxe()
	{
		axe = new GameObject("Traveler axe").transform;
		axe.SetParent(playerCamera.transform, worldPositionStays: false);
		Shape(axe, "Hickory handle", axe.TransformPoint(0f, 0.03f, 0f), new Vector3(0.055f, 0.56f, 0.061f), WoodColor, solid: false);
		Shape(axe, "Forged axe head", axe.TransformPoint(0f, 0.29f, 0.053f), new Vector3(0.095f, 0.149f, 0.23f), IronColor, solid: false);
		Shape(axe, "Beveled edge", axe.TransformPoint(0f, 0.271f, 0.17f), new Vector3(0.049f, 0.166f, 0.025f), new Color(0.56f, 0.58f, 0.54f), solid: false);
		for (int i = 0; i < axe.childCount; i++)
		{
			axe.GetChild(i).localRotation = Quaternion.identity;
		}
	}

	private bool DrawAxe()
	{
		if (axe == null)
		{
			return false;
		}
		bool flag = Time.time < axeUntil;
		axe.gameObject.SetActive(flag);
		if (flag)
		{
			float num = Mathf.Sin(MathF.PI * (1f - (axeUntil - Time.time) / 0.41f));
			axe.localPosition = new Vector3(0.35f - num * 0.24f, -0.29f, 0.57f);
			axe.localRotation = Quaternion.Euler(-19f + num * 58f, -18f, 29f - num * 34f);
		}
		return flag;
	}

	private static void Check(bool ok, string text)
	{
		if (!ok)
		{
			throw new InvalidOperationException("Traveler: " + text);
		}
		Debug.Log("TRAVELER PASS: " + text);
	}

	internal IEnumerator ValidateModes(string folder)
	{
		yield return new WaitForSeconds(0.35f);
		Check(GameRoot.IsPlaying && Player != null && Player.transform.position.z < 1f, "starts on foot inside the departure bastion");
		Check(!Night && Wave == 0 && waveEnemies.Count == 0, "first day begins without enemies");
		Check(Sprint(requested: true) && Stamina < 1f, "running consumes real stamina");
		GiveWeapon(4);
		ScrollWeapon(-1f);
		Check(selected == 4, "wheel down skips locked weapons");
		ScrollWeapon(-120f);
		Check(selected == 0, "one wheel event wraps to the first owned weapon");
		ScrollWeapon(120f);
		Check(selected == 4, "wheel up reverses through owned weapons");
		ScrollWeapon(0f);
		Check(selected == 4, "no wheel input keeps the active gun");
		int terrainHits = 0;
		for (int z = 0; z <= 14491; z += 24)
		{
			Stream(z);
			if (z % 192 == 0)
			{
				PositionPlayer(TrailPoint(z) + Vector3.up * 1.06f);
				yield return null;
			}
			Check(Physics.Raycast(TrailPoint(z) + Vector3.up * 4f, Vector3.down, out var hitInfo, 7f) && hitInfo.normal.y > 0.6f, "walkable centerline at " + z + " m");
			terrainHits++;
		}
		Check(terrainHits == 604 && chunks.Count <= 6, "full 14,491 m corridor has bounded terrain streaming");
		File.WriteAllText(Path.Combine(folder, "route.txt"), terrainHits + " ground and bridge samples with colliders");
		int[] crossings = Crossings;
		for (int i = 0; i < crossings.Length; i++)
		{
			int num = crossings[i];
			Stream(num);
			PositionPlayer(TrailPoint(num - 27) + Vector3.up * 1.03f);
			CharacterController component = Player.GetComponent<CharacterController>();
			for (int j = 1; j <= 68; j++)
			{
				Vector3 motion = TrailPoint((float)(num - 27) + (float)j * 0.8f) - Player.transform.position;
				motion.y = -0.75f;
				component.Move(motion);
			}
			Check(Player.transform.position.z > (float)(num + 25) && Player.transform.position.y > TrailPoint(num).y - 1.7f, "actual first-person capsule crosses bridge " + num);
		}
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "bridge.png"));
		for (int z = 0; z < Settlements.Length; z++)
		{
			Stream(Settlements[z]);
			PositionPlayer(TrailPoint(Settlements[z]) + Vector3.up * 1.06f);
			yield return null;
			int cursor = z * 3;
			global::TravelerCrate travelerCrate = crates.Find((global::TravelerCrate item) => item != null && item.Id == cursor);
			Check(travelerCrate != null && travelerCrate.Weapon == ((z < Arsenal.Length) ? z : (-1)), "settlement " + (z + 1) + " has its correct crate");
			Transform parent = travelerCrate.transform.parent;
			float num2 = 0f - parent.Find("Back wall").localPosition.z;
			uint num3 = 0u;
			PositionPlayer(parent.TransformPoint(0f, 0.96f, num2 + 0.48f));
			CharacterController component2 = Player.GetComponent<CharacterController>();
			while (parent.InverseTransformPoint(Player.transform.position).z > -0.65f && num3++ < 48)
			{
				component2.Move(-parent.forward * 0.16f - Vector3.up * 0.09f);
			}
			Check(parent.InverseTransformPoint(Player.transform.position).z < 0.4f, "player walks through settlement " + (z + 1) + " doorway");
			Check(CollectNearest(Player.transform.position) && (z >= Arsenal.Length || owned[z]), "supplies acquired in settlement " + (z + 1));
			Check(!looted.Add(cursor), "same crate cannot award twice");
		}
		Check(Array.TrueForAll(owned, (bool value) => value), "all twelve weapons can be found in one journey");
		yield return ValidateSettlementLighting(folder);
		yield return ValidateBuildingCover();
		yield return ValidateSettlementDestruction(folder);
		int i2;
		for (i2 = 0; i2 < Arsenal.Length; i2++)
		{
			selected = i2;
			BuildGunModel();
			Check(heldGun.childCount >= 17, "detailed in-game geometry for " + Arsenal[i2].Name);
			Check(Array.Exists(heldGun.GetComponentsInChildren<Transform>(includeInactive: true), (Transform part) => part.name == ModelFeatures[i2]), "distinct silhouette part for " + Arsenal[i2].Name);
			if (i2 == 1 || i2 == 5 || i2 == 11)
			{
				yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "weapon-" + i2 + ".png"));
			}
		}
		yield return ValidateReloadAnimation(folder);
		float priorScale = UISettings.Scale;
		UISettings.Scale = 1.5f;
		SharedGameInput.ReviewConstructionHeld = true;
		yield return null;
		Rect rect = PromptBounds("1/2/3 · тип    ПКМ · поворот    ЛКМ · поставить");
		Check(rect.height >= hudPrompt.CalcHeight(new GUIContent("1/2/3 · тип    ПКМ · поворот    ЛКМ · поставить"), rect.width - 36f) + 20f, "expanded construction prompt fits every line at high UI scale");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "construction-prompt.png"));
		SharedGameInput.ReviewConstructionHeld = false;
		UISettings.Scale = priorScale;
		Check(MiniMapBounds().width > UI.H * 0.173f && HudPaper.a < 0.75f, "enlarged corner map and translucent HUD fit the gameplay layout");
		routeMapOpen = true;
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "traveler-route-map.png"));
		routeMapOpen = false;
		Stream(Settlements[0]);
		PositionPlayer(TrailPoint(Settlements[0] - 22) + Vector3.up * 1.04f);
		playerCamera.transform.LookAt(new Vector3(RoadX(Settlements[0]) - 14f, Grade(Settlements[0]) + 2f, Settlements[0] - 9));
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-timber.png"));
		Stream(Settlements[3]);
		PositionPlayer(TrailPoint(Settlements[3] - 21) + Vector3.up * 1.04f);
		playerCamera.transform.LookAt(new Vector3(RoadX(Settlements[3]) + 15f, Grade(Settlements[3]) + 2f, Settlements[3] - 6));
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-masonry.png"));
		int forest = Settlements[12];
		int num4 = forest - 22;
		Stream(num4);
		PositionPlayer(TrailPoint(num4) + Vector3.up * 1.04f);
		yield return null;
		Check(Region(forest) == 5 && Region(Settlements[15]) == 6, "extended route reaches both new regions");
		playerCamera.transform.LookAt(new Vector3(RoadX(forest) - 14f, Grade(forest) + 2f, forest - 9));
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-northern-forest.png"));
		Stream(11200f);
		PositionPlayer(TrailPoint(11200f) + Vector3.up * 1.04f);
		yield return null;
		global::TravelerTree travelerTree = Array.Find(UnityEngine.Object.FindObjectsByType<global::TravelerTree>(FindObjectsSortMode.None), (global::TravelerTree tree) => Mathf.Abs(tree.transform.position.z - 11200f) < 38f && tree.transform.Find("Pine whorls") != null);
		Check(travelerTree != null && travelerTree.GetComponentInChildren<Collider>() != null, "northern pine crown preserves its harvestable trunk");
		playerCamera.transform.LookAt(travelerTree.transform.position + Vector3.up * (travelerTree.Height * 0.56f));
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "northern-pines.png"));
		Stream(110f);
		PositionPlayer(TrailPoint(110f) + Vector3.up * 1.04f);
		yield return null;
		global::TravelerTree timber = Array.Find(UnityEngine.Object.FindObjectsByType<global::TravelerTree>(FindObjectsSortMode.None), (global::TravelerTree t) => t.transform.position.z > 35f);
		Check(timber != null, "route has harvestable trees near the road");
		Vector3 position = timber.transform.position;
		PositionPlayer(position + new Vector3(0f, 1.04f, -2f));
		playerCamera.transform.LookAt(position + Vector3.up * 1.4f);
		Physics.SyncTransforms();
		int treeId = timber.Id;
		Wood = 100;
		int beforeWood = Wood;
		for (int z = 0; z < 3; z++)
		{
			Check(Chop(AimedTree(playerCamera.transform)), "axe hits the visible trunk");
			yield return new WaitForSeconds(0.44f);
		}
		Check(Wood == beforeWood + 18 && harvested.Contains(treeId) && timber.GetComponent<Rigidbody>() != null, "three visible cuts fell the tree physically and award wood once");
		Check(!Chop(timber), "felled tree cannot duplicate wood");
		PositionPlayer(TrailPoint(110f) + Vector3.up * 1.04f);
		selected = 8;
		BuildGunModel();
		fireAfter = 0f;
		Zombie enemy = Zombie.Create(TrailPoint(122f) + Vector3.up);
		yield return null;
		playerCamera.transform.LookAt(enemy.transform.position + Vector3.up * 0.72f);
		Check(FireWeapon(playerCamera.transform, aiming: true), "sniper rifle fires and consumes a round");
		yield return null;
		Check(enemy == null, "a real hitscan kills an unarmored target at short range");
		Check(StartReload() && reloadAt > Time.time, "reload has a timed start");
		CompleteReload();
		Check(rounds[selected] == Arsenal[selected].Magazine, "reload returns rounds to the magazine");
		Vector3 foundation = TrailPoint(114f);
		int wood = Wood;
		Check(TryBuild(foundation, 0, 1) && Wood == wood - woodCosts[1], "wooden barricade consumes the correct material");
		yield return null;
		Buildable body = walls[walls.Count - 1].Body;
		Check(body.transform.Find("WallLongModel") != null, "timber barricade uses planks and posts");
		Vector3 vector = foundation + Vector3.up * 0.92f;
		VoxelWallDamage.Hit(body, vector, Vector3.forward, 52f);
		VoxelWallDamage component3 = body.GetComponent<VoxelWallDamage>();
		Check(component3 != null && component3.MissingCells().Length != 0, "bullet damage removes physical voxels");
		Physics.SyncTransforms();
		Check(!Physics.Raycast(vector - Vector3.forward * 0.9f, Vector3.forward, 1.8f), "the cut hole can be traced through");
		SaveRun();
		int holes = component3.MissingCells().Length;
		Check(HasSavedRun && ResumeRouting.TravelerLast, "independent traveler save becomes resumable");
		GameRoot.Instance.ExitToMenu();
		yield return null;
		GameRoot.Instance.ContinueFromMain();
		yield return new WaitForSeconds(0.35f);
		TravelerMode active = Active;
		Check(active != null && active.Wood == Wood && active.looted.Count == Settlements.Length, "continue restores inventory, travel and looted crates");
		Check(active.harvested.Contains(treeId), "harvested tree remains cut after resuming");
		Check(active.destroyedHouseParts.SetEquals(destroyedHouseParts) && active.bulletHoleCount == bulletHoleCount && active.SaveBulletHoles().Length != 0, "settlement damage and bullet holes survive save and reload");
		int valueOrDefault = (active.walls[active.walls.Count - 1].Body.GetComponent<VoxelWallDamage>()?.MissingCells()?.Length).GetValueOrDefault();
		Check(valueOrDefault == holes, $"voxel holes survive save and reload ({valueOrDefault}/{holes})");
		yield return active.ValidateNightAndVictory(folder, foundation);
	}

	private IEnumerator ValidateSettlementLighting(string folder)
	{
		double previous = Elapsed;
		int location = Settlements[0];
		Stream(location);
		PositionPlayer(TrailPoint(location) + Vector3.up * 1.04f);
		yield return null;
		Transform transform = chunks[location / 192].Find(SiteKinds[0] + " · " + SiteNames[0]);
		Check(transform != null, "timber settlement is loaded for the lighting comparison");
		Transform house = transform.Find("Storehouse");
		float front = 0f - house.Find("Back wall").localPosition.z;
		Vector3 p = house.TransformPoint(-3.8f, 0f, front + 6.1f);
		p.y = Ground(p.x, p.z) + 1.04f;
		PositionPlayer(p);
		Vector3 focus = house.TransformPoint(0.6f, 1.47f, front);
		announcementUntil = 0f;
		Elapsed = 150.0;
		yield return new WaitForSeconds(0.25f);
		Color dayAmbient = RenderSettings.ambientSkyColor;
		Color dayFog = RenderSettings.fogColor;
		playerCamera.transform.LookAt(focus);
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-lighting-day.png"));
		Elapsed = 284.0;
		yield return new WaitForSeconds(0.25f);
		Color fogColor = RenderSettings.fogColor;
		Check(Vector4.Distance((Vector4)dayFog, (Vector4)fogColor) > 0.08f, "late sunlight changes the settlement atmosphere");
		playerCamera.transform.LookAt(focus);
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-lighting-dusk.png"));
		Elapsed = 400.0;
		yield return new WaitForSeconds(0.25f);
		Check(Night && RenderSettings.ambientSkyColor.grayscale < dayAmbient.grayscale * 0.75f, "night reduces ambient light at the matching location");
		int num = 0;
		Light[] componentsInChildren = GetComponentsInChildren<Light>();
		foreach (Light light in componentsInChildren)
		{
			if (light.name == "Traveler settlement lamp" && light.type == LightType.Point && light.isActiveAndEnabled && light.intensity > 0.05f)
			{
				num++;
			}
		}
		Check(num > 0 && num <= 4, "night lighting activates only the four nearest lamp slots");
		Debug.Log($"TRAVELER LIGHTING active={num}; ambient day={dayAmbient.grayscale:F3}, night={RenderSettings.ambientSkyColor.grayscale:F3}");
		announcementUntil = 0f;
		playerCamera.transform.LookAt(focus);
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-lighting-night.png"));
		Vector3 p2 = house.TransformPoint(0f, 0.94f, front + 0.44f);
		PositionPlayer(p2);
		CharacterController component = Player.GetComponent<CharacterController>();
		for (int j = 0; j < 12; j++)
		{
			component.Move(-house.forward * 0.16f - Vector3.up * 0.09f);
		}
		Check(house.InverseTransformPoint(Player.transform.position).z < front - 0.3f, "the illuminated settlement door is walkable at night");
		playerCamera.transform.LookAt(house.TransformPoint(0.9f, 1.15f, (0f - front) * 0.5f));
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-lighting-interior.png"));
		Elapsed = previous;
		yield return null;
	}

	internal IEnumerator ValidateFullFirstNight(string folder)
	{
		Stream(106f);
		PositionPlayer(TrailPoint(106f) + Vector3.up * 1.04f);
		yield return null;
		Check(selected == 0 && rounds[0] == 6 && reserves[0] == 36 && Player.Health == Player.MaxHealth, "full night starts with an unmodified new player's revolver and supplies");
		Elapsed = 299.95;
		while (!Night)
		{
			yield return null;
		}
		float started = Time.realtimeSinceStartup;
		int shots = 0;
		int maxAlive = 0;
		Check(Wave == 1 && waveEnemies.Count == 4, "four slow walkers arrive at first dusk");
		while (Night && !Player.IsDead)
		{
			Zombie zombie = null;
			float num = 576f;
			Vector3 position = playerCamera.transform.position;
			maxAlive = Mathf.Max(maxAlive, waveEnemies.Count);
			foreach (Zombie waveEnemy in waveEnemies)
			{
				if (!(waveEnemy == null))
				{
					CheckFirstNightKind(waveEnemy);
					Vector3 vector = waveEnemy.transform.position + Vector3.up * 0.95f - position;
					if (!(vector.sqrMagnitude >= num) && Trace(position, vector.normalized, vector.magnitude + 0.2f, out var closest) && !(closest.collider.GetComponentInParent<Zombie>() != waveEnemy))
					{
						num = vector.sqrMagnitude;
						zombie = waveEnemy;
					}
				}
			}
			if (zombie != null)
			{
				playerCamera.transform.LookAt(zombie.transform.position + Vector3.up * 0.95f);
				if (FireWeapon(playerCamera.transform, aiming: true))
				{
					shots++;
				}
			}
			yield return null;
		}
		float duration = Time.realtimeSinceStartup - started;
		Check(!Player.IsDead && !Night && Wave == 1 && Elapsed >= 600.0, "survived the entire first night until dawn");
		Check(duration >= 292f && maxAlive <= 6 && shots > 0 && waveEnemies.Count == 0, "full five-minute night ran in real time, with shots and the first wave cap");
		SaveRun();
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "first-night-dawn.png"));
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), $"First night to dawn; real seconds {duration:F1}; HP {Player.Health:F1}/{Player.MaxHealth:F1}; fired {shots}; peak enemies {maxAlive}.");
	}

	private static void CheckFirstNightKind(Zombie enemy)
	{
		if (enemy.kind != Zombie.Kind.Normal)
		{
			throw new InvalidOperationException("Traveler: an advanced zombie spawned during the first night");
		}
	}

	private IEnumerator ValidateReloadAnimation(string folder)
	{
		selected = 0;
		BuildGunModel();
		rounds[0] = Arsenal[0].Magazine - 1;
		Check(StartReload(), "revolver starts its reload");
		yield return new WaitForSeconds(0.72f);
		Check(reloadAt > Time.time && reloadFeed.localPosition.x < -0.04f && Quaternion.Angle(heldGun.localRotation, Quaternion.identity) > 10f, "revolver cylinder swings out with its own reload pose");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "revolver-reload.png"));
		ScrollWeapon(-1f);
		Check(selected == 1 && reloadAt == 0f && rounds[0] == Arsenal[0].Magazine - 1, "weapon swap cancels the reload without granting ammunition");
		selected = 4;
		BuildGunModel();
		rounds[4] = Arsenal[4].Magazine - 1;
		Check(StartReload(), "assault rifle starts its reload");
		yield return new WaitForSeconds(Arsenal[4].Reload * 0.53f);
		Check(reloadAt > Time.time && reloadFeed.localPosition.y < -0.09f && !reloadFeed.gameObject.activeSelf, "rifle magazine drops away with a different reload animation");
		yield return new WaitForSeconds(Arsenal[4].Reload * 0.5f);
		Check(reloadAt == 0f && rounds[4] == Arsenal[4].Magazine && reloadFeed.gameObject.activeSelf && reloadFeed.localPosition.sqrMagnitude < 0.001f, "timed rifle reload restores ammunition and the resting pose");
	}

	private IEnumerator ValidateNightAndVictory(string folder, Vector3 foundation)
	{
		Buildable barricade = walls[0].Body;
		Vector3 vector = TrailPoint(118f);
		Check(TryBuild(vector, 0, 1), "fresh barricade for intact cover test");
		Buildable testWall = walls[walls.Count - 1].Body;
		PositionPlayer(vector + new Vector3(0f, 0.94f, -0.69f));
		Zombie attacker = Zombie.Create(vector + new Vector3(0f, 0.12f, 1.34f));
		attacker.MoveSpeed = 0f;
		float initial = testWall.Health;
		float hp = Player.Health;
		Physics.SyncTransforms();
		Check(!Zombie.ClearPathToPlayer(attacker.transform.position + Vector3.up * 0.95f, Player), "intact barricade lies between the zombie and player");
		yield return new WaitForSeconds(0.7f);
		Check(testWall == null || testWall.Health < initial, "a pursuing zombie attacks the player's wooden wall");
		Check(Player.Health == hp, $"wooden cover prevents melee damage to a nearby player (HP {Player.Health}/{hp})");
		if (attacker != null)
		{
			UnityEngine.Object.Destroy(attacker.gameObject);
		}
		int num = grenades;
		float beforeBlast = ((barricade != null) ? barricade.Health : 0f);
		PositionPlayer(TrailPoint(110f) + Vector3.up * 1.04f);
		playerCamera.transform.LookAt(foundation + new Vector3(0f, -1.2f, 0f));
		Check(ThrowGrenade(playerCamera.transform) && grenades == num - 1, "grenade thrown from inventory");
		Check(UnityEngine.Object.FindFirstObjectByType<PlayerGrenade>() != null, "grenade exists as a timed rigidbody");
		yield return new WaitForSeconds(2.8f);
		Check(UnityEngine.Object.FindFirstObjectByType<PlayerGrenade>() == null, "grenade fuse actually detonates");
		Check(barricade == null || barricade.Health < beforeBlast, "the grenade blast damages or collapses the actual wooden wall");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "barricade.png"));
		Elapsed = 299.92;
		yield return new WaitForSeconds(0.2f);
		Check(Night && Wave == 1 && waveEnemies.Count == 4, "the first night starts with four zombies");
		Check(waveEnemies.TrueForAll((Zombie z) => z != null && z.kind == Zombie.Kind.Normal && z.MoveSpeed < 4f), "all first-night zombies are slower walkers");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "night.png"));
		Elapsed = 599.93;
		yield return new WaitForSeconds(0.25f);
		Check(!Night && Wave == 1 && waveEnemies.Count == 0, "five-minute night ends and enemies despawn at dawn");
		Elapsed = 899.93;
		yield return new WaitForSeconds(0.25f);
		Check(Night && Wave == 2 && waveEnemies.Count == 6, "the second night starts with six zombies");
		Check(waveEnemies.FindAll((Zombie z) => z != null && z.kind == Zombie.Kind.Pistol).Count == 1 && !waveEnemies.Exists((Zombie z) => z != null && z.kind == Zombie.Kind.Grenadier), "a single pistol zombie joins the second pack, without grenadiers");
		Stream(10294f);
		PositionPlayer(TrailPoint(10294f) + Vector3.up * 1.06f);
		yield return null;
		Check(!Won, "crossing the old finish opens access to the extended route");
		Stream(14488f);
		PositionPlayer(TrailPoint(14488f) + Vector3.up * 1.06f);
		yield return null;
		Check(!Won, "final bastion does not complete before the destination");
		SharedGameInput.ReviewAxes = new Vector2(0f, 1f);
		yield return new WaitForSeconds(0.7f);
		SharedGameInput.ReviewAxes = Vector2.zero;
		Check(Won, "walking through the physical final gate completes the 14,491 m journey");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "destination.png"));
		File.WriteAllText(Path.Combine(folder, "PASSED.txt"), "Route; real bridges; 12 weapons; melee, pistol and grenade cover; first two night waves; independent save; destination.");
	}

	private IEnumerator ValidateBuildingCover()
	{
		Stream(Settlements[0]);
		PositionPlayer(TrailPoint(Settlements[0]) + Vector3.up * 1.04f);
		yield return null;
		Transform house = chunks[Settlements[0] / 192].Find(SiteKinds[0] + " · " + SiteNames[0] + "/Storehouse");
		Check(house != null, "settlement cover fixture is loaded");
		float back = house.Find("Back wall").localPosition.z;
		PositionPlayer(house.TransformPoint(0f, 0.94f, back + 0.65f));
		float hp = Player.Health;
		Zombie shooter = Zombie.Create(house.TransformPoint(0f, 0.12f, back - 2f), Zombie.Kind.Pistol, 2);
		shooter.MoveSpeed = 0f;
		Check(!Zombie.ClearPathToPlayer(shooter.transform.position + Vector3.up * 1.4f, Player), "settlement wall blocks the pistol ray");
		yield return new WaitForSeconds(2.8f);
		Check(Player.Health == hp, $"settlement wall protects against enemy shots (HP {Player.Health}/{hp})");
		PositionPlayer(house.TransformPoint(2f, 0.95f, back - 3.5f));
		Check(Zombie.ClearPathToPlayer(shooter.transform.position + Vector3.up * 1.4f, Player), "pistol has a clear path outside the house");
		yield return new WaitForSeconds(0.65f);
		Check(Mathf.Approximately(Player.Health, hp - 4f), "second-night pistol deals reduced damage in the open");
		UnityEngine.Object.Destroy(shooter.gameObject);
		Player.Heal(4f);
		PositionPlayer(house.TransformPoint(0f, 0.94f, back + 0.65f));
		Grenade.Launch(house.TransformPoint(0f, 1.1f, back - 0.4f), Player.transform.position, collidesWithCover: true);
		yield return new WaitForSeconds(1.5f);
		Check(Grenade.All.Count == 0 && Player.Health == hp, $"settlement wall protects against the blast that damages it (HP {Player.Health}/{hp})");
	}

	private IEnumerator ValidateSettlementDestruction(string folder)
	{
		int num = Settlements[0];
		Transform district = chunks[num / 192].Find(SiteKinds[0] + " · " + SiteNames[0]);
		Transform house = district.Find("Occupied house");
		Transform wall = house.Find("Back wall");
		global::TravelerBulletPanel bulletPanel = wall.GetComponent<global::TravelerBulletPanel>();
		float back = wall.localPosition.z;
		Vector3 p = house.TransformPoint(0f, 0f, back - 2.55f);
		p.y = Ground(p.x, p.z) + 1.04f;
		PositionPlayer(p);
		yield return null;
		selected = 0;
		BuildGunModel();
		fireAfter = 0f;
		playerCamera.transform.LookAt(wall.TransformPoint(new Vector3(0f, 0.02f, -0.5f)));
		Check(FireWeapon(playerCamera.transform, aiming: true), "fired the revolver into a settlement wall");
		Check(houseBulletHoles.TryGetValue(bulletPanel.Key, out var value) && value.Count == 1, "the actual weapon impact removed one wall cell");
		int cell = -1;
		foreach (int item in houseBulletHoles[bulletPanel.Key])
		{
			cell = item;
		}
		Vector3 vector = bulletPanel.CellCenter(cell);
		Vector3 vector2 = vector - house.forward * 0.6f;
		Physics.SyncTransforms();
		Check(!Physics.Raycast(vector2, house.forward, 1.2f, -5, QueryTriggerInteraction.Ignore), "a projectile can pass through the physical bullet hole");
		Check(Physics.Raycast(vector2 + house.right * 0.65f, house.forward, out var hitInfo, 1.2f, -5, QueryTriggerInteraction.Ignore) && hitInfo.collider.transform == wall, "neighboring wall still stops projectiles");
		playerCamera.transform.LookAt(vector);
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-bullet-hole.png"));
		house = district.Find("Workshop");
		wall = house.Find("Back wall");
		back = wall.localPosition.z;
		Vector3 impact = house.TransformPoint(0f, 0.36f, back - 0.65f);
		Vector3 retreat = house.TransformPoint(3f, 0f, back - 6.2f);
		retreat.y = Ground(retreat.x, retreat.z) + 1.04f;
		PositionPlayer(retreat);
		int priorDamage = destroyedHouseParts.Count;
		PlayerGrenade.Throw(impact, house.forward);
		PlayerGrenade grenade = UnityEngine.Object.FindFirstObjectByType<PlayerGrenade>();
		Check(grenade != null, "live player grenade placed outside the workshop");
		grenade.GetComponent<Rigidbody>().isKinematic = true;
		yield return new WaitForSeconds(2.7f);
		Check(grenade == null && !wall.gameObject.activeSelf && destroyedHouseParts.Count > priorDamage, "player grenade fuse blew a persistent breach in the workshop wall");
		SmokeFx smokeFx = UnityEngine.Object.FindFirstObjectByType<SmokeFx>();
		Check(smokeFx != null && smokeFx.GetComponent<MeshFilter>().sharedMesh.vertexCount == 17, "the explosion renders rounded smoke");
		Check(house.GetComponentInChildren<global::TravelerCrate>() != null, "the supplies inside the breached house remain available");
		Vector3 p2 = house.TransformPoint(0f, 0.94f, back - 0.6f);
		PositionPlayer(p2);
		CharacterController component = Player.GetComponent<CharacterController>();
		for (int i = 0; i < 12; i++)
		{
			component.Move(house.forward * 0.19f - Vector3.up * 0.08f);
		}
		Check(house.InverseTransformPoint(Player.transform.position).z > back + 0.35f, "player physically walks through the grenade breach");
		PositionPlayer(retreat);
		playerCamera.transform.LookAt(impact + Vector3.up * 1.1f);
		yield return new WaitForSeconds(1.1f);
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "settlement-grenade-breach.png"));
	}

	private static float SettlementHouseZ(float center, int style, int house)
	{
		return center + (float)((house - 1) * ((style == 2) ? 23 : 19)) + (float)((house == 2) ? 3 : 0);
	}

	private void BuildSettlement(Transform root, int id)
	{
		int num = Settlements[id];
		int num2 = id % SiteKinds.Length;
		int num3 = ((id % 2 != 0) ? 1 : (-1));
		Transform transform = new GameObject(SiteKinds[num2] + " · " + SiteNames[id]).transform;
		transform.SetParent(root, worldPositionStays: false);
		bool flag = num2 == 1 || num2 == 3;
		for (int i = 0; i < 3; i++)
		{
			float z = SettlementHouseZ(num, num2, i);
			int num4 = ((flag && i == 1) ? (-num3) : num3);
			float num5 = ((num2 == 3) ? (17f + (float)i * 2.8f) : ((i == 1) ? 24f : (14f + (float)i * 1.5f)));
			float x = RoadX(z) + (float)num4 * num5;
			Vector3 position = new Vector3(x, Ground(x, z) + 0.16f, z);
			Transform transform2 = new GameObject(i switch
			{
				1 => "Occupied house", 
				0 => "Storehouse", 
				_ => "Workshop", 
			}).transform;
			transform2.SetParent(transform, worldPositionStays: false);
			transform2.SetPositionAndRotation(position, Quaternion.Euler(0f, (num4 > 0) ? (-90) : 90, 0f));
			BuildHouse(transform2, num2, i, id * 3 + i, (i == 0 && id < Arsenal.Length) ? id : (-1));
			BuildApproach(transform, transform2, z);
		}
		Vector3 position2 = TrailPoint(num - 22) + new Vector3((float)num3 * 5.4f, 0f, 0f);
		position2.y = Ground(position2.x, position2.z);
		Transform transform3 = new GameObject("Settlement name").transform;
		transform3.SetParent(transform, worldPositionStays: false);
		transform3.position = position2;
		for (int j = -1; j <= 1; j += 2)
		{
			Part(transform3, "Sign post", new Vector3((float)j * 1.25f, 0.94f, 0f), new Vector3(0.15f, 1.88f, 0.17f), WoodColor, "grain");
		}
		Part(transform3, "Weathered sign", new Vector3(0f, 1.76f, 0f), new Vector3(3f, 0.6f, 0.12f), IronColor, "metal");
		global::TravelerSettlementSign travelerSettlementSign = transform3.gameObject.AddComponent<global::TravelerSettlementSign>();
		for (int k = -1; k <= 1; k += 2)
		{
			GameObject obj = new GameObject("Name lettering");
			obj.transform.SetParent(transform3, worldPositionStays: false);
			obj.transform.localPosition = new Vector3(0f, 1.76f, (float)k * 0.075f);
			obj.transform.localRotation = Quaternion.Euler(0f, (k > 0) ? 180 : 0, 0f);
			TextMesh textMesh = obj.AddComponent<TextMesh>();
			textMesh.text = SiteNames[id];
			textMesh.anchor = TextAnchor.MiddleCenter;
			textMesh.characterSize = 0.074f;
			textMesh.fontSize = 37;
			textMesh.color = new Color(0.94f, 0.83f, 0.62f);
			textMesh.font = Resources.Load<Font>("gamefont");
			MeshRenderer component = obj.GetComponent<MeshRenderer>();
			component.enabled = false;
			if (k < 0)
			{
				travelerSettlementSign.Front = component;
			}
			else
			{
				travelerSettlementSign.Back = component;
			}
			if (!(textMesh.font != null))
			{
				continue;
			}
			Shader shader = Shader.Find("Unlit/Transparent");
			if (shader != null && shader.isSupported)
			{
				if (!surfaceMaterials.TryGetValue("world sign lettering", out var value))
				{
					value = new Material(shader)
					{
						mainTexture = textMesh.font.material.mainTexture
					};
					surfaceMaterials.Add("world sign lettering", value);
				}
				component.sharedMaterial = value;
			}
			else
			{
				component.sharedMaterial = textMesh.font.material;
			}
		}
		Vector3 position3 = TrailPoint(num + 9) + new Vector3(num3 * 6, 0f, 0f);
		position3.y = Ground(position3.x, position3.z);
		Transform transform4 = new GameObject((num2 == 2) ? "Roadside fuel canopy" : "Settlement well").transform;
		transform4.SetParent(transform, worldPositionStays: false);
		transform4.position = position3;
		if (num2 == 2)
		{
			for (int l = -1; l <= 1; l += 2)
			{
				Part(transform4, "Canopy post", new Vector3((float)l * 1.8f, 1.55f, 0f), new Vector3(0.17f, 3.1f, 0.2f), IronColor, "metal");
			}
			Part(transform4, "Canopy", new Vector3(0f, 3.12f, 0f), new Vector3(4.4f, 0.17f, 2.8f), Roofs[num2], "metal");
			Part(transform4, "Roadside pump", new Vector3(0f, 0.66f, 0f), new Vector3(0.49f, 1.32f, 0.42f), Facades[num2], "metal");
		}
		else
		{
			for (int m = 0; m < 10; m++)
			{
				float num6 = (float)m * MathF.PI * 0.2f;
				Vector3 local = new Vector3(Mathf.Sin(num6) * 0.63f, 0.26f, Mathf.Cos(num6) * 0.63f);
				Part(transform4, "Well masonry", local, new Vector3(0.43f, 0.52f, 0.28f), Facades[3], "stone", Quaternion.Euler(0f, num6 * 57.29578f, 0f));
			}
		}
		DressFixture(transform4, num2);
	}

	private void BuildHouse(Transform house, int style, int kind, int key, int weapon)
	{
		float num = kind switch
		{
			1 => 8.9f, 
			0 => 7.6f, 
			_ => 6.7f, 
		};
		float num2 = ((style == 2) ? 8.3f : 6.7f);
		float num3 = ((kind == 2) ? 2.75f : 3.28f);
		float num4 = num * 0.5f;
		RegisterAchievementHouse(house, key, num, num2, num3);
		Color color = Facades[style] * (1f - (float)kind * 0.042f);
		Color color2 = Roofs[style];
		string finish = style switch
		{
			3 => "stone", 
			0 => "boards", 
			_ => "plaster", 
		};
		Part(house, "Foundation and walkable floor", new Vector3(0f, -0.23f, 0f), new Vector3(num, 0.46f, num2), Facades[3], "stone");
		Part(house, "Back wall", new Vector3(0f, num3 * 0.5f, (0f - num2) * 0.5f), new Vector3(num, num3, 0.26f), color, finish);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(house, "Side wall", new Vector3((float)i * (num4 - 0.11f), num3 * 0.5f, 0f), new Vector3(0.24f, num3, num2), color, finish);
			Part(house, "Corner frame", new Vector3((float)i * (num4 - 0.12f), num3 * 0.5f, num2 * 0.5f + 0.09f), new Vector3(0.23f, num3, 0.21f), (style == 3) ? (color * 0.69f) : WoodColor, (style == 3) ? "stone" : "grain", default(Quaternion), solid: false);
			float num5 = 0.83f;
			float num6 = (num4 - num5) * 0.5f;
			float x = (float)i * (num5 + num6);
			Part(house, "Front window sill wall", new Vector3(x, 0.52f, num2 * 0.5f), new Vector3(num6 * 2f, 1.04f, 0.26f), color, finish);
			Part(house, "Front wall over window", new Vector3(x, (num3 + 2.05f) * 0.5f, num2 * 0.5f), new Vector3(num6 * 2f, num3 - 2.05f, 0.26f), color, finish);
			Part(house, "Window jamb wall", new Vector3((float)i * (num5 + 0.21f), 1.54f, num2 * 0.5f), new Vector3(0.42f, 1f, 0.26f), color, finish);
			Part(house, "Window jamb wall", new Vector3((float)i * (num4 - 0.23f), 1.54f, num2 * 0.5f), new Vector3(0.46f, 1f, 0.26f), color, finish);
			Window(house, new Vector3(x, 1.54f, num2 * 0.5f + 0.045f), Mathf.Min(1.6f, num6 * 2f - 0.84f));
		}
		Part(house, "Doorway lintel", new Vector3(0f, (num3 + 2.3f) * 0.5f, num2 * 0.5f), new Vector3(1.66f, num3 - 2.3f, 0.27f), color, finish);
		for (int j = -1; j <= 1; j += 2)
		{
			Part(house, "Open door frame", new Vector3(0.86f * (float)j, 1.17f, num2 * 0.5f + 0.1f), new Vector3(0.17f, 2.34f, 0.19f), WoodColor, "grain", default(Quaternion), solid: false);
		}
		if (style == 2 || style == 3)
		{
			Part(house, "Terrace roof", new Vector3(0f, num3 + 0.1f, 0f), new Vector3(num + 0.3f, 0.22f, num2 + 0.4f), color2, "metal");
			for (int k = -1; k <= 1; k += 2)
			{
				Part(house, "Roof parapet", new Vector3(0f, num3 + 0.36f, (float)k * (num2 * 0.5f - 0.03f)), new Vector3(num, 0.37f, 0.19f), color * 0.84f, finish, default(Quaternion), solid: false);
			}
		}
		else
		{
			float num7 = ((style == 0) ? 31 : 19);
			float num8 = (num4 + 0.22f) * Mathf.Tan(num7 * (MathF.PI / 180f));
			for (int l = -1; l <= 1; l += 2)
			{
				Part(house, "Sloped roof", new Vector3((float)l * (num4 + 0.22f) * 0.5f, num3 + num8 * 0.5f, 0f), new Vector3((num4 + 0.3f) / Mathf.Cos(num7 * (MathF.PI / 180f)), 0.17f, num2 + 0.7f), color2, "tile", Quaternion.Euler(0f, 0f, (float)(-l) * num7));
			}
			for (int m = -1; m <= 1; m += 2)
			{
				Gable(house, (float)m * (num2 * 0.5f - 0.02f), num3, num4, num8, color, finish);
			}
			Part(house, "Roof ridge", new Vector3(0f, num3 + num8 + 0.07f, 0f), new Vector3(0.16f, 0.15f, num2 + 0.78f), color2 * 0.75f, "metal", default(Quaternion), solid: false);
			if (kind == 1)
			{
				Part(house, "Chimney", new Vector3(num4 * 0.62f, num3 + num8 * 0.58f, (0f - num2) * 0.26f), new Vector3(0.51f, 1.4f, 0.48f), Facades[3], "stone", default(Quaternion), solid: false);
			}
		}
		DressFront(house, style, kind, num4, num2, num3, color2);
		Interior(house, kind, num2);
		RegisterHouseStructure(house, key);
		if (!looted.Contains(key))
		{
			AddCrate(house, key, house.TransformPoint(0f, 0.48f, -0.8f), weapon);
		}
	}

	private void DressFront(Transform house, int style, int kind, float half, float depth, float wall, Color roof)
	{
		float num = depth * 0.5f;
		Color color = style switch
		{
			2 => new Color(0.31f, 0.37f, 0.39f), 
			1 => new Color(0.34f, 0.41f, 0.29f), 
			0 => new Color(0.43f, 0.33f, 0.23f), 
			_ => new Color(0.64f, 0.57f, 0.49f), 
		};
		string finish = ((style < 2) ? "grain" : ((style == 2) ? "metal" : "stone"));
		Part(house, "Entrance rain hood", new Vector3(0f, 2.55f, num + 0.58f), new Vector3(2.46f, 0.13f, 1.14f), roof, (style < 2) ? "tile" : "metal", Quaternion.Euler(8f, 0f, 0f), solid: false);
		Part(house, "Entrance hood fascia", new Vector3(0f, 2.44f, num + 1.12f), new Vector3(2.5f, 0.19f, 0.1f), color, finish, default(Quaternion), solid: false);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(house, "Hood support brace", new Vector3((float)i * 1.1f, 2.47f, num + 0.38f), new Vector3(0.115f, 0.11f, 0.72f), color, finish, default(Quaternion), solid: false);
			float x = (float)i * (half + 0.83f) * 0.5f;
			Part(house, "Window drip ledge", new Vector3(x, 1.02f, num + 0.21f), new Vector3((half - 0.83f) * 0.65f, 0.1f, 0.38f), color, finish, default(Quaternion), solid: false);
			if (style < 2)
			{
				Part(house, "Hinged storm shutter", new Vector3((float)i * (half - 0.46f), 1.52f, num + 0.19f), new Vector3(0.58f, 1.02f, 0.12f), color, "boards", default(Quaternion), solid: false);
			}
			else
			{
				Part(house, "Masonry lintel", new Vector3(x, 2.08f, num + 0.15f), new Vector3((half - 0.83f) * 0.77f, 0.15f, 0.21f), color, "stone", default(Quaternion), solid: false);
			}
			Part(house, "Foundation skirting", new Vector3((float)i * (half - 0.12f), 0.095f, 0f), new Vector3(0.28f, 0.26f, depth), Facades[3], "stone", default(Quaternion), solid: false);
		}
		Part(house, "Porch lantern housing", new Vector3(0f, 2.48f, num + 0.37f), new Vector3(0.205f, 0.2f, 0.16f), IronColor, "metal", default(Quaternion), solid: false);
		GameObject gameObject = Part(house, "Porch lantern diffuser", new Vector3(0f, 2.44f, num + 0.461f), new Vector3(0.14f, 0.105f, 0.023f), new Color(0.88f, 0.67f, 0.35f), "glass", default(Quaternion), solid: false);
		RegisterSettlementLamp(gameObject.transform, porch: true);
		float x2 = half - 0.69f;
		float num2 = num + 0.69f;
		Vector3 position = house.TransformPoint(x2, 0f, num2);
		position.y = Ground(position.x, position.z);
		float y = house.InverseTransformPoint(position).y;
		if (style < 2)
		{
			Part(house, "Seed box by the porch", new Vector3(x2, y + 0.17f, num2), new Vector3(1.04f, 0.34f, 0.56f), color, "boards", default(Quaternion), solid: false);
			Part(house, "Dark soil in seed box", new Vector3(x2, y + 0.349f, num2), new Vector3(0.92f, 0.022f, 0.43f), new Color(0.27f, 0.23f, 0.16f), "plaster", default(Quaternion), solid: false);
		}
		else
		{
			Part(house, "Workshop supply case", new Vector3(x2, y + 0.24f, num2), new Vector3(0.9f, 0.48f, 0.58f), color, "metal", default(Quaternion), solid: false);
			Part(house, "Workshop supply case band", new Vector3(x2, y + 0.29f, num2 + 0.299f), new Vector3(0.86f, 0.073f, 0.019f), IronColor, "metal", default(Quaternion), solid: false);
		}
		if (kind == 2 && (style == 2 || style == 3))
		{
			Part(house, "Workshop roof exhaust", new Vector3(half * 0.49f, wall + 0.43f, (0f - depth) * 0.26f), new Vector3(0.39f, 0.62f, 0.39f), IronColor, "metal", default(Quaternion), solid: false);
			Part(house, "Workshop exhaust cap", new Vector3(half * 0.49f, wall + 0.77f, (0f - depth) * 0.26f), new Vector3(0.53f, 0.11f, 0.53f), color, "metal", default(Quaternion), solid: false);
		}
	}

	private void DressFixture(Transform fixture, int style)
	{
		if (style == 2)
		{
			for (int i = -1; i <= 1; i += 2)
			{
				Part(fixture, "Canopy lower flange", new Vector3(0f, 3.04f, (float)i * 1.31f), new Vector3(4.44f, 0.27f, 0.13f), IronColor, "metal", default(Quaternion), solid: false);
			}
			Part(fixture, "Pump face plate", new Vector3(0f, 0.97f, -0.223f), new Vector3(0.36f, 0.3f, 0.033f), Facades[1], "plaster", default(Quaternion), solid: false);
			return;
		}
		for (int j = -1; j <= 1; j += 2)
		{
			Part(fixture, "Well frame upright", new Vector3((float)j * 0.72f, 1.06f, 0f), new Vector3(0.13f, 2.12f, 0.14f), WoodColor, "grain", default(Quaternion), solid: false);
		}
		Part(fixture, "Well crank axle", new Vector3(0f, 1.25f, 0f), new Vector3(1.6f, 0.09f, 0.09f), IronColor, "metal", default(Quaternion), solid: false);
		Part(fixture, "Well roof", new Vector3(0f, 2.08f, 0f), new Vector3(1.92f, 0.19f, 1.46f), Roofs[style], "tile", Quaternion.Euler(9f, 0f, 0f), solid: false);
	}

	private void Window(Transform house, Vector3 p, float width)
	{
		Color color = new Color(0.4f, 0.34f, 0.27f);
		Part(house, "Dusty window glass", p, new Vector3(width, 1f, 0.11f), new Color(0.38f, 0.53f, 0.56f), "glass");
		for (int i = -1; i <= 1; i += 2)
		{
			Part(house, "Window frame", p + new Vector3(width * 0.5f * (float)i, 0f, 0.08f), new Vector3(0.08f, 1.1f, 0.18f), color, "grain", default(Quaternion), solid: false);
			Part(house, "Window frame", p + new Vector3(0f, 0.5f * (float)i, 0.08f), new Vector3(width + 0.08f, 0.09f, 0.18f), color, "grain", default(Quaternion), solid: false);
		}
		Part(house, "Window mullion", p + new Vector3(0f, 0f, 0.085f), new Vector3(0.049f, 1f, 0.16f), color, "grain", default(Quaternion), solid: false);
	}

	private void Gable(Transform house, float z, float height, float half, float rise, Color color, string finish)
	{
		GameObject gameObject = new GameObject("Roof gable");
		gameObject.transform.SetParent(house, worldPositionStays: false);
		Mesh mesh = new Mesh();
		mesh.name = "Roof gable";
		mesh.vertices = new Vector3[3]
		{
			new Vector3(0f - half, height, z),
			new Vector3(half, height, z),
			new Vector3(0f, height + rise, z)
		};
		mesh.uv = new Vector2[3]
		{
			Vector2.zero,
			Vector2.right,
			new Vector2(0.5f, 1f)
		};
		mesh.triangles = new int[6] { 0, 1, 2, 2, 1, 0 };
		Mesh mesh2 = mesh;
		mesh2.normals = new Vector3[3]
		{
			Vector3.forward,
			Vector3.forward,
			Vector3.forward
		};
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh2;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = ArchitecturalMaterial(finish, color);
		mesh = new Mesh();
		mesh.name = "Solid roof gable";
		mesh.vertices = new Vector3[6]
		{
			new Vector3(0f - half, height - 0.05f, z - 0.12f),
			new Vector3(half, height - 0.05f, z - 0.12f),
			new Vector3(0f, height + rise, z - 0.12f),
			new Vector3(0f - half, height - 0.05f, z + 0.12f),
			new Vector3(half, height - 0.05f, z + 0.12f),
			new Vector3(0f, height + rise, z + 0.12f)
		};
		mesh.triangles = new int[24]
		{
			0, 2, 1, 3, 4, 5, 0, 1, 4, 0,
			4, 3, 1, 2, 5, 1, 5, 4, 2, 0,
			3, 2, 3, 5
		};
		Mesh mesh3 = mesh;
		MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
		meshCollider.convex = true;
		meshCollider.sharedMesh = mesh3;
		gameObject.AddComponent<global::TravelerMeshes>().Meshes = new Mesh[2] { mesh2, mesh3 };
	}

	private void Interior(Transform house, int kind, float depth)
	{
		for (int i = 0; i < 3; i++)
		{
			float x = ((kind == 2) ? (-2.1f) : 2.18f);
			float num = (0f - depth) * 0.29f + (float)i * 0.78f;
			Part(house, (kind == 1) ? "Cabinet" : "Storage rack", new Vector3(x, 0.39f, num), new Vector3(0.65f, 0.77f, 0.53f), WoodColor, "grain");
			Part(house, "Metal strap", new Vector3(x, 0.63f, num + 0.28f), new Vector3(0.49f, 0.065f, 0.023f), IronColor, "metal", default(Quaternion), solid: false);
		}
		GameObject gameObject = Part(house, "Shaded interior lamp", new Vector3(0f, 2.33f, -1.75f), new Vector3(0.29f, 0.15f, 0.29f), Roofs[0], "metal", default(Quaternion), solid: false);
		GameObject gameObject2 = new GameObject("Interior light");
		gameObject2.transform.SetParent(house, worldPositionStays: false);
		gameObject2.transform.localPosition = gameObject.transform.localPosition - Vector3.up * 0.13f;
		RegisterSettlementLamp(gameObject2.transform, porch: false);
	}

	private void BuildApproach(Transform host, Transform house, float z)
	{
		float num = house.Find("Back wall").localPosition.z * -2f;
		Vector3 vector = house.TransformPoint(0f, 0f, num * 0.5f + 0.24f);
		Vector3 vector2 = TrailPoint(z) - vector;
		vector2.y = 0f;
		vector2.Normalize();
		float y = vector.y;
		for (int i = 0; i < 6; i++)
		{
			Vector3 p = vector + vector2 * (0.33f + (float)i * 0.61f);
			float num2 = Ground(p.x, p.z);
			p.y = Mathf.Max(num2 + 0.018f, Mathf.Lerp(y, num2, (float)i / 5f)) - 0.11f;
			GameObject obj = Shape(host, "Entrance path", p, new Vector3(2.4f, 0.22f, 0.67f), Facades[3]);
			obj.transform.rotation = Quaternion.LookRotation(vector2);
			obj.GetComponent<Renderer>().sharedMaterial = ArchitecturalMaterial("stone", Facades[3]);
		}
	}

	private GameObject Part(Transform parent, string name, Vector3 local, Vector3 size, Color color, string finish, Quaternion rotation = default(Quaternion), bool solid = true)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		gameObject.name = name;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = local;
		gameObject.transform.localScale = size;
		gameObject.transform.localRotation = ((rotation == default(Quaternion)) ? Quaternion.identity : rotation);
		gameObject.GetComponent<Renderer>().sharedMaterial = ArchitecturalMaterial(finish, color);
		if (!solid)
		{
			gameObject.GetComponent<Collider>().enabled = false;
		}
		return gameObject;
	}

	private Material ArchitecturalMaterial(string finish, Color tint)
	{
		if (!buildingTextures.TryGetValue(finish, out var value))
		{
			Color32[] array = new Color32[16384];
			for (int i = 0; i < 128; i++)
			{
				for (int j = 0; j < 128; j++)
				{
					float num = Mathf.PerlinNoise((float)j * 0.16f, (float)i * 0.19f);
					byte b = (byte)Mathf.Clamp((finish switch
					{
						"metal" => (Mathf.Repeat((float)j / 10f, 1f) < 0.16f) ? 0.52f : 0.84f, 
						"stone" => (i % 29 < 2 || (j + i / 29 % 2 * 17) % 34 < 2) ? 0.49f : 0.83f, 
						"tile" => (i % 19 < 2 || (j + i / 19 % 2 * 8) % 18 < 2) ? 0.45f : 0.86f, 
						"grain" => Mathf.PerlinNoise((float)j * 0.095f, (float)i * 0.016f), 
						"boards" => (i % 16 < 2) ? 0.44f : (0.83f + Mathf.PerlinNoise((float)j * 0.03f, (float)i * 0.71f) * 0.12f), 
						_ => 0.84f, 
					} * 0.83f + num * 0.17f) * 255f, 0f, 255f);
					array[i * 128 + j] = new Color32(b, b, b, byte.MaxValue);
				}
			}
			value = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true)
			{
				name = "Traveler " + finish,
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Trilinear,
				anisoLevel = 4
			};
			value.SetPixels32(array);
			value.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			buildingTextures.Add(finish, value);
		}
		Material material = Surface("build:" + finish + ":" + tint, tint);
		material.mainTexture = value;
		return material;
	}

	private void RegisterHouseStructure(Transform house, int houseId)
	{
		int num = 0;
		foreach (Transform item in house)
		{
			Collider component = item.GetComponent<Collider>();
			Renderer component2 = item.GetComponent<Renderer>();
			if (component2 == null || item.name == "Foundation and walkable floor" || item.name == "Cabinet" || item.name == "Storage rack" || item.name == "Metal strap")
			{
				continue;
			}
			if (num >= 64)
			{
				break;
			}
			int num2 = houseId * 64 + num++;
			if (destroyedHouseParts.Contains(num2))
			{
				item.gameObject.SetActive(value: false);
				continue;
			}
			houseParts.Add(new HousePart(num2, component2, (component != null && component.enabled) ? component : null));
			if (component is BoxCollider { enabled: not false } boxCollider && item.name.Contains("wall", StringComparison.OrdinalIgnoreCase))
			{
				global::TravelerBulletPanel travelerBulletPanel = item.gameObject.AddComponent<global::TravelerBulletPanel>();
				travelerBulletPanel.Initialize(num2, boxCollider);
				if (houseBulletHoles.TryGetValue(num2, out var value))
				{
					travelerBulletPanel.Rebuild(value);
				}
			}
		}
	}

	internal void BlastHouseStructure(Vector3 center, float radius)
	{
		float num = radius * radius;
		int num2 = 0;
		bool flag = false;
		HashSet<Transform> hashSet = new HashSet<Transform>();
		for (int num3 = houseParts.Count - 1; num3 >= 0; num3--)
		{
			HousePart housePart = houseParts[num3];
			Renderer visual = housePart.Visual;
			if (visual == null || !visual.gameObject.activeInHierarchy)
			{
				houseParts.RemoveAt(num3);
			}
			else
			{
				bool flag2 = housePart.Solid != null && housePart.Solid.enabled;
				Bounds bounds = (flag2 ? housePart.Solid.bounds : visual.bounds);
				if (!(bounds.SqrDistance(center) > num))
				{
					Vector3 vector = (flag2 ? housePart.Solid.ClosestPoint(center) : bounds.ClosestPoint(center));
					if (!((vector - center).sqrMagnitude > num))
					{
						if (num2 < 24)
						{
							Color color = ((visual.sharedMaterial != null) ? visual.sharedMaterial.color : WoodColor);
							Vector3 impulse = (bounds.center - center).normalized * 4f + Vector3.up * 1.9f;
							EngineerDebris.Emit(vector, impulse, color, 3);
							num2 += 3;
						}
						if (visual.name == "Sloped roof")
						{
							hashSet.Add(visual.transform.parent);
						}
						RemoveHousePart(num3);
						flag = true;
					}
				}
			}
		}
		foreach (Transform item in hashSet)
		{
			bool flag3 = false;
			foreach (Transform item2 in item)
			{
				if (item2.name == "Sloped roof" && item2.gameObject.activeSelf)
				{
					flag3 = true;
					break;
				}
			}
			if (flag3)
			{
				continue;
			}
			for (int num4 = houseParts.Count - 1; num4 >= 0; num4--)
			{
				Renderer visual2 = houseParts[num4].Visual;
				if (visual2 != null && visual2.transform.parent == item && (visual2.name == "Roof ridge" || visual2.name == "Chimney"))
				{
					RemoveHousePart(num4);
				}
			}
		}
		if (flag)
		{
			SaveRun();
		}
	}

	private void RemoveHousePart(int index)
	{
		HousePart housePart = houseParts[index];
		housePart.Visual.gameObject.SetActive(value: false);
		destroyedHouseParts.Add(housePart.Key);
		if (houseBulletHoles.TryGetValue(housePart.Key, out var value))
		{
			bulletHoleCount -= value.Count;
			houseBulletHoles.Remove(housePart.Key);
		}
		houseParts.RemoveAt(index);
	}

	private void HitHouseWall(RaycastHit hit, Vector3 direction)
	{
		if (bulletHoleCount < 16384 && hit.collider.TryGetComponent<global::TravelerBulletPanel>(out var component) && RecordBulletHole(component.Key, component.CellAt(hit.point)))
		{
			panelsHitThisShot.Add(component);
			EngineerDebris.Emit(hit.point, -direction * 1.8f + Vector3.up * 0.6f, WoodColor, 2);
		}
	}

	private void RebuildShotPanels()
	{
		foreach (global::TravelerBulletPanel item in panelsHitThisShot)
		{
			item.Rebuild(houseBulletHoles[item.Key]);
		}
		panelsHitThisShot.Clear();
	}

	private bool RecordBulletHole(int part, int cell)
	{
		if (!houseBulletHoles.TryGetValue(part, out var value))
		{
			houseBulletHoles.Add(part, value = new HashSet<int>());
		}
		if (!value.Add(cell))
		{
			return false;
		}
		bulletHoleCount++;
		return true;
	}

	private int[] SaveBulletHoles()
	{
		int[] array = new int[bulletHoleCount];
		int num = 0;
		foreach (KeyValuePair<int, HashSet<int>> houseBulletHole in houseBulletHoles)
		{
			foreach (int item in houseBulletHole.Value)
			{
				array[num++] = houseBulletHole.Key * 4096 + item;
			}
		}
		return array;
	}

	private void RegisterSettlementLamp(Transform anchor, bool porch)
	{
		settlementLampAnchors.Add(new SettlementLamp(anchor, porch));
		nextSettlementLightRefresh = 0f;
	}

	private void RefreshSettlementLights(float daylight)
	{
		if (Player == null || Time.unscaledTime < nextSettlementLightRefresh)
		{
			return;
		}
		nextSettlementLightRefresh = Time.unscaledTime + 0.16f;
		settlementLampAnchors.RemoveAll((SettlementLamp lamp) => lamp.Anchor == null || !lamp.Anchor.gameObject.activeInHierarchy);
		Vector3 position = Player.transform.position;
		for (int num = 0; num < 4; num++)
		{
			nearestSettlementLamps[num] = -1;
			nearestLampDistances[num] = 625f;
		}
		for (int num2 = 0; num2 < settlementLampAnchors.Count; num2++)
		{
			SettlementLamp settlementLamp = settlementLampAnchors[num2];
			if (settlementLamp.Porch && daylight > 0.87f)
			{
				continue;
			}
			float sqrMagnitude = (settlementLamp.Anchor.position - position).sqrMagnitude;
			for (int num3 = 0; num3 < 4; num3++)
			{
				if (!(sqrMagnitude >= nearestLampDistances[num3]))
				{
					for (int num4 = 3; num4 > num3; num4--)
					{
						nearestSettlementLamps[num4] = nearestSettlementLamps[num4 - 1];
						nearestLampDistances[num4] = nearestLampDistances[num4 - 1];
					}
					nearestSettlementLamps[num3] = num2;
					nearestLampDistances[num3] = sqrMagnitude;
					break;
				}
			}
		}
		for (int num5 = 0; num5 < 4; num5++)
		{
			Light light = settlementLights[num5];
			int num6 = nearestSettlementLamps[num5];
			if (num6 < 0)
			{
				if (light != null)
				{
					light.enabled = false;
				}
				continue;
			}
			SettlementLamp settlementLamp2 = settlementLampAnchors[num6];
			if (light == null)
			{
				GameObject gameObject = new GameObject("Traveler settlement lamp");
				gameObject.transform.SetParent(base.transform, worldPositionStays: false);
				light = (settlementLights[num5] = gameObject.AddComponent<Light>());
				light.type = LightType.Point;
				light.shadows = LightShadows.None;
			}
			light.transform.position = settlementLamp2.Anchor.position + (settlementLamp2.Porch ? (settlementLamp2.Anchor.forward * 0.24f) : Vector3.zero);
			light.color = (settlementLamp2.Porch ? new Color(1f, 0.63f, 0.33f) : new Color(1f, 0.77f, 0.51f));
			light.range = (settlementLamp2.Porch ? 7 : 6);
			float num7 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17f, 25f, Mathf.Sqrt(nearestLampDistances[num5])));
			light.intensity = (settlementLamp2.Porch ? (1.45f * (1f - daylight)) : Mathf.Lerp(0.93f, 0.33f, daylight)) * num7;
			light.enabled = light.intensity > 0.015f;
		}
	}

	internal IEnumerator VerifyTravelerAchievements()
	{
		Check(Achievements.HasAward("travel-start"), "starting gate visible to the camera awards the first traveler step");
		Check(!Achievements.HasAward("travel-100"), "starting point has no distance award");
		PositionPlayer(TrailPoint(100.4f) + Vector3.up * 1.06f);
		yield return new WaitForSecondsRealtime(0.38f);
		Check(Achievements.HasAward("travel-100"), "crossing 100m unlocks a distance award");
		GiveWeapon(6);
		selected = 6;
		BuildGunModel();
		playerCamera.transform.rotation = Quaternion.LookRotation(Vector3.forward);
		Zombie zombie = Zombie.Create(playerCamera.transform.position + Vector3.forward * 2.1f - Vector3.up * 1.02f);
		zombie.TakeDamage(zombie.MaxHealth - 1f);
		Physics.SyncTransforms();
		Check(!zombie.Defeated && FireWeapon(playerCamera.transform, aiming: false) && zombie.Defeated && Achievements.HasAward("travel-shotgun"), "a real close-range shotgun kill unlocks the shotgun achievement");
		Elapsed = 299.9;
		yield return new WaitForSecondsRealtime(0.44f);
		Check(Night && Achievements.HasAward("travel-night"), "clock enters night and unlocks the night achievement");
		Elapsed = 599.9;
		yield return new WaitForSecondsRealtime(0.44f);
		Check(!Night && Achievements.HasAward("travel-dawn"), "clock crosses from observed night to dawn and unlocks the dawn achievement");
		Stream(Settlements[0]);
		int id;
		for (id = 0; id < 3; id++)
		{
			global::TravelerCrate crate = crates.Find((global::TravelerCrate item) => item != null && item.Id == id);
			Check(crate != null, "each of the three settlement crates is present");
			PositionPlayer(crate.transform.parent.TransformPoint(0f, 1.02f, -0.35f));
			yield return new WaitForSecondsRealtime(0.31f);
			if (id == 0)
			{
				Check(TryBuild(crate.transform.parent.TransformPoint(-2.2f, 0f, 0f), 0, 1) && Achievements.HasAward("travel-fort"), "paying for a barricade whose center is inside the house unlocks defense");
			}
			Check(CollectNearest(Player.transform.position), "normal loot operation accepts the targeted crate");
			if (id < 2)
			{
				Check(!Achievements.HasAward("travel-loot"), "the settlement award waits for the third crate");
			}
		}
		Check(Achievements.HasAward("travel-house"), "standing inside the first house registers entry");
		Check(Achievements.HasAward("travel-loot"), "third distinct crate in the same settlement unlocks the set");
		Stream(Settlements[4]);
		Check(achievementRelic != null, "the abandoned dispenser exists at a real settlement");
		PositionPlayer(achievementRelic.parent.TransformPoint(0f, 1.03f, -0.2f));
		yield return null;
		playerCamera.transform.LookAt(achievementRelic.position + Vector3.up * 0.85f);
		nextTravelAwardTick = 0f;
		ObserveTravelerAchievements(Player.transform.position);
		Check(Achievements.HasAward("travel-relic"), "viewing the real abandoned dispenser awards its discovery");
		PositionPlayer(TrailPoint(5375.4f) + Vector3.up * 1.03f);
		yield return null;
	}

	private void RegisterAchievementHouse(Transform house, int id, float width, float depth, float height)
	{
		achievementHouses.Add(new TravelerAwardHouse(house, id, width, depth, height));
		if (id == 14)
		{
			GameObject gameObject = Models.BuildDispenser(1);
			gameObject.name = "Abandoned dispenser";
			gameObject.transform.SetParent(house, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(width * 0.5f - 0.95f, 0f, (0f - depth) * 0.5f + 1.05f);
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = false;
			}
			achievementRelic = gameObject.transform;
		}
	}

	private void ObserveTravelerAchievements(Vector3 point)
	{
		if (Time.time < nextTravelAwardTick)
		{
			return;
		}
		nextTravelAwardTick = Time.time + 0.24f;
		achievementHouses.RemoveAll((TravelerAwardHouse house) => house.Root == null);
		int count = TravelerHudDistance(point.z);
		Achievements.RecordObjective("travel-100", count);
		Achievements.RecordObjective("travel-8173", count, 50);
		Achievements.RecordObjective("travel-10000", count, 50);
		if (Region(point.z) > 0)
		{
			Achievements.Unlock("travel-biome");
		}
		Achievements.RecordObjective("travel-wood", Wood);
		if (Night)
		{
			Achievements.Unlock("travel-night");
		}
		else if (achievementTravelerWasNight)
		{
			Achievements.Unlock("travel-dawn");
		}
		achievementTravelerWasNight = Night;
		if (!Achievements.HasAward("travel-weapons"))
		{
			int num = 0;
			bool[] array = owned;
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				if (array[num2])
				{
					num++;
				}
			}
			Achievements.RecordObjective("travel-weapons", num);
		}
		if (!Achievements.HasAward("travel-house"))
		{
			foreach (TravelerAwardHouse achievementHouse in achievementHouses)
			{
				if (achievementHouse.Id == 0 && achievementHouse.Contains(point))
				{
					Achievements.Unlock("travel-house");
					break;
				}
			}
		}
		if (!Achievements.HasAward("travel-start") && SeesTravelLandmark(achievementStartGate, Vector3.zero, 18f))
		{
			Achievements.Unlock("travel-start");
		}
		if (!Achievements.HasAward("travel-relic") && SeesTravelLandmark(achievementRelic, Vector3.up * 0.85f, 8f))
		{
			Achievements.Unlock("travel-relic");
		}
	}

	private bool SeesTravelLandmark(Transform landmark, Vector3 offset, float range)
	{
		if (landmark == null || playerCamera == null)
		{
			return false;
		}
		Vector3 vector = landmark.position + offset;
		Vector3 position = playerCamera.transform.position;
		Vector3 vector2 = vector - position;
		if (vector2.sqrMagnitude > range * range)
		{
			return false;
		}
		Vector3 vector3 = playerCamera.WorldToViewportPoint(vector);
		if (vector3.z <= 0f || vector3.x < 0f || vector3.x > 1f || vector3.y < 0f || vector3.y > 1f)
		{
			return false;
		}
		RaycastHit closest;
		return !Trace(position, vector2.normalized, Mathf.Max(0f, vector2.magnitude - 0.23f), out closest);
	}

	private void ObserveBuiltFortification(Vector3 point)
	{
		if (Achievements.HasAward("travel-fort"))
		{
			return;
		}
		foreach (TravelerAwardHouse achievementHouse in achievementHouses)
		{
			if (achievementHouse.Root != null && achievementHouse.Contains(point))
			{
				Achievements.Unlock("travel-fort");
				break;
			}
		}
	}

	private static int TravelerHudDistance(float z)
	{
		float num = 14491f - Mathf.Clamp(z, 0f, 14491f);
		return Mathf.FloorToInt(14491f - num);
	}

	internal void ObserveTravelerExit()
	{
		if (Player != null && TravelerHudDistance(Player.transform.position.z) == 5375)
		{
			Achievements.Unlock("travel-quit");
		}
	}

	internal bool VerifyEscalatedWoodPrice()
	{
		Elapsed = 1501.0;
		int wood = Wood;
		if (Wave == 3 && WoodPrice(0) == 10 && TryBuild(TrailPoint(114f), 0, 0))
		{
			return Wood == wood - 10;
		}
		return false;
	}

	internal IEnumerator VerifyGeography(string folder)
	{
		Stream(12500f);
		yield return null;
		float num = RoadX(12500f);
		float highest = -1000f;
		float lowest = 1000f;
		for (int i = -328; i <= 328; i += 8)
		{
			float x = num + (float)i;
			Check(Physics.Raycast(new Vector3(x, 125f, 12500f), Vector3.down, out var hitInfo, 185f) && Mathf.Abs(hitInfo.point.y - Ground(x, 12500f)) < 1.2f, "walkable streamed width at x " + i);
			highest = Mathf.Max(highest, hitInfo.point.y);
			lowest = Mathf.Min(lowest, hitInfo.point.y);
		}
		Check(highest - Grade(12500f) > 45f && Grade(12500f) - lowest > 10f, "mountain relief and a real ravine across the route");
		float num2 = 0f;
		float num3 = -1000f;
		for (int j = 200; j <= 320; j += 4)
		{
			float num4 = Ground(num + (float)j, 12500f);
			if (num4 > num3)
			{
				num3 = num4;
				num2 = j;
			}
		}
		PositionPlayer(new Vector3(num + num2, Ground(num + num2, 12500f) + 1.07f, 12500f));
		playerCamera.transform.LookAt(new Vector3(num - 220f, Grade(12595f) + 13f, 12595f));
		yield return null;
		Check(Mathf.Abs(Player.transform.position.x - RoadX(Player.transform.position.z)) > 190f, "player can stand on the distant ridge without being returned to the road");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "traveler-mountain-valley.png"));
		SaveRun();
		Run run = JsonUtility.FromJson<Run>(File.ReadAllText(SavePath));
		Check(Valid(run) && Mathf.Abs(run.player.x - RoadX(run.player.z)) > 190f, "expanded side area survives a real save");
		routeMapOpen = true;
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "traveler-wide-map.png"));
		routeMapOpen = false;
		for (int z = 0; z < 14491; z += 44)
		{
			Stream(z);
			if (z % 176 == 0)
			{
				yield return null;
			}
			Check(Physics.Raycast(TrailPoint(z) + Vector3.up * 5f, Vector3.down, out var hitInfo2, 7f) && hitInfo2.normal.y > 0.6f, "road link remains walkable at " + z);
		}
		Check(Crossings.Length == 6 && Settlements.Length == 16, "existing 14.49 km progression and landmarks preserved");
		File.WriteAllText(Path.Combine(folder, "GEOGRAPHY-PASSED.txt"), $"Traversable corridor is 688 m from edge to edge. Sampled relief at {12500} m is {lowest:0.0} through {highest:0.0} m.");
	}

	private void ApplyTerrainFinish(Material material, bool asphalt)
	{
		if (asphalt && asphaltColor == null)
		{
			(asphaltColor, asphaltNormal) = BuildTerrainFinish(asphalt: true);
		}
		if (!asphalt && soilColor == null)
		{
			(soilColor, soilNormal) = BuildTerrainFinish(asphalt: false);
		}
		material.mainTexture = (asphalt ? asphaltColor : soilColor);
		if (material.HasProperty("_BumpMap"))
		{
			material.SetTexture("_BumpMap", asphalt ? asphaltNormal : soilNormal);
			material.SetFloat("_BumpScale", asphalt ? 0.62f : 0.75f);
			material.EnableKeyword("_NORMALMAP");
		}
	}

	private static (Texture2D albedo, Texture2D normal) BuildTerrainFinish(bool asphalt)
	{
		Color32[] array = new Color32[65536];
		Color32[] array2 = new Color32[array.Length];
		float[] array3 = new float[array.Length];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num = (float)j / 256f;
				float num2 = (float)i / 256f;
				float num3 = TileNoise(num, num2, 5, 349);
				float num4 = TileNoise(num, num2, 39, 592);
				float num5 = TileNoise(num, num2, 103, 373);
				float num6 = (asphalt ? ((1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.042f, Mathf.Abs(TileNoise(num + num2, num2 - num, 22, 122) - 0.51f)))) * num3) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.72f, TileNoise(num, num2, 13, 613))));
				float num7 = (asphalt ? (0.68f + 0.13f * num3 + 0.18f * num5 - 0.22f * num6) : (0.54f + 0.29f * num3 + 0.19f * num4 + 0.16f * num5 - 0.12f * num6));
				float num8 = (asphalt ? 0f : ((num3 - 0.5f) * 0.07f));
				int num9 = i * 256 + j;
				array[num9] = new Color(num7 + num8, num7, num7 - num8 * 0.6f, 1f);
				array3[num9] = (asphalt ? (0.3f * num5 + 0.08f * num4 - 0.5f * num6) : (0.17f * num5 + 0.34f * num4 + 0.22f * num6));
			}
		}
		for (int k = 0; k < 256; k++)
		{
			for (int l = 0; l < 256; l++)
			{
				float num10 = array3[k * 256 + (l + 1) % 256] - array3[k * 256 + (l + 256 - 1) % 256];
				float num11 = array3[(k + 1) % 256 * 256 + l] - array3[(k + 256 - 1) % 256 * 256 + l];
				Vector3 normalized = new Vector3((0f - num10) * 2.6f, (0f - num11) * 2.6f, 1f).normalized;
				array2[k * 256 + l] = new Color(normalized.x * 0.5f + 0.5f, normalized.y * 0.5f + 0.5f, normalized.z * 0.5f + 0.5f, 1f);
			}
		}
		return (albedo: Texture(array, linear: false, "albedo"), normal: Texture(array2, linear: true, "normal"));
		Texture2D Texture(Color32[] raster, bool linear, string channel)
		{
			Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true, linear);
			texture2D.name = (asphalt ? "Traveler weathered asphalt " : "Traveler ground ") + channel;
			texture2D.wrapMode = TextureWrapMode.Repeat;
			texture2D.filterMode = FilterMode.Trilinear;
			texture2D.anisoLevel = 8;
			texture2D.SetPixels32(raster);
			texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			return texture2D;
		}
	}

	private static float TileNoise(float u, float v, int period, int seed)
	{
		float num = Mathf.Repeat(u, 1f) * (float)period;
		float num2 = Mathf.Repeat(v, 1f) * (float)period;
		int num3 = Mathf.FloorToInt(num);
		int num4 = Mathf.FloorToInt(num2);
		int num5 = num3 % period;
		int num6 = num4 % period;
		int xx = (num5 + 1) % period;
		int yy = (num6 + 1) % period;
		float t = Mathf.SmoothStep(0f, 1f, num - (float)num3);
		float t2 = Mathf.SmoothStep(0f, 1f, num2 - (float)num4);
		return Mathf.Lerp(Mathf.Lerp(Sample(num5, num6), Sample(xx, num6), t), Mathf.Lerp(Sample(num5, yy), Sample(xx, yy), t), t2);
		float Sample(int num8, int num9)
		{
			int num7 = (num8 * 92837111) ^ (num9 * 689287499) ^ (seed * 269);
			int num10 = (num7 ^ (num7 >>> 13)) * 1274126177;
			return (float)(uint)((num10 ^ (num10 >>> 16)) & 0xFFFF) / 65535f;
		}
	}
}
