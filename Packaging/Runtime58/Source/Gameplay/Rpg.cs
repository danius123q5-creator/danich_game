using System.Collections.Generic;
using UnityEngine;

public class Rpg : Buildable
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private float range = 22f;

	private float rate = 1.8f;

	private float blastRadius = 2.8f;

	private float blastDamage = 40f;

	private float next;

	private float nextScan;

	private Zombie target;

	protected override void Awake()
	{
		BuildCost = 40;
		MaxLevel = 3;
		UpgradeCost = 150;
		BuildTime = 2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 170f;
			rate = 1.5f;
			blastDamage = 130f;
			blastRadius = 3.4f;
			range = 26f;
			break;
		case 2:
			MaxHealth = 220f;
			rate = 1.1f;
			blastDamage = 210f;
			blastRadius = 4f;
			range = 30f;
			break;
		default:
			MaxHealth = 290f;
			rate = 0.85f;
			blastDamage = 320f;
			blastRadius = 4.6f;
			range = 34f;
			break;
		}
		blastDamage *= ModRuntime.RpgDmgMult;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.2f + Random.value * 0.1f;
			target = NearestInRange();
		}
		if (!(target == null))
		{
			Vector3 forward = target.transform.position - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 6f * Time.deltaTime);
			}
			if (!(Time.time < next))
			{
				next = Time.time + rate;
				Vector3 vector = base.transform.position + base.transform.forward * 0.9f + Vector3.up * 0.95f;
				Vector3 vector2 = target.transform.position + Vector3.up * 0.4f;
				Effects.GunShot(vector);
				Effects.Burst(vector, new Color(1f, 0.8f, 0.3f), 6);
				Rocket.Launch(vector, vector2, blastRadius, blastDamage);
			}
		}
	}

	private Zombie NearestInRange()
	{
		Zombie result = null;
		float num = range * range;
		ZombieGrid.Near(base.transform.position, range, _near);
		foreach (Zombie item in _near)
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
