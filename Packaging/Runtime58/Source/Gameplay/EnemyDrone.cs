using System.Collections.Generic;
using UnityEngine;

public partial class EnemyDrone : MonoBehaviour
{
	public static readonly List<EnemyDrone> All = new List<EnemyDrone>();

	private Vector3 target;

	private Transform targetT;

	private float life;

	private const float Speed = 30f;

	private const float Blast = 6f;

	private const float Damage = 200f;

	private readonly HashSet<int> engagedBy = new HashSet<int>();

	public bool TryEngage(int gunId)
	{
		return engagedBy.Add(gunId);
	}

	public static void Spawn(Vector3 baseCentre) { CreateShared(baseCentre); }

	private static EnemyDrone CreateShared(Vector3 baseCentre)
	{
		GameObject gameObject = new GameObject("EnemyDrone");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		Vector2 vector = Random.insideUnitCircle.normalized * 95f;
		gameObject.transform.position = baseCentre + new Vector3(vector.x, 28f, vector.y);
		Models.BuildFpvDrone(gameObject.transform);
		var drone=gameObject.AddComponent<EnemyDrone>();
		drone.PickTarget(baseCentre);
		return drone;
	}

	private void PickTarget(Vector3 baseCentre)
	{
		List<Buildable> all = Buildable.All;
		if (all != null && all.Count > 0)
		{
			Buildable buildable = all[Random.Range(0, all.Count)];
			if (buildable != null)
			{
				targetT = buildable.transform;
				target = buildable.transform.position;
				return;
			}
		}
		target = baseCentre;
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	private void Update()
	{
		life += Time.deltaTime;
		if (targetT != null)
		{
			target = targetT.position;
		}
		Vector3 vector = target + Vector3.up * 0.6f - base.transform.position;
		float magnitude = vector.magnitude;
		if (magnitude < 1.4f || life > 22f)
		{
			Detonate();
			return;
		}
		Vector3 vector2 = FieldGameplay.Steer(vector / magnitude, this);
		base.transform.position += vector2 * 30f * Time.deltaTime;
		base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(vector2), 6f * Time.deltaTime);
		if (Time.frameCount % 4 == 0)
		{
			Effects.Burst(base.transform.position, new Color(0.7f, 0.3f, 0.25f), 1);
		}
	}

	public void ShootDown()
	{
		FieldGameplay.AirPop(this);
		Effects.Burst(base.transform.position, new Color(1f, 0.6f, 0.2f), 6);
		Object.Destroy(base.gameObject);
	}

	private void Detonate()
	{
		Effects.Explosion(base.transform.position);
		Effects.AirBlast(base.transform.position + Vector3.up * 0.5f, 8.4f);
		float num = 36f;
		foreach (Buildable item in new List<Buildable>(Buildable.All))
		{
			if (item != null && (item.transform.position - base.transform.position).sqrMagnitude <= num)
			{
				item.TakeDamage(200f);
			}
		}
		foreach (PlayerController item2 in PlayerController.All)
		{
			if (item2 != null && (item2.transform.position - base.transform.position).sqrMagnitude <= num)
			{
				item2.TakeDamage(35f);
			}
		}
		Object.Destroy(base.gameObject);
	}
}
