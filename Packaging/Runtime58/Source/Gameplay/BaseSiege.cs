using UnityEngine;

public class BaseSiege : MonoBehaviour
{
	private const float CaptureR = 10f;

	private const float PlayerR = 12f;

	private static int zNear;

	private float next;

	private GUIStyle st;

	public static float Progress { get; private set; }

	private static bool Enabled
	{
		get
		{
			if (!GameRoot.Sandbox && !GameRoot.Infinite && !GameRoot.IsZvZ && !GameRoot.IsPvp && !EndgameCinematic.Active)
			{
				return !GameRoot.BaseLost;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("BaseSiege");
		obj.AddComponent<BaseSiege>();
		Object.DontDestroyOnLoad(obj);
	}

	public static float Share(int wave)
	{
		return Mathf.Clamp01((float)(wave - 20) / 30f) * 0.8f;
	}

	public static Dispenser Core()
	{
		foreach (Dispenser item in Dispenser.All)
		{
			if (item != null && item.Critical)
			{
				return item;
			}
		}
		return null;
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.25f;
		GameManager instance = GameManager.Instance;
		Dispenser dispenser = Core();
		if (instance == null || dispenser == null || !Enabled || GameBootstrap.World == null)
		{
			Progress = 0f;
			zNear = 0;
			return;
		}
		if (instance.IsPrep)
		{
			Progress = Mathf.Max(0f, Progress - 0.05f);
			zNear = 0;
			return;
		}
		Vector3 position = dispenser.transform.position;
		zNear = 0;
		foreach (Zombie item in Zombie.All)
		{
			if (!(item == null) && item.team < 0 && (item.transform.position - position).sqrMagnitude <= 100f)
			{
				zNear++;
			}
		}
		bool flag = false;
		foreach (PlayerController item2 in PlayerController.All)
		{
			if (item2 != null && !item2.IsDead && (item2.transform.position - position).sqrMagnitude <= 144f)
			{
				flag = true;
				break;
			}
		}
		if (zNear > 0)
		{
			float num = 0.004f * (float)Mathf.Min(zNear, 20) * (flag ? 0.33f : 1f);
			Progress = Mathf.Min(1f, Progress + num * 0.25f);
			if (Progress >= 1f)
			{
				GameRoot.BaseLost = true;
				Progress = 0f;
			}
		}
		else
		{
			Progress = Mathf.Max(0f, Progress - 0.0125f);
		}
	}

	private void OnGUI()
	{
		if (!(Progress <= 0.001f) && !(GameBootstrap.World == null))
		{
			Matrix4x4 matrix = GUI.matrix;
			Color color = GUI.color;
			UI.Begin();
			if (st == null)
			{
				st = new GUIStyle(GUI.skin.label)
				{
					fontSize = 20,
					fontStyle = FontStyle.Bold,
					alignment = TextAnchor.MiddleCenter
				};
			}
			float num = 520f;
			float num2 = 26f;
			float num3 = (UI.W - num) * 0.5f;
			float num4 = 150f;
			Texture2D whiteTexture = Texture2D.whiteTexture;
			GUI.color = new Color(0f, 0f, 0f, 0.6f);
			GUI.DrawTexture(new Rect(num3 - 3f, num4 - 3f, num + 6f, num2 + 6f), whiteTexture);
			float num5 = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 8f);
			GUI.color = new Color(0.9f * num5 + 0.1f, 0.15f, 0.1f);
			GUI.DrawTexture(new Rect(num3, num4, num * Progress, num2), whiteTexture);
			GUI.color = Color.white;
			st.normal.textColor = Color.white;
			GUI.Label(new Rect(num3, num4, num, num2), Lang.T($"ЗАХВАТ БАЗЫ {Mathf.RoundToInt(Progress * 100f)}% — у раздатчика зомби: {zNear}", $"BASE CAPTURE {Mathf.RoundToInt(Progress * 100f)}% — zombies at the dispenser: {zNear}"), st);
			GUI.matrix = matrix;
			GUI.color = color;
		}
	}
}
