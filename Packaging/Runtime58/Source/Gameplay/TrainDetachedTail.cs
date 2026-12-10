using System.Collections.Generic;
using UnityEngine;

public sealed class TrainDetachedTail : MonoBehaviour
{
	private DeathTrain train;

	private List<Transform> wheels;

	private float velocity;

	private float angle;

	private float sparkTimer;

	internal float Velocity => velocity;

	internal void Begin(DeathTrain owner, float initialVelocity, List<Transform> detachedWheels)
	{
		train = owner;
		velocity = initialVelocity;
		wheels = detachedWheels;
		ScatterSparks();
	}

	internal void Brake(float step)
	{
		if (step <= 0f || train == null || Mathf.Abs(velocity) < 0.001f)
		{
			return;
		}
		float num = Mathf.MoveTowards(velocity, 0f, 12f * step);
		float num2 = (velocity + num) * 0.5f * Mathf.Min(step, Mathf.Abs(velocity) / 12f);
		Vector3 position = base.transform.position;
		position.x += train.CenterOfTrackAt(position.z + num2) - train.CenterOfTrackAt(position.z);
		position.z += num2;
		base.transform.position = position;
		angle += num2 / 0.55f * 57.29578f;
		foreach (Transform wheel in wheels)
		{
			wheel.localRotation = Quaternion.Euler(angle, 0f, 90f);
		}
		velocity = num;
		sparkTimer -= step;
		if (sparkTimer <= 0f)
		{
			ScatterSparks();
			sparkTimer = 0.18f;
		}
	}

	private void Update()
	{
		if (GameRoot.IsPlaying)
		{
			Brake(Time.deltaTime);
		}
		if (train != null && Mathf.Abs(train.Consist.position.z - base.transform.position.z) > 1800f)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void ScatterSparks()
	{
		Effects.Burst(base.transform.position + new Vector3(0f, 1.05f, 0f), new Color(1f, 0.69f, 0.18f), 14);
	}
}
