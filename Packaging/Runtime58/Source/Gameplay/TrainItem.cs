public sealed class TrainItem
{
	public int Id;

	public int Family;

	public int Tier;

	public int MetalCost;

	public int WireCost;

	public string Name;

	public TrainResource Component;

	public string Effect
	{
		get
		{
			if (Id != 83)
			{
				if (Id != 82)
				{
					if (Id != 80)
					{
						if (Family != 0)
						{
							if (Family != 1)
							{
								if (Family != 2)
								{
									if (Family != 3)
									{
										if (Family != 4)
										{
											if (Family != 5)
											{
												if (Family != 6)
												{
													return $"Снабжение: +{Tier * 25} вместимости; ремонт и медицина";
												}
												return $"Электропроводка: +{Tier * 3}% эффективности";
											}
											return "Пушка " + DeathTrainCatalogue.Calibers[Tier - 1] + "; боеприпасы обязательны";
										}
										return $"Генератор {Tier * 3} Вт·ч/с; расход топлива";
									}
									return $"Перенос заряда из АКБ {Tier * 2} Вт·ч/с";
								}
								return $"Солнечная выработка {(float)Tier * 0.55f:0.0} Вт·ч/с";
							}
							return $"Резерв АКБ +{Tier * 150} Вт·ч";
						}
						return $"Броня +{Tier * 35}; поглощение урона";
					}
					return "Квадратная секция пола 0,9 × 0,9 м · ставится вдоль борта";
				}
				return "Заряжает резерв от ветра и движения поезда";
			}
			return "460 мм · взрыв по площади";
		}
	}
}
