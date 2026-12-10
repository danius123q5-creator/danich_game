using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class Achievements
{
	private class Def
	{
		public string id;

		public string ru;

		public string en;

		public Func<int, int, int, bool> hit;
	}

	private struct Toast
	{
		public string id;

		public string title;
	}

	internal readonly struct ModeAward
	{
		public readonly string Id;

		public readonly string Title;

		public readonly string Description;

		public ModeAward(string id, string title, string description)
		{
			Id = id;
			Title = title;
			Description = description;
		}
	}

	private static readonly List<Def> Defs = new List<Def>
	{
		new Def
		{
			id = "w10",
			ru = "Выжить 10 волн",
			en = "Survive 10 waves",
			hit = (int w, int k, int b) => w >= 10
		},
		new Def
		{
			id = "w20",
			ru = "Выжить 20 волн",
			en = "Survive 20 waves",
			hit = (int w, int k, int b) => w >= 20
		},
		new Def
		{
			id = "w40",
			ru = "Выжить 40 волн",
			en = "Survive 40 waves",
			hit = (int w, int k, int b) => w >= 40
		},
		new Def
		{
			id = "evac",
			ru = "Эвакуация (60 волна)",
			en = "Evacuation (wave 60)",
			hit = (int w, int k, int b) => w >= 60
		},
		new Def
		{
			id = "k100",
			ru = "Первая сотня (100 килов)",
			en = "First hundred (100 kills)",
			hit = (int w, int k, int b) => k >= 100
		},
		new Def
		{
			id = "k1000",
			ru = "1000 килов",
			en = "1000 kills",
			hit = (int w, int k, int b) => k >= 1000
		},
		new Def
		{
			id = "k5000",
			ru = "5000 килов",
			en = "5000 kills",
			hit = (int w, int k, int b) => k >= 5000
		},
		new Def
		{
			id = "b25",
			ru = "Крепость (25 построек)",
			en = "Fortress (25 buildings)",
			hit = (int w, int k, int b) => b >= 25
		},
		new Def
		{
			id = "b60",
			ru = "Мегабаза (60 построек)",
			en = "Megabase (60 buildings)",
			hit = (int w, int k, int b) => b >= 60
		}
	};

	private static readonly Queue<Toast> pendingToasts = new Queue<Toast>();

	private static Toast activeToast;

	private static float toastStarted;

	private const float ToastLife = 4.5f;

	internal static readonly ModeAward[] ModeAwards = new ModeAward[]
	{
		new ModeAward("base-supply-shortage","шойгу, герасимов! где блин боеприпасы!? у нас нехватка 70%!","Остаться без металла, нефти и бензина либо потерять последний источник добычи."),
		new ModeAward("base-p1sun-launch","дрон-писюн в бой","Отправить saulik-antidron на первый перехват птицы."),
		new ModeAward("base-speedrun-2041","спидран 20:41","Включить автоматический бхоп в настройках."),
		new ModeAward("base-start", "Начало", "Запустить игру."),
		new ModeAward("base-map", "Здравствуй, солдат", "Войти в режим обороны на любой карте."),
		new ModeAward("base-early", "Рвение в бой", "Начать волну досрочно клавишей J."),
		new ModeAward("base-surrender", "Капитуляция", "Завершить активную волну клавишей K."),
		new ModeAward("base-death", "Капитан, у нас потери!", "Погибнуть в обороне."),
		new ModeAward("base-aa", "Небесная кара", "Построить зенитку или зенитный ракетный комплекс."),
		new ModeAward("base-light", "Глаз Саурона", "Установить зенитный прожектор."),
		new ModeAward("base-mlrs", "Тотальный апокалипсис", "Установить РСЗО."),
		new ModeAward("base-survive", "Был в бою", "Завершить 10 волн в одной обороне без гибели."),
		new ModeAward("base-zip", "Логистик", "Построить зиплайн."),
		new ModeAward("base-power", "Электрика — наше всё", "Построить генератор и опору ЛЭП в одной обороне."),
		new ModeAward("base-tech", "Технологии", "Построить Квадро- или плазмотурель."),
		new ModeAward("base-oil", "Нефтяник", "Захватить нефтяную вышку."),
		new ModeAward("base-mine", "Бунт в шахте!", "Захватить шахту."),
		new ModeAward("base-conveyor", "Старший логист", "Построить конвейер."),
		new ModeAward("base-pipe", "Качаешь бабло?", "Провести трубу нефти."),
		new ModeAward("base-vat", "Пыльный карман", "Забрать металл из своего чана руды."),
		new ModeAward("base-blade", "Мясорез", "Построить лезвия."),
		new ModeAward("base-fire", "Барбекю", "Убить зомби стационарным огнемётом."),
		new ModeAward("base-bird-death-no-aa","дырявое ПВО мля","Погибнуть от сброшенного птицей зомби, когда на базе нет ПВО."),
		new ModeAward("base-bird-hit", "Небо!", "Получить урон от зомби, которого сбросила птица."),
		new ModeAward("base-storage", "Металлический магнат", "Построить склад металла."),
		new ModeAward("base-bird-sam", "Как из пушки по воробьям", "Сбить птицу зенитным ракетным комплексом."),
		new ModeAward("base-own-wall","рукожоп","Разрушить стену своей базы собственной гранатой."),
		new ModeAward("base-grenade-wall", "Разрушитель", "Разрушить стену ручной гранатой."),
		new ModeAward("base-victory", "Финал", "Дойти до финальных титров обороны."),
		new ModeAward("base-grid", "А нам ваш интернет и… не нужон", "Собрать связную сеть из пяти опор ЛЭП."),
		new ModeAward("train-start", "Новая профессия", "Начать или продолжить «Поезд смерти»."),
		new ModeAward("train-move", "Чух-чух!", "Тронуться с места."),
		new ModeAward("train-stop", "Остановка", "Остановить состав у станции."),
		new ModeAward("train-loot", "Грабёж!", "Забрать припасы со станции."),
		new ModeAward("train-1000", "Далёкое путешествие", "Доехать до отметки 1000 м."),
		new ModeAward("train-battery", "Электрик", "Установить аккумулятор."),
		new ModeAward("train-turret", "Оборона", "Установить орудие или турель."),
		new ModeAward("train-460", "Тяжёлая артиллерия", "Установить орудие калибра 460 мм."),
		new ModeAward("train-night", "Страшно", "Встретить первую ночь на поезде."),
		new ModeAward("train-dawn", "Пережили…", "Дождаться рассвета после ночной волны."),
		new ModeAward("train-village", "Большой улов", "Остановиться в посёлке."),
		new ModeAward("train-village-loot", "Большой куш", "Забрать припасы в посёлке."),
		new ModeAward("train-clear", "Маньяк", "Убить всех зомби, охраняющих один посёлок."),
		new ModeAward("train-speed", "Скооорость!", "Превысить 95,5 км/ч после повышения предела скорости."),
		new ModeAward("train-flat", "Упс…", "Остаться ночью с разряженными тяговой и резервной батареями."),
		new ModeAward("train-snake", "Абордаж!", "Пережить начало нападения змея на вагон."),
		new ModeAward("train-repel", "Отбились…", "Уничтожить напавшего на состав змея."),
		new ModeAward("train-solar", "Было ваше, стало моё", "Снять действующую солнечную панель на станции."),
		new ModeAward("train-dynamite", "Взрывная игрушка", "Взорвать первую пачку динамита в «Поезде смерти»."),
		new ModeAward("train-moon", "Вампиров призываешь?", "Десять раз выстрелить в луну в «Поезде смерти»."),
		new ModeAward("train-deck", "Раздвигаем границы", "Установить настил, расширяющий вагон."),
		new ModeAward("train-bridge", "Тупик", "Добраться до разрушенного моста у ущелья."),
		new ModeAward("train-switch", "Смена курса", "Перевести стрелку объезда у разрушенного моста."),
		new ModeAward("train-64000", "Последний километр!", "Доехать до отметки 64 000 м."),
		new ModeAward("train-victory", "Дом, милый дом", "Доехать до бастиона и дождаться закрытия ворот."),
		new ModeAward("base-bomb", "Уничтожитель миров", "Вызвать бомбардировщик авиаудара."),

























		new ModeAward("travel-start", "Бутафория", "Увидеть бастион в начале маршрута."),
		new ModeAward("travel-100", "Начало великого дела", "Дойти до отметки 100 м."),
		new ModeAward("travel-house", "Батя в здании", "Войти в первый дом Соснового кордона."),
		new ModeAward("travel-loot", "Сборщик", "Забрать припасы из трёх ящиков одного посёлка."),
		new ModeAward("travel-tree", "Дровосек", "Срубить дерево."),
		new ModeAward("travel-wood", "Максимальный древесняк", "Накопить 240 единиц дерева в кармане."),
		new ModeAward("travel-night", "Темно как в ж…", "Встретить ночь на маршруте."),
		new ModeAward("travel-dawn", "Ночь пройдёт, настанет утро ясное…", "Дождаться рассвета после первой ночи."),
		new ModeAward("travel-biome", "Новый мир", "Войти во второй или последующий биом."),
		new ModeAward("travel-fort", "Оборона", "Установить баррикаду или стену внутри дома."),
		new ModeAward("travel-shotgun", "Жри свинец!", "Убить зомби из дробовика с расстояния до 3 м."),
		new ModeAward("travel-8173", "Длинные дистанции", "Дойти до отметки 8173 м."),
		new ModeAward("travel-10000", "Финишная прямая", "Дойти до отметки 10 000 м."),
		new ModeAward("travel-victory", "Дошёл…", "Дойти до бастиона в конце маршрута."),
		new ModeAward("travel-weapons", "Затаился", "Собрать все двенадцать образцов оружия."),
		new ModeAward("travel-relic", "Реликвия прошлого", "Найти раздатчик на маршруте."),
		new ModeAward("travel-quit", "Давай, до свидания!", "Выйти из забега, когда счётчик пути показывает 5375 м.")
	};

	private static readonly Dictionary<string, ModeAward> ModeIndex = IndexAwards();

	private static readonly HashSet<string> EarnedModeAwards = new HashSet<string>();

	private const string ResetEpochKey = "ach_profile_epoch";

	private const string StartupResetKey = "ach_startup_reset";

	private static readonly Dictionary<string, int> Targets = new Dictionary<string, int>
	{
		{ "base-survive", 10 },
		{ "train-1000", 1000 },
		{ "train-64000", 64000 },
		{ "travel-100", 100 },
		{ "travel-8173", 8173 },
		{ "travel-10000", 10000 },
		{ "travel-wood", 240 },
		{ "travel-weapons", 12 },
		{ "travel-loot", 3 }
	};

	public static int Total => Defs.Count + ModeAwards.Length;

	internal static int LegacyCount => Defs.Count;

	public static int Earned
	{
		get
		{
			int num = 0;
			foreach (Def def in Defs)
			{
				if (Unlocked(def.id))
				{
					num++;
				}
			}
			ModeAward[] modeAwards = ModeAwards;
			for (int i = 0; i < modeAwards.Length; i++)
			{
				if (Unlocked(modeAwards[i].Id))
				{
					num++;
				}
			}
			return num;
		}
	}

	internal static int Epoch => PlayerPrefs.GetInt("ach_profile_epoch");

	internal static bool InOrdinaryDefense
	{
		get
		{
			if (GameManager.Instance != null && DeathTrain.Active == null && TravelerMode.Active == null && !GameRoot.IsTutorial && !GameRoot.IsZvZ && !GameRoot.IsPvp && !GameRoot.Sandbox)
			{
				return !GameRoot.ModTest;
			}
			return false;
		}
	}

	internal static bool ShowingToast(string id)
	{
		return activeToast.id == id;
	}

	private static bool Unlocked(string id)
	{
		return PlayerPrefs.GetInt("ach_" + id) == 1;
	}

	private static void RecordUnlock(string id, string title)
	{
		string text = "ach_" + id;
		PlayerPrefs.SetInt(text, 1);
		PlayerPrefs.SetString(text + "_date", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
		PlayerPrefs.Save();
		pendingToasts.Enqueue(new Toast
		{
			id = id,
			title = title
		});
	}

	internal static string DateLabel(string id)
	{
		if (!DateTime.TryParse(PlayerPrefs.GetString("ach_" + id + "_date"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result))
		{
			return "";
		}
		return result.ToLocalTime().ToString(Lang.T("dd.MM.yyyy", "yyyy-MM-dd"));
	}

	public static void Tick(int wave, int kills, int builds)
	{
		foreach (Def def in Defs)
		{
			if (!Unlocked(def.id) && def.hit(wave, kills, builds))
			{
				RecordUnlock(def.id, Lang.T(def.ru, def.en));
			}
		}
	}

	internal static ModeAward LegacyAward(int index)
	{
		Def def = Defs[index];
		return new ModeAward(def.id, Lang.T(def.ru, def.en), "");
	}

	public static void DrawToast()
	{
		if (Event.current.type != EventType.Repaint)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (activeToast.id == null || unscaledTime - toastStarted >= 4.5f)
		{
			activeToast = default(Toast);
			if (pendingToasts.Count == 0)
			{
				return;
			}
			activeToast = pendingToasts.Dequeue();
			toastStarted = unscaledTime;
		}
		float num = unscaledTime - toastStarted;
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num / 0.24f));
		float num3 = num2 * Mathf.Clamp01((4.5f - num) / 0.4f);
		float num4 = Mathf.Min(445f, UI.W - 40f);
		Rect r = new Rect((UI.W - num4) * 0.5f, 24f - 22f * (1f - num2), num4, 82f);
		Color color = GUI.color;
		GUI.color = new Color(color.r, color.g, color.b, color.a * num3);
		global::AchievementArt.Tile(r, activeToast.id, unlocked: true);
		global::AchievementArt.Badge(new Rect(r.x + 16f, r.y + 16f, 50f, 50f), activeToast.id, unlocked: true);
		global::AchievementArt.Label(new Rect(r.x + 82f, r.y + 12f, num4 - 96f, 20f), Lang.T("ДОСТИЖЕНИЕ ПОЛУЧЕНО", "ACHIEVEMENT UNLOCKED"), 13, EngineerUI.Amber, bold: true);
		global::AchievementArt.Label(new Rect(r.x + 82f, r.y + 32f, num4 - 96f, 39f), activeToast.title, 19, Color.white, bold: true, TextAnchor.MiddleLeft);
		global::AchievementArt.Progress(new Rect(r.x + 2f, r.yMax - 3f, num4 - 4f, 2f), 1f - num / 4.5f, EngineerUI.Amber);
		GUI.color = color;
	}

	private static Dictionary<string, ModeAward> IndexAwards()
	{
		Dictionary<string, ModeAward> dictionary = new Dictionary<string, ModeAward>(ModeAwards.Length);
		ModeAward[] modeAwards = ModeAwards;
		for (int i = 0; i < modeAwards.Length; i++)
		{
			ModeAward value = modeAwards[i];
			dictionary.Add(value.Id, value);
		}
		return dictionary;
	}

	internal static bool HasAward(string id)
	{
		if (!EarnedModeAwards.Contains(id))
		{
			return Unlocked(id);
		}
		return true;
	}

	internal static void RecordStartup()
	{
		if (PlayerPrefs.GetInt("ach_startup_reset") == 0)
		{
			Unlock("base-start");
		}
	}

	internal static void ResetProgress()
	{
		ModeAward[] modeAwards = ModeAwards;
		for (int i = 0; i < modeAwards.Length; i++)
		{
			Forget(modeAwards[i].Id);
		}
		foreach (Def def in Defs)
		{
			Forget(def.id);
		}
		PlayerPrefs.DeleteKey("save_achievement_streak");
		PlayerPrefs.SetInt("ach_profile_epoch", Epoch + 1);
		PlayerPrefs.SetInt("ach_startup_reset", 1);
		EarnedModeAwards.Clear();
		pendingToasts.Clear();
		activeToast = default(Toast);
		PlayerPrefs.Save();
		static void Forget(string id)
		{
			PlayerPrefs.DeleteKey("ach_" + id);
			PlayerPrefs.DeleteKey("ach_" + id + "_date");
			PlayerPrefs.DeleteKey("ach_progress_" + id);
		}
	}

	internal static int Target(string id)
	{
		if (!Targets.TryGetValue(id, out var value))
		{
			return 0;
		}
		return value;
	}

	internal static int Best(string id)
	{
		return PlayerPrefs.GetInt("ach_progress_" + id);
	}

	internal static void RecordProgress(string id, int count)
	{
		if (count > 0 && !HasAward(id) && count > Best(id))
		{
			PlayerPrefs.SetInt("ach_progress_" + id, Mathf.Min(count, Target(id)));
		}
	}

	internal static void RecordObjective(string id, int count, int checkpoint = 1)
	{
		int num = Target(id);
		if (num != 0 && !HasAward(id))
		{
			if (count >= num)
			{
				Unlock(id);
			}
			else
			{
				RecordProgress(id, count / checkpoint * checkpoint);
			}
		}
	}

	internal static void Unlock(string id)
	{
		if (ModeIndex.TryGetValue(id, out var value) && EarnedModeAwards.Add(id) && !Unlocked(id))
		{
			switch (id)
			{
			case "base-map":
			case "train-start":
			case "travel-start":
				PlayerPrefs.DeleteKey("ach_startup_reset");
				break;
			}
			RecordUnlock(id, value.Title);
		}
	}

	internal static void DefenseAward(string id)
	{
		if (InOrdinaryDefense)
		{
			Unlock(id);
		}
	}

	internal static void DefensePlacement(int type)
	{
		if (InOrdinaryDefense)
		{
			string text;
			switch (type)
			{
			case 15:
			case 36:
				text = "base-aa";
				break;
			case 53:
				text = "base-light";
				break;
			case 57:
				text = "base-mlrs";
				break;
			case 46:
				text = "base-zip";
				break;
			case 40:
			case 41:
				text = "base-tech";
				break;
			case 30:
				text = "base-conveyor";
				break;
			case 27:
				text = "base-pipe";
				break;
			case 24:
				text = "base-blade";
				break;
			case 56:
				text = "base-storage";
				break;
			default:
				text = null;
				break;
			}
			string text2 = text;
			if (text2 != null)
			{
				Unlock(text2);
			}
		}
	}
}
