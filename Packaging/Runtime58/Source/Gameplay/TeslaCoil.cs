using UnityEngine;

public class TeslaCoil : Buildable
{
	private float range = 16f;

	private float rate = 0.25f;

	private float damage = 120f;

	private int maxTargets = 5;

	private int zapCost = 6;

	private float next;

	public override int FundingRequired => 430;

	public override int OilRequired => 0;

	public override bool ReserveIsOil => false;

	public override int ReserveMax => 400;

	public override bool RunsOnGrid => true;

	protected override void Awake()
	{
		BuildCost = 200;
		MaxLevel = 3;
		UpgradeCost = 450;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 450f;
			damage = 120f;
			range = 16f;
			rate = 0.25f;
			maxTargets = 5;
			zapCost = 6;
			break;
		case 2:
			MaxHealth = 560f;
			damage = 220f;
			range = 19f;
			rate = 0.2f;
			maxTargets = 7;
			zapCost = 7;
			break;
		default:
			MaxHealth = 700f;
			damage = 380f;
			range = 22f;
			rate = 0.15f;
			maxTargets = 10;
			zapCost = 8;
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
		next = Time.time + rate;
		Vector3 vector = base.transform.position + Vector3.up * 1.6f;
		float num = range * range;
		int num2 = 0;
		foreach (Zombie item in Zombie.All)
		{
			if (!((item.transform.position - base.transform.position).sqrMagnitude > num))
			{
				if (!SpendMetal(zapCost))
				{
					break;
				}
				Effects.Tracer(vector, item.transform.position + Vector3.up * 1f);
				item.TakeDamage(damage, Lang.T("тесла", "tesla"));
				if (++num2 >= maxTargets)
				{
					break;
				}
			}
		}
		if (num2 > 0)
		{
			Effects.Zap(vector);
		}
	}
}
