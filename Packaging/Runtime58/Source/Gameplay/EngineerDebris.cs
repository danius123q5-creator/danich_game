using System.Collections.Generic;
using UnityEngine;

public sealed class EngineerDebris : MonoBehaviour
{
	private static readonly Queue<EngineerDebris> live = new Queue<EngineerDebris>();

	public static int ActiveCount;

	public static int Emitted;

	public static int CollisionEvents;

	private float expires;

	private bool counted;

	public static void Emit(Vector3 point, Vector3 impulse, Color color, int count)
	{
		if (!UISettings.RealisticDestruction || !NearEffects.Visible(point))
		{
			return;
		}
		count = Mathf.Clamp(Mathf.RoundToInt((float)count * EngineerGraphics.Effects), 1, 16);
		for (int i = 0; i < count; i++)
		{
			while (live.Count >= 64)
			{
				EngineerDebris engineerDebris = live.Dequeue();
				if (engineerDebris != null)
				{
					engineerDebris.Retire();
					Object.Destroy(engineerDebris.gameObject);
				}
			}
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
			FieldScene.Changed(obj);
			GameObject gameObject = obj;
			gameObject.name = "Physical masonry fragment";
			gameObject.layer = 2;
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
			}
			gameObject.transform.position = point + Random.insideUnitSphere * 0.16f;
			gameObject.transform.rotation = Random.rotation;
			float num = Random.Range(0.07f, 0.17f);
			gameObject.transform.localScale = new Vector3(num, num * 0.65f, num * 1.3f);
			GameBootstrap.SetColor(gameObject, color);
			Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
			rigidbody.mass = Mathf.Max(0.15f, num * num * num * 1800f);
			rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
			rigidbody.linearVelocity = impulse + Random.insideUnitSphere * 2f + Vector3.up * 2f;
			rigidbody.angularVelocity = Random.insideUnitSphere * 8f;
			rigidbody.solverIterations = 8;
			EngineerDebris engineerDebris2 = gameObject.AddComponent<EngineerDebris>();
			engineerDebris2.expires = Time.time + 7f;
			engineerDebris2.counted = true;
			live.Enqueue(engineerDebris2);
			ActiveCount++;
			Emitted++;
		}
	}

	private void OnCollisionEnter(Collision collision)
	{
		CollisionEvents++;
	}

	private void Update()
	{
		if (!UISettings.RealisticDestruction || Time.time >= expires)
		{
			Retire();
			Object.Destroy(base.gameObject);
		}
	}

	private void Retire()
	{
		if (counted)
		{
			counted = false;
			ActiveCount--;
		}
	}

	private void OnDestroy()
	{
		Retire();
	}
}
