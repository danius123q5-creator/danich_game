using UnityEngine;

public class Artillery : Buildable
{
	private float range = 70f;

	private float rate = 1.4f;

	private float blastRadius = 5f;

	private float blastDamage = 400f;

	private int shellCost = 50;

	private float next;

	private float nextScan;

	private Zombie target;

	public override int FundingRequired => 0;

	public override int OilRequired => 520;

	public override bool ReserveIsOil => true;

	public override int ReserveMax => 450;

	protected override void Awake()
	{
		BuildCost = 250;
		MaxLevel = 3;
		UpgradeCost = 500;
		BuildTime = 3.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 500f;
			blastDamage = 400f;
			blastRadius = 5f;
			rate = 1.4f;
			range = 70f;
			shellCost = 50;
			break;
		case 2:
			MaxHealth = 640f;
			blastDamage = 700f;
			blastRadius = 6f;
			rate = 1.1f;
			range = 80f;
			shellCost = 60;
			break;
		default:
			MaxHealth = 820f;
			blastDamage = 1200f;
			blastRadius = 7.5f;
			rate = 0.85f;
			range = 90f;
			shellCost = 70;
			break;
		}
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.3f;
			target = NearestInRange();
		}
		if (target != null)
		{
			Vector3 forward = target.transform.position - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 4f * Time.deltaTime);
			}
		}
		if (Time.time < next || target == null)
		{
			return;
		}
		next = Time.time + rate;
		if (!SpendMetal(shellCost))
		{
			return;
		}
		Vector3 vector = base.transform.position + Vector3.up * 1.4f;
		Vector3 position = target.transform.position;
		Effects.CannonFire(vector);
		Effects.Tracer(vector, position + Vector3.up * 0.4f);
		Effects.Explosion(position + Vector3.up * 0.4f);
		float num = blastRadius * blastRadius;
		foreach (Zombie item in Zombie.All)
		{
			if ((item.transform.position - position).sqrMagnitude < num)
			{
				item.TakeDamage(blastDamage, Lang.T("артиллерия", "artillery"));
			}
		}
	}

	private Zombie NearestInRange()
	{
		Zombie result = null;
		float num = range * range;
		foreach (Zombie item in Zombie.All)
		{
			float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
			if (sqrMagnitude < num)
			{
				num = sqrMagnitude;
				result = item;
			}
		}
		return result;
	}
}
