using System;
using System.Collections;
using UnityEngine;

public class RocketArtillery : Buildable
{
	public const int IdleW = 25;

	public const int SalvoW = 160;

	private const int RaketV_Zalpe = 10;

	private const float MezhduRaketami = 0.18f;

	private float range = 220f;

	private float reload = 14f;

	private float blastR = 7f;

	private float dmg = 320f;

	private float nakrytie = 11f;

	private float next;

	public override bool IsTrap => false;

	public bool Zalp { get; private set; }

	protected override void Awake()
	{
		BuildCost = 420;
		MaxLevel = 3;
		UpgradeCost = 260;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 340f;
			range = 220f;
			reload = 14f;
			blastR = 7f;
			dmg = 320f;
			nakrytie = 11f;
			break;
		case 2:
			MaxHealth = 460f;
			range = 300f;
			reload = 10f;
			blastR = 8.5f;
			dmg = 430f;
			nakrytie = 13f;
			break;
		default:
			MaxHealth = 600f;
			range = 380f;
			reload = 7f;
			blastR = 10f;
			dmg = 560f;
			nakrytie = 15f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		next = Time.time + 2f;
	}

	protected override void BuildableTick()
	{
		if (!Zalp && !(Time.time < next))
		{
			if (SamoePlotnoe(out var cel) < 3)
			{
				next = Time.time + 0.5f;
				return;
			}
			next = Time.time + reload;
			if(SpendMetal(10)) StartCoroutine(Zalpom(cel));
		}
	}

	private IEnumerator Zalpom(Vector3 cel)
	{
		Zalp = true;
		Vector3 start = base.transform.position + Vector3.up * 2.2f;
		for (int i = 0; i < 10; i++)
		{
			if (this == null)
			{
				break;
			}
			float f = ((float)i * 360f / 10f + UnityEngine.Random.Range(-14f, 14f)) * (MathF.PI / 180f);
			float num = nakrytie * Mathf.Sqrt(UnityEngine.Random.Range(0.05f, 1f));
			Vector3 target = cel + new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f)) * num;
			target.y = GameBootstrap.Hill(target.x, target.z);
			Rocket.Launch(start, target, blastR, dmg);
			Effects.MuzzleFlash(start);
			yield return new WaitForSeconds(0.18f);
		}
		Zalp = false;
	}

	private int SamoePlotnoe(out Vector3 cel)
	{
		cel = base.transform.position;
		Vector3 position = base.transform.position;
		float num = range * range;
		float num2 = nakrytie * nakrytie;
		int num3 = 0;
		foreach (Zombie item in Zombie.All)
		{
			if (item == null || item.IsPuppet || (GameRoot.IsZvZ && item.team == Team))
			{
				continue;
			}
			Vector3 position2 = item.transform.position;
			if ((position2 - position).sqrMagnitude > num)
			{
				continue;
			}
			int num4 = 0;
			foreach (Zombie item2 in Zombie.All)
			{
				if (!(item2 == null) && !item2.IsPuppet && (!GameRoot.IsZvZ || item2.team != Team) && (item2.transform.position - position2).sqrMagnitude <= num2)
				{
					num4++;
				}
			}
			if (num4 > num3)
			{
				num3 = num4;
				cel = position2;
			}
		}
		return num3;
	}

	private static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 rot = default(Vector3), string name = null)
	{
		GameObject obj = GameObject.CreatePrimitive(t);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localScale = scale;
		gameObject.transform.localEulerAngles = rot;
		GameBootstrap.SetColor(gameObject, c);
		if (name != null)
		{
			gameObject.name = name;
		}
		return gameObject;
	}

	public static GameObject BuildModel(int level)
	{
		GameObject gameObject = new GameObject("RocketArtilleryModel");
		Transform parent = gameObject.transform;
		Color c = new Color(0.28f, 0.32f, 0.24f);
		Color c2 = new Color(0.09f, 0.1f, 0.09f);
		Color c3 = new Color(0.2f, 0.22f, 0.2f);
		Color c4 = new Color(0.75f, 0.22f, 0.12f);
		P(PrimitiveType.Cube, parent, new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 0.5f, 4.2f), c);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j++)
			{
				P(PrimitiveType.Cylinder, parent, new Vector3((float)i * 0.95f, 0.32f, (float)j * 1.45f), new Vector3(0.28f, 0.12f, 0.28f), c2, new Vector3(0f, 0f, 90f));
			}
		}
		P(PrimitiveType.Cube, parent, new Vector3(0f, 1f, 1.55f), new Vector3(1.6f, 0.6f, 1f), c2);
		Transform transform = new GameObject("Paket").transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, 1.35f, -0.9f);
		transform.localEulerAngles = new Vector3(-24f, 0f, 0f);
		for (int k = 0; k < 2; k++)
		{
			for (int l = 0; l < 5; l++)
			{
				float x = (float)(l - 2) * 0.32f;
				float y = (float)k * 0.34f;
				P(PrimitiveType.Cylinder, transform, new Vector3(x, y, 0f), new Vector3(0.13f, 1.15f, 0.13f), c3, new Vector3(90f, 0f, 0f));
				P(PrimitiveType.Cylinder, transform, new Vector3(x, y, 1.05f), new Vector3(0.1f, 0.12f, 0.1f), c4, new Vector3(90f, 0f, 0f));
			}
		}
		P(PrimitiveType.Cube, transform, new Vector3(0f, 0.17f, -0.9f), new Vector3(1.9f, 0.7f, 0.18f), c2);
		if (level >= 2)
		{
			P(PrimitiveType.Cube, parent, new Vector3(0f, 1.32f, 1.55f), new Vector3(1.2f, 0.12f, 0.7f), c4);
		}
		if (level >= 3)
		{
			P(PrimitiveType.Cylinder, parent, new Vector3(0.75f, 1.5f, 1.4f), new Vector3(0.08f, 0.5f, 0.08f), c2);
		}
		return gameObject;
	}
}
