using UnityEngine;

public class Sentry : Buildable
{
	public const float BaseRange = 22f;

	private float range = 22f;

	private float fireRate = 0.15f;

	private float damage = 10f;

	private int numShots = 1;

	private float nextShot;

	private float nextScan;

	private float nextRocket;

	private Zombie target;

	private static readonly RaycastHit[] _losHits = new RaycastHit[32];

	private bool HasAmmo => true;

	private void UseAmmo(int n)
	{
	}

	protected override void Awake()
	{
		BuildCost = 90;
		MaxLevel = 3;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 210f;
			fireRate = 0.14f;
			damage = 34f;
			numShots = 1;
			break;
		case 2:
			MaxHealth = 260f;
			fireRate = 0.1f;
			damage = 58f;
			numShots = 1;
			break;
		default:
			MaxHealth = 320f;
			fireRate = 0.07f;
			damage = 95f;
			numShots = 2;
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
			target = FindTarget();
		}
		if (target == null)
		{
			return;
		}
		Vector3 forward = target.transform.position - base.transform.position;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.LookRotation(forward);
		}
		if (Time.time >= nextShot && HasAmmo)
		{
			nextShot = Time.time + fireRate;
			int num = 0;
			for (int i = 0; i < numShots; i++)
			{
				if (!HasAmmo)
				{
					break;
				}
				FireAt(target);
				UseAmmo(1);
				num++;
			}
			if (num > 0)
			{
				Effects.TurretShot(base.transform.position + Vector3.up * 0.6f);
			}
		}
		if (Level >= 2 && Time.time >= nextRocket && (!base.UsesReserve || base.Reserve >= 6))
		{
			nextRocket = Time.time + 3f;
			RocketAt(target);
			UseAmmo(6);
		}
	}

	private Zombie FindTarget()
	{
		Zombie result = null;
		float num = range * range;
		Vector3 vector = base.transform.position + Vector3.up * 0.6f;
		foreach (Zombie item in Zombie.All)
		{
			if (!GameRoot.IsZvZ || item.team != Team)
			{
				float sqrMagnitude = (item.transform.position - vector).sqrMagnitude;
				if (sqrMagnitude < num && HasLineOfSight(vector, item))
				{
					result = item;
					num = sqrMagnitude;
				}
			}
		}
		return result;
	}

	private bool HasLineOfSight(Vector3 from, Zombie z)
	{
		Vector3 vector = z.transform.position + Vector3.up * 0.4f - from;
		int num = Physics.RaycastNonAlloc(from, vector.normalized, _losHits, vector.magnitude);
		float num2 = float.MaxValue;
		Collider collider = null;
		for (int i = 0; i < num; i++)
		{
			if (!(_losHits[i].collider.GetComponentInParent<Sentry>() == this) && _losHits[i].distance < num2)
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

	private void FireAt(Zombie z)
	{
		if (!(z == null))
		{
			Effects.Tracer(base.transform.position + Vector3.up * 0.6f, z.transform.position + Vector3.up * 0.4f);
			z.TakeDamage(damage, Lang.T("турель", "turret"));
		}
	}

	private void RocketAt(Zombie z)
	{
		Vector3 position = z.transform.position;
		Effects.Explosion(position + Vector3.up * 0.5f);
		Zombie.DamageWithin(position, 2f, 120f);
	}
}
