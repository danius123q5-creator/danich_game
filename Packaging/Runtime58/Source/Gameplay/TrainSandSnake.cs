using System;
using UnityEngine;

public sealed class TrainSandSnake : MonoBehaviour
{
	private const int BodySegments = 24;

	private readonly Transform[] body = new Transform[24];

	private DeathTrain owner;

	private Transform wagon;

	private Transform head;

	private float side;

	private float winding = -1f;

	private float phase;

	private float nextDamage;

	internal Zombie Enemy { get; private set; }

	internal int Wave { get; private set; }

	internal bool Wrapped => winding >= 1f;

	internal bool IsAttached => winding >= 0f;

	internal int TurretAimPoints => 1 + body.Length / 2;

	internal Vector3 TurretAimPoint(int index)
	{
		if (index != 0)
		{
			return body[(index - 1) * 2].position;
		}
		return base.transform.position + Vector3.up * 0.05f;
	}

	internal void Initialize(DeathTrain train, Zombie enemy, Transform target, float approachSide, int wave)
	{
		owner = train;
		Enemy = enemy;
		wagon = target;
		side = approachSide;
		Wave = wave;
		head = new GameObject("Desert serpent head").transform;
		head.SetParent(base.transform, worldPositionStays: false);
		Segment(head, "Angular head", Vector3.zero, new Vector3(0.96f, 0.48f, 1.35f), new Color(0.5f, 0.33f, 0.14f), hitbox: false);
		Segment(head, "Jaw", new Vector3(0f, -0.15f, 0.26f), new Vector3(0.74f, 0.17f, 0.92f), new Color(0.25f, 0.18f, 0.09f), hitbox: false);
		for (int i = -1; i <= 1; i += 2)
		{
			Segment(head, "Amber eye", new Vector3((float)i * 0.39f, 0.11f, 0.34f), new Vector3(0.13f, 0.12f, 0.16f), new Color(1f, 0.54f, 0.07f), hitbox: false);
		}
		for (int j = 0; j < body.Length; j++)
		{
			float num = Mathf.Lerp(0.83f, 0.26f, (float)j / (float)(body.Length - 1));
			Color color = ((j % 3 == 0) ? new Color(0.44f, 0.31f, 0.13f) : new Color(0.62f, 0.45f, 0.23f));
			body[j] = Segment(base.transform, "Scaled body " + j, new Vector3(0f, 0f, -0.7f * (float)(j + 1)), new Vector3(num, num * 0.92f, (j < 19) ? 1.08f : 0.83f), color, j % 2 == 0);
		}
	}

	private static Transform Segment(Transform parent, string name, Vector3 position, Vector3 size, Color color, bool hitbox)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj);
		obj.name = name;
		obj.layer = 20;
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.transform.localPosition = position;
		obj.transform.localScale = size;
		GameBootstrap.SetColor(obj, color);
		Collider component = obj.GetComponent<Collider>();
		if (!hitbox)
		{
			component.enabled = false;
			UnityEngine.Object.Destroy(component);
		}
		return obj.transform;
	}

	private Vector3 Coil(float t)
	{
		float f = side * (t * MathF.PI * 2.72f + phase * 0.24f);
		float num = owner.SerpentWidth(wagon);
		return wagon.TransformPoint(new Vector3(Mathf.Cos(f) * num, 2.75f + Mathf.Sin(f) * 2.38f, Mathf.Lerp(3.3f, -3.75f, t)));
	}

	private void Update()
	{
		if (owner == null || wagon == null || owner.Ending || owner.Won || GameRoot.BaseLost || !GameRoot.IsPlaying)
		{
			return;
		}
		if (!owner.IsCoupled(wagon))
		{
			wagon = owner.Wagons[owner.Wagons.Count - 1];
			winding = -1f;
		}
		phase += Time.deltaTime;
		if (winding < 0f)
		{
			Transform transform = owner.Wagons[owner.Wagons.Count - 1];
			Vector3 vector = wagon.TransformPoint(new Vector3(side * (owner.SerpentWidth(wagon) + 0.52f), 0.48f, -3.6f));
			float x = side * (owner.SerpentWidth(wagon) + 0.52f);
			if (base.transform.position.z < transform.position.z - 5f)
			{
				vector.x = x;
			}
			base.transform.position = Vector3.MoveTowards(base.transform.position, vector, (owner.Speed + 11f) * Time.deltaTime);
			if (Vector3.Distance(base.transform.position, vector) < 1.2f)
			{
				winding = 0f;
				owner.WarnSerpent();
			}
		}
		if (winding >= 0f)
		{
			winding = Mathf.Min(1f, winding + Time.deltaTime * 0.72f);
		}
		float t = Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, winding));
		Vector3 position = base.transform.position;
		base.transform.position = Vector3.Lerp(position, Coil(0f), t);
		Vector3 vector2 = base.transform.position;
		for (int i = 0; i < body.Length; i++)
		{
			float t2 = ((float)i + 1f) / (float)body.Length;
			float num = (float)(i + 1) * 0.76f;
			Vector3 vector3 = Vector3.Lerp(position + new Vector3(Mathf.Sin(phase * 7f - num * 0.7f) * 0.82f, 0f, 0f - num), Coil(t2), t);
			body[i].position = vector3;
			Vector3 forward = vector2 - vector3;
			if (forward.sqrMagnitude > 0.001f)
			{
				body[i].rotation = Quaternion.LookRotation(forward);
				Vector3 localScale = body[i].localScale;
				localScale.z = Mathf.Max(0.88f, forward.magnitude * 1.3f);
				body[i].localScale = localScale;
			}
			vector2 = vector3;
		}
		Vector3 forward2 = base.transform.position - body[0].position;
		if (forward2.sqrMagnitude > 0.001f)
		{
			head.rotation = Quaternion.LookRotation(forward2);
		}
		if (Wrapped && Time.time >= nextDamage)
		{
			nextDamage = Time.time + 1.25f;
			owner.DamageWagon(wagon, 15f + (float)Wave * 1.3f);
		}
	}
}
