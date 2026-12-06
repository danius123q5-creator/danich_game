using System;
using UnityEngine;

public static class FieldPanelControls
{
	private static GUIStyle style;

	private static readonly bool Qa = Array.IndexOf(Environment.GetCommandLineArgs(), "-panel-controls-check") >= 0;

	internal static Rect LastFooter;

	internal static bool LastFits;

	internal static int DrawCount;

	internal static int Invoked;

	internal static int PlayerEvents;

	internal static int PanelEvents;

	internal static EventType LastEvent;

	private static bool mapped;

	private static Rect currentFooter;

	public static void PlayerGui()
	{
		if (Qa)
		{
			PlayerEvents++;
		}
	}

	public static void PanelGui()
	{
		if (Qa)
		{
			PanelEvents++;
		}
	}

	public static Rect Footer(float width, float height, int corner)
	{
		float num = ((corner == 1 || corner == 2) ? 14f : (width - 780f - 14f));
		float num2 = corner switch
		{
			3 => 170f, 
			2 => 60f, 
			_ => height - 250f - 44f, 
		};
		float num3 = Mathf.Max(0f, num);
		float num4 = Mathf.Min(width, num + 780f);
		return new Rect(num3, num2 + 250f, Mathf.Max(0f, num4 - num3), Mathf.Min(38f, Mathf.Max(0f, height - num2 - 250f - 4f)));
	}

	public static Rect Place(Rect original)
	{
		if (Qa)
		{
			Invoked++;
			LastEvent = Event.current.type;
		}
		currentFooter = Footer(UI.W, UI.H, GridHud.Corner);
		mapped = GridHud.Visible && !PlayerController.BuildMenuOpen && currentFooter.width >= 160f && currentFooter.height >= 18f;
		if (!mapped)
		{
			return original;
		}
		return currentFooter;
	}

	public static void Label(Rect original, string text, GUIStyle originalStyle)
	{
		if (!mapped)
		{
			GUI.Label(original, text, originalStyle);
			return;
		}
		Rect lastFooter = currentFooter;
		if (style == null)
		{
			style = new GUIStyle(originalStyle)
			{
				fontStyle = FontStyle.Normal,
				wordWrap = true,
				richText = true,
				alignment = TextAnchor.MiddleCenter,
				clipping = TextClipping.Clip
			};
		}
		Rect position = new Rect(lastFooter.x + 8f, lastFooter.y + 2f, lastFooter.width - 16f, lastFooter.height - 4f);
		GUIContent content = new GUIContent(text);
		style.fontSize = 15;
		while (style.fontSize > 9 && !(style.CalcHeight(content, position.width) <= position.height))
		{
			style.fontSize--;
		}
		GUI.Label(position, content, style);
		if (Qa && Event.current.type == EventType.Repaint)
		{
			LastFooter = lastFooter;
			LastFits = style.CalcHeight(content, position.width) <= position.height;
			DrawCount++;
		}
		mapped = false;
	}
}
