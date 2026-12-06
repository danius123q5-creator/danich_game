using System.Collections.Generic;
using UnityEngine;

public partial class FpvDrone : MonoBehaviour
{
	private static readonly List<Zombie> _near = new List<Zombie>();

	private Zombie target;

	private Vector3 launch;

	private Vector3 lastAim;

	private float blastR;

	private float dmg;

	private float life;

	private float flightTime;

	public static void Launch(Vector3 from, Zombie target, float blastR, float dmg) { CreateShared(from,target,blastR,dmg); }

	private static FpvDrone CreateShared(Vector3 from, Zombie target, float blastR, float dmg)
	{
		GameObject gameObject = new GameObject("FpvDrone");
		VidnostLetuna.Povesit(gameObject);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = from;
		Models.BuildFpvDrone(gameObject.transform);
		FpvDrone fpvDrone = gameObject.AddComponent<FpvDrone>();
		fpvDrone.target = target;
		fpvDrone.blastR = blastR;
		fpvDrone.dmg = dmg;
		fpvDrone.launch = from;
		fpvDrone.lastAim = ((target != null) ? target.transform.position : (from + Vector3.forward * 5f));
		float num = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(fpvDrone.lastAim.x, fpvDrone.lastAim.z));
		fpvDrone.flightTime = Mathf.Clamp(num / 40f + 0.9f, 1.2f, 4f);
		DroneTargets.Claim(target);
		return fpvDrone;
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
		else if (Time.frameCount % 3 == 0)
		{
			Effects.Burst(base.transform.position, new Color(0.55f, 0.55f, 0.6f), 1);
		}
	}

	private void Detonate()
	{
		Effects.Explosion(base.transform.position);
		Effects.AirBlast(base.transform.position + Vector3.up * 0.5f, blastR * 1.4f);
		float num = blastR * blastR;
		ZombieGrid.Near(base.transform.position, blastR, _near);
		foreach (Zombie item in _near)
		{
			if (item != null && (item.transform.position - base.transform.position).sqrMagnitude < num)
			{
				item.TakeDamage(dmg, Lang.T("друн", "drone"));
			}
		}
		Object.Destroy(base.gameObject);
	}
}
