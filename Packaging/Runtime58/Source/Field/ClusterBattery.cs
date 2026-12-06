using UnityEngine;

public sealed class ClusterBattery : Buildable
{
	private float ready;

	protected override void Awake()
	{
		BuildCost = 900;
		MaxLevel = 1;
		BuildTime = 5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		Health = (MaxHealth = 520f);
	}

	protected override void BuildableTick()
	{
		if (Time.time < ready)
		{
			return;
		}
		ready = Time.time + 1f;
		Zombie zombie = null;
		float num = float.PositiveInfinity;
		foreach (Zombie item in Zombie.All)
		{
			if ((bool)item && !item.Defeated && !item.IsPuppet && (!GameRoot.IsZvZ || item.team != Team))
			{
				float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					zombie = item;
				}
			}
		}
		if ((bool)zombie && SpendMetal(10))
		{
			ready = Time.time + 60f;
			ClusterFlight.Launch(base.transform.position, zombie.transform.position);
		}
	}
}
