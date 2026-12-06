using UnityEngine;

public class Core : MonoBehaviour
{
	public int team;

	public float MaxHealth = 2500f;

	public float Health;

	private Transform crystal;

	public static Core Create(Vector3 groundPos, int team)
	{
		GameObject gameObject = new GameObject((team == 0) ? "PlayerCore" : "EnemyCore");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = groundPos;
		Core core = gameObject.AddComponent<Core>();
		core.team = team;
		core.Health = core.MaxHealth;
		core.Build();
		FieldGeometry.Prop(core);
		return core;
	}

	private void Build()
	{
		Color c = ((team == 0) ? new Color(0.3f, 0.6f, 1f) : new Color(1f, 0.35f, 0.3f));
		Prim(PrimitiveType.Cube, new Vector3(0f, 1.2f, 0f), new Vector3(4.2f, 2.4f, 4.2f), new Color(0.28f, 0.3f, 0.34f), collider: true);
		crystal = Prim(PrimitiveType.Cube, new Vector3(0f, 4f, 0f), new Vector3(2.1f, 2.8f, 2.1f), c, collider: false, new Vector3(45f, 0f, 45f)).transform;
	}

	private void Update()
	{
		if (crystal != null)
		{
			crystal.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
		}
	}

	public void TakeDamage(float amount)
	{
		if (Health <= 0f)
		{
			return;
		}
		Health = Mathf.Max(0f, Health - amount);
		if (!(Health <= 0f))
		{
			return;
		}
		Effects.AirBlast(base.transform.position + Vector3.up * 2.5f, 32f);
		Effects.AirBlast(base.transform.position + Vector3.up * 2.5f, 18f);
		if (ZvZManager.Instance != null)
		{
			ZvZManager.Instance.OnCoreDestroyed(team);
		}
		foreach (Transform item in base.transform)
		{
			Object.Destroy(item.gameObject);
		}
	}

	private GameObject Prim(PrimitiveType t, Vector3 lp, Vector3 ls, Color c, bool collider, Vector3 euler = default(Vector3))
	{
		GameObject obj = GameObject.CreatePrimitive(t);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		if (!collider)
		{
			Object.Destroy(gameObject.GetComponent<Collider>());
		}
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = lp;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localScale = ls;
		GameBootstrap.SetColor(gameObject, c);
		return gameObject;
	}
}
