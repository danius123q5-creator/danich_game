using System.Collections.Generic;
using UnityEngine;

public class BarbedWire : Buildable
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private float radius = 1.6f;

	private float dps = 14f;

	private float slowMul = 0.5f;

	private float acc;

	private float nextHit;

	public override bool IsTrap => true;

	protected override void Awake()
	{
		BuildCost = 10;
		MaxLevel = 3;
		BuildTime = 1.2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 200f;
			dps = 18f;
			slowMul = 0.3f;
			radius = 2.6f;
			break;
		case 2:
			MaxHealth = 320f;
			dps = 30f;
			slowMul = 0.22f;
			radius = 3f;
			break;
		default:
			MaxHealth = 480f;
			dps = 45f;
			slowMul = 0.15f;
			radius = 3.4f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		acc += Time.deltaTime;
		if (Time.time < nextHit)
		{
			return;
		}
		nextHit = Time.time + 0.1f + Random.value * 0.02f;
		float num = Mathf.Min(acc, 0.5f);
		acc = 0f;
		float num2 = radius * radius;
		Vector3 position = base.transform.position;
		ZombieGrid.Near(base.transform.position, radius, _near);
		foreach (Zombie item in _near)
		{
			if (!(item == null))
			{
				Vector3 vector = item.transform.position - position;
				vector.y = 0f;
				if (vector.sqrMagnitude <= num2)
				{
					item.Slow(slowMul, 0.5f);
					item.TakeDamage(dps * num);
				}
			}
		}
	}
}
