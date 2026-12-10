using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class FieldWaveRecovery : MonoBehaviour
{
	private sealed class Watch
	{
		public int seen;

		public Vector3 anchor;

		public float since;

		public float melee;

		public float shot;

		public bool retried;

		public void Mark(Zombie z, float now)
		{
			anchor = z.transform.position;
			since = now;
			melee = z.lastAttack;
			shot = z.nextRanged;
		}
	}

	private readonly Dictionary<Zombie, Watch> watches = new Dictionary<Zombie, Watch>();

	private readonly List<Zombie> expired = new List<Zombie>();

	private int scan;

	private float next;

	private int wave;

	public static void Tick(GameManager game)
	{
		if (!game.IsPrep && (game.zombiesToSpawn <= 0 || Zombie.All.Count >= game.MaxAlive) && !DeathTrain.Active && Zombie.All.Count != 0)
		{
			(game.GetComponent<FieldWaveRecovery>() ?? game.gameObject.AddComponent<FieldWaveRecovery>()).Sample(game, Time.time);
		}
	}

	internal void Sample(GameManager game, float now)
	{
		if (now < next)
		{
			return;
		}
		if (wave != game.WaveNumber)
		{
			watches.Clear();
			wave = game.WaveNumber;
		}
		next = now + 1f;
		scan++;
		for (int num = Zombie.All.Count - 1; num >= 0; num--)
		{
			Zombie zombie = Zombie.All[num];
			if ((bool)zombie && !zombie.Defeated && !zombie.IsPuppet)
			{
				if (!watches.TryGetValue(zombie, out var value))
				{
					value = new Watch
					{
						seen = scan
					};
					value.Mark(zombie, now);
					watches.Add(zombie, value);
				}
				else
				{
					value.seen = scan;
					Vector3 vector = zombie.transform.position - value.anchor;
					vector.y = 0f;
					if (vector.sqrMagnitude > 9f || zombie.IsFrozenForArmor || zombie.lastAttack != value.melee || zombie.nextRanged != value.shot)
					{
						value.retried = false;
						value.Mark(zombie, now);
					}
					else if (!(now - value.since < 40f))
					{
						PlayerController player = game.player;
						if ((bool)player && !player.IsDead)
						{
							if (value.retried)
							{
								zombie.gameObject.SetActive(value: false);
								UnityEngine.Object.Destroy(zombie.gameObject);
							}
							else
							{
								Relocate(zombie, player.transform.position);
								value.retried = true;
								value.Mark(zombie, now);
							}
						}
					}
				}
			}
		}
		expired.Clear();
		foreach (KeyValuePair<Zombie, Watch> watch in watches)
		{
			if (watch.Value.seen != scan)
			{
				expired.Add(watch.Key);
			}
		}
		foreach (Zombie item in expired)
		{
			watches.Remove(item);
		}
	}

	private static void Relocate(Zombie z, Vector3 player)
	{
		Transform transform = GameBootstrap.World.Find("Terrain");
		Collider collider = (transform ? transform.GetComponent<Collider>() : null);
		CharacterController component = z.GetComponent<CharacterController>();
		if (!collider || !component)
		{
			return;
		}
		for (int i = 0; i < 16; i++)
		{
			float f = (float)i * MathF.PI / 8f + (float)(z.GetInstanceID() % 11);
			Vector3 vector = player + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * (20 + i % 3 * 3);
			if (collider.Raycast(new Ray(vector + Vector3.up * 80f, Vector3.down), out var hitInfo, 180f) && !(hitInfo.normal.y < 0.78f))
			{
				float num = component.radius * Mathf.Max(z.transform.lossyScale.x, z.transform.lossyScale.z);
				float num2 = Mathf.Max(num * 2f, component.height * z.transform.lossyScale.y);
				Vector3 vector2 = hitInfo.point + Vector3.up * 0.2f;
				if (!Physics.CheckCapsule(vector2 + Vector3.up * num, vector2 + Vector3.up * (num2 - num), num, -5, QueryTriggerInteraction.Ignore))
				{
					component.enabled = false;
					z.transform.position = vector2 + Vector3.up * num2 * 0.5f - z.transform.TransformVector(component.center);
					component.enabled = true;
					break;
				}
			}
		}
	}
}
