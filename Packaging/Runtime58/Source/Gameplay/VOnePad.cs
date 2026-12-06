using UnityEngine;

public class VOnePad : Buildable
{
	private float range = 1000f;

	private float reload = 6f;

	private float blastR = 10f;

	private float dmg = 500f;

	private float next;

	private const float MinRange = 350f;

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 350;
		MaxLevel = 3;
		UpgradeCost = 200;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 320f;
			range = 1000f;
			reload = 3.5f;
			blastR = 20f;
			dmg = 1800f;
			break;
		case 2:
			MaxHealth = 440f;
			range = 1500f;
			reload = 2.4f;
			blastR = 26f;
			dmg = 2800f;
			break;
		default:
			MaxHealth = 560f;
			range = 2000f;
			reload = 1.6f;
			blastR = 32f;
			dmg = 4200f;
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
			Zombie zombie = FarthestZombie(range * range);
			if (zombie == null)
			{
				next = Time.time + 0.3f;
				return;
			}
			if(!SpendMetal(5)) return;
			next = Time.time + reload;
			VOneBomb.Launch(base.transform.position + Vector3.up * 1.2f, zombie, blastR, dmg);
		}
	}

	private Zombie FarthestZombie(float rSq)
	{
		float num = 122500f;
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
