using UnityEngine;

public static class UISettings
{
	public static float Scale = 1f;

	public static int AccentIndex = 0;

	public static float Crosshair = 1f;

	public static float PanelAlpha = 0.55f;

	public static float SfxVolume = 1f;

	public static bool MusicOn = true;

	public static bool RealisticDestruction = true;

	public const int MinLineHeight = 3, MaxLineHeight = 12, DefaultLineHeight = 6;
	public static int RaisedLineHeight = DefaultLineHeight;

	public static void SetOldPhysics(bool enabled)
	{
		RealisticDestruction = !enabled;
		if (!enabled) return;
		FieldGeometry.StopVoxelDamage();
		foreach (var wall in Object.FindObjectsByType<VoxelWallDamage>(FindObjectsSortMode.None))
			wall.SuspendVoxelDamage();
	}

	public const int ElementCount = 6;

	public static readonly Vector2[] Offsets = new Vector2[6];

	public static bool EditLayout;

	public static readonly Color[] Accents = new Color[6]
	{
		new Color(0.45f, 0.8f, 1f),
		new Color(0.5f, 0.9f, 0.5f),
		new Color(1f, 0.8f, 0.3f),
		new Color(1f, 0.45f, 0.45f),
		new Color(0.85f, 0.55f, 1f),
		new Color(0.95f, 0.95f, 0.95f)
	};

	public static readonly string[] AccentNames = new string[6]
	{
		Lang.T("Синий", "Blue"),
		Lang.T("Зелёный", "Green"),
		Lang.T("Янтарь", "Amber"),
		Lang.T("Красный", "Red"),
		Lang.T("Фиолет", "Violet"),
		Lang.T("Белый", "White")
	};

	private static bool loaded;

	public static bool Krasota
	{
		get
		{
			return PlayerPrefs.GetInt("krasota_on") == 1;
		}
		set
		{
			PlayerPrefs.SetInt("krasota_on", value ? 1 : 0);
		}
	}

	public static Color Accent => Accents[Mathf.Clamp(AccentIndex, 0, Accents.Length - 1)];

	public static void EnsureLoaded()
	{
		if (!loaded)
		{
			Load();
		}
	}

	public static void Load()
	{
		loaded = true;
		RaisedLineHeight = Mathf.Clamp(PlayerPrefs.GetInt("raised_line_height", DefaultLineHeight), MinLineHeight, MaxLineHeight);
		Scale = PlayerPrefs.GetFloat("ui_scale", 1f);
		AccentIndex = PlayerPrefs.GetInt("ui_accent");
		Crosshair = PlayerPrefs.GetFloat("ui_cross", 1f);
		PanelAlpha = PlayerPrefs.GetFloat("ui_alpha", 0.55f);
		SfxVolume = PlayerPrefs.GetFloat("ui_vol", 1f);
		AudioListener.volume = SfxVolume;
		MusicOn = PlayerPrefs.GetInt("music_on", 1) == 1;
		RealisticDestruction = PlayerPrefs.GetInt("realistic_destruction", 1) == 1;
		for (int i = 0; i < 6; i++)
		{
			Offsets[i] = new Vector2(PlayerPrefs.GetFloat($"ui_off{i}x"), PlayerPrefs.GetFloat($"ui_off{i}y"));
		}
	}

	public static void Save()
	{
		PlayerPrefs.SetInt("raised_line_height", RaisedLineHeight);
		PlayerPrefs.SetFloat("ui_scale", Scale);
		PlayerPrefs.SetInt("ui_accent", AccentIndex);
		PlayerPrefs.SetFloat("ui_cross", Crosshair);
		PlayerPrefs.SetFloat("ui_alpha", PanelAlpha);
		PlayerPrefs.SetFloat("ui_vol", SfxVolume);
		PlayerPrefs.SetInt("realistic_destruction", RealisticDestruction ? 1 : 0);
		for (int i = 0; i < 6; i++)
		{
			PlayerPrefs.SetFloat($"ui_off{i}x", Offsets[i].x);
			PlayerPrefs.SetFloat($"ui_off{i}y", Offsets[i].y);
		}
		PlayerPrefs.Save();
	}

	public static void Reset()
	{
		RaisedLineHeight = DefaultLineHeight;
		Scale = 1f;
		AccentIndex = 0;
		Crosshair = 1f;
		PanelAlpha = 0.55f;
		RealisticDestruction = true;
	}

	public static void ResetLayout()
	{
		for (int i = 0; i < 6; i++)
		{
			Offsets[i] = Vector2.zero;
		}
	}
}
