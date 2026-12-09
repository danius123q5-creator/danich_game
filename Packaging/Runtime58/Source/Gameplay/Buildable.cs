using System.Collections.Generic;
using UnityEngine;

public partial class Buildable : MonoBehaviour
{
	public float PetrolStock;
	public int Type;

	public int BuildCost = 100;

	public int UpgradeCost = 200;

	public int InvestAmount = 50;

	public int Team;

	public int Invested;

	public int MaxLevel = 3;

	public int Level = 1;

	public float Health = 100f;

	public float MaxHealth = 100f;

	public bool Building = true;

	public bool BeingMoved;

	public float BuildTime = 2.5f;

	public float UpgradeCooldown = 1f;

	private int nextAutoUpgWave = -1;

	public int NetId;

	private bool puppet;

	private static int nextNetId = 1;

	public static readonly List<Buildable> All = new List<Buildable>();

	private const float CellSize = 8f;

	private static readonly Dictionary<long, List<Buildable>> Grid = new Dictionary<long, List<Buildable>>();

	private long gridKey;

	private bool inGrid;

	[HideInInspector]
	public bool Hovered;

	private float noMetalUntil;

	protected float buildEnd;

	protected PlayerController owner;

	private bool dead;

	private float upgReady;

	private TextMesh label;

	protected Transform visual;

	public int visualLevel = -1;

	private Vector3 baseScale = Vector3.one;

	private const float OilChargeRate = 40f;

	private float oilChargeFrac;

	public static bool AutoOilFuelSuper = true;

	private static bool _superFuelLoaded;

	private const int AutoUpgradeEveryWaves = 6;

	private static bool powerHintShown;

	private float noPowerUntil;

	private PowerConsumer pcCache;

	private bool pcLooked;

	private float pcNextLook;

	private bool emittedDestructionVoxels;

	private const float SamoRemontPokoy = 12f;

	private const float SamoRemontDolya = 0.006f;

	private const float SamoRemontPotolok = 0.6f;

	private float posledniyUdar = -999f;

	public virtual int FundChunk => 136;

	public bool IsPuppet => puppet;
    internal void RestorePetrolCharge(int charge) { OilPaid=Mathf.Clamp(charge,0,OilRequired); }

	public bool NeedsRepair => Health < MaxHealth;

	public bool CanUpgrade
	{
		get
		{
			if (Level < MaxLevel)
			{
				return !Building;
			}
			return false;
		}
	}

	public virtual bool IsTrap => false;

	public float UpgradeReadyIn => Mathf.Max(0f, upgReady - Time.time);

	public virtual int FundingRequired => 0;

	public int FundingPaid { get; protected set; }

	public virtual int OilRequired => 0;

	public int OilPaid { get; protected set; }

	public int OilRemaining => Mathf.Max(0, OilRequired - OilPaid);

	public bool IsFunding
	{
		get
		{
			if (!Building && (FundingRequired > 0 || OilRequired > 0))
			{
				if (FundingPaid >= FundingRequired)
				{
					return OilPaid < OilRequired;
				}
				return true;
			}
			return false;
		}
	}

	public int FundingRemaining => Mathf.Max(0, FundingRequired - FundingPaid);

	public virtual int ReserveMax => Type==25 || Type==39 || Type==57 || Type==58 ? 100 : 0;

	public int Reserve { get; protected set; }

	public bool UsesReserve => ReserveMax > 0;

	public virtual bool ReserveIsOil => Type==25 || Type==39 || Type==57 || Type==58;

	public virtual bool AutoOilFuel => true;

	private bool NoMetalWarning => Time.time < noMetalUntil;

	private static string PowerKey => Lang.T("\n<size=38>сейчас · простой · бой · максимум</size>", "\n<size=38>now · idle · combat · max</size>");

	public virtual bool RunsOnGrid => false;

	public virtual string ExtraLabel => null;

	private PowerConsumer Pc
	{
		get
		{
			if (pcCache == null && (!pcLooked || Time.time >= pcNextLook))
			{
				pcCache = GetComponent<PowerConsumer>();
				pcLooked = true;
				pcNextLook = Time.time + 1f;
			}
			return pcCache;
		}
	}

	protected bool NoGridPower
	{
		get
		{
			PowerConsumer pc = Pc;
			if (pc != null && pc.Draw > 0 && PowerGrid.Active)
			{
				return !pc.Powered;
			}
			return false;
		}
	}

	protected bool GridPowered
	{
		get
		{
			PowerConsumer pc = Pc;
			if (pc != null && pc.Draw > 0 && PowerGrid.Active)
			{
				return pc.Powered;
			}
			return false;
		}
	}

	private static long KeyOf(float x, float z)
	{
		int num = Mathf.FloorToInt(x / 8f);
		int num2 = Mathf.FloorToInt(z / 8f);
		return ((long)num << 32) ^ (uint)num2;
	}

	private void GridAdd()
	{
		gridKey = KeyOf(base.transform.position.x, base.transform.position.z);
		if (!Grid.TryGetValue(gridKey, out var value))
		{
			value = new List<Buildable>();
			Grid[gridKey] = value;
		}
		value.Add(this);
		inGrid = true;
	}

	private void GridRemove()
	{
		if (inGrid)
		{
			if (Grid.TryGetValue(gridKey, out var value))
			{
				value.Remove(this);
			}
			inGrid = false;
		}
	}

	public void GridRefresh()
	{
		if (inGrid && KeyOf(base.transform.position.x, base.transform.position.z) != gridKey)
		{
			GridRemove();
			GridAdd();
		}
	}

	public static void QueryNear(Vector3 pos, float radius, List<Buildable> outList)
	{
		outList.Clear();
		int num = Mathf.Max(1, Mathf.CeilToInt(radius / 8f));
		int num2 = Mathf.FloorToInt(pos.x / 8f);
		int num3 = Mathf.FloorToInt(pos.z / 8f);
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num; j <= num; j++)
			{
				long key = ((long)(num2 + i) << 32) ^ (uint)(num3 + j);
				if (!Grid.TryGetValue(key, out var value))
				{
					continue;
				}
				for (int k = 0; k < value.Count; k++)
				{
					if (value[k] != null)
					{
						outList.Add(value[k]);
					}
				}
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
		Grid.Clear();
	}

	protected virtual void OnEnable()
	{
		All.Add(this);
		GridAdd();
	}

	protected virtual void OnDisable()
	{
		All.Remove(this);
		GridRemove();
	}

	public static GameObject Create(int type, Vector3 groundPos, Quaternion rot, PlayerController owner)
	{
		if(type==50 || type==51) return null;
		GameObject gameObject = new GameObject("Buildable");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = groundPos + Vector3.up * 0.02f;
		gameObject.transform.rotation = rot;
		AddColliders(gameObject, type);
		Buildable buildable = AddBehaviour(gameObject, type);
		buildable.Type = type;
		if(type==47) buildable.PetrolStock=2;
		buildable.owner = owner;
		buildable.NetId = nextNetId++;
		return FieldCivilMaterials.Finish(FieldConstructionCrane.Decorate(FieldElevatedLogistics.Decorate(gameObject)));
	}

	public static Buildable CreatePuppet(int netId, int type, Vector3 pos, Quaternion rot)
	{
		GameObject gameObject = new GameObject("BuildablePuppet");
		gameObject.SetActive(value: false);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = pos;
		gameObject.transform.rotation = rot;
		AddColliders(gameObject, type);
		Buildable buildable = AddBehaviour(gameObject, type);
		buildable.Type = type;
		if(type==47) buildable.PetrolStock=2;
		buildable.NetId = netId;
		buildable.puppet = true;
		gameObject.SetActive(value: true);
		return buildable;
	}

	private static void AddColliders(GameObject root, int type)
	{
		switch (type)
		{
		case 6:
			break;
		case 3:
		case 4:
			AddBox(new Vector3(0f, 0.85f, 0f), new Vector3(2.2f, 1.7f, 0.45f));
			break;
		case 16:
			AddBox(new Vector3(0f, 0.85f, 0f), new Vector3(4.4f, 1.7f, 0.5f));
			break;
		case 17:
			AddBox(new Vector3(0f, 2.4f, 0f), new Vector3(2.2f, 4.8f, 0.5f));
			break;
		case 5:
			AddBox(new Vector3(0f, 2f, 0f), new Vector3(2.6f, 0.4f, 3.4f));
			break;
		case 7:
			AddBox(new Vector3(0f, 0.12f, 0f), new Vector3(1.2f, 0.24f, 1.2f));
			break;
		case 8:
			AddBox(new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.9f, 0.7f), trig: true);
			break;
		case 20:
			AddBox(new Vector3(0f, 2f, 0f), new Vector3(1.4f, 4f, 1f), trig: true);
			break;
		case 9:
			AddBox(new Vector3(0f, 1.2f, 0f), new Vector3(1.7f, 2.4f, 1.7f));
			break;
		case 10:
			AddBox(new Vector3(0f, 1.2f, 0f), new Vector3(1.4f, 2.4f, 1.4f));
			break;
		case 11:
			AddBox(new Vector3(0f, 0.7f, 0f), new Vector3(2f, 1.4f, 2f));
			break;
		case 15:
			AddBox(new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 1.6f, 1.4f));
			break;
		case 21:
			AddBox(new Vector3(0f, 1f, 0f), new Vector3(1.5f, 2f, 1.5f));
			break;
		case 22:
			AddBox(new Vector3(0f, 0.7f, 0f), new Vector3(1.8f, 1.4f, 1.8f));
			break;
		case 23:
		{
			AddBox(new Vector3(0f, 19.7f, 0f), new Vector3(5.2f, 0.4f, 5.2f));
			GameObject obj2 = new GameObject("ClimbZone");
			obj2.transform.SetParent(root.transform, worldPositionStays: false);
			obj2.transform.localPosition = new Vector3(0f, 10.4f, 2.8999999f);
			BoxCollider boxCollider2 = obj2.AddComponent<BoxCollider>();
			boxCollider2.isTrigger = true;
			boxCollider2.size = new Vector3(1.2f, 20.8f, 1f);
			obj2.AddComponent<ClimbZone>();
			break;
		}
		case 24:
			AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.1f, 1.4f));
			break;
		case 27:
			AddBox(new Vector3(0f, 0.7f, 0f), new Vector3(0.7f, 0.9f, 3f));
			break;
		case OilDispenser.BuildType:
		case 28:
			AddBox(new Vector3(0f, 0.8f, 0f), new Vector3(1.7f, 1.6f, 1.7f));
			break;
		case 29:
			AddBox(new Vector3(0f, 1.6f, 0f), new Vector3(2.6f, 3.6f, 5.4f));
			break;
		case 30:
			AddBox(new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 0.8f, 3f));
			break;
		case 31:
			AddBox(new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 1.6f, 1.8f));
			break;
		case 32:
			AddBox(new Vector3(0f, 2.2f, 0f), new Vector3(2.2f, 4.4f, 2.2f));
			break;
		case 33:
			AddBox(new Vector3(0f, 0.7f, 0f), new Vector3(2f, 1.4f, 2f));
			break;
		case 34:
			AddBox(new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 1.6f, 1.4f));
			break;
		case 35:
			AddBox(new Vector3(0f, 0.9f, 0f), new Vector3(2.2f, 1.8f, 2.2f));
			break;
		case 36:
			AddBox(new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 1.6f, 1.6f));
			break;
		case 37:
			AddBox(new Vector3(0f, 0.3f, 0f), new Vector3(2f, 0.6f, 2f));
			break;
		case 38:
			AddBox(new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.6f, 2.4f));
			break;
		case 39:
			AddBox(new Vector3(0f, 0.9f, 0f), new Vector3(5f, 1.9f, 7.4f));
			break;
		case 26:
		{
			AddBox(new Vector3(0f, 9.7f, 0f), new Vector3(12f, 0.4f, 12f));
			GameObject obj = new GameObject("ClimbZone");
			obj.transform.SetParent(root.transform, worldPositionStays: false);
			obj.transform.localPosition = new Vector3(0f, 5.2f, 6.3f);
			BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
			boxCollider.isTrigger = true;
			boxCollider.size = new Vector3(1.2f, 11.2f, 1f);
			obj.AddComponent<ClimbZone>();
			break;
		}
		case 25:
			AddBox(new Vector3(0f, 2f, 0f), new Vector3(3f, 4.2f, 3f));
			break;
		case 18:
			AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(2f, 1.2f, 4f));
			break;
		case 19:
			AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1.2f, 1.2f));
			break;
		case 40:
			AddBox(new Vector3(0f, 0.9f, 0f), new Vector3(1.5f, 1.8f, 1.4f));
			break;
		case 12:
			AddBox(new Vector3(0f, 2f, 1f), new Vector3(2.6f, 0.4f, 2f));
			AddBox(new Vector3(1f, 2f, 0f), new Vector3(2f, 0.4f, 2.6f));
			break;
		case 13:
			AddBox(new Vector3(0f, 2f, 0f), new Vector3(3.4f, 0.4f, 2.6f));
			AddBox(new Vector3(0f, 2f, 1f), new Vector3(2.6f, 0.4f, 1.4f));
			break;
		case 14:
			AddBox(new Vector3(0f, 2f, 0f), new Vector3(2.6f, 0.4f, 3.4f));
			AddBox(new Vector3(0f, 2f, 0f), new Vector3(3.4f, 0.4f, 2.6f));
			break;
		case 41:
			AddBox(new Vector3(0f, 0.85f, 0f), new Vector3(1.4f, 1.7f, 1.4f));
			break;
		case 42:
			AddBox(new Vector3(0f, 1.4f, 0f), new Vector3(2.6f, 2.8f, 0.5f));
			break;
		case 43:
			AddBox(new Vector3(0f, 0.85f, 0f), new Vector3(4.4f, 1.7f, 0.5f));
			break;
		case 44:
			AddBox(new Vector3(0f, 0.85f, 0f), new Vector3(2.2f, 1.7f, 0.45f));
			break;
		case 45:
			AddBox(new Vector3(0f, 0.9f, 0f), new Vector3(1.9f, 1.8f, 1.9f));
			break;
		case 46:
			AddBox(new Vector3(0f, 1.1f, 0f), new Vector3(1f, 2.2f, 1f));
			break;
		case 59: case 60: AddBox(new Vector3(0,1,0),new Vector3(4,2,4)); break;
		case 61: AddBox(new Vector3(0,.5f,0),new Vector3(.55f,1,3)); break;
		case 62: AddBox(new Vector3(0,.25f,0),new Vector3(2,.5f,2)); break;
		case FieldGameplay.WindTurbineId:
            AddBox(new Vector3(0, .35f, 0), new Vector3(5, .7f, 5));
            AddBox(Vector3.up * (WindTurbine.HubHeight / 2), new Vector3(1.6f, WindTurbine.HubHeight, 1.6f));
            AddBox(Vector3.up * WindTurbine.HubHeight, new Vector3(2.5f, 2.4f, 5));
            break;
        case 47:
			AddBox(new Vector3(0f, 0.75f, 0f), new Vector3(2.5f, 1.5f, 1.8f));
			break;
		case 48:
			AddBox(new Vector3(0f, 1.2f, 0f), new Vector3(0.9f, 2.4f, 0.9f));
			break;
		case 49:
			AddBox(new Vector3(0f, 1.1f, 0f), new Vector3(2.2f, 2.2f, 1.6f));
			break;
		case 50:
			AddBox(new Vector3(0f, 0.1f, 0f), new Vector3(2.4f, 0.2f, 1.8f));
			break;
		case 51:
			AddBox(new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 2.2f));
			break;
		case 52:
			AddBox(new Vector3(0f, 2.1f, 0f), new Vector3(0.4f, 4.2f, 0.4f));
			break;
		case 53:
			AddBox(new Vector3(0f, 0.9f, 0f), new Vector3(1.8f, 1.8f, 1.8f));
			break;
		case 54:
			AddBox(new Vector3(0f, 2.4f, 0f), new Vector3(6.6f, 4.8f, 6.6f));
			break;
		case 55:
			AddBox(new Vector3(0f, 2.8f, 0f), new Vector3(8f, 5.6f, 8f));
			break;
		case 56:
			AddBox(new Vector3(0f, 1.3f, 0f), new Vector3(2.8f, 2.6f, 2.8f));
			break;
		case 57:
			AddBox(new Vector3(0f, 0.9f, 0f), new Vector3(2.2f, 1.8f, 4.6f));
			break;
		default:
			AddBox(new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1.2f, 1f));
			break;
		}
		void AddBox(Vector3 c, Vector3 s, bool trig = false)
		{
			BoxCollider boxCollider3 = root.AddComponent<BoxCollider>();
			boxCollider3.center = c;
			boxCollider3.size = s;
			boxCollider3.isTrigger = trig;
		}
	}

	private static Buildable AddBehaviour(GameObject root, int type)
	{
		return (Buildable)root.AddComponent(BehaviourType(type));
	}

	internal static System.Type BehaviourType(int type)
	{
		switch (type)
		{
		case 58:
			return typeof(ClusterBattery);
		case 0:
			return typeof(Sentry);
		case 1:
			return typeof(Dispenser);
		case 2:
			return typeof(Mine);
		case 3:
			return typeof(Wall);
		case 4:
			return typeof(Door);
		case 5:
			return typeof(Bridge);
		case 6:
			return typeof(Stairs);
		case 20:
			return typeof(Ladder);
		case 12:
		case 13:
		case 14:
			return typeof(Bridge);
		case 8:
			return typeof(BarbedWire);
		case 9:
			return typeof(AirStrike);
		case 10:
			return typeof(TeslaCoil);
		case 11:
			return typeof(Artillery);
		case 15:
			return typeof(AntiAir);
		case 21:
			return typeof(FreezeGun);
		case 22:
			return typeof(OrbitalStation);
		case 23:
			return typeof(WatchTower);
		case 24:
			return typeof(BladeTrap);
		case 26:
			return typeof(BigPlatform);
		case 27:
			return typeof(OilPipe);
		case OilDispenser.BuildType:
                return typeof(OilDispenser);
            case 28:
			return typeof(PetroleumBuilding);
		case 59: case 60: case 61: return typeof(PetroleumBuilding);
		case 62: return typeof(BirdInterceptor);
		case 29:
			return typeof(OilDerrick);
		case 30:
			return typeof(Conveyor);
		case 31:
			return typeof(MetalVat);
		case 32:
			return typeof(MetalDrill);
		case 33:
			return typeof(OilPocket);
		case 34:
			return typeof(Flamethrower);
		case 35:
			return typeof(OilHub);
		case 36:
			return typeof(Sam);
		case 37:
			return typeof(FpvDronePad);
		case 38:
			return typeof(ShahedPad);
		case 39:
			return typeof(VOnePad);
		case 25:
			return typeof(MissileSilo);
		case 18:
			return typeof(Car);
		case 19:
			return typeof(Rpg);
		case 40:
			return typeof(QuadTurret);
		case 41:
			return typeof(PlasmaTurret);
		case 42:
			return typeof(LatticeFence);
		case 43:
			return typeof(WallBarbed);
		case 44:
			return typeof(WallTurret);
		case 45:
			return typeof(OreHub);
		case 46:
			return typeof(ZipLine);
		case FieldGameplay.WindTurbineId: return typeof(WindTurbine);
        case 47:
			return typeof(PowerGenerator);
		case 48:
			return typeof(ZipLine);
		case 49:
			return typeof(PowerHub);
		
		
		case 52:
			return typeof(StreetLamp);
		case 53:
			return typeof(Searchlight);
		case 54:
			return typeof(LaserCannon);
		case 55:
			return typeof(OilStorage);
		case 56:
			return typeof(MetalStorage);
		case 57:
			return typeof(RocketArtillery);
		case 16:
		case 17:
			return typeof(Wall);
		default:
			return typeof(ProxyMine);
		}
	}

	protected virtual void Awake()
	{
		if (GameRoot.Hardcore)
		{
			InvestAmount = 35;
		}
		ApplyLevel();
		Building = true;
		buildEnd = Time.time + BuildTime / Mathf.Max(0.1f, PlayerUpgrades.BuildSpeedMult);
		GameObject gameObject = new GameObject("Label");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 1.9f, 0f);
		label = gameObject.AddComponent<TextMesh>();
		label.anchor = TextAnchor.MiddleCenter;
		label.characterSize = 0.12f;
		label.fontSize = 64;
		label.color = Color.white;
		gameObject.SetActive(value: false);
	}

	public void RebuildVisual()
	{
		if (visual != null)
		{
			Object.Destroy(visual.gameObject);
		}
		TravelerWall component = GetComponent<TravelerWall>();
		GameObject gameObject = ((component != null && TravelerMode.Active != null) ? TravelerMode.Active.WoodWall(component.Pattern) : Models.BuildVisual(Type, Level));
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		visual = gameObject.transform;
		baseScale = visual.localScale;
		visual.localScale = baseScale * (Building ? 0.3f : 1f);
		visualLevel = Level;
		FieldGameplay.Built(this, visual);
		FieldCivilMaterials.Rebuild(this);
	}

	internal void RestoreTravelerDamage(int[] missingCells)
	{
		RebuildVisual();
		base.gameObject.AddComponent<VoxelWallDamage>().RestoreMissingCells(missingCells);
	}

	protected virtual void Update()
	{
		if (FieldLoad.Active)
		{
			return;
		}
		if (puppet)
		{
			PuppetUpdate();
			return;
		}
		if (visualLevel != Level)
		{
			RebuildVisual();
		}
		float num = (Building ? FieldGameplay.ConstructionScale(buildEnd, BuildTime) : 1f);
		if (visual != null && (visual.localScale - baseScale * num).sqrMagnitude > 1E-06f)
		{
			visual.localScale = Vector3.Lerp(visual.localScale, baseScale * num, 6f * Time.deltaTime);
			if ((visual.localScale - baseScale * num).sqrMagnitude < 1E-05f)
			{
				visual.localScale = baseScale * num;
			}
		}
		bool hovered = Hovered;
		Hovered = false;
		bool flag = Time.time < noPowerUntil;
		bool flag2 = NoMetalWarning || flag;
		bool flag3 = hovered || flag2;
		if (label != null && label.gameObject.activeSelf != flag3)
		{
			label.gameObject.SetActive(flag3);
		}
		if (flag3 && label != null && Camera.main != null)
		{
			label.transform.rotation = Quaternion.LookRotation(label.transform.position - Camera.main.transform.position);
			label.characterSize = 0.12f;
			if (Building)
			{
				float f = Mathf.Clamp01(1f - (buildEnd - Time.time) / BuildTime) * 100f;
				label.text = $"BUILDING {Mathf.RoundToInt(f)}%";
				label.color = new Color(1f, 0.7f, 0.2f);
			}
			else if (flag2)
			{
				if (flag)
				{
					label.characterSize = 0.06f;
				}
				label.text = (flag ? Lang.T("НЕТ ТОКА\nподведи ЛЭП", "NO POWER\nrun a power line") : (UsesReserve ? "RELOAD" : "NO METAL"));
				label.color = new Color(1f, 0.3f, 0.25f);
			}
			else if (IsFunding)
			{
				int num2 = FundingPaid + OilPaid;
				int num3 = Mathf.Max(1, FundingRequired + OilRequired);
				int num4 = Mathf.RoundToInt(100f * (float)num2 / (float)num3);
				bool flag4 = FundingPaid >= FundingRequired && OilPaid < OilRequired;
				label.text = (flag4 ? Lang.T($"НЕФТЬ {num4}%", $"OIL {num4}%") : $"FUNDING {num4}%");
				label.color = (flag4 ? new Color(1f, 0.8f, 0.3f) : new Color(0.4f, 0.8f, 1f));
			}
			else if (PowerGrid.IsNode(Type))
			{
				label.characterSize = 0.055f;
				if (PowerGrid.StatsAt4(base.transform.position, out var have, out var now, out var idle, out var active))
				{
					bool flag5 = now > have;
					int now2 = (PowerGrid.IsGenerator(Type) ? now : PowerGrid.NodeLoad(this));
					label.text = PowerText(now2, idle, active, have) + (flag5 ? Lang.T("\nПЕРЕГРУЗ", "\nOVERLOAD") : string.Empty);
					label.color = ((flag5 || active > have) ? new Color(1f, 0.3f, 0.22f) : new Color(0.45f, 0.85f, 1f));
					PowerHintOnce();
					PowerLinks.ShowLegend();
				}
				else
				{
					label.text = Lang.T("НЕТ СЕТИ", "NO GRID");
					label.color = new Color(1f, 0.7f, 0.2f);
				}
			}
			else
			{
				string text = (NeedsRepair ? $"  {Mathf.Max(0, Mathf.RoundToInt(Health))}/{Mathf.RoundToInt(MaxHealth)}" : string.Empty);
				label.text = ((Level > 1) ? $"LVL {Level}" : string.Empty) + text;
				label.color = (NeedsRepair ? new Color(1f, 0.5f, 0.3f) : Color.white);
				string extraLabel = ExtraLabel;
				if (extraLabel != null)
				{
					label.characterSize = 0.07f;
					label.text = ((label.text.Length > 0) ? (label.text + "\n") : string.Empty) + extraLabel;
					label.color = new Color(1f, 0.85f, 0.45f);
				}
				PowerConsumer pc = Pc;
				if (pc != null && pc.ActiveDraw > 0 && PowerGrid.Active && PowerGrid.StatsAt4(base.transform.position, out var have2, out var _, out var idle2, out var active2))
				{
					int now4 = (pc.Powered ? pc.Draw : 0);
					label.characterSize = 0.07f;
					label.text = ((label.text.Length > 0) ? (label.text + "\n") : string.Empty) + PowerText(now4, idle2, active2, have2);
					if (active2 > have2)
					{
						label.color = new Color(1f, 0.3f, 0.22f);
					}
					PowerHintOnce();
					PowerLinks.ShowLegend();
				}
			}
		}
		if (Building)
		{
			if (Time.time >= buildEnd)
			{
				Building = false;
				if (visual != null)
				{
					visual.localScale = baseScale;
				}
				OnActivated();
				if (!IsPuppet && Team == 0)
				{
					ModRuntime.OnBuildingBuilt();
				}
			}
		}
		else
		{
			if (BeingMoved)
			{
				return;
			}
			if (Health <= 0f)
			{
				OnDeath();
				return;
			}
			AutoUpgradeOverTime();
			
			if (!IsPuppet && NoGridPower)
			{
				noPowerUntil = Time.time + 1f;
			}
			else if (!IsFunding)
			{
				long t = HitchProbe.T();
				BuildableTick();
				HitchProbe.Add(GetType(), t);
			}
		}
	}

	protected virtual void ApplyLevel()
	{
		Health = MaxHealth;
	}

	private void AutoUpgradeOverTime()
	{
		if (GameRoot.AutoUpgrade && CanUpgrade && !IsFunding)
		{
			GameManager instance = GameManager.Instance;
			int num = ((instance != null) ? instance.WaveNumber : 0);
			if (nextAutoUpgWave < 0)
			{
				nextAutoUpgWave = num + 6;
			}
			else if (num >= nextAutoUpgWave)
			{
				nextAutoUpgWave = num + 6;
				Level++;
				ApplyLevel();
				Effects.Upgrade(base.transform.position + Vector3.up * 0.7f);
			}
		}
	}

	protected virtual void OnActivated()
	{
	}

	protected virtual void BuildableTick()
	{
	}

	private static string PowerText(int now, int idle, int combat, int max)
	{
		bool flag = combat > max;
		string text = (flag ? $"<b><size=84>{max}</size></b>" : max.ToString());
		return $"{now}/{idle}/{combat}/{text}" + Lang.T("Вт", "W") + PowerKey + (flag ? Lang.T($"\n<size=40>в бою не хватит {combat - max} Вт — подними максимум: генераторы</size>", $"\n<size=40>combat needs {combat - max} W more — raise the max: generators</size>") : string.Empty);
	}

	private static void PowerHintOnce()
	{
	}

	protected void FlagNoPower()
	{
		noPowerUntil = Time.time + 1f;
	}

	private void PuppetUpdate()
	{
		if (visualLevel != Level)
		{
			RebuildVisual();
		}
		float num = (Building ? 0.3f : 1f);
		if (visual != null)
		{
			visual.localScale = Vector3.Lerp(visual.localScale, baseScale * num, 6f * Time.deltaTime);
		}
		bool hovered = Hovered;
		Hovered = false;
		if (label != null && label.gameObject.activeSelf != hovered)
		{
			label.gameObject.SetActive(hovered);
		}
		if (hovered && label != null && Camera.main != null)
		{
			label.transform.rotation = Quaternion.LookRotation(label.transform.position - Camera.main.transform.position);
			string text = (NeedsRepair ? $"  {Mathf.Max(0, Mathf.RoundToInt(Health))}/{Mathf.RoundToInt(MaxHealth)}" : string.Empty);
			label.text = (Building ? "BUILDING" : ((Level > 1) ? $"LVL {Level}" : string.Empty)) + text;
			label.color = (NeedsRepair ? new Color(1f, 0.5f, 0.3f) : Color.white);
		}
	}

	public void SetNetState(int level, float health, float maxHealth, bool building, Vector3 pos, float yaw, bool doorOpen, int reserve, int funding)
	{
		Level = Mathf.Clamp(level, 1, MaxLevel);
		MaxHealth = maxHealth;
		Health = health;
		Building = building;
		Reserve = reserve;
		FundingPaid = funding;
		base.transform.position = pos;
		base.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
		if (this is Door door)
		{
			door.SetOpen(doorOpen);
		}
	}

	public void NetApply(int action, int amount)
	{
		switch (action)
		{
		case 0:
			Invest(amount);
			break;
		case 1:
			Fund(amount);
			break;
		case 2:
			Refill(amount);
			break;
		case 3:
			Repair(amount);
			break;
		case 5:
			(this as Door)?.Toggle();
			break;
		case 4:
			break;
		}
	}

	public void MarkNetCooldown()
	{
		upgReady = Time.time + UpgradeCooldown;
	}

	public void EmitDestructionVoxels()
	{
		if (!emittedDestructionVoxels)
		{
			emittedDestructionVoxels = true;
			if (!UISettings.RealisticDestruction) return;
			Transform source = visual != null && visual.gameObject.activeInHierarchy ? visual : transform;
			var raised = GetComponent<FieldElevatedSupport>();
			if (raised && raised.DestructionVisual) source = raised.DestructionVisual;
			BuildingVoxelDebris.Shatter(source, transform.position);
			if (source != transform) PhysicalWreck.DropModel(source, transform.position);
		}
	}

	public void Dismantle()
	{
		if (dead || !gameObject.activeSelf || this is Dispenser { Critical: true }) return;
		dead = true;
		gameObject.SetActive(false);
		Object.Destroy(gameObject);
	}

	protected virtual void OnDeath()
	{
		if (dead)
		{
			return;
		}
		dead = true;
		EmitDestructionVoxels();
		foreach (Zombie item in Zombie.All)
		{
			if ((item.transform.position - base.transform.position).sqrMagnitude < 2.25f)
			{
				item.TakeDamage(30f);
			}
		}
		FieldDefeat.Remove(base.gameObject);
	}

	public bool Invest(int amount)
	{
		if (!CanUpgrade || Time.time < upgReady)
		{
			return false;
		}
		Invested += amount;
		upgReady = Time.time + UpgradeCooldown;
		if (Invested >= UpgradeCost)
		{
			Invested -= UpgradeCost;
			Level++;
			ApplyLevel();
			Effects.Upgrade(base.transform.position + Vector3.up * 0.7f);
			if (!IsPuppet && Team == 0)
			{
				QuestSystem.OnUpgrade();
			}
		}
		return true;
	}

	public bool Fund(int amount)
	{
		if (!IsFunding || amount <= 0 || Time.time < upgReady || FundingPaid >= FundingRequired)
		{
			return false;
		}
		upgReady = Time.time + UpgradeCooldown;
		FundingPaid = Mathf.Min(FundingRequired, FundingPaid + amount);
		CheckOnline();
		return true;
	}

	public bool FundOil(int amount)
	{
		if (!IsFunding || amount <= 0 || Time.time < upgReady || OilPaid >= OilRequired)
		{
			return false;
		}
		upgReady = Time.time + UpgradeCooldown;
		OilPaid = Mathf.Min(OilRequired, OilPaid + amount);
		CheckOnline();
		return true;
	}

	private void CheckOnline()
	{
		if (FundingPaid >= FundingRequired && OilPaid >= OilRequired)
		{
			Effects.Upgrade(base.transform.position + Vector3.up * 1f);
		}
	}

	public void LoadState(int level, float health, int fundingPaid)
	{
		Level = Mathf.Clamp(level, 1, MaxLevel);
		ApplyLevel();
		Health = Mathf.Clamp(health, 1f, MaxHealth);
		FundingPaid = Mathf.Clamp(fundingPaid, 0, FundingRequired);
		OilPaid = ((FundingPaid >= FundingRequired) ? OilRequired : 0);
		Building = false;
		buildEnd = Time.time;
		OnActivated();
	}

	protected bool SpendMetal(int cost)
	{
		if (!ReserveIsOil && RunsOnGrid && GridPowered)
		{
			return true;
		}
		if (UsesReserve)
		{
			if (Reserve < cost)
			{
				noMetalUntil = Time.time + 1.5f;
				return false;
			}
			Reserve -= cost;
			return true;
		}
		if (owner == null || owner.Metal < cost)
		{
			noMetalUntil = Time.time + 1.5f;
			return false;
		}
		owner.AddMetal(-cost);
		return true;
	}

	public int Refill(int amount)
	{
		int num = ReserveMax - Reserve;
		if (num <= 0 || amount <= 0)
		{
			return 0;
		}
		int num2 = Mathf.Min(amount, num);
		Reserve += num2;
		return num2;
	}

	public void Repair(float amount)
	{
		if (!(Health <= 0f))
		{
			float health = Health;
			Health = Mathf.Min(MaxHealth, Health + amount);
			VoxelWallDamage component = GetComponent<VoxelWallDamage>();
			if (component != null)
			{
				component.OnHealthRestored(Health - health);
			}
			FieldCivilRepair.Finish(this);
		}
	}

	public void SamoRemont(float dt)
	{
		if ((!(TravelerMode.Active != null) || !(GetComponent<TravelerWall>() != null)) && !Building && !(Health <= 0f) && !(Health >= MaxHealth) && !(Time.time - posledniyUdar < 12f))
		{
			float num = MaxHealth * 0.6f;
			if (!(Health >= num))
			{
				Health = Mathf.Min(num, Health + MaxHealth * 0.006f * dt);
			}
		}
	}

	public void TakeDamage(float amount)
	{
		if (!(Health <= 0f))
		{
			posledniyUdar = Time.time;
			Health -= amount;
			if (Health > 0f && amount > 0f && UISettings.RealisticDestruction && FieldElevatedLogistics.IsLine(Type))
				FieldGeometry.VoxelizeLine(this);
			if (Health <= 0f)
			{
				OnDeath();
			}
		}
	}
}
