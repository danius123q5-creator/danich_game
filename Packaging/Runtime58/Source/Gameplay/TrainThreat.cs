using UnityEngine;

public sealed class TrainThreat : MonoBehaviour
{
	public DeathTrain Owner;

	public Zombie Enemy;

	public int Wave;

	private CharacterController controller;

	private Transform targetCar;

	private float side;

	private float nextAttack;

	private float nextClimb;

	private float climbTime;

	private float groundSpeed;

	private float boardingOffset;

	private Vector3 climbStart;

	private Vector3 climbEnd;

	private bool climbing;

	public bool Aboard { get; private set; }

	public void Setup(DeathTrain owner, Zombie enemy, int wave, Transform car, float approachSide)
	{
		Owner = owner;
		Enemy = enemy;
		Wave = wave;
		targetCar = car;
		side = approachSide;
		controller = GetComponent<CharacterController>();
		enemy.TrainAttacker = this;
		groundSpeed = enemy.MoveSpeed;
		if (car != null)
		{
			boardingOffset = Mathf.Clamp(car.InverseTransformPoint(base.transform.position).z * 0.62f, -3f, 3f);
		}
	}

	internal void StartAboard()
	{
		Aboard = true;
	}

	public Vector3 ApproachTarget(Vector3 fallback)
	{
		if (targetCar == null || Aboard || !Owner.IsNight)
		{
			return fallback;
		}
		return targetCar.TransformPoint(new Vector3(side * 3.15f, 0f, Mathf.Clamp(boardingOffset + Owner.TravelVelocity * 0.16f, -4.2f, 4.2f)));
	}

	public void Carry(Vector3 delta)
	{
		float num = Owner.CenterOfTrackAt(base.transform.position.z);
		if (climbing || (Aboard && base.transform.position.y > 1.72f && Mathf.Abs(base.transform.position.x - num) < 3.25f))
		{
			base.transform.position += new Vector3(Owner.CenterOfTrackAt(base.transform.position.z + delta.z) - num, 0f, delta.z);
		}
		else
		{
			Aboard = false;
		}
	}

	private void Update()
	{
		if (Owner == null || Owner.Ending || Owner.Won || !GameRoot.IsPlaying || GameRoot.BaseLost)
		{
			return;
		}
		if (targetCar != null && !Owner.IsCoupled(targetCar))
		{
			targetCar = null;
			Aboard = false;
			climbing = false;
			Enemy.ClimbingTrain = false;
		}
		Enemy.MoveSpeed = ((targetCar != null && !Aboard && Owner.IsNight) ? Mathf.Max(groundSpeed, Owner.Speed + 9f) : groundSpeed);
		if (climbing)
		{
			ContinueClimb();
			return;
		}
		if (!Aboard && targetCar != null && Owner.IsNight && Time.time >= nextClimb)
		{
			nextClimb = Time.time + 0.22f;
			TryClimb();
		}
		if (Time.time < nextAttack)
		{
			return;
		}
		nextAttack = Time.time + 1.2f;
		foreach (Transform wagon in Owner.Wagons)
		{
			if (Mathf.Abs(base.transform.position.z - wagon.position.z) < 5.5f && Mathf.Abs(base.transform.position.x - wagon.position.x) < 3.2f)
			{
				Owner.DamageWagon(wagon, 1.4f + (float)Wave * 0.24f);
				break;
			}
		}
	}

	private void TryClimb()
	{
		Vector3 vector = targetCar.InverseTransformPoint(base.transform.position);
		float num = ((targetCar == Owner.Wagons[0]) ? 7f : 4.5f);
		if (Mathf.Abs(vector.x) > 4.15f || Mathf.Abs(vector.x) < 1.9f || Mathf.Abs(vector.z) > num + 0.5f || vector.y > 1.6f)
		{
			return;
		}
		float num2 = Mathf.Clamp(vector.z, 0f - num + 0.7f, num - 0.7f);
		for (int i = 0; i < 5; i++)
		{
			float z = Mathf.Clamp(num2 + (float)(((i % 2 == 0) ? 1 : (-1)) * ((i + 1) / 2)) * 0.68f, 0f - num + 0.65f, num - 0.65f);
			float num3 = Owner.BoardingLane(targetCar, side, z);
			Vector3 position = new Vector3(side * num3, 1.93f, z);
			Vector3 vector2 = targetCar.TransformPoint(position);
			if (!Physics.CheckCapsule(vector2 + Vector3.up * 0.42f, vector2 + Vector3.up * 1.58f, 0.32f, -5, QueryTriggerInteraction.Ignore))
			{
				climbStart = vector;
				climbEnd = position;
				climbTime = 0f;
				climbing = true;
				Enemy.ClimbingTrain = true;
				break;
			}
		}
	}

	private void ContinueClimb()
	{
		climbTime += Time.deltaTime;
		float num = Mathf.Clamp01(climbTime / 0.85f);
		Vector3 position = Vector3.Lerp(climbStart, climbEnd, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.82f, num)));
		float num2 = 3.38f;
		position.y = ((num < 0.43f) ? Mathf.Lerp(climbStart.y, num2, num / 0.43f) : Mathf.Lerp(num2, climbEnd.y, Mathf.InverseLerp(0.75f, 1f, num)));
		controller.Move(targetCar.TransformPoint(position) - base.transform.position);
		if (!(num < 1f))
		{
			climbing = false;
			Enemy.ClimbingTrain = false;
			Vector3 vector = targetCar.InverseTransformPoint(base.transform.position);
			Aboard = vector.y > 1.74f && Mathf.Abs(vector.x - climbEnd.x) < 0.4f && Mathf.Abs(vector.z - climbEnd.z) < 0.5f;
			nextClimb = Time.time + 0.5f;
		}
	}
}
