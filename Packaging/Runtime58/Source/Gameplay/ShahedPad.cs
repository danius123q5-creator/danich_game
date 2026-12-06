using UnityEngine;

public class ShahedPad : Buildable
{
	private float range = 800f;

	private float reload = 4f;

	private float blastR = 5.5f;

	private float dmg = 320f;

	private float next;

	private const float MinRange = 250f;

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 200;
		MaxLevel = 3;
		UpgradeCost = 120;
		BuildTime = 2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 240f;
			range = 800f;
			reload = 4f;
			blastR = 5.5f;
			dmg = 320f;
			break;
		case 2:
			MaxHealth = 320f;
			range = 1400f;
			reload = 3f;
			blastR = 6.5f;
			dmg = 460f;
			break;
		default:
			MaxHealth = 420f;
			range = 2000f;
			reload = 2.2f;
			blastR = 8f;
			dmg = 620f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		next = Time.time + 1.2f;
	}

	protected override void BuildableTick()
	{
		if (!(Time.time < next))
		{
			Zombie zombie = FarthestZombie(range * range);
			if (zombie == null)
			{
				next = Time.time + 0.3f;
				return;
			}
			next = Time.time + reload;
			ShahedDrone.Launch(base.transform.position + Vector3.up * 0.7f, zombie, blastR, dmg);
		}
	}

	private Zombie FarthestZombie(float rSq)
	{
		float num = 62500f;
		Zombie result = null;
		float num2 = 0f;
		Vector3 position = base.transform.position;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team) && !DroneTargets.IsClaimed(item))
			{
				float sqrMagnitude = (item.transform.position - position).sqrMagnitude;
				if (sqrMagnitude >= num && sqrMagnitude <= rSq && sqrMagnitude > num2)
				{
					num2 = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}
}
