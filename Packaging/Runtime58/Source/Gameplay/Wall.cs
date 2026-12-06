using UnityEngine;

public class Wall : Buildable
{
	protected override void Awake()
	{
		BuildCost = 25;
		MaxLevel = 3;
		BuildTime = 1f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 550f;
			break;
		case 2:
			MaxHealth = 950f;
			break;
		default:
			MaxHealth = 1500f;
			break;
		}
		MaxHealth *= ModRuntime.WallHpMult;
		Health = MaxHealth;
	}
}
