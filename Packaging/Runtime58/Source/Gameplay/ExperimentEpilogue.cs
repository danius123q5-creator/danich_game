using System.Collections.Generic;
using UnityEngine;

public class ExperimentEpilogue : MonoBehaviour
{
	private class Line
	{
		public int kind;

		public string ru;

		public string en;

		public Line(int k, string r, string e)
		{
			kind = k;
			ru = r;
			en = e;
		}
	}

	public static bool Active;

	private readonly List<Line> script = new List<Line>();

	private float t;

	private int shown;

	private float fadeIn = 1.4f;

	private float fadeOut;

	private bool finished;

	private const float TypeDur = 0.9f;

	private const float LineGap = 1.5f;

	private float carrierDropAt = -1f;

	public static void Begin()
	{
		if (!Active && !GameRoot.IsPvp && (!(LanManager.Instance != null) || !LanManager.Instance.Active || LanManager.Instance.IsHost))
		{
			new GameObject("ExperimentEpilogue").AddComponent<ExperimentEpilogue>();
		}
	}

	private void Awake()
	{
		Active = true;
	}

	private void Start()
	{
		int num = ((GameManager.Instance != null) ? GameManager.Instance.WaveNumber : 0);
		string text = ((num > 0) ? num.ToString() : "██");
		script.Add(new Line(0, "// ПЕРЕХВАТ ЗАЩИЩЁННОГО КАНАЛА //", "// ENCRYPTED CHANNEL — INTERCEPT //"));
		script.Add(new Line(3, "ПОЛИГОН «ЖАТВА» · СЕАНС ЗАКРЫТ", "PROVING GROUND ‘HARVEST’ · SESSION CLOSED"));
		script.Add(new Line(1, "Полигон стерилизован. Изделие уничтожено.", "Range sterilized. The article is destroyed."));
		script.Add(new Line(2, "А оператор?", "And the operator?"));
		script.Add(new Line(1, "Дошёл до волны " + text + ". В параметры не заложено.", "Reached wave " + text + ". Outside the parameters."));
		script.Add(new Line(2, "Расходники не живут дольше двенадцатой.", "Expendables don’t last past the twelfth."));
		script.Add(new Line(1, "Он не расходник. Он — ████████.", "He is not expendable. He is ████████."));
		script.Add(new Line(2, "Эвакуация — прикрытие. Борт не должен был сесть.", "The evac was cover. The bird was never meant to land."));
		script.Add(new Line(1, "Он на борту. Он всё видел.", "He’s aboard. He saw all of it."));
		script.Add(new Line(2, "…тогда почему полигон всё ещё в эфире?", "…then why is the range still on the air?"));
	}

	private float LineStart(int i)
	{
		float num = fadeIn;
		for (int j = 0; j < i; j++)
		{
			num += 2.4f;
		}
		return num;
	}

	private float ScriptEnd()
	{
		return LineStart(script.Count);
	}

	private void Update()
	{
		t += Time.deltaTime;
		shown = 0;
		for (int i = 0; i < script.Count; i++)
		{
			if (t >= LineStart(i) + 0.9f)
			{
				shown++;
			}
		}
		if (carrierDropAt < 0f && t >= ScriptEnd())
		{
			carrierDropAt = t;
		}
		if (t > 2.5f && (Input.anyKeyDown || Input.GetMouseButtonDown(0)) && carrierDropAt < 0f)
		{
			carrierDropAt = t;
		}
		if (carrierDropAt >= 0f)
		{
			if (t - carrierDropAt > 3.2f)
			{
				fadeOut = Mathf.Min(1f, fadeOut + Time.deltaTime / 1.6f);
			}
			if (fadeOut >= 1f && !finished)
			{
				finished = true;
				Active = false;
				SimEscape.Begin();
				Object.Destroy(base.gameObject);
			}
		}
	}

	private static float Noise(float a, float b)
	{
		return Mathf.Repeat(Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.547f, 1f);
	}

	private void OnGUI()
	{
		UI.Begin();
		float w = UI.W;
		float h = UI.H;
		GUI.color = Color.black;
		GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
		GUI.color = Color.white;
		DrawStatic(w, h);
		float num = 0.72f;
		Color color = new Color(0.55f, 0.95f, 0.6f);
		Color color2 = new Color(0.62f, 0.85f, 0.62f) * num + new Color(0.2f, 0.25f, 0.2f);
		Color color3 = new Color(0.85f, 0.86f, 0.6f) * num + new Color(0.22f, 0.22f, 0.16f);
		Color color4 = new Color(0.9f, 0.5f, 0.4f);
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 26,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 24,
			alignment = TextAnchor.MiddleLeft,
			wordWrap = true
		};
		GUIStyle style2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 30,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		float num2 = Mathf.Min(1180f, w * 0.8f);
		float x = (w - num2) * 0.5f;
		float num3 = h * 0.26f;
		bool flag = carrierDropAt >= 0f;
		if (!flag)
		{
			for (int i = 0; i < script.Count; i++)
			{
				float num4 = LineStart(i);
				if (t < num4)
				{
					break;
				}
				Line line = script[i];
				string text = Lang.T(line.ru, line.en);
				if (line.kind == 1 || line.kind == 2)
				{
					text = Lang.T((line.kind == 1) ? "КОНТРОЛЬ" : "КУРАТОР", (line.kind == 1) ? "CONTROL" : "CURATOR") + ":  " + text;
				}
				float num5 = Mathf.Clamp01((t - num4) / 0.9f);
				string text2 = text[..Mathf.Clamp(Mathf.RoundToInt((float)text.Length * num5), 0, text.Length)];
				if (num5 < 1f && Mathf.Repeat(t * 3f, 1f) < 0.5f)
				{
					text2 += "▌";
				}
				if (line.kind == 0)
				{
					GUI.color = color;
					GUI.Label(new Rect(x, num3, num2, 40f), text2, style);
					num3 += 52f;
				}
				else if (line.kind == 3)
				{
					GUI.color = new Color(0.7f, 0.75f, 0.7f);
					GUI.Label(new Rect(x, num3, num2, 40f), text2, style);
					num3 += 60f;
				}
				else
				{
					GUI.color = ((line.kind == 1) ? color2 : color3);
					GUIContent content = new GUIContent(text2);
					float num6 = gUIStyle.CalcHeight(content, num2);
					GUI.Label(new Rect(x, num3, num2, num6 + 8f), text2, gUIStyle);
					num3 += num6 + 16f;
				}
			}
		}
		else
		{
			float num7 = t - carrierDropAt;
			if (num7 > 1.4f)
			{
				float a = Mathf.Clamp01((num7 - 1.4f) / 0.6f);
				GUI.color = new Color(color4.r, color4.g, color4.b, a);
				GUI.Label(new Rect(0f, h * 0.42f, w, 46f), Lang.T("ПРОГРАММА «ЖАТВА» · ФАЗА 2", "PROGRAM ‘HARVEST’ · PHASE 2"), style2);
				GUIStyle style3 = new GUIStyle(GUI.skin.label)
				{
					fontSize = 24,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
				GUI.color = new Color(0.8f, 0.85f, 0.8f, a);
				GUI.Label(new Rect(0f, h * 0.42f + 54f, w, 40f), Lang.T("СУБЪЕКТ 0 — ЖИВ", "SUBJECT 0 — ALIVE"), style3);
			}
		}
		GUI.color = Color.white;
		if (!flag && t > 2.5f)
		{
			GUIStyle style4 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 16,
				alignment = TextAnchor.LowerRight
			};
			GUI.color = new Color(0.5f, 0.55f, 0.5f, 0.6f);
			GUI.Label(new Rect(0f, h - 40f, w - 24f, 30f), Lang.T("любая клавиша — пропустить", "any key — skip"), style4);
			GUI.color = Color.white;
		}
		if (fadeOut > 0f)
		{
			GUI.color = new Color(0f, 0f, 0f, fadeOut);
			GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
	}

	private void DrawStatic(float w, float h)
	{
		int num = 70;
		for (int i = 0; i < num; i++)
		{
			float num2 = Noise((float)i * 0.37f, Mathf.Floor(t * 18f));
			float num3 = Noise((float)i * 1.13f + 5f, Mathf.Floor(t * 18f) + 3f);
			float num4 = 0.1f + 0.16f * Noise(i, Mathf.Floor(t * 30f));
			GUI.color = new Color(0.7f, 0.9f, 0.7f, num4 * 0.5f);
			GUI.DrawTexture(new Rect(num2 * w, num3 * h, 2f, 2f), Texture2D.whiteTexture);
		}
		float y = Mathf.Repeat(t * 90f, h);
		GUI.color = new Color(0.6f, 0.9f, 0.6f, 0.05f);
		GUI.DrawTexture(new Rect(0f, y, w, 22f), Texture2D.whiteTexture);
		GUI.color = Color.white;
	}
}
