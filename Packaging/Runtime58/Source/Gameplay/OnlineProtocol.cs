using System;

public static class OnlineProtocol
{
	private static readonly string[] args = Environment.GetCommandLineArgs();

	public static string Argument(string name)
	{
		for (int i = 0; i < args.Length; i++)
		{
			if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
			{
				if (i + 1 >= args.Length || args[i + 1].StartsWith("-"))
				{
					return "true";
				}
				return args[i + 1];
			}
		}
		return null;
	}

	public static bool Finite(float n)
	{
		if (!float.IsNaN(n) && !float.IsInfinity(n))
		{
			return Math.Abs(n) < 1000000f;
		}
		return false;
	}
}
