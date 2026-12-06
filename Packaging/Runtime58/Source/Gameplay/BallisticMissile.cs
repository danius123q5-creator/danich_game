using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class BallisticMissile : MonoBehaviour
{
	private static readonly HashSet<Zombie> Reserved = new HashSet<Zombie>();

	private Zombie targetZombie;

	private Vector3 target;

	private Vector3 launch;

	private float blastR;

	private float flightTime;

	private float arcHeight;

	private float nextPuff;

	private float life;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetReservations()
	{
		Reserved.Clear();
	}

	public static bool IsReserved(Zombie z)
	{
		if (z != null)
		{
			return Reserved.Contains(z);
		}
		return false;
	}

	public static void Launch(Vector3 from, Vector3 target, float blastR, Zombie targetZombie = null) { CreateShared(from,target,blastR,targetZombie); }

	private static BallisticMissile CreateShared(Vector3 from, Vector3 target, float blastR, Zombie targetZombie = null)
	{
		GameObject gameObject = new GameObject("BallisticMissile");
		VidnostLetuna.Povesit(gameObject);
		if (GameBootstrap.World != null)
		{
			gameObject.transform.SetParent(GameBootstrap.World);
		}
		gameObject.transform.position = from;
		Models.BuildVTwoRocket(gameObject.transform);
		TrailRenderer trailRenderer = gameObject.AddComponent<TrailRenderer>();
		trailRenderer.time = 3.2f;
		trailRenderer.startWidth = 1.4f;
		trailRenderer.endWidth = 4.5f;
		trailRenderer.minVertexDistance = 0.6f;
		trailRenderer.autodestruct = false;
		trailRenderer.numCapVertices = 3;
		trailRenderer.material = new Material(GameBootstrap.LineShader());
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(new Color(0.92f, 0.92f, 0.92f), 0f),
			new GradientColorKey(new Color(0.72f, 0.72f, 0.74f), 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(0.85f, 0f),
			new GradientAlphaKey(0.35f, 0.4f),
			new GradientAlphaKey(0f, 1f)
		});
		trailRenderer.colorGradient = gradient;
		trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
		trailRenderer.receiveShadows = false;
		BallisticMissile ballisticMissile = gameObject.AddComponent<BallisticMissile>();
		ballisticMissile.launch = from;
		ballisticMissile.target = target;
		ballisticMissile.blastR = blastR;
		float num = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(target.x, target.z));
		ballisticMissile.arcHeight = Mathf.Clamp(num * 0.45f + 24f, 34f, 140f);
		ballisticMissile.flightTime = Mathf.Clamp(num / 40f + 1.2f, 1.8f, 7f);
		ballisticMissile.targetZombie = targetZombie;
		if (targetZombie != null)
		{
			Reserved.Add(targetZombie);
		}
		return ballisticMissile;
	}

	private void Update()
	{
		life += Time.deltaTime;
		float num = Mathf.Clamp01(life / flightTime);
		Vector3 position = base.transform.position;
		Vector3 vector = Vector3.Lerp(launch, target, num);
		float num2 = arcHeight * Mathf.Sin(num * MathF.PI);
		Vector3 vector2 = new Vector3(vector.x, vector.y + num2, vector.z);
		Zombie contact=RocketContact.First(position,vector2,out vector2);
		base.transform.position = vector2;
		Vector3 vector3 = vector2 - position;
		if (vector3.sqrMagnitude > 1E-06f)
		{
			base.transform.rotation = Quaternion.FromToRotation(Vector3.up, vector3.normalized);
		}
		if (contact || num >= 1f)
		{
			Explode(contact);
		}
		else if (Time.time >= nextPuff)
		{
			nextPuff = Time.time + 0.12f;
			Effects.Burst(base.transform.position, new Color(0.6f, 0.6f, 0.6f), 1);
		}
	}

	private void Explode(Zombie directHit)
	{
		TrailRenderer component = GetComponent<TrailRenderer>();
		if (component != null)
		{
			component.transform.SetParent(null, worldPositionStays: true);
			component.autodestruct = true;
			component.emitting = false;
		}
		WeaponFireVisuals.Impact(transform.position, blastR);
		Effects.Explosion(base.transform.position);
		Effects.AirBlast(base.transform.position + Vector3.up * 1f, blastR * 1.6f);
		float num = blastR * blastR;
		foreach (Zombie item in Zombie.All.ToArray())
		{
			if (item && !item.Defeated && (item==directHit || (item.transform.position - base.transform.position).sqrMagnitude<num))
			{
				item.TakeDamage(99999f, Lang.T("фау-2", "V-2"));
			}
		}
		Release();
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void OnDestroy()
	{
		Release();
	}

	private void Release()
	{
		if (targetZombie != null)
		{
			Reserved.Remove(targetZombie);
			targetZombie = null;
		}
	}
}
