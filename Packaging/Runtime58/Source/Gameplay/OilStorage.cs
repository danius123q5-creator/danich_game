using System.Collections.Generic;
using UnityEngine;

public class OilStorage : Buildable, IOilSource
{
	public new static readonly List<OilStorage> All = new List<OilStorage>();

	public const float Radius = 4f;

	public const float Cap = 8000f;

	private const float FillRate = 60f;

	private float stock;

	private float nextScan;

	private bool primaryAlive;

	private readonly List<IOilSource> sources = new List<IOilSource>();

	private float neKopitDo;

	public float Stock => stock;

	public bool OilActive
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

	public Transform OilTransform => base.transform;

	public override string ExtraLabel => Lang.T("нефть ", "oil ") + Mathf.FloorToInt(stock) + "/" + 8000 + (primaryAlive ? Lang.T("\nкопит", "\nstoring") : ((stock > 0f) ? Lang.T("\nотдаёт", "\nsupplying") : Lang.T("\nпусто", "\nempty")));

	protected override void OnEnable()
	{
		base.OnEnable();
		OilSources.Add(this);
		if (!base.IsPuppet && !All.Contains(this))
		{
			All.Add(this);
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		OilSources.Remove(this);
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

	protected override void OnDeath()
	{
		if (!base.IsPuppet)
		{
			bool flag = false;
			foreach (Zombie item in Zombie.All)
			{
				if (item != null && item.team < 0 && (item.transform.position - base.transform.position).sqrMagnitude < 144f)
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				ZombieArmor.Call(base.transform.position, Lang.T("Зомби разбили нефтехранилище", "Zombies wrecked the oil storage"));
			}
		}
		base.OnDeath();
	}

	private static bool IsPrimary(IOilSource s)
	{
		if (!(s is OilHub))
		{
			return !(s is OilStorage);
		}
		return false;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + Random.value * 0.2f;
			primaryAlive = false;
			OilPipe.CollectSources(base.transform.position, sources, this, 4f);
			for (int num = sources.Count - 1; num >= 0; num--)
			{
				if (!IsPrimary(sources[num]))
				{
					sources.RemoveAt(num);
				}
				else
				{
					primaryAlive = true;
				}
			}
		}
		if (Time.time < neKopitDo || stock >= 8000f)
		{
			return;
		}
		float num2 = 60f * Time.deltaTime;
		foreach (IOilSource source in sources)
		{
			if (num2 <= 0f || stock >= 8000f)
			{
				break;
			}
			if (source != null && source.OilActive)
			{
				float num3 = source.DrawOil(Mathf.Min(num2, 8000f - stock));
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

	public float DrawOil(float amount)
	{
		if (!OilActive || amount <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Min(amount, stock);
		stock -= num;
		return num;
	}
}
