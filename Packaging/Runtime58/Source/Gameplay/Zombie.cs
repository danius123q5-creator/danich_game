using System.Collections.Generic;
using UnityEngine;

public interface IMeleeTargetSurface
{
	Vector3 ClosestMeleePoint(Vector3 from);
}

public partial class Zombie : MonoBehaviour
{
	public enum Kind
	{
		Normal,
		Pistol,
		Tank,
		Grenadier,
		Runner,
		Bloater,
		Screamer,
		Brute,
		Shade,
		Crawler,
		Howler,
		Armor
	}

	public float MaxHealth = 110f;

	public float MoveSpeed = 4f;

	public float AttackRange = 2.2f;

	public float AttackDamage = 12f;

	public float AttackCooldown = 1f;

	public float HealthPerWave = 25f;

	public float SpeedPerWave = 0.3f;

	public float MaxMoveSpeed = 9f;

	public Kind kind;

	public bool Siege;

	public int team = -1;

	private float health;

	public float lastAttack = -99f;

	private float vSpeed;

	private float speedMul = 1f;

	private float slowUntil = -99f;

	private float frozenUntil = -99f;

	private float hasteUntil = -99f;

	private float nextHowl;

	private CharacterController cc;
	internal CharacterController HitBody => cc;

	internal TrainThreat TrainAttacker;

	internal bool ClimbingTrain;

	private bool trainSerpent;

	private PlayerController player;

	private Buildable nearBuildable;

	private float nextBScan;

	private bool ranged;

	private float shootRange;

	private float rangedCooldown;

	private float rangedDamage;

	public float nextRanged;

	public int NetId;

	private bool puppet;

	private Vector3 netPos;

	private float netYaw;

	private bool netInit;

	private static int nextNetId = 1;

	public static readonly List<Zombie> All = new List<Zombie>();

	internal const int AttackCollisionMask = -1048581;

	private int travelerWave;

	private float minaSled;

	private static readonly List<Buildable> _nearBuf = new List<Buildable>(64);

	private bool dead;

	internal bool BirdDropped;

	private bool shotCache;

	private float nextShotCheck;

	internal const string SunlightCause = "Солнце";

	private float HasteMul
	{
		get
		{
			if (!(Time.time < hasteUntil))
			{
				return 1f;
			}
			return 1.5f;
		}
	}

	private bool Frozen => Time.time < frozenUntil;

	public bool IsFrozenForArmor => Frozen;

	public float SlowMulForArmor
	{
		get
		{
			if (!(Time.time < slowUntil))
			{
				return 1f;
			}
			return Mathf.Max(0.5f, speedMul);
		}
	}

	public bool IsPuppet => puppet;

	public bool Defeated => dead;

	public static bool IsNightKind(Kind k)
	{
		if (k != Kind.Shade && k != Kind.Crawler)
		{
			return k == Kind.Howler;
		}
		return true;
	}

	public static void DamageWithin(Vector3 center, float radius, float damage)
	{
		float num = radius * radius;
		Zombie[] array = All.ToArray();
		foreach (Zombie zombie in array)
		{
			if (zombie != null && (zombie.transform.position - center).sqrMagnitude < num)
			{
				zombie.TakeDamage(damage);
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
	}

	private void OnEnable()
	{
		All.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
		SimulationBackend.Forget(this);
	}

	public static Zombie Create(Vector3 pos, Kind kind = Kind.Normal)
	{
		return Create(pos, kind, 0);
	}

	internal static Zombie Create(Vector3 pos, Kind kind, int travelerWave)
	{
		GameObject gameObject = new GameObject("Zombie");
		gameObject.SetActive(value: false);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = pos;
		Zombie zombie = gameObject.AddComponent<Zombie>();
		zombie.kind = kind;
		zombie.travelerWave = travelerWave;
		zombie.NetId = nextNetId++;
		((kind == Kind.Armor) ? ZombieArmor.BuildModel() : Models.BuildZombieVisual((int)kind)).transform.SetParent(gameObject.transform, worldPositionStays: false);
		WorldCuller.SetLayerRecursive(gameObject, 20);
		if (kind == Kind.Armor)
		{
			gameObject.AddComponent<ZombieArmor>();
		}
		gameObject.SetActive(value: true);
		EngineerCrowdVisual.Register(zombie);
		return zombie;
	}

	internal static Zombie CreateTrainSerpent(Vector3 position, float hitPoints)
	{
		GameObject gameObject = new GameObject("Desert serpent");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(GameBootstrap.World);
		gameObject.transform.position = position;
		gameObject.layer = 20;
		Zombie zombie = gameObject.AddComponent<Zombie>();
		zombie.trainSerpent = true;
		zombie.ClimbingTrain = true;
		zombie.MaxHealth = hitPoints;
		gameObject.SetActive(value: true);
		zombie.cc.height = 0.74f;
		zombie.cc.radius = 0.34f;
		zombie.cc.center = Vector3.up * 0.05f;
		return zombie;
	}

	public static Zombie CreatePuppet(int netId, Kind kind, Vector3 pos)
	{
		GameObject gameObject = new GameObject("ZombiePuppet");
		gameObject.SetActive(value: false);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = pos;
		Zombie zombie = gameObject.AddComponent<Zombie>();
		zombie.kind = kind;
		zombie.NetId = netId;
		zombie.puppet = true;
		zombie.netPos = pos;
		zombie.netInit = true;
		((kind == Kind.Armor) ? ZombieArmor.BuildModel() : Models.BuildZombieVisual((int)kind)).transform.SetParent(gameObject.transform, worldPositionStays: false);
		WorldCuller.SetLayerRecursive(gameObject, 20);
		gameObject.SetActive(value: true);
		return zombie;
	}

	public void SetNet(Vector3 pos, float yaw)
	{
		netPos = pos;
		netYaw = yaw;
		netInit = true;
	}

	private void Awake()
	{
		int num = ((!(GameManager.Instance != null)) ? 1 : Mathf.Max(1, GameManager.Instance.WaveNumber));
		float num2 = MaxHealth + (float)(num - 1) * HealthPerWave;
		float num3 = Mathf.Min(MaxMoveSpeed, MoveSpeed + (float)(num - 1) * SpeedPerWave);
		float num4 = 1f + (float)(num - 1) * 0.04f;
		switch (kind)
		{
		case Kind.Pistol:
			MaxHealth = num2 * 0.85f;
			MoveSpeed = num3;
			ranged = true;
			shootRange = 22f;
			rangedCooldown = 1.3f;
			rangedDamage = 7f;
			break;
		case Kind.Tank:
			MaxHealth = num2 * 3f;
			MoveSpeed = num3 * 0.5f;
			AttackDamage = 26f * num4;
			break;
		case Kind.Grenadier:
			MaxHealth = num2 * 1.1f;
			MoveSpeed = num3 * 0.7f;
			ranged = true;
			shootRange = 28f;
			rangedCooldown = 3.2f;
			break;
		case Kind.Runner:
			MaxHealth = num2 * 0.45f;
			MoveSpeed = num3 + 5f;
			AttackDamage = 14f * num4;
			AttackCooldown = 0.8f;
			break;
		case Kind.Bloater:
			MaxHealth = num2 * 1.6f;
			MoveSpeed = num3 * 0.55f;
			AttackDamage = 16f * num4;
			break;
		case Kind.Screamer:
			MaxHealth = num2 * 0.6f;
			MoveSpeed = num3 * 0.9f;
			AttackDamage = 8f * num4;
			ranged = true;
			shootRange = 20f;
			rangedCooldown = 7f;
			rangedDamage = 0f;
			break;
		case Kind.Brute:
			MaxHealth = num2 * 8f;
			MoveSpeed = num3 * 0.6f;
			AttackDamage = 45f * num4;
			AttackCooldown = 1.2f;
			break;
		case Kind.Shade:
			MaxHealth = num2 * 0.7f;
			MoveSpeed = num3 + 2.5f;
			AttackDamage = 15f * num4;
			AttackCooldown = 0.85f;
			break;
		case Kind.Crawler:
			MaxHealth = num2 * 1.4f;
			MoveSpeed = num3 * 0.8f;
			AttackDamage = 18f * num4;
			break;
		case Kind.Howler:
			MaxHealth = num2 * 0.9f;
			MoveSpeed = num3 * 0.85f;
			AttackDamage = 10f * num4;
			nextHowl = Time.time + 3f;
			break;
		case Kind.Armor:
			MaxHealth = num2 * 30f;
			MoveSpeed = 3.2f;
			AttackDamage = 0f * num4;
			break;
		default:
			MaxHealth = num2;
			MoveSpeed = num3;
			break;
		}
		if (num > 30)
		{
			MaxHealth *= 1f + 0.03f * (float)(num - 30);
		}
		MaxHealth *= GameRoot.DiffHp;
		AttackDamage *= GameRoot.DiffDmg;
		if (travelerWave == 1 || travelerWave == 2)
		{
			MaxHealth *= ((travelerWave == 1) ? 0.55f : 0.8f);
			MoveSpeed *= ((travelerWave == 1) ? 0.72f : 0.85f);
			AttackDamage *= ((travelerWave == 1) ? 0.55f : 0.75f);
			if (kind == Kind.Pistol)
			{
				rangedDamage = 4f;
				rangedCooldown = 2.5f;
				nextRanged = Time.time + rangedCooldown;
			}
		}
		health = MaxHealth;
		cc = base.gameObject.AddComponent<CharacterController>();
		cc.height = 2f;
		cc.radius = 0.4f;
		cc.center = new Vector3(0f, 1f, 0f);
		if (kind == Kind.Crawler)
		{
			cc.height = 1.1f;
			cc.center = new Vector3(0f, 0.55f, 0f);
		}
		if (kind == Kind.Armor)
		{
			cc.height = 2.6f;
			cc.radius = 1.6f;
			cc.center = new Vector3(0f, 1.3f, 0f);
		}
	}

	private void Start()
	{
		player = Object.FindFirstObjectByType<PlayerController>();
	}

	private void Update()
	{
		long t = HitchProbe.T();
		UpdateBody();
		HitchProbe.Add("зомби", t);
	}

	private void UpdateBody()
	{
		if (puppet)
		{
			PuppetUpdate();
		}
		else
		{
			if (ClimbingTrain)
			{
				return;
			}
			if (Time.time >= minaSled)
			{
				minaSled = Time.time + 0.1f + Random.value * 0.02f;
				ProxyMine proxyMine = MineGrid.PodNogami(base.transform.position);
				if (proxyMine != null)
				{
					proxyMine.Podorvi();
				}
			}
			if (base.transform.position.y < -30f)
			{
				Object.Destroy(base.gameObject);
				return;
			}
			if (player == null)
			{
				player = Object.FindFirstObjectByType<PlayerController>();
			}
			if (kind == Kind.Armor)
			{
				return;
			}
			if (Frozen)
			{
				if (cc != null)
				{
					if (cc.isGrounded)
					{
						vSpeed = -1f;
					}
					else
					{
						vSpeed -= 18f * Time.deltaTime;
					}
					cc.Move(Vector3.up * vSpeed * Time.deltaTime);
				}
				return;
			}
			if (Time.time >= slowUntil)
			{
				speedMul = 1f;
			}
			if (kind == Kind.Howler && Time.time >= nextHowl)
			{
				Howl();
			}
			if (team >= 0)
			{
				ZvZMove();
				return;
			}
			if (Time.time >= nextBScan)
			{
				nextBScan = Time.time + 0.5f;
				nearBuildable = NearestBuildable();
			}
			Vector3 vector = Vector3.zero;
			GameObject gameObject = FindAttackTarget();
			if (gameObject != null)
			{
				FaceTowards(gameObject.transform.position);
				Melee(gameObject);
			}
			else if (player != null)
			{
				Dispenser dispenser = (Siege ? BaseSiege.Core() : null);
				Vector3 vector2 = ((dispenser != null) ? dispenser.transform.position : NearestPlayerPos());
				if (TrainAttacker != null)
				{
					vector2 = TrainAttacker.ApproachTarget(vector2);
				}
				TrainStationGuard component = GetComponent<TrainStationGuard>();
				if (component != null && component.ReturningHome)
				{
					vector2 = component.Home;
				}
				Vector3 vector3 = MapLandscape.NavigationTarget(base.transform.position, vector2);
				Vector3 vector4 = vector3 - base.transform.position;
				vector4.y = 0f;
				_ = vector4.magnitude;
				float num = Vector3.Distance(base.transform.position, player.transform.position);
				if (ranged && num <= shootRange && HasShotCached())
				{
					FaceTowards(vector2);
					if (Time.time >= nextRanged)
					{
						if (kind == Kind.Screamer || HasShot())
						{
							nextRanged = Time.time + rangedCooldown;
							FireRanged();
						}
						else
						{
							shotCache = false;
						}
					}
				}
				else
				{
					vector = SimulationBackend.Steer(this, vector3, MoveSpeed * speedMul * HasteMul);
					if (vector.sqrMagnitude > .001f) FaceTowards(transform.position + vector);
				}
			}
			if (player != null && !player.IsDead)
			{
				Vector3 vector5 = base.transform.position - player.transform.position;
				vector5.y = 0f;
				float magnitude = vector5.magnitude;
				if (magnitude > 0.01f && magnitude < 1.5f)
				{
					vector += vector5 / magnitude * (1.5f - magnitude) * 8f;
				}
			}
			if (cc.isGrounded)
			{
				vSpeed = -1f;
			}
			else
			{
				vSpeed -= 18f * Time.deltaTime;
			}
			cc.Move((vector + Vector3.up * vSpeed) * Time.deltaTime);
		}
	}

	private GameObject FindAttackTarget()
	{
		float num = AttackRange * AttackRange;
		if (player != null && !player.IsDead && (player.transform.position - base.transform.position).sqrMagnitude < num && ClearPathToPlayer(base.transform.position + Vector3.up * 0.95f, player))
		{
			return player.gameObject;
		}
		if (nearBuildable != null && BuildingDistanceSquared(nearBuildable) < num)
		{
			return nearBuildable.gameObject;
		}
		return null;
	}

	private Buildable NearestBuildable()
	{
		float num = AttackRange + 3f;
		Buildable result = null;
		float num2 = num * num;
		Buildable.QueryNear(base.transform.position, num, _nearBuf);
		for (int i = 0; i < _nearBuf.Count; i++)
		{
			Buildable buildable = _nearBuf[i];
			if (!buildable.IsTrap)
			{
				float sqrMagnitude = BuildingDistanceSquared(buildable);
				if (sqrMagnitude < num2)
				{
					result = buildable;
					num2 = sqrMagnitude;
				}
			}
		}
		return result;
	}

	private void Melee(GameObject target)
	{
		if (Time.time - lastAttack < AttackCooldown)
		{
			return;
		}
		lastAttack = Time.time;
		PlayerController component = target.GetComponent<PlayerController>();
		if (component != null)
		{
			DamagePlayer(component, AttackDamage);
		}
		Buildable component2 = target.GetComponent<Buildable>();
		if (component2 != null)
		{
			if (component2.GetComponent<TravelerWall>() != null)
			{
				VoxelWallDamage.Hit(component2, component2.transform.position + Vector3.up * 0.85f, component2.transform.position - base.transform.position, AttackDamage);
			}
			if (component2.Health > 0f)
			{
				component2.TakeDamage(AttackDamage);
			}
		}
	}

	private float BuildingDistanceSquared(Buildable target)
	{
		Vector3 from = transform.position;
		Vector3 point = target.transform.position;
		if (FieldElevatedLogistics.IsLine(target.Type) && target.TryGetComponent(out IMeleeTargetSurface surface))
			point = surface.ClosestMeleePoint(from);
		return (point - from).sqrMagnitude;
	}

	private void ZvZMove()
	{
		float deltaTime = Time.deltaTime;
		Core core = ((ZvZManager.Instance != null) ? ZvZManager.Instance.CoreOf(1 - team) : null);
		Vector3 vector = ((core != null) ? core.transform.position : base.transform.position);
		Vector3 vector2 = Vector3.zero;
		GameObject gameObject = ZvZFindTarget(core);
		if (gameObject != null)
		{
			FaceTowards(gameObject.transform.position);
			ZvZMelee(gameObject);
		}
		else
		{
			Vector3 vector3 = vector - base.transform.position;
			vector3.y = 0f;
			float magnitude = vector3.magnitude;
			vector2 = ((magnitude > 1f) ? SimulationBackend.Steer(this, vector, MoveSpeed * speedMul) : Vector3.zero);
			if (vector2.sqrMagnitude > .001f) FaceTowards(transform.position + vector2);
		}
		if (cc.isGrounded)
		{
			vSpeed = -1f;
		}
		else
		{
			vSpeed -= 18f * deltaTime;
		}
		cc.Move((vector2 + Vector3.up * vSpeed) * deltaTime);
	}

	private GameObject ZvZFindTarget(Core enemyCore)
	{
		float num = AttackRange * AttackRange;
		if (enemyCore != null)
		{
			float num2 = AttackRange + 2.6f;
			if ((enemyCore.transform.position - base.transform.position).sqrMagnitude < num2 * num2)
			{
				return enemyCore.gameObject;
			}
		}
		foreach (Zombie item in All)
		{
			if (item != null && item.team >= 0 && item.team != team && !item.puppet && (item.transform.position - base.transform.position).sqrMagnitude < num)
			{
				return item.gameObject;
			}
		}
		foreach (Buildable item2 in Buildable.All)
		{
			if (item2 != null && !item2.IsTrap && item2.Team != team && BuildingDistanceSquared(item2) < num)
			{
				return item2.gameObject;
			}
		}
		return null;
	}

	private void ZvZMelee(GameObject target)
	{
		if (Time.time - lastAttack < 0.5f)
		{
			return;
		}
		lastAttack = Time.time;
		Effects.Burst(target.transform.position + Vector3.up * 1f, new Color(1f, 0.55f, 0.3f), 5);
		Core component = target.GetComponent<Core>();
		if (component != null)
		{
			component.TakeDamage(AttackDamage * 1.5f);
			return;
		}
		Zombie component2 = target.GetComponent<Zombie>();
		if (component2 != null)
		{
			component2.TakeDamage(AttackDamage * 2.2f);
			return;
		}
		Buildable component3 = target.GetComponent<Buildable>();
		if (component3 != null)
		{
			component3.TakeDamage(AttackDamage * 1.5f);
		}
	}

	private bool HasShot()
	{
		if (player == null || player.IsDead)
		{
			return false;
		}
		return ClearPathToPlayer(base.transform.position + Vector3.up * 1.4f, player);
	}

	internal static bool ClearPathToPlayer(Vector3 from, PlayerController target)
	{
		Vector3 vector = PlayerTargetPoint(target) - from;
		if (Physics.Raycast(from, vector.normalized, out var hitInfo, vector.magnitude, -1048581, QueryTriggerInteraction.Ignore))
		{
			return hitInfo.collider.GetComponentInParent<PlayerController>() == target;
		}
		return true;
	}

	private static Vector3 PlayerTargetPoint(PlayerController target)
	{
		return target.GetComponent<CharacterController>().bounds.center;
	}

	private void FireRanged()
	{
		if (player == null)
		{
			return;
		}
		Vector3 vector = base.transform.position + Vector3.up * 1.4f;
		if (kind == Kind.Pistol)
		{
			Effects.Tracer(vector, PlayerTargetPoint(player));
			Effects.GunShot(vector);
			if (!player.IsDead)
			{
				DamagePlayer(player, rangedDamage);
			}
		}
		else if (kind == Kind.Screamer)
		{
			SummonPack();
		}
		else
		{
			Effects.GunShot(vector);
			Grenade.Launch(vector, player.transform.position, travelerWave > 0, BirdDropped);
		}
	}

	private void SummonPack()
	{
		GameManager instance = GameManager.Instance;
		int num = ((instance != null) ? instance.MaxAlive : 120);
		if (All.Count >= num)
		{
			return;
		}
		Effects.Burst(base.transform.position + Vector3.up * 1.4f, new Color(0.75f, 0.3f, 1f), 24);
		for (int i = 0; i < 3; i++)
		{
			if (All.Count >= num)
			{
				break;
			}
			Vector2 vector = Random.insideUnitCircle * 3f;
			Vector3 pos = base.transform.position + new Vector3(vector.x, 0f, vector.y);
			pos.y = GameBootstrap.Hill(pos.x, pos.z) + 1f;
			Create(pos);
		}
	}

	private void GasBurst()
	{
		Vector3 vector = base.transform.position + Vector3.up * 1f;
		Effects.AirBlast(vector, 6f);
		Effects.Burst(vector, new Color(0.5f, 1f, 0.3f), 40);
		VoxelWallDamage.Blast(vector, 6f, 135f);
		float num = 36f;
		if (player != null && !player.IsDead && (player.transform.position - base.transform.position).sqrMagnitude < num)
		{
			player.TakeDamage(28f,BirdDropped);
		}
		Buildable.QueryNear(base.transform.position, 6f, _nearBuf);
		for (int i = 0; i < _nearBuf.Count; i++)
		{
			Buildable buildable = _nearBuf[i];
			if (buildable != null && !buildable.IsTrap && BuildingDistanceSquared(buildable) < num)
			{
				buildable.TakeDamage(28f);
			}
		}
	}

	private void FaceTowards(Vector3 worldPos)
	{
		Vector3 forward = worldPos - base.transform.position;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 8f * Time.deltaTime);
		}
	}

	private Vector3 NearestPlayerPos()
	{
		Vector3 vector = ((player != null) ? player.transform.position : base.transform.position);
		float num = ((player != null) ? (vector - base.transform.position).sqrMagnitude : float.MaxValue);
		LanManager instance = LanManager.Instance;
		if (instance != null && instance.IsHost)
		{
			Vector3[] remotePlayers = instance.RemotePlayers;
			for (int i = 0; i < remotePlayers.Length; i++)
			{
				float sqrMagnitude = (remotePlayers[i] - base.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					vector = remotePlayers[i];
				}
			}
		}
		return vector;
	}

	private void PuppetUpdate()
	{
		if (netInit)
		{
			float t = 12f * Time.deltaTime;
			base.transform.position = Vector3.Lerp(base.transform.position, netPos, t);
			base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.Euler(0f, netYaw, 0f), t);
		}
		if (!(player == null) && !player.IsDead && (player.transform.position - base.transform.position).sqrMagnitude < AttackRange * AttackRange && Time.time - lastAttack >= AttackCooldown)
		{
			lastAttack = Time.time;
			player.TakeDamage(AttackDamage,BirdDropped);
		}
	}

	public void Slow(float mul, float duration)
	{
		speedMul = Mathf.Min(speedMul, mul);
		slowUntil = Mathf.Max(slowUntil, Time.time + duration);
	}

	public void Freeze(float duration)
	{
		speedMul = 0f;
		slowUntil = Mathf.Max(slowUntil, Time.time + duration);
		frozenUntil = Mathf.Max(frozenUntil, Time.time + duration);
	}

	private void DamagePlayer(PlayerController target, float damage)
	{
		float num = target.Health;
		target.TakeDamage(damage,BirdDropped);
		if (BirdDropped && target.Health < num)
		{
			Achievements.DefenseAward("base-bird-hit");
		}
	}

	private bool HasShotCached()
	{
		if (Time.time >= nextShotCheck)
		{
			nextShotCheck = Time.time + 0.25f + Random.value * 0.05f;
			shotCache = HasShot();
		}
		return shotCache;
	}

	private Color VaporizeTint()
	{
		return kind switch
		{
			Kind.Tank => new Color(1f, 0.35f, 0.25f), 
			Kind.Pistol => new Color(1f, 0.9f, 0.35f), 
			Kind.Grenadier => new Color(1f, 0.6f, 0.2f), 
			Kind.Runner => new Color(1f, 0.55f, 0.3f), 
			Kind.Bloater => new Color(0.5f, 1f, 0.3f), 
			Kind.Screamer => new Color(0.75f, 0.3f, 1f), 
			Kind.Brute => new Color(1f, 0.3f, 0.2f), 
			Kind.Shade => new Color(0.55f, 0.5f, 1f), 
			Kind.Crawler => new Color(0.7f, 0.85f, 1f), 
			Kind.Howler => new Color(0.3f, 1f, 0.9f), 
			_ => new Color(0.5f, 1f, 0.45f), 
		};
	}

	private void Howl()
	{
		nextHowl = Time.time + Random.Range(5.5f, 7f);
		foreach (Zombie item in All)
		{
			if (!(item == null) && !(item == this) && !item.puppet && item.team == team && !((item.transform.position - base.transform.position).sqrMagnitude > 196f))
			{
				item.hasteUntil = Time.time + 3.5f;
			}
		}
		Effects.Burst(base.transform.position + Vector3.up * 1.8f, new Color(0.3f, 1f, 0.9f), 14);
	}

	internal void StrengthenTrainRaider(int wave)
	{
		MaxHealth += wave * 19;
		health = MaxHealth;
		AttackDamage += wave * 2;
	}

	public void TakeDamage(float amount, string by = null)
	{
		LanManager instance = LanManager.Instance;
		if (instance != null && instance.Active && !instance.IsHost)
		{
			instance.SendZombieHit(NetId, amount);
		}
		else
		{
			if (dead)
			{
				return;
			}
			health -= amount;
			if (!(health <= 0f))
			{
				return;
			}
			dead = true;
			FieldGameplay.Death(this);
			if (by == Lang.T("огнемёт", "flamethrower"))
			{
				Achievements.DefenseAward("base-fire");
			}
			if (trainSerpent && TryGetComponent<TrainSandSnake>(out var component) && component.IsAttached)
			{
				Achievements.Unlock("train-repel");
			}
			if (TryGetComponent<TrainStationGuard>(out var component2) && component2.Owner != null)
			{
				component2.Owner.RecordStationGuardDefeat(this);
			}
			if (kind == Kind.Bloater)
			{
				GasBurst();
			}
			Effects.Vaporize(base.transform.position + Vector3.up * 1f, VaporizeTint());
			if (trainSerpent)
			{
				Killfeed.Add(by, Lang.T("пустынный змей", "desert serpent"));
			}
			else
			{
				Killfeed.Add(by, kind);
				if (by != "Солнце")
				{
					QuestSystem.OnKill(kind, by, base.transform.position, player);
				}
			}
			if (GameManager.Instance != null)
			{
				GameManager.Instance.OnZombieKilled(player);
			}
			else if (by != "Солнце" && DeathTrain.Active != null && DeathTrain.Active.Player != null)
			{
				DeathTrain.Active.Player.Score++;
			}
			Object.Destroy(base.gameObject);
		}
	}
}
