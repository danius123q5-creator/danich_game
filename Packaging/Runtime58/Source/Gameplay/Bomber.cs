using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Bomber : MonoBehaviour
{
	public static readonly List<Bomber> All = new List<Bomber>();

	public bool samEngaged;

	public bool enemy;

	private readonly HashSet<int> aaRolled = new HashSet<int>();

	private Vector3 dir;

	private Vector3 pos;

	private List<Vector3> points;

	private Action<Vector3> onImpact;

	private readonly List<Transform> props = new List<Transform>();

	private float radius;

	private float life;

	private float nextDrop = 0.45f;

	private float speed = 75f;

	private int dropped;

	public bool TryAaEngage(int aaId)
	{
		return aaRolled.Add(aaId);
	}

	public static Bomber SpawnEnemy(Vector3 baseCentre)
	{
		GameObject gameObject = new GameObject("EnemyBomber");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		Bomber bomber = gameObject.AddComponent<Bomber>();
		List<Vector3> list = new List<Vector3>();
		List<Buildable> all = Buildable.All;
		for (int i = 0; i < 4; i++)
		{
			Vector3 item;
			if (all != null && all.Count > 0)
			{
				Buildable buildable = all[UnityEngine.Random.Range(0, all.Count)];
				item = ((buildable != null) ? buildable.transform.position : baseCentre);
			}
			else
			{
				Vector2 vector = UnityEngine.Random.insideUnitCircle * 16f;
				item = baseCentre + new Vector3(vector.x, 0f, vector.y);
			}
			item.y = GameBootstrap.Hill(item.x, item.z);
			list.Add(item);
		}
		bomber.enemy = true;
		bomber.Init(baseCentre, list, 8f, EnemyBombImpact);
		return bomber;
	}

	internal static void EnemyBombImpact(Vector3 p)
	{
		float num = 30.25f;
		foreach (Buildable item in new List<Buildable>(Buildable.All))
		{
			if (item != null && (item.transform.position - p).sqrMagnitude <= num)
			{
				item.TakeDamage(95f);
			}
		}
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	public void CrashDown()
	{
		if (!(this == null))
		{
			QuestSystem.OnAirKill();
			Effects.Explosion(base.transform.position);
			Effects.AirBlast(base.transform.position, 12f);
			Effects.FlashLight(base.transform.position, 8f, 36f, new Color(1f, 0.6f, 0.25f));
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	public void Init(Vector3 center, List<Vector3> pts, float r, Action<Vector3> cb)
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
		points = pts;
		onImpact = cb;
		radius = r;
		dir = new Vector3(1f, 0f, 0.22f).normalized;
		pos = center - dir * 120f + Vector3.up * 56f;
		if (enemy)
		{
			speed = 46f;
			pos = center - dir * 175f + Vector3.up * 58f;
			nextDrop = 1.8f;
		}
		BuildTu95();
		base.transform.localScale = Vector3.one * 1.7f;
		if (enemy)
		{
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (renderer != null)
				{
					GameBootstrap.SetColor(renderer.gameObject, new Color(0.35f, 0.08f, 0.08f));
				}
			}
		}
		base.transform.position = pos;
		base.transform.rotation = Quaternion.LookRotation(dir);
	}

	private void BuildTu95()
	{
		Color c = new Color(0.62f, 0.64f, 0.67f);
		Color c2 = new Color(0.42f, 0.44f, 0.48f);
		Color c3 = new Color(0.22f, 0.32f, 0.42f);
		Color c4 = new Color(0.1f, 0.1f, 0.12f);
		Prim(PrimitiveType.Capsule, new Vector3(0f, 0f, 0f), new Vector3(1.6f, 8.5f, 1.6f), c, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Sphere, new Vector3(0f, 0.45f, 6.9f), new Vector3(1.3f, 1f, 1.7f), c3);
		Prim(PrimitiveType.Cube, new Vector3(5.6f, -0.1f, -0.3f), new Vector3(10f, 0.35f, 2.6f), c, new Vector3(0f, 22f, 0f));
		Prim(PrimitiveType.Cube, new Vector3(-5.6f, -0.1f, -0.3f), new Vector3(10f, 0.35f, 2.6f), c, new Vector3(0f, -22f, 0f));
		float[] array = new float[4] { 3.2f, 6.4f, -3.2f, -6.4f };
		foreach (float num in array)
		{
			float num2 = 1.4f - Mathf.Abs(num) * 0.3f;
			Prim(PrimitiveType.Cylinder, new Vector3(num, -0.5f, num2), new Vector3(0.75f, 1.7f, 0.75f), c2, new Vector3(90f, 0f, 0f));
			MakeProp(new Vector3(num, -0.5f, num2 + 2f), c4);
		}
		Prim(PrimitiveType.Cube, new Vector3(0f, 1.7f, -6.6f), new Vector3(0.35f, 3.4f, 2.4f), c, new Vector3(-25f, 0f, 0f));
		Prim(PrimitiveType.Cube, new Vector3(2.2f, 0.3f, -6.8f), new Vector3(4f, 0.3f, 1.6f), c, new Vector3(0f, 24f, 0f));
		Prim(PrimitiveType.Cube, new Vector3(-2.2f, 0.3f, -6.8f), new Vector3(4f, 0.3f, 1.6f), c, new Vector3(0f, -24f, 0f));
	}

	private void MakeProp(Vector3 localPos, Color c)
	{
		Transform transform = new GameObject("Prop").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		transform.localPosition = localPos;
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(0.22f, 2.9f, 0.12f);
		GameBootstrap.SetColor(obj, c);
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj2);
		UnityEngine.Object.Destroy(obj2.GetComponent<Collider>());
		obj2.transform.SetParent(transform, worldPositionStays: false);
		obj2.transform.localScale = new Vector3(2.9f, 0.22f, 0.12f);
		GameBootstrap.SetColor(obj2, c);
		props.Add(transform);
	}

	private void Prim(PrimitiveType type, Vector3 localPos, Vector3 scale, Color c, Vector3 euler = default(Vector3))
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localPosition = localPos;
		obj.transform.localEulerAngles = euler;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
	}

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		pos += dir * speed * Time.deltaTime;
		base.transform.position = pos;
		float zAngle = 2200f * Time.deltaTime;
		for (int i = 0; i < props.Count; i++)
		{
			if (props[i] != null)
			{
				props[i].Rotate(0f, 0f, zAngle, Space.Self);
			}
		}
		if (dropped < points.Count && life >= nextDrop)
		{
			nextDrop += 0.13f;
			Vector3 target = points[dropped++];
			new GameObject("Bomb").AddComponent<FallingBomb>().Init(new Vector3(target.x, pos.y, target.z), target, radius, onImpact);
		}
		if (dropped >= points.Count && life > 4.5f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
