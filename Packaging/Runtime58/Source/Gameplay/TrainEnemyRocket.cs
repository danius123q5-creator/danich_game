using UnityEngine;

public sealed class TrainEnemyRocket : MonoBehaviour
{
	internal const float Speed = 34f;

	private static Material trailMaterial;

	private DeathTrain owner;

	private Transform target;

	private Vector3 direction;

	private Vector3 targetOffset;

	private float expires;

	private int wave;

	internal static void Launch(DeathTrain train, Vector3 origin, Vector3 forward, int wave, Transform target, Vector3 aim)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		FieldScene.Changed(obj);
		obj.name = "Incoming zombie rocket";
		obj.transform.SetParent(train.transform);
		obj.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(forward) * Quaternion.Euler(90f, 0f, 0f));
		obj.transform.localScale = new Vector3(0.18f, 0.34f, 0.18f);
		obj.GetComponent<Collider>().enabled = false;
		GameBootstrap.SetColor(obj, new Color(1f, 0.45f, 0.09f));
		TrailRenderer trailRenderer = obj.AddComponent<TrailRenderer>();
		if (trailMaterial == null)
		{
			trailMaterial = new Material(GameBootstrap.LineShader());
		}
		trailRenderer.sharedMaterial = trailMaterial;
		trailRenderer.time = 0.48f;
		trailRenderer.startWidth = 0.21f;
		trailRenderer.endWidth = 0f;
		trailRenderer.startColor = new Color(1f, 0.63f, 0.2f);
		trailRenderer.endColor = new Color(0.31f, 0.27f, 0.19f, 0f);
		TrainEnemyRocket trainEnemyRocket = obj.AddComponent<TrainEnemyRocket>();
		trainEnemyRocket.owner = train;
		trainEnemyRocket.target = target;
		trainEnemyRocket.targetOffset = target.InverseTransformPoint(aim);
		trainEnemyRocket.direction = forward;
		trainEnemyRocket.wave = wave;
		trainEnemyRocket.expires = Time.time + 3f;
		train.AlertIncomingRocket();
	}

	private void Update()
	{
		if (owner == null || owner.Ending || owner.Won || GameRoot.BaseLost || Time.time >= expires)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			if (!GameRoot.IsPlaying)
			{
				return;
			}
			float num = 34f * Time.deltaTime;
			Vector3 position = base.transform.position;
			RaycastHit hitInfo;
			bool flag = Physics.SphereCast(position, 0.085f, direction, out hitInfo, num, -1048581, QueryTriggerInteraction.Ignore);
			float max = (flag ? hitInfo.distance : num);
			if (target != null)
			{
				Vector3 vector = target.TransformPoint(targetOffset);
				float num2 = Mathf.Clamp(Vector3.Dot(vector - position, direction), 0f, max);
				if ((position + direction * num2 - vector).sqrMagnitude < 0.25f)
				{
					owner.RocketImpact(position + direction * num2, wave);
					Object.Destroy(base.gameObject);
					return;
				}
			}
			if (flag)
			{
				owner.RocketImpact(hitInfo.point, wave);
				Object.Destroy(base.gameObject);
			}
			else
			{
				base.transform.position = position + direction * num;
			}
		}
	}
}
