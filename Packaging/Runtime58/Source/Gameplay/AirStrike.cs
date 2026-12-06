using System;
using System.Collections.Generic;
using UnityEngine;

public class AirStrike : Buildable
{
	private const float ScanRange = 90f;

	private int strikeCost = 120;

	private float interval = 5f;

	private float blastRadius = 7f;

	private float blastDamage = 300f;

	private int bombs = 6;

	private float next;

	public static Vector3 Designated;

	public static float DesignatedUntil = -999f;

	public override int FundingRequired => 0;

	public override int OilRequired => 600;

	public override bool ReserveIsOil => true;

	public override bool AutoOilFuel => false;

	public override int ReserveMax => 500;

	public static bool HasDesignation => Time.time < DesignatedUntil;

	public static void Designate(Vector3 p, float seconds = 12f)
	{
		Designated = p;
		DesignatedUntil = Time.time + seconds;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetDesignation()
	{
		DesignatedUntil = -999f;
	}

	public static bool AnyOnline()
	{
		foreach (Buildable item in Buildable.All)
		{
			if (item is AirStrike { Building: false, IsFunding: false })
			{
				return true;
			}
		}
		return false;
	}

	protected override void Awake()
	{
		BuildCost = 250;
		MaxLevel = 3;
		UpgradeCost = 500;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 400f;
			blastDamage = 300f;
			bombs = 6;
			blastRadius = 7f;
			interval = 5f;
			strikeCost = 120;
			break;
		case 2:
			MaxHealth = 520f;
			blastDamage = 550f;
			bombs = 8;
			blastRadius = 8f;
			interval = 4.2f;
			strikeCost = 140;
			break;
		default:
			MaxHealth = 680f;
			blastDamage = 950f;
			bombs = 10;
			blastRadius = 9f;
			interval = 3.5f;
			strikeCost = 160;
			break;
		}
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.5f;
		Vector3 center;
		if (HasDesignation)
		{
			center = Designated;
		}
		else
		{
			List<Zombie> all = Zombie.All;
			if (all.Count == 0)
			{
				return;
			}
			center = Vector3.zero;
			int num = 0;
			float num2 = blastRadius * blastRadius;
			foreach (Zombie item in all)
			{
				Vector3 position = item.transform.position;
				if ((position - base.transform.position).sqrMagnitude > 8100f)
				{
					continue;
				}
				int num3 = 0;
				foreach (Zombie item2 in all)
				{
					if ((item2.transform.position - position).sqrMagnitude < num2)
					{
						num3++;
					}
				}
				if (num3 > num)
				{
					num = num3;
					center = position;
				}
			}
			if (num <= 0)
			{
				return;
			}
		}
		if (SpendMetal(strikeCost))
		{
			next = Time.time + interval;
			CallStrike(center);
		}
	}

	private void CallStrike(Vector3 center)
	{
		Achievements.DefenseAward("base-bomb");
		List<Vector3> list = new List<Vector3>(bombs);
		for (int i = 0; i < bombs; i++)
		{
			float f = (float)i * (MathF.PI * 2f / (float)bombs);
			float num = ((i == 0) ? 0f : UnityEngine.Random.Range(1.5f, blastRadius));
			Vector3 item = center + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
			item.y = GameBootstrap.Hill(item.x, item.z);
			list.Add(item);
		}
		var impact=new AirstrikeDamage{radius=blastRadius,damage=blastDamage};
		Effects.AirStrikeRun(center,list,blastRadius,impact.Apply);
	}
}
