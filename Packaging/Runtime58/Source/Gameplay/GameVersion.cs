using System.IO;
using UnityEngine;

public static class GameVersion
{
	public const string Current = "5.8.1.1.1";

	public const string WebCodename = "еблан эдишн zombie shooter";

	public static bool IsSteamBuild { get; } = File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), "steam-release.marker"));

	public static string Codename => Lang.T("Большой пролом и ультра", "Large Breach and Ultra");

	public static string Copyright => Lang.T("© 2026 Danich. Все права защищены. Лицензия EULA (Настройки).", "© 2026 Danich. All Rights Reserved. EULA licensed (Settings).");
}
