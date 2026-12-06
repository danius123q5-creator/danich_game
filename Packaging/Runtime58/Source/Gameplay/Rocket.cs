using UnityEngine;

public partial class Rocket : MonoBehaviour
{
	private Vector3 target;

	private float speed;

	private float blastRadius;

	private float blastDamage;

	private float life;

	private float nextPuff;

	private bool cosmetic;

	public static void LaunchCosmetic(Vector3 start, Vector3 target)
	{
		Spawn(start, target, 0f, 0f, 40f).cosmetic = true;
	}

	public static void Launch(Vector3 start, Vector3 target, float blastRadius, float blastDamage, float speed = 40f)
	{
		Spawn(start, target, blastRadius, blastDamage, speed);
		LanManager instance = LanManager.Instance;
		if (instance != null && instance.Active && instance.IsHost)
		{
			instance.FxRocket(start, target);
		}
	}

	private static Rocket Spawn(Vector3 start, Vector3 target, float blastRadius, float blastDamage, float speed)
	{
		GameObject gameObject = new GameObject("Rocket");
		VidnostLetuna.Povesit(gameObject);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = start;
		Vector3 forward = target - start;
		if (forward.sqrMagnitude > 0.001f)
		{
			gameObject.transform.rotation = Quaternion.LookRotation(forward);
		}
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
		obj.transform.localScale = new Vector3(0.18f, 0.35f, 0.18f);
		GameBootstrap.SetColor(obj, new Color(0.25f, 0.25f, 0.28f));
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj2);
		Object.Destroy(obj2.GetComponent<Collider>());
		obj2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj2.transform.localPosition = new Vector3(0f, 0f, 0.36f);
		obj2.transform.localScale = Vector3.one * 0.22f;
		GameBootstrap.SetColor(obj2, new Color(0.7f, 0.25f, 0.2f));
		GameObject obj3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj3);
		Object.Destroy(obj3.GetComponent<Collider>());
		obj3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj3.transform.localPosition = new Vector3(0f, 0f, -0.36f);
		obj3.transform.localScale = Vector3.one * 0.3f;
		GameBootstrap.SetColor(obj3, new Color(1f, 0.7f, 0.2f));
		Rocket rocket = gameObject.AddComponent<Rocket>();
		rocket.target = target;
		rocket.speed = speed;
		rocket.blastRadius = blastRadius;
		rocket.blastDamage = blastDamage;
		return rocket;
	}

	private void Update()
	{
		life += Time.deltaTime;
		Vector3 forward = target - base.transform.position;
		float num = speed * Time.deltaTime;
		Vector3 from=base.transform.position;
        Vector3 to=Vector3.MoveTowards(from,target,num);
        Zombie contact=cosmetic ? null : RocketContact.First(from,to,out to);
        base.transform.position=to;
        if(contact || forward.magnitude<=num || life>3f) {
            Explode(contact);
            return;
        }
        base.transform.rotation = Quaternion.LookRotation(forward);
		if (Time.time >= nextPuff)
		{
			nextPuff = Time.time + 0.02f;
			Effects.Burst(base.transform.position - base.transform.forward * 0.4f, new Color(0.55f, 0.55f, 0.55f), 2);
		}
	}

	private void Explode(Zombie directHit)
	{
		WeaponFireVisuals.Impact(transform.position, cosmetic ? 6f : blastRadius);
		if (!cosmetic)
		{
			Effects.Explosion(base.transform.position);
			float num = blastRadius * blastRadius;
			foreach (Zombie item in Zombie.All.ToArray())
			{
				if (item && !item.Defeated && (item==directHit || (item.transform.position - base.transform.position).sqrMagnitude < num))
				{
					item.TakeDamage(blastDamage);
				}
			}
		}
		Object.Destroy(base.gameObject);
	}
}
