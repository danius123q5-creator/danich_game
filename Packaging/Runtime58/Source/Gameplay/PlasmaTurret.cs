using UnityEngine;

public class PlasmaTurret : Buildable
{
	private float range = 30f;

	private float rate = 0.5f;

	private float damage = 60f;

	private float beamHalfWidth = 0.9f;

	private float next;

	private float nextScan;

	private Zombie target;

	protected override void Awake()
	{
		BuildCost = 300;
		MaxLevel = 3;
		UpgradeCost = 220;
		BuildTime = 2.2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 200f;
			rate = 0.5f;
			damage = 60f;
			range = 30f;
			beamHalfWidth = 0.9f;
			break;
		case 2:
			MaxHealth = 260f;
			rate = 0.38f;
			damage = 95f;
			range = 34f;
			beamHalfWidth = 1.1f;
			break;
		default:
			MaxHealth = 330f;
			rate = 0.28f;
			damage = 140f;
			range = 38f;
			beamHalfWidth = 1.3f;
			break;
		}
		damage *= ModRuntime.TurretDmgMult;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.25f;
			target = NearestInRange();
		}
		if (!(target == null))
		{
			Vector3 forward = target.transform.position - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 9f * Time.deltaTime);
			}
			if (!(Time.time < next))
			{
				next = Time.time + rate;
				FirePlasma();
			}
		}
	}

	private void FirePlasma()
	{
		Vector3 vector = base.transform.position + base.transform.forward * 0.9f + Vector3.up * 1f;
		Vector3 vector2 = target.transform.position - vector;
		vector2.y = 0f;
		if (vector2.sqrMagnitude < 0.0001f)
		{
			return;
		}
		vector2.Normalize();
		Vector3 b = vector + vector2 * range;
		Effects.GunShot(vector);
		Effects.Tracer(vector, b);
		Effects.Burst(vector, new Color(0.5f, 1f, 1f), 5);
		float num = beamHalfWidth * beamHalfWidth;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null))
			{
				Vector3 vector3 = item.transform.position - vector;
				vector3.y = 0f;
				float num2 = Vector3.Dot(vector3, vector2);
				if (!(num2 < 0f) && !(num2 > range) && (vector3 - vector2 * num2).sqrMagnitude <= num)
				{
					item.TakeDamage(damage, Lang.T("плазма", "plasma"));
					Effects.Burst(item.transform.position + Vector3.up * 1f, new Color(0.6f, 1f, 1f), 4);
				}
			}
		}
	}

	private Zombie NearestInRange()
	{
		Zombie result = null;
		float num = range * range;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null))
			{
				float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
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
