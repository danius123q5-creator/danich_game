using System;

internal static class WaveBuildPrice
{
	public static int Scale(int basePrice, int wave)
	{
		if (basePrice <= 0 || wave <= 1)
		{
			return basePrice;
		}
		long num = (long)wave - 1L;
		long num2 = Math.Max(num, (basePrice * num + 19) / 20);
		return (int)Math.Min(2147483647L, basePrice + num2);
	}
}
