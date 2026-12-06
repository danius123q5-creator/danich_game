using UnityEngine;

public partial class SupplyCrate : MonoBehaviour
{
	private const int MetalReward = 2500;

	private const int OilReward = 1800;

	private const float FallSpeed = 7f;

	private const float PickupRadius = 4.5f;

	private const float MaxLife = 120f;

	private PlayerController target;

	private Transform chute;

	private Transform beacon;

	private bool landed;

	private float groundY;

	private float age;

	public static void Drop(Vector3 pos, PlayerController forPlayer) { CreateShared(pos,forPlayer); }

	private static SupplyCrate CreateShared(Vector3 pos, PlayerController forPlayer)
	{
		GameObject gameObject = new GameObject("SupplyCrate");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = pos;
		SupplyCrate supplyCrate = gameObject.AddComponent<SupplyCrate>();
		supplyCrate.target = forPlayer;
		supplyCrate.groundY = GameBootstrap.Hill(pos.x, pos.z);
		supplyCrate.BuildModel();
		return supplyCrate;
	}

	private void BuildModel()
	{
		Color c = new Color(0.45f, 0.3f, 0.15f);
		Color c2 = new Color(0.85f, 0.7f, 0.15f);
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(1.6f, 1.4f, 1.6f);
		obj.transform.localPosition = new Vector3(0f, 0.7f, 0f);
		GameBootstrap.SetColor(obj, c);
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj2);
		Object.Destroy(obj2.GetComponent<Collider>());
		obj2.transform.SetParent(base.transform, worldPositionStays: false);
		obj2.transform.localScale = new Vector3(1.7f, 0.28f, 1.7f);
		obj2.transform.localPosition = new Vector3(0f, 0.7f, 0f);
		GameBootstrap.SetColor(obj2, c2);
		beacon = new GameObject("Beacon").transform;
		beacon.SetParent(base.transform, worldPositionStays: false);
		beacon.localPosition = new Vector3(0f, 1.5f, 0f);
		GameObject obj3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj3);
		Object.Destroy(obj3.GetComponent<Collider>());
		obj3.transform.SetParent(beacon, worldPositionStays: false);
		obj3.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
		GameBootstrap.SetColor(obj3, new Color(0.2f, 1f, 0.4f));
		GameObject obj4 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj4);
		Object.Destroy(obj4.GetComponent<Collider>());
		obj4.transform.SetParent(base.transform, worldPositionStays: false);
		obj4.transform.localScale = new Vector3(0.22f, 18f, 0.22f);
		obj4.transform.localPosition = new Vector3(0f, 18f, 0f);
		GameBootstrap.SetColor(obj4, new Color(0.3f, 1f, 0.5f));
		chute = new GameObject("Chute").transform;
		chute.SetParent(base.transform, worldPositionStays: false);
		chute.localPosition = new Vector3(0f, 3.6f, 0f);
		GameObject obj5 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj5);
		Object.Destroy(obj5.GetComponent<Collider>());
		obj5.transform.SetParent(chute, worldPositionStays: false);
		obj5.transform.localScale = new Vector3(3.2f, 1.6f, 3.2f);
		GameBootstrap.SetColor(obj5, new Color(0.85f, 0.85f, 0.82f));
		FieldGeometry.Prop(this);
	}

	private void Update()
	{
		age += Time.deltaTime;
		if (!landed)
		{
			base.transform.position += Vector3.down * 7f * Time.deltaTime;
			if (base.transform.position.y <= groundY)
			{
				Vector3 position = base.transform.position;
				position.y = groundY;
				base.transform.position = position;
				landed = true;
				if (chute != null)
				{
					Object.Destroy(chute.gameObject);
				}
				Effects.Burst(base.transform.position + Vector3.up * 0.5f, new Color(0.6f, 0.45f, 0.2f), 12);
			}
		}
		else if (beacon != null)
		{
			beacon.localPosition = new Vector3(0f, 1.5f + Mathf.Sin(age * 3f) * 0.15f, 0f);
		}
		if (target != null && !target.IsDead)
		{
			Vector3 position2 = base.transform.position;
			position2.y = 0f;
			Vector3 position3 = target.transform.position;
			position3.y = 0f;
			if ((position2 - position3).sqrMagnitude < 20.25f)
			{
				Collect();
				return;
			}
		}
		if (age > 120f || base.transform.position.y < -30f)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void Collect()
	{
		target.AddMetal(2500);
		target.AddOil(1800);
		QuestSystem.OnSupplyCrate();
		Effects.Upgrade(base.transform.position + Vector3.up * 0.7f);
		Effects.Burst(base.transform.position + Vector3.up * 0.7f, new Color(0.2f, 1f, 0.4f), 26);
		Object.Destroy(base.gameObject);
	}
}
