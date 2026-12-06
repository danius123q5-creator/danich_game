using System.Collections.Generic;
using UnityEngine;

public class OilHub : Buildable, IOilSource
{
	private const float TankCap = 500f;

	private const float PullRate = 60f;

	private const float Radius = 6f;

	private const float Tick = 0.5f;

	private const int GiveAmount = 45;

	private float stock;

	private float nextScan;

	private float nextGive;

	private readonly List<IOilSource> sources = new List<IOilSource>();

	public float TankFrac => stock / 500f;

	public bool Supplied { get; private set; }

	public bool OilActive
	{
		get
		{
			if (!Building)
			{
				return stock > 0f;
			}
			return false;
		}
	}

	public Transform OilTransform => base.transform;

	protected override void OnEnable()
	{
		base.OnEnable();
		OilSources.Add(this);
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		OilSources.Remove(this);
	}

	protected override void Awake()
	{
		BuildCost = 180;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 300f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + Random.value * 0.2f;
			OilPipe.CollectSources(base.transform.position, sources, this);
		}
		Supplied = sources.Count > 0;
		if (stock < 500f)
		{
			foreach (IOilSource source in sources)
			{
				if (source != null && source.OilActive)
				{
					stock += source.DrawOil(Mathf.Min(60f * Time.deltaTime, 500f - stock));
					if (stock >= 500f)
					{
						break;
					}
				}
			}
		}
		if (Time.time < nextGive)
		{
			return;
		}
		nextGive = Time.time + 0.5f;
		if (stock < 1f)
		{
			return;
		}
		float num = 1f + (float)Mathf.Min(OilPipe.LiveCount(), 25) * 0.1f;
		foreach (PlayerController item in PlayerController.All)
		{
			if (!item.IsDead && !((item.transform.position - base.transform.position).sqrMagnitude > 36f))
			{
				int a = Mathf.Min(Mathf.RoundToInt(45f * num), Mathf.FloorToInt(stock));
				a = Mathf.Min(a, PlayerController.OilMax - item.Oil);
				if (a > 0)
				{
					item.AddOil(a);
					stock -= a;
					Effects.Burst(base.transform.position + Vector3.up * 1.6f, new Color(1f, 0.8f, 0.3f), 3);
				}
			}
		}
	}

	public float DrawOil(float amount)
	{
		if (stock <= 0f || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, stock);
		stock -= num;
		return num;
	}
}
