using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Refinery : MonoBehaviour, IOilSource
{
	public struct SaveState
	{
		public bool captured;

		public float oil;
	}

	public static readonly List<Refinery> All = new List<Refinery>();

	public static readonly List<SaveState> Pending = new List<SaveState>();

	public const float Zone = 10f;

	public const float CaptureTime = 4f;

	public const float OilCap = 280f;

	public const float ControlMax = 100f;

	public const int CaptureOilBonus = 600;

	private const float OilRate = 13f;

	private const float ControlRegen = 9f;

	private const float DrainPerZombie = 7f;

	private const float CollectReach = 5.5f;

	private PlayerController player;

	private Transform nodder;

	private Transform statusOrb;

	private Transform oilFill;

	private Transform barrel;

	private float pumpPhase;

	public bool OilActive => Captured;

	public Transform OilTransform => base.transform;

	public bool Captured { get; private set; }

	public float Capture { get; private set; }

	public float Control { get; private set; }

	public float Oil { get; private set; }

	public int NearZombies { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
		Pending.Clear();
	}

	public void RestoreState(bool cap, float oil)
	{
		if (cap)
		{
			Captured = true;
			Capture = 4f;
			Control = 100f;
		}
		Oil = Mathf.Clamp(oil, 0f, 280f);
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		OilSources.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
		OilSources.Remove(this);
	}

	public static void SpawnAll()
	{
		float[] obj = new float[3] { 90f, 205f, 330f };
		float num = 72f;
		int num2 = 0;
		float[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			float f = array[i] * (MathF.PI / 180f);
			Mathf.Cos(f);
			Mathf.Sin(f);
			Refinery refinery = Create(MapSites.LegacySite(num2));
			if (refinery != null && num2 < Pending.Count)
			{
				refinery.RestoreState(Pending[num2].captured, Pending[num2].oil);
			}
			num2++;
		}
		foreach (Vector3 item in MapSites.Of(0))
		{
			Refinery refinery2 = Create(item);
			if (refinery2 != null && num2 < Pending.Count)
			{
				refinery2.RestoreState(Pending[num2].captured, Pending[num2].oil);
			}
			num2++;
		}
		Pending.Clear();
	}

	public static Refinery Create(Vector3 groundPos)
	{
		GameObject gameObject = new GameObject("Refinery");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = groundPos;
		Refinery refinery = gameObject.AddComponent<Refinery>();
		refinery.Build();
		FieldGeometry.Prop(refinery);
		return refinery;
	}

	private void Build()
	{
		Color c = new Color(0.32f, 0.33f, 0.36f);
		Color c2 = new Color(0.17f, 0.18f, 0.2f);
		Color c3 = new Color(0.45f, 0.32f, 0.18f);
		Color c4 = new Color(0.08f, 0.07f, 0.06f);
		Color c5 = new Color(0.2f, 0.24f, 0.22f);
		Prim(PrimitiveType.Cylinder, base.transform, new Vector3(0f, 0.1f, 0f), new Vector3(8f, 0.1f, 8f), new Color(0.33f, 0.33f, 0.31f), collider: false);
		float num = 13f;
		float num2 = 1.5f;
		float num3 = 0.5f;
		Vector3[] array = new Vector3[4]
		{
			new Vector3(0f - num2, 0f, 0f - num2),
			new Vector3(num2, 0f, 0f - num2),
			new Vector3(num2, 0f, num2),
			new Vector3(0f - num2, 0f, num2)
		};
		Vector3[] array2 = new Vector3[4]
		{
			new Vector3(0f - num3, num, 0f - num3),
			new Vector3(num3, num, 0f - num3),
			new Vector3(num3, num, num3),
			new Vector3(0f - num3, num, num3)
		};
		for (int i = 0; i < 4; i++)
		{
			Beam(array[i], array2[i], 0.18f, c);
		}
		int num4 = 6;
		for (int j = 1; j <= num4; j++)
		{
			float t = (float)(j - 1) / (float)num4;
			float t2 = (float)j / (float)num4;
			Vector3[] array3 = new Vector3[4];
			Vector3[] array4 = new Vector3[4];
			for (int k = 0; k < 4; k++)
			{
				array3[k] = Vector3.Lerp(array[k], array2[k], t);
				array4[k] = Vector3.Lerp(array[k], array2[k], t2);
			}
			for (int l = 0; l < 4; l++)
			{
				int num5 = (l + 1) % 4;
				Beam(array4[l], array4[num5], 0.1f, c2);
				Beam(array3[l], array4[num5], 0.08f, c2);
				Beam(array3[num5], array4[l], 0.08f, c2);
			}
		}
		Prim(PrimitiveType.Cube, base.transform, new Vector3(0f, num + 0.25f, 0f), new Vector3(1.3f, 0.5f, 1.3f), c2, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(0f, 1.3f, 0f), new Vector3(2.6f, 0.3f, 2.6f), c3, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(2.1f, 1f, 1.6f), new Vector3(1.6f, 1.8f, 1.4f), c3, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(3.6f, 0.9f, 0f), new Vector3(0.8f, 1.8f, 0.8f), c2, collider: false);
		GameObject gameObject = new GameObject("Nodder");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(3.6f, 1.9f, 0f);
		nodder = gameObject.transform;
		Prim(PrimitiveType.Cube, nodder, new Vector3(0f, 0f, 0f), new Vector3(3.6f, 0.3f, 0.3f), c, collider: false);
		Prim(PrimitiveType.Cube, nodder, new Vector3(1.8f, -0.25f, 0f), new Vector3(0.55f, 0.8f, 0.6f), c3, collider: false);
		Prim(PrimitiveType.Cylinder, nodder, new Vector3(-1.7f, -0.05f, 0f), new Vector3(0.9f, 0.3f, 0.9f), c2, collider: false, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, base.transform, new Vector3(-3.4f, 1f, -1.6f), new Vector3(2f, 1f, 2f), c5, collider: false);
		Prim(PrimitiveType.Cylinder, base.transform, new Vector3(-3.4f, 1f, 1.4f), new Vector3(1.6f, 1f, 1.6f), c5, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(-1.6f, 0.5f, 3f), new Vector3(0.25f, 0.25f, 3.2f), c, collider: false);
		GameObject gameObject2 = Prim(PrimitiveType.Cylinder, base.transform, new Vector3(-3.3f, 0.7f, 3f), new Vector3(1.5f, 0.7f, 1.5f), c3, collider: true);
		barrel = gameObject2.transform;
		oilFill = Prim(PrimitiveType.Cylinder, barrel, new Vector3(0f, 0f, 0f), new Vector3(0.8f, 0.01f, 0.8f), c4, collider: false).transform;
		statusOrb = Prim(PrimitiveType.Sphere, base.transform, new Vector3(0f, num + 0.7f, 0f), new Vector3(0.8f, 0.8f, 0.8f), Color.grey, collider: false).transform;
	}

	private void Beam(Vector3 a, Vector3 b, float thick, Color c)
	{
		Vector3 lp = (a + b) * 0.5f;
		Vector3 vector = b - a;
		float magnitude = vector.magnitude;
		GameObject gameObject = Prim(PrimitiveType.Cube, base.transform, lp, new Vector3(thick, magnitude, thick), c, collider: false);
		if (magnitude > 0.001f)
		{
			gameObject.transform.localRotation = Quaternion.FromToRotation(Vector3.up, vector.normalized);
		}
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		if (player == null)
		{
			player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		}
		int num = 0;
		Vector3 position = base.transform.position;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && item.team < 0 && (item.transform.position - position).sqrMagnitude <= 100f)
			{
				num++;
			}
		}
		NearZombies = num;
		bool flag = (player != null && !player.IsDead && (player.transform.position - position).sqrMagnitude <= 100f) || AllyPawn.AnyInZone(position, 10f);
		if (!Captured)
		{
			if (flag && num == 0)
			{
				Capture += deltaTime;
				if (Capture >= 4f)
				{
					Captured = true;
					Capture = 4f;
					Control = 100f;
					Achievements.DefenseAward("base-oil");
					if (player != null)
					{
						player.AddMetal(GameManager.CaptureMetalReward());
						player.AddOil(600);
					}
					Effects.Upgrade(position + Vector3.up * 6f);
				}
			}
			else
			{
				Capture = Mathf.Max(0f, Capture - deltaTime * 0.6f);
			}
		}
		else
		{
			Oil = Mathf.Min(280f, Oil + 13f * GameRoot.IncomeMult * GameManager.ResourceWaveMult() * deltaTime);
			if (num > 0)
			{
				Control -= 7f * (float)Mathf.Min(num, 6) * deltaTime;
			}
			else
			{
				Control = Mathf.Min(100f, Control + 9f * deltaTime);
			}
			if (Control <= 0f)
			{
				Captured = false;
				Control = 0f;
				Capture = 0f;
				Effects.AirBlast(position + Vector3.up * 1f, 8f);
				ZombieArmor.Call(position, Lang.T("Зомби захватили НПЗ", "Zombies took the refinery"));
			}
		}
		Animate(deltaTime);
	}

	private void Animate(float dt)
	{
		pumpPhase += dt * (Captured ? 2.2f : 0.4f);
		if (nodder != null)
		{
			nodder.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(pumpPhase) * 14f);
		}
		if (oilFill != null)
		{
			float num = Oil / 280f;
			oilFill.localScale = new Vector3(0.8f, Mathf.Max(0.01f, num), 0.8f);
			oilFill.localPosition = new Vector3(0f, -0.5f + num * 0.5f, 0f);
		}
		if (statusOrb != null)
		{
			Color c = ((!Captured) ? new Color(0.6f, 0.6f, 0.6f) : ((NearZombies > 0) ? new Color(1f, 0.45f, 0.15f) : new Color(0.3f, 1f, 0.4f)));
			GameBootstrap.SetColor(statusOrb.gameObject, c);
			float num2 = 0.7f + ((Captured && NearZombies > 0) ? (Mathf.Abs(Mathf.Sin(pumpPhase * 3f)) * 0.25f) : 0f);
			statusOrb.localScale = new Vector3(num2, num2, num2);
		}
	}

	public void CollectOil(PlayerController pc)
	{
		if (pc == null || (barrel != null && (pc.transform.position - barrel.position).sqrMagnitude > 30.25f))
		{
			return;
		}
		if (!Captured)
		{
			Effects.Burst(base.transform.position + Vector3.up * 6f, new Color(1f, 0.5f, 0.2f), 4);
			return;
		}
		int b = PlayerController.OilMax - pc.Oil;
		int num = Mathf.Min(Mathf.FloorToInt(Oil), b);
		if (num > 0)
		{
			pc.AddOil(num);
			Oil -= num;
			Effects.Burst(barrel.position + Vector3.up * 0.8f, new Color(0.1f, 0.09f, 0.08f), 8);
		}
	}

	public float DrawOil(float amount)
	{
		if (!Captured || Oil <= 0f || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, Oil);
		Oil -= num;
		return num;
	}

	private GameObject Prim(PrimitiveType t, Transform parent, Vector3 lp, Vector3 ls, Color c, bool collider, Vector3 euler = default(Vector3))
	{
		GameObject obj = GameObject.CreatePrimitive(t);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		if (!collider)
		{
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		}
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = lp;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localScale = ls;
		GameBootstrap.SetColor(gameObject, c);
		return gameObject;
	}
}
