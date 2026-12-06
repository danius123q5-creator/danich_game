public class Stairs : Buildable
{
	protected override void Awake()
	{
		BuildCost = 30;
		MaxLevel = 1;
		BuildTime = 1f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 300f;
		Health = MaxHealth;
	}
}
