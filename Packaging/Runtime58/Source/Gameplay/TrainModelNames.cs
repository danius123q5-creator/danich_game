internal static class TrainModelNames
{
	public static bool ContainsName(this string[] names, string name)
	{
		for (int i = 0; i < names.Length; i++)
		{
			if (names[i] == name)
			{
				return true;
			}
		}
		return false;
	}
}
