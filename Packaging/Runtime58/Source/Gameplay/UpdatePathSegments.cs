internal static class UpdatePathSegments
{
	public static bool ContainsSegment(this string[] parts, string text)
	{
		for (int i = 0; i < parts.Length; i++)
		{
			if (parts[i] == text)
			{
				return true;
			}
		}
		return false;
	}
}
