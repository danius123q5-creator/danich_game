using UnityEngine;

public sealed class TrainRocketeer : MonoBehaviour
{
	private const int HitLayers = -1048581;

	private DeathTrain owner;

	private CharacterController controller;

	private Transform launcher;

	private float side;

	public float nextShot;

	private float verticalSpeed;

	internal Zombie Enemy { get; private set; }

	internal int Wave { get; private set; }

	public int Shots { get; private set; }

	internal void Initialize(DeathTrain train, Zombie enemy, int wave, float approachSide, Transform model)
	{
		owner = train;
		Enemy = enemy;
		Wave = wave;
		side = approachSide;
		launcher = model;
		controller = GetComponent<CharacterController>();
		nextShot = Time.time + 2.5f;
	}

	internal Vector3 SelectTarget(Vector3 origin, out Transform target)
	{
		target = null;
		Vector3 result = Vector3.zero;
		float num = FieldCliffAmbush.Range(62f, this);
		foreach (Transform wagon in owner.Wagons)
		{
			Vector3 vector = wagon.TransformPoint(new Vector3(side * 1.75f, 2.38f, 0f));
			float num2 = Vector3.Distance(origin, vector);
			if (!(num2 >= num))
			{
				num = num2;
				result = vector;
				target = wagon;
			}
		}
		float num3 = FieldCliffAmbush.Range(62f, this);
		foreach (Transform equipmentRoot in owner.EquipmentRoots)
		{
			if (equipmentRoot == null)
			{
				continue;
			}
			TrainEquipmentMarker component = equipmentRoot.GetComponent<TrainEquipmentMarker>();
			if (DeathTrain.IsRocketPowerTarget(component.Item) && owner.RocketTargetOnline(component))
			{
				Vector3 vector2 = equipmentRoot.position + Vector3.up * 0.55f;
				float num4 = Vector3.Distance(origin, vector2);
				if (!(num4 >= num3) && (!Physics.Raycast(origin, vector2 - origin, out var hitInfo, num4, -1048581, QueryTriggerInteraction.Ignore) || hitInfo.transform.IsChildOf(equipmentRoot) || !(hitInfo.distance < num4 - 0.55f)))
				{
					num3 = num4;
					result = vector2;
					target = equipmentRoot;
				}
			}
		}
		return result;
	}

	private void Update()
	{
		if (owner == null || owner.Ending || owner.Won || GameRoot.BaseLost || !GameRoot.IsPlaying)
		{
			return;
		}
		Vector3 position = base.transform.position;
		if (!FieldCliffAmbush.IsSentry(this))
		{
			Vector3 vector = Vector3.ProjectOnPlane(owner.Consist.TransformPoint(new Vector3(side * 24f, 0f, -6f)) - position, Vector3.up);
			verticalSpeed = (controller.isGrounded ? (-2f) : Mathf.Max(-22f, verticalSpeed - 20f * Time.deltaTime));
			controller.Move((Vector3.ClampMagnitude(vector, owner.Speed * 0.86f + 3f) + Vector3.up * verticalSpeed) * Time.deltaTime);
		}
		Vector3 forward = Vector3.ProjectOnPlane(owner.Consist.position - position, Vector3.up);
		if (forward.sqrMagnitude > 0.1f)
		{
			base.transform.rotation = Quaternion.LookRotation(forward);
		}
		if (Time.time < nextShot)
		{
			return;
		}
		nextShot = Time.time + 0.35f;
		Vector3 vector2 = launcher.position + launcher.forward * 0.65f;
		Transform target;
		Vector3 vector3 = SelectTarget(vector2, out target);
		if (target == null)
		{
			return;
		}
		float num = Vector3.Distance(vector3, vector2);
		if (!Physics.Raycast(vector2, vector3 - vector2, out var hitInfo, num, -1048581, QueryTriggerInteraction.Ignore) || hitInfo.transform.IsChildOf(owner.Consist))
		{
			Vector3 vector4 = vector3 - vector2;
			Vector3 vector5 = owner.Consist.forward * owner.TravelVelocity;
			float num2 = num / 34f;
			for (int i = 0; i < 3; i++)
			{
				num2 = (vector4 + vector5 * num2).magnitude / 34f;
			}
			TrainEnemyRocket.Launch(owner, vector2, (vector4 + vector5 * num2).normalized, Wave, target, vector3);
			Effects.Burst(vector2, new Color(1f, 0.54f, 0.14f), 8);
			Shots++;
			nextShot = Time.time + Mathf.Max(4.2f, 7f - (float)Wave * 0.25f);
		}
	}
}
