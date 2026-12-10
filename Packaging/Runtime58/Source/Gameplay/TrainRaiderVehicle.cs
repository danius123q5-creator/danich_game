using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class TrainRaiderVehicle : MonoBehaviour
{
	private DeathTrain owner;

	private Transform target;

	private Zombie rider;

	private List<Transform> tires;

	private Mesh chassisMesh;

	private Vector3 travelVelocity;

	private float side;

	private float health;

	private float nextShot;

	private float closeTime;

	private float retreatTime;

	private float spin;

	private bool destroyed;

	private bool jumping;

	private float leapTime;

	private Vector3 landing;

	public int Wave { get; private set; }

	internal int ShotsFired { get; private set; }

	public bool HasRaider
	{
		get
		{
			if (!destroyed && rider != null)
			{
				return !rider.Defeated;
			}
			return false;
		}
	}

	public void Initialize(DeathTrain train, Zombie enemy, Transform wagon, List<Transform> wheels, int wave, float flank, int index)
	{
		owner = train;
		rider = enemy;
		target = wagon;
		tires = wheels;
		Wave = wave;
		side = flank;
		Transform transform = base.transform.Find("Welded rusted truck frame");
		if (transform != null)
		{
			chassisMesh = transform.GetComponent<MeshFilter>().sharedMesh;
		}
		health = 145 + wave * 24;
		nextShot = 0.4f + (float)index * 0.21f;
	}

	internal void Pursue(float dt)
	{
		if (dt <= 0f || destroyed)
		{
			return;
		}
		if (!owner.IsNight || !HasRaider)
		{
			if (rider != null && !rider.Defeated)
			{
				UnityEngine.Object.Destroy(rider.gameObject);
				rider = null;
			}
			retreatTime += dt;
			travelVelocity = base.transform.forward * 13f + Vector3.right * side * 4f;
			base.transform.position += travelVelocity * dt;
			if (retreatTime > 6f)
			{
				Retire();
			}
			return;
		}
		if (!owner.IsCoupled(target))
		{
			target = owner.Wagons[owner.Wagons.Count - 1];
			jumping = false;
			closeTime = 0f;
		}
		float num = ((!owner.ReverseTravel) ? 1 : (-1));
		Vector3 position = base.transform.position;
		float num2 = target.position.z + num * 0.4f;
		float f = num2 - position.z;
		float z = Mathf.MoveTowards(position.z, num2, (owner.Speed + 8.5f + (float)Wave * 0.45f) * dt);
		float num3 = Mathf.Abs(f);
		float num4 = ((num3 > 25f) ? 11f : ((num3 > 10f) ? 7.5f : 4.25f));
		float num5 = Mathf.MoveTowards(position.x, owner.CenterOfTrackAt(z) + side * num4, (7f + (float)Wave * 0.4f) * dt);
		float num6 = position.y;
		if (Physics.Raycast(new Vector3(num5, 12f, z), Vector3.down, out var hitInfo, 28f, 1, QueryTriggerInteraction.Ignore) && !hitInfo.transform.IsChildOf(base.transform) && !hitInfo.transform.IsChildOf(owner.Consist))
		{
			num6 = Mathf.MoveTowards(num6, hitInfo.point.y, dt * 8f);
		}
		Vector3 vector = new Vector3(num5, num6, z);
		travelVelocity = (vector - position) / dt;
		Vector3 forward = vector - position;
		forward.y = 0f;
		if (forward.sqrMagnitude > 0.0001f && forward.z * num >= 0f)
		{
			base.transform.rotation = Quaternion.RotateTowards(base.transform.rotation, Quaternion.LookRotation(forward), dt * 100f);
		}
		base.transform.position = vector;
		spin += forward.magnitude / 0.47f * 57.29578f;
		foreach (Transform tire in tires)
		{
			tire.localRotation = Quaternion.Euler(spin, 0f, 90f);
		}
		Vector3 vector2 = base.transform.TransformPoint(new Vector3(0f, 1.16f, -1.32f));
		if (jumping)
		{
			leapTime += dt;
			float num7 = Mathf.Clamp01(leapTime / 0.82f);
			rider.transform.position = Vector3.Lerp(vector2, target.TransformPoint(landing), Mathf.SmoothStep(0f, 1f, num7)) + Vector3.up * (Mathf.Sin(num7 * MathF.PI) * 1.75f);
			if (num7 >= 1f)
			{
				owner.FinishVehicleBoarding(rider, target, side, Wave, landing);
				rider = null;
			}
			return;
		}
		rider.transform.position = vector2;
		Vector3 vector3 = target.position + Vector3.up * 2.35f - rider.transform.position;
		Vector3 forward2 = new Vector3(vector3.x, 0f, vector3.z);
		if (forward2.sqrMagnitude > 0.01f)
		{
			rider.transform.rotation = Quaternion.LookRotation(forward2);
		}
		nextShot -= dt;
		if (num3 < 31f && nextShot <= 0f)
		{
			nextShot = Mathf.Max(0.55f, 1.95f - (float)Wave * 0.12f);
			Shoot();
		}
		closeTime = ((num3 < 1.6f && Mathf.Abs(num5 - target.position.x) < 5f) ? (closeTime + dt) : 0f);
		if (closeTime > 2.8f && owner.FindRaiderLanding(target, side, out landing))
		{
			jumping = true;
			leapTime = 0f;
		}
	}

	private void Shoot()
	{
		Vector3 vector = rider.transform.position + Vector3.up * 1.34f + rider.transform.forward * 0.64f;
		Vector3 vector2 = target.position + new Vector3(0f, 2.45f, 0f);
		PlayerController player = owner.Player;
		if (player != null && player.Health > 0f && Vector3.Distance(player.transform.position, vector) < 24f)
		{
			vector2 = player.transform.position + Vector3.up * 1.12f;
		}
		Vector3 vector3 = vector2 - vector;
		float magnitude = vector3.magnitude;
		if (magnitude < 0.1f)
		{
			return;
		}
		Vector3 direction = vector3 / magnitude;
		RaycastHit[] array = SortedHits(vector, direction, magnitude + 0.6f);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (raycastHit.transform.IsChildOf(base.transform) || raycastHit.transform.IsChildOf(rider.transform))
			{
				continue;
			}
			vector2 = raycastHit.point;
			if (player != null && raycastHit.transform.GetComponentInParent<PlayerController>() == player)
			{
				player.TakeDamage(4f + (float)Wave * 1.35f);
			}
			else if (raycastHit.transform.IsChildOf(owner.Consist))
			{
				TrainEquipmentMarker componentInParent = raycastHit.transform.GetComponentInParent<TrainEquipmentMarker>();
				if (componentInParent == null || !DeathTrainCatalogue.IsShield(componentInParent.Item))
				{
					owner.DamageTrainAt(raycastHit.point, 2.6f + (float)Wave * 0.7f);
				}
			}
			break;
		}
		ShotsFired++;
		Effects.Tracer(vector, vector2);
		Effects.GunShot(vector);
		Effects.MuzzleFlash(vector);
	}

	private static RaycastHit[] SortedHits(Vector3 origin, Vector3 direction, float distance)
	{
		RaycastHit[] array = Physics.RaycastAll(origin, direction, distance, -1048581, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit left, RaycastHit right) => left.distance.CompareTo(right.distance));
		return array;
	}

	public void TakeDamage(float damage)
	{
		if (destroyed || damage <= 0f)
		{
			return;
		}
		health -= damage;
		if (!(health > 0f))
		{
			Vector3 vector = base.transform.position + Vector3.up;
			Effects.Explosion(vector);
			TrainVehicleBlast.Emit(vector, travelVelocity, chassisMesh, owner.RaiderEffectsCamera);
			if (HasRaider)
			{
				rider.TakeDamage(rider.MaxHealth + 1f, "Взрыв машины");
			}
			Retire();
		}
	}

	internal void Retire()
	{
		if (!destroyed)
		{
			destroyed = true;
			if (rider != null && !rider.Defeated)
			{
				rider.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(rider.gameObject);
			}
			base.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
