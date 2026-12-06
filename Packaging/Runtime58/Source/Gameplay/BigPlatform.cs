public class BigPlatform : Buildable
{
	public const float Height = 10f;

	public const float Half = 6f;

	public const float Front = 6.3f;

	protected override void Awake()
	{
		BuildCost = 220;
		MaxLevel = 1;
		BuildTime = 4f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 1200f;
		Health = MaxHealth;
	}
}
