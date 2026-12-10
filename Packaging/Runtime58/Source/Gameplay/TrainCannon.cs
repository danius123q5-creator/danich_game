using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class TrainCannon : MonoBehaviour
{
	public DeathTrain Owner;

	public int Caliber;

	public int Hits;

	public int Shots;

	public int SplashHits;

	private float next;

	private LineRenderer tracer;

	private float hideTrace;

	internal float ReloadRemaining => Mathf.Max(0f, next - Time.time);

	private void Update()
	{
		if (tracer != null && Time.time > hideTrace)
		{
			tracer.enabled = false;
		}
		if (Owner == null || Owner.Won || Owner.Ending || GameRoot.BaseLost || !GameRoot.IsPlaying || Owner.IsManning(this) || Time.time < next)
		{
			return;
		}
		bool flag = Caliber == 11;
		next = Time.time + (flag ? 4.8f : ((Caliber <= 2) ? (0.18f + (float)Caliber * 0.05f) : (0.65f + (float)Caliber * 0.18f)));
		Zombie zombie = null;
		float num = (flag ? 165 : (80 + Caliber * 3));
		Vector3 vector = base.transform.position + Vector3.up * 0.8f;
		Vector3 vector2 = Vector3.zero;
		foreach (Zombie item in Zombie.All)
		{
			if (item == null)
			{
				continue;
			}
			TrainSandSnake component = item.GetComponent<TrainSandSnake>();
			if (component == null)
			{
				Vector3 vector3 = item.transform.position + Vector3.up * 0.4f;
				float num2 = Vector3.Distance(vector, vector3);
				if (!(num2 >= num) && CanSee(item, vector, vector3, num2))
				{
					zombie = item;
					num = num2;
					vector2 = vector3;
				}
				continue;
			}
			for (int i = 0; i < component.TurretAimPoints; i++)
			{
				Vector3 vector4 = component.TurretAimPoint(i);
				float num3 = Vector3.Distance(vector, vector4);
				if (!(num3 >= num) && CanSee(item, vector, vector4, num3))
				{
					zombie = item;
					num = num3;
					vector2 = vector4;
				}
			}
		}
		if (zombie == null || !Owner.ConsumeAmmo(Caliber))
		{
			return;
		}
		Vector3 vector5 = vector2 - vector;
		Vector3 forward = new Vector3(vector5.x, 0f, vector5.z);
		if (forward.sqrMagnitude > 0.0001f)
		{
			base.transform.rotation = Quaternion.LookRotation(forward);
		}
		Shots++;
		Hits++;
		zombie.TakeDamage(flag ? 540 : (35 + Caliber * 20), "Поезд / " + DeathTrainCatalogue.Calibers[Caliber - 1]);
		if (Caliber >= 5)
		{
			float num4 = (flag ? 12f : (1f + (float)Caliber * 0.25f));
			foreach (Zombie item2 in new List<Zombie>(Zombie.All))
			{
				if (!(item2 == null) && !(item2 == zombie))
				{
					float num5 = Vector3.Distance(item2.transform.position, vector2);
					if (!(num5 >= num4))
					{
						SplashHits++;
						item2.TakeDamage(flag ? Mathf.Lerp(380f, 55f, num5 / num4) : ((float)(20 + Caliber * 7)), flag ? "Взрыв 460 мм" : "Артиллерийский осколок");
					}
				}
			}
		}
		ShowShot(vector, vector2);
		if (flag)
		{
			ShowHeavyImpact(vector2);
		}
		else
		{
			Effects.Burst(vector2, new Color(1f, 0.6f, 0.18f), (Caliber >= 5) ? 12 : 3);
		}
	}

	private void ShowShot(Vector3 origin, Vector3 target)
	{
		if (tracer == null)
		{
			tracer = base.gameObject.AddComponent<LineRenderer>();
			tracer.material = new Material(GameBootstrap.LineShader());
			tracer.positionCount = 2;
			tracer.startWidth = 0.055f;
			tracer.endWidth = 0.018f;
			tracer.startColor = new Color(1f, 0.75f, 0.2f);
			tracer.endColor = new Color(1f, 0.35f, 0.08f);
		}
		tracer.SetPosition(0, origin);
		tracer.SetPosition(1, target);
		tracer.enabled = true;
		hideTrace = Time.time + 0.08f;
	}

	private void ShowHeavyImpact(Vector3 target)
	{
		Effects.HeavyRailExplosion(target);
		Effects.Burst(target + Vector3.up * 1.5f, new Color(1f, 0.46f, 0.09f), 42);
		for (int i = 0; i < 8; i++)
		{
			float f = (float)i * MathF.PI / 4f;
			Effects.Burst(target + new Vector3(Mathf.Sin(f) * 5f, 0.4f, Mathf.Cos(f) * 5f), new Color(0.61f, 0.45f, 0.3f), 8);
		}
	}

	private bool CanSee(Zombie target, Vector3 origin, Vector3 point, float distance)
	{
		if (distance <= 0.01f)
		{
			return false;
		}
		RaycastHit[] array = Physics.RaycastAll(origin, (point - origin) / distance, distance + 1f);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		RaycastHit[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			RaycastHit raycastHit = array2[num];
			if (!raycastHit.transform.IsChildOf(base.transform) && !(raycastHit.transform.GetComponentInParent<PlayerController>() != null))
			{
				return raycastHit.transform.GetComponentInParent<Zombie>() == target;
			}
		}
		return false;
	}

	internal void AimManual(Vector3 point)
	{
		Vector3 forward = point - (base.transform.position + Vector3.up * 0.49f);
		if (forward.sqrMagnitude > 0.01f)
		{
			base.transform.rotation = Quaternion.LookRotation(forward);
		}
	}

	internal bool FireManual(Vector3 aimedPoint)
	{
		if (!Owner.IsManning(this) || ReloadRemaining > 0f || Owner.Ending || Owner.Won || GameRoot.BaseLost)
		{
			return false;
		}
		if (!Owner.ConsumeAmmo(Caliber))
		{
			return false;
		}
		next = Time.time + 4.8f;
		Shots++;
		Vector3 vector = base.transform.position + base.transform.up * 0.49f + base.transform.forward * 1.35f;
		Vector3 normalized = (aimedPoint - vector).normalized;
		float num = Mathf.Min(180f, Vector3.Distance(vector, aimedPoint) + 0.25f);
		Vector3 vector2 = vector + normalized * num;
		RaycastHit[] array = Physics.RaycastAll(vector, normalized, num, -5, QueryTriggerInteraction.Ignore);
		Array.Sort(array, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
		Zombie zombie = null;
		RaycastHit[] array2 = array;
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			RaycastHit raycastHit = array2[num2];
			if (!raycastHit.transform.IsChildOf(base.transform.parent) && !(raycastHit.transform.GetComponentInParent<PlayerController>() != null))
			{
				vector2 = raycastHit.point;
				zombie = raycastHit.transform.GetComponentInParent<Zombie>();
				break;
			}
		}
		if (zombie != null)
		{
			zombie.TakeDamage(540f, "Пушка 460 мм");
			Hits++;
		}
		foreach (Zombie item in new List<Zombie>(Zombie.All))
		{
			if (!(item == null) && !(item == zombie) && !item.Defeated)
			{
				float num3 = Vector3.Distance(item.transform.position, vector2);
				if (!(num3 >= 12f))
				{
					SplashHits++;
					item.TakeDamage(Mathf.Lerp(380f, 55f, num3 / 12f), "Взрыв 460 мм");
				}
			}
		}
		Owner.DamageRaiderVehicles(vector2, 12f, 410f);
		ShowShot(vector, vector2);
		ShowHeavyImpact(vector2);
		Effects.GunShot(vector);
		Effects.MuzzleFlash(vector);
		return true;
	}
}
