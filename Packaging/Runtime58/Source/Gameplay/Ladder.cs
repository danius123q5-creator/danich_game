public class Ladder : Buildable
{
	public const float Height = 4f;

	protected override void Awake()
	{
		BuildCost = 30;
		MaxLevel = 1;
		BuildTime = 1f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 250f;
		Health = MaxHealth;
	}
}
