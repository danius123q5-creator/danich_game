using System.Collections.Generic;
using UnityEngine;

public class Sam : Buildable
{
	private float range = 55f;

	private float reload = 2.6f;

	private float next;

	private static readonly HashSet<Bird> Claimed = new HashSet<Bird>();

	private static readonly List<Bird> _found = new List<Bird>();

	public override bool IsTrap => false;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetClaims()
	{
		Claimed.Clear();
	}

	public static void Unclaim(Bird b)
	{
		if (b != null)
		{
			Claimed.Remove(b);
		}
	}

	protected override void Awake()
	{
		BuildCost = 250;
		MaxLevel = 3;
		UpgradeCost = 140;
		BuildTime = 2f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 280f;
			range = 80f;
			reload = 2.6f;
			break;
		case 2:
			MaxHealth = 360f;
			range = 95f;
			reload = 2f;
			break;
		default:
			MaxHealth = 440f;
			range = 110f;
			reload = 1.5f;
			break;
		}
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		float num = range * range;
		Vector3 vector = base.transform.position + Vector3.up * 1.6f;
		Bird bird = NearestBird(num, unclaimedOnly: false);
		if (bird != null)
		{
			Vector3 forward = bird.transform.position - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(forward), 5f * Time.deltaTime);
			}
		}
		if (Time.time < next)
		{
			return;
		}
		List<object> list = new List<object>();
		foreach (Bomber item in Bomber.All)
		{
			if (!(item == null) && !item.samEngaged && item.enemy && !((item.transform.position - base.transform.position).sqrMagnitude > num))
			{
				list.Add(item);
				if (list.Count >= 4)
				{
					break;
				}
			}
		}
		if (list.Count < 4)
		{
			foreach (Bird item2 in NearestBirds(num, 4))
			{
				if (!(item2 == null) && !list.Contains(item2))
				{
					list.Add(item2);
					if (list.Count >= 4)
					{
						break;
					}
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		next = Time.time + reload;
		Vector3 right = base.transform.right;
		Vector3[] array = new Vector3[4]
		{
			vector + right * -0.4f + Vector3.up * 0.25f,
			vector + right * 0.4f + Vector3.up * 0.25f,
			vector + right * -0.4f - Vector3.up * 0.15f,
			vector + right * 0.4f - Vector3.up * 0.15f
		};
		int num2 = Random.Range(0, 4);
		float num3 = Searchlight.AirAccuracy(base.transform.position);
		for (int i = 0; i < 4; i++)
		{
			object obj = list[i % list.Count];
			bool willMiss = i == num2 || Random.value > num3;
			if (obj is Bomber bomber)
			{
				bomber.samEngaged = true;
				SamMissile.LaunchAtBomber(array[i], bomber, willMiss);
			}
			else if (obj is Bird target)
			{
				SamMissile.Launch(array[i], target, willMiss);
			}
		}
		Effects.TurretShot(vector);
	}

	private List<Bird> NearestBirds(float rSq, int max)
	{
		_found.Clear();
		Vector3 p = base.transform.position;
		foreach (Bird item in Bird.All)
		{
			if (item != null && (item.transform.position - p).sqrMagnitude <= rSq)
			{
				_found.Add(item);
			}
		}
		_found.Sort((Bird x, Bird y) => (x.transform.position - p).sqrMagnitude.CompareTo((y.transform.position - p).sqrMagnitude));
		if (_found.Count > max)
		{
			_found.RemoveRange(max, _found.Count - max);
		}
		return _found;
	}

	private Bird NearestBird(float rSq, bool unclaimedOnly)
	{
		Bird result = null;
		float num = rSq;
		foreach (Bird item in Bird.All)
		{
			if (!(item == null) && (!unclaimedOnly || !Claimed.Contains(item)))
			{
				float sqrMagnitude = (item.transform.position - base.transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = item;
				}
			}
		}
		return result;
	}
}
