using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-200)]
public sealed class DeathTrain : MonoBehaviour
{
	private sealed class TrainStation
	{
		public int Id;

		public Transform Root;

		public List<Transform> Crates;

		public readonly List<Transform> Tanks = new List<Transform>();

		public readonly List<TrainStationPanel> Panels = new List<TrainStationPanel>();

		public bool GuardsSpawned;

		public List<Zombie> Guards = new List<Zombie>();
	}

	private enum AlertLevel
	{
		Info,
		Warning,
		Danger
	}

	private readonly struct TrainAlert
	{
		public readonly string Key;

		public readonly string Title;

		public readonly string Action;

		public readonly AlertLevel Level;

		public readonly int Order;

		public TrainAlert(string key, string title, string action, AlertLevel level, int order)
		{
			Key = key;
			Title = title;
			Action = action;
			Level = level;
			Order = order;
		}
	}

	private readonly struct Locomotive
	{
		internal readonly string Name;

		internal readonly int Speed;

		internal readonly int Hull;

		internal readonly int Price;

		internal readonly float Armor;

		internal readonly float Acceleration;

		internal Locomotive(string name, int speed, int hull, int price, float armor, float acceleration)
		{
			Name = name;
			Speed = speed;
			Hull = hull;
			Price = price;
			Armor = armor;
			Acceleration = acceleration;
		}
	}

	public static DeathTrain Active;

	public Transform Consist;

	public readonly List<Transform> Wagons = new List<Transform>();

	private readonly List<Transform> wheels = new List<Transform>();

	public float EngineCharge = 1000f;

	public float ReserveCharge = 400f;

	public float Speed;

	public float Distance;

	public bool Throttle = true;

	public bool ExternalView;

	public const float ChargeCapacity = 1000f;

	public const float ReserveCapacity = 400f;

	public PlayerController Player;

	private Camera orbit;

	private Camera firstPerson;

	private Transform track;

	private float wheelAngle;

	private bool panelOpen;

	private readonly Color steel = new Color(0.15f, 0.18f, 0.19f);

	private readonly Color paint = new Color(0.64f, 0.29f, 0.11f);

	private readonly Color brass = new Color(0.65f, 0.48f, 0.2f);

	private readonly Color black = new Color(0.055f, 0.06f, 0.063f);

	public const float ResistanceGateZ = 85000f;

	internal const float ResistanceStopZ = 84945f;

	private Transform resistanceBastion;

	private bool resistanceWaiting;

	private readonly Transform[] boardingRamps = new Transform[2];

	private readonly BoxCollider[] boardingSurfaces = new BoxCollider[2];

	private readonly float[] rampDeployment = new float[2];

	private readonly float[] rampLanding = new float[2];

	private readonly RaycastHit[] rampHits = new RaycastHit[16];

	private bool rampGroundChecked;

	internal const float BridgeEdgeZ = 18257f;

	internal const float BridgeFarEdgeZ = 18319f;

	internal const float BridgeSwitchZ = 18140f;

	internal const float BridgeMergeZ = 18437f;

	internal const float BridgeStopZ = 18236f;

	private const float RavineWest = -58f;

	private const float RavineEast = 46f;

	private const float RavineFloor = -38f;

	private const float RavineLip = 17f;

	private const float BypassX = 66f;

	private readonly Transform[,] mainRails = new Transform[2, 2];

	private readonly Transform[] mainSleepers = new Transform[200];

	private float lastRailOrigin = float.NaN;

	private Transform bridgeScene;

	private Transform bridgeBlade;

	private TextMesh bridgeSignal;

	private bool bridgeBypass;

	private bool bridgeWarning;

	private bool bridgeDiscovered;

	private Material bridgeRockMaterial;

	private Texture2D bridgeRockTexture;

	private Material bridgeSandMaterial;

	private Texture2D bridgeSandTexture;

	public static readonly Vector3 EngineerSpawn = new Vector3(-0.7f, 3.35f, 6f);

	private TextMesh cabReadout;

	private float nextReadout;

	public const double DaySeconds = 720.0;

	public const double NightStart = 480.0;

	public const int CampaignDays = 10;

	private const float MedkitHealth = 25f;

	private const int StartingDynamite = 3;

	public double Elapsed;

	public float TrainHealth = 1000f;

	public bool Ending;

	public bool Won;

	public int[] Resources = new int[DeathTrainCatalogue.ResourceNames.Length];

	public readonly List<int> Installed = new List<int>();

	private readonly HashSet<int> looted = new HashSet<int>();

	private readonly bool[] waveSpawned = new bool[10];

	private readonly List<TrainThreat> threats = new List<TrainThreat>();

	private readonly List<TrainStation> stations = new List<TrainStation>();

	private readonly List<TrainSandSnake> serpents = new List<TrainSandSnake>();

	public int SelectedCategory;

	private bool resourceView;

	private Vector2 inventoryScroll;

	private float noticeUntil;

	private string notice = "";

	private int departedStation = -999;

	private float nextSave;

	private int stationRegion = -999;

	private float electricalEfficiency = 1f;

	private float solarRate;

	private float generatorRate;

	private float transferRate;

	private float armor;

	private float storageBonus;

	private int windGenerators;

	private float solarGeneration;

	private float windGeneration;

	private float fuelGeneration;

	private float stationGeneration;

	private float fuelRemainder;

	private readonly int[] nightBatches = new int[10];

	private readonly int[] raidsSent = new int[10];

	private static readonly int[] stationSpacingOffsets = new int[9] { 0, -185, 225, -90, 155, -240, 90, 280, -145 };

	private readonly List<float> stationPositions = new List<float>();

	public bool GateClosed;

	public bool LastWagonInside;

	public Transform FinaleGate;

	public string FinaleCaptureFolder;

	public string FinaleFrameFolder;

	private int finaleFrame;

	private float nextFinaleFrame;

	public int SelectedConstruction = -1;

	public readonly List<TrainMount> Mounts = new List<TrainMount>();

	private GameObject constructionGhost;

	private float placementYaw;

	private Transform placementCar;

	private Vector3 placementPosition;

	private bool placementValid;

	private bool qCatalogue;

	private bool qSuppressed;

	private string placementFailure;

	public readonly List<Transform> EquipmentRoots = new List<Transform>();

	private static Mesh bevelMesh;

	private const float DeckTileSize = 0.9f;

	private const float JunctionLead = 325f;

	private const float JunctionLength = 174f;

	private readonly HashSet<int> bypassStations = new HashSet<int>();

	private readonly List<Transform> routeFollowers = new List<Transform>();

	private Transform junctionRails;

	private TextMesh signal;

	private int displayedJunction = -1;

	private float displayedPosition;

	private int displayedTerrain = -1;

	private ParticleSystem trackDust;

	private Texture2D trackDustTexture;

	private Material trackDustMaterial;

	public const float MaximumSpeedKph = 89f;

	private const int MaximumNotch = 4;

	private bool tractionStarved;

	private readonly List<Light> trainLights = new List<Light>();

	private Material desertSky;

	private Material previousSky;

	private Texture2D desertPanorama;

	private Texture2D moonTexture;

	private Material moonMaterial;

	private Material starMaterial;

	private Mesh starMesh;

	private Light desertSun;

	private Transform moon;

	private Transform nightSky;

	private Camera sceneryCamera;

	private MeshRenderer panoramaDome;

	private float previousFogDensity;

	private Color previousFog;

	private Color previousAmbientSky;

	private Color previousAmbientEquator;

	private Color previousAmbientGround;

	private bool previousFogEnabled;

	private bool previousNight;

	private AmbientMode previousAmbientMode;

	private readonly List<Light> suppressedDirectional = new List<Light>();

	private FogMode previousFogMode;

	private static readonly TrainResource[] HudResources = new TrainResource[9]
	{
		TrainResource.Wire,
		TrainResource.Battery,
		TrainResource.Charger,
		TrainResource.SolarPanel,
		TrainResource.FuelCan,
		TrainResource.Fuel,
		TrainResource.Metal,
		TrainResource.Generator,
		TrainResource.Dynamite
	};

	private static readonly int[] HudLowStock = new int[9] { 5, 1, 1, 1, 1, 10, 35, 1, 1 };

	private readonly int[] hudGunCount = new int[DeathTrainCatalogue.Calibers.Length];

	private bool evidenceView;

	private Vector3 evidenceOffset;

	private Vector3 evidenceAim;

	private readonly HashSet<int> collectedCrates = new HashSet<int>();

	private readonly Dictionary<int, int> partialCrates = new Dictionary<int, int>();

	private static readonly string[,] stationNames = new string[5, 3]
	{
		{ "Топливный разъезд", "Перекачивающая база", "Караванная заправка" },
		{ "Солнечный пост", "Гелиопарк", "Солнечная ферма" },
		{ "Полевой госпиталь", "Эвакуационный пункт", "Карантинный блок" },
		{ "Арсенал", "Крытый склад", "Ремонтное депо" },
		{ "Поселение выживших", "Шахтёрский посёлок", "Караванный городок" }
	};

	private readonly List<TrainRocketeer> rocketeers = new List<TrainRocketeer>();

	private readonly Dictionary<TrainEquipmentMarker, float> powerOutages = new Dictionary<TrainEquipmentMarker, float>();

	private bool achievementTrainMoving;

	private bool achievementTrainWasNight;

	private float nextTrainAchievementTick;

	private const int MaxExtraWagons = 4;

	private const int WagonPrice = 600;

	private readonly List<Transform> gangways = new List<Transform>();

	private int moonShots;

	private readonly List<TrainRaiderVehicle> raiderVehicles = new List<TrainRaiderVehicle>();

	private TrainCannon manualCannon;

	private const float MaxWagonIntegrity = 320f;

	private int lostStarterWagons;

	private readonly Dictionary<Transform, float> wreckIntegrity = new Dictionary<Transform, float>();

	private readonly RaycastHit[] dismantleHits = new RaycastHit[32];

	private Transform dismantleTarget;

	private float sunlightTick;

	private readonly List<Zombie> sunlightEnemies = new List<Zombie>();

	private const float CabReturnDistance = 30f;

	private static readonly Vector3[] CabReturnSpots = new Vector3[3]
	{
		new Vector3(0f, 3.29f, -5.25f),
		new Vector3(-0.64f, 3.29f, -5.64f),
		new Vector3(0.64f, 3.29f, -5.64f)
	};

	private readonly List<TrainAlert> trainAlerts = new List<TrainAlert>(24);

	private float nextTrainAlertRefresh;

	private float rocketAlertUntil;

	private float wagonLossAlertUntil;

	private int wagonsLostInAlert;

	private readonly Dictionary<string, (AlertLevel level, float since)> visibleAlertCards = new Dictionary<string, (AlertLevel, float)>(3);

	private readonly List<string> retiredAlertCards = new List<string>(3);

	private static readonly Locomotive[] Locomotives = new Locomotive[3]
	{
		new Locomotive("Серийный", 89, 1000, 0, 0f, 1.7f),
		new Locomotive("Бронепоезд", 64, 1540, 860, 0.18f, 1.24f),
		new Locomotive("Экспресс", 112, 740, 680, -0.1f, 2.15f)
	};

	private int locomotive;

	private int unlockedLocomotives;

	private bool consistView;

	private Transform locomotiveTrim;

	private const double SandstormDuration = 40.0;

	private const int SandstormDamageLimit = 3;

	private readonly Transform[] starterEquipment = new Transform[5];

	private double nextSandstorm;

	private double sandstormEnd;

	private int sandstormSeed;

	private int brokenStarterMask;

	private bool sandstormDamageApplied;

	private ParticleSystem sandstormParticles;

	private Material sandstormMaterial;

	private const double SupplyReleaseDelay = 7.0;

	private const double SupplyLandingDelay = 17.0;

	private const double SupplyPickupWindow = 170.0;

	private double nextSupplyFlight;

	private double supplyFlightStart;

	private int supplyFlightSide;

	private Vector3 supplyLanding;

	private Transform supplyPlane;

	private Transform supplyPropeller;

	private Transform supplyCrate;

	private Transform supplyCanopy;

	private AudioClip supplyEngineClip;

	private Mesh railwayProfile;

	private Mesh sleeperMesh;

	private Mesh engineProfile;

	private Mesh wheelProfile;

	private Material railWeb;

	private Material railHead;

	private Material sleeperWood;

	private Texture2D woodGrain;

	private Texture2D dustySteelMask;

	private int previousSleeperGap = int.MinValue;

	internal bool AtResistanceGate
	{
		get
		{
			if (Consist.position.z >= 84945f)
			{
				return Consist.position.z <= 85000f;
			}
			return false;
		}
	}

	private bool RampsInMotionRange
	{
		get
		{
			if (!(rampDeployment[0] > 0.001f))
			{
				return rampDeployment[1] > 0.001f;
			}
			return true;
		}
	}

	internal bool RampsFullyStowed => !RampsInMotionRange;

	internal bool BridgeBypassSelected => bridgeBypass;

	private bool InBridgeArea
	{
		get
		{
			if (Consist.position.z >= 17920f)
			{
				return Consist.position.z <= 18482f;
			}
			return false;
		}
	}

	private bool AtBridgeSwitch
	{
		get
		{
			if (bridgeDiscovered && Consist.position.z >= 18075f)
			{
				return Consist.position.z <= 18120f;
			}
			return false;
		}
	}

	public int Day => Mathf.Clamp((int)(Elapsed / 720.0) + 1, 1, 10);

	public bool InventoryOpen => panelOpen;

	public int WavesSpawned
	{
		get
		{
			int num = 0;
			bool[] array = waveSpawned;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i])
				{
					num++;
				}
			}
			return num;
		}
	}

	public int WavesCleared
	{
		get
		{
			int num = 0;
			for (int i = 0; i < 10; i++)
			{
				if (waveSpawned[i] && Elapsed >= (double)(i + 1) * 720.0 && AliveInWave(i) == 0)
				{
					num++;
				}
			}
			return num;
		}
	}

	public int MetalCapacity => 1000 + 250 * WavesSpawned + Mathf.RoundToInt(storageBonus);

	public float MaxTrainHealth { get; private set; } = 1000f;

	public float MaxReserve { get; private set; } = 400f;

	internal float WindOutputPerGenerator => 0.95f + 0.32f * Mathf.Sin((float)Elapsed * 0.045f) + 0.085f * Speed;

	private float WindOutput => (float)windGenerators * WindOutputPerGenerator * electricalEfficiency;

	private static string SavePath => TrainSaveArchive.AutosavePath;

	public int AliveTotal
	{
		get
		{
			int num = 0;
			foreach (TrainThreat threat in threats)
			{
				if (threat != null && threat.Enemy != null)
				{
					num++;
				}
			}
			foreach (TrainSandSnake serpent in serpents)
			{
				if (serpent != null)
				{
					num++;
				}
			}
			foreach (TrainRocketeer rocketeer in rocketeers)
			{
				if (rocketeer != null)
				{
					num++;
				}
			}
			foreach (TrainRaiderVehicle raiderVehicle in raiderVehicles)
			{
				if (raiderVehicle != null && raiderVehicle.HasRaider)
				{
					num++;
				}
			}
			return num;
		}
	}

	public int AboardThreats
	{
		get
		{
			int num = 0;
			foreach (TrainThreat threat in threats)
			{
				if (threat != null && threat.Aboard)
				{
					num++;
				}
			}
			return num;
		}
	}

	public static bool HasSavedRun => File.Exists(SavePath);

	private float FinaleTravelEnd => Mathf.Max(85018f, 85043f + (float)((Wagons.Count - 4) * 10));

	public bool ConstructionPending => SelectedConstruction >= 0;

	internal Camera LandscapeCamera
	{
		get
		{
			if (!ExternalView)
			{
				return firstPerson;
			}
			return orbit;
		}
	}

	public float CurrentSpeedLimit => Engine.Speed + WaveSpeedBonus;

	public int TractionNotch { get; private set; }

	public bool Driving { get; private set; }

	public bool ReserveDrive { get; private set; }

	public bool ReverseTravel { get; private set; }

	internal float TravelVelocity
	{
		get
		{
			if (!ReverseTravel)
			{
				return Speed;
			}
			return 0f - Speed;
		}
	}

	private float DriveCharge
	{
		get
		{
			if (!ReserveDrive)
			{
				return EngineCharge;
			}
			return ReserveCharge;
		}
	}

	internal bool RiderOnBoard { get; private set; }

	public bool IsNight
	{
		get
		{
			if (Elapsed < 7200.0)
			{
				return Elapsed % 720.0 >= 480.0;
			}
			return false;
		}
	}

	internal float SolarExposure
	{
		get
		{
			float num = (float)(Elapsed % 720.0);
			if (num >= 450f)
			{
				return 0f;
			}
			return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(420f, 450f, num));
		}
	}

	public float NightFactor { get; private set; }

	private bool AtDriverControls
	{
		get
		{
			if (Player != null)
			{
				return Vector3.Distance(Player.transform.position, Wagons[0].TransformPoint(new Vector3(0f, 3.25f, -5.2f))) < 1.9f;
			}
			return false;
		}
	}

	public Vector3 NearestSupplyPoint => new Vector3(8f, 1.7f, StationZ(NearestStationId()) - 2f);

	public Camera GraphicsReviewCamera => orbit;

	internal int NightStarCount
	{
		get
		{
			if (!(nightSky != null) || !nightSky.gameObject.activeInHierarchy || !(starMesh != null))
			{
				return 0;
			}
			return starMesh.vertexCount / 4;
		}
	}

	internal int VisibleTrackDustCount
	{
		get
		{
			if (!(trackDust != null))
			{
				return 0;
			}
			return trackDust.particleCount;
		}
	}

	internal Camera RaiderEffectsCamera
	{
		get
		{
			if (!ExternalView)
			{
				return firstPerson;
			}
			return orbit;
		}
	}

	internal bool ManningCannon => manualCannon != null;

	private int PurchasedWagons => Mathf.Max(0, Wagons.Count - (4 - lostStarterWagons));

	private bool CanReturnToCab
	{
		get
		{
			if (!GameRoot.IsPlaying || GameRoot.BaseLost || Ending || Won || panelOpen || Driving || ManningCannon || RiderOnBoard || Player == null || !Player.enabled || Player.Health <= 0f || Wagons.Count == 0)
			{
				return false;
			}
			foreach (Transform wagon in Wagons)
			{
				Vector3 vector = wagon.InverseTransformPoint(Player.transform.position);
				float num = WagonLength(wagon) * 0.5f;
				Vector3 vector2 = new Vector3(Mathf.Clamp(vector.x, -2.9f, 2.9f), Mathf.Clamp(vector.y, 0f, 5.4f), Mathf.Clamp(vector.z, 0f - num, num));
				if ((vector - vector2).sqrMagnitude < 900f)
				{
					return false;
				}
			}
			return true;
		}
	}

	private bool ShowTrainAlerts
	{
		get
		{
			if (GameRoot.IsPlaying && !panelOpen && !Ending && !Won)
			{
				return !GameRoot.BaseLost;
			}
			return false;
		}
	}

	private int AlertCardCount => Mathf.Min(3, trainAlerts.Count);

	private Locomotive Engine => Locomotives[locomotive];

	private int WaveSpeedBonus => Mathf.Max(0, WavesSpawned - 1) * 4;

	internal bool SandstormActive => sandstormEnd > Elapsed;

	private bool SupplyFlightActive => supplyFlightSide != 0;

	private double SupplyFlightAge => Elapsed - supplyFlightStart;

	private bool SupplyOnGround
	{
		get
		{
			if (SupplyFlightActive)
			{
				return Elapsed >= supplyFlightStart + 17.0;
			}
			return false;
		}
	}

	private GameObject Part(Transform parent, string name, Vector3 position, Vector3 size, Color color, PrimitiveType type = PrimitiveType.Cube, bool collision = true, Quaternion? rotation = null)
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		gameObject.name = name;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localScale = size;
		if (rotation.HasValue)
		{
			gameObject.transform.localRotation = rotation.Value;
		}
		GameBootstrap.SetColor(gameObject, color);
		if (!collision)
		{
			Collider component = gameObject.GetComponent<Collider>();
			if (component != null)
			{
				component.enabled = false;
				UnityEngine.Object.Destroy(component);
			}
		}
		return gameObject;
	}

	public void Build()
	{
		Active = this;
		RememberSky();
		RenderSettings.fog = true;
		RenderSettings.fogMode = FogMode.ExponentialSquared;
		RenderSettings.fogDensity = 0.0038f;
		RenderSettings.fogColor = new Color(0.71f, 0.55f, 0.37f);
		ApplyDesertAmbient(0f);
		GameBootstrap.Night = false;
		GameObject obj = new GameObject("Desert noon sun");
		obj.transform.SetParent(base.transform);
		obj.transform.rotation = Quaternion.Euler(57f, -32f, 0f);
		Light light = obj.AddComponent<Light>();
		light.type = LightType.Directional;
		light.color = new Color(1f, 0.88f, 0.64f);
		light.intensity = 1.5f;
		light.shadows = LightShadows.Soft;
		GameBootstrap.SunLight = light;
		RenderSettings.sun = light;
		BuildSky(light);
		QualitySettings.shadowDistance = Mathf.Max(140f, QualitySettings.shadowDistance);
		BuildBridgeTerrain();
		BuildDunes();
		track = new GameObject("Recycled rail track section").transform;
		track.SetParent(base.transform, worldPositionStays: false);
		BuildMainRails();
		Consist = new GameObject("Death Train / moving physical consist").transform;
		Consist.SetParent(base.transform, worldPositionStays: false);
		Transform transform = Chassis("Locomotive", 11f, 14f);
		Wagons.Add(transform);
		Color color = (TrainCanyon.DetailedTrackside ? new Color(0.73f, 0.5f, 0.23f) : paint);
		GameObject hood = Part(transform, "Engine housing", new Vector3(0f, 2.8f, 1.9f), new Vector3(3.4f, 2f, 8.6f), color);
		if (TrainCanyon.ProfiledRailway)
		{
			ProfileEngineHousing(hood);
		}
		BuildCabInterior(transform);
		Part(transform, "Cabin roof", new Vector3(0f, 5.4f, -5f), new Vector3(4.1f, 0.22f, 3.1f), steel);
		for (int i = -1; i <= 1; i += 2)
		{
			GameBootstrap.MakeGhost(Part(transform, "Cab side window", new Vector3((float)i * 1.86f, 4.15f, -5f), new Vector3(0.035f, 1.05f, 1.8f), new Color(0.18f, 0.41f, 0.44f), PrimitiveType.Cube, collision: false), new Color(0.2f, 0.4f, 0.45f, 0.12f));
			Part(transform, "Outside walkway", new Vector3((float)i * 1.85f, 1.88f, 0.5f), new Vector3(0.7f, 0.2f, 8f), steel);
			for (int j = 0; j < 8; j++)
			{
				Part(transform, "Radiator louver", new Vector3((float)i * 1.72f, 2.7f, (float)j * 0.52f - 0.3f), new Vector3(0.09f, 1.25f, 0.09f), black, PrimitiveType.Cube, collision: false);
			}
			for (int k = 0; k < 4; k++)
			{
				Part(transform, "Access ladder", new Vector3((float)i * 2.15f, 0.7f + (float)k * 0.29f, -3f), new Vector3(0.7f, 0.07f, 0.12f), brass);
			}
			for (int l = 0; l < 7; l++)
			{
				Part(transform, "Armored nose fastener", new Vector3((float)i * 1.3f, 2.2f + (float)l * 0.16f, 4.55f), new Vector3(0.13f, 0.13f, 0.06f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			}
			Part(transform, "Front running light", new Vector3((float)i * 0.95f, 3.5f, 6.3f), new Vector3(0.38f, 0.38f, 0.15f), new Color(1f, 0.86f, 0.42f), PrimitiveType.Sphere, collision: false);
		}
		GameBootstrap.MakeGhost(Part(transform, "Front cabin glass", new Vector3(0f, 4.1f, -3.62f), new Vector3(2.9f, 0.95f, 0.04f), new Color(0.19f, 0.39f, 0.41f), PrimitiveType.Cube, collision: false), new Color(0.2f, 0.4f, 0.45f, 0.1f));
		Part(transform, "Exhaust stack", new Vector3(0.8f, 4.2f, 1.7f), new Vector3(0.4f, 1.15f, 0.4f), black, PrimitiveType.Cylinder);
		GameObject gameObject = Part(transform, "Ram plow", new Vector3(0f, 0.85f, 7.6f), new Vector3(4.1f, 1.1f, 0.3f), steel, PrimitiveType.Cube, collision: true, Quaternion.Euler(30f, 0f, 0f));
		if (!TrainCanyon.UseLegacyLook)
		{
			DecorateLocomotive(transform, gameObject.transform);
		}
		Transform transform2 = Chassis("Battery and charging wagon", -3f, 9f);
		Wagons.Add(transform2);
		for (int m = -1; m <= 1; m += 2)
		{
			for (int n = 0; n < 5; n++)
			{
				Part(transform2, "High-capacity accumulator", new Vector3((float)m * 1.2f, 2.56f, (float)n * 1.3f - 2.6f), new Vector3(0.85f, 1.3f, 1.1f), new Color(0.16f, 0.28f, 0.31f));
				Part(transform2, "Battery terminal busbar", new Vector3((float)m * 1.2f, 3.22f, (float)n * 1.3f - 2.6f), new Vector3(0.5f, 0.08f, 0.15f), brass);
			}
		}
		Part(transform2, "Charge cabinet", new Vector3(1.25f, 2.71f, -3.5f), new Vector3(1.2f, 1.6f, 0.5f), steel);
		Part(transform2, "Charge display", new Vector3(1.25f, 2.86f, -3.22f), new Vector3(0.75f, 0.32f, 0.03f), new Color(0.31f, 0.76f, 0.51f), PrimitiveType.Cube, collision: false);
		Transform transform3 = Chassis("Supply wagon", -13f, 9f);
		Wagons.Add(transform3);
		for (int num = -1; num <= 1; num += 2)
		{
			for (int num2 = 0; num2 < 4; num2++)
			{
				Part(transform3, "Fuel barrel", new Vector3((float)num * 1.05f, 2.71f, (float)num2 * 1.5f - 2.3f), new Vector3(0.9f, 0.8f, 0.9f), new Color(0.58f, 0.25f, 0.11f), PrimitiveType.Cylinder);
				Part(transform3, "Barrel steel band", new Vector3((float)num * 1.05f, 2.99f, (float)num2 * 1.5f - 2.3f), new Vector3(0.93f, 0.045f, 0.93f), steel, PrimitiveType.Cylinder, collision: false);
			}
		}
		Transform transform4 = Chassis("Defense flatcar", -23f, 9f);
		Wagons.Add(transform4);
		Part(transform4, "Gun rotation ring", new Vector3(0f, 2.3f, 0f), new Vector3(2.2f, 0.3f, 2.2f), steel, PrimitiveType.Cylinder);
		Part(transform4, "Gun shield", new Vector3(0f, 3.2f, 1.3f), new Vector3(2.4f, 1.7f, 0.25f), paint);
		Part(transform4, "Cannon breech", new Vector3(0f, 3.2f, 0.2f), new Vector3(0.75f, 0.7f, 1.5f), steel);
		Part(transform4, "Cannon barrel", new Vector3(0f, 3.3f, 2.7f), new Vector3(0.28f, 1.5f, 0.28f), black, PrimitiveType.Cylinder, collision: true, Quaternion.Euler(90f, 0f, 0f));
		for (int num3 = 0; num3 < 4; num3++)
		{
			Part(transform4, "Ammunition crate", new Vector3((float)((num3 % 2 != 0) ? 1 : (-1)) * 1.3f, 2.39f, -2.7f + (float)(num3 / 2) * 1.2f), new Vector3(0.8f, 0.8f, 1f), new Color(0.31f, 0.32f, 0.17f));
		}
		for (int num4 = 1; num4 < Wagons.Count; num4++)
		{
			AddGangway(num4);
		}
		foreach (Transform wheel in wheels)
		{
			Part(wheel, "Rotating wheel spoke", new Vector3(0f, (0f - Mathf.Sign(wheel.localPosition.x)) * 1.01f, 0f), new Vector3(0.78f, 0.025f, 0.055f), brass, PrimitiveType.Cube, collision: false);
			Part(wheel, "Rotating cross spoke", new Vector3(0f, (0f - Mathf.Sign(wheel.localPosition.x)) * 1.01f, 0f), new Vector3(0.055f, 0.025f, 0.78f), brass, PrimitiveType.Cube, collision: false);
		}
		for (int num5 = -1; num5 <= 1; num5 += 2)
		{
			GameObject obj2 = new GameObject("Working locomotive headlamp");
			obj2.transform.SetParent(transform, worldPositionStays: false);
			obj2.transform.localPosition = new Vector3((float)num5 * 0.95f, 3.5f, 6.5f);
			obj2.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
			Light light2 = obj2.AddComponent<Light>();
			light2.type = LightType.Spot;
			light2.range = 65f;
			light2.spotAngle = 40f;
			light2.color = new Color(1f, 0.88f, 0.66f);
			light2.intensity = 3f;
			light2.shadows = LightShadows.Soft;
			trainLights.Add(light2);
		}
		BuildEngineeredDetails();
		BuildBoardingRamps();
		foreach (Transform wagon in Wagons)
		{
			AddFloodlights(wagon);
		}
		DecorateCargo();
		if (!TrainCanyon.UseLegacyLook)
		{
			BuildTrackDust(transform4);
		}
		Part(transform4, "Anchored cannon pedestal", new Vector3(0f, 2.72f, 0.2f), new Vector3(0.65f, 0.35f, 0.65f), steel);
		Part(transform4, "Cannon recoil linkage", new Vector3(0f, 3.25f, 1f), new Vector3(0.48f, 0.4f, 0.7f), steel);
		for (int num6 = -1; num6 <= 1; num6 += 2)
		{
			Part(transform4, "Shield mounting bracket", new Vector3((float)num6 * 0.85f, 2.4f, 1.3f), new Vector3(0.12f, 0.8f, 0.14f), brass);
		}
		EngineerMaterials.Apply(Consist.gameObject);
		if (TrainCanyon.ProfiledRailway)
		{
			ApplyRailwayFinish(Consist.gameObject);
		}
		GameObject gameObject2 = new GameObject("Train engineer");
		gameObject2.transform.SetParent(base.transform);
		gameObject2.transform.position = EngineerSpawn;
		Player = gameObject2.AddComponent<PlayerController>();
		Player.Metal = 350;
		Player.Oil = 120;
		firstPerson = gameObject2.GetComponentInChildren<Camera>();
		firstPerson.backgroundColor = new Color(0.76f, 0.65f, 0.44f);
		firstPerson.clearFlags = CameraClearFlags.Color;
		GameBootstrap.BaseSpawn = gameObject2.transform.position;
		GameBootstrap.HasBaseSpawn = true;
		orbit = new GameObject("Train external camera").AddComponent<Camera>();
		orbit.transform.SetParent(base.transform);
		orbit.fieldOfView = 55f;
		orbit.nearClipPlane = 0.2f;
		orbit.farClipPlane = 1400f;
		orbit.backgroundColor = new Color(0.76f, 0.66f, 0.47f);
		orbit.clearFlags = CameraClearFlags.Color;
		VisualFx.EnablePostFx(orbit);
		SetView(external: false);
		InitCampaign();
		SetTractionNotch(0);
		base.gameObject.AddComponent<TrainSoundscape>();
	}

	private Transform Chassis(string name, float z, float length)
	{
		Transform transform = new GameObject(name).transform;
		transform.SetParent(Consist, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 0f, z);
		Part(transform, "Load-bearing chassis", new Vector3(0f, 1.2f, 0f), new Vector3(3.5f, 0.5f, length), steel);
		Part(transform, "Walkable steel deck", new Vector3(0f, 1.75f, 0f), new Vector3(4f, 0.3f, length), new Color(0.34f, 0.3f, 0.23f));
		if (TrainCanyon.DetailedRollingStock)
		{
			BuildRunningGear(transform, length);
		}
		for (int i = -1; i <= 1; i += 2)
		{
			Part(transform, "Longitudinal brass rim", new Vector3((float)i * 1.96f, 1.9f, 0f), new Vector3(0.12f, 0.13f, length), brass);
			for (int j = -1; j <= 1; j += 2)
			{
				if (i == -1)
				{
					Part(transform, "Suspension bogie", new Vector3(0f, 0.8f, (float)j * length * 0.32f), new Vector3(2.7f, 0.45f, 2f), black);
				}
				for (int k = -1; k <= 1; k += 2)
				{
					GameObject gameObject = Part(transform, "Steel wheel", new Vector3((float)i * 1.16f, 0.85f, (float)j * length * 0.32f + (float)k * 0.6f), new Vector3(1.1f, 0.13f, 1.1f), new Color(0.23f, 0.21f, 0.17f), PrimitiveType.Cylinder, collision: true, Quaternion.Euler(0f, 0f, 90f));
					wheels.Add(gameObject.transform);
					if (TrainCanyon.DetailedRollingStock)
					{
						InstallWheelProfile(gameObject);
					}
					Part(transform, "Wheel bearing cap", new Vector3((float)i * 1.34f, 0.85f, (float)j * length * 0.32f + (float)k * 0.6f), new Vector3(0.3f, 0.06f, 0.3f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(0f, 0f, 90f));
				}
			}
			for (int l = 0; l < 8; l++)
			{
				Part(transform, "Deck rivet", new Vector3((float)i * 1.93f, 1.99f, ((float)l - 3.5f) * length / 9f), new Vector3(0.12f, 0.06f, 0.12f), brass, PrimitiveType.Cylinder, collision: false);
			}
		}
		for (int m = -1; m <= 1; m += 2)
		{
			int num = DeckTileCount(length);
			for (int n = 0; n < num; n++)
			{
				float z2 = DeckTileZ(n, num);
				Part(transform, "Safety top rail", new Vector3((float)m * 1.96f, 2.94f, z2), new Vector3(0.07f, 0.07f, 0.9f), brass);
				if (n % 3 == 0 || n == num - 1)
				{
					Part(transform, "Safety handrail upright", new Vector3((float)m * 1.96f, 2.42f, z2), new Vector3(0.055f, 1f, 0.055f), brass);
				}
			}
			Part(transform, "Field repair doubler plate", new Vector3((float)m * 1.77f, 1.22f, (0f - length) * 0.22f), new Vector3(0.045f, 0.38f, 1.35f), new Color(0.33f, 0.29f, 0.22f), PrimitiveType.Cube, collision: false);
			Part(transform, "Sand on lower side sill", new Vector3((float)m * 1.78f, 1.03f, length * 0.1f), new Vector3(0.035f, 0.11f, length * 0.5f), new Color(0.43f, 0.34f, 0.22f), PrimitiveType.Cube, collision: false);
		}
		Part(transform, "Coupler", new Vector3(0f, 1.1f, (0f - length) * 0.5f - 0.55f), new Vector3(0.4f, 0.3f, 1f), black);
		return transform;
	}

	public void SetView(bool external)
	{
		if (!external)
		{
			evidenceView = false;
		}
		ExternalView = external;
		if (firstPerson != null)
		{
			firstPerson.enabled = !external;
		}
		if (orbit != null)
		{
			orbit.enabled = external;
		}
	}

	public void SetBrake(bool brake)
	{
		SetTractionNotch((!brake) ? 4 : 0);
	}

	private void Update()
	{
		FieldCliffAmbush.Tick(this);
		if (!GameRoot.IsPlaying)
		{
			return;
		}
		if (OnlineProtocol.Argument("-train-external") != null && Input.GetKeyDown(KeyCode.C))
		{
			SetView(!ExternalView);
		}
		UpdateLandscapeRegion();
		UpdateJunction();
		UpdateBrokenBridge();
		UpdateResistanceApproach();
		UpdateDesertLight();
		UpdateCabDisplay();
		float deltaTime = Time.deltaTime;
		TickCampaign(deltaTime);
		if (Ending || Won || GameRoot.BaseLost)
		{
			return;
		}
		UpdateDriver();
		UpdateBoardingRamps(deltaTime);
		if (!Throttle || RampsFullyStowed)
		{
			MoveTraction(deltaTime);
		}
		Vector3 position = Consist.position;
		RiderOnBoard = Player != null && Player.HasTrainSupport(Consist, RiderOnBoard);
		float z = SafeResistanceTravel(SafeBridgeTravel(Mathf.Max(0f, position.z + TravelVelocity * deltaTime)));
		Consist.position = new Vector3(position.x, position.y, z);
		Vector3 vector = Consist.position - position;
		Distance += vector.z;
		ObserveTrainAchievements(vector);
		if (RiderOnBoard)
		{
			Player.transform.position += RouteTravel(Player.transform.position, vector.z);
		}
		foreach (TrainThreat threat in threats)
		{
			if (threat != null)
			{
				threat.Carry(vector);
			}
		}
		AlignConsistToRoute();
		GameBootstrap.BaseSpawn = Consist.position + EngineerSpawn;
		wheelAngle += vector.z / 0.55f * 57.29578f;
		foreach (Transform wheel in wheels)
		{
			wheel.localRotation = Quaternion.Euler(wheelAngle, 0f, 90f);
		}
		UpdateMainRails();
		if (RiderOnBoard || vector != Vector3.zero)
		{
			Physics.SyncTransforms();
		}
		if (orbit != null)
		{
			orbit.transform.position = Consist.position + (evidenceView ? evidenceOffset : new Vector3(36f, 18f, 29f));
			orbit.transform.LookAt(Consist.position + (evidenceView ? evidenceAim : new Vector3(0f, 1.8f, -7f)));
		}
	}

	private void OnGUI()
	{
		DrawCampaignHud();
	}

	private void OnDestroy()
	{
		ReleaseRailVisuals();
		ReleaseBridgeMaterials();
		RestoreSky();
		if (Active == this)
		{
			Active = null;
		}
	}

	private void UpdateResistanceApproach()
	{
		if (!(Consist.position.z < 84480f) && !(Consist.position.z > 85150f) && resistanceBastion == null)
		{
			resistanceBastion = BuildResistanceBastion(85000f);
			if (Won)
			{
				FinaleGate.localPosition = new Vector3(0f, 7f, 0f);
				GateClosed = (LastWagonInside = true);
			}
		}
	}

	private float SafeResistanceTravel(float next)
	{
		if (Consist.position.z > 84945f || next <= 84945f)
		{
			return next;
		}
		if (!resistanceWaiting)
		{
			resistanceWaiting = true;
			Notify("Бастион Сопротивления · состав прибыл");
		}
		return StopAtTrackEnd(84945f);
	}

	private Transform BuildResistanceBastion(float gateZ)
	{
		Transform transform = new GameObject("Original resistance bastion / final rail sanctuary").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.position = new Vector3(0f, 0f, gateZ);
		Color color = new Color(0.32f, 0.3f, 0.25f);
		Color color2 = new Color(0.44f, 0.38f, 0.29f);
		Part(transform, "Fortress foundation", new Vector3(0f, -0.05f, 40f), new Vector3(150f, 0.4f, 160f), color);
		for (int i = -1; i <= 1; i += 2)
		{
			Armored(transform, "Bastion front curtain wall", new Vector3(i * 43, 7f, 0f), new Vector3(64f, 14f, 5f), color2, null, collision: true);
			Part(transform, "Fortress return wall", new Vector3(i * 73, 6f, 47f), new Vector3(5f, 12f, 100f), color);
			for (int j = 0; j < 7; j++)
			{
				Armored(transform, "Battered concrete buttress", new Vector3(i * (15 + j * 9), 5f, -3f), new Vector3(2.4f, 10f, 4f), color);
			}
			for (int k = 0; k < 16; k++)
			{
				Part(transform, "Rampart merlon", new Vector3(i * (13 + k * 4), 14.8f, 0f), new Vector3(2.2f, 1.6f, 5.4f), steel);
			}
			for (int l = 0; l < 2; l++)
			{
				float z = l * 66 - 5;
				Transform transform2 = new GameObject("Resistance artillery tower").transform;
				transform2.SetParent(transform, worldPositionStays: false);
				transform2.localPosition = new Vector3(i * 29, 0f, z);
				Armored(transform2, "Tower battered plinth", new Vector3(0f, 3.5f, 0f), new Vector3(15f, 7f, 15f), color);
				Armored(transform2, "Tower shaft", new Vector3(0f, 13f, 0f), new Vector3(11.5f, 19f, 11.5f), color2);
				Part(transform2, "Armored parapet floor", new Vector3(0f, 22.8f, 0f), new Vector3(15f, 0.8f, 15f), steel);
				for (int m = -1; m <= 1; m += 2)
				{
					for (int n = -1; n <= 1; n++)
					{
						Part(transform2, "Tower merlon", new Vector3((float)m * 6.6f, 24f, n * 5), new Vector3(1.2f, 2f, 2f), steel);
						Part(transform2, "Tower merlon", new Vector3(n * 5, 24f, (float)m * 6.6f), new Vector3(2f, 2f, 1.2f), steel);
					}
				}
				Part(transform2, "Turret anchored pedestal", new Vector3(0f, 23.4f, 0f), new Vector3(4f, 0.5f, 4f), steel, PrimitiveType.Cylinder);
				Armored(transform2, "Resistance armored turret", new Vector3(0f, 25f, 0f), new Vector3(6f, 2.8f, 5f), paint);
				for (int num = -1; num <= 1; num += 2)
				{
					Part(transform2, "Bastion twin cannon", new Vector3((float)num * 1.2f, 25f, -5.1f), new Vector3(0.5f, 3.5f, 0.5f), black, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
					Part(transform2, "Cannon muzzle collar", new Vector3((float)num * 1.2f, 25f, -8.5f), new Vector3(0.75f, 0.35f, 0.75f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
				}
				for (int num2 = 0; num2 < 3; num2++)
				{
					Part(transform2, "Defended observation slit", new Vector3((num2 - 1) * 3, 16f, -5.85f), new Vector3(1.7f, 0.4f, 0.08f), black, PrimitiveType.Cube, collision: false);
				}
				Part(transform2, "Searchlight anchored mast", new Vector3(i * 4, 25f, 2f), new Vector3(0.16f, 5f, 0.16f), steel);
				Part(transform2, "Searchlight head", new Vector3(i * 4, 27.5f, 2f), new Vector3(1.2f, 0.8f, 1f), brass, PrimitiveType.Cube, collision: false);
			}
			Part(transform, "Grounded gate guide mast", new Vector3((float)i * 9.8f, 16f, 0f), new Vector3(1f, 32f, 2.2f), steel);
			Part(transform, "Gate captive guide rail", new Vector3((float)i * 9.25f, 16f, -1.25f), new Vector3(0.3f, 31f, 0.4f), brass);
			Part(transform, "Gate reinforced jamb", new Vector3((float)i * 10.5f, 8f, 0f), new Vector3(3f, 16f, 5f), steel);
			Part(transform, "Gate hydraulic ram", new Vector3((float)i * 10.5f, 13f, -2.8f), new Vector3(0.45f, 6f, 0.45f), brass, PrimitiveType.Cylinder, collision: false);
			Part(transform, "Gate amber warning beacon", new Vector3(i * 11, 15.8f, -3f), new Vector3(0.65f, 0.65f, 0.65f), new Color(1f, 0.65f, 0.12f), PrimitiveType.Sphere, collision: false);
			Part(transform, "Depot side wall", new Vector3(i * 12, 6f, 53f), new Vector3(1.4f, 12f, 104f), color);
			for (int num3 = 0; num3 < 10; num3++)
			{
				Part(transform, "Depot external frame", new Vector3((float)i * 12.8f, 6f, 8 + num3 * 10), new Vector3(0.5f, 12f, 0.7f), steel);
			}
		}
		Part(transform, "Gate guide frame crossbeam", new Vector3(0f, 32.3f, 0f), new Vector3(22f, 0.8f, 3f), steel);
		Part(transform, "Massive gate lintel", new Vector3(0f, 16f, 0f), new Vector3(25f, 3f, 6f), steel);
		Part(transform, "Depot armored roof", new Vector3(0f, 12.4f, 53f), new Vector3(26f, 0.8f, 104f), paint);
		for (int num4 = -1; num4 <= 1; num4 += 2)
		{
			Part(transform, "Rail into sanctuary", new Vector3((float)num4 * 1.1f, 0.18f, 42f), new Vector3(0.16f, 0.25f, 130f), steel);
		}
		Transform transform3 = new GameObject("Resistance depot nameplate").transform;
		transform3.SetParent(transform, worldPositionStays: false);
		transform3.localPosition = new Vector3(0f, 16.1f, -3.1f);
		TextMesh textMesh = transform3.gameObject.AddComponent<TextMesh>();
		textMesh.font = ResourcesFont();
		textMesh.text = "СОПРОТИВЛЕНИЕ · БАСТИОН 07";
		textMesh.fontSize = 80;
		textMesh.characterSize = 0.12f;
		textMesh.anchor = TextAnchor.MiddleCenter;
		textMesh.color = new Color(1f, 0.77f, 0.36f);
		if (textMesh.font != null)
		{
			transform3.GetComponent<MeshRenderer>().sharedMaterial = textMesh.font.material;
		}
		FinaleGate = Part(transform, "Massive hermetic gate", new Vector3(0f, 23f, 0f), new Vector3(18f, 14f, 1.6f), steel).transform;
		for (int num5 = 0; num5 < 7; num5++)
		{
			Part(FinaleGate, "Gate reinforcement rib", new Vector3(0f, (float)(num5 - 3) * 0.125f, -0.57f), new Vector3(0.98f, 0.035f, 0.18f), brass, PrimitiveType.Cube, collision: false);
		}
		EngineerMaterials.Apply(transform.gameObject);
		return transform;
	}

	private Font ResourcesFont()
	{
		return UnityEngine.Resources.Load<Font>("gamefont");
	}

	private void BuildBoardingRamps()
	{
		for (int i = 0; i < boardingRamps.Length; i++)
		{
			GameObject gameObject = Part(Wagons[0], "Boarding ramp", Vector3.zero, Vector3.one, steel);
			boardingRamps[i] = gameObject.transform;
			boardingSurfaces[i] = gameObject.GetComponent<BoxCollider>();
			for (int j = 0; j < 8; j++)
			{
				Part(gameObject.transform, "Brass anti-slip tread", new Vector3(0f, 0.54f, ((float)j - 3.5f) * 0.12f), new Vector3(0.92f, 0.13f, 0.038f), brass, PrimitiveType.Cube, collision: false);
			}
			gameObject.SetActive(value: false);
		}
	}

	private void UpdateBoardingRamps(float dt, bool allowDeployment = true)
	{
		bool flag = allowDeployment && TractionNotch == 0 && Speed < 0.05f;
		if (flag)
		{
			Speed = 0f;
		}
		for (int i = 0; i < boardingRamps.Length; i++)
		{
			Transform transform = boardingRamps[i];
			if (!(transform == null))
			{
				float num = ((i != 0) ? 1 : (-1));
				Vector3 vector = new Vector3(num * 0.82f, 1.85f, -8.25f);
				Vector3 vector2 = new Vector3(num * 5.3f, 0f, -8.25f);
				if (flag && !rampGroundChecked)
				{
					rampLanding[i] = FindRampGround(transform.parent, vector2);
				}
				float target = ((flag && float.IsFinite(rampLanding[i])) ? 1 : 0);
				float num2 = (rampDeployment[i] = Mathf.MoveTowards(rampDeployment[i], target, dt * 2.7f));
				transform.gameObject.SetActive(num2 > 0f);
				boardingSurfaces[i].enabled = flag && num2 > 0.98f;
				if (!(num2 <= 0f))
				{
					vector2.y = rampLanding[i];
					Vector3 vector3 = Vector3.Lerp(new Vector3(num * 1.1f, 3f, vector.z), vector2, Mathf.SmoothStep(0f, 1f, num2));
					Vector3 forward = vector3 - vector;
					transform.localPosition = (vector + vector3) * 0.5f;
					transform.localRotation = Quaternion.LookRotation(forward);
					transform.localScale = new Vector3(2.6f, 0.18f, forward.magnitude);
				}
			}
		}
		rampGroundChecked = flag;
	}

	private float FindRampGround(Transform car, Vector3 local)
	{
		int num = Physics.RaycastNonAlloc(car.TransformPoint(local) + Vector3.up * 4f, Vector3.down, rampHits, 5.1f, -5, QueryTriggerInteraction.Ignore);
		float num2 = float.NegativeInfinity;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = rampHits[i];
			if (!raycastHit.transform.IsChildOf(Consist) && !(raycastHit.transform.GetComponentInParent<PlayerController>() != null) && !(raycastHit.transform.GetComponentInParent<Zombie>() != null) && !(raycastHit.normal.y < 0.65f))
			{
				num2 = Mathf.Max(num2, car.InverseTransformPoint(raycastHit.point).y);
			}
		}
		if (!float.IsFinite(num2) || !(num2 <= 1.65f))
		{
			return float.NaN;
		}
		return num2 + 0.12f;
	}

	private static float BridgeRouteX(float z)
	{
		float a = Mathf.InverseLerp(18140f, 18245f, z);
		float b = Mathf.InverseLerp(18437f, 18331f, z);
		return 66f * Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
	}

	internal static float BridgeRidgeSetback(float z)
	{
		return 26f * Mathf.SmoothStep(0f, 1f, 1f - Mathf.InverseLerp(135f, 270f, Mathf.Abs(z - 18288f)));
	}

	private static float BridgeSafeStationPosition(float z)
	{
		if (z >= 18060f && z <= 18577f)
		{
			return 18578f;
		}
		if (!(z >= 84770f) || !(z <= 85180f))
		{
			return z;
		}
		return 85181f;
	}

	private float SafeBridgeTravel(float next)
	{
		float z = Consist.position.z;
		if (ReverseTravel && next <= 0f)
		{
			return StopAtTrackEnd(0f);
		}
		if (bridgeBypass)
		{
			return next;
		}
		if (z <= 18236f && next > 18236f)
		{
			bridgeDiscovered = true;
			Achievements.Unlock("train-bridge");
			RefreshBridgeSignal();
			Notify("Мост разрушен · X — задний ход. У стрелки: J — объезд");
			return StopAtTrackEnd(18236f);
		}
		float num = 18358f;
		if (z >= num && next < num)
		{
			Notify("Позади разрушенный мост · остановитесь");
			return StopAtTrackEnd(num);
		}
		return next;
	}

	private float StopAtTrackEnd(float position)
	{
		SetTractionNotch(0);
		Speed = 0f;
		return position;
	}

	private void BuildBridgeTerrain()
	{
		GroundSection("Desert approach", -1500f, 1500f, -10000f, 18240f);
		GroundSection("Desert beyond ravine", -1500f, 1500f, 18336f, 200000f);
		GroundSection("Western ravine shelf", -1500f, -75f, 18240f, 18336f);
		GroundSection("Eastern bypass shelf", 63f, 1500f, 18240f, 18336f);
	}

	private void GroundSection(string name, float x0, float x1, float z0, float z1)
	{
		EngineerMaterials.Ground(Part(base.transform, name, new Vector3((x0 + x1) * 0.5f, -0.7f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), new Color(0.64f, 0.43f, 0.22f)), meshUv: false);
	}

	private void BuildMainRails()
	{
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 2; j++)
			{
				mainRails[i, j] = Part(track, "Steel railway rail", Vector3.zero, Vector3.one, steel).transform;
			}
		}
		for (int k = 0; k < mainSleepers.Length; k++)
		{
			mainSleepers[k] = Part(track, "Rail sleeper", new Vector3(0f, -0.05f, k * 3 - 300), new Vector3(3.1f, 0.25f, 0.34f), new Color(0.24f, 0.19f, 0.13f)).transform;
		}
		if (TrainCanyon.ProfiledRailway)
		{
			BuildRailVisuals();
		}
	}

	private void UpdateMainRails()
	{
		float num = Mathf.Floor(Consist.position.z / 150f) * 150f;
		if (num != lastRailOrigin)
		{
			lastRailOrigin = num;
			track.position = new Vector3(0f, 0f, num);
			MainRailSpan(0, num - 300f, Mathf.Min(num + 300f, 18257f), num);
			MainRailSpan(1, Mathf.Max(num - 300f, 18319f), num + 300f, num);
			RefreshRailSleepers(num);
			Transform[] array = mainSleepers;
			foreach (Transform transform in array)
			{
				float num2 = num + transform.localPosition.z;
				transform.gameObject.SetActive(num2 < 18257f || num2 > 18319f);
			}
		}
	}

	private void MainRailSpan(int span, float start, float end, float origin)
	{
		for (int i = 0; i < 2; i++)
		{
			Transform transform = mainRails[span, i];
			transform.gameObject.SetActive(end > start);
			if (!(end <= start))
			{
				transform.localPosition = new Vector3((i == 0) ? (-1.1f) : 1.1f, 0.17f, (start + end) * 0.5f - origin);
				transform.localScale = new Vector3(0.16f, 0.25f, end - start);
			}
		}
	}

	private void UpdateBrokenBridge()
	{
		bool flag = Mathf.Abs(Consist.position.z - 18257f) < 500f || (Player != null && Mathf.Abs(Player.transform.position.z - 18257f) < 300f);
		if (bridgeScene == null && flag)
		{
			BuildBrokenBridge();
		}
		if (bridgeScene != null && bridgeScene.gameObject.activeSelf != flag)
		{
			bridgeScene.gameObject.SetActive(flag);
		}
		if (!bridgeWarning && !bridgeBypass && Consist.position.z >= 18185f && Consist.position.z <= 18236f)
		{
			bridgeWarning = true;
			Notify("Впереди разрушенный мост · сбросьте скорость");
		}
		else if (!flag)
		{
			bridgeWarning = false;
		}
	}

	private void BuildBrokenBridge()
	{
		bridgeScene = new GameObject("Collapsed railway bridge at 18257 m").transform;
		bridgeScene.SetParent(base.transform, worldPositionStays: false);
		bridgeScene.localPosition = new Vector3(0f, 0f, 18257f);
		float num = 62f;
		Color color = new Color(0.82f, 0.65f, 0.47f);
		Color color2 = new Color(0.3f, 0.205f, 0.135f);
		Color color3 = new Color(0.57f, 0.49f, 0.39f);
		float x = 104f;
		float x2 = -6f;
		EngineerMaterials.Ground(Part(bridgeScene, "Ravine bed", new Vector3(x2, -38.7f, num * 0.5f), new Vector3(x, 1.4f, num), new Color(0.42f, 0.285f, 0.195f)), meshUv: false);
		CliffWall(new Vector3(-58f, 0f, 0f), new Vector3(46f, 0f, 0f), color);
		CliffWall(new Vector3(46f, 0f, num), new Vector3(-58f, 0f, num), color);
		CliffWall(new Vector3(-58f, 0f, num), new Vector3(-58f, 0f, 0f), color);
		CliffWall(new Vector3(46f, 0f, 0f), new Vector3(46f, 0f, num), color);
		float[] array = new float[2] { 0f, num };
		foreach (float num2 in array)
		{
			float num3 = ((num2 == 0f) ? 1 : (-1));
			Part(bridgeScene, "Stone bridge abutment", new Vector3(0f, -9f, num2 + num3 * 0.7f), new Vector3(10f, 18f, 3.2f), color3);
			Part(bridgeScene, "Fractured bridge approach deck", new Vector3(0f, -0.5f, num2 + num3 * 3.4f), new Vector3(7.7f, 0.8f, 7.2f), color3);
			for (int j = -1; j <= 1; j += 2)
			{
				Beam("Riveted bridge top chord", new Vector3((float)j * 3.65f, 3.1f, num2), new Vector3((float)j * 3.3f, 2.15f, num2 + num3 * 10f), 0.31f, color2);
				Beam("Broken lower truss", new Vector3((float)j * 3.65f, -1.3f, num2), new Vector3((float)j * 3.4f, -4.9f, num2 + num3 * 12f), 0.34f, color2);
				for (int k = 0; k < 3; k++)
				{
					float num4 = num2 + num3 * (float)k * 3.1f;
					Beam("Riveted diagonal lattice", new Vector3((float)j * 3.6f, -1.35f, num4), new Vector3((float)j * 3.45f, 2.85f - (float)k * 0.28f, num4 + num3 * 3.1f), 0.23f, color2);
				}
				Beam("Twisted dangling rail", new Vector3((float)j * 1.1f, 0.19f, num2 - 0.1f * num3), new Vector3((float)j * 1.45f, -2.6f, num2 + num3 * 11f), 0.17f, steel);
			}
			for (int l = 0; l < 4; l++)
			{
				Part(bridgeScene, "Bridge hardwood tie", new Vector3(0f, -0.06f, num2 + num3 * (0.7f + (float)l * 1.4f)), new Vector3(3.1f, 0.2f, 0.31f), new Color(0.3f, 0.19f, 0.12f), PrimitiveType.Cube, collision: false);
			}
		}
		for (int m = 0; m < 2; m++)
		{
			float num5 = 17 + m * 28;
			Part(bridgeScene, "Damaged concrete pier", new Vector3(0f, -25f, num5), new Vector3(4.8f, 26f, 5.6f), color3);
			Part(bridgeScene, "Chipped pier capital", new Vector3(0f, -13f, num5 + 0.45f), new Vector3(6.8f, 2.4f, 4.4f), color3, PrimitiveType.Cube, collision: true, Quaternion.Euler((m == 0) ? 6 : (-7), 0f, 8f));
		}
		Beam("Fallen bridge span", new Vector3(-18f, -36.5f, 21f), new Vector3(14f, -32.5f, 44f), 0.62f, color2);
		Beam("Fallen opposite girder", new Vector3(-15f, -37.3f, 26f), new Vector3(17f, -34f, 49f), 0.56f, color2);
		System.Random random = new System.Random(18257);
		for (int n = 0; n < 56; n++)
		{
			float x3 = Mathf.Lerp(-26f, 28f, (float)random.NextDouble());
			float z = Mathf.Lerp(10f, num - 10f, (float)random.NextDouble());
			float num6 = Mathf.Lerp(0.38f, 2.35f, (float)random.NextDouble());
			Part(bridgeScene, (n % 4 == 0) ? "Fallen track fragment" : "Bridge rubble", new Vector3(x3, -38f + num6 * 0.3f, z), new Vector3(num6 * ((n % 4 == 0) ? 2.9f : 1.45f), num6 * 0.64f, num6), (n % 4 == 0) ? color2 : ((n % 3 == 0) ? color3 : color), PrimitiveType.Cube, collision: true, Quaternion.Euler(n * 19 % 39, n * 137 % 360, n * 13 % 47));
		}
		for (int num7 = 0; num7 < 26; num7++)
		{
			float t = (float)num7 / 25f;
			float num8 = Mathf.Lerp(1f, 6.5f, (float)random.NextDouble());
			float x4 = Mathf.Lerp(-48f, 36f, t);
			float z2 = ((num7 % 2 == 0) ? (7f + Mathf.Sin((float)num7 * 1.7f) * 4f) : (num - 8f + Mathf.Sin((float)num7 * 1.8f) * 5f));
			Armored(bridgeScene, "Loose fractured bedrock", new Vector3(x4, -38f + num8 * 0.2f, z2), new Vector3(num8 * 1.6f, num8 * 0.65f, num8), color, Quaternion.Euler(num7 * 23 % 37, num7 * 53 % 360, num7 * 37 % 42), collision: true);
		}
		BuildBridgeBypass();
		Part(bridgeScene, "Broken bridge warning board", new Vector3(-3.5f, 2.2f, -28f), new Vector3(4.4f, 1.05f, 0.22f), new Color(0.35f, 0.105f, 0.055f));
		Mark(bridgeScene, "МОСТ РАЗРУШЕН", new Vector3(-3.5f, 2.2f, -28.14f), 0.11f);
	}

	private void Beam(string name, Vector3 a, Vector3 b, float section, Color color)
	{
		Vector3 forward = b - a;
		Part(bridgeScene, name, (a + b) * 0.5f, new Vector3(section, section, forward.magnitude), color, PrimitiveType.Cube, collision: false, Quaternion.LookRotation(forward));
	}

	private void CliffWall(Vector3 start, Vector3 end, Color color)
	{
		Vector3[] array = new Vector3[290];
		Vector2[] array2 = new Vector2[array.Length];
		int[] array3 = new int[1344];
		int[] array4 = new int[168];
		Vector3 vector = new Vector3(-6f, 0f, 31f);
		Vector3 vector2 = new Vector3(46f - vector.x, 1f, vector.z);
		for (int i = 0; i <= 9; i++)
		{
			for (int j = 0; j <= 28; j++)
			{
				float num = (float)j / 28f;
				float num2 = Mathf.Max(0f, ((float)i - 1f) / 8f);
				Vector3 vector3 = Vector3.Lerp(start, end, num);
				Vector3 vector4 = vector3 - vector;
				float num3 = vector4.x / vector2.x;
				float num4 = vector4.z / vector2.z;
				float b = Mathf.Pow(Mathf.Pow(Mathf.Abs(num3), 4f) + Mathf.Pow(Mathf.Abs(num4), 4f), -0.25f);
				float num5 = Mathf.PerlinNoise(vector3.x * 0.102f + 61f, vector3.z * 0.13f + 39f) - 0.5f;
				float num6 = Mathf.SmoothStep(0f, 1f, Mathf.Abs(vector3.x) / 13f);
				Vector3 vector5 = vector + vector4 * Mathf.Lerp(1f, b, num6) + vector4.normalized * (num5 * 11f * num6);
				int num7 = i * 29 + j;
				float num8 = Mathf.Sin(num2 * 17f + num5 * 3f) * Mathf.Min(num2 * 10f, 1.6f);
				array[num7] = ((i == 0) ? (vector + new Vector3(num3 * (vector2.x + 17f), -0.2f, num4 * (vector2.z + 17f))) : (vector5 - vector4.normalized * (num2 * (8f + num5 * 12f) + num8) + Vector3.up * Mathf.Lerp(-0.2f, -38f, num2)));
				array2[num7] = new Vector2(num * Vector3.Distance(start, end) * 0.17f, (i == 0) ? (-1f) : (num2 * 9f));
			}
		}
		for (int k = 0; k < 9; k++)
		{
			for (int l = 0; l < 28; l++)
			{
				int num9 = k * 29 + l;
				int num10 = num9 + 1;
				int num11 = num9 + 28 + 1;
				int[] obj = ((k == 0) ? array4 : array3);
				int num12 = (((k != 0) ? (k - 1) : 0) * 28 + l) * 6;
				obj[num12] = num9;
				obj[num12 + 1] = num11;
				obj[num12 + 2] = num10;
				obj[num12 + 3] = num10;
				obj[num12 + 4] = num11;
				obj[num12 + 5] = num11 + 1;
			}
		}
		GameObject gameObject = new GameObject("Layered ravine wall");
		gameObject.transform.SetParent(bridgeScene, worldPositionStays: false);
		Mesh mesh = new Mesh
		{
			name = "Fractured sandstone wall",
			vertices = array,
			uv = array2,
			subMeshCount = 2
		};
		mesh.SetTriangles(array3, 0);
		mesh.SetTriangles(array4, 1);
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterials = new Material[2]
		{
			BridgeRockMaterial(color),
			BridgeSandMaterial()
		};
		gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
	}

	private Material BridgeSandMaterial()
	{
		if (bridgeSandMaterial != null)
		{
			return bridgeSandMaterial;
		}
		bridgeSandMaterial = new Material(BridgeRockMaterial(new Color(0.82f, 0.65f, 0.47f)))
		{
			color = Color.white
		};
		string path = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-desert-ground.png");
		if (File.Exists(path))
		{
			bridgeSandTexture = new Texture2D(2, 2);
			if (bridgeSandTexture.LoadImage(File.ReadAllBytes(path)))
			{
				bridgeSandMaterial.mainTexture = bridgeSandTexture;
			}
		}
		return bridgeSandMaterial;
	}

	private Material BridgeRockMaterial(Color color)
	{
		if (bridgeRockMaterial != null)
		{
			return bridgeRockMaterial;
		}
		bridgeRockMaterial = new Material(Shader.Find("Standard") ?? GameBootstrap.LineShader())
		{
			color = color
		};
		string path = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-canyon-sandstone.png");
		if (File.Exists(path))
		{
			bridgeRockTexture = new Texture2D(2, 2);
			if (bridgeRockTexture.LoadImage(File.ReadAllBytes(path)))
			{
				bridgeRockMaterial.mainTexture = bridgeRockTexture;
			}
		}
		return bridgeRockMaterial;
	}

	private void ReleaseBridgeMaterials()
	{
		if (bridgeRockMaterial != null)
		{
			UnityEngine.Object.Destroy(bridgeRockMaterial);
		}
		if (bridgeRockTexture != null)
		{
			UnityEngine.Object.Destroy(bridgeRockTexture);
		}
		if (bridgeSandMaterial != null)
		{
			UnityEngine.Object.Destroy(bridgeSandMaterial);
		}
		if (bridgeSandTexture != null)
		{
			UnityEngine.Object.Destroy(bridgeSandTexture);
		}
		if (bridgeScene != null)
		{
			MeshCollider[] componentsInChildren = bridgeScene.GetComponentsInChildren<MeshCollider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				UnityEngine.Object.Destroy(componentsInChildren[i].sharedMesh);
			}
		}
	}

	private void BuildBridgeBypass()
	{
		for (float num = 18140f; num < 18437f; num += 3f)
		{
			float z = num - 18257f;
			float num2 = Mathf.Min(num + 3f, 18437f) - 18257f;
			Vector3 vector = new Vector3(BridgeRouteX(num), 0.17f, z);
			Vector3 vector2 = new Vector3(BridgeRouteX(num2 + 18257f), 0.17f, num2);
			Vector3 vector3 = vector2 - vector;
			Vector3 normalized = Vector3.Cross(Vector3.up, vector3).normalized;
			Vector3 vector4 = (vector + vector2) * 0.5f;
			Quaternion value = Quaternion.LookRotation(vector3);
			for (int i = -1; i <= 1; i += 2)
			{
				Part(bridgeScene, "Ravine bypass rail", vector4 + normalized * i * 1.1f, new Vector3(0.15f, 0.22f, vector3.magnitude + 0.09f), steel, PrimitiveType.Cube, collision: true, value);
			}
			Part(bridgeScene, "Ravine bypass sleeper", vector4 - Vector3.up * 0.2f, new Vector3(3f, 0.2f, 0.35f), paint, PrimitiveType.Cube, collision: false, value);
		}
		Vector3 vector5 = new Vector3(-2.8f, 1.4f, -149f);
		Part(bridgeScene, "Bridge junction signal mast", vector5, new Vector3(0.18f, 3f, 0.21f), steel);
		bridgeSignal = Mark(bridgeScene, "", vector5 + new Vector3(0f, 1.37f, -0.16f), 0.09f);
		bridgeBlade = Part(bridgeScene, "Physical switch blade", new Vector3(0.85f, 0.18f, -113f), new Vector3(0.12f, 0.15f, 8f), brass, PrimitiveType.Cube, collision: false).transform;
		RefreshBridgeSignal();
	}

	private void RefreshBridgeSignal()
	{
		if (!(bridgeSignal == null))
		{
			bridgeSignal.text = (bridgeBypass ? "ОБЪЕЗД · J" : (bridgeDiscovered ? "МОСТ · J" : "ГЛАВНЫЙ ПУТЬ"));
			bridgeSignal.color = (bridgeBypass ? new Color(0.47f, 1f, 0.39f) : new Color(1f, 0.37f, 0.18f));
			bridgeBlade.localRotation = Quaternion.Euler(0f, bridgeBypass ? 9 : 0, 0f);
		}
	}

	private void BuildCabInterior(Transform loco)
	{
		Part(loco, "Raised cab floor", new Vector3(0f, 2.2f, -5f), new Vector3(3.55f, 0.3f, 2.8f), steel);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(loco, "Cab lower side", new Vector3((float)i * 1.79f, 2.75f, -5f), new Vector3(0.14f, 1.5f, 2.7f), paint);
			for (int j = -1; j <= 1; j += 2)
			{
				Part(loco, "Cab structural window post", new Vector3((float)i * 1.79f, 4.1f, -5f + (float)j * 1.28f), new Vector3(0.14f, 2.45f, 0.16f), steel);
			}
			Part(loco, "Cab rear wall beside doorway", new Vector3((float)i * 1.2f, 3.5f, -6.35f), new Vector3(1.2f, 3.3f, 0.16f), paint);
			Part(loco, "Cab window lower rail", new Vector3((float)i * 1.79f, 3.53f, -5f), new Vector3(0.16f, 0.13f, 2.7f), brass);
		}
		Part(loco, "Cab door header", new Vector3(0f, 4.98f, -6.35f), new Vector3(1.3f, 0.62f, 0.16f), steel);
		Part(loco, "Cab front lower wall", new Vector3(0f, 2.75f, -3.65f), new Vector3(3.6f, 1.5f, 0.16f), paint);
		Part(loco, "Cab windshield upper frame", new Vector3(0f, 4.98f, -3.65f), new Vector3(3.6f, 0.62f, 0.16f), steel);
		Part(loco, "Windshield centre pillar", new Vector3(0f, 4.15f, -3.65f), new Vector3(0.08f, 1.25f, 0.17f), steel);
		Part(loco, "Cab access step one", new Vector3(0f, 1.98f, -6.8f), new Vector3(1.1f, 0.16f, 0.32f), brass);
		Part(loco, "Cab access step two", new Vector3(0f, 2.14f, -6.52f), new Vector3(1.1f, 0.16f, 0.32f), brass);
		Part(loco, "Instrument console", new Vector3(0f, 2.85f, -4.05f), new Vector3(2.5f, 1.2f, 0.7f), steel);
		Part(loco, "Amber gauge panel", new Vector3(0f, 3.35f, -4.42f), new Vector3(1.45f, 0.42f, 0.05f), black, PrimitiveType.Cube, collision: false);
		GameObject gameObject = new GameObject("Live battery dashboard text");
		gameObject.transform.SetParent(loco, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 3.35f, -4.46f);
		cabReadout = gameObject.AddComponent<TextMesh>();
		cabReadout.font = UnityEngine.Resources.Load<Font>("gamefont");
		cabReadout.fontSize = 40;
		cabReadout.characterSize = 0.022f;
		cabReadout.anchor = TextAnchor.MiddleCenter;
		cabReadout.alignment = TextAlignment.Center;
		cabReadout.color = new Color(1f, 0.73f, 0.3f);
		if (cabReadout.font != null)
		{
			gameObject.GetComponent<MeshRenderer>().sharedMaterial = cabReadout.font.material;
		}
		for (int k = 0; k < 3; k++)
		{
			Part(loco, "Mechanical driver control", new Vector3((float)(k - 1) * 0.5f, 3.53f, -4.25f), new Vector3(0.08f, 0.24f, 0.08f), brass, PrimitiveType.Cylinder);
		}
	}

	private void UpdateCabDisplay()
	{
		if (cabReadout != null && Time.unscaledTime > nextReadout)
		{
			nextReadout = Time.unscaledTime + 0.2f;
			cabReadout.text = $"АКБ {EngineCharge:0000} Wh\nРЕЗЕРВ {ReserveCharge:0000}\nТЯГА {TractionNotch}/4 · {Speed * 3.6f:0} км/ч";
		}
	}

	public int Resource(TrainResource r)
	{
		return Resources[(int)r];
	}

	internal int GenerationScale(int quantity)
	{
		return Mathf.RoundToInt((float)quantity * (1f + (float)WavesSpawned * 0.16f));
	}

	internal int AddTrainMetal(int delta)
	{
		int num = Resource(TrainResource.Metal);
		Resources[0] = ((delta < 0) ? Mathf.Max(0, num + delta) : Mathf.Max(num, Mathf.Min(num + delta, MetalCapacity)));
		if (Player != null)
		{
			Player.Metal = Resource(TrainResource.Metal);
		}
		return Resource(TrainResource.Metal) - num;
	}

	public void InitCampaign()
	{
		Resources = new int[24]
		{
			350, 60, 30, 3, 2, 4, 2, 8, 80, 24,
			24, 12, 600, 180, 100, 60, 50, 40, 30, 24,
			18, 12, 0, 3
		};
		Installed.AddRange(new int[5] { 20, 30, 40, 59, 60 });
		Recalculate();
		AttachGun(Wagons[3], 10, new Vector3(0f, 3.2f, 0.2f), makeVisual: true);
		int[] array = new int[4] { 20, 30, 40, 60 };
		for (int i = 0; i < 4; i++)
		{
			MountItem(DeathTrainCatalogue.Items[array[i]], (i < 3) ? i : 4, Wagons[1 + i / 2], new Vector3(-1.39f, 4.06f, -3.3f + (float)(i % 2) * 1.1f));
		}
		for (int j = 0; j < 3; j++)
		{
			stations.Add(new TrainStation());
		}
		UpdateStations();
	}

	private void Recalculate()
	{
		MaxTrainHealth = Engine.Hull;
		MaxReserve = 400f;
		solarRate = (generatorRate = (transferRate = (storageBonus = 0f)));
		armor = Engine.Armor;
		electricalEfficiency = 1f;
		windGenerators = 0;
		for (int i = 0; i < Installed.Count; i++)
		{
			if (!StarterEquipmentCoupled(i))
			{
				continue;
			}
			int num = Installed[i];
			TrainItem trainItem = DeathTrainCatalogue.Items[num];
			switch (trainItem.Family)
			{
			case 0:
				MaxTrainHealth += trainItem.Tier * 35;
				armor += (float)trainItem.Tier * 0.013f;
				break;
			case 1:
				MaxReserve += trainItem.Tier * 150;
				break;
			case 2:
				solarRate += (float)trainItem.Tier * 0.55f;
				break;
			case 3:
				transferRate += trainItem.Tier * 2;
				break;
			case 4:
				if (num == 82)
				{
					windGenerators++;
				}
				else
				{
					generatorRate += trainItem.Tier * 3;
				}
				break;
			case 6:
				electricalEfficiency += (float)trainItem.Tier * 0.03f;
				break;
			case 7:
				storageBonus += trainItem.Tier * 25;
				break;
			}
		}
		armor = Mathf.Min(0.8f, armor);
		electricalEfficiency = Mathf.Min(1.9f, electricalEfficiency);
	}

	private void Notify(string message)
	{
		notice = message;
		noticeUntil = Time.unscaledTime + 4f;
	}

	public void ToggleInventory(bool resources = false)
	{
		resourceView = resources;
		consistView = false;
		panelOpen = !panelOpen;
		inventoryScroll = Vector2.zero;
		Cursor.lockState = ((!panelOpen) ? CursorLockMode.Locked : CursorLockMode.None);
		Cursor.visible = panelOpen;
	}

	public void CloseInventory()
	{
		qSuppressed = SharedGameInput.ConstructionHeld;
		qCatalogue = false;
		panelOpen = false;
		consistView = false;
		Cursor.lockState = CursorLockMode.Locked;
		Cursor.visible = false;
	}

	private int MetalPrice(TrainItem item)
	{
		return global::WaveBuildPrice.Scale(item.MetalCost, Day);
	}

	private int WirePrice(TrainItem item)
	{
		return global::WaveBuildPrice.Scale(item.WireCost, Day);
	}

	public string InstallBlockReason(int id)
	{
		if (id < 0 || id >= DeathTrainCatalogue.Items.Length)
		{
			return "Нет такого предмета";
		}
		TrainItem trainItem = DeathTrainCatalogue.Items[id];
		List<string> list = new List<string>();
		int num = MetalPrice(trainItem);
		int num2 = WirePrice(trainItem);
		if (Resource(TrainResource.Metal) < num)
		{
			list.Add($"металл {Resource(TrainResource.Metal)}/{num}");
		}
		if (Resource(TrainResource.Wire) < num2)
		{
			list.Add($"провода {Resource(TrainResource.Wire)}/{num2}");
		}
		int num3 = ((trainItem.Component != TrainResource.Metal) ? ((trainItem.Family != 5) ? 1 : 5) : 0);
		if (Resource(trainItem.Component) < num3)
		{
			list.Add($"{DeathTrainCatalogue.ResourceNames[(int)trainItem.Component]} {Resource(trainItem.Component)}/{num3}");
		}
		return string.Join(" · ", list);
	}

	public bool CanInstall(int id)
	{
		return InstallBlockReason(id).Length == 0;
	}

	public bool Install(int id, Transform selectedCar = null, Vector3? selectedPosition = null, float selectedYaw = 0f)
	{
		if (id < 0 || id >= DeathTrainCatalogue.Items.Length)
		{
			return false;
		}
		TrainItem trainItem = DeathTrainCatalogue.Items[id];
		int num = ((trainItem.Component != TrainResource.Metal) ? ((trainItem.Family != 5) ? 1 : 5) : 0);
		int num2 = MetalPrice(trainItem);
		int num3 = WirePrice(trainItem);
		if (Resource(TrainResource.Metal) < num2 || Resource(TrainResource.Wire) < num3 || Resource(trainItem.Component) < num)
		{
			Notify("Недостаточно ресурсов для установки");
			return false;
		}
		Transform car = selectedCar;
		Vector3 position;
		if (car == null)
		{
			if (!FindFreeEquipmentMount(out car, out position, id))
			{
				Notify("Нет свободного безопасного крепления");
				return false;
			}
		}
		else
		{
			position = selectedPosition ?? Vector3.zero;
		}
		if ((selectedCar != null || DeathTrainCatalogue.IsShield(id)) && !ResolveMount(id, car, position, out position))
		{
			Notify("Предмету нужна опора; проход должен оставаться свободным");
			return false;
		}
		if (DeathTrainCatalogue.IsShield(id) || id == 80)
		{
			selectedYaw = 0f;
		}
		if (!IsMountFree(id, car, position))
		{
			Notify("Место занято оборудованием; выберите свободную опору");
			return false;
		}
		Resources[0] -= num2;
		Resources[2] -= num3;
		Resources[(int)trainItem.Component] -= num;
		Installed.Add(id);
		MountItem(trainItem, Installed.Count - 1, car, position, selectedYaw);
		Mounts.Add(new TrainMount
		{
			item = id,
			car = MountIndex(car),
			position = position,
			yaw = selectedYaw,
			squareDeck = (id == 80),
			paidMetal = num2,
			paidWire = num3
		});
		if (id == 80)
		{
			MoveShieldsToExtendedSide(car, Mathf.Sign(position.x));
		}
		if (trainItem.Family == 1)
		{
			Achievements.Unlock("train-battery");
		}
		if (trainItem.Family == 5)
		{
			Achievements.Unlock("train-turret");
		}
		if (id == 83)
		{
			Achievements.Unlock("train-460");
		}
		if (id == 80)
		{
			Achievements.Unlock("train-deck");
		}
		Recalculate();
		Notify("Установлено: " + trainItem.Name);
		SaveRun();
		return true;
	}

	private void MountItem(TrainItem item, int slot, Transform selectedCar = null, Vector3? selectedPosition = null, float selectedYaw = 0f, bool legacyDeck = false)
	{
		Transform car = selectedCar;
		Vector3 position;
		if (car == null)
		{
			if (!FindFreeEquipmentMount(out car, out position, item.Id))
			{
				return;
			}
		}
		else
		{
			position = selectedPosition ?? Vector3.zero;
		}
		Transform transform = new GameObject(item.Name).transform;
		transform.SetParent(car, worldPositionStays: false);
		transform.localPosition = position;
		transform.localRotation = Quaternion.Euler(0f, selectedYaw, 0f);
		TrainEquipmentMarker trainEquipmentMarker = transform.gameObject.AddComponent<TrainEquipmentMarker>();
		trainEquipmentMarker.Item = item.Id;
		trainEquipmentMarker.Baseline = slot < 5;
		trainEquipmentMarker.LegacyDeck = legacyDeck;
		EquipmentRoots.Add(transform);
		if (trainEquipmentMarker.Baseline)
		{
			starterEquipment[slot] = transform;
		}
		if (item.Id == 80)
		{
			BuildDeckExtension(transform, legacyDeck);
			EngineerMaterials.Apply(transform.gameObject);
			return;
		}
		if (!DeathTrainCatalogue.IsShield(item.Id))
		{
			Part(transform, "Bolted equipment foot", new Vector3(0f, 0.055f, 0f), new Vector3(0.74f, 0.11f, 0.74f), steel);
		}
		BuildItemModel(transform, item);
		EngineerMaterials.Apply(transform.gameObject);
	}

	private void AttachGun(Transform car, int caliber, Vector3 position, bool makeVisual)
	{
		Transform transform = new GameObject("Operational train cannon " + DeathTrainCatalogue.Calibers[caliber - 1]).transform;
		transform.SetParent(car, worldPositionStays: false);
		transform.localPosition = position;
		if (makeVisual)
		{
			BuildCannonModel(transform, caliber);
		}
		EngineerMaterials.Apply(transform.gameObject);
		TrainCannon trainCannon = transform.gameObject.AddComponent<TrainCannon>();
		trainCannon.Owner = this;
		trainCannon.Caliber = caliber;
	}

	public void TickCampaign(float dt)
	{
		if (Ending || Won || GameRoot.BaseLost)
		{
			return;
		}
		AdvanceClock(dt);
		TickSandstorm();
		UpdateSupplyFlight();
		UpdateRaiderVehicles(dt);
		if (Player == null || Player.Health <= 0f)
		{
			ReleaseManualCannon();
		}
		if (!ManningCannon)
		{
			CommonConstructionControls();
			if (Input.GetKeyDown(KeyCode.I))
			{
				ToggleInventory(resources: true);
			}
		}
		if (!panelOpen && !ConstructionPending && SharedGameInput.RotateDown && SwitchPower())
		{
			SaveRun();
		}
		if (!panelOpen && SharedGameInput.InteractDown)
		{
			InteractWorld();
		}
		if (Input.GetKeyDown(KeyCode.F))
		{
			ChargeFromReserve(120f);
		}
		if (SharedGameInput.TrainHelpDown)
		{
			if (CanReturnToCab)
			{
				ReturnToCab();
			}
			else if (!panelOpen)
			{
				Repair();
			}
		}
		fuelGeneration = 0f;
		float num = AvailablePowerRate(4, generatorRate);
		if (Resource(TrainResource.Fuel) > 0 && num > 0f)
		{
			fuelGeneration = num * electricalEfficiency;
			fuelRemainder += dt * 0.007f * (num / 3f);
			while (fuelRemainder >= 1f && Resource(TrainResource.Fuel) > 0)
			{
				Resources[8]--;
				fuelRemainder -= 1f;
			}
		}
		solarGeneration = SolarExposure * AvailablePowerRate(2, solarRate) * electricalEfficiency;
		windGeneration = WindOutput;
		StoreGeneration((solarGeneration + windGeneration) * dt, fuelGeneration * dt);
		stationGeneration = StationSolarRate();
		float num2 = stationGeneration * dt;
		if (num2 > 0f)
		{
			EngineCharge = Mathf.Min(1000f, EngineCharge + num2);
			ReserveCharge = Mathf.Min(MaxReserve, ReserveCharge + num2);
		}
		UpdateStationGuards();
		TickDaylightDamage(dt);
		if (Player != null)
		{
			Player.Metal = Resource(TrainResource.Metal);
			Player.Oil = Resource(TrainResource.Fuel);
		}
		UpdateStations();
		RefreshTrainAlerts(Time.time);
		if (Time.unscaledTime > nextSave)
		{
			nextSave = Time.unscaledTime + 30f;
			SaveRun();
		}
		if (AtResistanceGate)
		{
			Ending = true;
			StartCoroutine(ResistanceFinale());
		}
	}

	public void AdvanceClock(double dt)
	{
		if (dt < 0.0 || Ending || Won)
		{
			return;
		}
		int b = (int)(Elapsed / 720.0);
		Elapsed += dt;
		int num = Mathf.Min(10, (int)(Elapsed / 720.0)) - Mathf.Min(10, b);
		for (int i = 0; i < num; i++)
		{
			if (Resource(TrainResource.Food) >= 2 && Resource(TrainResource.Water) >= 2)
			{
				Resources[10] -= 2;
				Resources[9] -= 2;
			}
			else
			{
				DamageTrain(60f);
			}
		}
		int num2 = (int)(Elapsed / 720.0);
		if (num2 < 10 && IsNight)
		{
			SpawnWave(num2);
			double num3 = Elapsed - (double)num2 * 720.0 - 480.0;
			if (nightBatches[num2] < 1 + (int)(num3 / 24.0))
			{
				SpawnNightBatch(num2);
			}
			int num4 = RaidCountForNight(num2);
			if (raidsSent[num2] < num4 && num3 >= 18.0 + 206.0 * (double)raidsSent[num2] / (double)num4)
			{
				SpawnRaiderVehicle(num2, raidsSent[num2]++);
			}
		}
	}

	public float ChargeFromReserve(float requested)
	{
		if (EngineCharge > 0.01f)
		{
			Notify("Резерв подключается после разряда тяговой АКБ");
			return 0f;
		}
		if (transferRate <= 0f || electricalEfficiency <= 1f)
		{
			return 0f;
		}
		float num = Mathf.Min(Mathf.Max(0f, requested), ReserveCharge, 1000f - EngineCharge);
		ReserveCharge -= num;
		EngineCharge += num;
		return num;
	}

	public bool RefuelCanister()
	{
		if (Resource(TrainResource.FuelCan) < 1)
		{
			Notify("Нет канистр с топливом");
			return false;
		}
		Resources[7]--;
		Resources[8] += 20;
		Notify("В бак залито 20 л топлива");
		SaveRun();
		return true;
	}

	public bool Repair()
	{
		Transform transform = NearbyDamagedWagon();
		bool flag = TrainHealth < MaxTrainHealth || transform != null;
		bool flag2 = Player != null && Player.Health < Player.MaxHealth && Resource(TrainResource.Medicine) > 0;
		if (!flag && !flag2)
		{
			return false;
		}
		if (flag && Resource(TrainResource.Metal) < 20)
		{
			if (!flag2)
			{
				Notify("Для ремонта нужно 20 металла");
				return false;
			}
			flag = false;
		}
		if (flag)
		{
			AddTrainMetal(-20);
			if (transform != null)
			{
				wreckIntegrity[transform] = Mathf.Min(320f, WagonIntegrity(transform) + 120f);
			}
			else
			{
				TrainHealth = Mathf.Min(MaxTrainHealth, TrainHealth + 120f + storageBonus * 0.2f);
			}
		}
		if (flag2)
		{
			Resources[11]--;
			Player.Health = Mathf.Min(Player.MaxHealth, Player.Health + 25f);
		}
		Notify(flag ? "Состав отремонтирован" : "Использована аптечка");
		return true;
	}

	public void DamageTrain(float damage)
	{
	}

	public bool ConsumeAmmo(int caliber)
	{
		int num = 12 + caliber - 1;
		if (Resources[num] <= 0)
		{
			return false;
		}
		Resources[num]--;
		return true;
	}

	internal bool TryThrowDynamite(Vector3 origin, Vector3 direction)
	{
		if (Active != this || Ending || Won || GameRoot.BaseLost || Resource(TrainResource.Dynamite) <= 0)
		{
			return false;
		}
		float deltaTime = Time.deltaTime;
		Vector3 inheritedVelocity = ((RiderOnBoard && deltaTime > 0f) ? (RouteTravel(origin, TravelVelocity * deltaTime) / deltaTime) : Vector3.zero);
		PlayerGrenade.ThrowDynamite(origin, direction, inheritedVelocity, this);
		Resources[23]--;
		return true;
	}

	private int ZombiesInWave(int index)
	{
		int num = 0;
		foreach (TrainThreat threat in threats)
		{
			if (threat != null && threat.Enemy != null && threat.Wave == index)
			{
				num++;
			}
		}
		return num;
	}

	private int SerpentsInWave(int index)
	{
		int num = 0;
		foreach (TrainSandSnake serpent in serpents)
		{
			if (serpent != null && serpent.Wave == index)
			{
				num++;
			}
		}
		return num;
	}

	private int AliveInWave(int index)
	{
		return ZombiesInWave(index) + SerpentsInWave(index) + RocketeersInWave(index) + ActiveVehicles(index);
	}

	public void SpawnWave(int index)
	{
		if (index < 0 || index >= 10 || waveSpawned[index])
		{
			return;
		}
		waveSpawned[index] = true;
		int num = 1 + index / 3;
		SpawnNightBatch(index);
		for (int i = 0; i < num; i++)
		{
			SpawnRocketeer(index, i);
		}
		for (int j = 0; j < 1 + index / 4; j++)
		{
			SpawnSandSnake(index, j);
		}
		RefreshUpcomingStationSpacing();
		foreach (TrainStation station in stations)
		{
			foreach (Transform crate in station.Crates)
			{
				if (crate != null)
				{
					RefreshCrateQuantity(crate.GetComponent<TrainLootCrate>());
				}
			}
		}
		Notify("Волна " + (index + 1) + " / 10 — обороняйте состав");
	}

	private void SpawnNightBatch(int night)
	{
		int num = nightBatches[night]++;
		int num2 = 8 + night;
		for (int i = 0; i < num2; i++)
		{
			SpawnThreat(night, num * num2 + i);
		}
	}

	internal float WagonSideEdge(Transform car, float side, float z)
	{
		if (!HasDeckSupport(car, side, z))
		{
			return 1.99f;
		}
		return 2.9f;
	}

	private Vector3 SpawnBesideTrain(Transform car, float side, int slot)
	{
		float num = ((car == Wagons[0]) ? 7f : 4.5f);
		float z = Mathf.Lerp(0f - num + 0.45f, num - 0.45f, Mathf.Repeat(0.19f + (float)slot * 0.618034f, 1f));
		return car.TransformPoint(new Vector3(side * (WagonSideEdge(car, side, z) + 10f), 0.21f, z));
	}

	private void SpawnThreat(int wave, int i)
	{
		bool flag = i % 3 == 0;
		int index = i / 2 % Wagons.Count;
		float num = (((i & 1) == 0) ? 1f : (-1f));
		Zombie zombie = Zombie.Create(SpawnBesideTrain(Wagons[index], num, i / (2 * Wagons.Count)), (i % 5 == 0) ? Zombie.Kind.Runner : Zombie.Kind.Normal);
		zombie.MoveSpeed = 11f + (float)wave * 0.25f;
		TrainThreat trainThreat = zombie.gameObject.AddComponent<TrainThreat>();
		zombie.StrengthenTrainRaider(wave);
		trainThreat.Setup(this, zombie, wave, flag ? Wagons[index] : null, num);
		threats.Add(trainThreat);
	}

	public List<Zombie> LivingEnemies()
	{
		List<Zombie> list = new List<Zombie>();
		foreach (TrainThreat threat in threats)
		{
			if (threat != null && threat.Enemy != null)
			{
				list.Add(threat.Enemy);
			}
		}
		foreach (TrainSandSnake serpent in serpents)
		{
			if (serpent != null)
			{
				list.Add(serpent.Enemy);
			}
		}
		foreach (TrainRocketeer rocketeer in rocketeers)
		{
			if (rocketeer != null)
			{
				list.Add(rocketeer.Enemy);
			}
		}
		return list;
	}

	private static float LegacyStationZ(int id)
	{
		return 180 + id * 1200 + stationSpacingOffsets[id % stationSpacingOffsets.Length];
	}

	internal float StationZ(int id)
	{
		if (stationPositions.Count == 0)
		{
			stationPositions.Add(LegacyStationZ(0));
		}
		while (stationPositions.Count <= id)
		{
			int count = stationPositions.Count;
			stationPositions.Add(BridgeSafeStationPosition(stationPositions[count - 1] + LegacyStationZ(count) - LegacyStationZ(count - 1) + (float)(170 * WavesSpawned)));
		}
		return stationPositions[id];
	}

	private static int StationSide(int id)
	{
		if (id % 4 != 1 && id % 4 != 3)
		{
			return 1;
		}
		return -1;
	}

	private int FirstStationAhead(float z)
	{
		while (StationZ(Mathf.Max(0, stationPositions.Count - 1)) < z)
		{
			StationZ(stationPositions.Count);
		}
		int num = 0;
		int num2 = stationPositions.Count - 1;
		while (num < num2)
		{
			int num3 = (num + num2) / 2;
			if (stationPositions[num3] < z)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		return num;
	}

	private int NearestStationId()
	{
		float z = Consist.position.z;
		int num = FirstStationAhead(z);
		if (num <= 0 || !(z - StationZ(num - 1) < StationZ(num) - z))
		{
			return num;
		}
		return num - 1;
	}

	private void RefreshUpcomingStationSpacing()
	{
		int num = FirstStationAhead(Consist.position.z + 530f);
		if (num <= 0 || stationPositions.Count <= num)
		{
			return;
		}
		stationPositions.RemoveRange(num, stationPositions.Count - num);
		foreach (TrainStation station in stations)
		{
			if (station.Id >= num && station.Root != null)
			{
				station.Root.position = new Vector3(0f, 0f, StationZ(station.Id));
			}
		}
	}

	public bool InteractWorld()
	{
		if (ManningCannon)
		{
			ReleaseManualCannon();
			return true;
		}
		if (!ConstructionPending && TryTakeManualCannon())
		{
			return true;
		}
		if (AtDriverControls)
		{
			Driving = !Driving;
			Notify(Driving ? "Пульт активен · W / ↑ — тяга · S / ↓ — тормоз · E — отпустить" : "Пульт отпущен");
			return true;
		}
		if (!ConstructionPending && TryCollectAirdrop())
		{
			return true;
		}
		if (TryRefuelAtTank(out var atTank) || atTank)
		{
			return true;
		}
		bool atPanel;
		bool result = TryTakeStationPanel(out atPanel);
		if (atPanel)
		{
			return result;
		}
		return CollectNearest();
	}

	public void SaveRun(bool manual = false)
	{
		DeathTrainSave deathTrainSave = new DeathTrainSave
		{
			elapsed = Elapsed,
			trainZ = Consist.position.z,
			engine = EngineCharge,
			reserve = ReserveCharge,
			health = TrainHealth,
			playerHealth = ((Player != null) ? Player.Health : 100f),
			playerScore = ((Player != null) ? Player.Score : 0),
			playerDeaths = ((Player != null) ? Player.Deaths : 0),
			fuelRemainder = fuelRemainder,
			resources = (int[])Resources.Clone(),
			installed = new List<int>(Installed),
			mounts = new List<TrainMount>(Mounts),
			looted = new List<int>(looted),
			spawned = (bool[])waveSpawned.Clone(),
			victory = Won,
			tractionNotch = TractionNotch,
			collectedCrates = new List<int>(collectedCrates)
		};
		deathTrainSave.stationPositions = new List<float>(stationPositions);
		deathTrainSave.bypasses = new List<int>(bypassStations);
		deathTrainSave.reserveDrive = ReserveDrive;
		deathTrainSave.reverseTravel = ReverseTravel;
		deathTrainSave.bridgeBypass = bridgeBypass;
		deathTrainSave.bridgeDiscovered = bridgeDiscovered;
		deathTrainSave.rocketeers = new int[10];
		deathTrainSave.extraWagons = PurchasedWagons;
		deathTrainSave.moonShots = moonShots;
		deathTrainSave.locomotive = locomotive;
		deathTrainSave.unlockedLocomotives = unlockedLocomotives;
		deathTrainSave.sandstormSeed = sandstormSeed;
		deathTrainSave.nextSandstorm = nextSandstorm;
		deathTrainSave.sandstormEnd = sandstormEnd;
		deathTrainSave.sandstormDamageApplied = sandstormDamageApplied;
		deathTrainSave.brokenStarterMask = brokenStarterMask;
		deathTrainSave.nextSupplyFlight = nextSupplyFlight;
		deathTrainSave.supplyFlightStart = supplyFlightStart;
		deathTrainSave.supplyFlightSide = supplyFlightSide;
		deathTrainSave.supplyLanding = supplyLanding;
		deathTrainSave.lostStarterWagons = lostStarterWagons;
		deathTrainSave.wagonIntegrity = new float[Wagons.Count - 1];
		for (int i = 1; i < Wagons.Count; i++)
		{
			deathTrainSave.wagonIntegrity[i - 1] = WagonIntegrity(Wagons[i]);
		}
		deathTrainSave.nightBatches = (int[])nightBatches.Clone();
		deathTrainSave.raids = (int[])raidsSent.Clone();
		deathTrainSave.liveRaiders = new int[10];
		foreach (KeyValuePair<int, int> partialCrate in partialCrates)
		{
			deathTrainSave.partialCrates.Add(new TrainCrateRemainder
			{
				key = partialCrate.Key,
				quantity = partialCrate.Value
			});
		}
		deathTrainSave.partialCrates.Sort((TrainCrateRemainder left, TrainCrateRemainder right) => left.key.CompareTo(right.key));
		for (int num = 0; num < 10; num++)
		{
			deathTrainSave.remaining[num] = ZombiesInWave(num);
			deathTrainSave.serpents[num] = SerpentsInWave(num);
			deathTrainSave.rocketeers[num] = RocketeersInWave(num);
			deathTrainSave.liveRaiders[num] = ActiveVehicles(num);
		}
		deathTrainSave.speed = Speed;
		string contents = JsonUtility.ToJson(deathTrainSave, prettyPrint: true);
		TrainSaveArchive.Write(SavePath, contents);
		if (manual)
		{
			TrainSaveArchive.Create(contents);
		}
		ResumeRouting.Mark(train: true);
	}

	public bool LoadRun(string path = null)
	{
		path = path ?? SavePath;
		if (!File.Exists(path))
		{
			return false;
		}
		DeathTrainSave deathTrainSave = JsonUtility.FromJson<DeathTrainSave>(File.ReadAllText(path));
		if (deathTrainSave == null || (deathTrainSave.schema != 1 && deathTrainSave.schema != 2 && deathTrainSave.schema != 3) || deathTrainSave.resources == null || deathTrainSave.resources.Length < 22 || deathTrainSave.resources.Length > DeathTrainCatalogue.ResourceNames.Length || deathTrainSave.spawned == null || deathTrainSave.remaining == null || deathTrainSave.spawned.Length != 10 || deathTrainSave.remaining.Length != 10 || deathTrainSave.installed == null || deathTrainSave.looted == null)
		{
			throw new InvalidDataException("Invalid Death Train save");
		}
		foreach (int item in deathTrainSave.installed)
		{
			if (item < 0 || item >= DeathTrainCatalogue.Items.Length)
			{
				throw new InvalidDataException("Invalid equipment id");
			}
		}
		int[] remaining = deathTrainSave.remaining;
		foreach (int num in remaining)
		{
			if (num < 0 || num > 2000)
			{
				throw new InvalidDataException("Invalid enemy count");
			}
		}
		if (deathTrainSave.serpents != null && (deathTrainSave.serpents.Length != 10 || Array.Exists(deathTrainSave.serpents, (int count) => count < 0 || count > 3)))
		{
			throw new InvalidDataException("Invalid serpent count");
		}
		if (deathTrainSave.rocketeers != null && (deathTrainSave.rocketeers.Length != 10 || Array.Exists(deathTrainSave.rocketeers, (int count) => count < 0 || count > 4)))
		{
			throw new InvalidDataException("Invalid rocket zombie count");
		}
		if (deathTrainSave.stationPositions != null)
		{
			if (deathTrainSave.stationPositions.Count > 2000)
			{
				throw new InvalidDataException("Invalid route size");
			}
			float num2 = 0f;
			foreach (float stationPosition in deathTrainSave.stationPositions)
			{
				if (!float.IsFinite(stationPosition) || stationPosition <= num2)
				{
					throw new InvalidDataException("Invalid station position");
				}
				num2 = stationPosition;
			}
		}
		if (deathTrainSave.extraWagons < 0 || deathTrainSave.extraWagons > 4 || deathTrainSave.lostStarterWagons < 0 || deathTrainSave.lostStarterWagons > 3 || deathTrainSave.moonShots < 0 || deathTrainSave.moonShots > 10 || !ValidNightCounts(deathTrainSave.nightBatches, 10) || !ValidNightCounts(deathTrainSave.raids, 10) || !ValidNightCounts(deathTrainSave.liveRaiders, 10))
		{
			throw new InvalidDataException("Invalid train reinforcement state");
		}
		ReleaseManualCannon();
		if (deathTrainSave.locomotive < 0 || deathTrainSave.locomotive >= Locomotives.Length || (deathTrainSave.unlockedLocomotives & -8) != 0 || (deathTrainSave.locomotive != 0 && (deathTrainSave.unlockedLocomotives & (1 << deathTrainSave.locomotive)) == 0))
		{
			throw new InvalidDataException("Invalid locomotive state");
		}
		if ((deathTrainSave.brokenStarterMask & -24) != 0 || !double.IsFinite(deathTrainSave.nextSandstorm) || !double.IsFinite(deathTrainSave.sandstormEnd) || deathTrainSave.nextSandstorm < 0.0 || deathTrainSave.sandstormEnd < 0.0 || deathTrainSave.sandstormEnd > deathTrainSave.nextSandstorm || (deathTrainSave.sandstormDamageApplied && deathTrainSave.sandstormEnd <= 0.0))
		{
			throw new InvalidDataException("Invalid sandstorm state");
		}
		if (Math.Abs((long)deathTrainSave.supplyFlightSide) > 1 || !double.IsFinite(deathTrainSave.nextSupplyFlight) || !double.IsFinite(deathTrainSave.supplyFlightStart) || deathTrainSave.nextSupplyFlight < 0.0 || deathTrainSave.supplyFlightStart < 0.0 || deathTrainSave.supplyFlightStart > deathTrainSave.elapsed || !float.IsFinite(deathTrainSave.supplyLanding.x) || !float.IsFinite(deathTrainSave.supplyLanding.y) || !float.IsFinite(deathTrainSave.supplyLanding.z))
		{
			throw new InvalidDataException("Invalid supply drop state");
		}
		locomotive = deathTrainSave.locomotive;
		unlockedLocomotives = deathTrainSave.unlockedLocomotives;
		RestoreConsist(deathTrainSave);
		moonShots = deathTrainSave.moonShots;
		float num3 = Mathf.Max(0f, deathTrainSave.trainZ);
		ReverseTravel = deathTrainSave.reverseTravel;
		bridgeBypass = deathTrainSave.bridgeBypass;
		bridgeDiscovered = deathTrainSave.bridgeDiscovered || num3 >= 18236f;
		if (!bridgeBypass && num3 > 18236f && num3 < 18358f)
		{
			num3 = 18236f;
		}
		if (!deathTrainSave.victory && num3 > 84945f)
		{
			num3 = 84945f;
		}
		if (deathTrainSave.victory && num3 < FinaleTravelEnd)
		{
			num3 = FinaleTravelEnd;
		}
		RefreshBridgeSignal();
		Elapsed = Math.Max(0.0, deathTrainSave.elapsed);
		Consist.position = new Vector3(0f, 0f, num3);
		Distance = Consist.position.z;
		EngineCharge = Mathf.Clamp(deathTrainSave.engine, 0f, 1000f);
		ReserveCharge = Mathf.Max(0f, deathTrainSave.reserve);
		TrainHealth = Mathf.Max(0f, deathTrainSave.health);
		stationPositions.Clear();
		if (deathTrainSave.stationPositions != null)
		{
			foreach (float stationPosition2 in deathTrainSave.stationPositions)
			{
				stationPositions.Add(Mathf.Max(BridgeSafeStationPosition(stationPosition2), (stationPositions.Count == 0) ? 0f : (stationPositions[stationPositions.Count - 1] + 1f)));
			}
		}
		else
		{
			for (int num4 = 0; num4 < 2000; num4++)
			{
				float num5 = BridgeSafeStationPosition(LegacyStationZ(num4));
				stationPositions.Add(num5);
				if (num5 > Distance + 530f)
				{
					break;
				}
			}
		}
		bypassStations.Clear();
		if (deathTrainSave.bypasses != null)
		{
			foreach (int bypass in deathTrainSave.bypasses)
			{
				if (bypass >= 0 && bypass < stationPositions.Count)
				{
					bypassStations.Add(bypass);
				}
			}
		}
		AlignConsistToRoute();
		Resources = new int[DeathTrainCatalogue.ResourceNames.Length];
		for (int num6 = 0; num6 < deathTrainSave.resources.Length; num6++)
		{
			Resources[num6] = Mathf.Max(0, deathTrainSave.resources[num6]);
		}
		if (deathTrainSave.resources.Length <= 23)
		{
			Resources[23] = 3;
		}
		Installed.Clear();
		Installed.AddRange(deathTrainSave.installed);
		if (deathTrainSave.schema == 1 && Installed.Count >= 4 && Installed[3] == 50)
		{
			Installed[3] = 59;
		}
		LoadSandstorm(deathTrainSave);
		LoadSupplyFlight(deathTrainSave);
		Recalculate();
		ReserveCharge = Mathf.Min(ReserveCharge, MaxReserve);
		TrainHealth = Mathf.Min(TrainHealth, MaxTrainHealth);
		RefreshLocomotiveAppearance();
		for (int num7 = EquipmentRoots.Count - 1; num7 >= 0; num7--)
		{
			Transform transform = EquipmentRoots[num7];
			if (transform != null && !transform.GetComponent<TrainEquipmentMarker>().Baseline)
			{
				transform.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(transform.gameObject);
				EquipmentRoots.RemoveAt(num7);
			}
		}
		foreach (Transform wagon in Wagons)
		{
			RefreshDeckRail(wagon, -1f);
			RefreshDeckRail(wagon, 1f);
		}
		Mounts.Clear();
		for (int num8 = 5; num8 < Installed.Count; num8++)
		{
			Mounts.Add(null);
		}
		Physics.SyncTransforms();
		for (int num9 = 0; num9 < 2; num9++)
		{
			for (int num10 = 5; num10 < Installed.Count; num10++)
			{
				int num11 = Installed[num10];
				bool flag = num11 == 80;
				if (flag != (num9 == 0))
				{
					continue;
				}
				TrainMount trainMount = ((deathTrainSave.mounts != null && deathTrainSave.mounts.Count > num10 - 5) ? deathTrainSave.mounts[num10 - 5] : null);
				Transform car = null;
				Vector3 pose = Vector3.zero;
				bool flag2 = flag && trainMount != null && !trainMount.squareDeck;
				Transform transform2 = ((trainMount == null) ? null : MountSupport(trainMount.car));
				if (transform2 != null && ResolveMount(num11, transform2, trainMount.position, out pose))
				{
					if (flag2)
					{
						pose.z = 0f;
					}
					if (!flag || (flag2 ? (!HasDeckExtension(transform2, Mathf.Sign(pose.x))) : IsMountFree(num11, transform2, pose)))
					{
						car = transform2;
					}
				}
				if (car == null)
				{
					if (!FindFreeEquipmentMount(out car, out pose, num11))
					{
						throw new InvalidDataException("No supported mount for saved equipment");
					}
					flag2 = false;
				}
				float num12 = trainMount?.yaw ?? 0f;
				MountItem(DeathTrainCatalogue.Items[num11], num10, car, pose, num12, flag2);
				Mounts[num10 - 5] = new TrainMount
				{
					item = num11,
					car = MountIndex(car),
					position = pose,
					yaw = num12,
					squareDeck = (flag && !flag2),
					paidMetal = (trainMount?.paidMetal ?? 0),
					paidWire = (trainMount?.paidWire ?? 0)
				};
				if (flag)
				{
					Physics.SyncTransforms();
				}
			}
		}
		collectedCrates.Clear();
		if (deathTrainSave.collectedCrates != null)
		{
			foreach (int collectedCrate in deathTrainSave.collectedCrates)
			{
				collectedCrates.Add(collectedCrate);
			}
		}
		looted.Clear();
		foreach (int item2 in deathTrainSave.looted)
		{
			looted.Add(item2);
		}
		foreach (TrainThreat threat in threats)
		{
			if (threat != null)
			{
				threat.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(threat.gameObject);
			}
		}
		threats.Clear();
		foreach (TrainSandSnake serpent in serpents)
		{
			if (serpent != null)
			{
				serpent.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(serpent.gameObject);
			}
		}
		serpents.Clear();
		ResetRocketCombat();
		ClearRaiderVehicles();
		for (int num13 = 0; num13 < 10; num13++)
		{
			waveSpawned[num13] = deathTrainSave.spawned[num13];
			nightBatches[num13] = ((deathTrainSave.nightBatches != null) ? deathTrainSave.nightBatches[num13] : (waveSpawned[num13] ? 1 : 0));
			raidsSent[num13] = ((deathTrainSave.raids != null) ? deathTrainSave.raids[num13] : 0);
			if (deathTrainSave.liveRaiders != null && IsNight && num13 == (int)(Elapsed / 720.0))
			{
				for (int num14 = 0; num14 < deathTrainSave.liveRaiders[num13]; num14++)
				{
					SpawnRaiderVehicle(num13, Mathf.Max(0, raidsSent[num13] - deathTrainSave.liveRaiders[num13]) + num14);
				}
			}
			for (int num15 = 0; num15 < deathTrainSave.remaining[num13]; num15++)
			{
				SpawnThreat(num13, num15);
			}
			if (deathTrainSave.serpents != null)
			{
				for (int num16 = 0; num16 < deathTrainSave.serpents[num13]; num16++)
				{
					SpawnSandSnake(num13, num16);
				}
			}
			if (deathTrainSave.rocketeers != null)
			{
				for (int num17 = 0; num17 < deathTrainSave.rocketeers[num13]; num17++)
				{
					SpawnRocketeer(num13, num17);
				}
			}
		}
		partialCrates.Clear();
		if (deathTrainSave.partialCrates != null)
		{
			foreach (TrainCrateRemainder partialCrate in deathTrainSave.partialCrates)
			{
				if (partialCrate != null && partialCrate.key >= 0 && partialCrate.quantity > 0 && !collectedCrates.Contains(partialCrate.key))
				{
					partialCrates[partialCrate.key] = partialCrate.quantity;
				}
			}
		}
		Won = deathTrainSave.victory;
		fuelRemainder = Mathf.Clamp01(deathTrainSave.fuelRemainder);
		GameRoot.BaseLost = TrainHealth <= 0f;
		SetTractionNotch(deathTrainSave.tractionNotch);
		Speed = Mathf.Clamp(deathTrainSave.speed, 0f, CurrentSpeedLimit / 3.6f);
		Driving = false;
		ReserveDrive = deathTrainSave.reserveDrive;
		tractionStarved = false;
		stationRegion = -999;
		rampGroundChecked = false;
		UpdateStations();
		if (Player != null)
		{
			CharacterController component = Player.GetComponent<CharacterController>();
			component.enabled = false;
			Player.transform.position = Consist.position + EngineerSpawn;
			component.enabled = true;
			Player.Health = Mathf.Clamp(deathTrainSave.playerHealth, 1f, Player.MaxHealth);
			Player.Score = deathTrainSave.playerScore;
			Player.Deaths = deathTrainSave.playerDeaths;
			Player.Metal = Resource(TrainResource.Metal);
			Player.Oil = Resource(TrainResource.Fuel);
		}
		return true;
	}

	public void DrawCampaignHud()
	{
		if (GameRoot.Instance == null || GameRoot.Instance.State != GameRoot.GState.Playing)
		{
			return;
		}
		UI.Begin();
		if (panelOpen)
		{
			DrawInventory();
			return;
		}
		DrawResourceHud();
		DrawTrainAlerts();
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 22,
			fontStyle = FontStyle.Bold
		};
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 18
		};
		float num = 400f;
		float num2 = UI.W - num - 24f;
		float num3 = UI.H - 282f;
		EngineerUI.Panel(new Rect(num2, num3, num, 220f), Mathf.Max(0.8f, UISettings.PanelAlpha));
		GUI.Label(new Rect(num2 + 14f, num3 + 10f, num - 28f, 28f), $"{Engine.Name.ToUpperInvariant()} · ДЕНЬ {Day}/10 · ВОЛНА {Day}/10", new GUIStyle(gUIStyle)
		{
			fontSize = 17
		});
		GUI.Label(new Rect(num2 + 14f, num3 + 46f, num - 28f, 26f), string.Format("{0}ТЯГОВАЯ АКБ   {1:0.0}/{2:0} Вт·ч", ReserveDrive ? "" : "▶ ", EngineCharge, 1000f), gUIStyle2);
		GUI.color = black;
		GUI.DrawTexture(new Rect(num2 + 14f, num3 + 78f, num - 28f, 7f), Texture2D.whiteTexture);
		GUI.color = EngineerUI.Amber;
		GUI.DrawTexture(new Rect(num2 + 14f, num3 + 78f, (num - 28f) * EngineCharge / 1000f, 7f), Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(new Rect(num2 + 14f, num3 + 91f, num - 28f, 26f), string.Format("{0}РЕЗЕРВ АКБ   {1:0.0}/{2:0} Вт·ч", ReserveDrive ? "▶ " : "", ReserveCharge, MaxReserve), gUIStyle2);
		GUI.Label(new Rect(num2 + 14f, num3 + 112f, num - 28f, 24f), $"Заряд · солнце {solarGeneration + stationGeneration:0.#} · ветер {windGeneration:0.#} · топливо {fuelGeneration:0.#}", new GUIStyle(gUIStyle2)
		{
			fontSize = 14,
			wordWrap = false,
			alignment = TextAnchor.MiddleLeft
		});
		GUI.Label(new Rect(num2 + 14f, num3 + 135f, num - 28f, 25f), $"{Speed * 3.6f:0.0}/{CurrentSpeedLimit:0} км/ч · {Distance:0} / 85 000 м · Корпус {TrainHealth:0}", new GUIStyle(gUIStyle2)
		{
			fontSize = 15
		});
		double num4 = ((Elapsed >= 7200.0) ? 0.0 : ((IsNight ? 720.0 : 480.0) - Elapsed % 720.0));
		GUI.Label(new Rect(num2 + 14f, num3 + 157f, num - 28f, 25f), string.Format("{0}: {1:00}:{2:00} · Враги {3}", IsNight ? "До утра" : "До ночи", (int)num4 / 60, (int)num4 % 60, AliveTotal) + (IsNight ? $" · на борту {AboardThreats}" : ""), new GUIStyle(gUIStyle2)
		{
			fontSize = 16
		});
		string text = (Driving ? string.Format("{0} {1}/4 · W/↑ тяга · S/↓ тормоз · X реверс", ReverseTravel ? "ЗАДНИЙ ХОД" : "ПЕРЕДНИЙ ХОД", TractionNotch) : (AtDriverControls ? "E — взять пульт · W / ↑ — начать движение" : "Q — стройка · E — подобрать припасы"));
		TrainStation trainStation = DockedSolarStation();
		if (trainStation != null)
		{
			text += ((SolarExposure <= 0f) ? "\nСолнечный пост: зарядка возобновится днём" : ((trainStation.Panels.Count > 0) ? "\nСолнечный пост: заряжаются обе АКБ" : "\nСолнечный пост: панели сняты"));
		}
		else if (!Driving)
		{
			text = text + "\n" + ((!waveSpawned[Day - 1]) ? "Волна начнётся ночью" : ((IsNight || AliveInWave(Day - 1) > 0) ? "Волна идёт" : "Волна отбита"));
		}
		if (Driving && ApproachingSwitch(out var station))
		{
			text = text + "\nJ — стрелка · " + (((station < 0) ? bridgeBypass : bypassStations.Contains(station)) ? "обходной путь" : "главный путь");
		}
		else if (Driving && bridgeDiscovered && !bridgeBypass && Consist.position.z > 18140f && Consist.position.z <= 18236f)
		{
			text += "\nРазрушенный мост · назад к стрелке";
		}
		else if (AtResistanceGate)
		{
			text += "\nБастион · прибытие";
		}
		if (CanReturnToCab)
		{
			text = "H — вернуться в кабину локомотива";
		}
		else if (ManningCannon)
		{
			text = $"460 мм · ЛКМ — огонь · E — выйти · {manualCannon.ReloadRemaining:0.0} с\nСнаряды: {Resource(TrainResource.Ammo460)}";
		}
		else
		{
			Transform transform = NearbyDamagedWagon();
			if ((object)transform != null)
			{
				text = $"Вагон {WagonIntegrity(transform):0}/{320f:0} · H — ремонт за 20 металла";
			}
			else if (NearestManualCannon() != null)
			{
				text = "E — взять управление пушкой 460 мм";
			}
			else if (dismantleTarget != null && !ConstructionPending)
			{
				text = "Delete — разобрать: " + dismantleTarget.name + " · вернуть ресурсы";
			}
			else if (DriveCharge <= 0.01f || tractionStarved)
			{
				text = (ReserveDrive ? "Резерв разряжен · R — тяговая АКБ" : "Тяговая АКБ разряжена · R — резерв");
			}
		}
		GUI.Label(new Rect(num2 + 14f, num3 + 182f, num - 28f, 37f), text, new GUIStyle(gUIStyle2)
		{
			fontSize = 13,
			wordWrap = true
		});
		if (Time.unscaledTime < noticeUntil)
		{
			EngineerUI.Panel(new Rect(num2, num3 - 54f, num, 48f), 0.9f);
			GUI.Label(new Rect(num2 + 12f, num3 - 51f, num - 24f, 42f), notice, new GUIStyle(gUIStyle2)
			{
				fontSize = 15,
				wordWrap = true
			});
		}
		if (Won || GameRoot.BaseLost)
		{
			EngineerUI.Panel(new Rect(UI.W * 0.74f - 400f, UI.H * 0.5f - 150f, 800f, 300f));
			GUI.Label(new Rect(UI.W * 0.74f - 360f, UI.H * 0.5f - 120f, 720f, 60f), Won ? "ПОБЕДА — БАЗА СОПРОТИВЛЕНИЯ" : "СОСТАВ ПОТЕРЯН", gUIStyle);
			GUI.Label(new Rect(UI.W * 0.74f - 360f, UI.H * 0.5f - 50f, 720f, 70f), Won ? "Поезд достиг бастиона. Последний вагон в депо, гермоворота закрыты." : "Локомотив уничтожен. Продолжите сохранение или начните новый рейс.", gUIStyle2);
			if (EngineerUI.Button(new Rect(UI.W * 0.74f - 180f, UI.H * 0.5f + 55f, 360f, 58f), "В главное меню"))
			{
				GameRoot.Instance.ExitToMenu();
			}
		}
	}

	private void DrawInventory()
	{
		float num = Mathf.Min(1000f, UI.W * 0.53f);
		float num2 = Mathf.Min(820f, UI.H - 100f);
		float num3 = UI.W * 0.74f - num * 0.5f;
		float num4 = (UI.H - num2) * 0.5f;
		EngineerUI.ModalBackdrop(resourceView ? "РЕСУРСЫ ПОЕЗДА" : "ОСНАЩЕНИЕ ПОЕЗДА");
		EngineerUI.Panel(new Rect(num3, num4, num, num2));
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 24,
			fontStyle = FontStyle.Bold
		};
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 17
		};
		GUI.Label(new Rect(num3 + 24f, num4 + 15f, num - 200f, 38f), resourceView ? "ПОЛНЫЙ СПИСОК РЕСУРСОВ" : (consistView ? "СОСТАВ ПОЕЗДА" : "ИНЖЕНЕРНЫЙ КАТАЛОГ"), style);
		if (EngineerUI.Button(new Rect(num3 + num - 150f, num4 + 12f, 130f, 40f), "Закрыть"))
		{
			CloseInventory();
		}
		GUI.Label(new Rect(num3 + 24f, num4 + num2 - 35f, num - 48f, 26f), $"ХП {Player.Health:0} · Корпус {TrainHealth:0} · Тяговая АКБ {EngineCharge:0.0} Вт·ч · Резерв АКБ {ReserveCharge:0.0} Вт·ч", new GUIStyle(gUIStyle)
		{
			fontSize = 14
		});
		if (resourceView)
		{
			if (EngineerUI.Button(new Rect(num3 + 24f, num4 + 65f, 270f, 40f), "Залить канистру (+20 л)"))
			{
				RefuelCanister();
			}
			if (EngineerUI.Button(new Rect(num3 + 310f, num4 + 65f, 240f, 40f), "Зарядить от АКБ"))
			{
				ChargeFromReserve(120f);
			}
			if (EngineerUI.Button(new Rect(num3 + 24f, num4 + 109f, num - 48f, 40f), $"Докупить вагон · {PurchasedWagons}/{4} · {600} металла"))
			{
				BuyWagon();
			}
			inventoryScroll = GUI.BeginScrollView(new Rect(num3 + 22f, num4 + 158f, num - 44f, num2 - 208f), inventoryScroll, new Rect(0f, 0f, num - 70f, Resources.Length * 36));
			for (int i = 0; i < Resources.Length; i++)
			{
				EngineerUI.Panel(new Rect(0f, i * 36, num - 85f, 33f), 0.9f);
				GUI.Label(new Rect(14f, i * 36 + 3, num - 130f, 30f), DeathTrainCatalogue.ResourceNames[i] + "  /  " + Resources[i], gUIStyle);
			}
			GUI.EndScrollView();
			return;
		}
		if (EngineerUI.Button(new Rect(num3 + 18f, num4 + 61f, num - 36f, 39f), consistView ? "К оборудованию" : "Состав · вагоны и локомотивы"))
		{
			consistView = !consistView;
			inventoryScroll = Vector2.zero;
		}
		if (consistView)
		{
			DrawConsistShop(num3, num4, num, num2, gUIStyle);
			return;
		}
		for (int j = 0; j < DeathTrainCatalogue.Families.Length; j++)
		{
			if (EngineerUI.Button(new Rect(num3 + 18f + (float)(j % 5) * (num - 36f) / 5f, num4 + 110f + (float)(j / 5 * 46), (num - 56f) / 5f, 43f), DeathTrainCatalogue.Families[j]))
			{
				SelectedCategory = j;
				inventoryScroll = Vector2.zero;
			}
		}
		GUI.Label(new Rect(num3 + 24f, num4 + 208f, num - 48f, 34f), $"Q — выбрать · ЛКМ — поставить · ПКМ — отмена · Установлено {Installed.Count} · Металл {Resource(TrainResource.Metal)} · Провода {Resource(TrainResource.Wire)}", gUIStyle);
		TrainItem[] array = DeathTrainCatalogue.ItemsByFamily[SelectedCategory];
		inventoryScroll = GUI.BeginScrollView(new Rect(num3 + 18f, num4 + 252f, num - 36f, num2 - 300f), inventoryScroll, new Rect(0f, 0f, num - 65f, array.Length * 140));
		for (int k = 0; k < array.Length; k++)
		{
			TrainItem trainItem = array[k];
			float num5 = k * 140;
			EngineerUI.Panel(new Rect(0f, num5, num - 85f, 134f));
			GUI.Label(new Rect(16f, num5 + 7f, num - 320f, 30f), $"{trainItem.Id + 1:00}  {trainItem.Name}", gUIStyle);
			GUI.Label(new Rect(16f, num5 + 38f, num - 320f, 26f), trainItem.Effect, gUIStyle);
			int num6 = ((trainItem.Component != TrainResource.Metal) ? ((trainItem.Family != 5) ? 1 : 5) : 0);
			GUI.Label(new Rect(16f, num5 + 65f, num - 320f, 24f), $"Металл {MetalPrice(trainItem)} · Провода {WirePrice(trainItem)}" + ((num6 > 0) ? $" · {DeathTrainCatalogue.ResourceNames[(int)trainItem.Component]} ×{num6}" : ""), new GUIStyle(gUIStyle)
			{
				fontSize = 14
			});
			string text = InstallBlockReason(trainItem.Id);
			GUIStyle gUIStyle2 = new GUIStyle(gUIStyle)
			{
				fontSize = 12,
				wordWrap = true
			};
			gUIStyle2.normal.textColor = ((text.Length == 0) ? new Color(0.5f, 0.85f, 0.6f) : new Color(1f, 0.52f, 0.35f));
			GUI.Label(new Rect(16f, num5 + 91f, num - 320f, 34f), (text.Length == 0) ? "Готово к установке" : text, gUIStyle2);
			if (EngineerUI.Button(new Rect(num - 295f, num5 + 23f, 190f, 48f), (text.Length == 0) ? "Выбрать" : "Осмотреть"))
			{
				SelectConstruction(trainItem.Id);
				if (text.Length > 0)
				{
					Notify(text);
				}
			}
		}
		GUI.EndScrollView();
	}

	private void CaptureFinaleFrame()
	{
		if (FinaleFrameFolder != null && Time.unscaledTime >= nextFinaleFrame)
		{
			nextFinaleFrame = Time.unscaledTime + 0.125f;
			ScreenCapture.CaptureScreenshot(Path.Combine(FinaleFrameFolder, finaleFrame++.ToString("D5") + ".png"));
		}
	}

	private IEnumerator ResistanceFinale()
	{
		ReleaseManualCannon();
		CloseInventory();
		SetView(external: true);
		Player.enabled = false;
		Throttle = false;
		Speed = 0f;
		while (!RampsFullyStowed)
		{
			UpdateBoardingRamps(Time.deltaTime, allowDeployment: false);
			yield return null;
		}
		float gateZ = 85000f;
		if (resistanceBastion == null)
		{
			resistanceBastion = BuildResistanceBastion(gateZ);
		}
		bool entryCaptured = false;
		while (Consist.position.z < FinaleTravelEnd)
		{
			wheelAngle += 6f * Time.deltaTime / 0.55f * 57.29578f;
			foreach (Transform wheel in wheels)
			{
				wheel.localRotation = Quaternion.Euler(wheelAngle, 0f, 90f);
			}
			CaptureFinaleFrame();
			Consist.position += Vector3.forward * 6f * Time.deltaTime;
			Distance = Consist.position.z;
			UpdateMainRails();
			float t = Mathf.Clamp01((Consist.position.z - (gateZ - 55f)) / 98f);
			orbit.transform.position = new Vector3(Mathf.Lerp(-48f, -32f, t), Mathf.Lerp(21f, 17f, t), gateZ - Mathf.Lerp(64f, 43f, t));
			orbit.transform.LookAt(new Vector3(0f, 7f, gateZ + 10f));
			if (!entryCaptured && FinaleCaptureFolder != null && Consist.position.z > gateZ + 5f)
			{
				entryCaptured = true;
				yield return new WaitForEndOfFrame();
				ScreenCapture.CaptureScreenshot(Path.Combine(FinaleCaptureFolder, "train-entering-resistance.png"));
			}
			yield return null;
		}
		LastWagonInside = Consist.position.z + Wagons[Wagons.Count - 1].localPosition.z - 4.5f > gateZ + 2f;
		if (!LastWagonInside)
		{
			throw new InvalidOperationException("Cannot close door before the final wagon clears the gate");
		}
		if (FinaleCaptureFolder != null)
		{
			yield return new WaitForEndOfFrame();
			ScreenCapture.CaptureScreenshot(Path.Combine(FinaleCaptureFolder, "train-last-wagon-inside.png"));
			yield return new WaitForSecondsRealtime(0.4f);
		}
		float t2 = 0f;
		while (t2 < 2.5f)
		{
			CaptureFinaleFrame();
			t2 += Time.deltaTime;
			FinaleGate.localPosition = new Vector3(0f, Mathf.Lerp(23f, 7f, Mathf.Clamp01(t2 / 2.5f)), 0f);
			yield return null;
		}
		GateClosed = true;
		Won = true;
		Ending = false;
		Achievements.Unlock("train-victory");
		SaveRun();
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	private bool IsMountFree(int id, Transform car, Vector3 pose)
	{
		if (id == 80)
		{
			return !HasDeckSupport(car, Mathf.Sign(pose.x), pose.z);
		}
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			if (!(equipmentRoot != null) || !(equipmentRoot.parent == car))
			{
				continue;
			}
			TrainEquipmentMarker component = equipmentRoot.GetComponent<TrainEquipmentMarker>();
			if (component.Item == 80)
			{
				continue;
			}
			if (DeathTrainCatalogue.IsShield(id) && DeathTrainCatalogue.IsShield(component.Item))
			{
				if (Mathf.Sign(equipmentRoot.localPosition.x) == Mathf.Sign(pose.x) && Mathf.Abs(equipmentRoot.localPosition.z - pose.z) < (ShieldLength(id) + ShieldLength(component.Item)) * 0.5f + 0.06f)
				{
					return false;
				}
			}
			else if (!DeathTrainCatalogue.IsShield(id) && !DeathTrainCatalogue.IsShield(component.Item) && Vector3.Distance(equipmentRoot.localPosition, pose) < 0.8f)
			{
				return false;
			}
		}
		return true;
	}

	public void SelectConstruction(int id)
	{
		if (id >= 0 && id < DeathTrainCatalogue.Items.Length)
		{
			SelectedConstruction = id;
			placementYaw = 0f;
			if (constructionGhost != null)
			{
				UnityEngine.Object.Destroy(constructionGhost);
			}
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
			FieldScene.Changed(obj);
			constructionGhost = obj;
			constructionGhost.name = "Train equipment placement preview";
			constructionGhost.transform.SetParent(base.transform);
			constructionGhost.layer = 2;
			UnityEngine.Object.Destroy(constructionGhost.GetComponent<Collider>());
			GameBootstrap.MakeGhost(constructionGhost, new Color(0.4f, 0.8f, 0.5f, 0.45f));
			constructionGhost.transform.localScale = new Vector3(0.7f, 0.65f, 0.7f);
			Notify("Выбрано: " + DeathTrainCatalogue.Items[id].Name + ". Отпустите Q, наведитесь на вагон и нажмите ЛКМ. ПКМ — отмена.");
			constructionGhost.SetActive(value: false);
		}
	}

	public void CancelConstruction()
	{
		SelectedConstruction = -1;
		placementCar = null;
		placementValid = false;
		if (constructionGhost != null)
		{
			UnityEngine.Object.Destroy(constructionGhost);
		}
		constructionGhost = null;
	}

	private void CommonConstructionControls()
	{
		bool constructionHeld = SharedGameInput.ConstructionHeld;
		if (!constructionHeld)
		{
			qSuppressed = false;
		}
		if (constructionHeld && !qSuppressed)
		{
			if (!qCatalogue)
			{
				qCatalogue = true;
				panelOpen = true;
				resourceView = false;
				consistView = false;
				inventoryScroll = Vector2.zero;
				Cursor.lockState = CursorLockMode.None;
				Cursor.visible = true;
			}
		}
		else if (qCatalogue)
		{
			qCatalogue = false;
			CloseInventory();
		}
		if (panelOpen || !ConstructionPending)
		{
			return;
		}
		if (SharedGameInput.RotateDown)
		{
			if (DeathTrainCatalogue.IsShield(SelectedConstruction) || SelectedConstruction == 80)
			{
				Notify("Сторона выбирается наведением на вагон");
			}
			else
			{
				placementYaw = (placementYaw + 90f) % 360f;
			}
		}
		if (SharedGameInput.CancelConstructionDown)
		{
			CancelConstruction();
		}
	}

	public bool UpdateConstructionPreview(Camera camera)
	{
		placementValid = false;
		placementCar = null;
		placementFailure = "Наведитесь на вагон";
		if (!ConstructionPending || camera == null)
		{
			return false;
		}
		Ray ray = new Ray(camera.transform.position, camera.transform.forward);
		RaycastHit[] array = Physics.RaycastAll(ray, 22f, -5, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RaycastHit raycastHit = array2[num];
			if (raycastHit.transform.GetComponentInParent<PlayerController>() != null)
			{
				continue;
			}
			bool flag = DeathTrainCatalogue.IsShield(SelectedConstruction);
			bool flag2 = SelectedConstruction == 80;
			if (!raycastHit.transform.IsChildOf(Consist) || ((!(raycastHit.normal.y > 0.55f) || !(raycastHit.point.y >= 1.6f)) && (!(flag || flag2) || !(Mathf.Abs(raycastHit.normal.x) > 0.45f) || !(Mathf.Abs(raycastHit.point.x) > 0.7f))))
			{
				break;
			}
			foreach (Transform wagon in Wagons)
			{
				if (raycastHit.transform.IsChildOf(wagon))
				{
					placementCar = wagon;
					break;
				}
			}
			if (placementCar == null && flag2)
			{
				foreach (Transform gangway in gangways)
				{
					if (raycastHit.transform.IsChildOf(gangway))
					{
						placementCar = gangway;
						break;
					}
				}
			}
			if (placementCar == null)
			{
				break;
			}
			placementPosition = placementCar.InverseTransformPoint(raycastHit.point) + Vector3.up * 0.01f;
			if (flag2 && gangways.Contains(placementCar) && Mathf.Abs(placementPosition.x) < 0.05f)
			{
				placementPosition.x = Mathf.Sign(placementCar.InverseTransformPoint(ray.origin).x) * 0.15f;
			}
			if (!ResolveMount(SelectedConstruction, placementCar, placementPosition, out placementPosition))
			{
				placementFailure = "У детали нет опоры в выбранном месте";
			}
			else if (!IsMountFree(SelectedConstruction, placementCar, placementPosition))
			{
				placementFailure = (flag ? "Щит перекрывает уже установленный щит" : (flag2 ? "Эта секция настила уже занята" : "Место занято оборудованием"));
			}
			else
			{
				placementFailure = InstallBlockReason(SelectedConstruction);
				placementValid = placementFailure.Length == 0;
			}
			if (constructionGhost != null)
			{
				constructionGhost.SetActive(!panelOpen);
				Vector3 vector = Vector3.zero;
				Vector3 localScale = new Vector3(0.7f, 0.65f, 0.7f);
				if (flag)
				{
					localScale = new Vector3(0.12f, 1.7f, ShieldLength(SelectedConstruction));
					vector = ShieldOffset(SelectedConstruction, placementPosition.x);
				}
				if (flag2)
				{
					localScale = new Vector3(0.9f, 0.2f, 0.9f);
					vector = Vector3.down * 0.1f;
				}
				constructionGhost.transform.localScale = localScale;
				constructionGhost.transform.position = placementCar.TransformPoint(placementPosition + vector);
				constructionGhost.transform.rotation = placementCar.rotation * Quaternion.Euler(0f, (flag2 || flag) ? 0f : placementYaw, 0f);
			}
			break;
		}
		if (placementCar == null && constructionGhost != null)
		{
			constructionGhost.SetActive(!panelOpen);
			constructionGhost.transform.position = ray.origin + ray.direction * 4f;
		}
		if (constructionGhost != null)
		{
			GameBootstrap.MakeGhost(constructionGhost, placementValid ? new Color(0.28f, 0.8f, 0.45f, 0.5f) : new Color(0.9f, 0.25f, 0.15f, 0.4f));
		}
		return placementValid;
	}

	public bool PlaceSelected(Camera camera)
	{
		if (ConstructionPending && !CanInstall(SelectedConstruction))
		{
			Notify(InstallBlockReason(SelectedConstruction));
			return false;
		}
		if (!UpdateConstructionPreview(camera) || placementCar == null)
		{
			Notify(placementFailure);
			return false;
		}
		int selectedConstruction = SelectedConstruction;
		bool num = Install(selectedConstruction, placementCar, placementPosition, placementYaw);
		if (num)
		{
			CancelConstruction();
		}
		return num;
	}

	public void HandleConstructionInput(Camera camera)
	{
		UpdateConstructionPreview(camera);
		if (SharedGameInput.PlaceDown)
		{
			PlaceSelected(camera);
		}
	}

	private static Mesh BeveledUnit()
	{
		if (bevelMesh != null)
		{
			return bevelMesh;
		}
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		List<Vector2> list3 = new List<Vector2>();
		Vector2[] array = new Vector2[8]
		{
			new Vector2(-0.42f, -0.5f),
			new Vector2(0.42f, -0.5f),
			new Vector2(0.5f, -0.42f),
			new Vector2(0.5f, 0.42f),
			new Vector2(0.42f, 0.5f),
			new Vector2(-0.42f, 0.5f),
			new Vector2(-0.5f, 0.42f),
			new Vector2(-0.5f, -0.42f)
		};
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				float y = i switch
				{
					2 => 0.42f, 
					1 => -0.42f, 
					0 => -0.5f, 
					_ => 0.5f, 
				};
				float num = ((i == 0 || i == 3) ? 0.86f : 1f);
				list.Add(new Vector3(array[j].x * num, y, array[j].y * num));
				list3.Add(new Vector2((float)j / 8f, (float)i / 3f));
			}
		}
		for (int k = 0; k < 3; k++)
		{
			for (int l = 0; l < 8; l++)
			{
				int num2 = k * 8 + l;
				int num3 = k * 8 + (l + 1) % 8;
				int num4 = num2 + 8;
				int num5 = num3 + 8;
				list2.AddRange(new int[6] { num2, num4, num3, num3, num4, num5 });
			}
		}
		for (int m = 1; m < 7; m++)
		{
			list2.AddRange(new int[3]
			{
				0,
				m,
				m + 1
			});
			list2.AddRange(new int[3]
			{
				24,
				25 + m,
				24 + m
			});
		}
		bevelMesh = new Mesh
		{
			name = "Original chamfered railway armor mesh"
		};
		bevelMesh.SetVertices(list);
		bevelMesh.SetUVs(0, list3);
		bevelMesh.SetTriangles(list2, 0);
		bevelMesh.RecalculateNormals();
		bevelMesh.RecalculateBounds();
		return bevelMesh;
	}

	private GameObject Armored(Transform parent, string name, Vector3 position, Vector3 size, Color color, Quaternion? rotation = null, bool collision = false)
	{
		GameObject obj = Part(parent, name, position, size, color, PrimitiveType.Cube, collision, rotation);
		obj.GetComponent<MeshFilter>().sharedMesh = BeveledUnit();
		return obj;
	}

	private void BuildEngineeredDetails()
	{
		for (int i = 0; i < Wagons.Count; i++)
		{
			Transform parent = Wagons[i];
			float num = ((i == 0) ? 14 : 9);
			for (int j = -1; j <= 1; j += 2)
			{
				Armored(parent, "Chamfered chassis side armor", new Vector3((float)j * 1.77f, 1.28f, 0f), new Vector3(0.13f, 0.5f, num - 0.8f), steel);
				for (int k = 0; k < ((i == 0) ? 6 : 4); k++)
				{
					float num2 = ((float)k - ((i == 0) ? 2.5f : 1.5f)) * 1.7f;
					Armored(parent, "Replaceable rusted armor panel", new Vector3((float)j * 1.82f, 1.48f, num2), new Vector3(0.12f, 0.56f, 1.5f), (k % 3 == 0) ? paint : steel);
					for (int l = 0; l < 2; l++)
					{
						Part(parent, "Armor plate captive bolt", new Vector3((float)j * 1.91f, 1.6f, num2 + ((l == 0) ? (-0.56f) : 0.56f)), new Vector3(0.1f, 0.035f, 0.1f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(0f, 0f, 90f));
					}
				}
				for (int m = -1; m <= 1; m += 2)
				{
					float num3 = (float)m * num * 0.32f;
					Armored(parent, "Cast bogie side frame", new Vector3((float)j * 1.42f, 0.84f, num3), new Vector3(0.16f, 0.32f, 2.25f), black);
					for (int n = -1; n <= 1; n += 2)
					{
						Part(parent, "Axle bearing housing", new Vector3((float)j * 1.47f, 0.85f, num3 + (float)n * 0.6f), new Vector3(0.22f, 0.32f, 0.35f), steel);
						for (int num4 = 0; num4 < 4; num4++)
						{
							Part(parent, "Suspension coil winding", new Vector3((float)j * 1.48f, 1.02f + (float)num4 * 0.045f, num3 + (float)n * 0.6f), new Vector3(0.21f, 0.012f, 0.21f), brass, PrimitiveType.Cylinder, collision: false);
						}
					}
				}
				for (int num5 = 0; num5 < 3; num5++)
				{
					Part(parent, "Localized field weld", new Vector3((float)j * 1.9f, 1.38f, (0f - num) * 0.22f + (float)num5 * 0.12f), new Vector3(0.025f, 0.025f, 0.8f), new Color(0.45f, 0.38f, 0.25f), PrimitiveType.Cube, collision: false, Quaternion.Euler(9f, 0f, 0f));
				}
				if (i > 0)
				{
					Part(parent, "Bolted equipment shelf", new Vector3((float)j * 1.39f, 4f, 0f), new Vector3(0.94f, 0.1f, 7.7f), steel);
					for (int num6 = -1; num6 <= 1; num6 += 2)
					{
						Part(parent, "Shelf load-bearing upright", new Vector3((float)j * 1.78f, 2.99f, (float)num6 * 3.7f), new Vector3(0.09f, 2.02f, 0.09f), brass);
					}
					for (int num7 = -1; num7 <= 1; num7 += 2)
					{
						Part(parent, "Shelf cross brace", new Vector3((float)j * 1.78f, 3.1f, num7 * 2), new Vector3(0.07f, 2.1f, 0.07f), steel, PrimitiveType.Cube, collision: false, Quaternion.Euler(num7 * 30, 0f, 0f));
					}
				}
			}
			if (i <= 0)
			{
				continue;
			}
			for (int num8 = 0; num8 < 8; num8++)
			{
				int num9 = (i - 1) * 8 + num8;
				if (num9 >= 22)
				{
					break;
				}
				int num10 = ((num8 % 2 != 0) ? 1 : (-1));
				float z = ((float)(num8 / 2) - 1.5f) * 1.45f;
				Armored(parent, "Secured resource drawer " + num9, new Vector3((float)num10 * 1.86f, 1.45f, z), new Vector3(0.16f, 0.34f, 1.1f), (num9 % 2 == 0) ? paint : steel);
				Part(parent, "Drawer retaining latch", new Vector3((float)num10 * 1.97f, 1.48f, z), new Vector3(0.04f, 0.11f, 0.25f), brass, PrimitiveType.Cube, collision: false);
			}
		}
		Transform parent2 = Wagons[0];
		Armored(parent2, "Chamfered engine hood", new Vector3(0f, 3.82f, 1.9f), new Vector3(3.45f, 0.25f, 8.7f), paint, null, collision: true);
		for (int num11 = -1; num11 <= 1; num11 += 2)
		{
			for (int num12 = 0; num12 < 5; num12++)
			{
				Armored(parent2, "Hinged engine service panel", new Vector3((float)num11 * 1.73f, 2.9f, (float)num12 * 1.5f - 1.3f), new Vector3(0.08f, 1.45f, 1.35f), (num12 == 2) ? steel : paint);
				Part(parent2, "Service handle", new Vector3((float)num11 * 1.8f, 3.25f, (float)num12 * 1.5f - 1.3f), new Vector3(0.06f, 0.06f, 0.25f), brass, PrimitiveType.Cube, collision: false);
			}
			Armored(parent2, "Locomotive nose cheek", new Vector3((float)num11 * 1.15f, 2.5f, 6.15f), new Vector3(1.25f, 1.2f, 0.38f), steel, Quaternion.Euler(0f, num11 * 16, 0f));
			Part(parent2, "Headlight protective brow", new Vector3((float)num11 * 0.95f, 3.73f, 6.3f), new Vector3(0.58f, 0.1f, 0.3f), steel, PrimitiveType.Cube, collision: false);
			for (int num13 = 0; num13 < 3; num13++)
			{
				Part(parent2, "Headlight protective grille", new Vector3((float)num11 * 0.95f + (float)(num13 - 1) * 0.12f, 3.5f, 6.41f), new Vector3(0.035f, 0.42f, 0.035f), brass, PrimitiveType.Cube, collision: false);
			}
		}
		for (int num14 = 1; num14 < Wagons.Count; num14++)
		{
			float num15 = Wagons[num14 - 1].localPosition.z - ((num14 == 1) ? 7f : 4.5f);
			float num16 = Wagons[num14].localPosition.z + 4.5f;
			float z2 = (num15 + num16) * 0.5f;
			Part(Consist, "Drawbar between coupled cars", new Vector3(0f, 1.1f, z2), new Vector3(0.25f, 0.25f, num15 - num16 + 0.15f), black);
			for (int num17 = -1; num17 <= 1; num17 += 2)
			{
				Part(Consist, "Coupler buffer compression head", new Vector3((float)num17 * 0.9f, 1.14f, z2), new Vector3(0.24f, 0.24f, 0.45f), steel, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			}
			Part(Consist, "Protected inter-car electrical conduit", new Vector3(0.48f, 1.3f, z2), new Vector3(0.06f, 0.07f, num15 - num16), brass, PrimitiveType.Cube, collision: false);
		}
	}

	private bool FindFreeEquipmentMount(out Transform car, out Vector3 position, int itemId = -1)
	{
		if (itemId == 80)
		{
			foreach (Transform wagon in Wagons)
			{
				float[] array = new float[2] { -1f, 1f };
				foreach (float num in array)
				{
					int num2 = DeckTileCount(WagonLength(wagon));
					for (int j = 0; j < num2; j++)
					{
						float z = DeckTileZ(j, num2);
						if (!HasDeckSupport(wagon, num, z))
						{
							car = wagon;
							position = new Vector3(num * 2.45f, 1.9f, z);
							return true;
						}
					}
				}
			}
			car = null;
			position = Vector3.zero;
			return false;
		}
		for (int k = 1; k < Wagons.Count; k++)
		{
			for (int l = -1; l <= 1; l += 2)
			{
				for (int m = 0; m < ((itemId >= 0 && itemId < 10) ? 4 : 7); m++)
				{
					Transform transform = Wagons[k];
					Vector3 vector = new Vector3((float)l * 1.39f, (k < 4) ? 4.06f : 1.91f, -3.3f + (float)m * ((itemId >= 0 && itemId < 10) ? 2.2f : 1.1f));
					bool flag = true;
					foreach (Transform equipmentRoot in EquipmentRoots)
					{
						if (equipmentRoot != null && equipmentRoot.parent == transform && Vector3.Distance(equipmentRoot.localPosition, vector) < (((itemId >= 0 && itemId < 10) || equipmentRoot.GetComponent<TrainEquipmentMarker>().Item < 10) ? 1.8f : 1f))
						{
							flag = false;
							break;
						}
					}
					if (flag)
					{
						car = transform;
						position = vector;
						return true;
					}
				}
			}
		}
		car = null;
		position = Vector3.zero;
		return false;
	}

	public bool MountHasSupport(Transform root)
	{
		Vector3 origin = root.position + Vector3.up * 0.08f;
		if (root.GetComponent<TrainEquipmentMarker>().Item == 80)
		{
			origin = root.parent.TransformPoint(new Vector3(Mathf.Sign(root.localPosition.x) * (gangways.Contains(root.parent) ? 0.47f : 1.94f), 1.98f, root.localPosition.z));
		}
		Physics.SyncTransforms();
		RaycastHit[] array = Physics.RaycastAll(origin, Vector3.down, 0.24f, -5, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!raycastHit.transform.IsChildOf(root) && raycastHit.transform.IsChildOf(Consist) && raycastHit.normal.y > 0.55f)
			{
				return true;
			}
		}
		return false;
	}

	private bool SnapMountToSupport(Transform car, Vector3 wanted, out Vector3 supported)
	{
		float num = (HasDeckSupport(car, Mathf.Sign(wanted.x), wanted.z) ? 2.45f : 1.85f);
		supported = wanted;
		if (!float.IsFinite(wanted.x + wanted.y + wanted.z) || Mathf.Abs(wanted.x) > num || Mathf.Abs(wanted.z) > ((car == Wagons[0]) ? 7f : 4.3f))
		{
			return false;
		}
		RaycastHit[] array = Physics.RaycastAll(car.TransformPoint(wanted) + Vector3.up * 0.3f, Vector3.down, 6f, -5, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			RaycastHit raycastHit = array2[num2];
			if (raycastHit.transform.IsChildOf(car) && raycastHit.normal.y > 0.55f && (raycastHit.transform.name == "Deck extension floor" || raycastHit.transform.GetComponentInParent<TrainEquipmentMarker>() == null))
			{
				supported = car.InverseTransformPoint(raycastHit.point) + Vector3.up * 0.01f;
				if (!(Mathf.Abs(supported.x) > 0.75f))
				{
					return supported.y > 4.9f;
				}
				return true;
			}
		}
		return false;
	}

	private float WagonLength(Transform car)
	{
		if (!(car == Wagons[0]))
		{
			if (!gangways.Contains(car))
			{
				return 9f;
			}
			return car.GetChild(0).localScale.z;
		}
		return 14f;
	}

	private static int DeckTileCount(float length)
	{
		return Mathf.FloorToInt(length / 0.9f + 0.001f);
	}

	private static float DeckTileZ(int tile, int count)
	{
		return ((float)tile - (float)(count - 1) * 0.5f) * 0.9f;
	}

	private Vector3 DeckExtensionPosition(Transform car, float side, float z)
	{
		int num = DeckTileCount(WagonLength(car));
		int tile = Mathf.Clamp(Mathf.RoundToInt(z / 0.9f + (float)(num - 1) * 0.5f), 0, num - 1);
		return new Vector3(side * (gangways.Contains(car) ? 0.925f : 2.45f), 1.9f, DeckTileZ(tile, num));
	}

	internal float BoardingLane(Transform car, float side, float z)
	{
		if (!HasDeckSupport(car, side, z, 0.62f))
		{
			return 1.53f;
		}
		return 2.4f;
	}

	private static float ShieldLength(int id)
	{
		if (id != 81)
		{
			return 1.65f;
		}
		return 3.1f;
	}

	private static Vector3 ShieldOffset(int id, float x)
	{
		return new Vector3(Mathf.Sign(x) * 0.74f, (id == 81) ? 0.55f : 0.45f, 0f);
	}

	private bool ResolveMount(int id, Transform car, Vector3 wanted, out Vector3 pose)
	{
		pose = wanted;
		if (!float.IsFinite(wanted.x + wanted.y + wanted.z))
		{
			return false;
		}
		if (gangways.Contains(car))
		{
			if (id != 80)
			{
				return false;
			}
			float side = ((Mathf.Abs(wanted.x) > 0.05f) ? Mathf.Sign(wanted.x) : 1f);
			pose = DeckExtensionPosition(car, side, wanted.z);
			return true;
		}
		if (!Wagons.Contains(car))
		{
			return false;
		}
		float num = Mathf.Sign(wanted.x);
		if (id == 80)
		{
			pose = DeckExtensionPosition(car, num, wanted.z);
			return Mathf.Abs(wanted.x) > 0.1f;
		}
		if (DeathTrainCatalogue.IsShield(id))
		{
			float num2 = ((car == Wagons[0]) ? 7f : 4.5f) - ShieldLength(id) * 0.5f - 0.05f;
			float z = Mathf.Clamp(wanted.z, 0f - num2, num2);
			pose = new Vector3(num * (HasDeckSupport(car, num, z, ShieldLength(id)) ? 2.45f : 1.39f), 1.91f, z);
			return Mathf.Abs(wanted.x) > 0.1f;
		}
		return SnapMountToSupport(car, wanted, out pose);
	}

	private bool HasDeckExtension(Transform car, float side)
	{
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			if (equipmentRoot != null && equipmentRoot.parent == car && Mathf.Sign(equipmentRoot.localPosition.x) == side && equipmentRoot.GetComponent<TrainEquipmentMarker>().Item == 80)
			{
				return true;
			}
		}
		return false;
	}

	private bool HasDeckSupport(Transform car, float side, float z, float length = 0f)
	{
		float num = z - length * 0.5f;
		float num2 = z + length * 0.5f;
		do
		{
			float num3 = num;
			foreach (Transform equipmentRoot in EquipmentRoots)
			{
				if (equipmentRoot == null || equipmentRoot.parent != car || Mathf.Sign(equipmentRoot.localPosition.x) != side)
				{
					continue;
				}
				TrainEquipmentMarker component = equipmentRoot.GetComponent<TrainEquipmentMarker>();
				if (component.Item != 80)
				{
					continue;
				}
				float num4 = (component.LegacyDeck ? WagonLength(car) : 0.9f) * 0.5f;
				float z2 = equipmentRoot.localPosition.z;
				if (num >= z2 - num4 - 0.004f && num <= z2 + num4 + 0.004f)
				{
					if (length == 0f)
					{
						return true;
					}
					num3 = Mathf.Max(num3, z2 + num4);
				}
			}
			if (num3 <= num)
			{
				return false;
			}
			num = num3;
		}
		while (num < num2 - 0.004f);
		return true;
	}

	private void RefreshDeckRail(Transform car, float side)
	{
		foreach (Transform item in car)
		{
			if ((!(item.name != "Safety handrail upright") || !(item.name != "Safety top rail")) && Mathf.Sign(item.localPosition.x) == side)
			{
				Vector3 localPosition = item.localPosition;
				localPosition.x = side * (HasDeckSupport(car, side, localPosition.z) ? 2.86f : 1.96f);
				item.localPosition = localPosition;
			}
		}
	}

	private void BuildDeckExtension(Transform root, bool legacy)
	{
		float num = Mathf.Sign(root.localPosition.x);
		float num2 = (legacy ? WagonLength(root.parent) : 0.9f);
		Part(root, "Deck extension floor", new Vector3(0f, -0.1f, 0f), new Vector3(0.9f, 0.2f, num2), steel);
		int num3 = (legacy ? 1 : 0);
		for (int i = -num3; i <= num3; i++)
		{
			Part(root, "Outrigger floor bracket", new Vector3((0f - num) * 0.26f, -0.3f, (float)i * num2 * 0.36f), new Vector3(0.8f, 0.16f, 0.16f), brass, PrimitiveType.Cube, collision: false);
		}
		RefreshDeckRail(root.parent, num);
	}

	private void MoveShieldsToExtendedSide(Transform car, float side)
	{
		Physics.SyncTransforms();
		int num = Wagons.IndexOf(car);
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			if (equipmentRoot == null || equipmentRoot.parent != car || Mathf.Sign(equipmentRoot.localPosition.x) != side)
			{
				continue;
			}
			int item = equipmentRoot.GetComponent<TrainEquipmentMarker>().Item;
			if (!DeathTrainCatalogue.IsShield(item))
			{
				continue;
			}
			Vector3 localPosition = equipmentRoot.localPosition;
			if (!ResolveMount(item, car, localPosition, out var pose))
			{
				continue;
			}
			equipmentRoot.localPosition = pose;
			foreach (TrainMount mount in Mounts)
			{
				if (mount.car == num && mount.item == item && mount.position == localPosition)
				{
					mount.position = pose;
					break;
				}
			}
		}
	}

	private float JunctionStart(int station)
	{
		return StationZ(station) - 325f;
	}

	private float BypassOffset(int station, float z)
	{
		float num = (z - JunctionStart(station)) / 174f;
		if (num <= 0f || num >= 1f)
		{
			return 0f;
		}
		return (float)(-StationSide(station)) * 8.5f * Mathf.Pow(Mathf.Sin(num * MathF.PI), 2f);
	}

	public float CenterOfTrackAt(float z)
	{
		if (z >= 18140f && z <= 18437f)
		{
			if (!bridgeBypass)
			{
				return 0f;
			}
			return BridgeRouteX(z);
		}
		if (bypassStations.Count == 0)
		{
			return 0f;
		}
		int num = FirstStationAhead(z);
		if (FixedRouteIntersects(JunctionStart(num)))
		{
			return 0f;
		}
		if (!bypassStations.Contains(num))
		{
			return 0f;
		}
		return BypassOffset(num, z);
	}

	private Vector3 RouteTravel(Vector3 position, float along)
	{
		return new Vector3(CenterOfTrackAt(position.z + along) - CenterOfTrackAt(position.z), 0f, along);
	}

	private void AlignConsistToRoute()
	{
		Vector3 position = Consist.position;
		position.x = CenterOfTrackAt(position.z);
		Consist.position = position;
		for (int i = 0; i < Wagons.Count; i++)
		{
			Transform part = Wagons[i];
			float roll = Mathf.Sin(Time.time * 2.6f + (float)i * 0.8f) * Mathf.Clamp01(Speed / 8f) * 0.23f;
			AlignRoutePart(part, roll);
		}
		foreach (Transform routeFollower in routeFollowers)
		{
			AlignRoutePart(routeFollower, 0f);
		}
	}

	private void AlignRoutePart(Transform part, float roll)
	{
		Vector3 localPosition = part.localPosition;
		float num = Consist.position.z + localPosition.z;
		localPosition.x = CenterOfTrackAt(num) - Consist.position.x;
		part.localPosition = localPosition;
		float f = (CenterOfTrackAt(num + 1f) - CenterOfTrackAt(num - 1f)) * 0.5f;
		part.localRotation = Quaternion.Euler(0f, Mathf.Atan(f) * 57.29578f, roll);
	}

	private bool ApproachingSwitch(out int station)
	{
		if (InBridgeArea)
		{
			station = -1;
			return AtBridgeSwitch;
		}
		station = FirstStationAhead(Consist.position.z + 325f + 7f);
		float num = JunctionStart(station) - Consist.position.z;
		if (num >= 7f && num < 238f)
		{
			return !FixedRouteIntersects(JunctionStart(station));
		}
		return false;
	}

	private void UpdateJunction()
	{
		if (InBridgeArea)
		{
			if (junctionRails != null)
			{
				UnityEngine.Object.Destroy(junctionRails.gameObject);
			}
			junctionRails = null;
			signal = null;
			displayedJunction = -1;
			if (Driving && !panelOpen && SharedGameInput.JunctionDown)
			{
				ToggleRouteSwitch();
			}
			return;
		}
		int num = FirstStationAhead(Consist.position.z + 100f);
		float num2 = JunctionStart(num);
		if (displayedJunction != num || Mathf.Abs(displayedPosition - num2) > 0.1f)
		{
			if (junctionRails != null)
			{
				UnityEngine.Object.Destroy(junctionRails.gameObject);
			}
			junctionRails = null;
			signal = null;
			displayedJunction = -1;
		}
		if (junctionRails == null && num2 > 0f && Mathf.Abs(Consist.position.z - num2) < 445f && !FixedRouteIntersects(num2))
		{
			displayedJunction = num;
			displayedPosition = num2;
			junctionRails = new GameObject("Rail switch and bypass").transform;
			junctionRails.SetParent(base.transform, worldPositionStays: false);
			for (int i = 0; i < 44; i++)
			{
				float z = num2 + (float)i * 174f / 44f;
				float z2 = num2 + (float)(i + 1) * 174f / 44f;
				Vector3 vector = new Vector3(BypassOffset(num, z), 0.16f, z);
				Vector3 vector2 = new Vector3(BypassOffset(num, z2), 0.16f, z2);
				Vector3 vector3 = vector2 - vector;
				Vector3 normalized = Vector3.Cross(Vector3.up, vector3).normalized;
				Quaternion value = Quaternion.LookRotation(vector3);
				for (int j = -1; j <= 1; j += 2)
				{
					Part(junctionRails, "Bypass rail", (vector + vector2) * 0.5f + normalized * j * 1.1f, new Vector3(0.15f, 0.2f, vector3.magnitude + 0.1f), steel, PrimitiveType.Cube, collision: true, value);
				}
				Part(junctionRails, "Bypass sleeper", (vector + vector2) * 0.5f - Vector3.up * 0.18f, new Vector3(3f, 0.18f, 0.34f), paint, PrimitiveType.Cube, collision: false, value);
			}
			Part(junctionRails, "Switch control post", new Vector3(2.35f, 1f, num2 - 5f), new Vector3(0.18f, 2.1f, 0.2f), steel);
			signal = Mark(junctionRails, "", new Vector3(2.35f, 2.05f, num2 - 5f), 0.063f);
			RefreshSwitchSignal();
		}
		if (Driving && !panelOpen && SharedGameInput.JunctionDown)
		{
			ToggleRouteSwitch();
		}
	}

	private static bool FixedRouteIntersects(float start)
	{
		if (!(start <= 18437f) || !(start + 174f >= 18140f))
		{
			if (start <= 85140f)
			{
				return start + 174f >= 84880f;
			}
			return false;
		}
		return true;
	}

	private bool ToggleRouteSwitch()
	{
		if (!ApproachingSwitch(out var station))
		{
			Notify("Стрелка переключается перед развилкой");
			return false;
		}
		if (station < 0)
		{
			bridgeBypass = !bridgeBypass;
			Achievements.Unlock("train-switch");
			RefreshBridgeSignal();
			Notify(bridgeBypass ? "Стрелка переведена на безопасный объезд" : "Стрелка ведёт к разрушенному мосту");
			SaveRun();
			return true;
		}
		if (!bypassStations.Remove(station))
		{
			bypassStations.Add(station);
		}
		RefreshSwitchSignal();
		Notify(bypassStations.Contains(station) ? "Стрелка: обходной путь" : "Стрелка: главный путь");
		SaveRun();
		return true;
	}

	private void RefreshSwitchSignal()
	{
		if (!(signal == null))
		{
			bool flag = bypassStations.Contains(displayedJunction);
			signal.text = (flag ? "ОБХОД" : "ГЛАВНЫЙ");
			signal.color = (flag ? new Color(1f, 0.68f, 0.18f) : new Color(0.58f, 1f, 0.49f));
		}
	}

	private void BuildDunes()
	{
		base.gameObject.AddComponent<TrainCanyon>().Initialize(this);
		base.gameObject.AddComponent<TrainHorizon>().Initialize(this);
	}

	private void UpdateLandscapeRegion()
	{
		int num = TrainCanyon.RegionAt(Consist.position.z);
		if (num != displayedTerrain)
		{
			displayedTerrain = num;
			Notify(TrainCanyon.RegionName(num));
		}
	}

	private void BuildTrackDust(Transform wagon)
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			return;
		}
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = ((float)j + 0.5f) * 2f / 64f - 1f;
				float num2 = ((float)i + 0.5f) * 2f / 64f - 1f;
				float num3 = Mathf.Clamp01(1f - num * num - num2 * num2);
				float num4 = 0.68f + 0.32f * Mathf.PerlinNoise((float)j * 0.12f, (float)i * 0.12f);
				array[i * 64 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(255f * num3 * num3 * num4));
			}
		}
		trackDustTexture = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: true, linear: true)
		{
			wrapMode = TextureWrapMode.Clamp
		};
		trackDustTexture.SetPixels32(array);
		trackDustTexture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		trackDustMaterial = new Material(shader)
		{
			name = "Original rail dust",
			mainTexture = trackDustTexture
		};
		GameObject gameObject = new GameObject("Trailing rail dust");
		gameObject.transform.SetParent(wagon, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.19f, -3.4f);
		trackDust = gameObject.AddComponent<ParticleSystem>();
		trackDust.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = trackDust.main;
		main.playOnAwake = false;
		main.loop = true;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = 100;
		main.startLifetime = new ParticleSystem.MinMaxCurve(1.15f, 2.3f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.8f);
		main.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.96f);
		main.startRotation = new ParticleSystem.MinMaxCurve(-MathF.PI, MathF.PI);
		ParticleSystem.EmissionModule emission = trackDust.emission;
		emission.rateOverTime = 0f;
		ParticleSystem.ShapeModule shape = trackDust.shape;
		shape.shapeType = ParticleSystemShapeType.Cone;
		shape.angle = 62f;
		shape.radius = 1.27f;
		shape.rotation = new Vector3(-55f, 0f, 0f);
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = trackDust.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.15f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = gradient;
		ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = trackDust.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(2.5f, AnimationCurve.Linear(0f, 0.3f, 1f, 1f));
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = trackDustMaterial;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
		trackDust.Play();
	}

	private void UpdateTrackDust(float darkness)
	{
		if (!(trackDust == null))
		{
			ParticleSystem.EmissionModule emission = trackDust.emission;
			float num = Mathf.InverseLerp(1.8f, 19f, Speed);
			emission.rateOverTime = num * 12f * EngineerGraphics.Effects;
			ParticleSystem.MainModule main = trackDust.main;
			main.startColor = Color.Lerp(new Color(0.58f, 0.43f, 0.28f, 0.46f), new Color(0.24f, 0.27f, 0.33f, 0.36f), darkness);
		}
	}

	private void DecorateLocomotive(Transform locomotive, Transform plow)
	{
		Color color = new Color(0.78f, 0.49f, 0.18f);
		Color color2 = new Color(0.31f, 0.19f, 0.12f);
		for (int i = -1; i <= 1; i += 2)
		{
			Armored(locomotive, "Stamped operating number plate", new Vector3((float)i * 1.79f, 3.26f, 3.18f), new Vector3(0.07f, 0.36f, 1.05f), color2);
			Mark(locomotive, "ED 017", new Vector3((float)i * 1.83f, 3.235f, 3.18f), 0.017f, Quaternion.Euler(0f, -i * 90, 0f)).color = new Color(0.87f, 0.8f, 0.64f);
			Part(locomotive, "Rain gutter under cab roof", new Vector3((float)i * 2.04f, 5.52f, -5f), new Vector3(0.075f, 0.075f, 3.21f), steel, PrimitiveType.Cube, collision: false);
			Part(locomotive, "Riveted yellow visibility band", new Vector3((float)i * 1.74f, 2.32f, 1.22f), new Vector3(0.05f, 0.09f, 5.2f), color, PrimitiveType.Cube, collision: false);
		}
		Part(locomotive, "Recessed cooling grille", new Vector3(0f, 2.87f, 6.24f), new Vector3(1.18f, 1.28f, 0.12f), black, PrimitiveType.Cube, collision: false);
		for (int j = 0; j < 9; j++)
		{
			Part(locomotive, "Metal cooling grille fin", new Vector3(0f, 2.37f + (float)j * 0.125f, 6.315f), new Vector3(1.08f, 0.032f, 0.064f), steel, PrimitiveType.Cube, collision: false);
		}
		for (int k = -3; k <= 3; k++)
		{
			Part(plow, "Weathered warning paint stripe", new Vector3((float)k * 0.128f, -0.07f, 0.523f), new Vector3(0.061f, 0.62f, 0.008f), color, PrimitiveType.Cube, collision: false, Quaternion.Euler(0f, 0f, (k < 0) ? (-11) : 11));
		}
		if (TrainCanyon.ErodedRoute)
		{
			AddLocomotiveSheetMetal(locomotive, color);
		}
		if (TrainCanyon.DetailedTrackside)
		{
			AddLocomotiveFrontDetails(locomotive);
		}
	}

	private void AddLocomotiveFrontDetails(Transform locomotive)
	{
		Color color = new Color(0.22f, 0.35f, 0.44f);
		Color color2 = new Color(0.78f, 0.6f, 0.35f);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(locomotive, "Painted lower engine apron", new Vector3((float)i * 1.72f, 2.06f, 1.86f), new Vector3(0.065f, 0.32f, 8.41f), color, PrimitiveType.Cube, collision: false);
			Part(locomotive, "Enamel trim under engine hood", new Vector3((float)i * 1.757f, 2.16f, 1.84f), new Vector3(0.014f, 0.037f, 8.28f), color2, PrimitiveType.Cube, collision: false);
			Part(locomotive, "Inset front grille cheek", new Vector3((float)i * 1.11f, 2.72f, 6.26f), new Vector3(0.83f, 1.15f, 0.14f), color, PrimitiveType.Cube, collision: false);
			Part(locomotive, "Raised headlamp collar", new Vector3((float)i * 0.95f, 3.5f, 6.25f), new Vector3(0.48f, 0.07f, 0.48f), black, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			Part(locomotive, "Front inspection step", new Vector3((float)i * 1.32f, 1.61f, 6.42f), new Vector3(0.65f, 0.11f, 0.43f), color, PrimitiveType.Cube, collision: false);
			for (int j = 0; j < 4; j++)
			{
				float y = ((j < 2) ? 2.22f : 3.18f);
				float x = (float)i * ((j % 2 == 0) ? 0.79f : 1.42f);
				Part(locomotive, "Apron panel rivet", new Vector3(x, y, 6.343f), new Vector3(0.064f, 0.031f, 0.064f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			}
		}
	}

	private void AddLocomotiveSheetMetal(Transform locomotive, Color signalPaint)
	{
		Color color = new Color(0.15f, 0.17f, 0.16f);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(locomotive, "Inset engine service grille", new Vector3((float)i * 1.67f, 3.19f, 1.86f), new Vector3(0.14f, 1.09f, 1.7f), color, PrimitiveType.Cube, collision: false);
			for (int j = 0; j < 6; j++)
			{
				Part(locomotive, "Pressed radiator louver", new Vector3((float)i * 1.756f, 2.81f + (float)j * 0.15f, 1.86f), new Vector3(0.045f, 0.069f, 1.6f), steel, PrimitiveType.Cube, collision: false, Quaternion.Euler(0f, 0f, i * 18));
			}
			Part(locomotive, "Handrail along engine hood", new Vector3((float)i * 1.94f, 3.58f, 3.46f), new Vector3(0.055f, 0.055f, 4.25f), signalPaint, PrimitiveType.Cube, collision: false);
			for (int k = 0; k < 3; k++)
			{
				Part(locomotive, "Handrail stanchion", new Vector3((float)i * 1.94f, 3.18f, 1.45f + (float)k * 1.97f), new Vector3(0.051f, 0.8f, 0.051f), steel, PrimitiveType.Cube, collision: false);
			}
			Part(locomotive, "Cab access handhold", new Vector3((float)i * 2.04f, 4.05f, -4.19f), new Vector3(0.055f, 0.77f, 0.055f), signalPaint, PrimitiveType.Cube, collision: false);
		}
	}

	private TextMesh Mark(Transform parent, string text, Vector3 position, float size = 0.045f, Quaternion? rotation = null)
	{
		GameObject gameObject = new GameObject("Identification: " + text.Replace('\n', ' '));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		if (rotation.HasValue)
		{
			gameObject.transform.localRotation = rotation.Value;
		}
		TextMesh textMesh = gameObject.AddComponent<TextMesh>();
		textMesh.text = text;
		textMesh.font = UnityEngine.Resources.Load<Font>("gamefont") ?? UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		textMesh.fontSize = 42;
		textMesh.characterSize = size;
		textMesh.anchor = TextAnchor.MiddleCenter;
		textMesh.alignment = TextAlignment.Center;
		textMesh.color = new Color(1f, 0.88f, 0.57f);
		gameObject.GetComponent<MeshRenderer>().sharedMaterial = textMesh.font.material;
		return textMesh;
	}

	private Transform AmmoCrate(Transform parent, Vector3 position, int caliber, int quantity, string bodyName = "Ammunition crate")
	{
		Transform transform = new GameObject("Marked ammo crate / " + DeathTrainCatalogue.Calibers[caliber - 1]).transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = position;
		Armored(transform, bodyName, new Vector3(0f, 0.35f, 0f), new Vector3(0.72f, 0.7f, 0.82f), new Color(0.24f, 0.28f, 0.15f), null, collision: true);
		Part(transform, "Reinforced lid", new Vector3(0f, 0.73f, 0f), new Vector3(0.77f, 0.06f, 0.87f), steel);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(transform, "Ammunition case retaining strap", new Vector3((float)i * 0.25f, 0.37f, 0f), new Vector3(0.045f, 0.71f, 0.84f), brass, PrimitiveType.Cube, collision: false);
			Part(transform, "Positive locking latch", new Vector3((float)i * 0.24f, 0.56f, -0.43f), new Vector3(0.08f, 0.13f, 0.045f), brass, PrimitiveType.Cube, collision: false);
			Part(transform, "Lifting handle", new Vector3((float)i * 0.39f, 0.43f, 0f), new Vector3(0.035f, 0.07f, 0.28f), steel, PrimitiveType.Cube, collision: false);
			for (int j = -1; j <= 1; j += 2)
			{
				Part(transform, "Handle attachment bracket", new Vector3((float)i * 0.37f, 0.43f, (float)j * 0.15f), new Vector3(0.07f, 0.12f, 0.05f), steel, PrimitiveType.Cube, collision: false);
			}
		}
		Part(transform, "Recessed ammunition data plate", new Vector3(0f, 0.34f, -0.418f), new Vector3(0.47f, 0.29f, 0.018f), black, PrimitiveType.Cube, collision: false);
		Mark(transform, "БОЕПРИПАСЫ\n" + DeathTrainCatalogue.Calibers[caliber - 1] + " · " + quantity + " шт.", new Vector3(0f, 0.35f, -0.431f), 0.022f);
		Mark(transform, DeathTrainCatalogue.Calibers[caliber - 1], new Vector3(0f, 0.77f, 0f), 0.035f, Quaternion.Euler(90f, 0f, 0f));
		return transform;
	}

	private void DecorateCargo()
	{
		List<GameObject> list = new List<GameObject>();
		MeshRenderer[] componentsInChildren = Wagons[3].GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			if (new string[8] { "Ammunition crate", "Gun rotation ring", "Gun shield", "Cannon breech", "Cannon barrel", "Anchored cannon pedestal", "Cannon recoil linkage", "Shield mounting bracket" }.ContainsName(meshRenderer.name))
			{
				list.Add(meshRenderer.gameObject);
			}
		}
		foreach (GameObject item in list)
		{
			item.SetActive(value: false);
			UnityEngine.Object.Destroy(item);
		}
		Part(Wagons[3], "Load-bearing rear artillery pedestal", new Vector3(0f, 2.55f, 0.2f), new Vector3(0.65f, 1.3f, 0.65f), steel);
		for (int j = 0; j < 4; j++)
		{
			AmmoCrate(Wagons[3], new Vector3((j % 2 == 0) ? (-1.3f) : 1.3f, 1.91f, -2.7f + (float)(j / 2) * 1.2f), j switch
			{
				2 => 1, 
				1 => 2, 
				0 => 10, 
				_ => 3, 
			}, (j == 0) ? 12 : 90);
		}
	}

	private void BuildCannonModel(Transform pivot, int caliber)
	{
		bool flag = caliber >= 5;
		bool flag2 = caliber == 11;
		float num = (flag2 ? 0.46f : (0.05f + (float)caliber * 0.012f));
		float num2 = (flag2 ? 3.05f : (flag ? 1.8f : 1.15f));
		Part(pivot, "Traversing gun base", new Vector3(0f, 0.12f, 0f), new Vector3(0.68f, 0.24f, 0.68f), steel, PrimitiveType.Cylinder);
		Part(pivot, "Caliber " + caliber + " recoil cradle", new Vector3(0f, 0.43f, 0f), flag2 ? new Vector3(0.68f, 0.5f, 1.1f) : new Vector3(0.32f, 0.38f, 0.67f), paint);
		Part(pivot, "Working caliber barrel", new Vector3(0f, 0.49f, num2 * 0.5f + 0.2f), new Vector3(num, num2 * 0.5f, num), black, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
		Part(pivot, "Muzzle brake", new Vector3(0f, 0.49f, num2 + 0.25f), new Vector3(num * 1.7f, 0.13f, num * 1.7f), steel, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
		for (int i = -1; i <= 1; i += 2)
		{
			Part(pivot, "Gun shield wing", new Vector3((float)i * 0.25f, 0.64f, 0.35f), new Vector3(0.18f, 0.65f, 0.1f), paint, PrimitiveType.Cube, collision: false);
			Part(pivot, "Recoil cylinder", new Vector3((float)i * 0.19f, 0.46f, 0.3f), new Vector3(0.07f, 0.4f, 0.07f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
		}
		Mark(pivot, DeathTrainCatalogue.Calibers[caliber - 1], new Vector3(0f, 0.65f, -0.35f), 0.025f);
	}

	private void BuildItemModel(Transform root, TrainItem item)
	{
		int tier = item.Tier;
		float num = (float)(tier - 1) / 9f;
		Color color = new Color(0.18f, 0.34f, 0.28f);
		switch (item.Family)
		{
		case 0:
		{
			float num2 = Mathf.Sign(root.localPosition.x);
			if (num2 == 0f)
			{
				num2 = 1f;
			}
			for (int n = -1; n <= 1; n += 2)
			{
				Part(root, "Exterior armor hanger", new Vector3(num2 * 0.36f, 0.18f, (float)n * 0.34f), new Vector3(0.82f, 0.1f, 0.09f), brass, PrimitiveType.Cube, collision: false);
			}
			Armored(root, "Wide external protective sheet", ShieldOffset(item.Id, num2), new Vector3(0.12f, 1.5f + num * 0.3f, ShieldLength(item.Id)), steel, null, collision: true);
			if (item.Id == 81)
			{
				for (int num3 = -1; num3 <= 1; num3 += 2)
				{
					Part(root, "Outer armor mounting bracket", new Vector3(num2 * 0.47f, 0.14f, (float)num3 * 0.9f), new Vector3(0.64f, 0.14f, 0.15f), brass, PrimitiveType.Cube, collision: false);
					Part(root, "Wide shield reinforcement", new Vector3(num2 * 0.82f, 0.55f, (float)num3 * 1.03f), new Vector3(0.07f, 1.48f, 0.085f), brass, PrimitiveType.Cube, collision: false);
				}
			}
			else
			{
				for (int num4 = 0; num4 < 2 + tier / 3; num4++)
				{
					Part(root, "Armor reinforcement rib", new Vector3(num2 * 0.82f, -0.55f, -0.65f + (float)num4 * 1.3f / (float)(1 + tier / 3)), new Vector3(0.06f, 1.4f, 0.06f), brass, PrimitiveType.Cube, collision: false);
				}
			}
			break;
		}
		case 1:
		{
			int num5 = 2 + (tier - 1) % 5;
			bool flag = tier > 5;
			for (int num6 = 0; num6 < num5; num6++)
			{
				float z = ((float)num6 - (float)(num5 - 1) * 0.5f) * (0.66f / (float)num5);
				Part(root, "Battery cell " + tier + "." + num6, new Vector3(0f, 0.4f, z), new Vector3(0.56f, flag ? 0.29f : 0.58f, 0.58f / (float)num5), color, flag ? PrimitiveType.Cylinder : PrimitiveType.Cube);
				for (int num7 = -1; num7 <= 1; num7 += 2)
				{
					Part(root, "Battery terminal " + num7, new Vector3((float)num7 * 0.17f, 0.72f, z), new Vector3(0.06f, 0.05f, 0.06f), (num7 == 1) ? paint : brass, PrimitiveType.Cylinder, collision: false);
				}
			}
			Part(root, "Battery retaining cage", new Vector3(0f, 0.17f, 0f), new Vector3(0.65f, 0.1f, 0.69f), steel);
			Part(root, "Insulated busbar", new Vector3(0.17f, 0.78f, 0f), new Vector3(0.06f, 0.04f, 0.66f), brass, PrimitiveType.Cube, collision: false);
			Mark(root, "АКБ / " + tier * 150 + " Wh", new Vector3(0f, 0.4f, -0.38f), 0.027f);
			break;
		}
		case 2:
		{
			Part(root, "Tilted solar module", new Vector3(0f, 0.33f, 0f), new Vector3(0.72f, 0.08f, 0.82f), new Color(0.055f, 0.16f, 0.27f), PrimitiveType.Cube, collision: true, Quaternion.Euler(-12f, 0f, 0f));
			for (int j = 0; j < 3 + tier % 4; j++)
			{
				Part(root, "Photovoltaic wafer grid", new Vector3(0f, 0.39f, ((float)j - (float)(2 + tier % 4) * 0.5f) * (0.73f / (float)(3 + tier % 4))), new Vector3(0.69f, 0.015f, 0.012f), brass, PrimitiveType.Cube, collision: false);
			}
			for (int k = -1; k <= 1; k += 2)
			{
				Part(root, "Solar adjustable support", new Vector3((float)k * 0.28f, 0.2f, 0f), new Vector3(0.06f, 0.21f, 0.6f), steel);
			}
			break;
		}
		case 3:
		{
			Armored(root, "Battery charger enclosure " + tier, new Vector3(0f, 0.42f, 0f), new Vector3(0.58f, 0.62f, 0.5f), brass, null, collision: true);
			for (int l = 0; l < 1 + tier % 3; l++)
			{
				Part(root, "Charge current meter", new Vector3(((float)l - (float)(tier % 3) * 0.5f) * 0.15f, 0.58f, -0.26f), new Vector3(0.11f, 0.09f, 0.02f), new Color(0.2f, 0.7f, 0.46f), PrimitiveType.Cube, collision: false);
			}
			Part(root, "Insulated charging cable", new Vector3(0.31f, 0.25f, 0f), new Vector3(0.07f, 0.3f, 0.42f), black, PrimitiveType.Cube, collision: false);
			Mark(root, "CHG " + tier * 2 + " A", new Vector3(0f, 0.32f, -0.27f), 0.027f);
			break;
		}
		case 4:
		{
			if (item.Id == 82)
			{
				BuildWindGenerator(root);
				break;
			}
			Part(root, "Generator engine block", new Vector3(0f, 0.39f, 0f), new Vector3(0.48f, 0.42f, 0.6f), paint);
			Part(root, "Generator alternator", new Vector3(0f, 0.38f, 0.24f), new Vector3(0.44f, 0.2f, 0.44f), steel, PrimitiveType.Cylinder, collision: true, Quaternion.Euler(90f, 0f, 0f));
			Part(root, "Generator fuel reservoir", new Vector3(0f, 0.69f, -0.08f), new Vector3(0.55f, 0.15f, 0.44f), color);
			Part(root, "Generator exhaust", new Vector3(0.27f, 0.67f, 0.2f), new Vector3(0.045f, 0.23f, 0.045f), black, PrimitiveType.Cylinder, collision: false);
			for (int m = 0; m < 2 + tier % 4; m++)
			{
				Part(root, "Cooling fin", new Vector3(-0.25f, 0.3f + (float)m * 0.055f, 0f), new Vector3(0.025f, 0.025f, 0.45f), brass, PrimitiveType.Cube, collision: false);
			}
			break;
		}
		case 5:
			Part(root, "Braced gun pedestal", new Vector3(0f, 0.45f, 0f), new Vector3(0.21f, 0.67f, 0.21f), steel);
			AttachGun(root, tier, new Vector3(0f, 0.78f, 0f), makeVisual: true);
			break;
		case 6:
		{
			Armored(root, "Electrical distribution module " + tier, new Vector3(0f, 0.36f, 0f), new Vector3(0.55f, 0.45f, 0.44f), steel, null, collision: true);
			for (int i = 0; i < 2 + tier % 5; i++)
			{
				Part(root, "Independent fused copper connection", new Vector3(((float)i - (float)(1 + tier % 5) * 0.5f) * 0.08f, 0.63f, 0f), new Vector3(0.04f, 0.09f, 0.34f), brass, PrimitiveType.Cube, collision: false);
			}
			Mark(root, "GRID / " + tier, new Vector3(0f, 0.36f, -0.235f), 0.03f);
			break;
		}
		case 7:
			BuildSupplyModel(root, tier);
			break;
		}
		if (item.Family != 0)
		{
			Mark(root, "ED-" + (item.Id + 1).ToString("00"), new Vector3(0f, 0.16f, -0.39f), 0.018f);
		}
	}

	private void BuildWindGenerator(Transform root)
	{
		Armored(root, "Wind generator casing", new Vector3(0f, 0.27f, 0f), new Vector3(0.55f, 0.31f, 0.55f), steel);
		Part(root, "Braced rotor mast", new Vector3(0f, 0.84f, 0f), new Vector3(0.12f, 0.67f, 0.12f), brass, PrimitiveType.Cylinder, collision: false);
		Part(root, "Generator indicator", new Vector3(0f, 0.32f, -0.28f), new Vector3(0.18f, 0.085f, 0.025f), new Color(0.24f, 0.81f, 0.59f), PrimitiveType.Cube, collision: false);
		Transform transform = new GameObject("Wind turbine rotor").transform;
		transform.SetParent(root, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 1.23f, 0f);
		Part(transform, "Rotor hub", Vector3.zero, new Vector3(0.19f, 0.24f, 0.19f), steel, PrimitiveType.Cylinder, collision: false);
		for (int i = 0; i < 3; i++)
		{
			Transform transform2 = new GameObject("Wind rotor arm").transform;
			transform2.SetParent(transform, worldPositionStays: false);
			transform2.localRotation = Quaternion.Euler(0f, (float)i * 120f, 0f);
			Part(transform2, "Wind rotor strut", new Vector3(0.21f, 0f, 0f), new Vector3(0.43f, 0.045f, 0.065f), brass, PrimitiveType.Cube, collision: false);
			Part(transform2, "Curved-profile rotor blade", new Vector3(0.42f, 0f, 0f), new Vector3(0.085f, 0.77f, 0.23f), paint, PrimitiveType.Cube, collision: false, Quaternion.Euler(0f, 27f, 9f));
		}
		transform.gameObject.AddComponent<TrainWindRotor>().Train = this;
	}

	private void BuildSupplyModel(Transform root, int tier)
	{
		Color color = new Color(0.24f, 0.35f, 0.38f);
		int num;
		switch (tier)
		{
		case 8:
			AmmoCrate(root, new Vector3(0f, 0.11f, 0f), 10, 30);
			return;
		case 3:
		{
			for (int k = -1; k <= 1; k += 2)
			{
				Part(root, "Fuel canister", new Vector3((float)k * 0.18f, 0.4f, 0f), new Vector3(0.27f, 0.56f, 0.47f), paint);
				Part(root, "Canister handle", new Vector3((float)k * 0.18f, 0.73f, 0f), new Vector3(0.2f, 0.07f, 0.13f), brass);
			}
			return;
		}
		case 4:
			Part(root, "Potable water tank", new Vector3(0f, 0.4f, 0f), new Vector3(0.59f, 0.28f, 0.59f), color, PrimitiveType.Cylinder);
			Part(root, "Tank tap", new Vector3(0f, 0.25f, -0.34f), new Vector3(0.09f, 0.08f, 0.15f), brass);
			return;
		case 6:
			Armored(root, "Medical cabinet", new Vector3(0f, 0.49f, 0f), new Vector3(0.61f, 0.75f, 0.43f), new Color(0.75f, 0.73f, 0.62f));
			Part(root, "Medical cross horizontal", new Vector3(0f, 0.51f, -0.23f), new Vector3(0.25f, 0.07f, 0.02f), paint, PrimitiveType.Cube, collision: false);
			Part(root, "Medical cross vertical", new Vector3(0f, 0.51f, -0.24f), new Vector3(0.07f, 0.25f, 0.02f), paint, PrimitiveType.Cube, collision: false);
			return;
		case 7:
		case 10:
		{
			Part(root, "Steel workbench top", new Vector3(0f, 0.75f, 0f), new Vector3(0.73f, 0.12f, 0.72f), steel);
			for (int i = -1; i <= 1; i += 2)
			{
				for (int j = -1; j <= 1; j += 2)
				{
					Part(root, "Workbench leg", new Vector3((float)i * 0.29f, 0.42f, (float)j * 0.29f), new Vector3(0.06f, 0.63f, 0.06f), brass);
				}
			}
			Part(root, "Bench vise", new Vector3(0.18f, 0.87f, 0.1f), new Vector3(0.24f, 0.17f, 0.22f), color);
			if (tier == 10)
			{
				Part(root, "Workshop drill press mast", new Vector3(-0.22f, 1f, -0.22f), new Vector3(0.08f, 0.6f, 0.08f), brass);
				Part(root, "Workshop drill motor", new Vector3(-0.18f, 1.31f, -0.1f), new Vector3(0.21f, 0.17f, 0.3f), color);
			}
			return;
		}
		default:
			num = 1;
			break;
		case 9:
			num = 4;
			break;
		case 2:
			num = 3;
			break;
		}
		int num2 = num;
		for (int l = 0; l < num2; l++)
		{
			Armored(root, "Supply drawer " + tier + "." + l, new Vector3(0f, 0.24f + (float)l * 0.19f, 0f), new Vector3(0.65f, 0.18f, 0.65f), (tier == 5) ? new Color(0.42f, 0.35f, 0.16f) : color);
			Part(root, "Drawer pull", new Vector3(0f, 0.24f + (float)l * 0.19f, -0.35f), new Vector3(0.23f, 0.04f, 0.06f), brass, PrimitiveType.Cube, collision: false);
		}
		if (tier == 1)
		{
			Part(root, "Toolbox carrying grip", new Vector3(0f, 0.38f, 0f), new Vector3(0.32f, 0.07f, 0.11f), brass);
		}
		if (tier == 8)
		{
			Mark(root, "БОЕКОМПЛЕКТ", new Vector3(0f, 0.25f, -0.36f), 0.025f);
		}
	}

	public void SetTractionNotch(int notch)
	{
		TractionNotch = Mathf.Clamp(notch, 0, 4);
		Throttle = TractionNotch > 0;
	}

	private void UpdateDriver()
	{
		if (!Driving)
		{
			return;
		}
		if (SharedGameInput.JumpDown)
		{
			Driving = false;
			Notify("Контроллер отпущен: прыжок Space");
		}
		else if (!AtDriverControls || Player.Health <= 0f)
		{
			Driving = false;
		}
		else
		{
			if (panelOpen)
			{
				return;
			}
			if (SharedGameInput.ReverseDown)
			{
				if (Speed > 0.05f || TractionNotch != 0)
				{
					Notify("Сначала остановите поезд клавишей S");
				}
				else
				{
					ReverseTravel = !ReverseTravel;
					Notify(ReverseTravel ? "Задний ход · W — добавить тягу" : "Передний ход · W — добавить тягу");
					SaveRun();
				}
			}
			if (SharedGameInput.DriverUpDown)
			{
				SetTractionNotch(TractionNotch + 1);
			}
			if (SharedGameInput.DriverDownDown)
			{
				SetTractionNotch(TractionNotch - 1);
			}
		}
	}

	private void MoveTraction(float dt)
	{
		float num = (Throttle ? (CurrentSpeedLimit / 3.6f * (float)TractionNotch / 4f) : 0f);
		if (ReverseTravel)
		{
			num = Mathf.Min(num, 10f * (float)TractionNotch / 4f);
		}
		float num2 = Mathf.MoveTowards(Speed, num, ((Speed < num) ? Engine.Acceleration : 3.5f) * dt);
		float num3 = (0.12f + num2 * 0.6f) * dt;
		bool flag = num > 0f && DriveCharge > 0f && DriveCharge >= num3 && (!tractionStarved || DriveCharge >= 2f);
		float num4 = (flag ? num : 0f);
		Speed = Mathf.MoveTowards(Speed, num4, ((Speed < num4) ? Engine.Acceleration : 3.5f) * dt);
		if (num > 0f && !flag && !tractionStarved)
		{
			Notify(ReserveDrive ? "Резерв разряжен. R — тяговая АКБ" : "Тяговая АКБ разряжена. R — переключить на резерв");
		}
		tractionStarved = num > 0f && !flag;
		if (flag)
		{
			DrawElectricalEnergy(num3);
		}
	}

	private bool SwitchPower()
	{
		if ((ReserveDrive ? EngineCharge : ReserveCharge) <= 0.01f)
		{
			Notify("Выбранная АКБ разряжена");
			return false;
		}
		ReserveDrive = !ReserveDrive;
		tractionStarved = false;
		Notify(ReserveDrive ? "Питание тяги: резервная АКБ" : "Питание тяги: основная АКБ");
		return true;
	}

	private void StoreGeneration(float renewable, float fuel)
	{
		ReserveCharge += Mathf.Min(Mathf.Max(0f, MaxReserve - ReserveCharge), renewable);
		float num = Mathf.Min(Mathf.Max(0f, 1000f - EngineCharge), fuel);
		EngineCharge += num;
		ReserveCharge = Mathf.Min(MaxReserve, ReserveCharge + fuel - num);
	}

	private void RememberSky()
	{
		previousSky = RenderSettings.skybox;
		previousNight = GameBootstrap.Night;
		previousAmbientMode = RenderSettings.ambientMode;
		previousAmbientSky = RenderSettings.ambientSkyColor;
		previousAmbientEquator = RenderSettings.ambientEquatorColor;
		previousAmbientGround = RenderSettings.ambientGroundColor;
		RenderSettings.ambientMode = ((!TrainCanyon.UseLegacyLook) ? AmbientMode.Trilight : AmbientMode.Flat);
		Light[] array = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
		foreach (Light light in array)
		{
			if (light.enabled && light.type == LightType.Directional)
			{
				suppressedDirectional.Add(light);
				light.enabled = false;
			}
		}
		previousFog = RenderSettings.fogColor;
		previousFogDensity = RenderSettings.fogDensity;
		previousFogEnabled = RenderSettings.fog;
		previousFogMode = RenderSettings.fogMode;
	}

	private void BuildSky(Light sun)
	{
		desertSun = sun;
		string path = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-desert-sky.png");
		Shader shader = Shader.Find("Skybox/Panoramic");
		if (shader != null && File.Exists(path))
		{
			desertPanorama = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true);
			if (desertPanorama.LoadImage(File.ReadAllBytes(path)))
			{
				desertSky = new Material(shader);
				desertSky.SetTexture("_MainTex", desertPanorama);
				RenderSettings.skybox = desertSky;
			}
		}
		if (desertSky == null && File.Exists(path))
		{
			desertPanorama = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true);
			desertPanorama.LoadImage(File.ReadAllBytes(path));
			GameObject gameObject = Part(base.transform, "Original textured desert panorama", Vector3.zero, Vector3.one * 1500f, Color.white, PrimitiveType.Sphere, collision: false);
			panoramaDome = gameObject.GetComponent<MeshRenderer>();
			panoramaDome.sharedMaterial = new Material(GameBootstrap.LineShader())
			{
				name = "Original sky panorama existing unlit shader",
				mainTexture = desertPanorama,
				color = Color.white,
				renderQueue = 1000
			};
			panoramaDome.shadowCastingMode = ShadowCastingMode.Off;
			panoramaDome.receiveShadows = false;
		}
		nightSky = new GameObject("Moon and desert night stars").transform;
		nightSky.SetParent(base.transform, worldPositionStays: false);
		moon = Part(nightSky, "Desert moon", new Vector3(-95f, 84f, 155f), Vector3.one * 11f, new Color(0.88f, 0.91f, 1f), PrimitiveType.Sphere, collision: false).transform;
		UseUnlit(moon.gameObject, new Color(0.88f, 0.91f, 1f));
		MeshRenderer component = moon.GetComponent<MeshRenderer>();
		moonMaterial = component.sharedMaterial;
		string path2 = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "original-moon-albedo.png");
		if (File.Exists(path2))
		{
			moonTexture = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true)
			{
				wrapMode = TextureWrapMode.Repeat
			};
			if (moonTexture.LoadImage(File.ReadAllBytes(path2)))
			{
				moonMaterial.shader = Shader.Find("Unlit/Texture") ?? Shader.Find("Sprites/Default") ?? GameBootstrap.LineShader();
				moonMaterial.mainTexture = moonTexture;
				moonMaterial.color = new Color(0.88f, 0.91f, 1f);
			}
		}
		if (TrainCanyon.UseLegacyLook || !BuildNightStars())
		{
			System.Random random = new System.Random(8319);
			for (int i = 0; i < 75; i++)
			{
				float f = (float)random.NextDouble() * MathF.PI * 2f;
				float num = Mathf.Lerp(0.14f, 0.98f, (float)random.NextDouble());
				float num2 = Mathf.Sqrt(1f - num * num);
				Vector3 vector = new Vector3(Mathf.Cos(f) * num2, num, Mathf.Sin(f) * num2) * 480f;
				float num3 = Mathf.Lerp(0.25f, 0.74f, (float)random.NextDouble());
				UseUnlit(Part(nightSky, "Distant star", vector, Vector3.one * num3, Color.white, PrimitiveType.Quad, collision: false, Quaternion.LookRotation(vector)), new Color(0.73f, 0.79f, 0.9f));
			}
		}
	}

	private bool BuildNightStars()
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			return false;
		}
		System.Random random = new System.Random(8319);
		Vector3[] array = new Vector3[920];
		Color32[] array2 = new Color32[920];
		Vector2[] array3 = new Vector2[920];
		int[] array4 = new int[1380];
		for (int i = 0; i < 230; i++)
		{
			float f = (float)random.NextDouble() * MathF.PI * 2f;
			float num = Mathf.Lerp(0.19f, 0.995f, (float)random.NextDouble());
			float num2 = Mathf.Sqrt(1f - num * num);
			Vector3 vector = new Vector3(Mathf.Cos(f) * num2, num, Mathf.Sin(f) * num2);
			float num3 = (float)random.NextDouble();
			float num4 = Mathf.Lerp(0.1f, 0.64f, num3 * num3 * num3);
			Vector3 vector2 = Vector3.Cross(vector, Vector3.up).normalized * num4;
			Vector3 vector3 = Vector3.Cross(vector2, vector) * num4;
			Vector3 vector4 = vector * 465f;
			byte a = (byte)Mathf.Lerp(65f, 218f, num3 * num3);
			Color32 color = ((i % 3 == 0) ? new Color32(byte.MaxValue, 222, 183, a) : new Color32(192, 216, byte.MaxValue, a));
			int num5 = i * 4;
			int num6 = i * 6;
			array[num5] = vector4 - vector2 - vector3;
			array[num5 + 1] = vector4 + vector2 - vector3;
			array[num5 + 2] = vector4 - vector2 + vector3;
			array[num5 + 3] = vector4 + vector2 + vector3;
			for (int j = 0; j < 4; j++)
			{
				array2[num5 + j] = color;
				array3[num5 + j] = new Vector2(0.5f, 0.5f);
			}
			array4[num6] = num5;
			array4[num6 + 1] = num5 + 2;
			array4[num6 + 2] = num5 + 1;
			array4[num6 + 3] = num5 + 1;
			array4[num6 + 4] = num5 + 2;
			array4[num6 + 5] = num5 + 3;
		}
		starMesh = new Mesh
		{
			name = "Batched desert star field",
			vertices = array,
			colors32 = array2,
			uv = array3,
			triangles = array4
		};
		starMaterial = new Material(shader)
		{
			name = "Original desert stars",
			mainTexture = Texture2D.whiteTexture
		};
		GameObject obj = new GameObject("Night stars");
		obj.transform.SetParent(nightSky, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = starMesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = starMaterial;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		return true;
	}

	private static void ApplyDesertAmbient(float darkness)
	{
		if (TrainCanyon.UseLegacyLook)
		{
			RenderSettings.ambientLight = Color.Lerp(new Color(0.36f, 0.38f, 0.41f), new Color(0.11f, 0.17f, 0.23f), darkness);
			return;
		}
		RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.48f, 0.54f, 0.63f), new Color(0.12f, 0.18f, 0.255f), darkness);
		RenderSettings.ambientEquatorColor = FieldCinematography.Shadows(Color.Lerp(new Color(0.4f, 0.38f, 0.35f), new Color(0.085f, 0.125f, 0.175f), darkness));
		RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.33f, 0.25f, 0.19f), new Color(0.047f, 0.065f, 0.086f), darkness);
	}

	private static void UseUnlit(GameObject obj, Color color)
	{
		Renderer component = obj.GetComponent<Renderer>();
		Shader shader = Shader.Find("Unlit/Color") ?? GameBootstrap.LineShader();
		if (shader != null)
		{
			component.material.shader = shader;
		}
		component.material.color = color;
		component.shadowCastingMode = ShadowCastingMode.Off;
		component.receiveShadows = false;
	}

	private void UpdateDesertLight()
	{
		if (desertSun == null)
		{
			return;
		}
		float num = (float)(Elapsed % 720.0);
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num - 420f) / 60f));
		num2 = (NightFactor = num2 * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num - 690f) / 30f))));
		GameBootstrap.Night = IsNight;
		desertSun.intensity = FieldCinematography.SunIntensity(Mathf.Lerp(1.25f, 0.1f, num2));
		desertSun.color = FieldCinematography.Sun(Color.Lerp(new Color(1f, 0.9f, 0.76f), new Color(0.42f, 0.62f, 1f), num2));
		desertSun.transform.rotation = Quaternion.Euler(Mathf.Lerp(38f, 32f, num2), Mathf.Lerp(-32f, 145f, num2), 0f);
		ApplyDesertAmbient(num2);
		RenderSettings.fogColor = FieldCinematography.Haze(Color.Lerp(TrainCanyon.HazeAt(Consist.position.z), new Color(0.035f, 0.06f, 0.1f), num2));
		RenderSettings.fogDensity = (SandstormActive ? 0.035f : 0.0038f);
		float num4 = 1f;
		float num5 = 0f;
		if (TrainCanyon.Release565Look)
		{
			float num6 = Mathf.Clamp01(num / 480f);
			num4 = Mathf.Sin(num6 * MathF.PI);
			float num7 = (1f - num4) * (1f - num2);
			desertSun.intensity = FieldCinematography.SunIntensity(Mathf.Lerp(1.12f + num4 * 0.26f, 0.17f, num2));
			desertSun.color = FieldCinematography.Sun(Color.Lerp(Color.Lerp(new Color(1f, 0.95f, 0.84f), new Color(1f, 0.74f, 0.52f), num7), new Color(0.48f, 0.65f, 1f), num2));
			desertSun.transform.rotation = Quaternion.Euler(Mathf.Lerp(19f + num4 * 32f, 31f, num2), Mathf.Lerp(-66f + num6 * 116f, 145f, num2), 0f);
			RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.53f, 0.62f, 0.73f), new Color(0.14f, 0.21f, 0.33f), num2);
			RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.41f, 0.42f, 0.425f), new Color(0.105f, 0.145f, 0.21f), num2);
			RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.37f, 0.29f, 0.22f), new Color(0.07f, 0.085f, 0.118f), num2);
			RenderSettings.fogColor = FieldCinematography.Haze(Color.Lerp(Color.Lerp(TrainCanyon.HazeAt(Consist.position.z), new Color(0.71f, 0.71f, 0.7f), num4 * 0.58f), new Color(0.051f, 0.084f, 0.133f), num2));
			RenderSettings.fogDensity = Mathf.Lerp(0.0025f, 0.00365f, Mathf.Max(num2, num7));
			if (TrainCanyon.ErodedRoute)
			{
				desertSun.color = FieldCinematography.Sun(Color.Lerp(Color.Lerp(new Color(1f, 0.985f, 0.94f), new Color(1f, 0.83f, 0.69f), num7), new Color(0.57f, 0.7f, 1f), num2));
				RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.43f, 0.46f, 0.49f), new Color(0.105f, 0.145f, 0.21f), num2);
				RenderSettings.fogColor = FieldCinematography.Haze(Color.Lerp(Color.Lerp(TrainCanyon.HazeAt(Consist.position.z), new Color(0.67f, 0.73f, 0.78f), 0.42f + num4 * 0.23f), new Color(0.051f, 0.084f, 0.133f), num2));
				RenderSettings.fogDensity = Mathf.Lerp(0.00195f, 0.00345f, Mathf.Max(num2, num7));
			}
			if (TrainCanyon.DetailedRollingStock && !SandstormActive)
			{
				num5 = Mathf.SmoothStep(0f, 1f, (num4 - 0.26f) / 0.59f) * (1f - num2);
				desertSun.intensity += 0.33f * num5;
				desertSun.color = FieldCinematography.Sun(Color.Lerp(desertSun.color, new Color(1f, 0.973f, 0.889f), num5 * 0.62f));
				RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.66f, 0.74f, 0.84f), num5 * 0.76f);
				RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(0.53f, 0.56f, 0.61f), num5 * 0.65f);
				RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(0.48f, 0.38f, 0.28f), num5 * 0.58f);
				RenderSettings.fogColor = FieldCinematography.Haze(Color.Lerp(RenderSettings.fogColor, new Color(0.74f, 0.8f, 0.85f), num5 * 0.48f));
				if (TrainCanyon.SunlitMaterials)
				{
					desertSun.intensity += num5 * 0.12f;
					RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.58f, 0.68f, 0.85f), num5 * 0.33f);
					RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(0.47f, 0.51f, 0.58f), num5 * 0.5f);
					RenderSettings.fogDensity *= 1f - num5 * 0.16f;
				}
			}
		}
		if (SandstormActive)
		{
			RenderSettings.fogDensity = 0.035f;
			desertSun.intensity *= 0.28f;
			RenderSettings.fogColor = FieldCinematography.Haze(Color.Lerp(new Color(0.69f, 0.45f, 0.27f), new Color(0.19f, 0.12f, 0.09f), num2));
		}
		if (desertSky != null)
		{
			desertSky.SetFloat("_Exposure", Mathf.Lerp(TrainCanyon.Release565Look ? (0.88f + num4 * 0.16f + num5 * 0.17f) : 1f, 0.065f, num2));
			desertSky.SetColor("_Tint", Color.Lerp(Color.gray, new Color(0.34f, 0.48f, 0.76f), num2));
		}
		sceneryCamera = (ExternalView ? orbit : firstPerson);
		if (sceneryCamera != null)
		{
			sceneryCamera.clearFlags = ((desertSky != null) ? CameraClearFlags.Skybox : CameraClearFlags.Color);
			sceneryCamera.backgroundColor = RenderSettings.fogColor;
			nightSky.position = sceneryCamera.transform.position;
			if (panoramaDome != null)
			{
				panoramaDome.transform.position = sceneryCamera.transform.position;
				panoramaDome.transform.localScale = Vector3.one * sceneryCamera.farClipPlane * 1.7f;
				panoramaDome.sharedMaterial.color = Color.Lerp(Color.white, new Color(0.025f, 0.04f, 0.08f), num2);
			}
		}
		nightSky.gameObject.SetActive(num2 > 0.55f);
		RenderSandstorm(sceneryCamera);
		UpdateTrackDust(num2);
		foreach (Light trainLight in trainLights)
		{
			trainLight.enabled = num2 > 0.3f && DriveCharge > 0f;
		}
		if (num2 > 0.3f && GameRoot.IsPlaying && !Ending && !Won)
		{
			DrawElectricalEnergy(Time.deltaTime * 0.015f * (float)trainLights.Count);
		}
	}

	private void DrawElectricalEnergy(float amount)
	{
		if (ReserveDrive)
		{
			ReserveCharge = Mathf.Max(0f, ReserveCharge - amount);
		}
		else
		{
			EngineCharge = Mathf.Max(0f, EngineCharge - amount);
		}
	}

	private void AddFloodlights(Transform car)
	{
		for (int i = -1; i <= 1; i += 2)
		{
			Transform obj = Part(car, "Wagon floodlight", new Vector3((float)i * 1.82f, 3.05f, 2.8f), new Vector3(0.18f, 0.24f, 0.31f), new Color(0.9f, 0.79f, 0.53f), PrimitiveType.Cube, collision: false).transform;
			obj.localRotation = Quaternion.Euler(13f, i * 86, 0f);
			Light light = obj.gameObject.AddComponent<Light>();
			light.type = LightType.Spot;
			light.range = 33f;
			light.spotAngle = 67f;
			light.color = new Color(1f, 0.7f, 0.4f);
			light.intensity = 2.7f;
			trainLights.Add(light);
		}
	}

	private void RestoreSky()
	{
		if (supplyEngineClip != null)
		{
			UnityEngine.Object.Destroy(supplyEngineClip);
		}
		if (sandstormMaterial != null)
		{
			UnityEngine.Object.Destroy(sandstormMaterial);
		}
		if (RenderSettings.skybox == desertSky)
		{
			RenderSettings.skybox = previousSky;
		}
		if (desertSky != null)
		{
			UnityEngine.Object.Destroy(desertSky);
		}
		if (desertPanorama != null)
		{
			UnityEngine.Object.Destroy(desertPanorama);
		}
		if (moonTexture != null)
		{
			UnityEngine.Object.Destroy(moonTexture);
		}
		if (moonMaterial != null)
		{
			UnityEngine.Object.Destroy(moonMaterial);
		}
		if (starMaterial != null)
		{
			UnityEngine.Object.Destroy(starMaterial);
		}
		if (starMesh != null)
		{
			UnityEngine.Object.Destroy(starMesh);
		}
		if (trackDustMaterial != null)
		{
			UnityEngine.Object.Destroy(trackDustMaterial);
		}
		if (trackDustTexture != null)
		{
			UnityEngine.Object.Destroy(trackDustTexture);
		}
		RenderSettings.fogColor = previousFog;
		RenderSettings.ambientSkyColor = previousAmbientSky;
		RenderSettings.ambientEquatorColor = previousAmbientEquator;
		RenderSettings.ambientGroundColor = previousAmbientGround;
		RenderSettings.fogDensity = previousFogDensity;
		RenderSettings.fog = previousFogEnabled;
		RenderSettings.fogMode = previousFogMode;
		GameBootstrap.Night = previousNight;
		RenderSettings.ambientMode = previousAmbientMode;
		foreach (Light item in suppressedDirectional)
		{
			if (item != null)
			{
				item.enabled = true;
			}
		}
	}

	private void DrawResourceHud()
	{
		int num = HudResources.Length + DeathTrainCatalogue.Calibers.Length;
		float num2 = 28f + (float)num * 23f;
		EngineerUI.Panel(new Rect(24f, 24f, 314f, num2), 0.92f);
		Color color = GUI.color;
		GUI.color = new Color(0.58f, 0.43f, 0.23f, 0.82f);
		Texture2D whiteTexture = Texture2D.whiteTexture;
		GUI.DrawTexture(new Rect(24f, 24f, 314f, 2f), whiteTexture);
		GUI.DrawTexture(new Rect(24f, 24f + num2 - 2f, 314f, 2f), whiteTexture);
		GUI.DrawTexture(new Rect(24f, 24f, 2f, num2), whiteTexture);
		GUI.DrawTexture(new Rect(336f, 24f, 2f, num2), whiteTexture);
		GUI.DrawTexture(new Rect(224f, 24f, 2f, num2), whiteTexture);
		for (int i = 0; i < num; i++)
		{
			GUI.DrawTexture(new Rect(24f, 52f + (float)i * 23f, 314f, (i != 0) ? 1 : 2), whiteTexture);
		}
		GUI.color = color;
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 15,
			alignment = TextAnchor.MiddleLeft,
			wordWrap = false
		};
		gUIStyle.normal.textColor = EngineerUI.Cream;
		GUIStyle gUIStyle2 = new GUIStyle(gUIStyle)
		{
			alignment = TextAnchor.MiddleRight
		};
		GUIStyle gUIStyle3 = new GUIStyle(gUIStyle2);
		gUIStyle3.normal.textColor = new Color(1f, 0.4f, 0.38f);
		GUIStyle gUIStyle4 = new GUIStyle(gUIStyle)
		{
			fontStyle = FontStyle.Bold
		};
		gUIStyle4.normal.textColor = EngineerUI.Amber;
		GUIStyle style = new GUIStyle(gUIStyle4)
		{
			alignment = TextAnchor.MiddleRight
		};
		GUI.Label(new Rect(32f, 24f, 184f, 28f), "Ресурс", gUIStyle4);
		GUI.Label(new Rect(228f, 24f, 102f, 28f), "Количество", style);
		Array.Clear(hudGunCount, 0, hudGunCount.Length);
		hudGunCount[0] = 1;
		foreach (int item in Installed)
		{
			if (item >= 50 && item < 60)
			{
				hudGunCount[item - 50]++;
			}
		}
		foreach (int item2 in Installed)
		{
			if (item2 == 83)
			{
				hudGunCount[10]++;
			}
		}
		for (int j = 0; j < num; j++)
		{
			bool num3 = j < HudResources.Length;
			int num4 = j - HudResources.Length;
			int num5 = (num3 ? Resource(HudResources[j]) : Resources[12 + num4]);
			int num6 = (num3 ? HudLowStock[j] : 5);
			string text = (num3 ? DeathTrainCatalogue.ResourceNames[(int)HudResources[j]] : $"БК {DeathTrainCatalogue.Calibers[num4]} · орудий {hudGunCount[num4]}");
			float y = 52f + (float)j * 23f;
			GUI.Label(new Rect(32f, y, 184f, 23f), text, gUIStyle);
			GUI.Label(new Rect(228f, y, 102f, 23f), num5.ToString(), (num5 < num6) ? gUIStyle3 : gUIStyle2);
		}
	}

	public bool AuditPhysicalProps(out string details)
	{
		Physics.SyncTransforms();
		int num = 0;
		List<string> list = new List<string>();
		MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			string text = meshRenderer.name;
			switch (text)
			{
			default:
				if (!text.StartsWith("Supply crate ") && !(text == "Fuel tank"))
				{
					continue;
				}
				break;
			case "High-capacity accumulator":
			case "Charge cabinet":
			case "Fuel barrel":
			case "Ammunition crate":
				break;
			}
			num++;
			Bounds bounds = meshRenderer.bounds;
			RaycastHit[] array = Physics.RaycastAll(new Vector3(bounds.center.x, bounds.min.y + 0.06f, bounds.center.z), Vector3.down, 0.18f, -5, QueryTriggerInteraction.Ignore);
			bool flag = false;
			RaycastHit[] array2 = array;
			for (int j = 0; j < array2.Length; j++)
			{
				RaycastHit raycastHit = array2[j];
				if (raycastHit.transform != meshRenderer.transform && raycastHit.normal.y > 0.5f)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				list.Add(text + " has no support within12cm below its physical bounds at " + bounds.center);
			}
		}
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			if (equipmentRoot != null)
			{
				num++;
				if (!MountHasSupport(equipmentRoot))
				{
					list.Add(equipmentRoot.name + " has no shelf/deck support");
				}
			}
		}
		details = "Checked tangible batteries, cabinet, fuel barrels, ammo crates, station crates/tanks and mounted equipment: " + num + ". " + string.Join("; ", list);
		return list.Count == 0;
	}

	public bool AuditEquipmentIntersections(Transform equipment, out string details)
	{
		Physics.SyncTransforms();
		List<string> list = new List<string>();
		int num = 0;
		Collider[] componentsInChildren = equipment.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			Collider[] array = Physics.OverlapBox(collider.bounds.center, collider.bounds.extents + Vector3.one * 0.001f, Quaternion.identity, -5, QueryTriggerInteraction.Ignore);
			foreach (Collider collider2 in array)
			{
				if (!(collider2 == collider) && !collider2.transform.IsChildOf(equipment) && collider2.transform.IsChildOf(Consist) && !(collider2.GetComponentInParent<PlayerController>() != null))
				{
					num++;
					if (Physics.ComputePenetration(collider, collider.transform.position, collider.transform.rotation, collider2, collider2.transform.position, collider2.transform.rotation, out var _, out var distance) && distance > 0.045f)
					{
						list.Add(collider.name + " penetrates " + collider2.name + " by " + distance.ToString("0.000") + "m");
					}
				}
			}
		}
		details = "External geometry pairs=" + num + "; " + string.Join("; ", list);
		return list.Count == 0;
	}

	public IEnumerator AuditAllCatalogueGeometry(string folder)
	{
		List<string> report = new List<string>();
		for (int id = 0; id < 80; id++)
		{
			MountItem(DeathTrainCatalogue.Items[id], 99, Wagons[3], new Vector3(1.39f, 4.06f, 3.3f));
			Transform root = EquipmentRoots[EquipmentRoots.Count - 1];
			yield return null;
			if (!MountHasSupport(root))
			{
				throw new Exception("Catalogue physical support missing: " + id + " " + root.name);
			}
			if (!AuditEquipmentIntersections(root, out var details))
			{
				throw new Exception("Catalogue collision: " + id + " " + details);
			}
			report.Add(id + " / " + root.name + " / supported / " + details);
			EquipmentRoots.Remove(root);
			root.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(root.gameObject);
			yield return null;
		}
		File.WriteAllLines(Path.Combine(folder, "all80-physical-mount-audit.txt"), report);
	}

	public void CaptureTrainEvidenceView(Vector3 offset, Vector3 aim)
	{
		SetView(external: true);
		evidenceView = true;
		evidenceOffset = offset;
		evidenceAim = aim;
	}

	private static bool IsSupplyHub(int id)
	{
		return id % 20 == 14;
	}

	private static int StationVariant(int id)
	{
		return id / 5 % 3;
	}

	private void UpdateStations()
	{
		int num = NearestStationId();
		if (num == stationRegion)
		{
			return;
		}
		bool flag = stationRegion == -999;
		stationRegion = num;
		List<TrainStation> list = new List<TrainStation>(stations);
		stations.Clear();
		for (int i = 0; i < list.Count; i++)
		{
			int nextId = Mathf.Max(0, num - 1) + i;
			TrainStation trainStation = (flag ? null : list.Find((TrainStation s) => s.Root != null && s.Id == nextId));
			if (trainStation != null)
			{
				stations.Add(trainStation);
				continue;
			}
			trainStation = new TrainStation
			{
				Id = nextId
			};
			stations.Add(trainStation);
			int num2 = trainStation.Id % 5;
			int num3 = StationVariant(trainStation.Id);
			List<Transform> list2 = new List<Transform>(4);
			bool flag2 = IsSupplyHub(trainStation.Id);
			string text = (flag2 ? "Супердеревня «Караванный союз»" : stationNames[num2, num3]);
			Transform transform = new GameObject(text + " " + (trainStation.Id + 1)).transform;
			transform.SetParent(base.transform, worldPositionStays: false);
			transform.position = new Vector3(0f, 0f, StationZ(trainStation.Id));
			transform.localRotation = Quaternion.Euler(0f, (StationSide(trainStation.Id) <= 0) ? 180 : 0, 0f);
			trainStation.Root = transform;
			Part(transform, "Station platform", new Vector3(10f, 0.3f, 0f), new Vector3(13f, 0.65f, 38f), new Color(0.47f, 0.37f, 0.25f));
			if (TrainCanyon.UseLegacyLook)
			{
				Mark(transform, text + " / " + (trainStation.Id + 1), new Vector3(6f, 3f, -8f), 0.12f);
			}
			else
			{
				DressStationPlatform(transform, text, trainStation.Id + 1, num2);
			}
			switch (num2)
			{
			case 0:
			{
				for (int num9 = 0; num9 < 3; num9++)
				{
					GameObject gameObject = Part(transform, "Horizontal diesel reservoir", new Vector3(14f, 3f, -8 + num9 * 7), new Vector3(3f, 2.4f, 3f), steel, PrimitiveType.Cylinder, collision: true, Quaternion.Euler(90f, 0f, 0f));
					trainStation.Tanks.Add(gameObject.transform);
					Mark(transform, "E · ЗАПРАВИТЬ СОСТАВ", new Vector3(12.45f, 3f, -8 + num9 * 7), 0.042f, Quaternion.Euler(0f, -90f, 0f));
					Part(transform, "Tank concrete saddle", new Vector3(14f, 1.0625f, -8 + num9 * 7), new Vector3(3f, 0.875f, 3.2f), brass);
				}
				Part(transform, "Pump enclosure", new Vector3(8f, 1.8f, 7f), new Vector3(2f, 2.35f, 2f), paint);
				if (num3 > 0)
				{
					BuildServiceCanopy(transform, new Vector3(8f, 0f, -5f), num3 == 1);
				}
				break;
			}
			case 1:
			{
				for (int num10 = 0; num10 < 4; num10++)
				{
					float z = -12 + num10 * 7;
					Part(transform, "Solar mast", new Vector3(13f, 2.6f, z), new Vector3(0.2f, 4f, 0.2f), brass);
					int num11 = trainStation.Id * 100 + 50 + num10;
					if (!collectedCrates.Contains(num11))
					{
						GameObject gameObject2 = new GameObject("Dismantlable station panel");
						gameObject2.transform.SetParent(transform, worldPositionStays: false);
						gameObject2.transform.localPosition = new Vector3(13f, 0f, z);
						Part(gameObject2.transform, "Station solar wing", new Vector3(0f, 4.7f, 0f), new Vector3(5f, 0.15f, 4f), new Color(0.07f, 0.18f, 0.3f), PrimitiveType.Cube, collision: true, Quaternion.Euler(-24f, 0f, 0f));
						Mark(gameObject2.transform, "СОЛНЕЧНАЯ ПАНЕЛЬ\nE · с 4-го дня", new Vector3(0f, 1.85f, -0.15f), 0.037f);
						TrainStationPanel trainStationPanel = gameObject2.AddComponent<TrainStationPanel>();
						trainStationPanel.Key = num11;
						trainStation.Panels.Add(trainStationPanel);
					}
				}
				if (num3 > 0)
				{
					BuildServiceCanopy(transform, new Vector3(8f, 0f, 5f), num3 == 1);
				}
				break;
			}
			case 2:
			{
				Part(transform, "Medical shelter roof", new Vector3(11f, 4f, 4f), new Vector3((num3 == 0) ? 9 : 11, 0.25f, 17f), new Color(0.72f, 0.67f, 0.5f));
				for (int num12 = 0; num12 < 4; num12++)
				{
					Part(transform, "Medical shelter post", new Vector3((num12 % 2 == 0) ? 7 : 15, 2.3f, (num12 / 2 == 0) ? (-4) : 12), new Vector3(0.13f, 3.4f, 0.13f), brass);
					Part(transform, "Treatment bed", new Vector3(13f, 1.15f, -2f + (float)num12 * 3.5f), new Vector3(1.3f, 0.4f, 2.4f), new Color(0.5f, 0.65f, 0.58f));
				}
				if (num3 > 0)
				{
					Part(transform, "Medical rear partition", new Vector3(11f, 2.15f, 11.8f), new Vector3(8f, 3.1f, 0.19f), steel);
				}
				break;
			}
			default:
			{
				int num4 = (flag2 ? 10 : ((num2 == 4) ? 4 : 2));
				for (int num5 = 0; num5 < num4; num5++)
				{
					Transform transform2 = new GameObject((num2 == 4) ? "Survivor dwelling" : "Reinforced arsenal shelter").transform;
					transform2.SetParent(transform, worldPositionStays: false);
					transform2.localPosition = HousePosition(num5, num3);
					BuildSettlementHouse(transform2, num5 + num3);
					list2.Add(transform2);
				}
				float num6 = 0f;
				foreach (Transform item in list2)
				{
					num6 = Mathf.Max(num6, item.localPosition.x + 4.3f);
				}
				for (int num7 = 0; num7 < (flag2 ? 11 : 6); num7++)
				{
					Part(transform, "Settlement perimeter barricade", new Vector3(num6, 1.5f, -15 + num7 * 6), new Vector3(0.5f, 3f, 4.5f), paint);
				}
				if (num2 == 4)
				{
					Part(transform, "Settlement watchtower platform", new Vector3(num6 + 5f, 7f, 5f), new Vector3(4f, 0.4f, 4f), steel);
					for (int num8 = 0; num8 < 4; num8++)
					{
						Part(transform, "Watchtower leg", new Vector3(num6 + 4f + (float)(num8 % 2 * 2), 3.5f, 4 + num8 / 2 * 2), new Vector3(0.2f, 7f, 0.2f), brass);
					}
				}
				if (num3 > 0)
				{
					BuildServiceCanopy(transform, new Vector3(9f, 0f, 8f), num3 == 1);
				}
				break;
			}
			}
			trainStation.Crates = new List<Transform>();
			int num13 = num2 switch
			{
				3 => 7, 
				4 => 10, 
				_ => 4, 
			};
			if (!looted.Contains(trainStation.Id))
			{
				for (int num14 = 0; num14 < num13; num14++)
				{
					TrainResource trainResource;
					int num15;
					switch (num2)
					{
					case 0:
						trainResource = ((num14 % 2 == 0) ? TrainResource.FuelCan : TrainResource.Metal);
						num15 = ((num14 % 2 == 0) ? 4 : 90);
						break;
					case 1:
						trainResource = num14 switch
						{
							2 => TrainResource.Wire, 
							1 => TrainResource.Battery, 
							0 => TrainResource.SolarPanel, 
							_ => TrainResource.Charger, 
						};
						num15 = ((num14 < 2) ? 3 : ((num14 == 2) ? 35 : 2));
						break;
					case 2:
						trainResource = ((num14 % 2 == 0) ? TrainResource.Medicine : TrainResource.Food);
						num15 = ((num14 % 2 == 0) ? 12 : 18);
						break;
					case 3:
						trainResource = ((num14 == 6) ? TrainResource.Ammo460 : ((TrainResource)(12 + (trainStation.Id + num14) % 10)));
						num15 = ((num14 == 6) ? 9 : ((trainResource == TrainResource.Ammo152) ? 30 : 120));
						break;
					default:
						trainResource = ((num14 < 3) ? ((TrainResource)num14) : ((num14 < 5) ? TrainResource.Generator : ((num14 < 7) ? TrainResource.Water : ((TrainResource)(12 + (trainStation.Id + num14) % 10)))));
						num15 = ((num14 == 0) ? 250 : ((num14 < 3) ? 60 : ((num14 < 5) ? 3 : ((num14 < 7) ? 30 : 160))));
						break;
					}
					int num16 = ((trainStation.Id == 0) ? 100 : (72 + (trainStation.Id * 37 + num14 * 19) % 65));
					int baseQuantity = Mathf.Max(1, Mathf.RoundToInt((float)(num15 * num16) / 100f));
					float x = ((num14 % 3 == 0) ? 4.1f : (5.1f + (float)(num14 % 3) * 2.8f));
					Vector3 position = new Vector3(x, 0.635f, -4f + (float)(num14 / 3) * 3.1f);
					Transform transform3 = transform;
					if (list2.Count > 0 && num14 != 0 && num14 != 3)
					{
						int num17 = num14 - 1 - ((num14 > 3) ? 1 : 0);
						transform3 = list2[num17 / 2 % list2.Count];
						position = new Vector3((num17 % 2 == 0) ? (-1.25f) : 1.25f, 0.635f, 1.25f + (float)(num17 / (2 * list2.Count)) * 1.1f);
					}
					CreateStationCrate(trainStation, transform3, position, num14, trainResource, baseQuantity, transform3 != transform);
				}
			}
			for (int num18 = 0; num18 < list2.Count; num18++)
			{
				CreateStationCrate(trainStation, list2[num18], new Vector3(0f, 0.635f, 2.65f), (num18 < 8) ? (20 + num18) : (30 + num18), TrainResource.Metal, (flag2 ? 340 : 70) + (trainStation.Id + num18) % 4 * 15, indoors: true);
			}
			if (list2.Count > 0)
			{
				CreateStationCrate(trainStation, list2[0], new Vector3(1.25f, 0.635f, -0.3f), 28, TrainResource.Medicine, 4 + trainStation.Id % 3, indoors: true);
				CreateStationCrate(trainStation, list2[0], new Vector3(-1.25f, 0.635f, -0.3f), 29, TrainResource.Dynamite, 2 + trainStation.Id % 3, indoors: true);
			}
			if (flag2)
			{
				TrainResource[] array = new TrainResource[10]
				{
					TrainResource.Battery,
					TrainResource.SolarPanel,
					TrainResource.Generator,
					TrainResource.Medicine,
					TrainResource.Ammo762,
					TrainResource.Ammo105,
					TrainResource.Dynamite,
					TrainResource.Charger,
					TrainResource.Wire,
					TrainResource.FuelCan
				};
				for (int num19 = 0; num19 < array.Length; num19++)
				{
					TrainStation station = trainStation;
					Transform support = list2[num19];
					Vector3 position2 = new Vector3(1.3f, 0.635f, 2.55f);
					int index = 60 + num19;
					TrainResource resource = array[num19];
					int baseQuantity2;
					switch (num19)
					{
					default:
						baseQuantity2 = 12;
						break;
					case 8:
						baseQuantity2 = 170;
						break;
					case 4:
					case 5:
						baseQuantity2 = 350;
						break;
					}
					CreateStationCrate(station, support, position2, index, resource, baseQuantity2, indoors: true);
				}
			}
			if (list2.Count == 0)
			{
				CreateStationCrate(trainStation, transform, new Vector3(8f, 0.635f, 2.8f), 20, TrainResource.Metal, 65 + trainStation.Id % 4 * 15, indoors: false);
			}
			EngineerMaterials.Apply(transform.gameObject);
		}
		foreach (TrainStation item2 in list)
		{
			if (stations.Contains(item2))
			{
				continue;
			}
			if (item2.Root != null)
			{
				UnityEngine.Object.Destroy(item2.Root.gameObject);
			}
			foreach (Zombie guard in item2.Guards)
			{
				if (guard != null)
				{
					UnityEngine.Object.Destroy(guard.gameObject);
				}
			}
		}
	}

	private void CreateStationCrate(TrainStation station, Transform support, Vector3 position, int index, TrainResource resource, int baseQuantity, bool indoors)
	{
		int num = station.Id * 100 + index;
		if (collectedCrates.Contains(num))
		{
			return;
		}
		int value;
		int quantity = (partialCrates.TryGetValue(num, out value) ? value : GenerationScale(baseQuantity));
		Transform transform;
		if (resource >= TrainResource.Ammo762 && resource <= TrainResource.Ammo460)
		{
			transform = AmmoCrate(support, position, (int)(resource - 12 + 1), quantity, "Supply crate " + index);
		}
		else
		{
			transform = new GameObject("Supply container " + index).transform;
			transform.SetParent(support, worldPositionStays: false);
			transform.localPosition = position;
			bool flag = resource == TrainResource.Medicine;
			bool flag2 = resource == TrainResource.Dynamite;
			Armored(transform, "Supply crate " + index, new Vector3(0f, 0.45f, 0f), new Vector3(1f, 0.9f, 1f), flag ? new Color(0.66f, 0.12f, 0.12f) : (flag2 ? new Color(0.71f, 0.29f, 0.11f) : (indoors ? brass : steel)), null, collision: true);
			Part(transform, "Supply lid", new Vector3(0f, 0.93f, 0f), new Vector3(1.04f, 0.06f, 1.04f), paint);
			Mark(transform, DeathTrainCatalogue.ResourceNames[(int)resource] + "\n×" + quantity, new Vector3(0f, 0.52f, -0.51f), indoors ? 0.055f : 0.04f);
			if (flag)
			{
				Part(transform, "Medical cross long", new Vector3(0f, 0.969f, 0f), new Vector3(0.43f, 0.016f, 0.13f), Color.white, PrimitiveType.Cube, collision: false);
				Part(transform, "Medical cross short", new Vector3(0f, 0.969f, 0f), new Vector3(0.13f, 0.016f, 0.43f), Color.white, PrimitiveType.Cube, collision: false);
			}
		}
		if (indoors)
		{
			Mark(transform, resource switch
			{
				TrainResource.Dynamite => "ДИНАМИТ", 
				TrainResource.Medicine => "АПТЕЧКИ", 
				_ => "ПРИПАСЫ", 
			}, new Vector3(0f, 1.12f, 0f), 0.06f);
		}
		TrainLootCrate trainLootCrate = transform.gameObject.AddComponent<TrainLootCrate>();
		trainLootCrate.Key = num;
		trainLootCrate.Resource = resource;
		trainLootCrate.BaseQuantity = baseQuantity;
		trainLootCrate.Quantity = quantity;
		station.Crates.Add(transform);
	}

	private void RefreshCrateQuantity(TrainLootCrate crate)
	{
		if (!(crate == null) && !partialCrates.ContainsKey(crate.Key))
		{
			int num = GenerationScale(crate.BaseQuantity);
			if (crate.Quantity != num)
			{
				crate.Quantity = num;
				UpdateCrateLabel(crate, partial: false);
			}
		}
	}

	private static void UpdateCrateLabel(TrainLootCrate crate, bool partial)
	{
		TextMesh[] componentsInChildren = crate.GetComponentsInChildren<TextMesh>();
		foreach (TextMesh textMesh in componentsInChildren)
		{
			if (textMesh.text.Contains("\n"))
			{
				textMesh.text = DeathTrainCatalogue.ResourceNames[(int)crate.Resource] + "\n" + (partial ? "Осталось: " : "×") + crate.Quantity;
			}
		}
	}

	private TrainStation DockedSolarStation()
	{
		if (Speed >= 0.1f)
		{
			return null;
		}
		foreach (TrainStation station in stations)
		{
			if (station.Id % 5 == 1 && station.Root != null && Mathf.Abs(station.Root.position.z - (Consist.position.z + 2.75f)) < 18f)
			{
				return station;
			}
		}
		return null;
	}

	private float StationSolarRate()
	{
		TrainStation trainStation = ((SolarExposure <= 0f) ? null : DockedSolarStation());
		if (trainStation != null)
		{
			return (float)trainStation.Panels.Count * 2.5f * SolarExposure;
		}
		return 0f;
	}

	private bool TryTakeStationPanel(out bool atPanel)
	{
		atPanel = false;
		if (Player == null || Player.Health <= 0f)
		{
			return false;
		}
		TrainStationPanel trainStationPanel = null;
		TrainStation trainStation = null;
		float num = 2.8f;
		foreach (TrainStation station in stations)
		{
			foreach (TrainStationPanel panel in station.Panels)
			{
				if (!(panel == null))
				{
					float num2 = Vector3.Distance(Player.transform.position, panel.transform.position + Vector3.up * 1.45f);
					if (num2 < num)
					{
						num = num2;
						trainStationPanel = panel;
						trainStation = station;
					}
				}
			}
		}
		if (trainStationPanel == null)
		{
			return false;
		}
		atPanel = true;
		if (Day < 4)
		{
			Notify("Панель можно снять с 4-го дня");
			return false;
		}
		if (DockedSolarStation() != trainStation)
		{
			Notify("Остановите поезд у этого солнечного поста");
			return false;
		}
		foreach (Zombie guard in trainStation.Guards)
		{
			if (guard != null && Vector3.Distance(guard.transform.position, trainStationPanel.transform.position) < 14f)
			{
				Notify("Сначала устраните охрану у панели");
				return false;
			}
		}
		if (Resource(TrainResource.SolarPanel) >= 1000 + Mathf.RoundToInt(storageBonus))
		{
			Notify("Нет места для солнечной панели");
			return false;
		}
		if (!collectedCrates.Add(trainStationPanel.Key))
		{
			return false;
		}
		Resources[5]++;
		Achievements.Unlock("train-solar");
		trainStation.Panels.Remove(trainStationPanel);
		trainStationPanel.gameObject.SetActive(value: false);
		UnityEngine.Object.Destroy(trainStationPanel.gameObject);
		Notify("Панель снята. Установите её через Q → Солнце");
		SaveRun();
		return true;
	}

	private static Vector3 HousePosition(int index, int variant)
	{
		return variant switch
		{
			1 => new Vector3((float)(16 + index % 2 * 8) + (float)(index / 2) * 1.3f, 0f, index / 2 * 15 - 8), 
			2 => new Vector3(15.8f + (float)(index % 2 * 9) + (float)(index / 2) * 1.7f, 0f, index / 2 * 19 - 10 + index % 2 * 2), 
			_ => new Vector3(16 + index % 2 * 9, 0f, index / 2 * 17 - 7), 
		};
	}

	private void DressStationPlatform(Transform parent, string name, int number, int type)
	{
		Color color = new Color(0.77f, 0.56f, 0.24f);
		Color color2 = new Color(0.26f, 0.29f, 0.295f);
		Color color3 = new Color(0.38f, 0.23f, 0.13f);
		Part(parent, "Platform steel edge trim", new Vector3(3.53f, 0.65f, 0f), new Vector3(0.15f, 0.045f, 37.75f), color2, PrimitiveType.Cube, collision: false);
		for (int i = 0; i < 19; i++)
		{
			Part(parent, "Painted platform boundary dash", new Vector3(3.78f, 0.629f, -18 + i * 2), new Vector3(0.16f, 0.007f, 1.1f), color, PrimitiveType.Cube, collision: false);
		}
		for (int j = -1; j <= 1; j += 2)
		{
			Part(parent, "Station sign steel post", new Vector3(5.94f, 1.56f, -8f + (float)j * 1.5f), new Vector3(0.12f, 1.88f, 0.12f), color2, PrimitiveType.Cube, collision: false);
		}
		Part(parent, "Station identification sign plate", new Vector3(5.94f, 2.79f, -8f), new Vector3(0.12f, 0.69f, 3.52f), color3, PrimitiveType.Cube, collision: false);
		for (int k = -1; k <= 1; k += 2)
		{
			Mark(parent, name + "  ·  " + number, new Vector3(5.94f + (float)k * 0.063f, 2.79f, -8f), 0.026f, Quaternion.Euler(0f, -k * 90, 0f)).color = new Color(0.91f, 0.81f, 0.62f);
		}
		if (type != 0)
		{
			return;
		}
		Part(parent, "Raised diesel header pipe", new Vector3(16.35f, 1.26f, -0.95f), new Vector3(0.22f, 7.6f, 0.22f), color3, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
		for (int l = 0; l < 3; l++)
		{
			float num = -8 + l * 7;
			for (int m = -1; m <= 1; m += 2)
			{
				Part(parent, "Reservoir retaining saddle hoop", new Vector3(14f, 3f, num + (float)m * 1.44f), new Vector3(3.034f, 0.115f, 3.034f), color2, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			}
			Part(parent, "Diesel tank filler neck", new Vector3(14f, 4.57f, num), new Vector3(0.34f, 0.12f, 0.34f), color2, PrimitiveType.Cylinder, collision: false);
			Part(parent, "Diesel tank filler cap", new Vector3(14f, 4.72f, num), new Vector3(0.44f, 0.045f, 0.44f), color2, PrimitiveType.Cylinder, collision: false);
			Part(parent, "Reservoir outlet riser", new Vector3(15.55f, 1.7f, num), new Vector3(0.16f, 0.51f, 0.16f), color3, PrimitiveType.Cylinder, collision: false);
			Part(parent, "Reservoir outlet coupling", new Vector3(15.83f, 1.26f, num), new Vector3(0.16f, 0.53f, 0.16f), color3, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(0f, 0f, 90f));
			Part(parent, "Reservoir outlet hand wheel", new Vector3(16.32f, 1.54f, num), new Vector3(0.27f, 0.045f, 0.27f), color, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(0f, 0f, 90f));
		}
	}

	private void BuildServiceCanopy(Transform parent, Vector3 origin, bool workshop)
	{
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				Part(parent, "Canopy column", origin + new Vector3((float)i * 2.5f, 2.15f, (float)j * 2.35f), new Vector3(0.18f, 3.1f, 0.18f), steel);
			}
		}
		Part(parent, workshop ? "Workshop roof" : "Caravan awning", origin + Vector3.up * 3.78f, new Vector3(5.7f, 0.2f, 5.6f), workshop ? steel : paint, PrimitiveType.Cube, collision: true, Quaternion.Euler(0f, 0f, (!workshop) ? 8 : 0));
		Part(parent, "Canopy back service bench", origin + new Vector3(0f, 1.11f, 1.95f), new Vector3(3.8f, 0.93f, 0.57f), brass);
	}

	private void BuildSettlementHouse(Transform house, int index)
	{
		Color color = ((index % 2 == 0) ? new Color(0.48f, 0.31f, 0.19f) : new Color(0.28f, 0.39f, 0.33f));
		Part(house, "Raised concrete house floor", new Vector3(0f, 0.215f, 0f), new Vector3(5.9f, 0.84f, 7.15f), steel);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(house, "Corrugated side wall", new Vector3((float)i * 2.72f, 1.97f, 0f), new Vector3(0.19f, 2.68f, 6.9f), color);
			Part(house, "Entry panel", new Vector3((float)i * 1.82f, 1.97f, -3.44f), new Vector3(1.82f, 2.68f, 0.18f), color);
			Part(house, "Door frame upright", new Vector3((float)i * 0.93f, 1.86f, -3.58f), new Vector3(0.16f, 2.46f, 0.16f), brass);
			Part(house, "Boarded window sill", new Vector3((float)i * 1.8f, 1.67f, -3.58f), new Vector3(0.94f, 0.11f, 0.15f), brass, PrimitiveType.Cube, collision: false);
			Part(house, "Amber window insert", new Vector3((float)i * 1.8f, 1.98f, -3.55f), new Vector3(0.88f, 0.55f, 0.055f), new Color(0.65f, 0.46f, 0.23f), PrimitiveType.Cube, collision: false);
			Part(house, "Window split bar", new Vector3((float)i * 1.8f, 1.98f, -3.59f), new Vector3(0.045f, 0.55f, 0.06f), steel, PrimitiveType.Cube, collision: false);
			Part(house, "Angled roof panel", new Vector3((float)i * 1.49f, 3.72f, 0f), new Vector3(3.12f, 0.13f, 7.65f), paint, PrimitiveType.Cube, collision: true, Quaternion.Euler(0f, 0f, -i * 18));
			Part(house, "Exterior corner reinforcement", new Vector3((float)i * 2.72f, 1.98f, -3.58f), new Vector3(0.16f, 2.72f, 0.16f), steel, PrimitiveType.Cube, collision: false);
		}
		Part(house, "Back wall", new Vector3(0f, 1.97f, 3.43f), new Vector3(5.6f, 2.68f, 0.18f), color);
		Part(house, "Roof ridge cap", new Vector3(0f, 4.22f, 0f), new Vector3(0.26f, 0.14f, 7.67f), steel, PrimitiveType.Cube, collision: false);
		Part(house, "Doorway header", new Vector3(0f, 3.17f, -3.45f), new Vector3(2f, 0.38f, 0.2f), steel);
		Part(house, "Entry step first", new Vector3(0f, -0.1f, -4.91f), new Vector3(2.2f, 0.28f, 0.46f), steel);
		Part(house, "Entry step lower", new Vector3(0f, 0.06f, -4.48f), new Vector3(2.15f, 0.51f, 0.42f), steel);
		Part(house, "Entry step upper", new Vector3(0f, 0.22f, -4.03f), new Vector3(2.05f, 0.54f, 0.47f), steel);
		Part(house, "Rain awning", new Vector3(0f, 3.19f, -4.11f), new Vector3(2.55f, 0.13f, 1.22f), steel, PrimitiveType.Cube, collision: false);
		Part(house, "Entry signal lamp", new Vector3(0f, 2.84f, -3.61f), new Vector3(0.2f, 0.19f, 0.12f), new Color(1f, 0.73f, 0.34f), PrimitiveType.Cube, collision: false);
		Light light = Part(house, "Supply room lantern", new Vector3(0f, 2.85f, 0.25f), new Vector3(0.24f, 0.14f, 0.24f), new Color(1f, 0.71f, 0.32f), PrimitiveType.Cube, collision: false).AddComponent<Light>();
		light.color = new Color(1f, 0.7f, 0.38f);
		light.intensity = 1.15f;
		light.range = 5f;
		light.shadows = LightShadows.None;
		Mark(house, "СКЛАД " + (index + 1), new Vector3(0f, 3.02f, -3.62f), 0.043f);
		Part(house, "Interior workbench", new Vector3(-1.93f, 1.15f, -1.62f), new Vector3(0.75f, 1.02f, 0.95f), steel);
	}

	private void UpdateStationGuards()
	{
		foreach (TrainStation station in stations)
		{
			if (station.GuardsSpawned || looted.Contains(station.Id) || Mathf.Abs(station.Root.position.z - Consist.position.z) > 125f)
			{
				continue;
			}
			station.GuardsSpawned = true;
			Physics.SyncTransforms();
			int num = station.Id % 5;
			int num2 = StationVariant(station.Id);
			bool flag = IsSupplyHub(station.Id);
			int num3 = (flag ? 26 : ((num == 4) ? 12 : (3 + num)));
			int num4 = (flag ? 10 : ((num == 4) ? 4 : ((num == 3) ? 3 : ((num == 2 || num2 > 0) ? 2 : 0))));
			for (int i = 0; i < num3; i++)
			{
				bool flag2 = i < num4;
				Vector3 vector = Vector3.zero;
				bool flag3 = false;
				if (flag2)
				{
					for (int j = 0; j < 10; j++)
					{
						Vector3 position = ((num == 3 || num == 4) ? (HousePosition(i % (flag ? 10 : ((num == 4) ? 4 : 2)), num2) + new Vector3((float)(j % 3 - 1) * 0.65f, 0.655f, -0.8f + (float)(j / 3) * 0.44f)) : new Vector3(((num == 2) ? 10f : 8f) + (float)(j % 3 - 1) * 0.6f, 0.65f, (float)(num switch
						{
							0 => -5, 
							2 => 4, 
							_ => 5, 
						}) + ((i == 0) ? (-1.1f) : 1.1f)));
						vector = station.Root.TransformPoint(position);
						if (!Physics.CheckCapsule(vector + Vector3.up * 0.42f, vector + Vector3.up * 1.55f, 0.39f, -5, QueryTriggerInteraction.Ignore) && Physics.Raycast(vector + Vector3.up * 2f, Vector3.up, 4f, -5, QueryTriggerInteraction.Ignore))
						{
							flag3 = true;
							break;
						}
					}
				}
				flag2 = flag2 && flag3;
				int num5 = 0;
				while (!flag3 && num5 < 60)
				{
					int num6 = i + num5;
					vector = station.Root.TransformPoint(new Vector3(4.7f + (float)(num6 % 5) * 1.5f, 1.58f, 8 + num6 / 5 % 3 * 3));
					if (!Physics.CheckCapsule(vector + Vector3.down * 0.45f, vector + Vector3.up * 0.45f, 0.42f, -5, QueryTriggerInteraction.Ignore))
					{
						flag3 = true;
						break;
					}
					num5++;
				}
				if (flag3)
				{
					Zombie zombie = Zombie.Create(vector, (i % 4 == 0) ? Zombie.Kind.Runner : Zombie.Kind.Normal);
					station.Guards.Add(zombie);
					Physics.SyncTransforms();
					TrainStationGuard trainStationGuard = zombie.gameObject.AddComponent<TrainStationGuard>();
					trainStationGuard.Owner = this;
					trainStationGuard.Enemy = zombie;
					trainStationGuard.Home = (flag2 ? vector : station.Root.TransformPoint(new Vector3(12f, 1f, 0f)));
					trainStationGuard.UnderCover = flag2;
				}
			}
		}
	}

	public bool CollectNearest()
	{
		if (Player == null || Player.Health <= 0f)
		{
			return false;
		}
		Transform transform = null;
		TrainStation trainStation = null;
		float num = 3.5f;
		foreach (TrainStation station in stations)
		{
			foreach (Transform crate in station.Crates)
			{
				if (crate != null)
				{
					float num2 = Vector3.Distance(Player.transform.position, crate.position + Vector3.up * 0.5f);
					if (num2 < num)
					{
						transform = crate;
						trainStation = station;
						num = num2;
					}
				}
			}
		}
		if (transform == null)
		{
			Notify("Подойдите к маркированному ящику (E)");
			return false;
		}
		foreach (Zombie guard in trainStation.Guards)
		{
			if (guard != null && Vector3.Distance(guard.transform.position, transform.position) < 14f)
			{
				Notify("Припасы под охраной — устраните угрозу возле ящика");
				return false;
			}
		}
		TrainLootCrate component = transform.GetComponent<TrainLootCrate>();
		if (component == null || collectedCrates.Contains(component.Key))
		{
			return false;
		}
		RefreshCrateQuantity(component);
		int num3 = ((component.Resource == TrainResource.Metal) ? MetalCapacity : (1000 + Mathf.RoundToInt(storageBonus)));
		int num4 = ((component.Resource == TrainResource.Medicine && Player.Health < Player.MaxHealth) ? 1 : 0);
		int num5 = Resource(component.Resource);
		int num6 = Mathf.Min(component.Quantity - num4, Mathf.Max(0, num3 - num5));
		if (num6 + num4 == 0)
		{
			Notify("Нет места: " + DeathTrainCatalogue.ResourceNames[(int)component.Resource]);
			return false;
		}
		Achievements.Unlock("train-loot");
		if (trainStation.Id % 5 == 4)
		{
			Achievements.Unlock("train-village-loot");
		}
		float num7 = 0f;
		if (num4 > 0)
		{
			num7 = Mathf.Min(25f, Player.MaxHealth - Player.Health);
			Player.Health += num7;
		}
		if (component.Resource == TrainResource.Metal)
		{
			AddTrainMetal(num6);
		}
		else
		{
			Resources[(int)component.Resource] += num6;
		}
		component.Quantity -= num6 + num4;
		Notify((num4 > 0) ? $"Аптечка восстановила {num7:0} ОЗ · аптечек в запасе: {Resource(component.Resource)}" : ("Получено " + DeathTrainCatalogue.ResourceNames[(int)component.Resource] + " ×" + num6 + " · всего " + Resource(component.Resource)));
		if (component.Quantity == 0)
		{
			partialCrates.Remove(component.Key);
			collectedCrates.Add(component.Key);
			trainStation.Crates.Remove(transform);
			transform.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(transform.gameObject);
			if (trainStation.Crates.Count == 0)
			{
				looted.Add(trainStation.Id);
			}
		}
		else
		{
			partialCrates[component.Key] = component.Quantity;
			UpdateCrateLabel(component, partial: true);
		}
		SaveRun();
		return true;
	}

	public void SelectResourceViewForValidation(bool full, int scroll = 0)
	{
		resourceView = full;
		panelOpen = true;
		inventoryScroll = new Vector2(0f, scroll);
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
	}

	public void ValidatePowerRules()
	{
		if (OnlineProtocol.Argument("-defense-validate") == null)
		{
			throw new InvalidOperationException("QA only");
		}
		float engineCharge = EngineCharge;
		float reserveCharge = ReserveCharge;
		float speed = Speed;
		int tractionNotch = TractionNotch;
		bool reserveDrive = ReserveDrive;
		bool flag = tractionStarved;
		ReserveDrive = false;
		tractionStarved = false;
		EngineCharge = 200f;
		ReserveCharge = 100f;
		StoreGeneration(20f, 0f);
		if (Mathf.Abs(EngineCharge - 200f) > 0.001f || Mathf.Abs(ReserveCharge - 120f) > 0.001f)
		{
			throw new Exception("Solar must charge only reserve");
		}
		EngineCharge = 100f;
		ReserveCharge = 100f;
		SetTractionNotch(4);
		Speed = 8f;
		MoveTraction(1f);
		if (EngineCharge >= 100f || ReserveCharge != 100f)
		{
			throw new Exception("Main must drain before reserve");
		}
		EngineCharge = 0f;
		ReserveCharge = 100f;
		MoveTraction(1f);
		if (ReserveCharge != 100f || EngineCharge != 0f)
		{
			throw new Exception("Reserve must wait for manual switch");
		}
		if (!SwitchPower() || !ReserveDrive)
		{
			throw new Exception("Manual R power switch failed");
		}
		SetTractionNotch(4);
		MoveTraction(1f);
		if (ReserveCharge >= 100f || EngineCharge != 0f)
		{
			throw new Exception("Selected reserve must power traction");
		}
		EngineCharge = 50f;
		ReserveCharge = 100f;
		if (ChargeFromReserve(30f) != 0f || ReserveCharge != 100f)
		{
			throw new Exception("Manual charger cannot drain reserve before main");
		}
		EngineCharge = 0f;
		if (Mathf.Abs(ChargeFromReserve(30f) - 30f) > 0.001f || Mathf.Abs(EngineCharge - 30f) > 0.001f || Mathf.Abs(ReserveCharge - 70f) > 0.001f)
		{
			throw new Exception("Empty-main charger must conserve energy");
		}
		EngineCharge = engineCharge;
		ReserveCharge = reserveCharge;
		Speed = speed;
		ReserveDrive = reserveDrive;
		tractionStarved = flag;
		SetTractionNotch(tractionNotch);
		Debug.Log("DEFENSE PASS: solar reserve / manual reserve switch");
	}

	public void PositionForValidation(float z)
	{
		Debug.Log("DEFENSE QA POSITION before consist=" + Consist.position.ToString() + " player=" + Player.transform.position.ToString() + " relative=" + (Player.transform.position - Consist.position).ToString() + " onBoard=" + RiderOnBoard);
		CharacterController component = Player.GetComponent<CharacterController>();
		component.enabled = false;
		Vector3 vector = new Vector3(0f, 0f, z) - Consist.position;
		Consist.position += vector;
		Distance = z;
		Player.transform.position += vector;
		component.enabled = true;
		Physics.SyncTransforms();
		SetTractionNotch(0);
		Speed = 0f;
		RiderOnBoard = false;
		stationRegion = -999;
		rampGroundChecked = false;
		UpdateStations();
		Debug.Log("DEFENSE QA POSITION after consist=" + Consist.position.ToString() + " player=" + Player.transform.position.ToString() + " relative=" + (Player.transform.position - Consist.position));
	}

	internal void PrepareVerifiedFinale()
	{
		if (OnlineProtocol.Argument("-defense-validate") == null)
		{
			throw new InvalidOperationException("QA only");
		}
		for (int i = 0; i < 10; i++)
		{
			waveSpawned[i] = true;
		}
		Elapsed = 7200.0;
	}

	internal void PrepareRailwayGraphicsCapture()
	{
		nextSandstorm = 7200.0;
		nextSupplyFlight = 7200.0;
	}

	public TrainRocketeer SpawnRocketeer(int wave, int index)
	{
		Transform car = Wagons[index % Wagons.Count];
		float num = ((index % 2 != 0) ? 1 : (-1));
		Zombie zombie = Zombie.Create(SpawnBesideTrain(car, num, 2 + index));
		zombie.gameObject.name = "Rocket launcher zombie";
		zombie.ClimbingTrain = true;
		TrainRocketeer trainRocketeer = zombie.gameObject.AddComponent<TrainRocketeer>();
		Transform transform = new GameObject("Rocket launcher").transform;
		transform.SetParent(zombie.transform, worldPositionStays: false);
		transform.localPosition = new Vector3(0.36f, 1.36f, 0.12f);
		Part(transform, "Launcher tube", new Vector3(0f, 0f, 0.08f), new Vector3(0.25f, 0.5f, 0.25f), steel, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
		Part(transform, "Amber launcher collar", new Vector3(0f, 0f, 0.49f), new Vector3(0.32f, 0.08f, 0.32f), brass, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
		trainRocketeer.Initialize(this, zombie, wave, num, transform);
		rocketeers.Add(trainRocketeer);
		return trainRocketeer;
	}

	private int RocketeersInWave(int wave)
	{
		int num = 0;
		foreach (TrainRocketeer rocketeer in rocketeers)
		{
			if (rocketeer != null && rocketeer.Wave == wave)
			{
				num++;
			}
		}
		return num;
	}

	private void ResetRocketCombat()
	{
		foreach (TrainRocketeer rocketeer in rocketeers)
		{
			if (rocketeer != null)
			{
				rocketeer.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(rocketeer.gameObject);
			}
		}
		rocketeers.Clear();
		TrainEnemyRocket[] componentsInChildren = GetComponentsInChildren<TrainEnemyRocket>();
		foreach (TrainEnemyRocket obj in componentsInChildren)
		{
			obj.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(obj.gameObject);
		}
		powerOutages.Clear();
	}

	internal static bool IsRocketPowerTarget(int id)
	{
		return DeathTrainCatalogue.Items[id].Family switch
		{
			4 => id != 82, 
			2 => true, 
			_ => false, 
		};
	}

	internal float AvailablePowerRate(int family, float installedRate)
	{
		foreach (KeyValuePair<TrainEquipmentMarker, float> powerOutage in powerOutages)
		{
			if (!(powerOutage.Key == null) && !(Time.time >= powerOutage.Value))
			{
				TrainItem trainItem = DeathTrainCatalogue.Items[powerOutage.Key.Item];
				if (trainItem.Family == family)
				{
					installedRate -= (float)trainItem.Tier * ((family == 2) ? 0.55f : 3f);
				}
			}
		}
		return Mathf.Max(0f, installedRate);
	}

	internal bool RocketTargetOnline(TrainEquipmentMarker item)
	{
		if (powerOutages.TryGetValue(item, out var value))
		{
			return Time.time >= value;
		}
		return true;
	}

	internal void RocketImpact(Vector3 position, int wave)
	{
		Effects.Explosion(position);
		if (Ending || Won || GameRoot.BaseLost)
		{
			return;
		}
		float num = float.PositiveInfinity;
		Transform wagon = null;
		foreach (Transform wagon2 in Wagons)
		{
			Vector3 vector = wagon2.InverseTransformPoint(position);
			Vector3 position2 = new Vector3(Mathf.Clamp(vector.x, -2f, 2f), Mathf.Clamp(vector.y, 0.55f, 4f), Mathf.Clamp(vector.z, (wagon2 == Wagons[0]) ? (-7f) : (-4.5f), (wagon2 == Wagons[0]) ? 7f : 4.5f));
			float num2 = Vector3.Distance(wagon2.TransformPoint(position2), position);
			if (num2 < num)
			{
				num = num2;
				wagon = wagon2;
			}
		}
		if (num < 3.2f)
		{
			DamageWagon(wagon, (float)(52 + wave * 5) * Mathf.Lerp(1f, 0.18f, num / 3.2f));
		}
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			if (!(equipmentRoot == null) && !(Vector3.Distance(equipmentRoot.position + Vector3.up * 0.55f, position) >= 2.25f))
			{
				TrainEquipmentMarker component = equipmentRoot.GetComponent<TrainEquipmentMarker>();
				if (IsRocketPowerTarget(component.Item))
				{
					powerOutages[component] = Time.time + 16f + (float)wave;
					Notify((DeathTrainCatalogue.Items[component.Item].Family == 2) ? "Ракета повредила солнечные панели — зарядка прервана" : "Ракета повредила генератор — подача энергии прервана");
				}
			}
		}
	}

	internal TrainSandSnake SpawnSandSnake(int wave, int index)
	{
		Transform target = Wagons[Mathf.Max((Wagons.Count > 1) ? 1 : 0, Wagons.Count - 1 - index)];
		float num = ((index % 2 == 0) ? 1f : (-1f));
		Zombie zombie = Zombie.CreateTrainSerpent(Wagons[Wagons.Count - 1].position + new Vector3(num * (2.9f + (float)index), 0.48f, -22 - index * 6), 220 + wave * 13);
		TrainSandSnake trainSandSnake = zombie.gameObject.AddComponent<TrainSandSnake>();
		trainSandSnake.Initialize(this, zombie, target, num, wave);
		serpents.Add(trainSandSnake);
		return trainSandSnake;
	}

	internal void WarnSerpent()
	{
		Achievements.Unlock("train-snake");
		Notify("Пустынный змей обвил вагон! Сбейте его с борта");
	}

	internal float SerpentWidth(Transform car)
	{
		if (!HasDeckExtension(car, -1f) && !HasDeckExtension(car, 1f))
		{
			return 2.65f;
		}
		return 3.48f;
	}

	internal IEnumerator VerifyWeaponWheel(string folder)
	{
		Require(SharedGameInput.ReviewEnabled, "Input test flag is required.");
		Require(!Player.TrainDynamiteEquipped, "The rifle is initially equipped.");
		SharedGameInput.ReviewWheelFrame = Time.frameCount + 1;
		SharedGameInput.ReviewWheelDelta = 0.12f;
		yield return null;
		yield return null;
		Require(Player.TrainDynamiteEquipped, "Wheel-up equips the dynamite through the player update.");
		yield return null;
		Require(Player.TrainDynamiteEquipped, "The same wheel event does not switch weapons again.");
		SharedGameInput.ReviewWheelFrame = Time.frameCount + 1;
		SharedGameInput.ReviewWheelDelta = -120f;
		yield return null;
		yield return null;
		Require(!Player.TrainDynamiteEquipped, "Wheel-down equips the rifle through the player update.");
		Require(global::ReleaseVersionNumber.Compare("5.5.2.1.1", "5.5.2.1") > 0 && global::ReleaseVersionNumber.Compare("5.5.2.1.10", "5.5.2.1.2") > 0 && global::ReleaseVersionNumber.Compare("5.5", "5.5.0") == 0 && !global::ReleaseVersionNumber.TryParse("5.5..1", out var _), "The updater accepts and sorts five-part versions.");
		File.WriteAllText(Path.Combine(folder, "WEAPON-WHEEL-PASSED.txt"), "Wheel-up and wheel-down equip both weapons exactly once. Five-part updater versions passed.");
		static void Require(bool condition, string message)
		{
			if (!condition)
			{
				throw new InvalidOperationException(message);
			}
		}
	}

	internal IEnumerator VerifyTrainDynamite(string folder)
	{
		int rifleAmmo = Resource(TrainResource.Ammo762);
		SaveRun();
		DeathTrainSave deathTrainSave = JsonUtility.FromJson<DeathTrainSave>(File.ReadAllText(SavePath));
		Array.Resize(ref deathTrainSave.resources, 23);
		File.WriteAllText(SavePath, JsonUtility.ToJson(deathTrainSave));
		Require(LoadRun() && Resource(TrainResource.Dynamite) == 3 && Resource(TrainResource.Ammo762) == rifleAmmo, "The previous train save receives the new starting stock without losing rifle ammo.");
		yield return null;
		Elapsed = 465.0;
		Vector3 origin = new Vector3(-8f, 1f, 300f);
		Require(TryThrowDynamite(origin, Vector3.forward) && Resource(TrainResource.Dynamite) == 2 && Resource(TrainResource.Ammo762) == rifleAmmo && !Achievements.HasAward("train-dynamite"), "Throwing spends one bundle and leaves the achievement locked until the blast.");
		PlayerGrenade projectile = UnityEngine.Object.FindFirstObjectByType<PlayerGrenade>();
		Require(projectile != null && projectile.name == "Train dynamite bundle", "The throw spawns the modeled projectile.");
		projectile.GetComponent<Rigidbody>().isKinematic = true;
		Zombie target = Zombie.Create(origin + Vector3.right * 1.4f);
		Zombie outside = Zombie.Create(origin + Vector3.left * 12f);
		bool climbingTrain = true;
		outside.ClimbingTrain = true;
		target.ClimbingTrain = climbingTrain;
		target.TakeDamage(target.MaxHealth - 1f);
		outside.TakeDamage(outside.MaxHealth - 1f);
		yield return new WaitForSeconds(2.65f);
		Require(projectile == null, "The live fuse removes the dynamite on detonation.");
		Require(Achievements.HasAward("train-dynamite"), "Only the live detonation awards the achievement.");
		Require(target == null || target.Defeated, "The blast hits the nearby zombie.");
		Require(outside != null && !outside.Defeated, "The blast leaves the out-of-range zombie alive.");
		Resources[23] = 0;
		Require(!TryThrowDynamite(origin, Vector3.forward), "An empty inventory cannot spawn additional dynamite.");
		SaveRun();
		Require(LoadRun() && Resource(TrainResource.Dynamite) == 0 && Resource(TrainResource.Ammo762) == rifleAmmo, "An empty reserve stays empty after reloading a current save.");
		File.WriteAllText(Path.Combine(folder, "DYNAMITE-PASSED.txt"), "Legacy save, independent stock, physical projectile, fuse, splash, achievement and save/reload passed.");
		static void Require(bool condition, string message)
		{
			if (!condition)
			{
				throw new InvalidOperationException(message);
			}
		}
	}

	internal IEnumerator VerifySpeedAchievement(string folder)
	{
		waveSpawned[0] = true;
		if (CurrentSpeedLimit != 89f)
		{
			throw new InvalidOperationException("The first train wave caps at 89 km/h.");
		}
		waveSpawned[1] = true;
		if (CurrentSpeedLimit != 93f || Achievements.HasAward("train-speed"))
		{
			throw new InvalidOperationException("The second wave caps at 93 km/h and cannot unlock train-speed.");
		}
		waveSpawned[2] = true;
		if (CurrentSpeedLimit != 97f)
		{
			throw new InvalidOperationException("The third train wave must allow 97 km/h.");
		}
		Speed = 26.472223f;
		float initial = Speed;
		float deadline = Time.realtimeSinceStartup + 2f;
		while (!Achievements.HasAward("train-speed") && Time.realtimeSinceStartup < deadline)
		{
			yield return null;
		}
		if (Speed <= 26.527779f || !Achievements.HasAward("train-speed"))
		{
			throw new InvalidOperationException("Live traction did not cross the train speed threshold.");
		}
		File.WriteAllText(Path.Combine(folder, "train-speed.txt"), $"Normal traction crossed {initial * 3.6f:0.00} -> {Speed * 3.6f:0.00} km/h; wave caps 89/93/97 km/h.");
	}

	private void ObserveTrainAchievements(Vector3 delta)
	{
		if (Player == null || Player.IsDead || GameRoot.BaseLost)
		{
			return;
		}
		bool flag = Speed >= 0.1f;
		if (flag && delta.sqrMagnitude > 1E-06f && !achievementTrainMoving)
		{
			achievementTrainMoving = true;
			Achievements.Unlock("train-move");
		}
		else if (!flag && achievementTrainMoving)
		{
			achievementTrainMoving = false;
			TrainStation trainStation = null;
			float num = 20f;
			foreach (TrainStation station in stations)
			{
				if (!(station.Root == null))
				{
					float num2 = Mathf.Abs(station.Root.position.z - (Consist.position.z + 2.75f));
					if (num2 < num)
					{
						trainStation = station;
						num = num2;
					}
				}
			}
			if (trainStation != null)
			{
				Achievements.Unlock("train-stop");
				if (trainStation.Id % 5 == 4)
				{
					Achievements.Unlock("train-village");
				}
			}
		}
		if (Time.time < nextTrainAchievementTick)
		{
			return;
		}
		nextTrainAchievementTick = Time.time + 0.2f;
		int count = Mathf.FloorToInt(Consist.position.z);
		Achievements.RecordObjective("train-1000", count, 10);
		Achievements.RecordObjective("train-64000", count, 250);
		if (Speed * 3.6f > 95.5f)
		{
			Achievements.Unlock("train-speed");
		}
		if (IsNight)
		{
			Achievements.Unlock("train-night");
			if (EngineCharge <= 0.01f && ReserveCharge <= 0.01f)
			{
				Achievements.Unlock("train-flat");
			}
		}
		else if (achievementTrainWasNight)
		{
			Achievements.Unlock("train-dawn");
		}
		achievementTrainWasNight = IsNight;
	}

	internal void RecordStationGuardDefeat(Zombie zombie)
	{
		foreach (TrainStation station in stations)
		{
			if (station.Id % 5 == 4 && station.Guards.Contains(zombie))
			{
				if (!station.Guards.Exists((Zombie guard) => guard != null && !guard.Defeated))
				{
					Achievements.Unlock("train-clear");
				}
				break;
			}
		}
	}

	private static bool ValidNightCounts(int[] counts, int max)
	{
		if (counts != null)
		{
			if (counts.Length == 10)
			{
				return !Array.Exists(counts, (int count) => count < 0 || count > max);
			}
			return false;
		}
		return true;
	}

	private int MountIndex(Transform support)
	{
		int num = gangways.IndexOf(support);
		if (num < 0)
		{
			return Wagons.IndexOf(support);
		}
		return -2 - num;
	}

	private Transform MountSupport(int index)
	{
		if (index >= 0)
		{
			if (index >= Wagons.Count)
			{
				return null;
			}
			return Wagons[index];
		}
		if (index > -2 || index < -1 - gangways.Count)
		{
			return null;
		}
		return gangways[-2 - index];
	}

	private void AddGangway(int index)
	{
		float num = Wagons[index - 1].localPosition.z - WagonLength(Wagons[index - 1]) * 0.5f;
		float num2 = Wagons[index].localPosition.z + 4.5f;
		Transform transform = new GameObject("Inter-car build support").transform;
		transform.SetParent(Consist, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 0f, (num + num2) * 0.5f);
		Part(transform, "Hinged inter-car gangway", new Vector3(0f, 1.82f, 0f), new Vector3(1.05f, 0.16f, num - num2 + 0.25f), steel);
		gangways.Add(transform);
		routeFollowers.Add(transform);
	}

	private void EnsureWagonCount(int count)
	{
		while (Wagons.Count < count)
		{
			float z = ((Wagons.Count == 1) ? (-3f) : (Wagons[Wagons.Count - 1].localPosition.z - 10f));
			Transform transform = Chassis("Purchased engineering flatcar " + (PurchasedWagons + 1), z, 9f);
			Wagons.Add(transform);
			AddGangway(Wagons.Count - 1);
			AddFloodlights(transform);
			EngineerMaterials.Apply(transform.gameObject);
			if (TrainCanyon.DetailedRollingStock)
			{
				ApplyRailwayFinish(transform.gameObject);
			}
			EngineerMaterials.Apply(gangways[gangways.Count - 1].gameObject);
		}
	}

	private bool BuyWagon()
	{
		if (PurchasedWagons >= 4)
		{
			Notify("Достигнут предел вагонов");
			return false;
		}
		string text = ConsistServiceBlock();
		if (text.Length != 0)
		{
			Notify(text);
			return false;
		}
		if (Resource(TrainResource.Metal) < 600)
		{
			Notify($"Для вагона нужно {600} металла");
			return false;
		}
		AddTrainMetal(-600);
		EnsureWagonCount(Wagons.Count + 1);
		AlignConsistToRoute();
		Physics.SyncTransforms();
		Notify($"Вагон прицеплен · всего {Wagons.Count - 1} вагонов");
		SaveRun();
		return true;
	}

	private bool TryRefuelAtTank(out bool atTank)
	{
		atTank = false;
		if (Player == null || Player.Health <= 0f)
		{
			return false;
		}
		foreach (TrainStation station in stations)
		{
			foreach (Transform tank in station.Tanks)
			{
				if (tank == null || Vector3.Distance(Player.transform.position, tank.position) > 4.1f)
				{
					continue;
				}
				atTank = true;
				if (Speed >= 0.1f || Mathf.Abs(station.Root.position.z - (Consist.position.z + 2.75f)) >= 24f)
				{
					Notify("Остановите поезд у топливной станции");
					return false;
				}
				int num = 0;
				int num2 = 0;
				for (int i = 0; i < Installed.Count; i++)
				{
					if (StarterEquipmentCoupled(i))
					{
						int num3 = Installed[i];
						TrainItem trainItem = DeathTrainCatalogue.Items[num3];
						if (trainItem.Family == 4 && num3 != 82)
						{
							num += 80 * trainItem.Tier;
							num2++;
						}
					}
				}
				if (num2 == 0)
				{
					Notify("В составе нет топливных генераторов");
					return false;
				}
				int num4 = num - Resource(TrainResource.Fuel);
				if (num4 <= 0)
				{
					Notify("Топливные генераторы заправлены");
					return false;
				}
				Resources[8] += num4;
				Player.Oil = Resource(TrainResource.Fuel);
				Notify($"Заправлено генераторов: {num2} · добавлено {num4} л");
				SaveRun();
				return true;
			}
		}
		return false;
	}

	internal bool RecordMoonShot(Vector3 origin, Vector3 direction, float obstruction)
	{
		if (!IsNight || moon == null || !moon.gameObject.activeInHierarchy || moonShots >= 10)
		{
			return false;
		}
		Vector3 lhs = moon.position - origin;
		float num = Vector3.Dot(lhs, direction);
		float num2 = moon.lossyScale.x * 0.5f;
		float num3 = lhs.sqrMagnitude - num * num;
		if (num <= 0f || num3 > num2 * num2 || obstruction < num - Mathf.Sqrt(Mathf.Max(0f, num2 * num2 - num3)))
		{
			return false;
		}
		moonShots++;
		if (moonShots == 10)
		{
			Achievements.Unlock("train-moon");
		}
		return true;
	}

	internal IEnumerator VerifyExpansion(string folder)
	{
		TrainCannon[] componentsInChildren = GetComponentsInChildren<TrainCannon>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		Require(gangways.Count == 3 && MountSupport(MountIndex(gangways[0])) == gangways[0], "The first gangway is a saved construction support.");
		Camera componentInChildren = Player.GetComponentInChildren<Camera>();
		Vector3 vector = gangways[0].TransformPoint(new Vector3(0.32f, 1.9f, 0f));
		Quaternion rotation = componentInChildren.transform.rotation;
		Vector3 position = componentInChildren.transform.position;
		componentInChildren.transform.position = vector + new Vector3(0.32f, 4f, 0f);
		componentInChildren.transform.LookAt(vector);
		SelectConstruction(80);
		Physics.SyncTransforms();
		Speed = 12f;
		Require(PlaceSelected(componentInChildren), "Aiming at the first gangway places a floor while moving: " + placementFailure);
		Require(Mounts[Mounts.Count - 1].car == MountIndex(gangways[0]), "The floor belongs to the transition rather than a distant wagon.");
		componentInChildren.transform.SetPositionAndRotation(position, rotation);
		Speed = 0f;
		AddTrainMetal(900);
		RiderOnBoard = true;
		int num = Resource(TrainResource.Metal);
		Require(BuyWagon() && Wagons.Count == 5 && gangways.Count == 4 && Resource(TrainResource.Metal) == num - 600, "Buying a wagon charges exactly once and couples a buildable flatcar.");
		Require(FinaleTravelEnd + Wagons[4].localPosition.z - 4.5f > 85002f, "The extended consist can fully clear the finale gate.");
		Require(LoadRun() && Wagons.Count == 5 && MountSupport(Mounts[Mounts.Count - 1].car) == gangways[0], "The wagon and the original gangway floor survive reload.");
		PositionForValidation(StationZ(0));
		yield return null;
		TrainStation trainStation = stations.Find((TrainStation item) => item.Id == 0);
		Require(trainStation != null && trainStation.Tanks.Count == 3, "Oil station has accessible marked tanks.");
		Transform transform = trainStation.Tanks[0];
		CharacterController component = Player.GetComponent<CharacterController>();
		component.enabled = false;
		Player.transform.position = transform.position + Vector3.left * 2f;
		component.enabled = true;
		Require(Install(40), "A second fuel generator can be mounted on the train.");
		Resources[8] = 0;
		Require(InteractWorld() && Resource(TrainResource.Fuel) == 80 * DeathTrainCatalogue.Items[40].Tier * 2, "One interaction refills the combined capacity of both fuel generators.");
		int num2 = Resource(TrainResource.Fuel);
		Require(InteractWorld() && num2 == Resource(TrainResource.Fuel), "Repeating E does not overfill the shared tank.");
		PositionForValidation(StationZ(14));
		yield return null;
		TrainStation trainStation2 = stations.Find((TrainStation item) => item.Id == 14);
		Require(trainStation2 != null && IsSupplyHub(14) && !IsSupplyHub(4) && trainStation2.Crates.Count >= 28, "Rare super-village has ten stocked buildings.");
		int num3 = 0;
		foreach (Transform crate in trainStation2.Crates)
		{
			TrainLootCrate component2 = crate.GetComponent<TrainLootCrate>();
			if (component2.Resource == TrainResource.Metal)
			{
				num3 += component2.Quantity;
			}
		}
		Require(num3 > 3000, "Super-village contains a substantial stockpile of metal.");
		float num4 = 0f;
		float num5 = float.PositiveInfinity;
		foreach (Transform item in trainStation2.Root)
		{
			if (item.name == "Survivor dwelling")
			{
				num4 = Mathf.Max(num4, item.localPosition.x + 3.1f);
			}
			if (item.name == "Settlement perimeter barricade")
			{
				num5 = Mathf.Min(num5, item.localPosition.x - 0.25f);
			}
		}
		Require(num5 > num4 + 0.5f, "Perimeter fence does not intersect dwellings.");
		PositionForValidation(650f);
		AdvanceClock(480.0 - Elapsed);
		Require(IsNight && WavesSpawned == 1 && nightBatches[0] == 1 && WavesCleared == 0, "First wave starts at nightfall.");
		AdvanceClock(19.0);
		Require(ActiveVehicles(0) == 1, "A vehicle raid arrives without waiting for another wave.");
		TrainRaiderVehicle trainRaiderVehicle = raiderVehicles[0];
		Require(trainRaiderVehicle.GetComponentsInChildren<Light>().Length == 2, "Raid vehicle has real headlamp lights.");
		float num6 = Vector3.Distance(trainRaiderVehicle.transform.position, Wagons[1].position);
		for (int num7 = 0; num7 < 90; num7++)
		{
			if (!trainRaiderVehicle.HasRaider)
			{
				break;
			}
			trainRaiderVehicle.Pursue(0.1f);
		}
		Require(trainRaiderVehicle != null && Vector3.Distance(trainRaiderVehicle.transform.position, Wagons[1].position) < num6 * 0.45f, "A vehicle closes on its target from behind the consist.");
		for (int num8 = 0; num8 < 110; num8++)
		{
			if (!trainRaiderVehicle.HasRaider)
			{
				break;
			}
			trainRaiderVehicle.Pursue(0.1f);
		}
		Require(!trainRaiderVehicle.HasRaider && AboardThreats > 0, $"A vehicle occupant can transfer to the train. Car {trainRaiderVehicle.transform.position}, target {Wagons[1].position}.");
		Require(trainRaiderVehicle.ShotsFired > 0, "The raider fires before jumping onto the train.");
		DamageRaiderVehicles(trainRaiderVehicle.transform.position, 5f, 1000f);
		Require(!trainRaiderVehicle.gameObject.activeSelf, "A nearby explosion destroys the raid vehicle.");
		UpdateDesertLight();
		Vector3 position2 = firstPerson.transform.position;
		Vector3 normalized = (moon.position - position2).normalized;
		Require(!RecordMoonShot(position2, normalized, 4f), "An obstruction blocks a shot aimed at the moon.");
		Require(!RecordMoonShot(position2, -normalized, float.PositiveInfinity), "An off-target shot does not count.");
		for (int num9 = 0; num9 < 9; num9++)
		{
			Require(RecordMoonShot(position2, normalized, float.PositiveInfinity), "A clear hit on the moon counts.");
		}
		Require(!Achievements.HasAward("train-moon"), "The achievement stays locked after nine hits.");
		SaveRun();
		Require(LoadRun() && moonShots == 9, "Moon progress persists through reload.");
		UpdateDesertLight();
		position2 = firstPerson.transform.position;
		normalized = (moon.position - position2).normalized;
		Require(RecordMoonShot(position2, normalized, float.PositiveInfinity) && Achievements.HasAward("train-moon"), "The tenth hit unlocks the moon achievement.");
		int num10 = nightBatches[0];
		AdvanceClock(720.0 - Elapsed - 2.0);
		Require(nightBatches[0] > num10, "Reinforcements still arrive within two seconds of dawn.");
		AdvanceClock(2.01);
		num10 = nightBatches[0];
		AdvanceClock(10.0);
		Require(!IsNight && nightBatches[0] == num10, "Morning stops the spawner.");
		AdvanceClock(1200.0 - Elapsed);
		AdvanceClock(18.0);
		AdvanceClock(110.0);
		Require(raidsSent[1] == 2 && RaidCountForNight(9) == 10, "The number of vehicle raids increases by night.");
		Require(raiderVehicles.Find((TrainRaiderVehicle car) => car != null && car.Wave == 1 && car.HasRaider) != null, "Later-night vehicles spawn in the campaign.");
		File.WriteAllText(Path.Combine(folder, "EXPANSION-PASSED.txt"), "Moving construction, gangway, wagon purchase and reload, combined fueling, village stock and clearance, dusk to dawn, pursuit and boarding, blast, moon award and later-night escalation passed.");
		static void Require(bool condition, string message)
		{
			if (!condition)
			{
				throw new InvalidOperationException(message);
			}
		}
	}

	internal static int RaidCountForNight(int night)
	{
		return 1 + night;
	}

	private int ActiveVehicles(int wave)
	{
		int num = 0;
		foreach (TrainRaiderVehicle raiderVehicle in raiderVehicles)
		{
			if (raiderVehicle != null && raiderVehicle.Wave == wave && raiderVehicle.HasRaider)
			{
				num++;
			}
		}
		return num;
	}

	private void UpdateRaiderVehicles(float dt)
	{
		for (int num = raiderVehicles.Count - 1; num >= 0; num--)
		{
			TrainRaiderVehicle trainRaiderVehicle = raiderVehicles[num];
			if (trainRaiderVehicle == null)
			{
				raiderVehicles.RemoveAt(num);
			}
			else
			{
				trainRaiderVehicle.Pursue(dt);
			}
		}
		threats.RemoveAll((TrainThreat threat) => threat == null);
	}

	private void ClearRaiderVehicles()
	{
		foreach (TrainRaiderVehicle raiderVehicle in raiderVehicles)
		{
			if (raiderVehicle != null)
			{
				raiderVehicle.Retire();
			}
		}
		raiderVehicles.Clear();
	}

	internal void DamageRaiderVehicles(Vector3 center, float radius, float damage)
	{
		foreach (TrainRaiderVehicle raiderVehicle in raiderVehicles)
		{
			if (raiderVehicle != null && Vector3.Distance(raiderVehicle.transform.position, center) <= radius)
			{
				raiderVehicle.TakeDamage(damage);
			}
		}
	}

	internal void SpawnRaiderVehicle(int wave, int index)
	{
		int num = (wave * 3 + index) % 6;
		float num2 = (((wave + index) % 2 == 0) ? 1 : (-1));
		float num3 = ((!ReverseTravel) ? 1 : (-1));
		Transform transform = ((Wagons.Count == 1) ? Wagons[0] : Wagons[1 + index % (Wagons.Count - 1)]);
		float z = transform.position.z - (float)(76 + index % 3 * 12) * num3;
		GameObject gameObject = new GameObject("Desert raider pursuit vehicle " + num);
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.position = new Vector3(CenterOfTrackAt(z) + num2 * 12f, 0f, z);
		gameObject.transform.rotation = Quaternion.LookRotation(Vector3.forward * num3);
		float num4 = 4.6f + 0.32f * (float)(num % 3);
		float num5 = 2.05f + (float)(num / 3) * 0.28f;
		Color color = ((num % 2 == 0) ? new Color(0.49f, 0.21f, 0.1f) : new Color(0.28f, 0.34f, 0.3f));
		Armored(gameObject.transform, "Welded rusted truck frame", new Vector3(0f, 0.72f, 0f), new Vector3(num5, 0.66f, num4), color, null, collision: true);
		Armored(gameObject.transform, "Armored hood and radiator", new Vector3(0f, 1.19f, num4 * 0.29f), new Vector3(num5 * 0.9f, 0.56f, num4 * 0.37f), steel, null, collision: true);
		Armored(gameObject.transform, "Driver cab", new Vector3(0f, 1.53f, 0.25f), new Vector3(num5 * 0.78f, (num == 4) ? 1.11f : 0.8f, 1.45f), color, null, collision: true);
		Part(gameObject.transform, "Dusty armored windshield", new Vector3(0f, 1.77f, 0.99f), new Vector3(num5 * 0.64f, 0.31f, 0.08f), black, PrimitiveType.Cube, collision: false);
		Part(gameObject.transform, "Reinforced bumper", new Vector3(0f, 0.57f, num4 * 0.51f), new Vector3(num5 + 0.26f, 0.22f, 0.3f), steel);
		List<Transform> list = new List<Transform>();
		int num6 = ((num == 5) ? 3 : 2);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < num6; j++)
			{
				float z2 = Mathf.Lerp((0f - num4) * 0.33f, num4 * 0.33f, (float)j / ((float)num6 - 1f));
				Transform transform2 = Part(gameObject.transform, "Off-road tire", new Vector3((float)i * num5 * 0.52f, 0.47f, z2), new Vector3(0.94f, 0.22f, 0.94f), black, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(0f, 0f, 90f)).transform;
				list.Add(transform2);
				Part(transform2, "Tire rim center", new Vector3(0f, (float)(-i) * 0.99f, 0f), new Vector3(0.53f, 0.1f, 0.53f), brass, PrimitiveType.Cylinder, collision: false);
			}
			if (num == 1 || num == 4 || num == 5)
			{
				for (int k = 0; k < 3; k++)
				{
					Armored(gameObject.transform, "Spaced scrapyard armor", new Vector3((float)i * num5 * 0.51f, 1.04f, -1.3f + 0.74f * (float)k), new Vector3(0.22f, 0.52f, 0.68f), steel);
				}
			}
			if (num == 2 || num == 5)
			{
				Part(gameObject.transform, "Vertical scorched exhaust", new Vector3((float)i * num5 * 0.43f, 1.77f, -0.64f), new Vector3(0.16f, 0.77f, 0.16f), black, PrimitiveType.Cylinder, collision: false);
			}
			if (num == 3 || num == 4)
			{
				Part(gameObject.transform, "Rear armored fuel drum", new Vector3((float)i * 0.51f, 1.19f, -1.62f), new Vector3(0.78f, 0.37f, 0.78f), color, PrimitiveType.Cylinder, collision: false);
			}
			GameObject obj = Part(gameObject.transform, "High intensity pursuit headlamp", new Vector3((float)i * num5 * 0.35f, 1.12f, num4 * 0.49f), new Vector3(0.35f, 0.3f, 0.12f), new Color(1f, 0.82f, 0.43f), PrimitiveType.Cube, collision: false);
			UseUnlit(obj, new Color(1f, 0.92f, 0.63f));
			Light light = obj.AddComponent<Light>();
			light.type = LightType.Spot;
			light.range = 45f;
			light.spotAngle = 34f;
			light.intensity = 4.2f;
			light.color = new Color(1f, 0.83f, 0.58f);
			light.shadows = LightShadows.None;
		}
		if (num == 0 || num == 2)
		{
			for (int l = -2; l <= 2; l++)
			{
				Part(gameObject.transform, "Salvaged bumper tooth", new Vector3((float)l * 0.39f, 0.72f, num4 * 0.54f), new Vector3(0.13f, 0.28f, 0.26f), steel, PrimitiveType.Cube, collision: false, Quaternion.Euler(31f, 0f, 0f));
			}
		}
		EngineerMaterials.Apply(gameObject);
		Zombie zombie = Zombie.Create(gameObject.transform.TransformPoint(new Vector3(0f, 1.15f, -1.3f)));
		zombie.gameObject.name = "Vehicle raider";
		zombie.StrengthenTrainRaider(wave);
		zombie.ClimbingTrain = true;
		Transform transform3 = new GameObject("Scrap gun").transform;
		transform3.SetParent(zombie.transform, worldPositionStays: false);
		transform3.localPosition = new Vector3(0.35f, 1.3f, 0.33f);
		Part(transform3, "Scrap gun receiver", new Vector3(0f, 0f, 0.13f), new Vector3(0.15f, 0.17f, 0.48f), steel, PrimitiveType.Cube, collision: false);
		Part(transform3, "Scrap gun barrel", new Vector3(0f, 0f, 0.52f), new Vector3(0.07f, 0.07f, 0.35f), black, PrimitiveType.Cube, collision: false);
		TrainRaiderVehicle trainRaiderVehicle = gameObject.AddComponent<TrainRaiderVehicle>();
		trainRaiderVehicle.Initialize(this, zombie, transform, list, wave, num2, index);
		raiderVehicles.Add(trainRaiderVehicle);
	}

	internal bool FindRaiderLanding(Transform target, float side, out Vector3 local)
	{
		for (int i = 0; i < 12; i++)
		{
			int num = i % 6;
			float z = (float)(num / 2 + 1) * 0.82f * (float)((num % 2 == 0) ? 1 : (-1));
			float num2 = ((i < 6) ? BoardingLane(target, side, z) : 0.38f);
			local = new Vector3(side * num2, 1.96f, z);
			Vector3 vector = target.TransformPoint(local);
			if (!Physics.CheckCapsule(vector + Vector3.up * 0.39f, vector + Vector3.up * 1.52f, 0.29f, -1048581, QueryTriggerInteraction.Ignore))
			{
				return true;
			}
		}
		local = Vector3.zero;
		return false;
	}

	internal void FinishVehicleBoarding(Zombie enemy, Transform target, float side, int wave, Vector3 landing)
	{
		CharacterController component = enemy.GetComponent<CharacterController>();
		component.enabled = false;
		enemy.transform.position = target.TransformPoint(landing);
		component.enabled = true;
		enemy.ClimbingTrain = false;
		TrainThreat trainThreat = enemy.gameObject.AddComponent<TrainThreat>();
		enemy.MoveSpeed = 7f + (float)Day * 0.35f;
		trainThreat.Setup(this, enemy, wave, target, side);
		trainThreat.StartAboard();
		threats.Add(trainThreat);
	}

	internal bool IsManning(TrainCannon cannon)
	{
		return manualCannon == cannon;
	}

	private TrainCannon NearestManualCannon()
	{
		if (Player == null || Player.Health <= 0f || Driving || ExternalView || !RiderOnBoard)
		{
			return null;
		}
		TrainCannon result = null;
		float num = 3.35f;
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			if (!(equipmentRoot == null) && equipmentRoot.gameObject.activeInHierarchy && equipmentRoot.GetComponent<TrainEquipmentMarker>().Item == 83)
			{
				float num2 = Vector3.Distance(Player.transform.position, equipmentRoot.position);
				if (!(num2 >= num))
				{
					result = equipmentRoot.GetComponentInChildren<TrainCannon>();
					num = num2;
				}
			}
		}
		return result;
	}

	private bool TryTakeManualCannon()
	{
		TrainCannon trainCannon = NearestManualCannon();
		if (trainCannon == null)
		{
			return false;
		}
		manualCannon = trainCannon;
		Player.SetTrainCannonView(aiming: true);
		Notify("Пушка 460 мм · мышь — прицел · ЛКМ — выстрел · E — выйти");
		return true;
	}

	private void ReleaseManualCannon()
	{
		if (!(manualCannon == null))
		{
			manualCannon = null;
			if (Player != null)
			{
				Player.SetTrainCannonView(aiming: false);
			}
		}
	}

	internal void UpdateManualCannon(Camera camera)
	{
		if (!ManningCannon || camera == null)
		{
			return;
		}
		Vector3 forward = camera.transform.forward;
		Vector3 position = camera.transform.position;
		Vector3 vector = position + forward * 180f;
		RaycastHit[] array = Physics.RaycastAll(position, forward, 180f, -5, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RaycastHit raycastHit = array2[num];
			if (!raycastHit.transform.IsChildOf(Consist) && !(raycastHit.transform.GetComponentInParent<PlayerController>() != null))
			{
				vector = raycastHit.point;
				break;
			}
		}
		manualCannon.AimManual(vector);
		if (SharedGameInput.ArtilleryDown)
		{
			if (manualCannon.ReloadRemaining > 0f)
			{
				Notify("Орудие ещё перезаряжается");
			}
			else if (Resource(TrainResource.Ammo460) == 0)
			{
				Notify("Нужны снаряды 460 мм");
			}
			else
			{
				manualCannon.FireManual(vector);
			}
		}
	}

	internal bool IsCoupled(Transform car)
	{
		if (car != null)
		{
			return Wagons.Contains(car);
		}
		return false;
	}

	private bool StarterEquipmentCoupled(int index)
	{
		if (index >= 5)
		{
			return true;
		}
		if ((brokenStarterMask & (1 << index)) != 0)
		{
			return false;
		}
		return ((index < 2) ? 1 : ((index == 3) ? 3 : 2)) < 4 - lostStarterWagons;
	}

	private float WagonIntegrity(Transform car)
	{
		if (!wreckIntegrity.TryGetValue(car, out var value))
		{
			return 320f;
		}
		return value;
	}

	private Transform NearbyDamagedWagon()
	{
		if (Player == null)
		{
			return null;
		}
		for (int i = 1; i < Wagons.Count; i++)
		{
			Transform transform = Wagons[i];
			if (!(WagonIntegrity(transform) >= 320f))
			{
				Vector3 vector = transform.InverseTransformPoint(Player.transform.position);
				if (Mathf.Abs(vector.x) < 3.15f && Mathf.Abs(vector.z) < 4.5f && vector.y > 0.4f && vector.y < 5f)
				{
					return transform;
				}
			}
		}
		return null;
	}

	internal void DamageTrainAt(Vector3 where, float amount)
	{
		Transform wagon = null;
		float num = float.PositiveInfinity;
		foreach (Transform wagon2 in Wagons)
		{
			float num2 = Mathf.Abs(wagon2.position.z - where.z);
			if (!(num2 >= num))
			{
				num = num2;
				wagon = wagon2;
			}
		}
		DamageWagon(wagon, amount);
	}

	internal void DamageWagon(Transform wagon, float amount)
	{
	}

	private static bool IsTailMount(TrainMount mount, int first)
	{
		if (mount != null)
		{
			if (mount.car < first)
			{
				if (mount.car <= -2)
				{
					return -2 - mount.car >= first - 1;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	private void DetachTail(int first)
	{
		float num = (Wagons[first - 1].position.z + Wagons[first].position.z) * 0.5f;
		if (Player != null && Player.transform.position.z < num)
		{
			RiderOnBoard = false;
		}
		if (ManningCannon)
		{
			for (int i = first; i < Wagons.Count; i++)
			{
				if (manualCannon.transform.IsChildOf(Wagons[i]))
				{
					ReleaseManualCannon();
					break;
				}
			}
		}
		for (int num2 = Mounts.Count - 1; num2 >= 0; num2--)
		{
			if (IsTailMount(Mounts[num2], first))
			{
				Mounts.RemoveAt(num2);
				Installed.RemoveAt(num2 + 5);
			}
		}
		int num3 = 4 - lostStarterWagons;
		for (int j = first; j < num3; j++)
		{
			int num4 = (j - 1) * 8;
			int num5 = ((j == 3) ? Resources.Length : Mathf.Min(Resources.Length, num4 + 8));
			for (int k = num4; k < num5; k++)
			{
				Resources[k] = 0;
			}
			if (j == 1)
			{
				ReserveCharge = 0f;
			}
		}
		lostStarterWagons = 4 - Mathf.Min(first, num3);
		int num6 = Wagons.Count - first;
		GameObject gameObject = new GameObject("Detached braking consist");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.position = new Vector3(CenterOfTrackAt(num), 0f, num);
		List<Transform> list = new List<Transform>();
		RemoveTail(first, gameObject.transform, list);
		gameObject.AddComponent<TrainDetachedTail>().Begin(this, TravelVelocity, list);
		Recalculate();
		ReserveCharge = Mathf.Min(ReserveCharge, MaxReserve);
		TrainHealth = Mathf.Min(TrainHealth, MaxTrainHealth);
		if (Player != null)
		{
			Player.Metal = Resource(TrainResource.Metal);
			Player.Oil = Resource(TrainResource.Fuel);
		}
		Notify((num6 == 1) ? "Вагон отцепился · его оборудование и припасы потеряны" : $"Сцепка сорвалась · потеряно вагонов: {num6}");
		AlertLostWagons(num6);
		SaveRun();
	}

	private void RestoreConsist(DeathTrainSave save)
	{
		int num = 4 - save.lostStarterWagons;
		int num2 = num + save.extraWagons;
		if (save.wagonIntegrity != null && (save.wagonIntegrity.Length != num2 - 1 || Array.Exists(save.wagonIntegrity, (float value) => !float.IsFinite(value) || value <= 0f || value > 320f)))
		{
			throw new InvalidDataException("Invalid wagon integrity");
		}
		TrainDetachedTail[] componentsInChildren = GetComponentsInChildren<TrainDetachedTail>(includeInactive: true);
		for (int num3 = 0; num3 < componentsInChildren.Length; num3++)
		{
			UnityEngine.Object.Destroy(componentsInChildren[num3].gameObject);
		}
		int num4 = Mathf.Min(num, 4 - lostStarterWagons);
		if (num != num4)
		{
			throw new InvalidDataException("Restore earlier starter wagons in a fresh train world");
		}
		if (num < 4 - lostStarterWagons)
		{
			RemoveTail(num4, null, null);
		}
		if (Wagons.Count > num2)
		{
			RemoveTail(num2, null, null);
		}
		lostStarterWagons = save.lostStarterWagons;
		EnsureWagonCount(num2);
		wreckIntegrity.Clear();
		if (save.wagonIntegrity != null)
		{
			for (int num5 = 1; num5 < num2; num5++)
			{
				wreckIntegrity[Wagons[num5]] = save.wagonIntegrity[num5 - 1];
			}
		}
	}

	private void RemoveTail(int first, Transform parked, List<Transform> turning)
	{
		for (int num = Wagons.Count - 1; num >= first; num--)
		{
			Transform car = Wagons[num];
			Transform floor = gangways[num - 1];
			EquipmentRoots.RemoveAll((Transform root) => root == null || root.IsChildOf(car) || root.IsChildOf(floor));
			wreckIntegrity.Remove(car);
			for (int num2 = wheels.Count - 1; num2 >= 0; num2--)
			{
				if (wheels[num2].IsChildOf(car))
				{
					turning?.Add(wheels[num2]);
					wheels.RemoveAt(num2);
				}
			}
			for (int num3 = trainLights.Count - 1; num3 >= 0; num3--)
			{
				Light light = trainLights[num3];
				if (light.transform.IsChildOf(car))
				{
					light.enabled = false;
					trainLights.RemoveAt(num3);
				}
			}
			TrainCannon[] componentsInChildren = car.GetComponentsInChildren<TrainCannon>();
			foreach (TrainCannon obj in componentsInChildren)
			{
				obj.enabled = false;
				LineRenderer component = obj.GetComponent<LineRenderer>();
				if (component != null)
				{
					component.enabled = false;
				}
			}
			routeFollowers.Remove(floor);
			gangways.RemoveAt(num - 1);
			Wagons.RemoveAt(num);
			if (parked == null)
			{
				car.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(car.gameObject);
			}
			else
			{
				car.SetParent(parked, worldPositionStays: true);
			}
			if (parked != null && num > first)
			{
				floor.SetParent(parked, worldPositionStays: true);
			}
			else
			{
				floor.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(floor.gameObject);
			}
		}
	}

	internal IEnumerator VerifyArtilleryAndWreck(string folder)
	{
		Transform transform = Wagons[3];
		AddTrainMetal(350);
		Resources[22] = 24;
		Require(Install(83, transform, new Vector3(1.39f, 4.06f, 1.6f)), "A 460 mm gun can be installed in the existing build catalogue.");
		TrainCannon componentInChildren = EquipmentRoots[EquipmentRoots.Count - 1].GetComponentInChildren<TrainCannon>();
		TrainCannon[] componentsInChildren = GetComponentsInChildren<TrainCannon>();
		foreach (TrainCannon trainCannon in componentsInChildren)
		{
			if (trainCannon != componentInChildren)
			{
				trainCannon.enabled = false;
			}
		}
		CharacterController component = Player.GetComponent<CharacterController>();
		component.enabled = false;
		Player.transform.position = transform.TransformPoint(new Vector3(0.4f, 1.98f, 1.5f));
		component.enabled = true;
		RiderOnBoard = true;
		Require(InteractWorld() && IsManning(componentInChildren), "E at the installed cannon takes manual control.");
		Camera camera = new GameObject("Artillery test view").AddComponent<Camera>();
		camera.enabled = false;
		camera.transform.position = componentInChildren.transform.position + new Vector3(0f, 0.49f, 0f);
		Vector3 vector = camera.transform.position + new Vector3(0f, 2f, -28f);
		camera.transform.LookAt(vector);
		Zombie zombie = Zombie.Create(vector - Vector3.up);
		Zombie zombie2 = Zombie.Create(vector + new Vector3(0f, -1f, 4f));
		bool climbingTrain = true;
		zombie2.ClimbingTrain = true;
		zombie.ClimbingTrain = climbingTrain;
		Physics.SyncTransforms();
		int num = Resource(TrainResource.Ammo460);
		SharedGameInput.ReviewArtilleryFrame = Time.frameCount;
		UpdateManualCannon(camera);
		Require(componentInChildren.Shots == 1 && componentInChildren.Hits == 1 && componentInChildren.SplashHits > 0 && Resource(TrainResource.Ammo460) == num - 1, $"Manual artillery result: shots={componentInChildren.Shots}, hits={componentInChildren.Hits}, splash={componentInChildren.SplashHits}, shells={num}->{Resource(TrainResource.Ammo460)}.");
		UpdateManualCannon(camera);
		Require(componentInChildren.Shots == 1, "The 460 mm cannon enforces its reload in manual mode.");
		Require(InteractWorld() && !ManningCannon, "E releases the cannon.");
		UnityEngine.Object.Destroy(camera.gameObject);
		DamageWagon(transform, 90f);
		SaveRun();
		Require(LoadRun() && Mathf.Approximately(WagonIntegrity(transform), 230f), "Partial wagon damage is persisted.");
		componentInChildren = EquipmentRoots[EquipmentRoots.Count - 1].GetComponentInChildren<TrainCannon>();
		int num2 = Resource(TrainResource.Ammo460);
		Resources[11] = 12;
		Require(num2 > 0, "Fixture has stored ammunition before wagon loss.");
		Speed = 17f;
		SetTractionNotch(4);
		DamageWagon(transform, 320f);
		TrainDetachedTail componentInChildren2 = GetComponentInChildren<TrainDetachedTail>();
		Require(componentInChildren2 != null && Wagons.Count == 3 && componentInChildren2.Velocity > 0f && transform.IsChildOf(componentInChildren2.transform), "Wagon leaves the moving consist at its current speed.");
		Require(!componentInChildren.enabled && !Installed.Contains(83) && Resource(TrainResource.Ammo460) == 0 && Resource(TrainResource.Medicine) == 12, "The disconnected wagon loses its cannon and ammunition while unrelated cargo survives.");
		Vector3 position = componentInChildren2.transform.position;
		componentInChildren2.Brake(1f);
		Require(componentInChildren2.Velocity > 0f && componentInChildren2.Velocity < 17f && componentInChildren2.transform.position.z > position.z, "The disconnected wagon rolls independently while braking.");
		componentInChildren2.Brake(2f);
		Require(componentInChildren2.Velocity == 0f, "The disconnected wagon eventually stops.");
		Require(LoadRun() && Wagons.Count == 3 && Resource(TrainResource.Ammo460) == 0 && lostStarterWagons == 1, "Reload does not restore the lost starter wagon or cargo.");
		AddTrainMetal(700);
		RiderOnBoard = true;
		Require(BuyWagon() && Wagons.Count == 4 && PurchasedWagons == 1, "A new flatcar can replace the lost wagon.");
		DamageWagon(Wagons[1], 320f);
		Require(Wagons.Count == 1 && ReserveCharge == 0f, "Losing the battery wagon disconnects the trailing cars and loses the reserve.");
		Require(LoadRun() && Wagons.Count == 1, "A locomotive-only save reloads.");
		AddTrainMetal(800);
		RiderOnBoard = true;
		Require(BuyWagon() && Wagons.Count == 2 && Wagons[1].localPosition.z == -3f, "A locomotive-only train couples a replacement flatcar at the proper distance.");
		yield return null;
		File.WriteAllText(Path.Combine(folder, "ARTILLERY-WRECK-PASSED.txt"), "Manual gun control, aim, direct impact, splash, shell cost, reload and release passed. Wagon damage, separation, braking, cargo loss, save/reload and replacement passed.");
		static void Require(bool condition, string message)
		{
			if (!condition)
			{
				throw new InvalidOperationException(message);
			}
		}
	}

	internal bool HandleDismantleInput(Camera camera)
	{
		dismantleTarget = null;
		if (camera == null || !RiderOnBoard || Driving || Ending || Won || GameRoot.BaseLost)
		{
			return false;
		}
		int num = Physics.RaycastNonAlloc(camera.transform.position, camera.transform.forward, dismantleHits, 12f, -5, QueryTriggerInteraction.Ignore);
		float num2 = float.PositiveInfinity;
		TrainEquipmentMarker trainEquipmentMarker = null;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = dismantleHits[i];
			if (!(raycastHit.distance >= num2) && !raycastHit.transform.IsChildOf(Player.transform))
			{
				num2 = raycastHit.distance;
				trainEquipmentMarker = raycastHit.transform.GetComponentInParent<TrainEquipmentMarker>();
			}
		}
		if (trainEquipmentMarker != null && !trainEquipmentMarker.Baseline && EquipmentRoots.Contains(trainEquipmentMarker.transform))
		{
			dismantleTarget = trainEquipmentMarker.transform;
		}
		if (!SharedGameInput.DismantleDown)
		{
			return false;
		}
		if (dismantleTarget != null)
		{
			Dismantle(dismantleTarget);
		}
		else if (trainEquipmentMarker != null && trainEquipmentMarker.Baseline)
		{
			Notify("Стартовое оборудование состава нельзя разобрать");
		}
		return true;
	}

	private bool Dismantle(Transform target)
	{
		if (target == null || target != dismantleTarget || !EquipmentRoots.Contains(target))
		{
			return false;
		}
		TrainEquipmentMarker component = target.GetComponent<TrainEquipmentMarker>();
		Transform parent = target.parent;
		Vector3 localPosition = target.localPosition;
		int num = InstalledMountIndex(component);
		if (num < 0)
		{
			return false;
		}
		TrainItem trainItem = DeathTrainCatalogue.Items[component.Item];
		if (component.Item == 80)
		{
			float num2 = (component.LegacyDeck ? WagonLength(parent) : 0.9f);
			Vector3 vector = parent.InverseTransformPoint(Player.transform.position);
			if (Mathf.Abs(vector.x - localPosition.x) < 0.45f && Mathf.Abs(vector.z - localPosition.z) < num2 * 0.5f && vector.y < localPosition.y + 2f)
			{
				Notify("Сойдите с настила, чтобы разобрать его");
				return false;
			}
			foreach (Transform equipmentRoot in EquipmentRoots)
			{
				if (equipmentRoot == null || equipmentRoot == target || equipmentRoot.parent != parent)
				{
					continue;
				}
				TrainEquipmentMarker component2 = equipmentRoot.GetComponent<TrainEquipmentMarker>();
				if (component2.Item != 80 && !DeathTrainCatalogue.IsShield(component2.Item))
				{
					Vector3 localPosition2 = equipmentRoot.localPosition;
					if (Mathf.Abs(localPosition2.x - localPosition.x) < 0.45f && Mathf.Abs(localPosition2.z - localPosition.z) < num2 * 0.5f && localPosition2.y < localPosition.y + 0.3f)
					{
						Notify("Сначала снимите оборудование с настила");
						return false;
					}
				}
			}
		}
		int num3 = ((trainItem.Component != TrainResource.Metal) ? ((trainItem.Family != 5) ? 1 : 5) : 0);
		TrainMount trainMount = Mounts[num];
		RemoveMountedEquipment(component, num);
		if (component.Item == 80)
		{
			RefreshDeckRail(parent, Mathf.Sign(localPosition.x));
			MoveShieldsToExtendedSide(parent, Mathf.Sign(localPosition.x));
		}
		Resources[0] += ((trainMount.paidMetal > 0) ? trainMount.paidMetal : trainItem.MetalCost);
		Resources[2] += ((trainMount.paidMetal > 0) ? trainMount.paidWire : trainItem.WireCost);
		Resources[(int)trainItem.Component] += num3;
		Recalculate();
		ReserveCharge = Mathf.Min(ReserveCharge, MaxReserve);
		TrainHealth = Mathf.Min(TrainHealth, MaxTrainHealth);
		Player.Metal = Resource(TrainResource.Metal);
		Notify("Разобрано: " + trainItem.Name + " · ресурсы возвращены");
		dismantleTarget = null;
		SaveRun();
		return true;
	}

	private int InstalledMountIndex(TrainEquipmentMarker marker)
	{
		if (marker.Baseline)
		{
			return -1;
		}
		int car = MountIndex(marker.transform.parent);
		Vector3 pose = marker.transform.localPosition;
		int num = Mounts.FindIndex((TrainMount mount) => mount != null && mount.item == marker.Item && mount.car == car && mount.position == pose);
		if (num < 0 || num + 5 >= Installed.Count || Installed[num + 5] != marker.Item)
		{
			return -1;
		}
		return num;
	}

	private void RemoveMountedEquipment(TrainEquipmentMarker marker, int index)
	{
		if (ManningCannon && manualCannon.transform.IsChildOf(marker.transform))
		{
			ReleaseManualCannon();
		}
		Installed.RemoveAt(index + 5);
		Mounts.RemoveAt(index);
		EquipmentRoots.Remove(marker.transform);
		powerOutages.Remove(marker);
		marker.gameObject.SetActive(value: false);
		UnityEngine.Object.Destroy(marker.gameObject);
	}

	internal IEnumerator VerifyDismantleAndBlast(string folder)
	{
		int[] array = (int[])Resources.Clone();
		Transform selectedCar = Wagons[3];
		Require(Install(40, selectedCar, new Vector3(-1.39f, 4.06f, 1.4f)), "The fixture generator installs.");
		Transform transform = EquipmentRoots[EquipmentRoots.Count - 1];
		Camera camera = new GameObject("Dismantling test view").AddComponent<Camera>();
		camera.enabled = false;
		camera.transform.position = transform.position + Vector3.up * 4f;
		camera.transform.LookAt(transform.position);
		RiderOnBoard = true;
		Physics.SyncTransforms();
		SharedGameInput.ReviewDismantleFrame = Time.frameCount;
		Require(HandleDismantleInput(camera) && !transform.gameObject.activeSelf && Mounts.Count == 0, "Delete removes the selected generator from the live train and the save model.");
		for (int i = 0; i < array.Length; i++)
		{
			Require(Resources[i] == array[i], "Dismantling returns exactly the spent resources.");
		}
		Require(HandleDismantleInput(camera) && Resource(TrainResource.Metal) == array[0], "Dismantling the same part cannot give a second refund.");
		SaveRun();
		Require(LoadRun() && Mounts.Count == 0 && Resource(TrainResource.Generator) == array[6], "Removed construction and the refund persist across reload.");
		UnityEngine.Object.Destroy(camera.gameObject);
		PositionForValidation(630f);
		CaptureTrainEvidenceView(new Vector3(25f, 11f, -4f), new Vector3(6f, 2f, -16f));
		yield return null;
		SpawnRaiderVehicle(0, 0);
		TrainRaiderVehicle trainRaiderVehicle = raiderVehicles[0];
		trainRaiderVehicle.transform.position = Consist.position + new Vector3(10f, 0.18f, -17f);
		trainRaiderVehicle.TakeDamage(1000f);
		TrainVehicleBlast blast = GetComponentInChildren<TrainVehicleBlast>();
		Require(blast != null && !trainRaiderVehicle.gameObject.activeSelf, "Destroying a real raid car creates one blast.");
		Require(blast.GetComponentsInChildren<ParticleSystem>().Length == 5 && blast.GetComponent<Light>() != null, "The blast has distinct fire, sparks, dust, smoke, chassis fragments and a light.");
		yield return new WaitForSeconds(0.27f);
		yield return new WaitForEndOfFrame();
		ScreenCapture.CaptureScreenshot(Path.Combine(folder, "raider-vehicle-fireball.png"));
		yield return new WaitForSeconds(1f);
		yield return new WaitForEndOfFrame();
		ScreenCapture.CaptureScreenshot(Path.Combine(folder, "raider-vehicle-smoke.png"));
		yield return new WaitForSeconds(4.8f);
		Require(blast == null, "The destruction effect cleans itself up.");
		Zombie zombie = Zombie.Create(Consist.position + new Vector3(11f, 0.15f, 24f));
		Zombie zombie2 = Zombie.Create(Consist.position + new Vector3(14f, 0.15f, 24f));
		bool climbingTrain = true;
		zombie2.ClimbingTrain = true;
		zombie.ClimbingTrain = climbingTrain;
		Part(base.transform, "Sunlight test roof", zombie2.transform.position + Vector3.up * 2.8f, new Vector3(2f, 0.18f, 3f), steel);
		Physics.SyncTransforms();
		Elapsed = 520.0;
		TickDaylightDamage(6f);
		Require(!zombie.Defeated && !zombie2.Defeated, "Darkness does not damage zombies.");
		Elapsed = 730.0;
		int score = Player.Score;
		TickDaylightDamage(6f);
		Require(zombie.Defeated && !zombie2.Defeated && Player.Score == score, "Dawn kills exposed zombies and leaves sheltered zombies alive without scoring a player kill.");
		File.WriteAllText(Path.Combine(folder, "DISMANTLE-BLAST-PASSED.txt"), "Aimed Delete, exact resources, duplicate protection, save/reload, vehicle destruction FX and cleanup, sunlight and shelter passed.");
		static void Require(bool condition, string message)
		{
			if (!condition)
			{
				throw new InvalidOperationException(message);
			}
		}
	}

	private void TickDaylightDamage(float dt)
	{
		float solarExposure = SolarExposure;
		if (IsNight || solarExposure <= 0f)
		{
			sunlightTick = 0f;
			return;
		}
		sunlightTick += dt;
		if (sunlightTick < 0.75f)
		{
			return;
		}
		float amount = sunlightTick * 58f * solarExposure;
		sunlightTick = 0f;
		sunlightEnemies.Clear();
		sunlightEnemies.AddRange(Zombie.All);
		foreach (Zombie sunlightEnemy in sunlightEnemies)
		{
			if (!(sunlightEnemy == null) && !sunlightEnemy.Defeated && sunlightEnemy.transform.IsChildOf(base.transform) && !(sunlightEnemy.GetComponent<TrainSandSnake>() != null) && !Physics.Raycast(sunlightEnemy.transform.position + Vector3.up * 1.1f, Vector3.up, 24f, -1048581, QueryTriggerInteraction.Ignore))
			{
				sunlightEnemy.TakeDamage(amount, "Солнце");
			}
		}
		sunlightEnemies.Clear();
	}

	private void ReturnToCab()
	{
		Vector3[] cabReturnSpots = CabReturnSpots;
		foreach (Vector3 localPosition in cabReturnSpots)
		{
			if (Player.TryEnterTrainCab(Wagons[0], localPosition))
			{
				if (ConstructionPending)
				{
					CancelConstruction();
				}
				Physics.SyncTransforms();
				RiderOnBoard = true;
				Notify("Вы вернулись в кабину · E — взять пульт");
				return;
			}
		}
		Notify("В кабине пока нет свободного места");
	}

	internal IEnumerator VerifyCabReturn(string folder)
	{
		Require(SharedGameInput.ReviewEnabled, "Input test flag is required.");
		CharacterController control = Player.GetComponent<CharacterController>();
		Transform rear = Wagons[Wagons.Count - 1];
		MovePlayer(rear.TransformPoint(new Vector3(6f, 0.9f, -2f)));
		Require(!CanReturnToCab, "Being near the rear wagon does not trigger a cab return.");
		DamageTrain(35f);
		int metal = Resource(TrainResource.Metal);
		SharedGameInput.ReviewTrainHelpFrame = Time.frameCount + 1;
		yield return null;
		yield return null;
		Require(TrainHealth == MaxTrainHealth && Resource(TrainResource.Metal) == metal - 20, "H repairs the train when the player is close.");
		MovePlayer(rear.TransformPoint(new Vector3(44f, 1f, 0f)));
		Require(CanReturnToCab, "A player over thirty meters from the train gets the cab return prompt.");
		float health = Player.Health;
		metal = Resource(TrainResource.Metal);
		SetTractionNotch(3);
		Speed = 12f;
		SharedGameInput.ReviewTrainHelpFrame = Time.frameCount + 1;
		yield return null;
		yield return null;
		Vector3 vector = Wagons[0].InverseTransformPoint(Player.transform.position);
		Require(Mathf.Abs(vector.x) < 1f && vector.z > -6.2f && vector.z < -4.4f && RiderOnBoard && Player.HasTrainSupport(Consist, previousSupport: true), "H puts the player on the moving locomotive's cabin floor.");
		Require(!CanReturnToCab && Speed > 0f && TractionNotch == 3 && Resource(TrainResource.Metal) == metal && Player.Health == health, "Returning hides the prompt and preserves driving, cargo and health.");
		File.WriteAllText(Path.Combine(folder, "TRAIN-CAB-RETURN-PASSED.txt"), "Near-rear check, repair on H, moving cab return, train support and unchanged resources passed.");
		void MovePlayer(Vector3 position)
		{
			control.enabled = false;
			Player.transform.position = position;
			control.enabled = true;
			RiderOnBoard = false;
			Physics.SyncTransforms();
		}
		static void Require(bool condition, string message)
		{
			if (!condition)
			{
				throw new InvalidOperationException(message);
			}
		}
	}

	internal IEnumerator VerifyEscalatedTrainPrice()
	{
		Elapsed = 2880.1;
		TrainItem item = DeathTrainCatalogue.Items[40];
		int num = Resource(TrainResource.Metal);
		int num2 = Resource(TrainResource.Wire);
		Transform selectedCar = Wagons[3];
		Vector3 value = new Vector3(-1.39f, 4.06f, 1.4f);
		if (!Install(40, selectedCar, value) || Resource(TrainResource.Metal) != num - MetalPrice(item) || Resource(TrainResource.Wire) != num2 - WirePrice(item))
		{
			throw new InvalidOperationException("Train day-five build must deduct the scaled price.");
		}
		if (!LoadRun() || Mounts.Count != 1 || Mounts[0].paidMetal != MetalPrice(item))
		{
			throw new InvalidOperationException("Paid train price did not survive reload.");
		}
		Elapsed = 5760.1;
		dismantleTarget = EquipmentRoots[EquipmentRoots.Count - 1];
		if (!Dismantle(dismantleTarget) || Resource(TrainResource.Metal) != num || Resource(TrainResource.Wire) != num2)
		{
			throw new InvalidOperationException("Dismantling must refund the original price at a later wave.");
		}
		yield return null;
	}

	internal void AlertIncomingRocket()
	{
		rocketAlertUntil = Time.time + 3f;
		nextTrainAlertRefresh = 0f;
	}

	private void AlertLostWagons(int count)
	{
		wagonsLostInAlert = ((Time.time < wagonLossAlertUntil) ? wagonsLostInAlert : 0) + count;
		wagonLossAlertUntil = Time.time + 8f;
		nextTrainAlertRefresh = 0f;
	}

	private void AddTrainAlert(string key, string title, string action, AlertLevel level = AlertLevel.Warning)
	{
		trainAlerts.Add(new TrainAlert(key, title, action, level, trainAlerts.Count));
	}

	private void RefreshTrainAlerts(float now)
	{
		if (!(now < nextTrainAlertRefresh))
		{
			nextTrainAlertRefresh = now + 0.25f;
			trainAlerts.Clear();
			if (now < rocketAlertUntil)
			{
				AddTrainAlert("rocket", "РАКЕТА ЛЕТИТ В СОСТАВ", "Укройтесь. После попадания проверьте генераторы и панели.", AlertLevel.Danger);
			}
			if (SandstormActive)
			{
				AddTrainAlert("sandstorm", $"ПЕСЧАНАЯ БУРЯ · {Math.Ceiling(sandstormEnd - Elapsed)} С", "Видимость ограничена. Снизьте скорость и после бури проверьте оборудование.", AlertLevel.Danger);
			}
			if (AboardThreats > 0)
			{
				AddTrainAlert("boarding", "АБОРДАЖ", "Зомби уже на вагонах. Отбейте атаку и проверьте сцепки.", AlertLevel.Danger);
			}
			if (serpents.Exists((TrainSandSnake s) => s != null && s.Enemy != null && !s.Enemy.Defeated && s.IsAttached))
			{
				AddTrainAlert("attached-snake", "ЗМЕЙ НА ВАГОНЕ", "Сбейте змея с борта, затем проверьте прочность вагона.", AlertLevel.Danger);
			}
			if (now < wagonLossAlertUntil)
			{
				AddTrainAlert("detached", $"ОТЦЕПИЛОСЬ ВАГОНОВ: {wagonsLostInAlert}", "Перейдите на уцелевшую часть состава. Вдали от поезда нажмите H.", AlertLevel.Danger);
			}
			CollectRouteAlerts();
			if (SupplyFlightActive && Player != null)
			{
				int num = Mathf.CeilToInt(Vector3.Distance(supplyLanding, Player.transform.position));
				string text = ((supplyLanding.x > 0f) ? "справа от пути" : "слева от пути");
				AddTrainAlert("airdrop", SupplyOnGround ? $"ЯЩИК СОПРОТИВЛЕНИЯ · {num} М" : "КУКУРУЗНИК С ПРИПАСАМИ", SupplyOnGround ? ("Ящик " + text + ". Подойдите и нажмите E.") : ("Сброс " + text + ". Следите за оранжевым парашютом."));
			}
			CollectConditionAlerts();
			CollectSupplyAlerts();
			CollectThreatAlerts();
			trainAlerts.Sort((TrainAlert a, TrainAlert b) => (a.Level != b.Level) ? b.Level.CompareTo(a.Level) : a.Order.CompareTo(b.Order));
			UpdateAlertPresentation(now);
		}
	}

	private void UpdateAlertPresentation(float now)
	{
		retiredAlertCards.Clear();
		foreach (KeyValuePair<string, (AlertLevel, float)> visibleAlertCard in visibleAlertCards)
		{
			bool flag = false;
			for (int i = 0; i < AlertCardCount; i++)
			{
				flag |= trainAlerts[i].Key == visibleAlertCard.Key;
			}
			if (!flag)
			{
				retiredAlertCards.Add(visibleAlertCard.Key);
			}
		}
		foreach (string retiredAlertCard in retiredAlertCards)
		{
			visibleAlertCards.Remove(retiredAlertCard);
		}
		for (int j = 0; j < AlertCardCount; j++)
		{
			TrainAlert trainAlert = trainAlerts[j];
			if (!visibleAlertCards.TryGetValue(trainAlert.Key, out (AlertLevel, float) value) || value.Item1 != trainAlert.Level)
			{
				visibleAlertCards[trainAlert.Key] = (trainAlert.Level, now);
			}
		}
	}

	private float AlertProgress(TrainAlert alert)
	{
		float time = Time.time;
		switch (alert.Key)
		{
		case "rocket":
			return (rocketAlertUntil - time) / 3f;
		case "detached":
			return (wagonLossAlertUntil - time) / 8f;
		case "sandstorm":
			return (float)((sandstormEnd - Elapsed) / 40.0);
		case "airdrop":
			if (SupplyOnGround)
			{
				return (float)((187.0 - SupplyFlightAge) / 170.0);
			}
			break;
		}
		return -1f;
	}

	private void CollectRouteAlerts()
	{
		float z = Consist.position.z;
		int station;
		if (!bridgeBypass && z >= 17875f && z <= 18236f)
		{
			string text = (AtBridgeSwitch ? "J — перевести стрелку на объезд." : ((bridgeDiscovered && z > 18120f) ? "После остановки нажмите X. Вернитесь к стрелке и нажмите J." : (bridgeDiscovered ? "Снизьте скорость. У стрелки нажмите J." : "Снизьте тягу клавишей S. У обрыва поезд остановится, затем вернитесь к стрелке.")));
			if (!Driving)
			{
				text = "В кабине нажмите E. " + text;
			}
			AddTrainAlert("bridge", "РАЗРУШЕННЫЙ МОСТ", text, (!(z >= 18055f)) ? AlertLevel.Warning : AlertLevel.Danger);
		}
		else if (!bridgeBypass && ReverseTravel && z > 18319f && z < 18484f)
		{
			AddTrainAlert("bridge", "ПОЗАДИ РАЗРУШЕННЫЙ МОСТ", "S — остановитесь и после остановки смените направление клавишей X.", AlertLevel.Danger);
		}
		else if (Driving && ApproachingSwitch(out station) && station >= 0)
		{
			AddTrainAlert("junction", "ВПЕРЕДИ СТРЕЛКА", "J — сменить путь. Сейчас выбран " + (bypassStations.Contains(station) ? "объезд." : "главный путь."), AlertLevel.Info);
		}
		if (CanReturnToCab)
		{
			AddTrainAlert("off-train", "СОСТАВ ДАЛЕКО", "H — вернуться в кабину локомотива.", (!(Speed > 1f)) ? AlertLevel.Warning : AlertLevel.Danger);
		}
		if (AtResistanceGate)
		{
			AddTrainAlert("bastion", "БАСТИОН СОПРОТИВЛЕНИЯ", "Состав прибыл к бастиону. Поезд входит в депо.", AlertLevel.Info);
		}
		else if (!ReverseTravel && (Driving || Speed > 0.5f))
		{
			int num = FirstStationAhead(z);
			int num2 = Mathf.CeilToInt(StationZ(num) - z);
			if (num2 <= 200 && StationZ(num) < 84945f)
			{
				string arg = (IsSupplyHub(num) ? "Супердеревня" : stationNames[num % 5, StationVariant(num)]);
				AddTrainAlert("station", $"{arg} · {num2} м", Driving ? "S — снизить тягу. Остановитесь у платформы для сбора припасов." : "Вернитесь к пульту и остановитесь у платформы для сбора припасов.", AlertLevel.Info);
			}
		}
	}

	private void CollectConditionAlerts()
	{
		if (Player != null && Player.Health > 0f && Player.Health <= Player.MaxHealth * 0.5f)
		{
			string action = ((Resource(TrainResource.Medicine) <= 0) ? "Укройтесь и найдите ящик с аптечками." : (CanReturnToCab ? "H — вернуться в кабину. Нажмите H снова, чтобы использовать аптечку." : "Укройтесь и нажмите H, чтобы использовать аптечку."));
			AddTrainAlert("health", $"ЗДОРОВЬЕ {Player.Health:0}", action, (!(Player.Health <= Player.MaxHealth * 0.25f)) ? AlertLevel.Warning : AlertLevel.Danger);
		}
		int num = Resource(TrainResource.Metal);
		if (TrainHealth < MaxTrainHealth * 0.5f)
		{
			AddTrainAlert("hull", "ПОВРЕЖДЁН ЛОКОМОТИВ", (num >= 20) ? "H — ремонт за 20 металла. Отойдите от повреждённых вагонов, чтобы чинить локомотив." : "Соберите хотя бы 20 металла для ремонта локомотива клавишей H.", (!(TrainHealth <= MaxTrainHealth * 0.25f)) ? AlertLevel.Warning : AlertLevel.Danger);
		}
		int num2 = 0;
		float num3 = 144f;
		for (int i = 1; i < Wagons.Count; i++)
		{
			float num4 = WagonIntegrity(Wagons[i]);
			if (num4 < num3)
			{
				num2 = i;
				num3 = num4;
			}
		}
		if (num2 > 0)
		{
			AddTrainAlert("wagon", (num3 <= 80f) ? $"ВАГОН {num2} НА ГРАНИ ОТЦЕПКИ" : $"ПОВРЕЖДЁН ВАГОН {num2}", (num >= 20) ? $"Подойдите к вагону {num2} и нажмите H. Ремонт стоит 20 металла." : "Нужно 20 металла. Если вагон отцепляется, уйдите на переднюю часть состава.", (!(num3 <= 80f)) ? AlertLevel.Warning : AlertLevel.Danger);
		}
		float num5 = (ReserveDrive ? EngineCharge : ReserveCharge);
		float num6 = (ReserveDrive ? MaxReserve : 1000f);
		if (DriveCharge <= 0.01f || tractionStarved)
		{
			AddTrainAlert("traction", (num5 <= 0.01f) ? "ОБЕ АКБ РАЗРЯЖЕНЫ" : "ТЯГА ПРОПАЛА", (num5 > 0.01f) ? "R — переключить питание тяги на другую АКБ." : ((fuelGeneration > 0f || stationGeneration > 0f || solarGeneration + windGeneration > 0f) ? "Дождитесь заряда. Проверьте обе АКБ на панели поезда." : "Заправьте генератор через I или зарядитесь на солнечном посту днём."), AlertLevel.Danger);
		}
		else if (DriveCharge < num6 * 0.2f)
		{
			AddTrainAlert("traction", "МАЛО ЗАРЯДА АКТИВНОЙ АКБ", (num5 > DriveCharge) ? "Снизьте тягу. R — переключить питание на более заряженную батарею." : "Снизьте тягу. Заправьте генератор или зарядитесь на солнечном посту.");
		}
	}

	private void CollectSupplyAlerts()
	{
		int num = Resource(TrainResource.Fuel);
		if (generatorRate > 0f && num <= 8)
		{
			AddTrainAlert("fuel", (num == 0) ? "ГЕНЕРАТОР БЕЗ ТОПЛИВА" : "ТОПЛИВО ЗАКАНЧИВАЕТСЯ", (Resource(TrainResource.FuelCan) > 0) ? "I — ресурсы поезда. Выберите «Залить канистру»." : "Остановитесь у топливной цистерны и нажмите E.");
		}
		if (Elapsed < 7200.0 && (Resource(TrainResource.Water) < 2 || Resource(TrainResource.Food) < 2))
		{
			AddTrainAlert("rations", "НЕ ХВАТАЕТ ЕДЫ ИЛИ ВОДЫ", "Соберите по 2 единицы к утру. Иначе состав получит урон.");
		}
		if (ManningCannon && Resource(TrainResource.Ammo460) <= 2)
		{
			AddTrainAlert("artillery-ammo", "МАЛО СНАРЯДОВ 460 ММ", "E — выйти из прицела. Ищите боеприпасы на станциях.");
		}
		else if (!Driving && Resource(TrainResource.Ammo762) < 30)
		{
			AddTrainAlert("rifle-ammo", "МАЛО ПАТРОНОВ 7,62 ММ", (Resource(TrainResource.Dynamite) > 0) ? "Колёсиком выберите динамит или пополните патроны у ящиков." : "Пополните патроны у маркированных ящиков на станции.");
		}
		TrainStation trainStation = DockedSolarStation();
		if (trainStation != null && SolarExposure <= 0f && trainStation.Panels.Count > 0)
		{
			AddTrainAlert("solar", "СОЛНЕЧНЫЙ ПОСТ СПИТ", "Дождитесь утра или запустите топливный генератор.", AlertLevel.Info);
		}
	}

	private void CollectThreatAlerts()
	{
		if (Elapsed < 7200.0)
		{
			double num = 480.0 - Elapsed % 720.0;
			if (IsNight)
			{
				AddTrainAlert("night", $"НОЧНАЯ ВОЛНА {Day}", "Держитесь состава и следите за обоими бортами.", AlertLevel.Info);
			}
			else if (num <= 60.0)
			{
				AddTrainAlert("dusk", $"ДО НОЧИ {Mathf.CeilToInt((float)num)} С", "Возвращайтесь на поезд. Проверьте фары, заряд и боеприпасы.");
			}
		}
		if (raiderVehicles.Exists((TrainRaiderVehicle c) => c != null && c.HasRaider && (c.transform.position - Consist.position).sqrMagnitude < 16900f))
		{
			AddTrainAlert("raiders", "МАШИНЫ ПРЕСЛЕДУЮТ ПОЕЗД", "Проверьте борта и хвост. Не подпускайте машины к вагонам.");
		}
		if (serpents.Exists((TrainSandSnake s) => s != null && s.Enemy != null && !s.Enemy.Defeated && !s.IsAttached))
		{
			AddTrainAlert("snake", "ПУСТЫННЫЙ ЗМЕЙ В ХВОСТЕ", "Проверьте задние вагоны, пока змей не закрепился на борту.");
		}
		if (rocketeers.Exists((TrainRocketeer r) => r != null && r.Enemy != null && !r.Enemy.Defeated && (r.transform.position - Consist.position).sqrMagnitude < 8100f))
		{
			AddTrainAlert("rocketeer", "РАКЕТЧИК У СОСТАВА", "Найдите ракетчика до выстрела. Он целится в панели и генераторы.");
		}
		if (RiderOnBoard || !(Player != null))
		{
			return;
		}
		foreach (TrainStation station in stations)
		{
			if (station.Guards.Exists((Zombie g) => g != null && !g.Defeated && (g.transform.position - Player.transform.position).sqrMagnitude < 1156f))
			{
				AddTrainAlert("guards", "ПРИПАСЫ ПОД ОХРАНОЙ", "Устраните ближайших зомби перед сбором ящиков.");
				break;
			}
		}
	}

	private void DrawTrainAlerts()
	{
		if (!ShowTrainAlerts || trainAlerts.Count == 0 || Event.current.type != EventType.Repaint)
		{
			return;
		}
		float num = ((UI.W >= 680f) ? 352 : 24);
		float num2 = Mathf.Min(510f, UI.W - num - 24f);
		float num3 = Mathf.Max(num, (UI.W - num2) * 0.5f);
		float num4 = ((num == 352f) ? 118 : 520);
		Color color = GUI.color;
		for (int i = 0; i < AlertCardCount; i++)
		{
			TrainAlert alert = trainAlerts[i];
			Color color2 = ((alert.Level == AlertLevel.Danger) ? new Color(1f, 0.46f, 0.37f) : ((alert.Level == AlertLevel.Warning) ? EngineerUI.Amber : new Color(0.48f, 0.83f, 0.77f)));
			string label = ((alert.Level == AlertLevel.Danger) ? "ОПАСНОСТЬ" : ((alert.Level == AlertLevel.Warning) ? "ВНИМАНИЕ" : "ПО МАРШРУТУ"));
			float t = (visibleAlertCards.TryGetValue(alert.Key, out (AlertLevel, float) value) ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - value.Item2) / 0.24f)) : 1f);
			t = Mathf.Lerp((alert.Level == AlertLevel.Danger) ? 0.64f : 0.28f, 1f, t);
			float width = num2 - 78f - 14f;
			float num5 = global::AchievementArt.TextHeight(alert.Title, 21, bold: true, width);
			float num6 = global::AchievementArt.TextHeight(alert.Action, 15, bold: false, width);
			Rect r = new Rect(num3, num4 - 10f * (1f - t), num2, Mathf.Max(88f, 48f + num5 + num6));
			GUI.color = new Color(color.r, color.g, color.b, color.a * t);
			global::AchievementArt.Tile(r, "train-alert", unlocked: true, color2);
			global::AchievementArt.AlertBadge(new Rect(num3 + 15f, r.y + 16f, 50f, 50f), color2, alert.Level != AlertLevel.Info);
			global::AchievementArt.Label(new Rect(num3 + 78f, r.y + 8f, width, 20f), label, 13, color2, bold: true);
			global::AchievementArt.Label(new Rect(num3 + 78f, r.y + 27f, width, num5), alert.Title, 21, Color.white, bold: true);
			global::AchievementArt.Label(new Rect(num3 + 78f, r.y + 31f + num5, width, num6), alert.Action, 15, new Color(0.88f, 0.91f, 0.89f));
			float num7 = AlertProgress(alert);
			if (num7 >= 0f)
			{
				global::AchievementArt.Progress(new Rect(num3 + 2f, r.yMax - 3f, num2 - 4f, 2f), num7, color2);
			}
			num4 += r.height + 8f;
		}
		GUI.color = color;
	}

	internal IEnumerator VerifyTrainAlerts(string folder)
	{
		List<string> checks = new List<string>();
		Refresh();
		Check(ShowTrainAlerts && !Has("traction", AlertLevel.Warning) && !Has("health", AlertLevel.Warning), "Healthy start shows no false health or battery messages.");
		float engineCharge = EngineCharge;
		float reserveCharge = ReserveCharge;
		EngineCharge = 130f;
		Refresh();
		Check(Has("traction", AlertLevel.Warning), "Low active battery warns before stopping.");
		EngineCharge = 0f;
		Refresh();
		Check(Has("traction", AlertLevel.Danger, "R"), "Dead active battery points to the charged reserve.");
		Check(SwitchPower() && ReserveDrive, "Normal power control selects the reserve.");
		Refresh();
		Check(!trainAlerts.Exists((TrainAlert a) => a.Key == "traction"), "Restored traction dismisses the alert.");
		ReserveCharge = 0f;
		Refresh();
		Check(Has("traction", AlertLevel.Danger) && trainAlerts.Exists((TrainAlert a) => a.Title == "ОБЕ АКБ РАЗРЯЖЕНЫ"), "With both batteries empty the message no longer asks to swap.");
		EngineCharge = engineCharge;
		ReserveCharge = reserveCharge;
		SwitchPower();
		Player.Health = Player.MaxHealth * 0.2f;
		DamageTrain(MaxTrainHealth * 0.8f);
		Transform rear = Wagons[Wagons.Count - 1];
		DamageWagon(rear, 255f);
		Resources[10] = 1;
		Resources[8] = 0;
		Resources[12] = 8;
		Refresh();
		Check(Has("health", AlertLevel.Danger, "H") && Has("hull", AlertLevel.Danger, "20") && Has("wagon", AlertLevel.Danger, "H"), "Critical player, hull and wagon conditions provide valid repair actions.");
		Check(Has("rations", AlertLevel.Warning) && Has("fuel", AlertLevel.Warning, "I") && Has("rifle-ammo", AlertLevel.Warning), "Low rations, empty generator and rifle ammunition are tracked independently.");
		Check(trainAlerts.FindIndex((TrainAlert a) => a.Level == AlertLevel.Warning) >= 3 && new HashSet<string>(trainAlerts.ConvertAll((TrainAlert a) => a.Key)).Count == trainAlerts.Count, "Critical cards precede supply warnings and never duplicate the same condition.");
		Check(AlertCardCount == 3 && visibleAlertCards.Count == 3 && trainAlerts.GetRange(0, 3).TrueForAll((TrainAlert a) => a.Level == AlertLevel.Danger && visibleAlertCards.ContainsKey(a.Key)) && !visibleAlertCards.ContainsKey("rations"), "Only the top three alerts take a toast slot.");
		float firstReveal = visibleAlertCards[trainAlerts[0].Key].since;
		yield return new WaitForSecondsRealtime(0.27f);
		Refresh();
		Check(visibleAlertCards[trainAlerts[0].Key].since == firstReveal, "Regular refreshes do not restart the toast animation.");
		ScreenCapture.CaptureScreenshot(Path.Combine(folder, "train-alerts-critical.png"));
		yield return new WaitForSecondsRealtime(0.3f);
		Check(File.Exists(Path.Combine(folder, "train-alerts-critical.png")), "Critical cards captured from the game.");
		ToggleInventory(resources: true);
		Check(!ShowTrainAlerts, "The inventory hides the warning overlay.");
		CloseInventory();
		Player.Health = Player.MaxHealth;
		TrainHealth = MaxTrainHealth;
		Resources[10] = 24;
		Resources[8] = 80;
		Resources[12] = 600;
		PositionForValidation(17930f);
		Refresh();
		Check(Has("bridge", AlertLevel.Warning, "S"), "The broken bridge warns before the cliff.");
		PositionForValidation(18235.8f);
		SafeBridgeTravel(18237f);
		Refresh();
		Check(Has("bridge", AlertLevel.Danger, "X"), "At the blocked bridge the warning explains reversing.");
		PositionForValidation(18100f);
		Refresh();
		Check(Has("bridge", AlertLevel.Danger, "J"), "The reverse journey exposes the actual switch action.");
		Check(ToggleRouteSwitch(), "The real route switch can select the bypass.");
		Refresh();
		Check(!trainAlerts.Exists((TrainAlert a) => a.Key == "bridge"), "Selecting bypass dismisses the bridge warning.");
		PositionForValidation(84945f);
		Refresh();
		Check(Has("bastion", AlertLevel.Info), "The bastion announces the remaining objectives.");
		PositionForValidation(0f);
		Elapsed = 450.0;
		Refresh();
		Check(Has("dusk", AlertLevel.Warning, "боеприпасы"), "Dusk warns with a preparation checklist.");
		AdvanceClock(31.0);
		SpawnRaiderVehicle(0, 0);
		Refresh();
		Check(Has("night", AlertLevel.Info) && Has("snake", AlertLevel.Warning) && Has("raiders", AlertLevel.Warning), "Live night spawns register the wave, snake and pursuing vehicles.");
		Vector3 vector = Consist.position + new Vector3(14f, 3f, 0f);
		Vector3 vector2 = Wagons[1].position + Vector3.up * 2f;
		TrainEnemyRocket.Launch(this, vector, (vector2 - vector).normalized, 0, Wagons[1], vector2);
		Refresh();
		Check(trainAlerts[0].Key == "rocket" && Has("rocket", AlertLevel.Danger, "Укройтесь"), "The real projectile launch preempts routine status.");
		TrainAlert rocketCard = trainAlerts[0];
		float startProgress = AlertProgress(rocketCard);
		yield return new WaitForSecondsRealtime(0.33f);
		Check(trainAlerts[0].Key == "rocket" && visibleAlertCards.ContainsKey("rocket") && AlertProgress(rocketCard) < startProgress - 0.04f, "The priority card uses live progress for the expiring rocket alert.");
		ScreenCapture.CaptureScreenshot(Path.Combine(folder, "train-alerts-rocket.png"));
		yield return new WaitForSecondsRealtime(0.3f);
		Check(File.Exists(Path.Combine(folder, "train-alerts-rocket.png")), "Incoming rocket alert captured from the game.");
		DamageWagon(rear, 320f);
		Refresh();
		Check(!Wagons.Contains(rear) && Has("detached", AlertLevel.Danger, "H"), "Actual tail detachment warns with a return action.");
		nextTrainAlertRefresh = 0f;
		RefreshTrainAlerts(Time.time + 8.1f);
		Check(!trainAlerts.Exists((TrainAlert a) => a.Key == "rocket" || a.Key == "detached") && !visibleAlertCards.ContainsKey("rocket") && !visibleAlertCards.ContainsKey("detached") && visibleAlertCards.Count == AlertCardCount, "Expired cards leave their places to queued alerts.");
		File.WriteAllLines(Path.Combine(folder, "TRAIN-ALERTS-PASSED.txt"), checks);
		void Check(bool pass, string description)
		{
			if (!pass)
			{
				throw new InvalidOperationException(description);
			}
			checks.Add(description);
		}
		bool Has(string key, AlertLevel level, string action = null)
		{
			return trainAlerts.Exists((TrainAlert a) => a.Key == key && a.Level == level && (action == null || a.Action.Contains(action)));
		}
		void Refresh()
		{
			nextTrainAlertRefresh = 0f;
			RefreshTrainAlerts(Time.time);
		}
	}

	internal IEnumerator VerifyLocomotives(string folder)
	{
		Require(CurrentSpeedLimit == 89f && Mathf.Approximately(MaxTrainHealth, 1000f), "standard locomotive stats");
		SaveRun();
		string path = Path.Combine(folder, "legacy-without-locomotive-fields.json");
		File.WriteAllText(path, Regex.Replace(File.ReadAllText(SavePath), ",\\s*\"(?:locomotive|unlockedLocomotives)\"\\s*:\\s*\\d+", ""));
		Require(LoadRun(path) && locomotive == 0 && LocomotivePrice(1) == 860, "legacy run loads with standard locomotive");
		Require(Player.TryEnterTrainCab(Wagons[0], new Vector3(0f, 3.29f, -5.25f)), "player physically boards locomotive");
		yield return null;
		Require(RiderOnBoard, "coupling service detects boarded player");
		int num = Resource(TrainResource.Metal);
		Require(!ChangeLocomotive(1) && Resource(TrainResource.Metal) == num, "insufficient funds do not charge");
		AddTrainMetal(1500);
		Speed = 3f;
		Require(!ChangeLocomotive(1) && locomotive == 0, "cannot replace while rolling");
		Speed = 0f;
		SharedGameInput.ReviewConstructionHeld = true;
		yield return null;
		Require(panelOpen && qCatalogue, "Q opens the construction catalogue");
		yield return Click("Состав · вагоны и локомотивы");
		Require(consistView, "catalogue includes consist shop");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "consist-shop.png"));
		int before = Resource(TrainResource.Metal);
		yield return Click("Купить вагон · 600 металла");
		Require(Wagons.Count == 5 && gangways.Count == 4 && Resource(TrainResource.Metal) == before - 600, "shop purchases a real coupled flatcar once");
		AddTrainMetal(1500);
		DamageTrain(200f);
		float condition = TrainHealth / MaxTrainHealth;
		before = Resource(TrainResource.Metal);
		yield return Click("Купить за 860 металла");
		Require(locomotive == 1 && MaxTrainHealth == 1540f && CurrentSpeedLimit == 64f && locomotiveTrim.childCount == 8, "armored locomotive visibly changes and has stronger hull with lower top speed");
		Require(Resource(TrainResource.Metal) == before - 860 && Mathf.Approximately(TrainHealth / MaxTrainHealth, condition), "armored swap charges once and cannot repair hull");
		float trainHealth = TrainHealth;
		DamageTrain(100f);
		Require(Mathf.Abs(trainHealth - TrainHealth - 82f) < 0.01f, "armor reduces real incoming damage");
		AddTrainMetal(1500);
		yield return Click("Купить за 680 металла");
		Require(locomotive == 2 && MaxTrainHealth == 740f && CurrentSpeedLimit == 112f && locomotiveTrim.childCount == 4, "express visibly changes, has lower protection and higher top speed");
		float trainHealth2 = TrainHealth;
		DamageTrain(100f);
		Require(Mathf.Abs(trainHealth2 - TrainHealth - 110f) < 0.01f, "express takes more real incoming damage");
		SetTractionNotch(4);
		EngineCharge = 1000f;
		for (int i = 0; i < 30; i++)
		{
			MoveTraction(0.6f);
		}
		Require(Mathf.Abs(Speed * 3.6f - 112f) < 0.1f, "express physically reaches its configured forward speed");
		SetTractionNotch(0);
		Speed = 0f;
		SharedGameInput.ReviewConstructionHeld = false;
		yield return null;
		SaveRun();
		Require(LoadRun() && Wagons.Count == 5 && locomotive == 2 && LocomotivePrice(1) == 0 && LocomotivePrice(2) == 0, "save restores owned engines, installed engine, and flatcar");
		RiderOnBoard = true;
		before = Resource(TrainResource.Metal);
		Require(ChangeLocomotive(1) && Resource(TrainResource.Metal) == before, "previously bought armored engine switches for free");
		File.WriteAllText(Path.Combine(folder, "LOCOMOTIVES-PASSED.txt"), "Q shop opened and clicked in Unity IMGUI. Real flatcar, both locomotives, damage, speed, persistent ownership, and legacy saves passed.");
		static IEnumerator Click(string label)
		{
			EngineerUIReview.QueueGesture(label);
			float limit = Time.realtimeSinceStartup + 3f;
			while (EngineerUIReview.GesturePhase < 1 && Time.realtimeSinceStartup < limit)
			{
				yield return null;
			}
			Require(EngineerUIReview.GesturePhase == 1, "visible control: " + label);
			EngineerUIReview.GestureRelease = true;
			while (EngineerUIReview.GesturePhase < 2 && Time.realtimeSinceStartup < limit)
			{
				yield return null;
			}
			EngineerUIReview.GestureTarget = null;
			Require(EngineerUIReview.GesturePhase == 2 && EngineerUI.LastActivated == label, "activated: " + label);
			yield return null;
		}
		static void Require(bool ok, string message)
		{
			if (!ok)
			{
				throw new InvalidOperationException(message);
			}
			Debug.Log("CONSIST PASS: " + message);
		}
	}

	private string ConsistServiceBlock()
	{
		if (Ending || Won || GameRoot.BaseLost)
		{
			return "Состав недоступен";
		}
		if (Speed >= 0.1f || !RiderOnBoard)
		{
			return "Остановите поезд и поднимитесь на состав";
		}
		return "";
	}

	private int LocomotivePrice(int index)
	{
		if ((unlockedLocomotives & (1 << index)) == 0)
		{
			return Locomotives[index].Price;
		}
		return 0;
	}

	private bool ChangeLocomotive(int index)
	{
		if (index < 0 || index >= Locomotives.Length || index == locomotive)
		{
			return false;
		}
		string text = ConsistServiceBlock();
		if (text.Length != 0)
		{
			Notify(text);
			return false;
		}
		int num = LocomotivePrice(index);
		if (Resource(TrainResource.Metal) < num)
		{
			Notify($"Нужно {num} металла");
			return false;
		}
		AddTrainMetal(-num);
		unlockedLocomotives |= 1 << index;
		float num2 = Mathf.Clamp01(TrainHealth / MaxTrainHealth);
		locomotive = index;
		Recalculate();
		TrainHealth = MaxTrainHealth * num2;
		RefreshLocomotiveAppearance();
		Notify("Локомотив заменён: " + Engine.Name);
		SaveRun();
		return true;
	}

	private void RefreshLocomotiveAppearance()
	{
		if (locomotiveTrim != null)
		{
			locomotiveTrim.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(locomotiveTrim.gameObject);
			locomotiveTrim = null;
		}
		if (locomotive == 0)
		{
			return;
		}
		locomotiveTrim = new GameObject(Engine.Name).transform;
		locomotiveTrim.SetParent(Wagons[0], worldPositionStays: false);
		for (int i = -1; i <= 1; i += 2)
		{
			if (locomotive == 1)
			{
				for (int j = 0; j < 4; j++)
				{
					Armored(locomotiveTrim, "Reinforced locomotive plate", new Vector3((float)i * 1.73f, 2.88f, -0.85f + (float)j * 1.89f), new Vector3(0.28f, 1.48f, 1.76f), new Color(0.23f, 0.28f, 0.23f), Quaternion.Euler(0f, 0f, i * 11));
				}
			}
			else
			{
				Part(color: new Color(0.2f, 0.48f, 0.54f), parent: locomotiveTrim, name: "Express stripe", position: new Vector3((float)i * 1.79f, 3.37f, 1.6f), size: new Vector3(0.06f, 0.25f, 7.6f), type: PrimitiveType.Cube, collision: false);
				Part(locomotiveTrim, "Express cooling intake", new Vector3((float)i * 0.82f, 3.98f, 2.1f), new Vector3(0.69f, 0.24f, 3.3f), steel, PrimitiveType.Cube, collision: false);
			}
		}
		EngineerMaterials.Apply(locomotiveTrim.gameObject);
		if (TrainCanyon.DetailedRollingStock)
		{
			ApplyRailwayFinish(locomotiveTrim.gameObject);
		}
	}

	private void DrawConsistShop(float x, float y, float w, float h, GUIStyle text)
	{
		string text2 = ConsistServiceBlock();
		float cardHeight = Mathf.Min(98f, (h - 168f) / (float)(Locomotives.Length + 1));
		float cardWidth = w - 40f;
		float left = x + 20f;
		float num = y + 111f;
		float actionWidth = Mathf.Min(260f, cardWidth * 0.47f);
		GUIStyle style = new GUIStyle(text)
		{
			fontStyle = FontStyle.Bold
		};
		GUIStyle style2 = new GUIStyle(text)
		{
			fontSize = 14,
			wordWrap = true
		};
		EngineerUI.Panel(new Rect(left, num, cardWidth, cardHeight - 8f));
		GUI.Label(new Rect(left + 12f, num + 4f, cardWidth - actionWidth - 25f, 27f), "Дополнительные вагоны", style);
		GUI.Label(new Rect(left + 12f, num + 33f, cardWidth - actionWidth - 25f, 26f), $"Куплено {PurchasedWagons} из {4}", style2);
		bool flag = GUI.enabled;
		GUI.enabled = flag && text2.Length == 0 && PurchasedWagons < 4 && Resource(TrainResource.Metal) >= 600;
		if (EngineerUI.Button(Action(num), $"Купить вагон · {600} металла"))
		{
			BuyWagon();
		}
		GUI.enabled = flag;
		for (int i = 0; i < Locomotives.Length; i++)
		{
			Locomotive locomotive = Locomotives[i];
			float num2 = num + (float)(i + 1) * cardHeight;
			EngineerUI.Panel(new Rect(left, num2, cardWidth, cardHeight - 8f));
			GUI.Label(new Rect(left + 12f, num2 + 4f, cardWidth - actionWidth - 25f, 26f), locomotive.Name + ((this.locomotive == i) ? " · установлен" : ""), style);
			string arg = ((locomotive.Armor > 0f) ? " · −18% входящего урона" : ((locomotive.Armor < 0f) ? " · +10% входящего урона" : ""));
			GUI.Label(new Rect(left + 12f, num2 + 31f, cardWidth - actionWidth - 25f, cardHeight - 40f), $"{locomotive.Speed + WaveSpeedBonus} км/ч · {locomotive.Hull} прочности{arg}", style2);
			int num3 = LocomotivePrice(i);
			GUI.enabled = flag && text2.Length == 0 && this.locomotive != i && Resource(TrainResource.Metal) >= num3;
			if (EngineerUI.Button(Action(num2), (this.locomotive == i) ? "Установлен" : ((num3 == 0) ? ("Установить: " + locomotive.Name) : $"Купить за {num3} металла")))
			{
				ChangeLocomotive(i);
			}
			GUI.enabled = flag;
		}
		string text3 = ((text2.Length != 0) ? text2 : $"В наличии: {Resource(TrainResource.Metal)} металла · купленные модели можно менять бесплатно");
		GUI.Label(new Rect(x + 23f, y + h - 53f, w - 46f, 21f), text3, style2);
		Rect Action(float row)
		{
			return new Rect(left + cardWidth - actionWidth - 12f, row + (cardHeight - 43f) * 0.5f, actionWidth, 35f);
		}
	}

	private int SandstormNumber(int minimum, int maximum)
	{
		sandstormSeed = sandstormSeed * 1664525 + 1013904223;
		return minimum + (int)((uint)sandstormSeed % (uint)(maximum - minimum + 1));
	}

	private void TickSandstorm()
	{
		if (sandstormEnd > 0.0 && Elapsed >= sandstormEnd)
		{
			sandstormEnd = 0.0;
			sandstormDamageApplied = false;
			nextTrainAlertRefresh = 0f;
			Notify("Песчаная буря прошла");
			SaveRun();
		}
		if (Elapsed >= 7200.0)
		{
			return;
		}
		if (nextSandstorm <= 0.0)
		{
			sandstormSeed = Guid.NewGuid().GetHashCode();
			nextSandstorm = Elapsed + (double)SandstormNumber(375, 640);
		}
		if (sandstormEnd <= 0.0 && Elapsed >= nextSandstorm)
		{
			sandstormEnd = Elapsed + 40.0;
			nextSandstorm = sandstormEnd + (double)SandstormNumber(480, 900);
			nextTrainAlertRefresh = 0f;
			SaveRun();
		}
		if (SandstormActive && !sandstormDamageApplied && Elapsed >= sandstormEnd - 20.0)
		{
			sandstormDamageApplied = true;
			int num = BreakSandstormEquipment();
			if (num > 0)
			{
				Notify($"Буря вывела из строя оборудование: {num}");
			}
			SaveRun();
		}
	}

	private int BreakSandstormEquipment()
	{
		List<TrainEquipmentMarker> list = new List<TrainEquipmentMarker>();
		foreach (Transform equipmentRoot in EquipmentRoots)
		{
			TrainEquipmentMarker trainEquipmentMarker = ((equipmentRoot == null) ? null : equipmentRoot.GetComponent<TrainEquipmentMarker>());
			if (trainEquipmentMarker != null && equipmentRoot.gameObject.activeInHierarchy && trainEquipmentMarker.Item != 80)
			{
				list.Add(trainEquipmentMarker);
			}
		}
		int num = 0;
		while (list.Count > 0 && num < 3)
		{
			int index = SandstormNumber(0, list.Count - 1);
			TrainEquipmentMarker trainEquipmentMarker2 = list[index];
			list.RemoveAt(index);
			if (trainEquipmentMarker2.Baseline)
			{
				int num2 = Array.IndexOf(starterEquipment, trainEquipmentMarker2.transform);
				if (num2 < 0)
				{
					continue;
				}
				brokenStarterMask |= 1 << num2;
				powerOutages.Remove(trainEquipmentMarker2);
				trainEquipmentMarker2.gameObject.SetActive(value: false);
				EquipmentRoots.Remove(trainEquipmentMarker2.transform);
			}
			else
			{
				int num3 = InstalledMountIndex(trainEquipmentMarker2);
				if (num3 < 0)
				{
					continue;
				}
				RemoveMountedEquipment(trainEquipmentMarker2, num3);
			}
			num++;
		}
		if (num > 0)
		{
			Recalculate();
			ReserveCharge = Mathf.Min(ReserveCharge, MaxReserve);
			TrainHealth = Mathf.Min(TrainHealth, MaxTrainHealth);
		}
		return num;
	}

	private void LoadSandstorm(DeathTrainSave data)
	{
		sandstormSeed = data.sandstormSeed;
		nextSandstorm = data.nextSandstorm;
		sandstormEnd = data.sandstormEnd;
		sandstormDamageApplied = data.sandstormDamageApplied;
		brokenStarterMask = data.brokenStarterMask;
		for (int i = 0; i < starterEquipment.Length; i++)
		{
			Transform transform = starterEquipment[i];
			if (!(transform == null) && transform.IsChildOf(Consist))
			{
				bool flag = StarterEquipmentCoupled(i);
				transform.gameObject.SetActive(flag);
				if (flag && !EquipmentRoots.Contains(transform))
				{
					EquipmentRoots.Add(transform);
				}
				if (!flag)
				{
					EquipmentRoots.Remove(transform);
				}
			}
		}
		nextTrainAlertRefresh = 0f;
	}

	private void RenderSandstorm(Camera camera)
	{
		if (!SandstormActive || camera == null)
		{
			if (sandstormParticles != null && sandstormParticles.isPlaying)
			{
				sandstormParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			}
			return;
		}
		if (sandstormParticles == null)
		{
			Shader shader = Shader.Find("Sprites/Default");
			if (shader == null)
			{
				return;
			}
			GameObject gameObject = new GameObject("Wind-driven sand");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			sandstormParticles = gameObject.AddComponent<ParticleSystem>();
			sandstormParticles.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = sandstormParticles.main;
			main.playOnAwake = false;
			main.loop = true;
			main.maxParticles = 500;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.startColor = new Color(0.7f, 0.44f, 0.24f, 0.37f);
			main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(11f, 23f);
			main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.31f);
			ParticleSystem.ShapeModule shape = sandstormParticles.shape;
			shape.shapeType = ParticleSystemShapeType.Box;
			shape.scale = new Vector3(3f, 17f, 40f);
			ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
			sandstormMaterial = new Material(shader)
			{
				mainTexture = trackDustTexture
			};
			component.sharedMaterial = sandstormMaterial;
			component.renderMode = ParticleSystemRenderMode.Stretch;
			component.lengthScale = 3.9f;
			component.velocityScale = 0.08f;
			component.shadowCastingMode = ShadowCastingMode.Off;
		}
		sandstormParticles.transform.SetPositionAndRotation(camera.transform.position + new Vector3(-18f, 1f, 1f), Quaternion.Euler(0f, 84f, 0f));
		ParticleSystem.EmissionModule emission = sandstormParticles.emission;
		emission.rateOverTime = 155f * EngineerGraphics.Effects + 45f;
		if (!sandstormParticles.isPlaying)
		{
			sandstormParticles.Play();
		}
	}

	internal IEnumerator VerifySandstorm(string folder)
	{
		TickSandstorm();
		double num = nextSandstorm;
		Require(num > Elapsed && num - Elapsed <= 640.0, "first event scheduled in the random window");
		SaveRun();
		Require(LoadRun() && nextSandstorm == num && !SandstormActive, "save preserves the first schedule");
		Elapsed = num;
		TickSandstorm();
		double started = Elapsed;
		double end = sandstormEnd;
		double following = nextSandstorm;
		Require(SandstormActive && end - started == 40.0, "event lasts exactly 40 simulation seconds");
		yield return GameRoot.Instance.PauseForSandstormTest();
		Require(Math.Abs(Elapsed - started) < 0.1 && sandstormEnd == end, "pause does not run down a storm");
		Require(LoadRun() && sandstormEnd == end && nextSandstorm == following && !sandstormDamageApplied, "resume mid-storm keeps its end and later schedule");
		int count = EquipmentRoots.Count;
		Elapsed = started + 20.0;
		TickSandstorm();
		Require(sandstormDamageApplied && EquipmentRoots.Count == count - 3 && brokenStarterMask != 0, "storm breaks three real mounted items");
		Require(solarRate <= 0.55f && generatorRate <= 3f && solarRate + generatorRate < 3.55f, "destroyed power equipment stops contributing to generation");
		int num2 = brokenStarterMask;
		Require(LoadRun() && EquipmentRoots.Count == count - 3 && brokenStarterMask == num2, "broken starter equipment stays disabled after loading");
		TickSandstorm();
		Require(EquipmentRoots.Count == count - 3, "reloading does not apply storm damage twice");
		yield return null;
		Require(sandstormParticles != null && sandstormParticles.isPlaying && RenderSettings.fogDensity > 0.008f, "live storm produces wind particles and denser fog");
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "train-sandstorm.png"));
		Elapsed = end - 0.001;
		TickSandstorm();
		Require(SandstormActive, "storm remains active immediately before the 40-second boundary");
		Elapsed = end;
		TickSandstorm();
		Require(!SandstormActive && nextSandstorm == following, "storm stops exactly at the boundary");
		yield return null;
		Require(!sandstormParticles.isPlaying && RenderSettings.fogDensity < 0.005f, "fog and particles return to normal");
		File.WriteAllText(Path.Combine(folder, "STORM-PASSED.txt"), "Random schedule, precise simulation duration, pause, save, mounted equipment damage, generation and weather cleanup verified.");
		static void Require(bool ok, string message)
		{
			if (!ok)
			{
				throw new InvalidOperationException(message);
			}
			Debug.Log("SANDSTORM PASS: " + message);
		}
	}

	private void PlanSupplyFlight()
	{
		System.Random random = new System.Random(Guid.NewGuid().GetHashCode());
		nextSupplyFlight = Elapsed + (double)random.Next(190, 391);
	}

	private void UpdateSupplyFlight()
	{
		if (!SupplyFlightActive && nextSupplyFlight == 0.0)
		{
			PlanSupplyFlight();
		}
		if (!SupplyFlightActive && Elapsed >= nextSupplyFlight && !SandstormActive && Player != null && Player.Health > 0f)
		{
			Vector3 position = Player.transform.position;
			if (Mathf.Abs(position.x) <= 120f && Mathf.Abs(position.z - Consist.position.z) < 250f && position.z > 18030f && position.z < 18547f)
			{
				nextSupplyFlight = Elapsed + 30.0;
			}
			else if (Mathf.Abs(position.x) <= 120f && Mathf.Abs(position.z - Consist.position.z) < 250f)
			{
				BeginSupplyFlight(position);
			}
		}
		if (!SupplyFlightActive)
		{
			return;
		}
		FieldRailSupply.SyncPickup(this, ref supplyLanding);
		double supplyFlightAge = SupplyFlightAge;
		if (supplyFlightAge >= 187.0)
		{
			EndSupplyFlight();
			return;
		}
		if (supplyFlightAge < 19.0)
		{
			if (supplyPlane == null)
			{
				BuildSupplyPlane();
			}
			float num = (float)supplyFlightAge;
			FieldRailSupply.Fly(this, supplyPlane, supplyLanding, supplyFlightSide, num);
			supplyPropeller.localRotation = Quaternion.Euler(0f, 0f, num * 1260f);
		}
		else if (supplyPlane != null)
		{
			UnityEngine.Object.Destroy(supplyPlane.gameObject);
			supplyPlane = null;
		}
		if (!(supplyFlightAge < 7.0))
		{
			if (supplyCrate == null)
			{
				BuildSupplyCrate();
			}
			float num2 = Mathf.InverseLerp(7f, 17f, (float)supplyFlightAge);
			float num3 = (1f - num2) * Mathf.Sin(num2 * 7f);
			supplyCrate.position = supplyLanding + new Vector3(num3 * 0.35f, (1f - num2) * 26f, 0f * (1f - num2));
			supplyCrate.rotation = Quaternion.Euler(0f, supplyFlightSide * 23, num3 * 11f);
			supplyCanopy.gameObject.SetActive(!SupplyOnGround);
		}
	}

	private void BeginSupplyFlight(Vector3 spot)
	{
		System.Random random = new System.Random(Guid.NewGuid().GetHashCode());
		supplyFlightSide = ((random.Next(0, 2) != 0) ? 1 : (-1));
		if (!FieldRailSupply.TryDeckPickup(this, ref supplyLanding))
		{
			float z = Mathf.Clamp(spot.z + 14f, 3f, 84939f);
			if (!Physics.Raycast(new Vector3(CenterOfTrackAt(z), 6f, z), Vector3.down, out var hitInfo, 9f, -5, QueryTriggerInteraction.Ignore) || hitInfo.normal.y < 0.75f || Mathf.Abs(hitInfo.point.y) > 0.8f)
			{
				nextSupplyFlight = Elapsed + 30.0;
				supplyFlightSide = 0;
				return;
			}
			supplyLanding = hitInfo.point + Vector3.up * 0.48f;
		}
		supplyFlightStart = Elapsed;
		nextTrainAlertRefresh = 0f;
		Notify("Кукурузник сопротивления заходит на сброс");
		SaveRun();
	}

	private void BuildSupplyPlane()
	{
		Color color = new Color(0.88f, 0.55f, 0.12f);
		Color color2 = new Color(0.94f, 0.78f, 0.41f);
		Color color3 = new Color(0.15f, 0.2f, 0.23f);
		supplyPlane = new GameObject("Resistance supply biplane").transform;
		supplyPlane.SetParent(base.transform, worldPositionStays: false);
		Part(supplyPlane, "Rounded fabric fuselage", Vector3.zero, new Vector3(1.15f, 1.16f, 6.6f), color, PrimitiveType.Sphere, collision: false);
		Part(supplyPlane, "Engine cowling", new Vector3(0f, 0f, 2.15f), new Vector3(1.3f, 1.15f, 1.62f), color3, PrimitiveType.Sphere, collision: false);
		Part(supplyPlane, "Glazed cockpit", new Vector3(0f, 0.55f, 0.39f), new Vector3(0.64f, 0.57f, 1.42f), new Color(0.28f, 0.48f, 0.56f), PrimitiveType.Sphere, collision: false);
		Part(supplyPlane, "Upper wing", new Vector3(0f, 1.1f, 0.22f), new Vector3(10.5f, 0.16f, 1.82f), color2, PrimitiveType.Sphere, collision: false);
		Part(supplyPlane, "Lower wing", new Vector3(0f, -0.49f, 0.05f), new Vector3(8.6f, 0.14f, 1.54f), color, PrimitiveType.Sphere, collision: false);
		Part(supplyPlane, "Tailplane", new Vector3(0f, 0.03f, -2.6f), new Vector3(3.1f, 0.13f, 0.95f), color2, PrimitiveType.Sphere, collision: false);
		Part(supplyPlane, "Rudder", new Vector3(0f, 0.47f, -2.62f), new Vector3(0.12f, 1.28f, 0.82f), color, PrimitiveType.Sphere, collision: false, Quaternion.Euler(-19f, 0f, 0f));
		for (int i = -1; i <= 1; i += 2)
		{
			float x = (float)i * 3.37f;
			Part(supplyPlane, "Wing brace", new Vector3(x, 0.3f, 0.21f), new Vector3(0.082f, 1.66f, 0.09f), color3, PrimitiveType.Cube, collision: false, Quaternion.Euler(11f, 0f, i * 7));
			Part(supplyPlane, "Cross bracing", new Vector3(x, 0.3f, -0.17f), new Vector3(0.047f, 1.76f, 0.048f), color3, PrimitiveType.Cube, collision: false, Quaternion.Euler(-25f, 0f, i * 7));
			Part(supplyPlane, "Landing strut", new Vector3((float)i * 0.56f, -0.66f, 1.06f), new Vector3(0.075f, 0.57f, 0.075f), color3, PrimitiveType.Cube, collision: false, Quaternion.Euler(0f, 0f, i * 25));
			Part(supplyPlane, "Undercarriage wheel", new Vector3((float)i * 0.71f, -0.96f, 1.06f), new Vector3(0.58f, 0.14f, 0.58f), black, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(0f, 0f, 90f));
			Part(supplyPlane, "Painted rescue stripe", new Vector3((float)i * 4f, 1.153f, 0.29f), new Vector3(0.44f, 0.028f, 1.18f), color, PrimitiveType.Sphere, collision: false);
		}
		supplyPropeller = new GameObject("Spinning propeller").transform;
		supplyPropeller.SetParent(supplyPlane, worldPositionStays: false);
		supplyPropeller.localPosition = new Vector3(0f, 0f, 3.07f);
		Part(supplyPropeller, "Propeller blade", Vector3.zero, new Vector3(0.11f, 2.75f, 0.09f), color3, PrimitiveType.Sphere, collision: false);
		Part(supplyPropeller, "Propeller hub", Vector3.zero, new Vector3(0.36f, 0.36f, 0.38f), steel, PrimitiveType.Sphere, collision: false);
		if (supplyEngineClip == null)
		{
			supplyEngineClip = BuildSupplyEngineAudio();
		}
		AudioSource audioSource = supplyPlane.gameObject.AddComponent<AudioSource>();
		audioSource.clip = supplyEngineClip;
		audioSource.spatialBlend = 1f;
		audioSource.minDistance = 17f;
		audioSource.maxDistance = 140f;
		audioSource.loop = true;
		audioSource.volume = 0.34f;
		audioSource.Play();
	}

	private static AudioClip BuildSupplyEngineAudio()
	{
		float[] array = new float[12000];
		for (int i = 0; i < array.Length; i++)
		{
			float num = MathF.PI * 2f * (float)i / 12000f;
			array[i] = (0.38f * Mathf.Sin(num * 48f) + 0.19f * Mathf.Sin(num * 96f) + 0.12f * Mathf.Sin(num * 144f)) * (0.7f + 0.23f * Mathf.Sin(num * 24f));
		}
		AudioClip audioClip = AudioClip.Create("Biplane radial engine", array.Length, 1, 12000, stream: false);
		audioClip.SetData(array, 0);
		return audioClip;
	}

	private void BuildSupplyCrate()
	{
		supplyCrate = new GameObject("Resistance supply drop").transform;
		supplyCrate.SetParent(base.transform, worldPositionStays: false);
		Part(supplyCrate, "Supply chest", Vector3.zero, new Vector3(1.22f, 0.88f, 1.12f), new Color(0.34f, 0.44f, 0.24f), PrimitiveType.Cube, collision: false);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(supplyCrate, "Chest restraint", new Vector3((float)i * 0.39f, 0.02f, 0f), new Vector3(0.115f, 0.92f, 1.16f), black, PrimitiveType.Cube, collision: false);
			Part(supplyCrate, "High visibility reflector", new Vector3(0f, -0.06f, (float)i * 0.563f), new Vector3(0.55f, 0.2f, 0.018f), new Color(1f, 0.52f, 0.11f), PrimitiveType.Cube, collision: false);
		}
		supplyCanopy = new GameObject("Supply parachute").transform;
		supplyCanopy.SetParent(supplyCrate, worldPositionStays: false);
		Part(supplyCanopy, "Orange parachute", new Vector3(0f, 2.8f, 0f), new Vector3(4.3f, 1.24f, 4.3f), new Color(1f, 0.49f, 0.14f), PrimitiveType.Sphere, collision: false);
		for (int j = -1; j <= 1; j += 2)
		{
			for (int k = -1; k <= 1; k += 2)
			{
				Part(supplyCanopy, "Suspension line", new Vector3((float)j * 0.78f, 1.42f, (float)k * 0.78f), new Vector3(0.025f, 2.31f, 0.025f), black, PrimitiveType.Cube, collision: false, Quaternion.FromToRotation(Vector3.up, new Vector3((float)j * 0.61f, 2.31f, (float)k * 0.61f)));
			}
		}
	}

	private bool TryCollectAirdrop()
	{
		if (!SupplyOnGround || Player == null || Player.Health <= 0f || (supplyLanding - Player.transform.position).sqrMagnitude > 14.44f)
		{
			return false;
		}
		int num = AddTrainMetal(GenerationScale(160));
		Resources[2] += GenerationScale(12);
		Resources[12] += GenerationScale(72);
		Resources[11] += 2;
		Resources[7] += 2;
		EndSupplyFlight();
		Notify($"Припасы сопротивления: металл +{num}, провода, патроны, аптечки и топливо");
		SaveRun();
		return true;
	}

	private void EndSupplyFlight()
	{
		FieldRailSupply.ClearPickup(this);
		supplyFlightSide = 0;
		supplyFlightStart = 0.0;
		ClearSupplyVisuals();
		nextTrainAlertRefresh = 0f;
		PlanSupplyFlight();
	}

	private void ClearSupplyVisuals()
	{
		if (supplyPlane != null)
		{
			supplyPlane.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(supplyPlane.gameObject);
		}
		if (supplyCrate != null)
		{
			supplyCrate.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(supplyCrate.gameObject);
		}
		supplyPlane = (supplyPropeller = (supplyCrate = (supplyCanopy = null)));
	}

	private void LoadSupplyFlight(DeathTrainSave data)
	{
		ClearSupplyVisuals();
		nextSupplyFlight = data.nextSupplyFlight;
		supplyFlightStart = data.supplyFlightStart;
		supplyFlightSide = data.supplyFlightSide;
		supplyLanding = FieldRailSupply.AlignLanding(this, data.supplyLanding);
		nextTrainAlertRefresh = 0f;
	}

	internal IEnumerator VerifySupplyFlight(string folder)
	{
		AdvanceClock(1.0);
		UpdateSupplyFlight();
		Require(nextSupplyFlight - Elapsed >= 188.0 && nextSupplyFlight - Elapsed <= 391.0, "first schedule randomized within window");
		double num = nextSupplyFlight;
		SaveRun();
		Require(LoadRun() && Math.Abs(nextSupplyFlight - num) < 1E-06 && !SupplyFlightActive, "schedule survives save/load");
		num = nextSupplyFlight;
		Elapsed = num;
		UpdateSupplyFlight();
		Require(SupplyFlightActive && supplyPlane != null && supplyPlane.GetComponentsInChildren<MeshRenderer>().Length >= 15, "original biplane enters and crosses terrain");
		Vector3 spot = supplyLanding;
		Elapsed = supplyFlightStart + 8.0;
		UpdateSupplyFlight();
		Require(supplyCrate != null && !SupplyOnGround && supplyCrate.position.y > spot.y + 12f && supplyCanopy.gameObject.activeSelf, "plane releases physical 3D parachute and crate");
		SaveRun();
		Require(LoadRun() && SupplyFlightActive && supplyLanding == spot, "airborne drop and landing point survive reload");
		UpdateSupplyFlight();
		CaptureTrainEvidenceView(spot + new Vector3(-24f, 22f, -32f) - Consist.position, spot + new Vector3(12f, 20f, -7f) - Consist.position);
		yield return GameRoot.Instance.TravelerShot(Path.Combine(folder, "biplane-supply-drop.png"));
		double elapsed = Elapsed;
		Time.timeScale = 0f;
		yield return new WaitForSecondsRealtime(0.3f);
		Time.timeScale = 1f;
		Require(Math.Abs(elapsed - Elapsed) < 0.09 && !SupplyOnGround, "pause suspends flight and descent");
		Elapsed = supplyFlightStart + 17.0;
		UpdateSupplyFlight();
		Require(SupplyOnGround && supplyCrate.position == spot && !supplyCanopy.gameObject.activeSelf, "crate lands and parachute collapses");
		Require(!TryCollectAirdrop(), "crate cannot be collected at a distance");
		CharacterController component = Player.GetComponent<CharacterController>();
		component.enabled = false;
		Player.transform.position = spot + Vector3.right * 1.2f;
		component.enabled = true;
		int num2 = Resource(TrainResource.Metal);
		int num3 = Resource(TrainResource.Ammo762);
		Require(InteractWorld() && !SupplyFlightActive && Resource(TrainResource.Metal) > num2 && Resource(TrainResource.Ammo762) > num3, "normal E action awards usable train resources");
		Require(LoadRun() && !SupplyFlightActive && !TryCollectAirdrop() && Resource(TrainResource.Ammo762) > num3, "reloaded loot cannot be collected twice");
		File.WriteAllText(Path.Combine(folder, "AIRDROP-PASSED.txt"), "Scheduled biplane, parachute, landing, pause, save/load, recovery and no repeated rewards passed.");
		static void Require(bool ok, string message)
		{
			if (!ok)
			{
				throw new InvalidOperationException("Airdrop: " + message);
			}
			Debug.Log("AIRDROP PASS: " + message);
		}
	}

	private void BuildRailVisuals()
	{
		Shader shader = Shader.Find("Standard");
		if (shader == null)
		{
			return;
		}
		railWeb = new Material(shader)
		{
			name = "Oxidized rail web",
			color = new Color(0.25f, 0.185f, 0.14f)
		};
		railHead = new Material(shader)
		{
			name = "Wheel-polished steel",
			color = new Color(0.4f, 0.43f, 0.445f)
		};
		railWeb.SetFloat("_Metallic", 0.28f);
		railWeb.SetFloat("_Glossiness", 0.22f);
		railHead.SetFloat("_Metallic", 0.45f);
		railHead.SetFloat("_Glossiness", 0.47f);
		Vector2[] section = new Vector2[14]
		{
			new Vector2(-0.5f, -0.5f),
			new Vector2(0.5f, -0.5f),
			new Vector2(0.5f, -0.31f),
			new Vector2(0.16f, -0.21f),
			new Vector2(0.16f, 0.19f),
			new Vector2(0.43f, 0.28f),
			new Vector2(0.47f, 0.43f),
			new Vector2(0.36f, 0.5f),
			new Vector2(-0.36f, 0.5f),
			new Vector2(-0.47f, 0.43f),
			new Vector2(-0.43f, 0.28f),
			new Vector2(-0.16f, 0.19f),
			new Vector2(-0.16f, -0.21f),
			new Vector2(-0.5f, -0.31f)
		};
		railwayProfile = ProfileMesh("Rail head, web and foot", section, new float[2] { -0.5f, 0.5f }, 0f, 7);
		Transform[,] array = mainRails;
		foreach (Transform obj in array)
		{
			obj.GetComponent<MeshFilter>().sharedMesh = railwayProfile;
			obj.GetComponent<MeshRenderer>().sharedMaterials = new Material[2] { railWeb, railHead };
		}
		Transform[] array2 = mainSleepers;
		for (int upperBound2 = 0; upperBound2 < array2.Length; upperBound2++)
		{
			array2[upperBound2].GetComponent<MeshRenderer>().enabled = false;
		}
		woodGrain = BuildSleeperGrain();
		sleeperWood = new Material(shader)
		{
			name = "Weathered creosote hardwood",
			color = Color.white,
			mainTexture = woodGrain
		};
		sleeperWood.SetFloat("_Glossiness", 0.12f);
		GameObject obj2 = new GameObject("Batched sleepers and tie plates");
		obj2.transform.SetParent(track, worldPositionStays: false);
		sleeperMesh = new Mesh
		{
			name = "Continuous rail ties and plates"
		};
		sleeperMesh.MarkDynamic();
		obj2.AddComponent<MeshFilter>().sharedMesh = sleeperMesh;
		MeshRenderer meshRenderer = obj2.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterials = new Material[2] { sleeperWood, railWeb };
	}

	private static Texture2D BuildSleeperGrain()
	{
		Texture2D texture2D = new Texture2D(128, 32, TextureFormat.RGB24, mipChain: true)
		{
			name = "Original split wood fibers",
			anisoLevel = 8,
			filterMode = FilterMode.Trilinear
		};
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = Mathf.PerlinNoise((float)j * 0.052f, (float)i * 0.62f);
				float num2 = Mathf.PerlinNoise((float)j * 0.018f + 48f, (float)i * 0.91f);
				float num3 = 0.19f + num * 0.14f - 0.11f * Mathf.SmoothStep(0f, 1f, (num2 - 0.65f) * 5f);
				array[i * 128 + j] = new Color(num3 * 1.09f, num3 * 0.91f, num3 * 0.72f);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	private void RefreshRailSleepers(float origin)
	{
		if (sleeperMesh == null)
		{
			return;
		}
		bool flag = origin + 300f > 18257f && origin - 300f < 18319f;
		int num = (flag ? Mathf.RoundToInt(origin) : int.MaxValue);
		if (num == previousSleeperGap)
		{
			return;
		}
		previousSleeperGap = num;
		List<int> list = new List<int>(24000);
		List<int> list2 = new List<int>(9600);
		List<Vector3> vertices = new List<Vector3>(24000);
		List<Vector2> list3 = new List<Vector2>(24000);
		for (int i = -400; i < 400; i++)
		{
			float num2 = (float)i * 0.75f;
			if (!flag || !(origin + num2 + 0.15f >= 18257f) || !(origin + num2 - 0.15f <= 18319f))
			{
				float num3 = 1.53f + (float)(i % 5) * 0.013f;
				Vector3 vector = new Vector3(0f - num3, 0.071f, num2 - 0.143f);
				Vector3 vector2 = new Vector3(0f - num3, 0.071f, num2 + 0.143f);
				Vector3 vector3 = new Vector3(num3, 0.071f, num2 + 0.143f);
				Vector3 vector4 = new Vector3(num3, 0.071f, num2 - 0.143f);
				Vector3 vector5 = Vector3.down * 0.15f;
				Face(vector2, vector3, vector4, vector, vertices, list3, list, 1f);
				Face(vector + vector5, vector2 + vector5, vector2, vector, vertices, list3, list, 1f);
				Face(vector2 + vector5, vector3 + vector5, vector3, vector2, vertices, list3, list, 1f);
				Face(vector3 + vector5, vector4 + vector5, vector4, vector3, vertices, list3, list, 1f);
				Face(vector4 + vector5, vector + vector5, vector, vector4, vertices, list3, list, 1f);
				for (int j = -1; j <= 1; j += 2)
				{
					float num4 = (float)j * 1.1f;
					Face(new Vector3(num4 - 0.15f, 0.079f, num2 - 0.113f), new Vector3(num4 - 0.15f, 0.079f, num2 + 0.113f), new Vector3(num4 + 0.15f, 0.079f, num2 + 0.113f), new Vector3(num4 + 0.15f, 0.079f, num2 - 0.113f), vertices, list3, list2, 1f);
				}
			}
		}
		sleeperMesh.Clear();
		sleeperMesh.SetVertices(vertices);
		sleeperMesh.SetUVs(0, list3);
		sleeperMesh.subMeshCount = 2;
		sleeperMesh.SetTriangles(list, 0);
		sleeperMesh.SetTriangles(list2, 1);
		sleeperMesh.RecalculateNormals();
	}

	private void ProfileEngineHousing(GameObject hood)
	{
		Vector2[] section = new Vector2[6]
		{
			new Vector2(-0.5f, -0.5f),
			new Vector2(0.5f, -0.5f),
			new Vector2(0.5f, 0.29f),
			new Vector2(0.395f, 0.5f),
			new Vector2(-0.395f, 0.5f),
			new Vector2(-0.5f, 0.29f)
		};
		engineProfile = ProfileMesh("Chamfered engine enclosure", section, new float[4] { -0.5f, -0.48f, 0.48f, 0.5f }, 0.082f, -1);
		hood.GetComponent<MeshFilter>().sharedMesh = engineProfile;
	}

	private void ApplyRailwayFinish(GameObject model)
	{
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		MeshRenderer[] componentsInChildren = model.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			Material sharedMaterial = meshRenderer.sharedMaterial;
			if (sharedMaterial == null || !sharedMaterial.HasProperty("_GlossMapScale") || !sharedMaterial.name.Contains(" / PBR541 "))
			{
				continue;
			}
			meshRenderer.GetPropertyBlock(materialPropertyBlock);
			materialPropertyBlock.SetFloat("_GlossMapScale", sharedMaterial.name.Contains("aged-brass") ? 0.68f : 0.44f);
			materialPropertyBlock.SetFloat("_BumpScale", 0.4f);
			if (TrainCanyon.DetailedRollingStock && sharedMaterial.name.Contains("oxidized-steel"))
			{
				bool flag = meshRenderer.name == "Walkable steel deck" || meshRenderer.name == "Outside walkway";
				materialPropertyBlock.SetColor("_Color", flag ? new Color(0.57f, 0.53f, 0.48f) : new Color(0.47f, 0.49f, 0.48f));
				materialPropertyBlock.SetFloat("_GlossMapScale", 0.27f);
			}
			if (TrainCanyon.SunlitMaterials)
			{
				bool flag2 = sharedMaterial.name.Contains("oxidized-steel");
				bool flag3 = sharedMaterial.name.Contains("aged-brass");
				materialPropertyBlock.SetFloat("_GlossMapScale", flag3 ? 0.43f : (flag2 ? 0.18f : 0.3f));
				materialPropertyBlock.SetFloat("_BumpScale", flag2 ? 0.63f : 0.52f);
				if (flag2 && sharedMaterial.GetTexture("_MetallicGlossMap") is Texture2D original)
				{
					if (dustySteelMask == null)
					{
						dustySteelMask = BuildDustySteelMask(original);
					}
					materialPropertyBlock.SetTexture("_MetallicGlossMap", dustySteelMask);
				}
			}
			meshRenderer.SetPropertyBlock(materialPropertyBlock);
		}
	}

	private static Texture2D BuildDustySteelMask(Texture2D original)
	{
		Color32[] pixels = original.GetPixels32();
		for (int i = 0; i < pixels.Length; i++)
		{
			Color32 color = pixels[i];
			color.r = (byte)Mathf.RoundToInt((float)(int)color.r * 0.48f);
			pixels[i] = color;
		}
		Texture2D texture2D = new Texture2D(original.width, original.height, TextureFormat.RGBA32, mipChain: true, linear: true);
		texture2D.name = "Dust and oxide on rolling stock";
		texture2D.wrapMode = original.wrapMode;
		texture2D.anisoLevel = original.anisoLevel;
		texture2D.filterMode = FilterMode.Trilinear;
		texture2D.SetPixels32(pixels);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	private void BuildRunningGear(Transform car, float length)
	{
		Color color = new Color(0.24f, 0.19f, 0.145f);
		for (int i = -1; i <= 1; i += 2)
		{
			Part(car, "Folded side sill", new Vector3((float)i * 1.78f, 1.39f, 0f), new Vector3(0.11f, 0.27f, length * 0.93f), color, PrimitiveType.Cube, collision: false);
			Part(car, "Pneumatic brake line", new Vector3((float)i * 1.65f, 1.06f, 0f), new Vector3(0.057f, length * 0.41f, 0.057f), steel, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			Part(car, "Auxiliary air receiver", new Vector3((float)i * 1.22f, 0.86f, 0f), new Vector3(0.48f, 0.81f, 0.48f), steel, PrimitiveType.Cylinder, collision: false, Quaternion.Euler(90f, 0f, 0f));
			for (int j = -1; j <= 1; j += 2)
			{
				float num = (float)j * length * 0.32f;
				Part(car, "Bogie side frame", new Vector3((float)i * 1.4f, 0.83f, num), new Vector3(0.16f, 0.31f, 1.85f), color, PrimitiveType.Cube, collision: false);
				Part(car, "Suspension equalizer", new Vector3((float)i * 1.48f, 1f, num), new Vector3(0.16f, 0.13f, 1.55f), steel, PrimitiveType.Cube, collision: false);
				for (int k = -1; k <= 1; k += 2)
				{
					Part(car, "Coil suspension housing", new Vector3((float)i * 1.48f, 1.09f, num + (float)k * 0.41f), new Vector3(0.24f, 0.15f, 0.24f), black, PrimitiveType.Cylinder, collision: false);
					Part(car, "Axle brake shoe", new Vector3((float)i * 1.16f, 0.81f, num + (float)k * 0.22f), new Vector3(0.19f, 0.25f, 0.15f), steel, PrimitiveType.Cube, collision: false);
				}
			}
		}
	}

	private void InstallWheelProfile(GameObject wheel)
	{
		if (wheelProfile == null)
		{
			Vector2[] array = new Vector2[11]
			{
				new Vector2(0f, -0.93f),
				new Vector2(0.21f, -0.93f),
				new Vector2(0.24f, -0.62f),
				new Vector2(0.42f, -0.55f),
				new Vector2(0.47f, -0.87f),
				new Vector2(0.5f, -0.84f),
				new Vector2(0.5f, 0.6f),
				new Vector2(0.525f, 0.72f),
				new Vector2(0.52f, 0.92f),
				new Vector2(0.38f, 0.88f),
				new Vector2(0f, 0.88f)
			};
			List<Vector3> vertices = new List<Vector3>();
			List<Vector2> list = new List<Vector2>();
			List<int> list2 = new List<int>();
			for (int i = 0; i < array.Length - 1; i++)
			{
				for (int j = 0; j < 32; j++)
				{
					float angle = (float)j * MathF.PI * 2f / 32f;
					float angle2 = (float)(j + 1) * MathF.PI * 2f / 32f;
					Vector2 ring = array[i];
					Vector2 ring2 = array[i + 1];
					Face(WheelPoint(ring, angle2), WheelPoint(ring, angle), WheelPoint(ring2, angle), WheelPoint(ring2, angle2), vertices, list, list2, 1f);
				}
			}
			wheelProfile = new Mesh
			{
				name = "Flanged railway wheel"
			};
			wheelProfile.SetVertices(vertices);
			wheelProfile.SetUVs(0, list);
			wheelProfile.SetTriangles(list2, 0);
			wheelProfile.RecalculateNormals();
			wheelProfile.RecalculateTangents();
		}
		wheel.GetComponent<MeshFilter>().sharedMesh = wheelProfile;
	}

	private static Vector3 WheelPoint(Vector2 ring, float angle)
	{
		return new Vector3(ring.x * Mathf.Cos(angle), ring.y, ring.x * Mathf.Sin(angle));
	}

	private static Mesh ProfileMesh(string name, Vector2[] section, float[] rings, float endInset, int polishedEdge)
	{
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<int> list3 = new List<int>();
		List<int> list4 = new List<int>();
		for (int i = 0; i < rings.Length - 1; i++)
		{
			for (int j = 0; j < section.Length; j++)
			{
				int num = (j + 1) % section.Length;
				float scale = ((i == 0) ? (1f - endInset) : 1f);
				float scale2 = ((i + 1 == rings.Length - 1) ? (1f - endInset) : 1f);
				Face(Point(section[j], rings[i], scale), Point(section[num], rings[i], scale), Point(section[num], rings[i + 1], scale2), Point(section[j], rings[i + 1], scale2), list, list2, (j == polishedEdge) ? list4 : list3, rings[i + 1] - rings[i]);
			}
		}
		if (polishedEdge < 0)
		{
			for (int k = 0; k < 2; k++)
			{
				int count = list.Count;
				foreach (Vector2 vector in section)
				{
					list.Add(Point(vector, (k == 0) ? rings[0] : rings[^1], 1f - endInset));
					list2.Add(vector + Vector2.one * 0.5f);
				}
				for (int m = 1; m < section.Length - 1; m++)
				{
					list3.Add(count);
					list3.Add(count + ((k == 0) ? (m + 1) : m));
					list3.Add(count + ((k == 0) ? m : (m + 1)));
				}
			}
		}
		Mesh mesh = new Mesh
		{
			name = name
		};
		mesh.SetVertices(list);
		mesh.SetUVs(0, list2);
		mesh.subMeshCount = ((polishedEdge < 0) ? 1 : 2);
		mesh.SetTriangles(list3, 0);
		if (polishedEdge >= 0)
		{
			mesh.SetTriangles(list4, 1);
		}
		mesh.RecalculateNormals();
		mesh.RecalculateTangents();
		return mesh;
	}

	private static Vector3 Point(Vector2 p, float z, float scale)
	{
		return new Vector3(p.x * scale, p.y * scale, z);
	}

	private static void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vector3> vertices, List<Vector2> uv, List<int> indices, float height)
	{
		int count = vertices.Count;
		vertices.Add(a);
		vertices.Add(b);
		vertices.Add(c);
		vertices.Add(d);
		uv.Add(Vector2.zero);
		uv.Add(Vector2.right);
		uv.Add(new Vector2(1f, height));
		uv.Add(new Vector2(0f, height));
		indices.Add(count);
		indices.Add(count + 1);
		indices.Add(count + 2);
		indices.Add(count);
		indices.Add(count + 2);
		indices.Add(count + 3);
	}

	private void ReleaseRailVisuals()
	{
		if (railwayProfile != null)
		{
			UnityEngine.Object.Destroy(railwayProfile);
		}
		if (sleeperMesh != null)
		{
			UnityEngine.Object.Destroy(sleeperMesh);
		}
		if (engineProfile != null)
		{
			UnityEngine.Object.Destroy(engineProfile);
		}
		if (wheelProfile != null)
		{
			UnityEngine.Object.Destroy(wheelProfile);
		}
		if (railWeb != null)
		{
			UnityEngine.Object.Destroy(railWeb);
		}
		if (railHead != null)
		{
			UnityEngine.Object.Destroy(railHead);
		}
		if (sleeperWood != null)
		{
			UnityEngine.Object.Destroy(sleeperWood);
		}
		if (woodGrain != null)
		{
			UnityEngine.Object.Destroy(woodGrain);
		}
		if (dustySteelMask != null)
		{
			UnityEngine.Object.Destroy(dustySteelMask);
		}
	}
}
