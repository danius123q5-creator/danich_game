using System.Collections.Generic;
using UnityEngine;

public class OreHub : Buildable
{
	private const float TankCap = 700f;

	private const float PullRate = 80f;

	private const float Radius = 6f;

	private const float Tick = 0.5f;

	private const int GiveAmount = 60;

	private float stock;

	private float nextScan;

	private float nextGive;

	private readonly List<IMetalSource> sources = new List<IMetalSource>();

	public bool Supplied { get; private set; }

	public float TankFrac => stock / 700f;

	public string Prichina => MetalVat.Explain(base.transform.position, 6f, sources.Count, stock, Building);

	protected override void Awake()
	{
		BuildCost = 250;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 320f;
		Health = MaxHealth;
	}

	private static float WaveBoost()
	{
		GameManager instance = GameManager.Instance;
		return ((instance != null && instance.WaveNumber > 8) ? (1f + (float)(instance.WaveNumber - 8) * 0.15f) : 1f) * GameRoot.IncomeMult;
	}

	protected override void BuildableTick()
	{
		float num = WaveBoost() * (1f + (float)Mathf.Min(Conveyor.LiveCount(), 25) * 0.1f);
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + Random.value * 0.2f;
			Conveyor.CollectSources(base.transform.position, sources);
		}
		Supplied = sources.Count > 0;
		if (stock < 700f)
		{
			foreach (IMetalSource source in sources)
			{
				if (source != null && source.MetalActive)
				{
					stock += source.DrawMetal(Mathf.Min(80f * num * Time.deltaTime, 700f - stock));
					if (stock >= 700f)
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
		if (!Supplied || stock < 1f)
		{
			return;
		}
		foreach (PlayerController item in PlayerController.All)
		{
			if (!item.IsDead && !((item.transform.position - base.transform.position).sqrMagnitude > 36f))
			{
				int a = Mathf.Min(Mathf.RoundToInt(60f * num), Mathf.FloorToInt(stock));
				a = Mathf.Min(a, PlayerController.MetalMax - item.Metal);
				if (a > 0)
				{
					item.AddMetal(a);
					stock -= a;
					Effects.Burst(base.transform.position + Vector3.up * 1.6f, new Color(0.7f, 0.8f, 1f), 3);
				}
			}
		}
	}
}
