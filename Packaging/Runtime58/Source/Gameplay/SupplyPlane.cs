using System;
using UnityEngine;

public partial class SupplyPlane : MonoBehaviour
{
	private const float FlyHeight = 46f;

	private const float MaxTravel = 340f;

	private Vector3 dir;

	private float speed = 30f;

	private float traveled;

	private Transform prop;

	private PlayerController target;

	private bool dropped;

	private float lastDistSq = float.MaxValue;

	public static void SpawnOver(PlayerController player)
	{
		if (!(player == null))
		{
			float f = UnityEngine.Random.value * MathF.PI * 2f;
			Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 position = player.transform.position + Vector3.up * 46f - vector * 180f;
			GameObject gameObject = new GameObject("SupplyPlane");
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World);
			}
			gameObject.transform.position = position;
			gameObject.transform.rotation = Quaternion.LookRotation(vector);
			SupplyPlane supplyPlane = gameObject.AddComponent<SupplyPlane>();
			supplyPlane.dir = vector;
			supplyPlane.target = player;
			supplyPlane.BuildModel();
		}
	}

	private void BuildModel()
	{
		Color c = new Color(0.32f, 0.42f, 0.2f);
		Color c2 = new Color(0.18f, 0.24f, 0.12f);
		Color c3 = new Color(0.36f, 0.46f, 0.24f);
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		obj.transform.localScale = new Vector3(1.1f, 3.2f, 1.1f);
		GameBootstrap.SetColor(obj, c);
		MakeWing(new Vector3(0f, 1.1f, 0.4f), 9f, c3);
		MakeWing(new Vector3(0f, -0.4f, 0.4f), 8f, c3);
		MakeStrut(new Vector3(-2.6f, 0.35f, 0.4f), c2);
		MakeStrut(new Vector3(2.6f, 0.35f, 0.4f), c2);
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj2);
		UnityEngine.Object.Destroy(obj2.GetComponent<Collider>());
		obj2.transform.SetParent(base.transform, worldPositionStays: false);
		obj2.transform.localScale = new Vector3(0.2f, 1.4f, 1.4f);
		obj2.transform.localPosition = new Vector3(0f, 0.6f, -3.4f);
		GameBootstrap.SetColor(obj2, c);
		GameObject obj3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj3);
		UnityEngine.Object.Destroy(obj3.GetComponent<Collider>());
		obj3.transform.SetParent(base.transform, worldPositionStays: false);
		obj3.transform.localScale = new Vector3(3.4f, 0.16f, 1.2f);
		obj3.transform.localPosition = new Vector3(0f, 0f, -3.4f);
		GameBootstrap.SetColor(obj3, c);
		prop = new GameObject("Prop").transform;
		prop.SetParent(base.transform, worldPositionStays: false);
		prop.localPosition = new Vector3(0f, 0f, 3.6f);
		GameObject obj4 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj4);
		UnityEngine.Object.Destroy(obj4.GetComponent<Collider>());
		obj4.transform.SetParent(prop, worldPositionStays: false);
		obj4.transform.localScale = new Vector3(0.15f, 3f, 0.15f);
		GameBootstrap.SetColor(obj4, c2);
	}

	private void MakeWing(Vector3 pos, float span, Color c)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(span, 0.16f, 1.5f);
		obj.transform.localPosition = pos;
		GameBootstrap.SetColor(obj, c);
	}

	private void MakeStrut(Vector3 pos, Color c)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(0.12f, 1.5f, 0.12f);
		obj.transform.localPosition = pos;
		GameBootstrap.SetColor(obj, c);
	}

	private void Update()
	{
		base.transform.position += dir * speed * Time.deltaTime;
		traveled += speed * Time.deltaTime;
		if (prop != null)
		{
			prop.localRotation = Quaternion.Euler(0f, 0f, Time.time * 1400f);
		}
		if (!dropped && target != null)
		{
			Vector3 position = base.transform.position;
			position.y = 0f;
			Vector3 position2 = target.transform.position;
			position2.y = 0f;
			float sqrMagnitude = (position - position2).sqrMagnitude;
			if (traveled > 40f && sqrMagnitude > lastDistSq)
			{
				dropped = true;
				Vector3 position3 = target.transform.position;
				Vector2 vector = UnityEngine.Random.insideUnitCircle.normalized * 6f;
				SupplyCrate.Drop(new Vector3(position3.x + vector.x, base.transform.position.y, position3.z + vector.y), target);
			}
			lastDistSq = sqrMagnitude;
		}
		if (traveled >= 340f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
