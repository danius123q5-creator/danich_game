using System;
using System.Collections.Generic;
using UnityEngine;

public partial class OreMine : MonoBehaviour, IMetalSource
{
	public struct SaveState
	{
		public bool captured;

		public float ore;
	}

	public static readonly List<OreMine> All = new List<OreMine>();

	public static readonly List<SaveState> Pending = new List<SaveState>();

	public const float Zone = 10f;

	public const float CaptureTime = 4f;

	public const float OreCap = 400f;

	public const float ControlMax = 100f;

	public const int CaptureOilBonus = 300;

	private const float OreRate = 12f;

	private const float ControlRegen = 9f;

	private const float DrainPerZombie = 7f;

	private PlayerController player;

	private Transform drill;

	private Transform statusOrb;

	private Transform orePile;

	private float spin;

	public bool Captured { get; private set; }

	public float Capture { get; private set; }

	public float Control { get; private set; }

	public float Ore { get; private set; }

	public int NearZombies { get; private set; }

	public bool MetalActive => Captured;

	public Transform MetalTransform => base.transform;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
		Pending.Clear();
	}

	public void RestoreState(bool cap, float ore)
	{
		if (cap)
		{
			Captured = true;
			Capture = 4f;
			Control = 100f;
		}
		Ore = Mathf.Clamp(ore, 0f, 400f);
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		MetalSources.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
		MetalSources.Remove(this);
	}

	public static void SpawnAll()
	{
		float[] obj = new float[2] { 150f, 30f };
		float num = 78f;
		int num2 = 0;
		float[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			float f = array[i] * (MathF.PI / 180f);
			Mathf.Cos(f);
			Mathf.Sin(f);
			OreMine oreMine = Create(MapSites.LegacySite(3 + num2));
			if (oreMine != null && num2 < Pending.Count)
			{
				oreMine.RestoreState(Pending[num2].captured, Pending[num2].ore);
			}
			num2++;
		}
		foreach (Vector3 item in MapSites.Of(1))
		{
			OreMine oreMine2 = Create(item);
			if (oreMine2 != null && num2 < Pending.Count)
			{
				oreMine2.RestoreState(Pending[num2].captured, Pending[num2].ore);
			}
			num2++;
		}
		Pending.Clear();
	}

	public static OreMine Create(Vector3 groundPos)
	{
		GameObject gameObject = new GameObject("OreMine");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = groundPos;
		OreMine oreMine = gameObject.AddComponent<OreMine>();
		oreMine.Build();
		FieldGeometry.Prop(oreMine);
		return oreMine;
	}

	private void Build()
	{
		Color c = new Color(0.3f, 0.29f, 0.27f);
		Color c2 = new Color(0.17f, 0.16f, 0.15f);
		Color c3 = new Color(0.4f, 0.28f, 0.16f);
		Color c4 = new Color(0.34f, 0.35f, 0.38f);
		Color c5 = new Color(0.58f, 0.47f, 0.3f);
		Prim(PrimitiveType.Cylinder, base.transform, new Vector3(0f, 0.1f, 0f), new Vector3(8f, 0.1f, 8f), new Color(0.3f, 0.29f, 0.27f), collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(0f, 1.8f, -2.2f), new Vector3(6.5f, 3.6f, 2.4f), c, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(-2.4f, 2.6f, -1.6f), new Vector3(1.6f, 1.4f, 1.4f), c, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(0f, 1.1f, -1f), new Vector3(2f, 2.2f, 0.8f), c2, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(-1.2f, 1.2f, -0.9f), new Vector3(0.3f, 2.4f, 0.5f), c3, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(1.2f, 1.2f, -0.9f), new Vector3(0.3f, 2.4f, 0.5f), c3, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(0f, 2.4f, -0.9f), new Vector3(2.7f, 0.3f, 0.5f), c3, collider: false);
		Vector3 vector = new Vector3(0f, 6.6f, 0.4f);
		Beam(new Vector3(-1.3f, 0f, 1.6f), vector, 0.22f, c4);
		Beam(new Vector3(1.3f, 0f, 1.6f), vector, 0.22f, c4);
		Beam(new Vector3(-1.1f, 0f, -1f), vector, 0.22f, c4);
		Beam(new Vector3(1.1f, 0f, -1f), vector, 0.22f, c4);
		Beam(new Vector3(-1.3f, 3.2f, 1.6f), new Vector3(1.3f, 3.2f, 1.6f), 0.12f, c2);
		Beam(new Vector3(-1.2f, 2f, 0.3f), new Vector3(1.2f, 2f, 0.3f), 0.12f, c2);
		Beam(new Vector3(0f, 5.2f, -2.2f), vector, 0.16f, c4);
		Beam(new Vector3(-2.2f, 0f, -1.6f), new Vector3(0f, 5.2f, -2.2f), 0.14f, c2);
		Beam(new Vector3(2.2f, 0f, -1.6f), new Vector3(0f, 5.2f, -2.2f), 0.14f, c2);
		drill = Prim(c: new Color(0.5f, 0.5f, 0.55f), t: PrimitiveType.Cylinder, parent: base.transform, lp: vector + new Vector3(0f, 0.2f, 0f), ls: new Vector3(2.1f, 0.16f, 2.1f), collider: false, euler: new Vector3(90f, 0f, 0f)).transform;
		Prim(PrimitiveType.Cylinder, drill, Vector3.zero, new Vector3(1.15f, 1.05f, 1.15f), c2, collider: false);
		for (int i = 0; i < 6; i++)
		{
			Prim(PrimitiveType.Cube, drill, Vector3.zero, new Vector3(0.14f, 0.9f, 1.9f), new Color(0.4f, 0.4f, 0.44f), collider: false, new Vector3(0f, 0f, (float)i * 30f));
		}
		Prim(PrimitiveType.Cylinder, base.transform, vector + new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.22f, 0.5f), c2, collider: false, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cube, base.transform, new Vector3(0f, 1.2f, 0.4f), new Vector3(0.1f, 2.4f, 0.1f), c2, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(-3f, 0.9f, 2.4f), new Vector3(2.4f, 1.8f, 2f), c3, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(-3f, 2f, 2.4f), new Vector3(2.7f, 0.35f, 2.3f), c2, collider: false);
		Prim(PrimitiveType.Cylinder, base.transform, new Vector3(-3f, 0.9f, 3.5f), new Vector3(0.5f, 0.6f, 0.5f), c4, collider: false, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cube, base.transform, new Vector3(1.6f, 1.4f, 1.4f), new Vector3(0.7f, 0.25f, 2.2f), c3, collider: false).transform.localRotation = Quaternion.Euler(28f, -50f, 0f);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(2.9f, 0.18f, 0f), new Vector3(0.1f, 0.12f, 3f), c4, collider: false);
		Prim(PrimitiveType.Cube, base.transform, new Vector3(2.3f, 0.18f, 0f), new Vector3(0.1f, 0.12f, 3f), c4, collider: false);
		for (int j = -2; j <= 2; j++)
		{
			Prim(PrimitiveType.Cube, base.transform, new Vector3(2.6f, 0.12f, (float)j * 1.2f), new Vector3(1f, 0.1f, 0.18f), c3, collider: false);
		}
		GameObject gameObject = Prim(PrimitiveType.Cube, base.transform, new Vector3(2.6f, 0.55f, 0.8f), new Vector3(1.7f, 0.9f, 1.3f), c2, collider: true);
		orePile = Prim(PrimitiveType.Cube, gameObject.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.85f, 0.1f, 0.85f), c5, collider: false).transform;
		Prim(PrimitiveType.Sphere, base.transform, new Vector3(3.6f, 0.35f, 2.4f), new Vector3(1.6f, 0.7f, 1.6f), c5, collider: false);
		Prim(PrimitiveType.Sphere, base.transform, new Vector3(-1.2f, 0.3f, 3.4f), new Vector3(1.2f, 0.5f, 1.2f), c5, collider: false);
		statusOrb = Prim(PrimitiveType.Sphere, base.transform, vector + new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.8f, 0.8f), Color.grey, collider: false).transform;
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
		bool flag = player != null && !player.IsDead && (player.transform.position - position).sqrMagnitude <= 100f;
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
					Achievements.DefenseAward("base-mine");
					if (player != null)
					{
						player.AddMetal(GameManager.CaptureMetalReward());
						player.AddOil(300);
					}
					Effects.Upgrade(position + Vector3.up * 5f);
				}
			}
			else
			{
				Capture = Mathf.Max(0f, Capture - deltaTime * 0.6f);
			}
		}
		else
		{
			Ore = Mathf.Min(400f, Ore + 12f * GameRoot.IncomeMult * GameManager.ResourceWaveMult() * deltaTime);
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
			}
		}
		Animate(deltaTime);
	}

	private void Animate(float dt)
	{
		spin += dt * (Captured ? 160f : 25f);
		if (drill != null)
		{
			drill.localRotation = Quaternion.Euler(90f, 0f, spin);
		}
		if (orePile != null)
		{
			float num = Ore / 400f;
			orePile.localScale = new Vector3(0.85f, Mathf.Max(0.05f, num * 1.2f), 0.85f);
		}
		if (statusOrb != null)
		{
			Color c = ((!Captured) ? new Color(0.6f, 0.6f, 0.6f) : ((NearZombies > 0) ? new Color(1f, 0.45f, 0.15f) : new Color(0.3f, 1f, 0.4f)));
			GameBootstrap.SetColor(statusOrb.gameObject, c);
		}
	}

	public float DrawMetal(float amount)
	{
		if (!Captured || Ore <= 0f || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, Ore);
		Ore -= num;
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
