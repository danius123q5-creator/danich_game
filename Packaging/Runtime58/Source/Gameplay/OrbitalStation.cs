using System;
using System.Collections.Generic;
using UnityEngine;

public class OrbitalStation : Buildable
{
	private enum Mode
	{
		Single,
		Burn,
		Prism
	}

	private const int ShotCost = 12;

	private Mode mode;

	private Transform station;

	private float restUntil;

	private float phaseEnd;

	private float fireTimer;

	private float dmgTimer;

	private int shotsLeft;

	private float prismAngle;

	private Vector3 burnPoint;

	private bool burnReady;

	private readonly LineRenderer[] beams = new LineRenderer[3];

	private Material beamMat;

	public override int FundingRequired => 0;

	public override int OilRequired => 500;

	public override bool ReserveIsOil => true;

	public override int ReserveMax => 450;

	protected override void Awake()
	{
		BuildCost = 200;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 600f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (station == null)
		{
			BuildStation();
		}
		if (Time.time < restUntil || !AnyTarget())
		{
			HideBeams();
			return;
		}
		switch (mode)
		{
		case Mode.Single:
			TickSingle();
			break;
		case Mode.Burn:
			TickBurn();
			break;
		default:
			TickPrism();
			break;
		}
	}

	private void TickSingle()
	{
		fireTimer -= Time.deltaTime;
		if (fireTimer > 0f)
		{
			return;
		}
		fireTimer = 0.45f;
		Zombie zombie = Nearest(base.transform.position);
		if (zombie == null)
		{
			NextMode();
			return;
		}
		if (!SpendMetal(12))
		{
			HideBeams();
			return;
		}
		Vector3 vector = zombie.transform.position + Vector3.up * 1f;
		Effects.Laser(station.position, vector, new Color(1f, 0.25f, 0.2f));
		Effects.AirBlast(vector, 9f);
		Scorch(vector, 6.5f, 160f);
		if (--shotsLeft <= 0)
		{
			NextMode();
		}
	}

	private void TickBurn()
	{
		if (Time.time >= phaseEnd)
		{
			NextMode();
			return;
		}
		Zombie zombie = Nearest(burnReady ? burnPoint : base.transform.position);
		if (zombie == null)
		{
			NextMode();
			return;
		}
		Vector3 target = zombie.transform.position + Vector3.up * 1f;
		if (!burnReady)
		{
			burnPoint = target;
			burnReady = true;
		}
		burnPoint = Vector3.MoveTowards(burnPoint, target, 26f * Time.deltaTime);
		SetBeam(0, station.position, burnPoint, new Color(1f, 0.5f, 0.12f), 0.9f);
		dmgTimer -= Time.deltaTime;
		if (dmgTimer <= 0f)
		{
			dmgTimer = 0.12f;
			if (!SpendMetal(4))
			{
				HideBeams();
				return;
			}
			Scorch(burnPoint, 4.5f, 110f);
			Effects.Burst(burnPoint, new Color(1f, 0.6f, 0.2f), 6);
		}
	}

	private void TickPrism()
	{
		if (Time.time >= phaseEnd)
		{
			NextMode();
			return;
		}
		prismAngle += 130f * Time.deltaTime;
		Vector3[] array = new Vector3[3];
		for (int i = 0; i < 3; i++)
		{
			float f = (prismAngle + (float)i * 120f) * (MathF.PI / 180f);
			Vector3 vector = base.transform.position + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 8.5f;
			vector.y = GameBootstrap.Hill(vector.x, vector.z) + 0.5f;
			array[i] = vector;
			SetBeam(i, station.position, vector, new Color(0.55f, 0.4f, 1f), 0.8f);
		}
		dmgTimer -= Time.deltaTime;
		if (!(dmgTimer <= 0f))
		{
			return;
		}
		dmgTimer = 0.12f;
		if (!SpendMetal(5))
		{
			HideBeams();
			return;
		}
		for (int j = 0; j < 3; j++)
		{
			Scorch(array[j], 3.6f, 70f);
			Effects.Burst(array[j], new Color(0.7f, 0.5f, 1f), 4);
		}
	}

	private void NextMode()
	{
		HideBeams();
		mode = ((mode == Mode.Single) ? Mode.Burn : ((mode == Mode.Burn) ? Mode.Prism : Mode.Single));
		restUntil = Time.time + 0.8f;
		StartMode();
	}

	private void StartMode()
	{
		dmgTimer = 0f;
		if (mode == Mode.Single)
		{
			shotsLeft = 4;
			fireTimer = 0f;
		}
		else
		{
			phaseEnd = restUntil + 4.5f;
			burnReady = false;
			prismAngle = 0f;
		}
	}

	private bool AnyTarget()
	{
		foreach (Zombie item in Zombie.All)
		{
			if (item != null && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team))
			{
				return true;
			}
		}
		return false;
	}

	private Zombie Nearest(Vector3 from)
	{
		Zombie result = null;
		float num = float.MaxValue;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team))
			{
				float sqrMagnitude = (item.transform.position - from).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}

	private void Scorch(Vector3 at, float radius, float dmg)
	{
		float num = radius * radius;
		foreach (Zombie item in new List<Zombie>(Zombie.All))
		{
			if (!(item == null) && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team) && (item.transform.position - at).sqrMagnitude <= num)
			{
				item.TakeDamage(dmg);
			}
		}
	}

	private LineRenderer Beam(int i)
	{
		if (beams[i] == null)
		{
			GameObject obj = new GameObject("OrbBeam" + i);
			obj.transform.SetParent(station, worldPositionStays: false);
			LineRenderer lineRenderer = obj.AddComponent<LineRenderer>();
			if (beamMat == null)
			{
				beamMat = new Material(GameBootstrap.LineShader());
			}
			lineRenderer.sharedMaterial = beamMat;
			lineRenderer.useWorldSpace = true;
			lineRenderer.positionCount = 2;
			lineRenderer.numCapVertices = 2;
			lineRenderer.enabled = false;
			beams[i] = lineRenderer;
		}
		return beams[i];
	}

	private void SetBeam(int i, Vector3 from, Vector3 to, Color c, float w)
	{
		LineRenderer lineRenderer = Beam(i);
		lineRenderer.enabled = true;
		Color startColor = (lineRenderer.endColor = c);
		lineRenderer.startColor = startColor;
		lineRenderer.startWidth = w * 0.6f;
		lineRenderer.endWidth = w;
		lineRenderer.SetPosition(0, from);
		lineRenderer.SetPosition(1, to);
	}

	private void HideBeams()
	{
		for (int i = 0; i < beams.Length; i++)
		{
			if (beams[i] != null)
			{
				beams[i].enabled = false;
			}
		}
	}

	private void BuildStation()
	{
		station = new GameObject("OrbitalStation").transform;
		if (GameBootstrap.World != null)
		{
			station.SetParent(GameBootstrap.World);
		}
		station.position = base.transform.position + Vector3.up * 130f;
		Color c = new Color(0.6f, 0.62f, 0.66f);
		Color c2 = new Color(0.15f, 0.25f, 0.45f);
		Color c3 = new Color(1f, 0.3f, 0.25f);
		SP(PrimitiveType.Cube, Vector3.zero, new Vector3(2.4f, 1.4f, 2.4f), c);
		SP(PrimitiveType.Cube, new Vector3(-4.2f, 0f, 0f), new Vector3(5f, 0.1f, 2.6f), c2);
		SP(PrimitiveType.Cube, new Vector3(4.2f, 0f, 0f), new Vector3(5f, 0.1f, 2.6f), c2);
		SP(PrimitiveType.Cylinder, new Vector3(0f, -1.1f, 0f), new Vector3(0.7f, 0.7f, 0.7f), c3);
		if (base.Reserve <= 0)
		{
			base.Reserve = 600;
		}
		StartMode();
	}

	private void SP(PrimitiveType t, Vector3 pos, Vector3 scale, Color c)
	{
		GameObject obj = GameObject.CreatePrimitive(t);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(station, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
	}

	private void OnDestroy()
	{
		if (station != null)
		{
			UnityEngine.Object.Destroy(station.gameObject);
		}
	}

	public void Crash(float delay)
	{
		if (!(station == null))
		{
			Transform transform = station;
			station = null;
			FallingStation fallingStation = transform.gameObject.AddComponent<FallingStation>();
			fallingStation.delay = delay;
			fallingStation.groundY = GameBootstrap.Hill(transform.position.x, transform.position.z);
		}
	}
}
