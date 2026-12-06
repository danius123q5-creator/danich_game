using System;
using System.Collections.Generic;
using UnityEngine;

public partial class TankShell : MonoBehaviour
{
	private Vector3 a;

	private Vector3 b;

	private float t;

	private float dur;

	private float radius;

	private float dmg;

	public static void Fire(Vector3 from, Vector3 to, float radius, float dmg) { CreateShared(from,to,radius,dmg); }

	private static TankShell CreateShared(Vector3 from, Vector3 to, float radius, float dmg)
	{
		GameObject obj = MetalStorage.P(PrimitiveType.Sphere, GameBootstrap.World, from, Vector3.one * 0.35f, new Color(1f, 0.55f, 0.15f));
		obj.transform.position = from;
		TankShell tankShell = obj.AddComponent<TankShell>();
		tankShell.a = from;
		tankShell.b = to;
		tankShell.radius = radius;
		tankShell.dmg = dmg;
		tankShell.dur = Mathf.Clamp(Vector3.Distance(from, to) / 38f, 0.35f, 1.4f);
		return tankShell;
	}

	private void Update()
	{
		t += Time.deltaTime / dur;
		Vector3 position = Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(t) * MathF.PI) * 4f;
		base.transform.position = position;
		if (!(t < 1f))
		{
			Explode();
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}

	private void Explode()
	{
		Effects.Explosion(b);
		float num = radius * radius;
		List<Buildable> list = new List<Buildable>();
		foreach (Buildable item in Buildable.All)
		{
			if (item != null && !item.IsPuppet && (item.transform.position - b).sqrMagnitude <= num)
			{
				list.Add(item);
			}
		}
		foreach (Buildable item2 in list)
		{
			if (!(item2 == null))
			{
				if (item2.Health - dmg <= 0f)
				{
					Debris.Shatter(item2.gameObject, b);
				}
				item2.TakeDamage(dmg);
			}
		}
		PlayerController me = PlayerController.Me;
		if (me != null && !me.IsDead && (me.transform.position - b).sqrMagnitude <= num)
		{
			me.TakeDamage(25f);
		}
	}
}
