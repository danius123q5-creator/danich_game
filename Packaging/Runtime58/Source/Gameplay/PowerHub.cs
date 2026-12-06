public class PowerHub : Buildable
{
	protected override void Awake()
	{
		BuildCost = 300;
		MaxLevel = 1;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 380f;
		Health = MaxHealth;
	}
}
