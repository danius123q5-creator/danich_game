using System;
using System.Collections.Generic;
using UnityEngine;

public class MetalStorage : Buildable, IMetalSource
{
	public new static readonly List<MetalStorage> All = new List<MetalStorage>();

	public const float Cap = 3000f;

	private const float FillRate = 60f;

	private float stock;

	private float nextScan;

	private bool primaryAlive;

	private readonly List<IMetalSource> sources = new List<IMetalSource>();

	private float neKopitDo;

	public float Stock => stock;

	public bool MetalActive
	{
		get
		{
			if (!Building && !base.IsPuppet && stock > 0f)
			{
				return !primaryAlive;
			}
			return false;
		}
	}

	public Transform MetalTransform => base.transform;

	public override string ExtraLabel => Lang.T("руда ", "ore ") + Mathf.FloorToInt(stock) + "/" + 3000 + (primaryAlive ? Lang.T("\nкопит", "\nstoring") : ((stock > 0f) ? Lang.T("\nотдаёт", "\nsupplying") : Lang.T("\nпусто", "\nempty")));

	protected override void OnEnable()
	{
		base.OnEnable();
		MetalSources.Add(this);
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		MetalSources.Remove(this);
		All.Remove(this);
	}

	protected override void Awake()
	{
		BuildCost = 180;
		MaxLevel = 1;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 600f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + UnityEngine.Random.value * 0.2f;
			primaryAlive = false;
			Conveyor.CollectSources(base.transform.position, sources);
			for (int num = sources.Count - 1; num >= 0; num--)
			{
				if (sources[num] == this || sources[num] is MetalStorage)
				{
					sources.RemoveAt(num);
				}
				else
				{
					primaryAlive = true;
				}
			}
		}
		if (Time.time < neKopitDo || stock >= 3000f)
		{
			return;
		}
		float num2 = 60f * Time.deltaTime;
		foreach (IMetalSource source in sources)
		{
			if (num2 <= 0f || stock >= 3000f)
			{
				break;
			}
			if (source != null && source.MetalActive)
			{
				float num3 = source.DrawMetal(Mathf.Min(num2, 3000f - stock));
				stock += num3;
				num2 -= num3;
			}
		}
	}

	public float OtdajIgroku(float amount)
	{
		if (Building || base.IsPuppet || stock <= 0f || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, stock);
		stock -= num;
		neKopitDo = Time.time + 2f;
		return num;
	}

	public float DrawMetal(float amount)
	{
		if (!MetalActive || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, stock);
		stock -= num;
		return num;
	}

	public static GameObject BuildOilModel(int level)
	{
		GameObject gameObject = new GameObject("OilStorageModel");
		Transform parent = gameObject.transform;
		Color c = new Color(0.36f, 0.37f, 0.4f);
		Color c2 = new Color(0.9f, 0.5f, 0.12f);
		Color c3 = new Color(0.18f, 0.19f, 0.2f);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.15f, 0f), new Vector3(9f, 0.15f, 9f), c3);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 2.8f, 0f), new Vector3(8f, 2.5f, 8f), c);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 1.6f, 0f), new Vector3(8.06f, 0.14f, 8.06f), c2);
		P(PrimitiveType.Cylinder, parent, new Vector3(0f, 4f, 0f), new Vector3(8.06f, 0.14f, 8.06f), c2);
		P(PrimitiveType.Sphere, parent, new Vector3(0f, 5.3f, 0f), new Vector3(7.8f, 1.4f, 7.8f), c);
		P(PrimitiveType.Cube, parent, new Vector3(4.05f, 2.8f, 0f), new Vector3(0.12f, 5.4f, 0.6f), c3);
		for (int i = 0; i < 4; i++)
		{
			float f = (float)i * MathF.PI * 0.5f + MathF.PI / 4f;
			P(PrimitiveType.Cylinder, parent, new Vector3(Mathf.Cos(f) * 4.1f, 0.6f, Mathf.Sin(f) * 4.1f), new Vector3(0.6f, 0.35f, 0.6f), c3);
		}
		return gameObject;
	}

	public static GameObject BuildMetalModel(int level)
	{
		GameObject obj = new GameObject("MetalStorageModel");
		Transform parent = obj.transform;
		Color c = new Color(0.3f, 0.42f, 0.55f);
		Color c2 = new Color(0.18f, 0.19f, 0.2f);
		Color c3 = new Color(0.45f, 0.35f, 0.28f);
		P(PrimitiveType.Cube, parent, new Vector3(0f, 0.1f, 0f), new Vector3(3f, 0.2f, 3f), c2);
		P(PrimitiveType.Cube, parent, new Vector3(0f, 1.3f, 0f), new Vector3(2.6f, 2.2f, 2.6f), c);
		P(PrimitiveType.Cube, parent, new Vector3(0f, 2.45f, 0f), new Vector3(2.7f, 0.12f, 2.7f), c2);
		P(PrimitiveType.Sphere, parent, new Vector3(0f, 2.55f, 0f), new Vector3(2.1f, 0.6f, 2.1f), c3);
		P(PrimitiveType.Cube, parent, new Vector3(0f, 0.8f, 1.32f), new Vector3(1.2f, 1.2f, 0.06f), c2);
		return obj;
	}

	internal static GameObject P(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c)
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
		return obj;
	}
}
