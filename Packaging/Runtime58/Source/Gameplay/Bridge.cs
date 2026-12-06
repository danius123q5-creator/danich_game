public class Bridge : Buildable
{
	protected override void Awake()
	{
		BuildCost = 35;
		MaxLevel = 1;
		BuildTime = 1f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 400f;
		Health = MaxHealth;
	}
}
