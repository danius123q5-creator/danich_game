using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public static class EngineerUI
{
	public static readonly Color Ink = new Color(0.075f, 0.085f, 0.09f);

	public static readonly Color Cream = new Color(0.91f, 0.88f, 0.79f);

	public static readonly Color Amber = new Color(1f, 0.68f, 0.22f);

	private static Texture2D steel;

	private static Texture2D lit;

	private static Texture2D pressed;

	private static Texture2D panel;

	private static Texture2D track;

	private static Texture2D thumb;

	private static GUISkin themed;

	private static readonly Dictionary<int, GUIStyle> labels = new Dictionary<int, GUIStyle>();

	private static readonly List<int> controls = new List<int>();

	private static readonly List<int> previous = new List<int>();

	private static readonly Dictionary<int, string> nativeNames = new Dictionary<int, string>();

	private static int frame = -1;

	private static bool keyArmed;

	private static Texture2D diagonal;

	private static string backdropSection = "";

	private static float backdropEntered;

	private static readonly Dictionary<int, float> hoverLevels = new Dictionary<int, float>();

	public static int MouseActivations;

	public static int KeyboardActivations;

	public static string LastActivated = "";

	private static Texture2D Surface(int w, int h, int state, bool plate = false)
	{
		Texture2D texture2D = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
		texture2D.name = "Engineer UI original steel " + state;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		Color[] array = new Color[w * h];
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				float num = Mathf.Min(j, w - 1 - j, i, h - 1 - i);
				uint num2 = (uint)(j * 374761393 + i * 668265263 + 9187);
				num2 = (num2 ^ (num2 >> 13)) * 1274126177;
				float num3 = ((float)(num2 & 0xFF) / 255f - 0.5f) * 0.035f + Mathf.Sin((float)i * 1.7f) * 0.007f;
				Color a = new Color(0.16f + num3, 0.18f + num3, 0.185f + num3);
				if (plate)
				{
					a = new Color(0.09f + num3, 0.108f + num3, 0.115f + num3);
				}
				else
				{
					a = ((num < 2f) ? new Color(0.025f, 0.03f, 0.035f) : ((num < 5f) ? Color.Lerp(new Color(0.26f, 0.19f, 0.09f), new Color(0.65f, 0.48f, 0.23f), (float)i / (float)h) : ((num < 8f) ? ((i > h / 2) ? new Color(0.29f, 0.3f, 0.28f) : new Color(0.055f, 0.065f, 0.07f)) : ((!(num < 13f)) ? Color.Lerp(a, new Color(0.105f, 0.12f, 0.13f), (float)i / (float)h) : new Color(0.11f, 0.125f, 0.13f)))));
					if (num > 15f && num2 % 443 < 2)
					{
						a += new Color(0.05f, 0.05f, 0.045f, 0f);
					}
					if ((i == 15 || i == h - 16) && j > 14 && j < w - 15)
					{
						a = new Color(0.055f, 0.06f, 0.065f);
					}
					if (state == 1 && num > 5f && num < 9f)
					{
						a = Amber * 0.62f;
					}
					if (state == 2)
					{
						a *= 0.68f;
						if (num > 4f && num < 7f)
						{
							a = Amber * 0.45f;
						}
					}
					int[] array2 = new int[2]
					{
						11,
						w - 12
					};
					foreach (int num4 in array2)
					{
						int[] array3 = new int[2]
						{
							11,
							h - 12
						};
						foreach (int num5 in array3)
						{
							float num6 = (j - num4) * (j - num4) + (i - num5) * (i - num5);
							if (num6 < 10f)
							{
								a = new Color(0.38f, 0.36f, 0.29f);
							}
							if (num6 < 6f && Mathf.Abs(i - num5) < 1)
							{
								a = new Color(0.05f, 0.055f, 0.05f);
							}
						}
					}
				}
				a.a = 1f;
				array[i * w + j] = a;
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	public static void Apply()
	{
		if (themed == null)
		{
			steel = Surface(256, 80, 0);
			lit = Surface(256, 80, 1);
			pressed = Surface(256, 80, 2);
			panel = Surface(128, 128, 0, plate: true);
			track = Surface(32, 12, 0, plate: true);
			thumb = Surface(28, 28, 1);
			GUISkin obj = Object.Instantiate(GUI.skin);
			FieldScene.Cloned(obj);
			themed = obj;
			themed.name = "Zombie Engineer workshop interface";
			themed.button.normal.background = steel;
			themed.button.hover.background = lit;
			themed.button.focused.background = lit;
			themed.button.active.background = pressed;
			GUIStyleState onNormal = themed.button.onNormal;
			GUIStyleState onHover = themed.button.onHover;
			Texture2D texture2D = (themed.button.onFocused.background = lit);
			Texture2D background = (onHover.background = texture2D);
			onNormal.background = background;
			themed.button.onActive.background = pressed;
			themed.button.border = new RectOffset(18, 18, 8, 8);
			themed.button.padding = new RectOffset(14, 14, 3, 3);
			themed.button.fontSize = 17;
			GUIStyleState normal = themed.button.normal;
			GUIStyleState hover = themed.button.hover;
			GUIStyleState focused = themed.button.focused;
			Color color = (themed.button.active.textColor = Cream);
			Color color2 = (focused.textColor = color);
			Color textColor = (hover.textColor = color2);
			normal.textColor = textColor;
			themed.label.normal.textColor = Cream;
			themed.label.fontSize = 17;
			themed.box.normal.background = panel;
			themed.box.normal.textColor = Cream;
			themed.box.border = new RectOffset(8, 8, 8, 8);
			themed.textField.normal.background = panel;
			themed.textField.focused.background = panel;
			themed.textField.normal.textColor = Cream;
			themed.textField.focused.textColor = Color.white;
			themed.textField.padding = new RectOffset(10, 10, 5, 5);
			themed.textField.focused.background = lit;
			themed.textField.border = new RectOffset(12, 12, 6, 6);
			themed.textField.padding = new RectOffset(12, 12, 3, 3);
			themed.textField.fontSize = 18;
			themed.settings.cursorColor = Cream;
			themed.settings.selectionColor = new Color(1f, 0.65f, 0.2f, 0.4f);
			Color[] array = new Color[384];
			for (int i = 0; i < 12; i++)
			{
				for (int j = 0; j < 32; j++)
				{
					array[i * 32 + j] = ((i < 2 || i > 9) ? new Color(0.53f, 0.4f, 0.23f) : new Color(0.28f, 0.31f, 0.31f));
				}
			}
			track = new Texture2D(32, 12, TextureFormat.RGBA32, mipChain: false);
			track.SetPixels(array);
			track.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			track.wrapMode = TextureWrapMode.Clamp;
			themed.horizontalSlider.normal.background = track;
			themed.horizontalSlider.fixedHeight = 10f;
			themed.horizontalSliderThumb.normal.background = thumb;
			themed.horizontalSliderThumb.hover.background = thumb;
			themed.horizontalSliderThumb.active.background = pressed;
			themed.horizontalSliderThumb.fixedHeight = 24f;
			themed.horizontalSliderThumb.fixedWidth = 24f;
			themed.toggle.normal.textColor = Cream;
			themed.toggle.onNormal.textColor = Amber;
			themed.toggle.hover.textColor = Color.white;
			themed.verticalScrollbar.normal.background = panel;
			themed.verticalScrollbarThumb.normal.background = lit;
		}
		if (GUI.skin == null || GUI.skin.button.normal.background != steel)
		{
			GUI.skin = themed;
		}
		if (frame != Time.frameCount)
		{
			frame = Time.frameCount;
			previous.Clear();
			previous.AddRange(controls);
			controls.Clear();
		}
		Event current = Event.current;
		if (current.type != EventType.KeyDown || current.keyCode != KeyCode.Tab || previous.Count <= 0)
		{
			return;
		}
		int num = previous.IndexOf(GUIUtility.keyboardControl);
		string nameOfFocusedControl = GUI.GetNameOfFocusedControl();
		if (!string.IsNullOrEmpty(nameOfFocusedControl))
		{
			for (int k = 0; k < previous.Count; k++)
			{
				if (nativeNames.TryGetValue(previous[k], out var value) && value == nameOfFocusedControl)
				{
					num = k;
					break;
				}
			}
		}
		num = (num + ((!current.shift) ? 1 : (-1)) + previous.Count) % previous.Count;
		int num2 = previous[num];
		if (nativeNames.TryGetValue(num2, out var value2))
		{
			GUI.FocusControl(value2);
		}
		else
		{
			GUIUtility.keyboardControl = num2;
		}
		current.Use();
	}

	private static GUIStyle TextStyle(GUIStyle source)
	{
		source = source ?? GUI.skin.button;
		int num = Mathf.Max(Mathf.CeilToInt(11f / Mathf.Max(0.2f, GUI.matrix.m00)), source.fontSize);
		int key = (int)(num * 1024 + (int)source.alignment * 8 + source.fontStyle + (source.wordWrap ? 256 : 0));
		if (!labels.TryGetValue(key, out var value))
		{
			value = new GUIStyle(GUI.skin.label)
			{
				fontSize = num,
				fontStyle = source.fontStyle,
				alignment = source.alignment,
				wordWrap = source.wordWrap,
				padding = new RectOffset(12, 12, 3, 3),
				clipping = TextClipping.Clip
			};
			value.normal.textColor = Cream;
			labels[key] = value;
		}
		return value;
	}

	public static bool Button(Rect rect, string text, GUIStyle style = null)
	{
		return Button(rect, new GUIContent(text), style);
	}

	public static bool Button(Rect rect, GUIContent text, GUIStyle style = null)
	{
		Apply();
		int controlID = GUIUtility.GetControlID(FocusType.Keyboard, rect);
		Event current = Event.current;
		EngineerUIReview.InjectGesture(text.text, rect, controlID, current);
		bool flag = rect.Contains(current.mousePosition);
		bool enabled = GUI.enabled;
		bool flag2 = false;
		if (enabled && current.type == EventType.Repaint && !controls.Contains(controlID))
		{
			controls.Add(controlID);
		}
		if (EngineerUIReview.SyntheticActive && EngineerUIReview.GestureTarget == text.text && (current.type == EventType.MouseDown || current.type == EventType.MouseUp))
		{
			Debug.Log("UI EVENT " + text.text + " id=" + controlID + " type=" + current.GetTypeForControl(controlID).ToString() + " inside=" + flag + " mouse=" + current.mousePosition.ToString() + " rect=" + rect.ToString() + " hot=" + GUIUtility.hotControl);
		}
		switch (current.GetTypeForControl(controlID))
		{
		case EventType.MouseDown:
			if (enabled && flag && current.button == 0)
			{
				EngineerMenuTransitions.Prepare();
				GUIUtility.hotControl = controlID;
				GUIUtility.keyboardControl = controlID;
				current.Use();
			}
			break;
		case EventType.MouseUp:
			if (GUIUtility.hotControl == controlID && current.button == 0)
			{
				GUIUtility.hotControl = 0;
				flag2 = enabled && flag;
				if (flag2)
				{
					MouseActivations++;
				}
				current.Use();
			}
			break;
		case EventType.KeyDown:
			if (enabled && GUIUtility.keyboardControl == controlID && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter || current.keyCode == KeyCode.Space))
			{
				EngineerMenuTransitions.Prepare();
				keyArmed = true;
				GUIUtility.hotControl = controlID;
				current.Use();
			}
			break;
		case EventType.KeyUp:
			if (keyArmed && GUIUtility.hotControl == controlID && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter || current.keyCode == KeyCode.Space))
			{
				keyArmed = false;
				GUIUtility.hotControl = 0;
				flag2 = enabled;
				if (flag2)
				{
					KeyboardActivations++;
				}
				current.Use();
			}
			break;
		}
		if (current.type == EventType.Repaint)
		{
			bool flag3 = GUIUtility.keyboardControl == controlID;
			bool flag4 = GUIUtility.hotControl == controlID;
			bool flag5 = GUI.color.g > GUI.color.r * 1.3f && GUI.color.g > GUI.color.b * 1.3f;
			bool flag6 = enabled && (flag || flag3 || flag5 || GUI.backgroundColor != Color.white);
			Color color = GUI.color;
			Color backgroundColor = GUI.backgroundColor;
			float current2 = (hoverLevels.TryGetValue(controlID, out var value) ? value : 0f);
			current2 = Mathf.MoveTowards(current2, flag6 ? 1 : 0, Time.unscaledDeltaTime * 8f);
			hoverLevels[controlID] = current2;
			GUI.color = (enabled ? new Color(1f, 1f, 1f, color.a) : new Color(0.8f, 0.8f, 0.8f, color.a));
			GUI.backgroundColor = Color.white;
			GUI.skin.button.Draw(rect, GUIContent.none, flag6, flag4, on: false, flag3);
			GUIStyle gUIStyle = TextStyle(style);
			Rect position = new Rect(rect.x + (float)(flag4 ? 1 : 0), rect.y + (float)(flag4 ? 3 : 0), rect.width, rect.height - (float)(flag4 ? 3 : 0));
			gUIStyle.normal.textColor = ((!enabled) ? new Color(0.57f, 0.6f, 0.59f) : (flag6 ? new Color(1f, 0.9f, 0.67f) : Cream));
			gUIStyle.Draw(position, text, isHover: false, isActive: false, on: false, hasKeyboardFocus: false);
			if (rect.width > 100f)
			{
				GUI.color = Color.Lerp(new Color(0.32f, 0.29f, 0.2f), Amber, current2);
				GUI.color = new Color(GUI.color.r, GUI.color.g, GUI.color.b, color.a);
				GUI.DrawTexture(new Rect(rect.x + 8f, rect.center.y - 2f, 3f, 4f), Texture2D.whiteTexture);
			}
			GUI.color = color;
			GUI.backgroundColor = backgroundColor;
		}
		if (flag2)
		{
			EngineerMenuTransitions.Begin();
			GUI.changed = true;
			LastActivated = text.text;
			string text2 = OnlineProtocol.Argument("-ui-live");
			if (text2 != null)
			{
				Directory.CreateDirectory(text2);
				File.AppendAllText(Path.Combine(text2, "actions.txt"), Time.unscaledTime.ToString("0.000", CultureInfo.InvariantCulture) + " / " + text.text + " / mouse=" + MouseActivations + " keyboard=" + KeyboardActivations + "\n");
			}
		}
		return flag2;
	}

	public static bool LayoutButton(string text, params GUILayoutOption[] options)
	{
		return LayoutButton(text, GUI.skin.button, options);
	}

	public static bool LayoutButton(Texture image, params GUILayoutOption[] options)
	{
		GUIContent content = new GUIContent(image);
		return GUI.Button(GUILayoutUtility.GetRect(content, GUI.skin.button, options), content, GUI.skin.button);
	}

	public static bool LayoutButton(string text, GUIStyle style, params GUILayoutOption[] options)
	{
		GUIContent gUIContent = new GUIContent(text);
		return Button(GUILayoutUtility.GetRect(gUIContent, style, options), gUIContent, style);
	}

	private static void NativeFocus(Rect rect)
	{
		Apply();
		int controlID = GUIUtility.GetControlID(FocusType.Passive, rect);
		string text = "EngineerNative" + controlID;
		nativeNames[controlID] = text;
		GUI.SetNextControlName(text);
		if (GUI.enabled && Event.current.type == EventType.Repaint && !controls.Contains(controlID))
		{
			controls.Add(controlID);
		}
	}

	public static float HorizontalSlider(Rect rect, float value, float left, float right)
	{
		NativeFocus(rect);
		return GUI.HorizontalSlider(rect, value, left, right);
	}

	public static bool Toggle(Rect rect, bool value, string text, GUIStyle style = null)
	{
		NativeFocus(rect);
		return GUI.Toggle(rect, value, text, style ?? GUI.skin.toggle);
	}

	public static string TextField(Rect rect, string value, int maxLength = -1, GUIStyle style = null)
	{
		NativeFocus(rect);
		return GUI.TextField(rect, value, maxLength, style ?? GUI.skin.textField);
	}

	public static string TextField(Rect rect, string value, GUIStyle style)
	{
		return TextField(rect, value, -1, style);
	}

	public static string LayoutTextField(string value, params GUILayoutOption[] options)
	{
		return TextField(GUILayoutUtility.GetRect(new GUIContent(value), GUI.skin.textField, options), value);
	}

	public static bool LayoutToggle(bool value, string text, params GUILayoutOption[] options)
	{
		return Toggle(GUILayoutUtility.GetRect(new GUIContent(text), GUI.skin.toggle, options), value, text);
	}

	public static void Panel(Rect r, float opacity = 1f)
	{
		Apply();
		Color color = GUI.color;
		GUI.color = new Color(1f, 1f, 1f, opacity);
		GUI.DrawTexture(r, panel);
		GUI.color = new Color(0.56f, 0.41f, 0.21f, opacity);
		GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), Texture2D.whiteTexture);
		GUI.color = color;
	}

	public static string FitLabel(string value, float width, int fontSize)
	{
		GUIStyle gUIStyle = TextStyle(new GUIStyle(GUI.skin.button)
		{
			fontSize = fontSize
		});
		while (value.Length > 2 && gUIStyle.CalcSize(new GUIContent(value)).x > width - 26f)
		{
			value = value.Substring(0, value.Length - 2) + "…";
		}
		return value;
	}

	public static void ModalBackdrop(string section, bool retainScene = false)
	{
		Backdrop(section, retainScene || GameRoot.IsPlaying);
		Panel(new Rect(UI.W * 0.44f, UI.H * 0.05f, UI.W * 0.54f, UI.H * 0.9f), 0.9f);
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 14,
			fontStyle = FontStyle.Bold
		};
		gUIStyle.normal.textColor = Amber;
		GUI.Label(new Rect(UI.W * 0.46f, UI.H * 0.055f, UI.W * 0.5f, 25f), "ZOMBIE ENGINEER / " + section, gUIStyle);
	}

	public static Texture2D Diagonal(float bottom, float top, Color fill, bool fillLeft = false, float border = 0.012f)
	{
		Texture2D texture2D = new Texture2D(2048, 1024, TextureFormat.RGBA32, mipChain: false)
		{
			name = "Analytically antialiased engineer diagonal",
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp
		};
		Color[] array = new Color[2097152];
		Color b = new Color(0.025f, 0.03f, 0.035f);
		Color b2 = new Color(0.58f, 0.43f, 0.23f);
		for (int i = 0; i < 1024; i++)
		{
			for (int j = 0; j < 2048; j++)
			{
				float num = (float)j - Mathf.Lerp(bottom, top, (float)i / 1023f) * 2048f;
				if (fillLeft)
				{
					num = 0f - num;
				}
				Color a = Color.Lerp(Color.clear, b, Mathf.SmoothStep(0f, 1f, num + 0.75f));
				float num2 = num - border * 2048f;
				if (!fillLeft)
				{
					a = Color.Lerp(a, b2, Mathf.SmoothStep(0f, 1f, num2 + 0.75f));
				}
				a = Color.Lerp(a, fill, Mathf.SmoothStep(0f, 1f, num2 - (float)((!fillLeft) ? 2 : 0) + 0.75f));
				array[i * 2048 + j] = a;
			}
		}
		texture2D.SetPixels(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	public static void Backdrop(string section, bool retainScene = false)
	{
		Apply();
		Color color = GUI.color;
		if (backdropSection != section)
		{
			backdropSection = section;
			backdropEntered = Time.unscaledTime;
		}
		if (!retainScene)
		{
			EngineerMenuArt.Current?.Draw(new Rect(0f, 0f, UI.W, UI.H));
		}
		GUI.color = new Color(0.025f, 0.034f, 0.04f, retainScene ? 0.35f : 0.76f);
		GUI.DrawTexture(new Rect(0f, 0f, UI.W, UI.H), Texture2D.whiteTexture);
		if (diagonal == null)
		{
			diagonal = Diagonal(0.4f, 0.25f, new Color(0.075f, 0.09f, 0.1f, 0.85f));
		}
		float num = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - backdropEntered) / 0.28f);
		GUI.color = new Color(1f, 1f, 1f, num);
		GUI.DrawTexture(new Rect((1f - num) * UI.W * 0.1f, 0f, UI.W, UI.H), diagonal);
		GUI.color = color;
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 12,
			alignment = TextAnchor.MiddleLeft
		};
		gUIStyle.normal.textColor = new Color(0.62f, 0.63f, 0.57f);
		GUI.Label(new Rect(24f, UI.H - 28f, UI.W - 48f, 20f), "ZOMBIE ENGINEER   /   " + section + "   /   TAB · ENTER · ESC", gUIStyle);
	}
}
