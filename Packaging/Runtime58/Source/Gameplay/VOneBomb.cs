using UnityEngine;

public partial class VOneBomb : MonoBehaviour
{
	private Zombie target;

	private Vector3 launch;

	private Vector3 lastAim;

	private float blastR;

	private float dmg;

	private float life;

	private float flightTime;

	public static void Launch(Vector3 from, Zombie target, float blastR, float dmg) { CreateShared(from,target,blastR,dmg); }

	private static VOneBomb CreateShared(Vector3 from, Zombie target, float blastR, float dmg)
	{
		GameObject gameObject = new GameObject("VOneBomb");
		VidnostLetuna.Povesit(gameObject);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = from;
		Models.BuildVOne(gameObject.transform);
		gameObject.transform.localScale = Vector3.one * 2.6f;
		VOneBomb vOneBomb = gameObject.AddComponent<VOneBomb>();
		vOneBomb.target = target;
		vOneBomb.blastR = blastR;
		vOneBomb.dmg = dmg;
		vOneBomb.launch = from;
		vOneBomb.lastAim = ((target != null) ? target.transform.position : (from + Vector3.forward * 10f));
		float num = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(vOneBomb.lastAim.x, vOneBomb.lastAim.z));
		vOneBomb.flightTime = Mathf.Clamp(num / 110f + 2f, 2.5f, 13f);
		DroneTargets.Claim(target);
		return vOneBomb;
	}

	private void OnDestroy()
	{
		DroneTargets.Release(target);
	}

	private void Update()
	{
		life += Time.deltaTime;
		if (target != null)
		{
			lastAim = target.transform.position;
		}
		float num = Mathf.Clamp01(life / flightTime);
		Vector3 position = base.transform.position;
		Vector3 vector = DroneFlight.Path(launch, lastAim, num);
		Zombie contact=RocketContact.First(position,vector,out vector);
		base.transform.position=vector;
		Vector3 vector2 = vector - position;
		if (vector2.sqrMagnitude > 1E-06f)
		{
			base.transform.rotation = Quaternion.LookRotation(vector2.normalized);
		}
		if (contact || num >= 1f)
		{
			Detonate(contact);
		}
		else if (Time.frameCount % 3 == 0)
		{
			Effects.Burst(base.transform.position, new Color(0.6f, 0.6f, 0.62f), 2);
		}
	}

	private void Detonate(Zombie directHit)
	{
		WeaponFireVisuals.Impact(transform.position, blastR);
		Effects.Explosion(base.transform.position);
		Effects.AirBlast(base.transform.position + Vector3.up * 1f, blastR * 1.6f);
		Effects.FlashLight(base.transform.position, 12f, 60f, new Color(1f, 0.6f, 0.25f));
		float num = blastR * blastR;
		foreach (Zombie item in Zombie.All.ToArray())
		{
			if (item && !item.Defeated && (item==directHit || (item.transform.position-base.transform.position).sqrMagnitude<num))
			{
				item.TakeDamage(dmg);
			}
		}
		Object.Destroy(base.gameObject);
	}
}
