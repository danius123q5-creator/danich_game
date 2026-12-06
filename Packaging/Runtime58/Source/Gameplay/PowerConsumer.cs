using System;
using UnityEngine;

[DisallowMultipleComponent]
public class PowerConsumer : MonoBehaviour
{
	public int Draw;

	public bool Dynamic;

	public int IdleDraw;

	public int ActiveDraw;

	private float nextNear;

	public bool ShowWarning = true;

	public static Func<Buildable, bool> PowerSource = null;

	public static bool Enabled = true;

	private Buildable b;

	private Renderer[] rends;

	private Color[] baseColors;

	private bool poweredCache = true;

	private float nextCheck;

	private bool lastOn = true;

	public bool Powered
	{
		get
		{
			if (!Enabled || Draw <= 0)
			{
				return true;
			}
			if (PowerSource == null)
			{
				return true;
			}
			if (Time.time < nextCheck)
			{
				return poweredCache;
			}
			nextCheck = Time.time + 0.5f;
			try
			{
				poweredCache = PowerSource(b);
			}
			catch
			{
				poweredCache = true;
			}
			return poweredCache;
		}
	}

	private static int IdleFor(int type, int active)
	{
		switch (type)
		{
		case 59: return 7;
		case 52:
		case 53:
			return 0;
		case 54:
			return 20;
		case 57:
			return 25;
		default:
			return Mathf.FloorToInt((float)active * 0.2f);
		}
	}

	private bool EnemyNear()
	{
		if (b == null)
		{
			return false;
		}
		float num = ((b.Type == 37) ? 90f : ((b.Type == 38) ? 800f : ((b.Type == 39) ? 1000f : 40f)));
		Vector3 position = b.transform.position;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && (item.team < 0 || item.team != b.Team) && (item.transform.position - position).sqrMagnitude <= num * num)
			{
				return true;
			}
		}
		return false;
	}

	private void Awake()
	{
		b = GetComponent<Buildable>();
		nextNear = Time.time + UnityEngine.Random.value * 0.5f;
		rends = GetComponentsInChildren<Renderer>();
		baseColors = new Color[rends.Length];
		for (int i = 0; i < rends.Length; i++)
		{
			if (rends[i] != null && rends[i].material != null)
			{
				baseColors[i] = rends[i].material.color;
			}
		}
	}

	private void Update()
	{
		if (!Dynamic && ActiveDraw > 0 && Time.time >= nextNear)
		{
			nextNear = Time.time + 0.5f;
			bool flag = b != null && (b.Type == 52 || b.Type == 53);
			Draw = ((!flag) ? (EnemyNear() ? ActiveDraw : IdleDraw) : ((DayNight.Night01 > 0.25f) ? ActiveDraw : IdleDraw));
		}
		if (!ShowWarning || Draw <= 0 || !Enabled || (b != null && (b.Building || b.BeingMoved)))
		{
			return;
		}
		bool powered = Powered;
		if (powered == lastOn)
		{
			return;
		}
		lastOn = powered;
		for (int i = 0; i < rends.Length; i++)
		{
			if (!(rends[i] == null) && !(rends[i].material == null))
			{
				Color color = (powered ? baseColors[i] : (baseColors[i] * 0.45f));
				if (rends[i].material.color != color)
				{
					rends[i].material.color = color;
				}
			}
		}
	}

	public static void Attach(Buildable b)
	{
		if (b == null || !Enabled)
		{
			return;
		}
		int num = DrawFor(b.Type);
		if (num > 0)
		{
			PowerConsumer powerConsumer = b.gameObject.GetComponent<PowerConsumer>();
			if (powerConsumer == null)
			{
				powerConsumer = b.gameObject.AddComponent<PowerConsumer>();
			}
			powerConsumer.ActiveDraw = ((b.Type == 54) ? 80 : ((b.Type == 57) ? 160 : num));
			powerConsumer.IdleDraw = IdleFor(b.Type, num);
			if (powerConsumer.Draw <= 0)
			{
				powerConsumer.Draw = powerConsumer.IdleDraw;
			}
		}
	}

	public static int DrawOf(int type)
	{
		return DrawFor(type);
	}

	private static int DrawFor(int type)
	{
		return type switch
		{
			59 => 7,
			10 => 3, 
			11 => 2, 
			21 => 2, 
			40 => 3, 
			41 => 4, 
			44 => 2, 
			37 => 3, 
			38 => 4, 
			39 => 6, 
			52 => 1, 
			53 => 2, 
			54 => 20, 
			57 => 25, 
			_ => 0, 
		};
	}
}
