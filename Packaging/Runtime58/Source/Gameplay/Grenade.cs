using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Grenade : MonoBehaviour
{
	public static readonly List<Grenade> All = new List<Grenade>();

	private const float Duration = 1.3f;

	private const float ArcHeight = 4f;

	private const float BlastRadius = 3.5f;

	private const float Damage = 25f;

	private Vector3 start;

	private Vector3 target;

	private float t;

	private bool claimed;

	private bool collidesWithCover;

	private bool birdDroppedSource;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetAll()
	{
		All.Clear();
	}

	private void OnEnable()
	{
		All.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	public bool ClaimForIntercept()
	{
		if (claimed)
		{
			return false;
		}
		claimed = true;
		return true;
	}

	public void ShootDown()
	{
		FieldGameplay.AirPop(this);
		Effects.Burst(base.transform.position, new Color(1f, 0.9f, 0.4f), 10);
		UnityEngine.Object.Destroy(base.gameObject);
	}

	public static void Launch(Vector3 from, Vector3 to, bool collidesWithCover = false, bool birdDropped = false) { CreateShared(from,to,collidesWithCover,birdDropped); }

	private static Grenade CreateShared(Vector3 from, Vector3 to, bool collidesWithCover = false, bool birdDropped = false)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		Collider component = gameObject.GetComponent<Collider>();
		component.enabled = false;
		UnityEngine.Object.Destroy(component);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = from;
		gameObject.transform.localScale = Vector3.one * 0.32f;
		GameBootstrap.SetColor(gameObject, new Color(0.14f, 0.17f, 0.12f));
		Grenade grenade = gameObject.AddComponent<Grenade>();
		grenade.start = from;
		grenade.target = to;
		grenade.collidesWithCover = collidesWithCover;
		grenade.birdDroppedSource = birdDropped;
		return grenade;
	}

	private void Update()
	{
		t += Time.deltaTime;
		float num = Mathf.Clamp01(t / 1.3f);
		Vector3 vector = Vector3.Lerp(start, target, num);
		vector.y += Mathf.Sin(num * MathF.PI) * 4f;
		Vector3 vector2 = vector - base.transform.position;
		if (collidesWithCover && Physics.Raycast(base.transform.position, vector2.normalized, out var hitInfo, vector2.magnitude, -1048581, QueryTriggerInteraction.Ignore))
		{
			base.transform.position = hitInfo.point + hitInfo.normal * 0.02f;
			Explode();
			return;
		}
		base.transform.position = vector;
		if (num >= 1f)
		{
			Explode();
		}
	}

	private void Explode()
	{
		Effects.Explosion(base.transform.position);
		float num = 12.25f;
		PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
		if (playerController != null && !playerController.IsDead && (playerController.transform.position - base.transform.position).sqrMagnitude < num && (!collidesWithCover || Zombie.ClearPathToPlayer(base.transform.position, playerController)))
		{
			float health = playerController.Health;
			playerController.TakeDamage(25f,birdDroppedSource);
			if (birdDroppedSource && playerController.Health < health)
			{
				Achievements.DefenseAward("base-bird-hit");
			}
		}
		foreach (Buildable item in Buildable.All)
		{
			if ((item.transform.position - base.transform.position).sqrMagnitude < num)
			{
				item.TakeDamage(25f);
			}
		}
		if (collidesWithCover)
		{
			TravelerMode.Active?.BlastHouseStructure(base.transform.position, 3.5f);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
