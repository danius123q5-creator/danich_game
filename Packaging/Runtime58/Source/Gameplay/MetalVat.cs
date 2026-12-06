using System.Collections.Generic;
using UnityEngine;

public class MetalVat : Buildable
{
	private const float Radius = 5f;

	private const float Tick = 0.5f;

	private const int GiveAmount = 60;

	private const float PullRate = 70f;

	private const float TankCap = 600f;

	private float stock;

	private float nextGive;

	private float nextScan;

	private readonly List<IMetalSource> sources = new List<IMetalSource>();

	private readonly List<MetalStorage> sklady = new List<MetalStorage>();

	public bool Supplied { get; private set; }

	public string Prichina => Explain(base.transform.position, 5f, sources.Count, stock, Building);

	protected override void Awake()
	{
		BuildCost = 200;
		MaxLevel = 1;
		BuildTime = 2.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 300f;
		Health = MaxHealth;
	}

	public static string Explain(Vector3 pos, float radius, int sourceCount, float stock, bool building)
	{
		if (building)
		{
			return Lang.T("строится", "under construction");
		}
		if (sourceCount == 0)
		{
			int num = 0;
			foreach (Conveyor item in Conveyor.All)
			{
				if (item != null && !item.Building && (item.transform.position - pos).sqrMagnitude <= 81f)
				{
					num++;
				}
			}
			int num2 = 0;
			int num3 = 0;
			foreach (IMetalSource item2 in MetalSources.All)
			{
				if (item2 != null)
				{
					num2++;
					if (item2.MetalActive)
					{
						num3++;
					}
				}
			}
			if (num3 == 0)
			{
				if (num2 != 0)
				{
					return Lang.T($"НИ ОДНА ШАХТА НЕ ЗАХВАЧЕНА (всего {num2}) — постой у шахты, пока не захватится", $"NO MINE CAPTURED ({num2} on map) — stand at a mine until it is captured");
				}
				return Lang.T("НЕТ РУДНИКА: захвати шахту или построй буровую", "NO ORE SOURCE: capture a mine or build a drill");
			}
			if (num == 0)
			{
				return Lang.T($"НЕ ПОДВЕДЁН КОНВЕЙЕР: ближайшая секция должна быть не дальше {9f:0} м", $"NO CONVEYOR ATTACHED: nearest belt must be within {9f:0} m");
			}
			return Lang.T($"РАЗРЫВ В ЦЕПИ: конвейер не доходит до захваченной шахты (щель больше {9f:0} м)", $"BROKEN CHAIN: the belt does not reach a captured mine (gap over {9f:0} m)");
		}
		if (stock < 1f)
		{
			return Lang.T($"бак пуст — руда идёт из {sourceCount} шахт(ы), подожди", $"tank empty — ore is coming from {sourceCount} source(s), wait");
		}
		float num4 = float.MaxValue;
		foreach (PlayerController item3 in PlayerController.All)
		{
			if (!(item3 == null) && !item3.IsDead)
			{
				float num5 = Vector3.Distance(item3.transform.position, pos);
				if (num5 < num4)
				{
					num4 = num5;
				}
			}
		}
		if (num4 > radius)
		{
			return Lang.T($"ПОДОЙДИ БЛИЖЕ: ты в {num4:0.0} м, выдаёт только ближе {radius:0} м (в баке {Mathf.FloorToInt(stock)})", $"COME CLOSER: you are {num4:0.0} m away, it gives within {radius:0} m (tank {Mathf.FloorToInt(stock)})");
		}
		return Lang.T($"работает: в баке {Mathf.FloorToInt(stock)}, шахт в сети {sourceCount}", $"working: tank {Mathf.FloorToInt(stock)}, sources {sourceCount}");
	}

	private static float WaveBoost()
	{
		GameManager instance = GameManager.Instance;
		return ((instance != null && instance.WaveNumber > 8) ? (1f + (float)(instance.WaveNumber - 8) * 0.15f) : 1f) * GameRoot.IncomeMult;
	}

	protected override void BuildableTick()
	{
		float num = WaveBoost() * (1f + (float)Mathf.Min(Conveyor.LiveCount(), 25) * 0.08f);
		if (Time.time >= nextScan)
		{
			nextScan = Time.time + 0.4f + Random.value * 0.2f;
			Conveyor.CollectSources(base.transform.position, sources);
		}
		Supplied = sources.Count > 0;
		if (stock < 600f)
		{
			foreach (IMetalSource source in sources)
			{
				if (source != null && source.MetalActive)
				{
					stock += source.DrawMetal(Mathf.Min(70f * num * Time.deltaTime, 600f - stock));
					if (stock >= 600f)
					{
						break;
					}
				}
			}
		}
		if (Time.time < nextGive)
		{
			return;
		}
		nextGive = Time.time + 0.5f;
		foreach (PlayerController item in PlayerController.All)
		{
			if (item == null || item.IsDead || (item.transform.position - base.transform.position).sqrMagnitude > 25f)
			{
				continue;
			}
			int num2 = PlayerController.MetalMax - item.Metal;
			if (num2 <= 0)
			{
				continue;
			}
			int num3 = 0;
			Conveyor.CollectStorages(base.transform.position, sklady);
			foreach (MetalStorage item2 in sklady)
			{
				if (num2 <= 0)
				{
					break;
				}
				if (!(item2 == null))
				{
					int num4 = Mathf.FloorToInt(item2.OtdajIgroku(num2));
					if (num4 > 0)
					{
						item.AddMetal(num4);
						num2 -= num4;
						num3 += num4;
					}
				}
			}
			if (num2 > 0 && Supplied && stock >= 1f)
			{
				int a = Mathf.Min(Mathf.RoundToInt(60f * num), Mathf.FloorToInt(stock));
				a = Mathf.Min(a, num2);
				if (a > 0)
				{
					item.AddMetal(a);
					stock -= a;
					num2 -= a;
					num3 += a;
				}
			}
			if (num3 > 0)
			{
				Achievements.DefenseAward("base-vat");
				Effects.Burst(base.transform.position + Vector3.up * 1.4f, new Color(0.7f, 0.8f, 1f), 3);
			}
		}
	}
}
