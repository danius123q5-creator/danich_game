using UnityEngine;

public static class Lang
{
	public static bool EN;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Load()
	{
		EN = PlayerPrefs.GetInt("lang_en") == 1;
	}

	public static void Set(bool en)
	{
		EN = en;
		PlayerPrefs.SetInt("lang_en", en ? 1 : 0);
		PlayerPrefs.Save();
	}

	public static void Toggle()
	{
		Set(!EN);
	}

	public static string T(string ru, string en)
	{
		if (!EN)
		{
			return ru;
		}
		return en;
	}
}
