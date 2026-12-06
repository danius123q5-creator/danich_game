using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class LaserCannon : Buildable
{
	private enum St
	{
		Idle,
		Charge,
		Fire
	}

	public const int IdleW = 20;

	public const int ChargeW = 80;

	public const int FireW = 60;

	public const float ModelScale = 2.6f;

	private const float Range = 80f;

	private const float ChargeTime = 1.6f;

	private const float FireTime = 2.4f;

	private const float Dps = 650f;

	private St st;

	private float stEnd;

	private Zombie target;

	private float nextScan;

	private Transform head;

	private Transform lens;

	private Renderer[] coils;

	private Vector3 lensScale;

	private LineRenderer beam;

	private PowerConsumer pc;

	protected override void Awake()
	{
		BuildCost = 1400;
		MaxLevel = 1;
		BuildTime = 4f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 2600f;
		Health = MaxHealth;
	}

	protected override void Update()
	{
		if (!FieldLoad.Active)
		{
			base.Update();
			if (!Building && base.NoGridPower && st != St.Idle)
			{
				Go(St.Idle);
				DrawBeam(on: false);
			}
		}
	}

	private void SetDraw(int w)
	{
		if (pc == null)
		{
			pc = GetComponent<PowerConsumer>();
		}
		if (!(pc == null))
		{
			pc.Dynamic = true;
			pc.Draw = w;
		}
	}

	private void FindParts()
	{
		if (head != null)
		{
			return;
		}
		Transform[] componentsInChildren = GetComponentsInChildren<Transform>();
		foreach (Transform transform in componentsInChildren)
		{
			if (transform.name == "Head")
			{
				head = transform;
			}
			else if (transform.name == "Emitter")
			{
				lens = transform;
			}
		}
		if (lens != null)
		{
			lensScale = lens.localScale;
		}
		List<Renderer> list = new List<Renderer>();
		Renderer[] componentsInChildren2 = GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren2)
		{
			if (renderer.name == "Coil")
			{
				list.Add(renderer);
			}
		}
		coils = list.ToArray();
	}

	protected override void BuildableTick()
	{
		FindParts();
		if (!PowerGrid.Active)
		{
			FlagNoPower();
			Go(St.Idle);
			return;
		}
		if (Time.time >= nextScan || target == null)
		{
			nextScan = Time.time + 0.3f;
			if (target == null || !InRange(target))
			{
				target = Nearest();
			}
		}
		switch (st)
		{
		case St.Idle:
			SetDraw(20);
			if (target != null)
			{
				Go(St.Charge);
				stEnd = Time.time + 1.6f;
			}
			break;
		case St.Charge:
		{
			SetDraw(80);
			float num = 1f - Mathf.Clamp01((stEnd - Time.time) / 1.6f);
			if (lens != null)
			{
				lens.localScale = lensScale * (1f + num * 0.8f);
			}
			if (coils != null)
			{
				Renderer[] array = coils;
				foreach (Renderer renderer in array)
				{
					if (renderer != null)
					{
						renderer.enabled = Random.value < 0.35f + num * 0.5f;
					}
				}
			}
			if (target == null)
			{
				Go(St.Idle);
			}
			else if (Time.time >= stEnd)
			{
				Go(St.Fire);
				stEnd = Time.time + 2.4f;
				Effects.Zap(Muzzle());
			}
			break;
		}
		case St.Fire:
			SetDraw(60);
			if (target == null || !InRange(target))
			{
				target = Nearest();
			}
			if (target == null || Time.time >= stEnd)
			{
				Go((target != null) ? St.Charge : St.Idle);
				stEnd = Time.time + 1.6f;
			}
			else
			{
				target.TakeDamage(650f * Time.deltaTime, Lang.T("лазер", "laser"));
			}
			break;
		}
		if (head != null && target != null)
		{
			Vector3 forward = target.transform.position + Vector3.up * 1.1f - head.position;
			if (forward.sqrMagnitude > 0.01f)
			{
				head.rotation = Quaternion.RotateTowards(head.rotation, Quaternion.LookRotation(forward), 220f * Time.deltaTime);
			}
		}
		DrawBeam(st == St.Fire && target != null);
	}

	private void Go(St s)
	{
		st = s;
		if (s != St.Charge)
		{
			if (lens != null)
			{
				lens.localScale = lensScale;
			}
			if (coils != null)
			{
				Renderer[] array = coils;
				foreach (Renderer renderer in array)
				{
					if (renderer != null)
					{
						renderer.enabled = s == St.Fire;
					}
				}
			}
		}
		if (s == St.Idle)
		{
			SetDraw(20);
		}
	}

	private Vector3 Muzzle()
	{
		if (!(lens != null))
		{
			return base.transform.position + Vector3.up * 2.2f;
		}
		return lens.position;
	}

	private bool InRange(Zombie z)
	{
		if (z != null)
		{
			return (z.transform.position - base.transform.position).sqrMagnitude <= 6400f;
		}
		return false;
	}

	private Zombie Nearest()
	{
		Zombie result = null;
		float num = 6400f;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && (item.team < 0 || item.team != Team))
			{
				float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	private void DrawBeam(bool on)
	{
		if (!on)
		{
			if (beam != null)
			{
				beam.enabled = false;
			}
			return;
		}
		if (beam == null)
		{
			GameObject gameObject = new GameObject("LaserBeam");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			beam = gameObject.AddComponent<LineRenderer>();
			beam.useWorldSpace = true;
			beam.positionCount = 2;
			beam.shadowCastingMode = ShadowCastingMode.Off;
			beam.sharedMaterial = StreetLamp.Unlit(new Color(0.7f, 1f, 0.2f));
		}
		beam.enabled = true;
		float num = 0.16f + Mathf.Sin(Time.time * 60f) * 0.04f;
		beam.startWidth = num * 2.6f;
		beam.endWidth = num * 1.6f;
		beam.SetPosition(0, Muzzle());
		beam.SetPosition(1, target.transform.position + Vector3.up * 1.1f);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		if (beam != null)
		{
			beam.enabled = false;
		}
	}

	private static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default(Vector3), string name = null)
	{
		GameObject obj = GameObject.CreatePrimitive(t);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localScale = scale;
		gameObject.transform.localEulerAngles = euler;
		GameBootstrap.SetColor(gameObject, c);
		if (name != null)
		{
			gameObject.name = name;
		}
		return gameObject;
	}

	public static GameObject BuildModel(int level)
	{
		GameObject gameObject = new GameObject("LaserCannonModel");
		Transform parent = gameObject.transform;
		Color c = new Color(0.52f, 0.02f, 0.08f);
		Color c2 = new Color(0.05f, 0.05f, 0.06f);
		Color c3 = new Color(1f, 0.5f, 0.15f);
		Color c4 = new Color(1f, 0.68f, 0.8f);
		Color c5 = new Color(0.7f, 0.9f, 0.12f);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.12f, 0f), new Vector3(2.6f, 0.12f, 2.6f), c);
		P(PrimitiveType.Cube, parent, new Vector3(-1f, 0.5f, 0f), new Vector3(0.35f, 0.6f, 0.45f), c2);
		P(PrimitiveType.Cube, parent, new Vector3(1f, 0.55f, 0f), new Vector3(0.45f, 0.7f, 0.5f), c2);
		P(PrimitiveType.Cube, parent, new Vector3(-0.35f, 0.42f, -0.9f), new Vector3(0.3f, 0.45f, 0.3f), c2);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.12f, 0.9f), c3);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.85f, 0f), new Vector3(0.42f, 0.45f, 0.42f), c3);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 1.38f, 0f), new Vector3(0.8f, 0.1f, 0.8f), c3);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 4; j++)
			{
				P(PrimitiveType.Cube, parent, new Vector3((float)i * (0.42f + (float)(j % 2) * 0.12f), 0.55f + (float)j * 0.2f, 0f), new Vector3(0.06f, 0.24f, 0.06f), Color.white, new Vector3(0f, 0f, (float)i * ((j % 2 == 0) ? 30f : (-30f))), "Coil");
			}
		}
		Transform transform = new GameObject("Head").transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 1.62f, 0f);
		P(PrimitiveType.Cube, transform, new Vector3(0f, 0f, 0.7f), new Vector3(0.5f, 0.42f, 2.9f), c4);
		P(PrimitiveType.Cube, transform, new Vector3(0f, 0f, 0f), new Vector3(0.62f, 0.56f, 0.62f), c2);
		P(PrimitiveType.Cube, transform, new Vector3(-0.36f, 0f, 0f), new Vector3(0.1f, 0.5f, 0.5f), c3);
		P(PrimitiveType.Cube, transform, new Vector3(0.36f, 0f, 0f), new Vector3(0.1f, 0.5f, 0.5f), c3);
		P(PrimitiveType.Cube, transform, new Vector3(0f, 0.3f, 1.75f), new Vector3(0.36f, 0.2f, 0.4f), c2);
		P(PrimitiveType.Cube, transform, new Vector3(0f, 0f, 1.95f), new Vector3(0.42f, 0.36f, 0.28f), c2);
		P(PrimitiveType.Cylinder, transform, new Vector3(0f, 0f, 2.25f), new Vector3(0.22f, 0.18f, 0.22f), c5, new Vector3(90f, 0f, 0f), "Emitter").GetComponent<Renderer>().sharedMaterial = StreetLamp.Unlit(c5);
		gameObject.transform.localScale = Vector3.one * 2.6f;
		return gameObject;
	}
}
