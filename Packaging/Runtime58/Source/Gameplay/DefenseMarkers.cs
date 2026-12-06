using System.Collections.Generic;
using UnityEngine;

public class DefenseMarkers : MonoBehaviour
{
	private const int SamType = 36;

	private GUIStyle st;

	private static Texture2D dot;

	private readonly List<Buildable> marks = new List<Buildable>();

	private readonly List<PowerConsumer> markPc = new List<PowerConsumer>();

	private float nextList;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("DefenseMarkers");
		obj.AddComponent<DefenseMarkers>();
		Object.DontDestroyOnLoad(obj);
	}

	private static bool IsTurret(int t)
	{
		if (t != 0 && t != 40 && t != 41 && t != 44 && t != 19 && t != 34 && t != 10)
		{
			return t == 21;
		}
		return true;
	}

	private void Update()
	{
		if (Time.time < nextList)
		{
			return;
		}
		nextList = Time.time + 0.5f;
		marks.Clear();
		markPc.Clear();
		if (GameBootstrap.World == null || DayNight.Night01 <= 0.3f)
		{
			return;
		}
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.Building && item.Team == 0 && (item.Type == 36 || IsTurret(item.Type)))
			{
				marks.Add(item);
				markPc.Add(item.GetComponent<PowerConsumer>());
			}
		}
	}

	private void OnGUI()
	{
		if (Event.current.type != EventType.Repaint || GameBootstrap.World == null || PlayerController.Me == null)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		float num = Mathf.Clamp01((DayNight.Night01 - 0.3f) / 0.4f);
		if (num <= 0.01f)
		{
			return;
		}
		if (st == null)
		{
			st = new GUIStyle(GUI.skin.label)
			{
				fontSize = 11,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.UpperCenter
			};
			dot = new Texture2D(1, 1);
			dot.SetPixel(0, 0, Color.white);
			dot.Apply();
		}
		Vector3 position = main.transform.position;
		Color color = GUI.color;
		Matrix4x4 matrix = GUI.matrix;
		GUI.matrix = Matrix4x4.identity;
		for (int i = 0; i < marks.Count; i++)
		{
			Buildable buildable = marks[i];
			if (buildable == null)
			{
				continue;
			}
			bool flag = buildable.Type == 36;
			Vector3 vector = buildable.transform.position + Vector3.up * (flag ? 3.2f : 2.6f);
			float num2 = Vector3.Distance(position, vector);
			if (num2 < 6f || num2 > 160f)
			{
				continue;
			}
			Vector3 vector2 = main.WorldToScreenPoint(vector);
			if (vector2.z <= 0f)
			{
				continue;
			}
			float x = vector2.x;
			float num3 = (float)Screen.height - vector2.y;
			Color color2 = (flag ? new Color(0.35f, 0.75f, 1f) : new Color(0.35f, 1f, 0.45f));
			if (buildable.Health < buildable.MaxHealth * 0.5f)
			{
				color2 = new Color(1f, 0.85f, 0.25f);
			}
			PowerConsumer powerConsumer = markPc[i];
			bool flag2 = powerConsumer != null && powerConsumer.Draw > 0 && PowerGrid.Active && !powerConsumer.Powered;
			if (flag2 || (buildable.UsesReserve && buildable.Reserve <= 0))
			{
				color2 = new Color(1f, 0.3f, 0.25f);
			}
			float num4 = (color2.a = Mathf.Clamp01(1.2f - num2 / 160f) * num);
			float num5 = Mathf.Lerp(12f, 7f, num2 / 160f);
			GUIUtility.RotateAroundPivot(45f, new Vector2(x, num3));
			GUI.color = new Color(0f, 0f, 0f, num4 * 0.6f);
			GUI.DrawTexture(new Rect(x - num5 * 0.5f - 1.5f, num3 - num5 * 0.5f - 1.5f, num5 + 3f, num5 + 3f), dot);
			GUI.color = color2;
			GUI.DrawTexture(new Rect(x - num5 * 0.5f, num3 - num5 * 0.5f, num5, num5), dot);
			GUI.matrix = Matrix4x4.identity;
			if (num2 < 30f)
			{
				st.normal.textColor = color2;
				string text = (flag ? Lang.T("РЗК", "SAM") : Lang.T("ТУРЕЛЬ", "TURRET"));
				if (flag2)
				{
					text += Lang.T(" · нет тока", " · no power");
				}
				GUI.Label(new Rect(x - 70f, num3 + num5 * 0.6f, 140f, 18f), text + "  " + Mathf.RoundToInt(num2) + Lang.T("м", "m"), st);
			}
		}
		GUI.color = color;
		GUI.matrix = matrix;
	}
}
