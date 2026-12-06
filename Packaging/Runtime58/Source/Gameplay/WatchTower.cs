public class WatchTower : Buildable
{
	public const float Height = 20f;

	public const float Half = 2.6f;

	public const float Front = 2.8999999f;

	protected override void Awake()
	{
		BuildCost = 90;
		MaxLevel = 1;
		BuildTime = 3f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 600f;
		Health = MaxHealth;
	}
}
