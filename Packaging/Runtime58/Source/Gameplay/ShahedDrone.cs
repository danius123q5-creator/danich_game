using UnityEngine;

public partial class ShahedDrone : MonoBehaviour
{
	private Zombie target;

	private Vector3 launch;

	private Vector3 lastAim;

	private float blastR;

	private float dmg;

	private float life;

	private float flightTime;

	public static void Launch(Vector3 from, Zombie target, float blastR, float dmg) { CreateShared(from,target,blastR,dmg); }

	private static ShahedDrone CreateShared(Vector3 from, Zombie target, float blastR, float dmg)
	{
		GameObject gameObject = new GameObject("ShahedDrone");
		VidnostLetuna.Povesit(gameObject);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = from;
		Models.BuildShahed(gameObject.transform);
		ShahedDrone shahedDrone = gameObject.AddComponent<ShahedDrone>();
		shahedDrone.target = target;
		shahedDrone.blastR = blastR;
		shahedDrone.dmg = dmg;
		shahedDrone.launch = from;
		shahedDrone.lastAim = ((target != null) ? target.transform.position : (from + Vector3.forward * 10f));
		float num = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(shahedDrone.lastAim.x, shahedDrone.lastAim.z));
		shahedDrone.flightTime = Mathf.Clamp(num / 120f + 1.5f, 2f, 12f);
		DroneTargets.Claim(target);
		return shahedDrone;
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
		base.transform.position = vector;
		Vector3 vector2 = vector - position;
		if (vector2.sqrMagnitude > 1E-06f)
		{
			base.transform.rotation = Quaternion.LookRotation(vector2.normalized);
		}
		if (num >= 1f)
		{
			Detonate();
		}
		else if (Time.frameCount % 4 == 0)
		{
			Effects.Burst(base.transform.position, new Color(0.5f, 0.5f, 0.55f), 1);
		}
	}

	private void Detonate()
	{
		Effects.Explosion(base.transform.position);
		Effects.AirBlast(base.transform.position + Vector3.up * 0.5f, blastR * 1.5f);
		float num = blastR * blastR;
		foreach (Zombie item in Zombie.All)
		{
			if (item != null && (item.transform.position - base.transform.position).sqrMagnitude < num)
			{
				item.TakeDamage(dmg);
			}
		}
		Object.Destroy(base.gameObject);
	}
}
