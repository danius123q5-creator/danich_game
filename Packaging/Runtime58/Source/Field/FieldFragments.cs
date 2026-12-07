using System.Collections.Generic;
using UnityEngine;

public static class FieldFragments
{
	private static readonly Queue<GameObject> active = new Queue<GameObject>();

	internal static void Clear()
	{
		while (active.Count > 0)
		{
			var fragment = active.Dequeue();
			if (fragment) Object.Destroy(fragment);
		}
	}

	public static void Spawn(string name, Vector3 p, Quaternion rotation, Vector3 size, Color color, Vector3 velocity)
	{
		if (!UISettings.RealisticDestruction) return;
		while (active.Count > 0 && !active.Peek())
		{
			active.Dequeue();
		}
		if (active.Count >= 160)
		{
			Object.Destroy(active.Dequeue());
		}
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
		gameObject.name = name;
		gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
		gameObject.transform.SetPositionAndRotation(p, rotation);
		gameObject.transform.localScale = size;
		gameObject.layer = 2;
		GameBootstrap.SetColor(gameObject, color);
		FieldSurfaces.Apply(gameObject.GetComponent<Renderer>());
		Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
		rigidbody.mass = 0.25f;
		rigidbody.linearVelocity = velocity;
		rigidbody.angularVelocity = Random.insideUnitSphere * 7f;
		active.Enqueue(gameObject);
		Object.Destroy(gameObject, 4.5f);
	}
}
