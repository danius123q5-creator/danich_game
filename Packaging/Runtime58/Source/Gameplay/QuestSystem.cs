using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class QuestSystem
{
	public enum Kind
	{
		Kills,
		KillScreamer,
		KillGrenadier,
		KillBrute,
		KillSandbox,
		Snipe,
		KillV1,
		ShootAir,
		Build,
		Upgrade,
		EarnOil,
		EarnMetal,
		Logistics,
		BuildPlasma,
		BuildLattice,
		HireWorker,
		WorkerLevel,
		WorkerBuild,
		WorkerRepair,
		SupplyCrate,
		ModActivate,
		Bhop,
		TopBuild,
		SurviveWave,
		Combo
	}

	[Serializable]
	public class Quest
	{
		public string id;

		public string ru;

		public string en;

		public Kind kind;

		public int target;

		public int metal;

		public int oil;

		public int progress;

		public bool done;
	}

	private static readonly List<Quest> Board = new List<Quest>();

	private static bool built;

	private static int day = -1;

	public static int PendingMetal;

	public static int PendingOil;

	public static readonly Queue<string> Notices = new Queue<string>();

	private static int turretsBuilt;

	private static int conveyorsBuilt;

	public static bool LogOpen;

	private static readonly HashSet<int> TurretTypes = new HashSet<int> { 0, 10, 19, 21, 24, 34, 37, 40, 41 };

	private static Quest Q(string id, Kind k, int target, int metal, int oil, string ru, string en)
	{
		Quest quest = new Quest
		{
			id = id,
			kind = k,
			target = target,
			metal = metal,
			oil = oil,
			ru = ru,
			en = en
		};
		Board.Add(quest);
		return quest;
	}

	private static void BuildBoard()
	{
		if (!built)
		{
			built = true;
			Board.Clear();
			Q("kills100", Kind.Kills, 100, 50, 0, "Истребитель — убить 100 зомби", "Exterminator — kill 100 zombies");
			Q("scream5", Kind.KillScreamer, 5, 0, 100, "Охотник на крикунов — убить 5 Крикунов", "Screamer hunter — kill 5 Screamers");
			Q("gren3", Kind.KillGrenadier, 3, 75, 0, "Сапёр — убить 3 Газовиков", "Sapper — kill 3 Grenadiers");
			Q("boss1", Kind.KillBrute, 1, 150, 0, "Боссобой — свалить Громилу", "Boss-slayer — down a Brute");
			Q("sand50", Kind.KillSandbox, 50, 30, 0, "Чистильщик — убить 50 зомби в Песочнице", "Cleaner — kill 50 in Sandbox");
			Q("snipe20", Kind.Snipe, 20, 40, 0, "Снайпер — 20 убийств с 50+ метров", "Sniper — 20 kills from 50+ m");
			Q("v1_10", Kind.KillV1, 10, 0, 60, "Фаустник — 10 убийств ракетой ФАУ-1", "Faustman — 10 kills with the V-1");
			Q("air3", Kind.ShootAir, 3, 50, 0, "Зенитчик — сбить 3 дрона/самолёта", "Ack-ack — down 3 drones/planes");
			Q("build5", Kind.Build, 5, 40, 0, "Строитель — построить 5 объектов", "Builder — build 5 objects");
			Q("upg2", Kind.Upgrade, 2, 30, 0, "Инженер — улучшить постройки на 2 уровня", "Engineer — 2 levels of upgrades");
			Q("oil500", Kind.EarnOil, 500, 0, 100, "Нефтяной магнат — добыть 500 нефти", "Oil baron — earn 500 oil");
			Q("metal300", Kind.EarnMetal, 300, 80, 0, "Металлург — добыть 300 металла", "Metallurgist — earn 300 metal");
			Q("logi1", Kind.Logistics, 1, 25, 0, "Логист — построить конвейер к добыче", "Logistician — lay a conveyor");
			Q("plasma2", Kind.BuildPlasma, 2, 70, 0, "Плазма-техник — 2 плазма-турели", "Plasma-tech — 2 plasma turrets");
			Q("lattice2", Kind.BuildLattice, 2, 50, 0, "Электрик — 2 забора под током", "Electrician — 2 tall fences");
			Q("hire2", Kind.HireWorker, 2, 50, 0, "Бригадир — нанять 2 работяг", "Foreman — hire 2 workers");
			Q("wlvl3", Kind.WorkerLevel, 1, 75, 0, "Наставник — отряд работяг до 3 ур.", "Mentor — worker squad to lvl 3");
			Q("wbuild3", Kind.WorkerBuild, 3, 60, 0, "Прораб — работяги строят 3 турели", "Overseer — workers build 3 turrets");
			Q("wrepair5", Kind.WorkerRepair, 5, 40, 0, "Ремонтник — работяги чинят 5 построек", "Repairman — workers fix 5 builds");
			Q("supply1", Kind.SupplyCrate, 1, 60, 60, "Снабженец — подобрать ящик снабжения", "Quartermaster — grab a supply crate");
			Q("mod1", Kind.ModActivate, 1, 100, 0, "Испытатель модов — активировать мод", "Mod tester — activate a mod");
			Q("bhop1", Kind.Bhop, 1, 20, 0, "Бхопер — разогнаться до 50 м/с", "Bhopper — reach 50 m/s");
			Q("top1", Kind.TopBuild, 1, 30, 0, "Строитель сверху — труба/конвейер (T)", "Top-builder — pipe/conveyor (T)");
			Q("evac60", Kind.SurviveWave, 60, 200, 200, "Эвакуация — дожить до 60-й волны", "Evacuation — survive to wave 60");
			Q("c_master", Kind.Combo, 1, 25, 0, "Мастер на все руки — «Строитель» + «Металлург»", "Jack of all trades — Builder + Metallurgist");
			Q("c_horde", Kind.Combo, 1, 0, 30, "Охотник на орду — 50 убийств + 3 турели", "Horde hunter — 50 kills + 3 turrets");
			Q("c_indust", Kind.Combo, 1, 40, 0, "Индустриализация — 1 работяга + 2 конвейера", "Industrialization — 1 worker + 2 conveyors");
		}
	}

	private static Quest Find(string id)
	{
		foreach (Quest item in Board)
		{
			if (item.id == id)
			{
				return item;
			}
		}
		return null;
	}

	private static void EnsureDaily()
	{
		BuildBoard();
		int num = DateTime.Now.Year * 1000 + DateTime.Now.DayOfYear;
		if (day == num)
		{
			return;
		}
		if (PlayerPrefs.GetInt("quest_day", -1) != num)
		{
			foreach (Quest item in Board)
			{
				item.progress = 0;
				item.done = false;
			}
			turretsBuilt = 0;
			conveyorsBuilt = 0;
			PlayerPrefs.SetInt("quest_day", num);
			foreach (Quest item2 in Board)
			{
				PlayerPrefs.SetInt("qp_" + item2.id, 0);
				PlayerPrefs.SetInt("qc_" + item2.id, 0);
			}
			PlayerPrefs.SetInt("q_turrets", 0);
			PlayerPrefs.SetInt("q_conv", 0);
			for (int i = 0; i < 4; i++)
			{
				PlayerPrefs.SetInt("qm_" + i, 0);
			}
			PlayerPrefs.Save();
		}
		else
		{
			foreach (Quest item3 in Board)
			{
				item3.progress = PlayerPrefs.GetInt("qp_" + item3.id);
				item3.done = PlayerPrefs.GetInt("qc_" + item3.id) == 1;
			}
			turretsBuilt = PlayerPrefs.GetInt("q_turrets");
			conveyorsBuilt = PlayerPrefs.GetInt("q_conv");
		}
		day = num;
	}

	private static void Persist(Quest q)
	{
		PlayerPrefs.SetInt("qp_" + q.id, q.progress);
		PlayerPrefs.SetInt("qc_" + q.id, q.done ? 1 : 0);
	}

	private static void Complete(Quest q)
	{
		if (!q.done)
		{
			q.done = true;
			q.progress = q.target;
			PendingMetal += q.metal;
			PendingOil += q.oil;
			string text = ((q.metal > 0) ? $"+{q.metal} мет." : "") + ((q.oil > 0) ? $" +{q.oil} нефти" : "");
			Notices.Enqueue(Lang.T("✅ " + q.ru + "  " + text, "✅ " + q.en + "  " + ((q.metal > 0) ? $"+{q.metal} metal" : "") + ((q.oil > 0) ? $" +{q.oil} oil" : "")));
			Persist(q);
			Milestones();
		}
	}

	private static void Bump(Kind k, int amount)
	{
		if (amount <= 0)
		{
			return;
		}
		EnsureDaily();
		bool flag = false;
		foreach (Quest item in Board)
		{
			if (item.kind == k && !item.done)
			{
				item.progress = Mathf.Min(item.target, item.progress + amount);
				Persist(item);
				if (item.progress >= item.target)
				{
					Complete(item);
				}
				flag = true;
			}
		}
		if (flag)
		{
			RecheckCombos();
		}
	}

	private static void RecheckCombos()
	{
		Quest quest = Find("build5");
		Quest quest2 = Find("metal300");
		Quest quest3 = Find("kills100");
		Quest quest4 = Find("hire2");
		Quest quest5 = Find("c_master");
		if (quest5 != null && !quest5.done && quest != null && quest2 != null && quest.done && quest2.done)
		{
			Complete(quest5);
		}
		Quest quest6 = Find("c_horde");
		if (quest6 != null && !quest6.done && quest3 != null && quest3.progress >= 50 && turretsBuilt >= 3)
		{
			Complete(quest6);
		}
		Quest quest7 = Find("c_indust");
		if (quest7 != null && !quest7.done && quest4 != null && quest4.progress >= 1 && conveyorsBuilt >= 2)
		{
			Complete(quest7);
		}
	}

	private static void Milestones()
	{
		int done = 0;
		foreach (Quest item in Board)
		{
			if (item.done)
			{
				done++;
			}
		}
		Give(0, 3, 50, 50, "3 задания выполнено", "3 quests done");
		Give(1, 10, 400, 400, "Малый сундук снабжения (10)", "Small supply chest (10)");
		Give(2, 20, 900, 900, "Большой сундук снабжения (20)", "Big supply chest (20)");
		Give(3, 27, 2500, 2500, "ЛЕГЕНДАРНЫЙ сундук (все 27!)", "LEGENDARY chest (all 27!)");
		void Give(int idx, int need, int metal, int oil, string ru, string en)
		{
			if (done >= need && PlayerPrefs.GetInt("qm_" + idx) != 1)
			{
				PlayerPrefs.SetInt("qm_" + idx, 1);
				PendingMetal += metal;
				PendingOil += oil;
				Notices.Enqueue(Lang.T($"\ud83c\udf81 {ru}  +{metal} мет. +{oil} нефти", $"\ud83c\udf81 {en}  +{metal} metal +{oil} oil"));
			}
		}
	}

	public static void OnKill(Zombie.Kind kind, string by, Vector3 zombiePos, PlayerController p)
	{
		Bump(Kind.Kills, 1);
		if (kind == Zombie.Kind.Screamer)
		{
			Bump(Kind.KillScreamer, 1);
		}
		if (kind == Zombie.Kind.Grenadier)
		{
			Bump(Kind.KillGrenadier, 1);
		}
		if (kind == Zombie.Kind.Brute)
		{
			Bump(Kind.KillBrute, 1);
		}
		if (GameRoot.Sandbox)
		{
			Bump(Kind.KillSandbox, 1);
		}
		if (p != null && (zombiePos - p.transform.position).magnitude >= 50f)
		{
			Bump(Kind.Snipe, 1);
		}
		if (!string.IsNullOrEmpty(by) && (by.Contains("ФАУ-1") || by.Contains("V-1") || by.Contains("VOne")))
		{
			Bump(Kind.KillV1, 1);
		}
	}

	public static void OnBuild(int type, bool topMode)
	{
		EnsureDaily();
		Bump(Kind.Build, 1);
		if (type == 41)
		{
			Bump(Kind.BuildPlasma, 1);
		}
		if (type == 42)
		{
			Bump(Kind.BuildLattice, 1);
		}
		if (type == 30)
		{
			Bump(Kind.Logistics, 1);
			conveyorsBuilt++;
			PlayerPrefs.SetInt("q_conv", conveyorsBuilt);
		}
		if (TurretTypes.Contains(type))
		{
			turretsBuilt++;
			PlayerPrefs.SetInt("q_turrets", turretsBuilt);
		}
		if (topMode && (type == 27 || type == 30))
		{
			Bump(Kind.TopBuild, 1);
		}
		RecheckCombos();
	}

	public static void OnUpgrade()
	{
		Bump(Kind.Upgrade, 1);
	}

	public static void OnEarnMetal(int amount)
	{
		Bump(Kind.EarnMetal, amount);
	}

	public static void OnEarnOil(int amount)
	{
		Bump(Kind.EarnOil, amount);
	}

	public static void OnHireWorker()
	{
		Bump(Kind.HireWorker, 1);
	}

	public static void OnSupplyCrate()
	{
		Bump(Kind.SupplyCrate, 1);
	}

	public static void OnAirKill()
	{
		Bump(Kind.ShootAir, 1);
	}

	public static void OnModActivate()
	{
		Bump(Kind.ModActivate, 1);
	}

	public static void OnBhop(float speed)
	{
		if (speed >= 50f)
		{
			Bump(Kind.Bhop, 1);
		}
	}

	public static void OnWaveReached(int wave)
	{
		EnsureDaily();
		Quest quest = Find("evac60");
		if (quest != null && !quest.done)
		{
			quest.progress = Mathf.Min(quest.target, wave);
			Persist(quest);
			if (quest.progress >= quest.target)
			{
				Complete(quest);
			}
		}
	}

	public static void DrawLog(float w, float h)
	{
		EnsureDaily();
		float num = Mathf.Min(560f, w * 0.52f);
		float num2 = 640f;
		float num3 = w * 0.74f - num * 0.5f;
		float num4 = (h - num2) * 0.5f;
		GUI.color = new Color(0f, 0f, 0f, 0.82f);
		GUI.DrawTexture(new Rect(num3, num4, num, num2), Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 26,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		int num5 = 0;
		foreach (Quest item in Board)
		{
			if (item.done)
			{
				num5++;
			}
		}
		GUI.Label(new Rect(num3, num4 + 8f, num, 30f), Lang.T($"ЕЖЕДНЕВНЫЕ ЗАДАНИЯ  ({num5}/{Board.Count})", $"DAILY QUESTS  ({num5}/{Board.Count})"), style);
		GUIStyle style2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 13,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.color = new Color(0.7f, 0.75f, 0.8f);
		GUI.Label(new Rect(num3, num4 + 36f, num, 18f), Lang.T("L — закрыть · сбрасываются каждый день", "L — close · resets every day"), style2);
		GUI.color = Color.white;
		GUIStyle style3 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 13,
			fontStyle = FontStyle.Bold,
			wordWrap = false
		};
		float num6 = num4 + 60f;
		foreach (Quest item2 in Board)
		{
			GUI.color = (item2.done ? new Color(0.5f, 1f, 0.55f) : new Color(0.86f, 0.88f, 0.9f));
			string text = ((item2.target > 1) ? $"  [{Mathf.Min(item2.progress, item2.target)}/{item2.target}]" : (item2.done ? "  [✓]" : ""));
			GUI.Label(new Rect(num3 + 16f, num6, num - 32f, 20f), (item2.done ? "✅ " : "◻ ") + Lang.T(item2.ru, item2.en) + text, style3);
			num6 += 21f;
		}
		GUI.color = Color.white;
	}
}
