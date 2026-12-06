using System.Collections.Generic;
using UnityEngine;

public class ZombieArmor : MonoBehaviour
{
	public static readonly List<ZombieArmor> All = new List<ZombieArmor>();

	private const float StopDist = 32f;

	private const float FireRange = 46f;

	private const float FireEvery = 3.5f;

	private const float Blast = 3.5f;

	private const float Speed = 3.2f;

	private const float LifeTime = 300f;

	private static float lastCall = -999f;

	private Zombie z;

	private Transform turret;

	private Transform barrel;

	private Buildable target;

	private float nextFire;

	private float nextPick;

	private float born;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
		lastCall = -999f;
	}

	private void OnEnable()
	{
		All.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	public static void Call(Vector3 site, string why)
	{
		if (GameRoot.IsPvp || GameRoot.IsTutorial || GameRoot.IsZvZ)
		{
			return;
		}
		LanManager instance = LanManager.Instance;
		if ((instance != null && instance.Active && !instance.IsHost) || Time.time - lastCall < 60f || All.Count >= 2)
		{
			return;
		}
		Dispenser dispenser = BaseSiege.Core();
		Vector3 vector = ((dispenser != null) ? dispenser.transform.position : Vector3.zero);
		Vector3 vector2 = site - vector;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 1f)
		{
			vector2 = Vector3.forward;
		}
		vector2.Normalize();
		float num = 230f;
		for (int i = 0; i < 30; i++)
		{
			Vector3 vector3 = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * vector2;
			Vector3 vector4 = site + vector3 * Random.Range(60f, 90f);
			vector4.x = Mathf.Clamp(vector4.x, 0f - num, num);
			vector4.z = Mathf.Clamp(vector4.z, 0f - num, num);
			if (MapSites.Land(vector4.x, vector4.z, 4f))
			{
				vector4.y = GameBootstrap.Hill(vector4.x, vector4.z);
				Zombie.Create(vector4, Zombie.Kind.Armor);
				lastCall = Time.time;
				PlayerController me = PlayerController.Me;
				if (me != null)
				{
					me.Hint(why + Lang.T(" — зомби вызвали ТАНК! Он бьёт по стенам.", " — the zombies called a TANK! It shells your walls."), 7f);
				}
				Effects.AirBlast(vector4 + Vector3.up, 6f);
				break;
			}
		}
	}

	private void Start()
	{
		z = GetComponent<Zombie>();
		born = Time.time;
		turret = base.transform.Find("ZombieTankModel/Turret");
		barrel = ((turret != null) ? turret.Find("Barrel") : null);
	}

	private void Update()
	{
		if (z == null || z.IsPuppet)
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		if (Time.time - born > 300f)
		{
			Effects.Explosion(base.transform.position + Vector3.up);
			Object.Destroy(base.gameObject);
			return;
		}
		if (Time.time >= nextPick)
		{
			nextPick = Time.time + 1f;
			target = PickTarget();
		}
		Vector3 position = base.transform.position;
		Vector3 forward = ((target != null) ? target.transform.position : GoalFallback()) - position;
		forward.y = 0f;
		float magnitude = forward.magnitude;
		if (forward.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.RotateTowards(base.transform.rotation, Quaternion.LookRotation(forward), 40f * deltaTime);
		}
		if (magnitude > 32f && !z.IsFrozenForArmor)
		{
			Vector3 vector = base.transform.forward * 3.2f * z.SlowMulForArmor * deltaTime;
			Vector3 position2 = position + vector;
			position2.y = GameBootstrap.Hill(position2.x, position2.z);
			base.transform.position = position2;
		}
		else
		{
			base.transform.position = new Vector3(position.x, GameBootstrap.Hill(position.x, position.z), position.z);
		}
		if (turret != null && target != null)
		{
			Vector3 forward2 = target.transform.position - turret.position;
			forward2.y = 0f;
			if (forward2.sqrMagnitude > 0.01f)
			{
				turret.rotation = Quaternion.RotateTowards(turret.rotation, Quaternion.LookRotation(forward2), 60f * deltaTime);
			}
		}
		if (target != null && magnitude <= 46f && Time.time >= nextFire)
		{
			nextFire = Time.time + 3.5f;
			Vector3 obj = ((barrel != null) ? (barrel.position + barrel.forward * 1.6f) : (position + Vector3.up * 2.4f));
			Vector3 to = target.transform.position + Vector3.up * 1f;
			TankShell.Fire(obj, to, 3.5f, ShellDamage());
			Effects.GunShot(obj);
			Effects.Burst(obj, new Color(1f, 0.75f, 0.3f), 8);
		}
	}

	private static float ShellDamage()
	{
		int num = ((!(GameManager.Instance != null)) ? 1 : GameManager.Instance.WaveNumber);
		return 350f * (1f + 0.03f * (float)Mathf.Max(0, num - 1));
	}

	private Vector3 GoalFallback()
	{
		Dispenser dispenser = BaseSiege.Core();
		if (dispenser != null)
		{
			return dispenser.transform.position;
		}
		PlayerController me = PlayerController.Me;
		if (!(me != null))
		{
			return Vector3.zero;
		}
		return me.transform.position;
	}

	private static bool IsWall(int t)
	{
		if (t != 3 && t != 4 && t != 16 && t != 17 && t != 42 && t != 43)
		{
			return t == 44;
		}
		return true;
	}

	private Buildable PickTarget()
	{
		Vector3 position = base.transform.position;
		Buildable buildable = null;
		Buildable result = null;
		float num = 2962.4f;
		float num2 = float.MaxValue;
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.IsPuppet)
			{
				float sqrMagnitude = (item.transform.position - position).sqrMagnitude;
				if (sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					result = item;
				}
				if (IsWall(item.Type) && sqrMagnitude < num)
				{
					num = sqrMagnitude;
					buildable = item;
				}
			}
		}
		if (!(buildable != null))
		{
			return result;
		}
		return buildable;
	}

	public static GameObject BuildModel()
	{
		GameObject gameObject = new GameObject("ZombieTankModel");
		Transform parent = gameObject.transform;
		Color c = new Color(0.27f, 0.31f, 0.2f);
		Color c2 = new Color(0.14f, 0.15f, 0.12f);
		Color c3 = new Color(0.42f, 0.25f, 0.14f);
		Color c4 = new Color(0.45f, 0.6f, 0.35f);
		MetalStorage.P(PrimitiveType.Cube, parent, new Vector3(0f, 0.9f, 0f), new Vector3(3.2f, 1.1f, 5.2f), c);
		MetalStorage.P(PrimitiveType.Cube, parent, new Vector3(-1.75f, 0.55f, 0f), new Vector3(0.7f, 1f, 5.6f), c2);
		MetalStorage.P(PrimitiveType.Cube, parent, new Vector3(1.75f, 0.55f, 0f), new Vector3(0.7f, 1f, 5.6f), c2);
		for (int i = -2; i <= 2; i++)
		{
			MetalStorage.P(PrimitiveType.Cylinder, parent, new Vector3(-1.75f, 0.45f, (float)i * 1.1f), new Vector3(0.8f, 0.4f, 0.8f), c3).transform.localEulerAngles = new Vector3(0f, 0f, 90f);
			MetalStorage.P(PrimitiveType.Cylinder, parent, new Vector3(1.75f, 0.45f, (float)i * 1.1f), new Vector3(0.8f, 0.4f, 0.8f), c3).transform.localEulerAngles = new Vector3(0f, 0f, 90f);
		}
		MetalStorage.P(PrimitiveType.Cube, parent, new Vector3(0.9f, 1.55f, -1.9f), new Vector3(0.9f, 0.3f, 1.1f), c3);
		Transform transform = new GameObject("Turret").transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 1.9f, -0.2f);
		MetalStorage.P(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(2.3f, 0.45f, 2.3f), c);
		MetalStorage.P(PrimitiveType.Sphere, transform, new Vector3(0f, 0.55f, -0.3f), new Vector3(0.7f, 0.7f, 0.7f), c4);
		Transform transform2 = new GameObject("Barrel").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 0.1f, 1.2f);
		MetalStorage.P(PrimitiveType.Cylinder, transform2, new Vector3(0f, 0f, 1.3f), new Vector3(0.28f, 1.35f, 0.28f), c2).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
		return gameObject;
	}
}
