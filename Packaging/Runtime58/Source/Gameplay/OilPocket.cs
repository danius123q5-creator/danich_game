using UnityEngine;

public class OilPocket : Buildable
{
	public const int Capacity = 365;

	private bool applied;

	protected override void Awake()
	{
		BuildCost = 200;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 320f;
		Health = MaxHealth;
	}

	protected override void OnActivated()
	{
		Apply(on: true);
	}

	protected override void OnDeath()
	{
		Apply(on: false);
		base.OnDeath();
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		Apply(on: false);
	}

	private void Apply(bool on)
	{
		if (on != applied)
		{
			applied = on;
			PlayerController.ExtraOilCap = Mathf.Max(0, PlayerController.ExtraOilCap + (on ? 365 : (-365)));
		}
	}
}
