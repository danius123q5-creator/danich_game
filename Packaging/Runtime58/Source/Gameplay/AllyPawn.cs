using System;
using System.Collections.Generic;
using UnityEngine;

public class AllyPawn : MonoBehaviour
{
	public const int MaxTier = 5;

	public const int UnlockWave = 30;

	public static readonly List<AllyPawn> All = new List<AllyPawn>();

	private static readonly List<Buildable> _allyBuf = new List<Buildable>(64);

	private const float HaulInterval = 4f;

	private const float WorkRange = 2.4f;

	private const float PickRadius = 70f;

	private const float ThinkEvery = 0.4f;

	private const int RingSlots = 8;

	private const float RingRadius = 15f;

	private const float SlotFree = 4f;

	private const int SentryType = 0;

	private const float CapRadius = 90f;

	private PlayerController owner;

	private float health;

	private Transform hat;

	private Transform tool;

	private float nextThink;

	private float nextHaul;

	private float nextHurt;

	private float nextBuild;

	private Buildable job;

	private Vector3 buildTarget;

	private bool hasBuild;

	private Refinery capTarget;

	private bool courier;

	public static bool Unlocked
	{
		get
		{
			if (GameManager.Instance != null)
			{
				return GameManager.Instance.WaveNumber >= 30;
			}
			return false;
		}
	}

	public static int MaxCount
	{
		get
		{
			int num = ((GameManager.Instance != null) ? GameManager.Instance.WaveNumber : 0);
			if (num >= 50)
			{
				return 12;
			}
			if (num >= 49)
			{
				return 10;
			}
			if (num >= 45)
			{
				return 8;
			}
			if (num >= 40)
			{
				return 6;
			}
			if (num >= 35)
			{
				return 4;
			}
			if (num >= 30)
			{
				return 3;
			}
			return 0;
		}
	}

	public static int Tier { get; private set; } = 1;

	public static int Count => All.Count;

	private static float MaxHP => 120f + (float)Tier * 40f;

	private static float MoveSpeed => 5.5f;

	private static float RepairRate => 10f + (float)Tier * 6f;

	private static int InvestChunk => 20 + Tier * 15;

	private static int HaulMetal => 12 + Tier * 10;

	private static int HaulOil => 8 + Tier * 7;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		All.Clear();
		Tier = 1;
	}

	public static int RecruitCost()
	{
		return 120 + 45 * Count;
	}

	public static int UpgradeCost()
	{
		return 220 * Tier;
	}

	public static bool AnyInZone(Vector3 c, float radius)
	{
		float num = radius * radius;
		foreach (AllyPawn item in All)
		{
			if (item != null && (item.transform.position - c).sqrMagnitude <= num)
			{
				return true;
			}
		}
		return false;
	}

	public static void Spawn(PlayerController player)
	{
		if (!(player == null))
		{
			GameObject gameObject = new GameObject("AllyPawn");
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World);
			}
			Vector3 forward = player.transform.forward;
			forward.y = 0f;
			forward = ((forward.sqrMagnitude > 0.01f) ? forward.normalized : Vector3.forward);
			Vector3 vector = player.transform.position + forward * 2.5f + Vector3.right * UnityEngine.Random.Range(-1f, 1f);
			vector.y = GameBootstrap.Hill(vector.x, vector.z);
			gameObject.transform.position = vector;
			AllyPawn allyPawn = gameObject.AddComponent<AllyPawn>();
			allyPawn.owner = player;
			allyPawn.health = MaxHP;
			allyPawn.BuildModel();
			Effects.Upgrade(vector + Vector3.up * 1f);
		}
	}

	public static void UpgradeTier()
	{
		if (Tier < 5)
		{
			Tier++;
		}
		foreach (AllyPawn item in All)
		{
			if (item != null)
			{
				item.health = MaxHP;
			}
		}
	}

	private void OnEnable()
	{
		All.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	private void BuildModel()
	{
		Color c = new Color(0.2f, 0.42f, 0.72f);
		Color c2 = new Color(0.85f, 0.68f, 0.55f);
		Color c3 = new Color(0.95f, 0.78f, 0.15f);
		Color c4 = new Color(0.12f, 0.14f, 0.18f);
		Prim(PrimitiveType.Capsule, new Vector3(-0.18f, 0.5f, 0f), new Vector3(0.2f, 0.5f, 0.2f), c4);
		Prim(PrimitiveType.Capsule, new Vector3(0.18f, 0.5f, 0f), new Vector3(0.2f, 0.5f, 0.2f), c4);
		Prim(PrimitiveType.Capsule, new Vector3(0f, 1.25f, 0f), new Vector3(0.55f, 0.45f, 0.38f), c);
		Prim(PrimitiveType.Sphere, new Vector3(0f, 1.9f, 0f), new Vector3(0.42f, 0.42f, 0.42f), c2);
		hat = Prim(PrimitiveType.Sphere, new Vector3(0f, 2.05f, 0f), new Vector3(0.5f, 0.32f, 0.5f), c3).transform;
		tool = new GameObject("Tool").transform;
		tool.SetParent(base.transform, worldPositionStays: false);
		tool.localPosition = new Vector3(0.42f, 1.35f, 0.35f);
		Prim(PrimitiveType.Cube, Vector3.zero, new Vector3(0.1f, 0.1f, 0.5f), new Color(0.6f, 0.6f, 0.65f)).transform.SetParent(tool, worldPositionStays: false);
	}

	private Transform Prim(PrimitiveType type, Vector3 pos, Vector3 scale, Color c)
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
		return obj.transform;
	}

	private void Update()
	{
		if (owner == null || owner.IsDead)
		{
			Idle();
			return;
		}
		if (Time.time >= nextThink)
		{
			nextThink = Time.time + 0.4f;
			Rethink();
			TakeZombieContact();
		}
		Vector3 position;
		float num;
		if (job != null && !job.BeingMoved && job.Health > 0f)
		{
			position = job.transform.position;
			num = 2.4f;
		}
		else if (capTarget != null && !capTarget.Captured && capTarget.NearZombies == 0)
		{
			position = capTarget.transform.position;
			num = 5.5f;
		}
		else if (hasBuild)
		{
			position = buildTarget;
			num = 2.4f;
		}
		else
		{
			courier = true;
			job = null;
			position = owner.transform.position;
			num = 3.2f;
		}
		Vector3 vector = position - base.transform.position;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (magnitude > num)
		{
			Vector3 vector2 = vector / magnitude * MoveSpeed * Time.deltaTime;
			Vector3 position2 = base.transform.position + vector2;
			position2.y = GameBootstrap.Hill(position2.x, position2.z);
			base.transform.position = position2;
			Face(position);
		}
		else if (job != null)
		{
			Face(position);
			WorkOn(job);
		}
		else if (!(capTarget != null))
		{
			if (hasBuild)
			{
				Face(position);
				Construct();
			}
			else
			{
				Face(position);
				HaulToOwner();
			}
		}
	}

	private void Idle()
	{
		Vector3 position = base.transform.position;
		position.y = GameBootstrap.Hill(position.x, position.z);
		base.transform.position = position;
	}

	private void Rethink()
	{
		Buildable buildable = null;
		Buildable buildable2 = null;
		float num = 4900f;
		float num2 = num;
		float num3 = num;
		Vector3 position = base.transform.position;
		Buildable.QueryNear(position, 70f, _allyBuf);
		for (int i = 0; i < _allyBuf.Count; i++)
		{
			Buildable buildable3 = _allyBuf[i];
			if (buildable3 == null || buildable3.IsTrap || buildable3.Building || buildable3.BeingMoved || buildable3.Team != 0)
			{
				continue;
			}
			float sqrMagnitude = (buildable3.transform.position - position).sqrMagnitude;
			if (!(sqrMagnitude > num))
			{
				if (buildable3.NeedsRepair && sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					buildable = buildable3;
				}
				else if (buildable3.CanUpgrade && sqrMagnitude < num3)
				{
					num3 = sqrMagnitude;
					buildable2 = buildable3;
				}
			}
		}
		hasBuild = false;
		capTarget = null;
		if (buildable != null)
		{
			job = buildable;
			return;
		}
		capTarget = NearestCapturable();
		Vector3 slot;
		if (capTarget != null)
		{
			job = null;
		}
		else if (FindBuildSlot(out slot))
		{
			job = null;
			hasBuild = true;
			buildTarget = slot;
		}
		else
		{
			job = buildable2;
			courier = job == null;
		}
	}

	private Refinery NearestCapturable()
	{
		Refinery result = null;
		float num = 8100f;
		Vector3 position = base.transform.position;
		foreach (Refinery item in Refinery.All)
		{
			if (!(item == null) && !item.Captured && item.NearZombies <= 0)
			{
				float sqrMagnitude = (item.transform.position - position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	private bool TryBaseCenter(out Vector3 center)
	{
		foreach (Dispenser item in Dispenser.All)
		{
			if (item != null && item.Critical)
			{
				center = item.transform.position;
				return true;
			}
		}
		foreach (Dispenser item2 in Dispenser.All)
		{
			if (item2 != null)
			{
				center = item2.transform.position;
				return true;
			}
		}
		if (GameBootstrap.HasBaseSpawn)
		{
			center = GameBootstrap.BaseSpawn;
			return true;
		}
		center = default(Vector3);
		return false;
	}

	private bool FindBuildSlot(out Vector3 slot)
	{
		slot = default(Vector3);
		if (!TryBaseCenter(out var center))
		{
			return false;
		}
		if (Time.time < nextBuild)
		{
			return false;
		}
		int num = 0;
		foreach (Buildable item in Buildable.All)
		{
			if (item != null && item.Type == 0 && item.Team == 0 && (item.transform.position - center).sqrMagnitude < 361f)
			{
				num++;
			}
		}
		if (num >= 8)
		{
			return false;
		}
		for (int i = 0; i < 8; i++)
		{
			float f = (float)i * MathF.PI * 2f / 8f;
			Vector3 vector = center + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 15f;
			vector.y = GameBootstrap.Hill(vector.x, vector.z);
			if (!SlotOccupied(vector))
			{
				slot = vector;
				return true;
			}
		}
		return false;
	}

	private static bool SlotOccupied(Vector3 s)
	{
		float num = 16f;
		foreach (Buildable item in Buildable.All)
		{
			if (item != null && item.Team == 0 && (item.transform.position - s).sqrMagnitude < num)
			{
				return true;
			}
		}
		return false;
	}

	private void Construct()
	{
		hasBuild = false;
		nextBuild = Time.time + 2.5f;
		if (!SlotOccupied(buildTarget))
		{
			Buildable.Create(0, buildTarget, Quaternion.identity, owner);
			Effects.Upgrade(buildTarget + Vector3.up * 0.7f);
		}
	}

	private void WorkOn(Buildable b)
	{
		if (b.NeedsRepair)
		{
			b.Repair(RepairRate * 0.4f);
			if (tool != null)
			{
				tool.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 20f) * 40f, 0f, 0f);
			}
		}
		else if (b.CanUpgrade)
		{
			b.Invest(InvestChunk);
		}
		else
		{
			job = null;
		}
	}

	private void HaulToOwner()
	{
		if (!(Time.time < nextHaul))
		{
			nextHaul = Time.time + 4f;
			owner.AddMetal(HaulMetal);
			owner.AddOil(HaulOil);
			Effects.Burst(base.transform.position + Vector3.up * 1f, new Color(0.4f, 0.9f, 1f), 12);
		}
	}

	private void TakeZombieContact()
	{
		Vector3 position = base.transform.position;
		float num = 2.89f;
		bool flag = false;
		foreach (Zombie item in Zombie.All)
		{
			if (item != null && item.team < 0 && (item.transform.position - position).sqrMagnitude < num)
			{
				flag = true;
				break;
			}
		}
		if (flag && Time.time >= nextHurt)
		{
			nextHurt = Time.time + 0.5f;
			health -= 8f;
			if (health <= 0f)
			{
				Effects.Burst(position + Vector3.up * 1f, new Color(0.9f, 0.3f, 0.2f), 18);
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}
	}

	private void Face(Vector3 worldPos)
	{
		Vector3 forward = worldPos - base.transform.position;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 10f * Time.deltaTime);
		}
	}
}
