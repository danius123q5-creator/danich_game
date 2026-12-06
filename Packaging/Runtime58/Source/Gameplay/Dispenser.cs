using System.Collections.Generic;
using UnityEngine;

public class Dispenser : Buildable
{
	public new static readonly List<Dispenser> All = new List<Dispenser>();

	public static bool BaseEstablished;

	private float heal = 8f;

	private float radius = 6f;

	private float tick = 0.5f;

	private int metalGive = 12;

	private int ammoGive = 6;

	private float nextHeal;

	private float stock;

	private float accrueRate = 10f;

	private float stockCap = 150f;

	private bool critical;

	public bool Critical
	{
		get
		{
			return critical;
		}
		set
		{
			critical = value;
			if (value)
			{
				BaseEstablished = true;
			}
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
		BaseEstablished = false;
	}

	public static int AliveCount()
	{
		int num = 0;
		foreach (Dispenser item in All)
		{
			if (item != null)
			{
				num++;
			}
		}
		return num;
	}

	protected override void OnEnable()
	{
		base.OnEnable();
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		All.Remove(this);
	}

	protected override void Awake()
	{
		BuildCost = 100;
		MaxLevel = 3;
		base.Awake();
	}

	protected override void OnDeath()
	{
		if (Critical && GameRoot.Infinite && !GameRoot.IsZvZ && !GameRoot.IsPvp && !EndgameCinematic.Active)
		{
			RespawnCritical();
			base.OnDeath();
			return;
		}
		if (Critical && !GameRoot.IsZvZ && !GameRoot.IsPvp && !EndgameCinematic.Active && !GameRoot.Sandbox)
		{
			GameRoot.BaseLost = true;
		}
		base.OnDeath();
	}

	private void RespawnCritical()
	{
		PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
		Vector3 position = base.transform.position;
		position.y = GameBootstrap.Hill(position.x, position.z);
		GameObject gameObject = Buildable.Create(Type, position, base.transform.rotation, playerController);
		Dispenser dispenser = ((gameObject != null) ? gameObject.GetComponent<Dispenser>() : null);
		if (dispenser != null)
		{
			dispenser.LoadState(1, 9999f, 0);
			dispenser.Critical = true;
		}
		Effects.Upgrade(position + Vector3.up * 1f);
		GameRoot.BaseLost = false;
	}

	protected override void ApplyLevel()
	{
		switch (Mathf.Clamp(Level, 1, 3))
		{
		case 1:
			MaxHealth = 260f;
			heal = 12f;
			metalGive = 20;
			ammoGive = 10;
			radius = 4f;
			tick = 0.34f;
			accrueRate = 16f;
			stockCap = 260f;
			break;
		case 2:
			MaxHealth = 360f;
			heal = 22f;
			metalGive = 40;
			ammoGive = 18;
			radius = 5.5f;
			tick = 0.22f;
			accrueRate = 32f;
			stockCap = 480f;
			break;
		default:
			MaxHealth = 480f;
			heal = 36f;
			metalGive = 72;
			ammoGive = 30;
			radius = 7f;
			tick = 0.14f;
			accrueRate = 60f;
			stockCap = 800f;
			break;
		}
		MaxHealth *= ModRuntime.DispenserHpMult;
		Health = MaxHealth;
	}

	protected override void BuildableTick()
	{
		bool hardcore = GameRoot.Hardcore;
		if (hardcore)
		{
			stock = Mathf.Min(stockCap, stock + accrueRate * Time.deltaTime);
		}
		if (Time.time < nextHeal)
		{
			return;
		}
		nextHeal = Time.time + tick;
		foreach (PlayerController item in PlayerController.All)
		{
			if (!item.IsDead && (item.transform.position - base.transform.position).magnitude <= radius)
			{
				item.Heal(heal);
				FieldDispenserOil.Give(this, item);
				int num = Mathf.RoundToInt((float)metalGive * GameRoot.IncomeMult);
				if (hardcore)
				{
					num = Mathf.Min(num, Mathf.FloorToInt(stock));
					stock -= num;
				}
				if (num > 0)
				{
					item.AddMetal(num);
				}
				item.AddAmmo(ammoGive);
			}
		}
	}
}
