using UnityEngine;

public class WallTurret : Sentry
{
	protected override void Awake()
	{
		base.Awake();
		BuildCost = 115;
	}

	protected override void ApplyLevel()
	{
		base.ApplyLevel();
		MaxHealth += 500f + 350f * (float)Mathf.Clamp(Level, 1, 3);
		MaxHealth *= ModRuntime.WallHpMult;
		Health = MaxHealth;
	}
}
