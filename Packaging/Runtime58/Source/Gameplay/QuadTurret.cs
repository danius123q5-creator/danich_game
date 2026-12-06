using System.Collections.Generic;
using UnityEngine;

public class QuadTurret : Buildable
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private float range = 30f;

	private float fireRate = 0.12f;

	private float damage = 60f;

	private float rocketDmg = 160f;

	private float rocketCd = 2.4f;

	private float nextShot;

	private float nextScan;

	private float nextRocket;

	private readonly Zombie[] targets = new Zombie[4];

	private static readonly RaycastHit[] _losHits = new RaycastHit[32];

	protected override void Awake()
	{
		BuildCost = 380;
		MaxLevel = 3;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 420f;
			range = 30f;
			fireRate = 0.12f;
			damage = 60f;
			rocketDmg = 0f;
			rocketCd = 99f;
			break;
		case 2:
			MaxHealth = 520f;
			range = 34f;
			fireRate = 0.09f;
			damage = 95f;
			rocketDmg = 160f;
			rocketCd = 2.6f;
			break;
		default:
			MaxHealth = 640f;
			range = 40f;
			fireRate = 0.06f;
			damage = 150f;
			rocketDmg = 240f;
			rocketCd = 1.8f;
			break;
		}
		damage *= ModRuntime.TurretDmgMult;
		rocketDmg *= ModRuntime.TurretDmgMult;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.2f;
			ScanTargets();
		}
		Zombie zombie = targets[0];
		if (zombie != null)
		{
			Vector3 forward = zombie.transform.position - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.LookRotation(forward);
			}
		}
		if (Time.time >= nextShot)
		{
			nextShot = Time.time + fireRate;
			int num = 0;
			for (int i = 0; i < 4; i++)
			{
				Zombie zombie2 = ((targets[i] != null) ? targets[i] : zombie);
				if (zombie2 == null)
				{
					break;
				}
				FireAt(zombie2, i);
				num++;
			}
			if (num > 0)
			{
				Effects.TurretShot(base.transform.position + Vector3.up * 1.1f);
			}
		}
		if (Level >= 2 && zombie != null && Time.time >= nextRocket)
		{
			nextRocket = Time.time + rocketCd;
			RocketAt(zombie);
		}
	}

	private void ScanTargets()
	{
		for (int i = 0; i < 4; i++)
		{
			targets[i] = null;
		}
		Vector3 vector = base.transform.position + Vector3.up * 1.1f;
		float num = range * range;
		ZombieGrid.Near(base.transform.position, range, _near);
		foreach (Zombie item in _near)
		{
			if (item == null || (GameRoot.IsZvZ && item.team == Team))
			{
				continue;
			}
			float sqrMagnitude = (item.transform.position - vector).sqrMagnitude;
			if (sqrMagnitude >= num || !HasLineOfSight(vector, item))
			{
				continue;
			}
			for (int j = 0; j < 4; j++)
			{
				if (targets[j] == null)
				{
					targets[j] = item;
					break;
				}
				float sqrMagnitude2 = (targets[j].transform.position - vector).sqrMagnitude;
				if (sqrMagnitude < sqrMagnitude2)
				{
					for (int num2 = 3; num2 > j; num2--)
					{
						targets[num2] = targets[num2 - 1];
					}
					targets[j] = item;
					break;
				}
			}
		}
	}

	private bool HasLineOfSight(Vector3 from, Zombie z)
	{
		Vector3 vector = z.transform.position + Vector3.up * 0.4f - from;
		int num = Physics.RaycastNonAlloc(from, vector.normalized, _losHits, vector.magnitude);
		float num2 = float.MaxValue;
		Collider collider = null;
		for (int i = 0; i < num; i++)
		{
			if (!(_losHits[i].collider.GetComponentInParent<QuadTurret>() == this) && _losHits[i].distance < num2)
			{
				num2 = _losHits[i].distance;
				collider = _losHits[i].collider;
			}
		}
		if (collider == null)
		{
			return true;
		}
		return collider.GetComponentInParent<Zombie>() != null;
	}

	private void FireAt(Zombie z, int barrel)
	{
		if (!(z == null))
		{
			float num = ((barrel == 0 || barrel == 2) ? (-0.28f) : 0.28f);
			float num2 = ((barrel < 2) ? 1.25f : 0.95f);
			Effects.Tracer(base.transform.position + base.transform.right * num + Vector3.up * num2 + base.transform.forward * 0.55f, z.transform.position + Vector3.up * 0.4f);
			z.TakeDamage(damage, Lang.T("квадро-турель", "quad turret"));
		}
	}

	private void RocketAt(Zombie z)
	{
		if (!(rocketDmg <= 0f))
		{
			Vector3 position = z.transform.position;
			Effects.Explosion(position + Vector3.up * 0.5f);
			Zombie.DamageWithin(position, 2.5f, rocketDmg);
		}
	}
}
