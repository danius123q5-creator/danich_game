using System;
using System.Collections.Generic;
using UnityEngine;

internal static class AchievementArt
{
	private static readonly Color gold = new Color(1f, 0.72f, 0.31f);

	private static readonly Color copper = new Color(0.98f, 0.52f, 0.31f);

	private static readonly Color teal = new Color(0.48f, 0.84f, 0.72f);

	private static readonly Dictionary<(int, bool, TextAnchor), GUIStyle> styles = new Dictionary<(int, bool, TextAnchor), GUIStyle>();

	private static readonly GUIContent content = new GUIContent();

	internal static Color Accent(string id)
	{
		if (!id.StartsWith("train-", StringComparison.Ordinal))
		{
			if (!id.StartsWith("travel-", StringComparison.Ordinal))
			{
				return gold;
			}
			return teal;
		}
		return copper;
	}

	private static GUIStyle Style(int size, bool bold, TextAnchor align)
	{
		(int, bool, TextAnchor) key = (size, bold, align);
		if (!styles.TryGetValue(key, out var value))
		{
			value = new GUIStyle(GUI.skin.label)
			{
				fontSize = size,
				fontStyle = (bold ? FontStyle.Bold : FontStyle.Normal),
				alignment = align,
				padding = new RectOffset(0, 0, 0, 0),
				wordWrap = true,
				clipping = TextClipping.Clip
			};
			styles.Add(key, value);
		}
		value.font = GUI.skin.font;
		return value;
	}

	internal static float TextHeight(string value, int size, bool bold, float width)
	{
		content.text = value;
		return Style(size, bold, TextAnchor.UpperLeft).CalcHeight(content, width);
	}

	internal static void Label(Rect r, string label, int size, Color color, bool bold = false, TextAnchor align = TextAnchor.UpperLeft)
	{
		if (Event.current.type == EventType.Repaint)
		{
			GUIStyle gUIStyle = Style(size, bold, align);
			gUIStyle.normal.textColor = color;
			GUI.Label(r, label, gUIStyle);
		}
	}

	internal static void Progress(Rect r, float value, Color color)
	{
		Fill(r, new Color(0.06f, 0.09f, 0.1f));
		float num = r.width * Mathf.Clamp01(value);
		if (num > 0f)
		{
			Fill(new Rect(r.x, r.y, num, r.height), color);
		}
	}

	internal static void Tile(Rect r, string id, bool unlocked, Color? alertAccent = null)
	{
		Fill(r, unlocked ? new Color(0.11f, 0.16f, 0.16f) : new Color(0.12f, 0.145f, 0.155f));
		Color color = alertAccent ?? (unlocked ? Accent(id) : new Color(0.29f, 0.38f, 0.39f));
		Fill(new Rect(r.x, r.y, 3f, r.height), color);
		Fill(new Rect(r.x + 3f, r.y, r.width - 3f, 1f), Color.Lerp(color, new Color(0.13f, 0.16f, 0.17f), 0.72f));
		Fill(new Rect(r.x + 3f, r.yMax - 1f, r.width - 3f, 1f), new Color(0.06f, 0.085f, 0.09f));
	}

	internal static void AlertBadge(Rect r, Color tint, bool attention)
	{
		Fill(r, Color.Lerp(tint, new Color(0.1f, 0.13f, 0.14f), 0.58f));
		Part(r, 0.04f, 0.04f, 0.92f, 0.92f, new Color(0.085f, 0.12f, 0.13f));
		Part(r, 0.11f, 0.11f, 0.78f, 0.78f, Color.Lerp(tint, new Color(0.08f, 0.12f, 0.13f), 0.8f));
		Part(r, 0.43f, 0.25f, 0.14f, 0.12f, tint);
		Part(r, 0.43f, attention ? 0.3f : 0.46f, 0.14f, attention ? 0.26f : 0.29f, tint);
		if (attention)
		{
			Part(r, 0.43f, 0.65f, 0.14f, 0.12f, tint);
		}
	}

	internal static void Badge(Rect r, string id, bool unlocked)
	{
		if (Event.current.type != EventType.Repaint)
		{
			return;
		}
		Color color = (unlocked ? Accent(id) : new Color(0.55f, 0.65f, 0.66f));
		Fill(r, Color.Lerp(color, new Color(0.1f, 0.13f, 0.14f), 0.58f));
		Part(r, 0.04f, 0.04f, 0.92f, 0.92f, new Color(0.085f, 0.12f, 0.13f));
		Part(r, 0.11f, 0.11f, 0.78f, 0.78f, Color.Lerp(color, new Color(0.08f, 0.12f, 0.13f), 0.8f));
		if (id.StartsWith("train-", StringComparison.Ordinal))
		{
			Part(r, 0.26f, 0.33f, 0.48f, 0.26f, color);
			Part(r, 0.28f, 0.24f, 0.2f, 0.14f, color);
			Part(r, 0.28f, 0.37f, 0.17f, 0.09f, new Color(0.12f, 0.16f, 0.16f));
			Part(r, 0.28f, 0.65f, 0.14f, 0.11f, color);
			Part(r, 0.57f, 0.65f, 0.14f, 0.11f, color);
		}
		else if (id.StartsWith("travel-", StringComparison.Ordinal))
		{
			for (int i = 0; i < 7; i++)
			{
				float num = (float)((i < 4) ? (i + 1) : (7 - i)) * 0.095f;
				Part(r, 0.23f + (float)i * 0.076f, 0.68f - num, 0.069f, num, color);
			}
			Part(r, 0.24f, 0.73f, 0.52f, 0.05f, color);
		}
		else
		{
			Part(r, 0.25f, 0.26f, 0.5f, 0.13f, color);
			Part(r, 0.3f, 0.39f, 0.4f, 0.13f, color);
			Part(r, 0.35f, 0.52f, 0.3f, 0.1f, color);
			Part(r, 0.41f, 0.62f, 0.18f, 0.12f, color);
		}
		Part(r, 0.09f, 0.09f, 0.05f, 0.05f, color);
		Part(r, 0.86f, 0.86f, 0.05f, 0.05f, color);
	}

	private static void Part(Rect r, float x, float y, float width, float height, Color color)
	{
		Fill(new Rect(r.x + x * r.width, r.y + y * r.height, width * r.width, height * r.height), color);
	}

	internal static void Fill(Rect r, Color color)
	{
		if (Event.current.type == EventType.Repaint && !(r.width <= 0f) && !(r.height <= 0f))
		{
			Color color2 = GUI.color;
			GUI.color = new Color(color.r, color.g, color.b, color.a * color2.a);
			GUI.DrawTexture(r, Texture2D.whiteTexture);
			GUI.color = color2;
		}
	}
}
