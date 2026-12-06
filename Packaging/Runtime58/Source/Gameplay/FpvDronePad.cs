using System.Collections.Generic;
using UnityEngine;

public class FpvDronePad : Buildable
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private float range = 45f;

	private float reload = 3.5f;

	private float blastR = 3.2f;

	private float dmg = 130f;

	private float next;

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 20;
		MaxLevel = 3;
		UpgradeCost = 40;
		BuildTime = 1f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 140f;
			range = 45f;
			reload = 3.5f;
			blastR = 3.2f;
			dmg = 130f;
			break;
		case 2:
			MaxHealth = 180f;
			range = 65f;
			reload = 2.6f;
			blastR = 3.8f;
			dmg = 190f;
			break;
		default:
			MaxHealth = 220f;
			range = 90f;
			reload = 1.9f;
			blastR = 4.4f;
			dmg = 260f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		next = Time.time + 1f;
	}

	protected override void BuildableTick()
	{
		if (!(Time.time < next))
		{
			Zombie zombie = NearestZombie(range * range);
			if (zombie == null)
			{
				next = Time.time + 0.3f;
				return;
			}
			next = Time.time + reload;
			FpvDrone.Launch(base.transform.position + Vector3.up * 0.6f, zombie, blastR, dmg);
		}
	}

	private Zombie NearestZombie(float rSq)
	{
		Zombie result = null;
		float num = rSq;
		Vector3 position = base.transform.position;
		ZombieGrid.Near(base.transform.position, range, _near);
		foreach (Zombie item in _near)
		{
			if (!(item == null) && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team) && !DroneTargets.IsClaimed(item))
			{
				float sqrMagnitude = (item.transform.position - position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}
}
