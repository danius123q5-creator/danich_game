using UnityEngine;

public class AntiAir : Buildable
{
	private const float Range = 120f;

	private const float InterceptChance = 0.9f;

	private static int _nextId = 1;

	private int _myId;

	private float fireTimer;

	private const float FireInterval = 0.1f;

	protected override void Awake()
	{
		BuildCost = 120;
		MaxLevel = 1;
		BuildTime = 1.5f;
		_myId = _nextId++;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 320f;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		float num = 14400f;
		Vector3 vector = base.transform.position + Vector3.up * 1.2f;
		Transform transform = NearestAirThreat(num);
		if (transform != null)
		{
			Vector3 forward = transform.position - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 8f * Time.deltaTime);
			}
			fireTimer -= Time.deltaTime;
			if (fireTimer <= 0f)
			{
				fireTimer = 0.1f;
				Effects.Tracer(vector, transform.position);
				Effects.TurretShot(vector);
			}
		}
		float num2 = Searchlight.AirAccuracy(base.transform.position);
		Grenade[] array = Grenade.All.ToArray();
		foreach (Grenade grenade in array)
		{
			if (!(grenade == null) && !((grenade.transform.position - base.transform.position).sqrMagnitude > num) && grenade.ClaimForIntercept() && Random.value < 0.9f * num2)
			{
				grenade.ShootDown();
			}
		}
		int myId = NetId>0 ? NetId : -_myId;
		Bird[] array2 = Bird.All.ToArray();
		foreach (Bird bird in array2)
		{
			if (!(bird == null) && !((bird.transform.position - base.transform.position).sqrMagnitude > num) && bird.TryEngage(myId) && Random.value < 0.9f * num2)
			{
				bird.ShootDown();
			}
		}
		foreach (Bomber item in Bomber.All)
		{
			if (!(item == null) && item.enemy && !((item.transform.position - base.transform.position).sqrMagnitude > num) && item.TryAaEngage(myId) && Random.value < 0.9f * num2)
			{
				item.CrashDown();
			}
		}
		foreach (EnemyDrone item2 in EnemyDrone.All)
		{
			if (!(item2 == null) && !((item2.transform.position - base.transform.position).sqrMagnitude > num) && item2.TryEngage(myId) && Random.value < 0.9f * num2)
			{
				item2.ShootDown();
			}
		}
	}

	private Transform NearestAirThreat(float rSq)
	{
		Transform result = null;
		float num = rSq;
		foreach (Grenade item in Grenade.All)
		{
			if (!(item == null))
			{
				float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item.transform;
				}
			}
		}
		foreach (Bird item2 in Bird.All)
		{
			if (!(item2 == null))
			{
				float sqrMagnitude2 = (item2.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude2 < num)
				{
					num = sqrMagnitude2;
					result = item2.transform;
				}
			}
		}
		foreach (Bomber item3 in Bomber.All)
		{
			if (!(item3 == null) && item3.enemy)
			{
				float sqrMagnitude3 = (item3.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude3 < num)
				{
					num = sqrMagnitude3;
					result = item3.transform;
				}
			}
		}
		foreach (EnemyDrone item4 in EnemyDrone.All)
		{
			if (!(item4 == null))
			{
				float sqrMagnitude4 = (item4.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude4 < num)
				{
					num = sqrMagnitude4;
					result = item4.transform;
				}
			}
		}
		return result;
	}
}
