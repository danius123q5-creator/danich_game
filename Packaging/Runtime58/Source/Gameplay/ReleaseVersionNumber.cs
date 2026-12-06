using System;
using System.Globalization;
using System.IO;

internal static class ReleaseVersionNumber
{
	internal static bool TryParse(string text, out int[] parts)
	{
		parts = null;
		if (string.IsNullOrEmpty(text) || text.Length > 64)
		{
			return false;
		}
		string[] array = text.Split('.');
		if (array.Length < 2)
		{
			return false;
		}
		int[] array2 = new int[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			if (!int.TryParse(array[i], NumberStyles.None, CultureInfo.InvariantCulture, out array2[i]))
			{
				return false;
			}
		}
		parts = array2;
		return true;
	}

	internal static int Compare(string first, string second)
	{
		if (!TryParse(first, out var parts) || !TryParse(second, out var parts2))
		{
			throw new InvalidDataException("Некорректная версия выпуска");
		}
		for (int i = 0; i < Math.Max(parts.Length, parts2.Length); i++)
		{
			int num = ((i < parts.Length) ? parts[i] : 0);
			int num2 = ((i < parts2.Length) ? parts2[i] : 0);
			if (num != num2)
			{
				return num.CompareTo(num2);
			}
		}
		return 0;
	}
}
