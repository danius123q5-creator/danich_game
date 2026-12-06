using UnityEngine;

public class FreezeGun : Buildable
{
	private const float Interval = 16f;

	private const float FreezeTime = 10f;

	private float next;

	protected override void Awake()
	{
		BuildCost = 136;
		MaxLevel = 1;
		BuildTime = 2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 350f;
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		next = Time.time + 3f;
	}

	protected override void BuildableTick()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 16f;
		foreach (Zombie item in Zombie.All)
		{
			if (item != null)
			{
				item.Freeze(10f);
			}
		}
		Effects.FreezeWave(base.transform.position + Vector3.up * 1f);
	}
}
