using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Bird : MonoBehaviour
{
	public enum Kind
	{
		Crow,
		Raven,
		Swift,
		Vulture, Falcon, Gull, Kite
	}

	public static readonly List<Bird> All = new List<Bird>();

	private const float FlyHeight = 32f;

	private const float MaxTravel = 280f;

	private Kind kind;

	private Vector3 dir;

	private float speed = 24f;

	private float traveled;

	private Transform wingL;

	private Transform wingR;

	private PlayerController target;

	public bool Attacking => !cosmetic && !dropped && target;
	private bool dropped;

	private bool cosmetic;

	private float lastDistSq = float.MaxValue;

	private readonly HashSet<int> engagedBy = new HashSet<int>();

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

	public static void SpawnOver(PlayerController player)
	{
		if (!(player == null))
		{
			float f = UnityEngine.Random.value * MathF.PI * 2f;
			Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 start = player.transform.position + Vector3.up * 32f - vector * 140f;
			Make(start, vector, PickKind()).target = player;
			if (LanManager.Instance != null && LanManager.Instance.Active && LanManager.Instance.IsHost)
			{
				LanManager.Instance.SendBird(start, vector);
			}
		}
	}

	private static Kind PickKind()
	{
		int num = ((!(GameManager.Instance != null)) ? 1 : GameManager.Instance.WaveNumber);
		float value = UnityEngine.Random.value;
		if(num>=3 && value>.85f) return Kind.Gull;
		if(num>=5 && value>.73f) return Kind.Falcon;
		if(num>=7 && value>.62f) return Kind.Kite;
		if (num >= 8 && value < 0.15f)
		{
			return Kind.Vulture;
		}
		if (num >= 5 && value < 0.35f)
		{
			return Kind.Raven;
		}
		if (num >= 3 && value < 0.6f)
		{
			return Kind.Swift;
		}
		return Kind.Crow;
	}

	public static void SpawnCosmetic(Vector3 start, Vector3 dir)
	{
		Make(start, dir, Kind.Crow).cosmetic = true;
	}

	private static Bird Make(Vector3 start, Vector3 dir, Kind kind)
	{
		GameObject gameObject = new GameObject("Bird");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = start;
		gameObject.transform.rotation = Quaternion.LookRotation(dir);
		Bird bird = gameObject.AddComponent<Bird>();
		bird.dir = dir;
		bird.kind = kind;
		bird.speed = kind switch
		{
			Kind.Falcon=>46f, Kind.Gull=>27f, Kind.Kite=>22f,
			Kind.Vulture => 20f, 
			Kind.Raven => 18f, 
			Kind.Swift => 40f, 
			_ => 24f, 
		};
		bird.BuildModel();
		return bird;
	}

	private void BuildModel()
	{
		Color c;
		float num;
		float num2;
		switch (kind)
		{
		case Kind.Gull: c=new Color(.84f,.87f,.91f); num=.85f; num2=1.45f; break;
		case Kind.Falcon: c=new Color(.35f,.24f,.17f); num=.82f; num2=.98f; break;
		case Kind.Kite: c=new Color(.61f,.31f,.13f); num=1.15f; num2=1.95f; break;
		case Kind.Raven:
			c = new Color(0.05f, 0.05f, 0.07f);
			num = 1.5f;
			num2 = 1.7f;
			break;
		case Kind.Swift:
			c = new Color(0.35f, 0.45f, 0.6f);
			num = 0.7f;
			num2 = 0.9f;
			break;
		case Kind.Vulture:
			c = new Color(0.32f, 0.24f, 0.16f);
			num = 1.6f;
			num2 = 1.8f;
			break;
		default:
			c = new Color(0.12f, 0.12f, 0.15f);
			num = 1f;
			num2 = 1.3f;
			break;
		}
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		obj.transform.localScale = new Vector3(0.6f * num, 1.3f * num, 0.6f * num);
		GameBootstrap.SetColor(obj, c);
		wingL = MakeWing(0f - num2, c, num, num2);
		wingR = MakeWing(num2, c, num, num2);
	}

	private Transform MakeWing(float x, Color c, float sz, float span)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(1.85f * span, 0.12f * sz, 0.9f * sz);
		obj.transform.localPosition = new Vector3(x, 0f, 0f);
		GameBootstrap.SetColor(obj, c);
		return obj.transform;
	}

	private void Update()
	{
		base.transform.position += dir * speed * Time.deltaTime;
		traveled += speed * Time.deltaTime;
		float num = Mathf.Sin(Time.time * 16f) * 38f;
		if (wingL != null)
		{
			wingL.localRotation = Quaternion.Euler(0f, 0f, num);
		}
		if (wingR != null)
		{
			wingR.localRotation = Quaternion.Euler(0f, 0f, 0f - num);
		}
		if (!cosmetic && !dropped && target != null)
		{
			Vector3 position = base.transform.position;
			position.y = 0f;
			Vector3 position2 = target.transform.position;
			position2.y = 0f;
			float sqrMagnitude = (position - position2).sqrMagnitude;
			if (traveled > 25f && sqrMagnitude > lastDistSq)
			{
				dropped = true;
				DropZombie();
			}
			lastDistSq = sqrMagnitude;
		}
		if (traveled >= 280f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void DropZombie()
	{
		Vector3 position = base.transform.position;
		switch (kind)
		{
		case Kind.Raven:
			Zombie.Create(position, Zombie.Kind.Tank).BirdDropped = true;
			break;
		case Kind.Falcon:
		case Kind.Swift:
			Zombie.Create(position, Zombie.Kind.Runner).BirdDropped = true;
			break;
		case Kind.Vulture:
			Zombie.Create(position).BirdDropped = true;
			Zombie.Create(position + new Vector3(1.5f, 0f, 0f), Zombie.Kind.Grenadier).BirdDropped = true;
			break;
		default:
			Zombie.Create(position).BirdDropped = true;
			break;
		}
		Effects.Burst(position, new Color(0.1f, 0.1f, 0.12f), 10);
	}

	public bool TryEngage(int aaId)
	{
		if (dropped || cosmetic)
		{
			return false;
		}
		return engagedBy.Add(aaId);
	}

	public void ShootDown(bool bySam = false)
	{
		if (bySam && !dropped && !cosmetic)
		{
			Achievements.DefenseAward("base-bird-sam");
		}
		dropped = true;
		Effects.Explosion(base.transform.position);
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
