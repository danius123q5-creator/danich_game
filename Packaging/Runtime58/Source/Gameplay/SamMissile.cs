using UnityEngine;

public partial class SamMissile : MonoBehaviour
{
	private Bird target;

	private Bomber bomber;

	private Vector3 lastAim;

	private float life;

	private const float Speed = 60f;

	private bool miss;

	private Vector3 vel;

	private static SamMissile Create(Vector3 from)
	{
		GameObject gameObject = new GameObject("SamMissile");
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = from;
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(0.22f, 0.6f, 0.22f);
		obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		GameBootstrap.SetColor(obj, new Color(0.35f, 0.35f, 0.38f));
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj2);
		Object.Destroy(obj2.GetComponent<Collider>());
		obj2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj2.transform.localPosition = new Vector3(0f, 0f, -0.6f);
		obj2.transform.localScale = Vector3.one * 0.35f;
		GameBootstrap.SetColor(obj2, new Color(1f, 0.7f, 0.25f));
		FieldSamTrail.Attach(gameObject);
		VidnostLetuna.Povesit(gameObject);
		return gameObject.AddComponent<SamMissile>();
	}

	public static void Launch(Vector3 from, Bird target, bool willMiss = false)
	{
		SamMissile samMissile = Create(from);
		samMissile.target = target;
		samMissile.lastAim = ((target != null) ? target.transform.position : (from + Vector3.up * 20f));
		samMissile.SetupMiss(from, willMiss);
	}

	public static void LaunchAtBomber(Vector3 from, Bomber b, bool willMiss = false)
	{
		SamMissile samMissile = Create(from);
		samMissile.bomber = b;
		samMissile.lastAim = ((b != null) ? b.transform.position : (from + Vector3.up * 40f));
		samMissile.SetupMiss(from, willMiss);
	}

	private void SetupMiss(Vector3 from, bool willMiss)
	{
		if (willMiss)
		{
			miss = true;
			Vector3 vector = lastAim - from;
			vector.y = Mathf.Max(vector.y, 3f);
			vector = ((vector.sqrMagnitude > 0.01f) ? vector.normalized : Vector3.up);
			Quaternion quaternion = Quaternion.AngleAxis(Random.Range(8f, 18f) * ((Random.value < 0.5f) ? (-1f) : 1f), Vector3.up) * Quaternion.AngleAxis(Random.Range(-10f, 4f), Vector3.right);
			vel = quaternion * vector * 60f;
		}
	}

	private void Update()
	{
		life += Time.deltaTime;
		if (miss)
		{
			UpdateMiss();
			return;
		}
		if (bomber != null)
		{
			lastAim = bomber.transform.position;
		}
		else if (target != null)
		{
			lastAim = target.transform.position;
		}
		Vector3 vector = lastAim - base.transform.position;
		float magnitude = vector.magnitude;
		bool flag = bomber == null && target == null;
		if (magnitude < 1.8f || life > 6f || (flag && magnitude < 3f))
		{
			Detonate();
			return;
		}
		Vector3 vector2 = ((magnitude > 0.001f) ? (vector / magnitude) : base.transform.forward);
		base.transform.position += vector2 * 60f * Time.deltaTime;
		base.transform.rotation = Quaternion.LookRotation(vector2);
		Effects.Burst(base.transform.position, new Color(0.6f, 0.6f, 0.6f), 1);
	}

	private void UpdateMiss()
	{
		vel.y -= 22f * Time.deltaTime;
		base.transform.position += vel * Time.deltaTime;
		if (vel.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.LookRotation(vel.normalized);
		}
		Effects.Burst(base.transform.position, new Color(0.6f, 0.6f, 0.6f), 1);
		float num = GameBootstrap.Hill(base.transform.position.x, base.transform.position.z);
		if (base.transform.position.y <= num + 0.3f || life > 9f)
		{
			Vector3 position = base.transform.position;
			position.y = num + 0.2f;
			WeaponFireVisuals.Impact(position, 5f);
			Sam.Unclaim(target);
			Object.Destroy(base.gameObject);
		}
	}

	private void Detonate()
	{
		FieldGameplay.AirPop(this);
		if (bomber != null)
		{
			bomber.CrashDown();
		}
		else if (target != null)
		{
			target.ShootDown(bySam: true);
		}
		WeaponFireVisuals.Impact(base.transform.position, 5f);
		Sam.Unclaim(target);
		Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		Sam.Unclaim(target);
	}
}
