using UnityEngine;

public class Car : Buildable
{
	private const float MaxSpeed = 22f;

	private const float Accel = 24f;

	private const float TurnRate = 80f;

	private const float RideHeight = 0.55f;

	private float curSpeed;

	private bool occupied;

	public override bool IsTrap => true;

	public bool Occupied => occupied;

	protected override void Awake()
	{
		BuildCost = 150;
		MaxLevel = 1;
		BuildTime = 2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 600f;
		Health = MaxHealth;
	}

	public void SetOccupied(bool o)
	{
		occupied = o;
		if (!o)
		{
			curSpeed = 0f;
		}
	}

	public void Drive(float throttle, float steer)
	{
		curSpeed = Mathf.MoveTowards(curSpeed, throttle * 22f, 24f * Time.deltaTime);
		if (Mathf.Abs(curSpeed) > 0.3f)
		{
			base.transform.Rotate(0f, steer * 80f * Time.deltaTime, 0f);
		}
		Vector3 position = base.transform.position + base.transform.forward * curSpeed * Time.deltaTime;
		float num = 245f;
		position.x = Mathf.Clamp(position.x, 0f - num, num);
		position.z = Mathf.Clamp(position.z, 0f - num, num);
		position.y = GameBootstrap.Hill(position.x, position.z) + 0.55f;
		base.transform.position = position;
	}
}
