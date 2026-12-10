using UnityEngine;

[DefaultExecutionOrder(1201)]
public sealed class FieldContextHints : MonoBehaviour
{
	private const float Hold = 6f;

	private Transform seenWorld;

	private float elapsed;

	private bool opened;

	private bool moved;

	private bool used;

	private GUIStyle title;

	private GUIStyle detail;

	private void Update()
	{
		Transform world = GameBootstrap.World;
		if (seenWorld != world)
		{
			seenWorld = world;
			elapsed = 0f;
			opened = (moved = (used = false));
		}
		if (Ready())
		{
			elapsed += Mathf.Min(0.06f, Time.unscaledDeltaTime);
			if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D))
			{
				moved = true;
			}
			if (Input.GetKeyDown(KeyCode.Q))
			{
				opened = true;
			}
			if (Input.GetKeyDown(KeyCode.E))
			{
				used = true;
			}
			if (Input.GetKeyDown(KeyCode.F1))
			{
				elapsed = 0f;
				opened = (moved = (used = false));
			}
		}
	}

	private static bool Ready()
	{
		if ((bool)GameBootstrap.World && GameRoot.IsPlaying && !GameRoot.InMenu && Time.timeScale > 0f && !FieldLoad.Active && !GameRoot.BaseLost && !DayNight.Thermal)
		{
			return !EndgameCinematic.Active;
		}
		return false;
	}

	private void OnGUI()
	{
		if (Event.current.type != EventType.Repaint || !Ready() || elapsed < 0.8f || elapsed >= 18f)
		{
			return;
		}
		bool flag = DeathTrain.Active;
		string text;
		string text2;
		if (!moved && elapsed < 6f)
		{
			text = "WASD";
			text2 = Lang.T("Двигайтесь, чтобы осмотреться", "Move around to inspect the area");
		}
		else if (!flag && !opened && elapsed < 12f)
		{
			text = "Q";
			text2 = Lang.T("Откройте меню строительства", "Open the construction menu");
		}
		else
		{
			if (used)
			{
				return;
			}
			text = "E";
			text2 = (flag ? Lang.T("Подойдите к пульту и взаимодействуйте", "Approach the controls and interact") : Lang.T("Наведитесь на постройку для взаимодействия", "Look at a structure to interact"));
		}
		string text3 = Lang.T("ПОДСКАЗКА  /  F1", "HINT  /  F1");
		if (title == null)
		{
			title = new GUIStyle(GUI.skin.label)
			{
				fontStyle = FontStyle.Bold,
				fontSize = 12
			};
			detail = new GUIStyle(GUI.skin.label)
			{
				fontSize = 15,
				wordWrap = true
			};
		}
		float num = Mathf.Min(380, Screen.width - 24);
		float num2 = 12f;
		float num3 = (float)Screen.height * 0.64f;
		int depth = GUI.depth;
		Color color = GUI.color;
		GUI.depth = -30;
		try
		{
			GUI.color = new Color(0.045f, 0.066f, 0.078f, 0.88f);
			GUI.DrawTexture(new Rect(num2, num3, num, 64f), Texture2D.whiteTexture);
			GUI.color = new Color(0.9f, 0.68f, 0.42f, 0.96f);
			GUI.DrawTexture(new Rect(num2, num3, 3f, 64f), Texture2D.whiteTexture);
			GUI.Label(new Rect(num2 + 12f, num3 + 4f, num - 20f, 19f), text3, title);
			GUI.color = Color.white;
			GUI.Label(new Rect(num2 + 12f, num3 + 26f, num - 24f, 36f), text + "   " + text2, detail);
		}
		finally
		{
			GUI.color = color;
			GUI.depth = depth;
		}
	}
}
