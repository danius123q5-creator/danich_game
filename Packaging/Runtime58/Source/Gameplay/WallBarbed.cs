using UnityEngine;

public class WallBarbed : Wall
{
	private float wireFront = 2f;

	private float wireHalfLen = 2.2f;

	private float wireHalfDep = 1.1f;

	private float dps = 22f;

	private float slowMul = 0.4f;

	protected override void Awake()
	{
		base.Awake();
		BuildCost = 55;
	}

	protected override void ApplyLevel()
	{
		base.ApplyLevel();
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			dps = 22f;
			slowMul = 0.35f;
			break;
		case 2:
			dps = 34f;
			slowMul = 0.28f;
			break;
		default:
			dps = 50f;
			slowMul = 0.2f;
			break;
		}
	}

	protected override void BuildableTick()
	{
		foreach (Zombie item in Zombie.All)
		{
			Vector3 vector = base.transform.InverseTransformPoint(item.transform.position);
			if (Mathf.Abs(vector.x) <= wireHalfLen && vector.z >= wireFront - wireHalfDep && vector.z <= wireFront + wireHalfDep)
			{
				item.Slow(slowMul, 0.5f);
				item.TakeDamage(dps * Time.deltaTime);
			}
		}
	}
}
