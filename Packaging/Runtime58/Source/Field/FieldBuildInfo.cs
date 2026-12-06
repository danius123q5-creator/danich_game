using UnityEngine;

public static class FieldBuildInfo
{
	public const string Label = GameVersion.Current;

	public static void Draw()
	{
		Color color = GUI.color;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleRight
		};
		GUI.color = new Color(1f, 0.95f, 0.8f, 0.94f);
		EngineerUI.Panel(new Rect(UI.W - 315f, UI.H - 54f, 295f, 34f), 0.84f);
		GUI.Label(new Rect(UI.W - 305f, UI.H - 54f, 276f, 34f), Lang.T("Сборка ", "Build ") + Label, style);
		GUI.color = color;
	}
}
