using UnityEngine;

public class MissileSilo : Buildable
{
	private float reload = 5f;

	private float blastR = 5.5f;

	private float range = 600f;

	private int minCrowd = 3;

	private float next;

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 550;
		MaxLevel = 3;
		UpgradeCost = 350;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 500f;
			blastR = 16f;
			reload = 5f;
			range = 600f;
			break;
		case 2:
			MaxHealth = 640f;
			blastR = 21f;
			reload = 4f;
			range = 1300f;
			break;
		default:
			MaxHealth = 800f;
			blastR = 26f;
			reload = 3f;
			range = 2000f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		next = Time.time + 1.5f;
	}

	protected override void BuildableTick()
	{
		if (!(Time.time < next))
		{
			next = Time.time + 0.5f;
			int bestCount;
			Zombie zombie = FindCrowd(blastR, out bestCount);
			if (!(zombie == null) && bestCount >= minCrowd)
			{
				if(!SpendMetal(5)) return;
				next = Time.time + reload;
				Vector3 vector = base.transform.position + Vector3.up * 2.2f;
				Vector3 position = zombie.transform.position;
				BallisticMissile.Launch(vector, position, blastR, zombie);
				Effects.TurretShot(vector);
			}
		}
	}

	private Zombie FindCrowd(float radius, out int bestCount)
	{
		float num = radius * radius;
		float num2 = range * range;
		Vector3 position = base.transform.position;
		Zombie result = null;
		bestCount = 0;
		foreach (Zombie item in Zombie.All)
		{
			if (item == null || item.IsPuppet || (GameRoot.IsZvZ && item.team == Team) || BallisticMissile.IsReserved(item))
			{
				continue;
			}
			float sqrMagnitude = (item.transform.position - position).sqrMagnitude;
			if (sqrMagnitude > num2 || sqrMagnitude < 32400f)
			{
				continue;
			}
			int num3 = 0;
			foreach (Zombie item2 in Zombie.All)
			{
				if (!(item2 == null) && !item2.IsPuppet && (!GameRoot.IsZvZ || item2.team != Team) && (item2.transform.position - item.transform.position).sqrMagnitude <= num)
				{
					num3++;
				}
			}
			if (num3 > bestCount)
			{
				bestCount = num3;
				result = item;
			}
		}
		return result;
	}
}
