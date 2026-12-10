using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class GridHud : MonoBehaviour
{
	public const float PanelW = 780f;

	public const float PanelH = 250f;

	public const float BottomGap = 44f;

	private static bool _visible;

	private static float _fps = 60f;

	private float next;

	private bool show;

	private int now;

	private int idle;

	private int combat;

	internal int PeakConsumerWatts { get; private set; }

	private int max;

	private bool over;

	private bool combatShort;

	private int genCount;

	private int hubCount;

	private string eatText = "";

	private string oilText = "";

	private string alertText = "";

	private Color alertColor;

	private GUIStyle big;

	private GUIStyle small;

	private GUIStyle head;

	private readonly Dictionary<int, int> cnt = new Dictionary<int, int>();

	private readonly Dictionary<int, int> watts = new Dictionary<int, int>();

	private readonly Dictionary<int, int> lost = new Dictionary<int, int>();

	private readonly List<Buildable> lostList = new List<Buildable>();

	private readonly StringBuilder sb = new StringBuilder();

	private readonly List<float> oilHubs = new List<float>();

	private readonly List<float> oreHubs = new List<float>();

	private GUIStyle markSt;

	public static bool Visible
	{
		get
		{
			if (_visible)
			{
				return !PlayerController.BuildMenuOpen;
			}
			return false;
		}
	}

	public static int Corner { get; private set; } = -1;

	private static string CornerName => Corner switch
	{
		1 => Lang.T("левый низ", "bottom left"), 
		2 => Lang.T("левый верх", "top left"), 
		3 => Lang.T("правый верх", "top right"), 
		_ => Lang.T("правый низ", "bottom right"), 
	};

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("GridHud");
		obj.AddComponent<GridHud>();
		Object.DontDestroyOnLoad(obj);
	}

	private void Update()
	{
		long t = HitchProbe.T();
		UpdateBody();
		HitchProbe.Add("табло", t);
	}

	private void UpdateBody()
	{
		LoadCorner();
		if (show && Input.GetKeyDown(KeyCode.Home))
		{
			NextCorner();
		}
		if (GameBootstrap.World != null && PlayerController.Me != null && Input.GetKeyDown(KeyCode.End))
		{
			PlayerController.NextDragMode();
		}
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.5f;
		try
		{
			Collect();
		}
		catch
		{
			show = false;
		}
	}

	private void Collect()
	{
		show = false;
		_visible = false;
		if (GameBootstrap.World == null || PlayerController.Me == null)
		{
			return;
		}
		bool active = PowerGrid.Active;
		PeakConsumerWatts = 0;
		genCount = 0;
		hubCount = 0;
		foreach (Buildable item in Buildable.All)
		{
			if (!(item == null) && !item.Building)
			{
				if (item.Type == 47)
				{
					genCount++;
				}
				else if (item.Type == 49)
				{
					hubCount++;
				}
				if (item.Team == GameRoot.PvpTeam && item.TryGetComponent(out PowerConsumer consumer))
				{
					PeakConsumerWatts += consumer.ActiveDraw;
				}
			}
		}
		if (!active && PeakConsumerWatts == 0 && OilStorage.All.Count == 0 && MetalStorage.All.Count == 0 && (!GameRoot.IsPlaying || GameRoot.Sandbox || GameRoot.ModTest || GameRoot.IsTutorial || GameRoot.IsZvZ || GameRoot.IsPvp || !(DeathTrain.Active == null) || !(TravelerMode.Active == null)))
		{
			return;
		}
		show = true;
		_visible = true;
		PowerGrid.Totals(out now, out idle, out combat, out max, out over, out combatShort);
		cnt.Clear();
		watts.Clear();
		lost.Clear();
		lostList.Clear();
		if (active)
		{
			foreach (Buildable item2 in Buildable.All)
			{
				if (item2 == null || item2.Building || item2.IsPuppet)
				{
					continue;
				}
				PowerConsumer component = item2.GetComponent<PowerConsumer>();
				if (!(component == null) && component.ActiveDraw > 0)
				{
					if (PowerGrid.FeederAt(item2.transform.position) == null)
					{
						lost.TryGetValue(item2.Type, out var value);
						lost[item2.Type] = value + 1;
						lostList.Add(item2);
					}
					else
					{
						cnt.TryGetValue(item2.Type, out var value2);
						cnt[item2.Type] = value2 + 1;
						watts.TryGetValue(item2.Type, out var value3);
						watts[item2.Type] = value3 + (component.Powered ? component.Draw : 0);
					}
				}
			}
		}
		sb.Clear();
		sb.Append(Lang.T("ПОТРЕБЛЯЕТ СЕЙЧАС:", "DRAWING NOW:"));
		if (cnt.Count == 0)
		{
			sb.Append(Lang.T("\n  ничего не подключено", "\n  nothing connected"));
		}
		int num = 0;
		foreach (KeyValuePair<int, int> item3 in Sorted(watts))
		{
			if (num++ >= 6)
			{
				sb.Append("\n  …");
				break;
			}
			sb.Append("\n  ").Append(PlayerController.BuildName(item3.Key)).Append(" ×")
				.Append(cnt[item3.Key])
				.Append(" — ")
				.Append(item3.Value)
				.Append(Lang.T(" Вт", " W"));
		}
		eatText = sb.ToString();
		sb.Clear();
		float num2 = 0f;
		float num3 = 0f;
		foreach (OilStorage item4 in OilStorage.All)
		{
			if (item4 != null)
			{
				num2 += item4.Stock;
				num3 += 8000f;
			}
		}
		if (OilStorage.All.Count == 0)
		{
			sb.Append(Lang.T("НЕФТЬ: баков нет", "OIL: no tanks"));
		}
		else
		{
			sb.Append(Lang.T("НЕФТЬ: ", "OIL: ")).Append((num3 > 0f) ? Mathf.RoundToInt(100f * num2 / num3) : 0).Append("% ")
				.Append(Lang.T($"({OilStorage.All.Count} бак.)", $"({OilStorage.All.Count} tanks)"));
			int num4 = 0;
			sb.Append('\n');
			foreach (OilStorage item5 in OilStorage.All)
			{
				if (!(item5 == null))
				{
					if (num4 > 0)
					{
						sb.Append((num4 % 4 == 0) ? "\n" : "  ");
					}
					sb.Append('#').Append(num4 + 1).Append(' ')
						.Append(Mathf.RoundToInt(100f * item5.Stock / 8000f))
						.Append('%');
					num4++;
				}
			}
		}
		oilHubs.Clear();
		oreHubs.Clear();
		foreach (Buildable item6 in Buildable.All)
		{
			if (!(item6 == null) && !item6.Building && !item6.IsPuppet)
			{
				if (item6 is OilHub oilHub)
				{
					oilHubs.Add(oilHub.TankFrac);
				}
				else if (item6 is OreHub oreHub)
				{
					oreHubs.Add(oreHub.TankFrac);
				}
			}
		}
		if (MetalStorage.All.Count > 0)
		{
			List<float> list = new List<float>();
			foreach (MetalStorage item7 in MetalStorage.All)
			{
				if (item7 != null)
				{
					list.Add(item7.Stock / 3000f);
				}
			}
			AppendList(Lang.T("\nРУДА, склады: ", "\nORE, storages: "), list);
		}
		oilText = sb.ToString();
		sb.Clear();
		alertColor = new Color(0.6f, 1f, 0.6f);
		int num5 = Mathf.Max(1, Mathf.CeilToInt((float)(combat - max) / 10f));
		if (active && PowerGrid.AnyDark)
		{
			sb.Append(Lang.T("СЕТЬ ПЕРЕГРУЖЕНА — СВЕТ ВЫРУБЛЕН!\nдобавь генератор", "GRID OVERLOADED — POWER CUT!\nadd a generator"));
			alertColor = new Color(1f, 0.3f, 0.22f);
		}
		else if (active && over)
		{
			sb.Append(Lang.T($"ПИК! потребление выше максимума —\nчерез {3f:0} с свет вырубится", $"PEAK! draw is over max —\npower cuts in {3f:0} s"));
			alertColor = new Color(1f, 0.45f, 0.2f);
		}

		if (lost.Count > 0)
		{
			if (sb.Length > 0)
			{
				sb.Append("\n\n");
			}
			sb.Append(Lang.T("НЕ ПОДКЛЮЧЕНЫ:", "NOT CONNECTED:"));
			int num6 = 0;
			foreach (KeyValuePair<int, int> item8 in lost)
			{
				if (num6++ >= 3)
				{
					sb.Append("\n  …");
					break;
				}
				sb.Append("\n  ").Append(PlayerController.BuildName(item8.Key)).Append(" ×")
					.Append(item8.Value);
			}
			Vector3 position = PlayerController.Me.transform.position;
			float num7 = float.MaxValue;
			foreach (Buildable lost in lostList)
			{
				if (lost != null)
				{
					num7 = Mathf.Min(num7, Vector3.Distance(position, lost.transform.position));
				}
			}
			if (num7 < float.MaxValue)
			{
				sb.Append(Lang.T($"\n  ближайшая: {Mathf.RoundToInt(num7)} м — красный маркер", $"\n  nearest: {Mathf.RoundToInt(num7)} m — red marker"));
			}
			if (alertColor.g > 0.9f)
			{
				alertColor = new Color(1f, 0.8f, 0.3f);
			}
		}
		if (sb.Length == 0)
		{
			sb.Append(Lang.T("всё в порядке", "all good"));
		}
		alertText = sb.ToString();
	}

	private void AppendList(string title, List<float> fr)
	{
		if (fr.Count == 0)
		{
			return;
		}
		sb.Append(title);
		for (int i = 0; i < fr.Count; i++)
		{
			if (i > 0)
			{
				sb.Append((i % 5 == 0) ? "\n   " : " ");
			}
			sb.Append('#').Append(i + 1).Append(' ')
				.Append(Mathf.RoundToInt(100f * Mathf.Clamp01(fr[i])))
				.Append('%');
		}
	}

	private static void LoadCorner()
	{
		if (Corner < 0)
		{
			Corner = Mathf.Clamp(PlayerPrefs.GetInt("gridhud_corner"), 0, 3);
		}
	}

	private static void NextCorner()
	{
		LoadCorner();
		Corner = (Corner + 1) % 4;
		PlayerPrefs.SetInt("gridhud_corner", Corner);
		PlayerPrefs.Save();
	}

	private void DrawLostMarkers()
	{
		Camera main = Camera.main;
		if (main == null || lostList.Count == 0)
		{
			return;
		}
		Matrix4x4 matrix = GUI.matrix;
		Color color = GUI.color;
		GUI.matrix = Matrix4x4.identity;
		if (markSt == null)
		{
			markSt = new GUIStyle(GUI.skin.label)
			{
				fontSize = 13,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.UpperCenter
			};
		}
		Texture2D whiteTexture = Texture2D.whiteTexture;
		int num = 0;
		foreach (Buildable lost in lostList)
		{
			if (lost == null || num >= 25)
			{
				continue;
			}
			num++;
			Vector3 vector = lost.transform.position + Vector3.up * 3f;
			float f = Vector3.Distance(main.transform.position, vector);
			Vector3 vector2 = main.WorldToScreenPoint(vector);
			bool flag = vector2.z < 0f;
			float num2 = vector2.x;
			float num3 = (float)Screen.height - vector2.y;
			if (flag)
			{
				num2 = (float)Screen.width - num2;
				num3 = (float)Screen.height - num3;
			}
			if (flag || num2 < 20f || num2 > (float)Screen.width - 20f || num3 < 20f || num3 > (float)Screen.height - 20f)
			{
				Vector2 vector3 = new Vector2((float)Screen.width * 0.5f, (float)Screen.height * 0.5f);
				Vector2 vector4 = new Vector2(num2, num3) - vector3;
				if (flag || vector4.sqrMagnitude < 1f)
				{
					vector4 = (flag ? (-vector4) : Vector2.up);
				}
				float num4 = Mathf.Min(((float)Screen.width * 0.5f - 30f) / Mathf.Max(1f, Mathf.Abs(vector4.x)), ((float)Screen.height * 0.5f - 30f) / Mathf.Max(1f, Mathf.Abs(vector4.y)));
				num2 = vector3.x + vector4.x * num4;
				num3 = vector3.y + vector4.y * num4;
			}
			float a = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f);
			GUIUtility.RotateAroundPivot(45f, new Vector2(num2, num3));
			GUI.color = new Color(0f, 0f, 0f, 0.7f);
			GUI.DrawTexture(new Rect(num2 - 9f, num3 - 9f, 18f, 18f), whiteTexture);
			GUI.color = new Color(1f, 0.2f, 0.15f, a);
			GUI.DrawTexture(new Rect(num2 - 7f, num3 - 7f, 14f, 14f), whiteTexture);
			GUI.matrix = Matrix4x4.identity;
			markSt.normal.textColor = new Color(1f, 0.35f, 0.3f);
			GUI.Label(new Rect(num2 - 90f, num3 + 10f, 180f, 18f), Lang.T($"НЕТ ТОКА {PlayerController.BuildName(lost.Type)} {Mathf.RoundToInt(f)}м", $"NO POWER {PlayerController.BuildName(lost.Type)} {Mathf.RoundToInt(f)}m"), markSt);
		}
		GUI.matrix = matrix;
		GUI.color = color;
	}

	private static List<KeyValuePair<int, int>> Sorted(Dictionary<int, int> d)
	{
		List<KeyValuePair<int, int>> list = new List<KeyValuePair<int, int>>(d);
		list.Sort((KeyValuePair<int, int> a, KeyValuePair<int, int> b) => b.Value.CompareTo(a.Value));
		return list;
	}

	private void OnGUI()
	{
		FieldPanelControls.PanelGui();
		long t = HitchProbe.T();
		OnGUIBody();
		HitchProbe.Add("табло-гуи", t);
	}

	private void OnGUIBody()
	{
		if (!show || PlayerController.BuildMenuOpen)
		{
			return;
		}
		if (Event.current.type == EventType.Repaint)
		{
			DrawLostMarkers();
		}
		Matrix4x4 matrix = GUI.matrix;
		Color color = GUI.color;
		UI.Begin();
		if (big == null)
		{
			big = new GUIStyle(GUI.skin.label)
			{
				fontSize = 22,
				fontStyle = FontStyle.Bold,
				richText = true
			};
			small = new GUIStyle(GUI.skin.label)
			{
				fontSize = 13,
				wordWrap = true
			};
			head = new GUIStyle(GUI.skin.label)
			{
				fontSize = 13,
				wordWrap = true
			};
		}
		float num = 780f;
		float num2 = 250f;
		float num3 = ((Corner == 1 || Corner == 2) ? 14f : (UI.W - num - 14f));
		float num4 = ((Corner == 2) ? 60f : ((Corner == 3) ? 170f : (UI.H - num2 - 44f)));
		Texture2D whiteTexture = Texture2D.whiteTexture;
		GUI.color = new Color(0f, 0f, 0f, 0.55f);
		GUI.DrawTexture(new Rect(num3, num4, num, num2), whiteTexture);
		GUI.color = new Color(0.45f, 0.85f, 1f, 0.5f);
		GUI.DrawTexture(new Rect(num3 + 230f, num4 + 6f, 2f, num2 - 12f), whiteTexture);
		GUI.DrawTexture(new Rect(num3 + 540f, num4 + 6f, 2f, num2 - 12f), whiteTexture);

		GUI.color = Color.white;
		bool flag = over;
		string text = (over ? $"<color=#ff5040><b>{max}</b></color>" : (combatShort ? $"<color=#ffd84a><b>{max}</b></color>" : max.ToString()));
		big.normal.textColor = (flag ? new Color(1f, 0.45f, 0.35f) : new Color(0.55f, 0.9f, 1f));
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		if (Event.current.type == EventType.Repaint && unscaledDeltaTime > 0f)
		{
			_fps = Mathf.Lerp(_fps, 1f / unscaledDeltaTime, 0.1f);
		}
		int num5 = Mathf.RoundToInt(_fps);
		GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
		{
			fontSize = 15,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleRight
		};
		GUI.color = ((num5 >= 55) ? new Color(0.5f, 1f, 0.5f) : ((num5 >= 30) ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.5f, 0.4f)));
		Rect position = new Rect(num3 + num - 104f, num4 + 8f, 92f, 24f);
		Color color2 = GUI.color;
		GUI.color = new Color(0f, 0f, 0f, 0.72f);
		GUI.DrawTexture(position, Texture2D.whiteTexture);
		GUI.color = color2;
		gUIStyle.alignment = TextAnchor.MiddleCenter;
		gUIStyle.fontSize = 16;
		GUI.Label(position, $"{num5} FPS", gUIStyle);
		GUIStyle gUIStyle2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 12,
			alignment = TextAnchor.MiddleRight
		};
		gUIStyle2.normal.textColor = new Color(0.75f, 0.85f, 1f);
		string text2 = (WorldCuller.Vyklyuchen ? Lang.T("отсечение ВЫКЛЮЧЕНО", "culling OFF") : ($"всего {WorldCuller.SchetVsego} · рисуем {WorldCuller.SchetRisuem} · " + $"даль {WorldCuller.SchetDalyu} · спина {WorldCuller.SchetSzadi} · " + $"бок {WorldCuller.SchetBok} · заслон {WorldCuller.SchetZaslon}"));
		Rect position2 = new Rect(num3 + num - 520f, num4 + 34f, 508f, 18f);
		Color color3 = GUI.color;
		GUI.color = new Color(0f, 0f, 0f, 0.6f);
		GUI.DrawTexture(position2, Texture2D.whiteTexture);
		GUI.color = color3;
		GUI.Label(position2, text2, gUIStyle2);
		GUI.color = Color.white;
		head.normal.textColor = Color.white;
		GUI.Label(new Rect(num3 + 12f, num4 + 4f, 216f, 21f), Lang.T("Расход / выработка", "Draw / generation"), head);
		GUI.Label(new Rect(num3 + 12f, num4 + 22f, 216f, 32f), PowerGrid.Active ? ($"{now-PowerGrid.BilledLoss+PowerGrid.CableLoss:0.##}/{max}" + Lang.T(" Вт", " W")) : Lang.T("сети нет", "no grid"), big);
		small.fontSize = 15;
		small.normal.textColor = new Color(0.8f, 0.9f, 1f);
		GUI.Label(new Rect(num3 + 12f, num4 + 51f, 216f, 29f),
			Lang.T($"Макс. расход базы: {PeakConsumerWatts} Вт", $"Peak base draw: {PeakConsumerWatts} W"), small);
		GUI.Label(new Rect(num3 + 12f, num4 + 78f, 216f, 26f),
			Lang.T($"Потери кабеля {PowerGrid.CableLoss:0.##} Вт", $"Cable loss {PowerGrid.CableLoss:0.##} W"), small);
		PlayerController me = PlayerController.Me;
		if (me != null)
		{
			float num6 = ((me.MaxHealth > 0f) ? Mathf.Clamp01(me.Health / me.MaxHealth) : 0f);
			GUI.color = new Color(0f, 0f, 0f, 0.6f);
			GUI.DrawTexture(new Rect(num3 + 12f, num4 + 110f, 212f, 18f), whiteTexture);
			GUI.color = ((num6 > 0.35f) ? new Color(0.2f, 0.8f, 0.25f) : new Color(0.9f, 0.25f, 0.2f));
			GUI.DrawTexture(new Rect(num3 + 12f, num4 + 110f, 212f * num6, 18f), whiteTexture);
			GUI.color = Color.white;
			GUIStyle gUIStyle3 = new GUIStyle(big)
			{
				fontSize = 13,
				alignment = TextAnchor.MiddleCenter
			};
			gUIStyle3.normal.textColor = Color.white;
			GUI.Label(new Rect(num3 + 12f, num4 + 110f, 212f, 18f), Lang.T($"ХП {Mathf.RoundToInt(me.Health)}/{Mathf.RoundToInt(me.MaxHealth)}", $"HP {Mathf.RoundToInt(me.Health)}/{Mathf.RoundToInt(me.MaxHealth)}"), gUIStyle3);
			GUIStyle gUIStyle4 = new GUIStyle(big)
			{
				fontSize = 12,
				clipping = TextClipping.Overflow
			};
			gUIStyle4.normal.textColor = Color.white;
			string text3 = ((me.Oil > 0) ? "#ffd95a" : "#aaaaaa");
			GUI.Label(new Rect(num3 + 12f, num4 + 134f, 216f, 20f), Lang.T($"<color=#6fb7ff>МЕТАЛЛ {me.Metal}</color>  <color={text3}>НЕФТЬ {me.Oil}/{PlayerController.OilMax}</color>", $"<color=#6fb7ff>METAL {me.Metal}</color>  <color={text3}>OIL {me.Oil}/{PlayerController.OilMax}</color>"), gUIStyle4);
			GUI.Label(new Rect(num3 + 12f, num4 + 157f, 216f, 25f), Lang.T($"Бензин {me.Petrol}/{Petroleum.PocketMax}", $"Petrol {me.Petrol}/{Petroleum.PocketMax}"), small);
		}
		head.normal.textColor = new Color(1f, 0.85f, 0.45f);
		GUI.Label(new Rect(num3 + 240f, num4 + 58f, 294f, num2 - 64f), oilText, head);
		head.normal.textColor = alertColor;
		GUI.Label(new Rect(num3+550f,num4+60f,num-560f,num2-138f),alertText,head);
		small.normal.textColor = new Color(0.75f, 1f, 0.75f);
		GUI.Label(new Rect(num3 + 550f, num4 + num2 - 108f, num - 560f, 20f), Lang.T("драг: " + PlayerController.DragModeName, "drag: " + PlayerController.DragModeName), small);
		if (Cursor.visible || Cursor.lockState != CursorLockMode.Locked)
		{
			if (EngineerUI.Button(new Rect(num3 + 550f, num4 + num2 - 86f, num - 560f, 24f), Lang.T("режим драга [End]", "drag mode [End]")))
			{
				PlayerController.NextDragMode();
			}
		}
		else
		{
			GUI.Label(new Rect(num3 + 550f, num4 + num2 - 86f, num - 560f, 24f), Lang.T("End — сменить режим драга", "End — change drag mode"), small);
		}
		small.normal.textColor = new Color(0.7f, 0.8f, 0.9f);
		GUI.Label(new Rect(num3 + 550f, num4 + num2 - 58f, num - 560f, 20f), Lang.T("табло: " + CornerName, "panel: " + CornerName), small);
		if (Cursor.visible || Cursor.lockState != CursorLockMode.Locked)
		{
			if (EngineerUI.Button(new Rect(num3 + 550f, num4 + num2 - 36f, num - 560f, 26f), Lang.T("переставить табло [Home]", "move panel [Home]")))
			{
				NextCorner();
			}
		}
		else
		{
			GUI.Label(new Rect(num3 + 550f, num4 + num2 - 36f, num - 560f, 26f), Lang.T("Home — переставить табло", "Home — move the panel"), small);
		}
		GUI.matrix = matrix;
		GUI.color = color;
		static string pct(int num7)
		{
			if (num7 <= 100)
			{
				return num7 + "%";
			}
			return $"<color=#ff5040><b>{num7}%</b></color>";
		}
	}
}
