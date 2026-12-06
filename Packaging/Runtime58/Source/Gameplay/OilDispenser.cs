using System.Collections.Generic;
using UnityEngine;

public class OilDispenser : Buildable
{
	public const int BuildType = 63;
    internal float StoredOil => stock;
    internal void RestoreStock(float value)
    {
        if (!float.IsNaN(value) && !float.IsInfinity(value)) stock = Mathf.Clamp(value, 0f, TankCap);
    }

    private const float Radius = 5f;

	private const float Tick = 0.5f;

	private const int GiveAmount = 25;

	private const float PullRate = 35f;

	private const float TankCap = 250f;

	private float stock;

	private float nextGive;

	private float nextScan;

	private readonly List<IOilSource> sources = new List<IOilSource>();

	private readonly List<OilStorage> hranilishcha = new List<OilStorage>();

	public float TankFrac => stock / 250f;

	public bool Supplied { get; private set; }

	protected override void Awake()
	{
		BuildCost = 150;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 260f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + Random.value * 0.2f;
			OilPipe.CollectSources(base.transform.position, sources);
		}
		Supplied = sources.Count > 0;
		float num = 1f + (float)Mathf.Min(OilPipe.LiveCount(), 25) * 0.08f;
		float num2 = 35f * num * Time.deltaTime;
		foreach (IOilSource source in sources)
		{
			if (stock >= 250f || num2 <= 0f)
			{
				break;
			}
			if (source != null && source.OilActive)
			{
				float num3 = source.DrawOil(Mathf.Min(num2, 250f - stock));
				stock += num3;
				num2 -= num3;
			}
		}
		if (Time.time < nextGive)
		{
			return;
		}
		nextGive = Time.time + 0.5f;
		foreach (PlayerController item in PlayerController.All)
		{
			if (item == null || item.IsDead || (item.transform.position - base.transform.position).sqrMagnitude > 25f)
			{
				continue;
			}
			int num4 = PlayerController.OilMax - item.Oil;
			if (num4 <= 0)
			{
				continue;
			}
			int num5 = 0;
			OilPipe.CollectStorages(base.transform.position, hranilishcha);
			foreach (OilStorage item2 in hranilishcha)
			{
				if (num4 <= 0)
				{
					break;
				}
				if (!(item2 == null))
				{
					int num6 = Mathf.FloorToInt(item2.OtdajIgroku(num4));
					if (num6 > 0)
					{
						item.AddOil(num6);
						num4 -= num6;
						num5 += num6;
					}
				}
			}
			if (num4 > 0 && stock >= 1f)
			{
				int a = Mathf.Min(Mathf.RoundToInt(25f * num), Mathf.FloorToInt(stock));
				a = Mathf.Min(a, num4);
				if (a > 0)
				{
					item.AddOil(a);
					stock -= a;
					num4 -= a;
					num5 += a;
				}
			}
			if (num5 > 0)
			{
				Effects.Burst(base.transform.position + Vector3.up * 1.4f, new Color(1f, 0.8f, 0.3f), 3);
			}
		}
	}
}
