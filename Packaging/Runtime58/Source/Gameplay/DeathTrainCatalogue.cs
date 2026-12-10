using System;

public static class DeathTrainCatalogue
{
	public static readonly string[] ResourceNames = new string[24]
	{
		"Металл", "Медь", "Провода", "АКБ", "Зарядные устройства", "Солнечные панели", "Генераторы", "Канистры", "Топливо, л", "Вода",
		"Провизия", "Медикаменты", "Патроны 7.62", "Патроны 12.7", "Снаряды 20 мм", "Снаряды 37 мм", "Снаряды 57 мм", "Снаряды 75 мм", "Снаряды 90 мм", "Снаряды 105 мм",
		"Снаряды 120 мм", "Снаряды 152 мм", "Снаряды 460 мм", "Пачки динамита"
	};

	public const int DeckExtension = 80;

	public const int WideShield = 81;

	public const int WindGenerator = 82;

	public const int HeavyArtillery = 83;

	public const int HeavyCaliber = 11;

	public static readonly string[] Families = new string[9] { "Броня", "АКБ", "Солнце", "Зарядка", "Генерация", "Орудия", "Проводка", "Снабжение", "Полы" };

	public static readonly string[] Calibers = new string[11]
	{
		"7.62 мм", "12.7 мм", "20 мм", "37 мм", "57 мм", "75 мм", "90 мм", "105 мм", "120 мм", "152 мм",
		"460 мм"
	};

	private static readonly string[][] Names = new string[8][]
	{
		new string[10] { "Стальной борт", "Решётчатый экран", "Усиленный борт", "Носовой отбойник", "Защита сцепки", "Стальная крыша", "Композитный экран", "Противоосколочная юбка", "Бронекапсула АКБ", "Цитадель локомотива" },
		new string[10] { "АКБ дорожная", "АКБ вагонная", "АКБ усиленная", "АКБ свинцовая", "АКБ тяговая", "АКБ блок А", "АКБ блок Б", "АКБ тяжёлая", "АКБ промышленная", "АКБ стратегический резерв" },
		new string[10] { "Солнечный модуль 01", "Солнечный модуль 02", "Солнечная рама", "Солнечная кассета", "Солнечный тент", "Солнечная ферма А", "Солнечная ферма Б", "Солнечный купол", "Солнечная секция", "Солнечная электростанция" },
		new string[10] { "Зарядник ручной", "Зарядник вагонный", "Зарядный мост", "Зарядная стойка", "Зарядник двойной", "Зарядный шкаф", "Зарядная станция", "Зарядник скоростной", "Зарядный преобразователь", "Зарядный узел депо" },
		new string[10] { "Генератор походный", "Генератор бензиновый", "Генератор дизельный", "Генератор вагонный", "Генератор спаренный", "Генератор тяжёлый", "Генератор локомотивный", "Генератор резервный", "Генератор промышленный", "Генератор магистральный" },
		new string[10] { "Пулемёт 7.62 мм", "Пулемёт 12.7 мм", "Автопушка 20 мм", "Автопушка 37 мм", "Орудие 57 мм", "Орудие 75 мм", "Орудие 90 мм", "Орудие 105 мм", "Орудие 120 мм", "Орудие 152 мм" },
		new string[10] { "Медный жгут", "Клеммная коробка", "Силовой провод", "Предохранительный блок", "Распределительная шина", "Контактор тяги", "Реле зарядки", "Инвертор", "Пульт распределения", "Магистральная сеть" },
		new string[10] { "Ящик инструментов", "Склад запчастей", "Стойка канистр", "Водяной бак", "Рацион-бокс", "Медицинский шкаф", "Ремонтный верстак", "Склад боеприпасов", "Пункт снабжения", "Инженерная мастерская" }
	};

	public static readonly TrainItem[] Items = Build();

	public static readonly TrainItem[][] ItemsByFamily = BuildFamilies();

	public static bool IsShield(int id)
	{
		if (id >= 0)
		{
			if (id >= 10)
			{
				return id == 81;
			}
			return true;
		}
		return false;
	}

	private static TrainItem[][] BuildFamilies()
	{
		TrainItem[][] array = new TrainItem[Families.Length][];
		for (int i = 0; i < array.Length; i++)
		{
			int group = i;
			array[group] = Array.FindAll(Items, (TrainItem item) => item.Family == group);
		}
		return array;
	}

	private static TrainItem[] Build()
	{
		TrainItem[] array = new TrainItem[84];
		for (int i = 0; i < 8; i++)
		{
			for (int j = 1; j <= 10; j++)
			{
				TrainResource component = i switch
				{
					6 => TrainResource.Copper, 
					5 => (TrainResource)(12 + j - 1), 
					4 => TrainResource.Generator, 
					3 => TrainResource.Charger, 
					2 => TrainResource.SolarPanel, 
					1 => TrainResource.Battery, 
					_ => TrainResource.Metal, 
				};
				array[i * 10 + j - 1] = new TrainItem
				{
					Id = i * 10 + j - 1,
					Family = i,
					Tier = j,
					Name = Names[i][j - 1],
					MetalCost = 12 + j * 7,
					WireCost = ((i != 0 && i != 7) ? (1 + j / 3) : 0),
					Component = component
				};
			}
		}
		array[80] = new TrainItem
		{
			Id = 80,
			Family = 8,
			Tier = 1,
			Name = "Боковой настил",
			MetalCost = 40,
			Component = TrainResource.Metal
		};
		array[81] = new TrainItem
		{
			Id = 81,
			Family = 0,
			Tier = 7,
			Name = "Широкий наружный щит",
			MetalCost = 78,
			Component = TrainResource.Metal
		};
		array[82] = new TrainItem
		{
			Id = 82,
			Family = 4,
			Tier = 1,
			Name = "Ветрогенератор",
			MetalCost = 70,
			WireCost = 5,
			Component = TrainResource.Generator
		};
		array[83] = new TrainItem
		{
			Id = 83,
			Family = 5,
			Tier = 11,
			Name = "Тяжёлая артиллерия 460 мм",
			MetalCost = 235,
			WireCost = 12,
			Component = TrainResource.Ammo460
		};
		return array;
	}
}
