using UnityEngine;

public static class FieldGridPowerAlert
{
	private static GUIStyle warning;

	private static GUIStyle secondary;

	internal static int LastSeverity;

	public static int Severity(int now, int peak, int max, bool over)
	{
		if (over || now > max)
		{
			return 2;
		}
		if (peak > max)
		{
			return 1;
		}
		return 0;
	}

	public static void Label(Rect original, string existing, GUIStyle originalStyle, int now, int peak, int max, bool over)
	{
		int num = (LastSeverity = Severity(now, peak, max, over));
		if (num == 0)
		{
			GUI.Label(original, existing, originalStyle);
			return;
		}
		Rect rect = new Rect(original.x, original.y + 44f, original.width, Mathf.Max(0f, original.height - 44f));
		if (rect.height < 43f)
		{
			GUI.Label(original, existing, originalStyle);
			return;
		}
		bool num2 = num == 2;
		int num3 = (num2 ? now : peak);
		int num4 = Mathf.Max(0, num3 - max);
		int num5 = ((max > 0) ? Mathf.RoundToInt(100f * (float)num3 / (float)max) : 0);
		string text = (num2 ? Lang.T("ПЕРЕГРУЗКА СЕТИ", "GRID OVERLOAD") : Lang.T("НЕ ХВАТАЕТ МОЩНОСТИ", "POWER SHORTAGE"));
		string text2 = ((max > 0) ? Lang.T($"{num3}/{max} Вт ({num5}%)", $"{num3}/{max} W ({num5}%)") : Lang.T($"{num3}/{max} Вт", $"{num3}/{max} W"));
		string text3 = ((num4 > 0) ? Lang.T($"Дефицит {num4} Вт", $"Short by {num4} W") : Lang.T("Текущая перегрузка", "Current overload"));
		Color color = (num2 ? new Color(1f, 0.44f, 0.36f) : new Color(1f, 0.85f, 0.25f));
		if (warning == null)
		{
			warning = new GUIStyle(originalStyle)
			{
				fontSize = 12,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = true
			};
		}
		if (secondary == null)
		{
			secondary = new GUIStyle(originalStyle)
			{
				fontSize = 10,
				wordWrap = true,
				clipping = TextClipping.Clip
			};
		}
		Color color2 = GUI.color;
		try
		{
			Rect position = new Rect(rect.x, rect.y, rect.width, 44f);
			GUI.color = new Color(color.r * 0.19f, color.g * 0.19f, color.b * 0.19f, 0.92f);
			GUI.DrawTexture(position, Texture2D.whiteTexture);
			GUI.color = color;
			GUI.DrawTexture(new Rect(rect.x, rect.y, 3f, 44f), Texture2D.whiteTexture);
			warning.normal.textColor = color;
			GUI.color = Color.white;
			GUI.Label(position, new GUIContent(text + "\n" + text2 + " · " + text3, existing), warning);
			secondary.normal.textColor = originalStyle.normal.textColor;
			Rect position2 = new Rect(rect.x, rect.y + 45f, rect.width, rect.height - 45f);
			string text4 = (existing ?? "").Trim().ToLowerInvariant().Replace('ё', 'е');
			if (text4 != "все в порядке" && text4 != "all good")
			{
				GUI.Label(position2, existing, secondary);
			}
		}
		finally
		{
			GUI.color = color2;
		}
	}
}
