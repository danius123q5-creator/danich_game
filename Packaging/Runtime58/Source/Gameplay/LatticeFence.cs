using UnityEngine;

public class LatticeFence : Buildable
{
	private float lenX = 2.6f;

	private float halfZ = 1.3f;

	private float dps = 22f;

	private float slowMul = 0.35f;

	private float zapEvery = 1.1f;

	private float zapDmg = 40f;

	private float zapTimer;

	public override bool IsTrap => false;

	protected override void Awake()
	{
		BuildCost = 35;
		MaxLevel = 3;
		BuildTime = 1.6f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 320f;
			dps = 22f;
			slowMul = 0.35f;
			zapDmg = 40f;
			zapEvery = 1.1f;
			break;
		case 2:
			MaxHealth = 480f;
			dps = 34f;
			slowMul = 0.28f;
			zapDmg = 65f;
			zapEvery = 0.9f;
			break;
		default:
			MaxHealth = 680f;
			dps = 50f;
			slowMul = 0.2f;
			zapDmg = 95f;
			zapEvery = 0.7f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		zapTimer -= Time.deltaTime;
		bool flag = zapTimer <= 0f;
		if (flag)
		{
			zapTimer = zapEvery;
		}
		float num = lenX * 0.5f;
		foreach (Zombie item in Zombie.All)
		{
			Vector3 vector = base.transform.InverseTransformPoint(item.transform.position);
			if (Mathf.Abs(vector.x) <= num && Mathf.Abs(vector.z) <= halfZ)
			{
				item.Slow(slowMul, 0.5f);
				item.TakeDamage(dps * Time.deltaTime);
				if (flag)
				{
					item.TakeDamage(zapDmg);
				}
			}
		}
	}
}
