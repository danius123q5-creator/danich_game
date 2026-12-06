using System.Collections;
using System.IO;
using UnityEngine;

public sealed class EngineerUIReview : MonoBehaviour
{
	public static readonly bool SyntheticActive = OnlineProtocol.Argument("-ui-test") != null;

	public static string GestureTarget;

	public static int GesturePhase;

	public static bool GestureRelease;

	public static bool GestureKeyboard;

	public static bool FreezePlayer;

	private int capture;

	private string folder;

	public static void QueueGesture(string label, bool keyboard = false)
	{
		GestureTarget = label;
		GesturePhase = 0;
		GestureRelease = false;
		GestureKeyboard = keyboard;
	}

	public static void InjectGesture(string label, Rect rect, int id, Event e)
	{
		if (!SyntheticActive || GestureTarget != label || e.type != EventType.Repaint)
		{
			return;
		}
		if (GesturePhase == 0)
		{
			GesturePhase = 1;
			e.mousePosition = rect.center;
			e.button = 0;
			if (GestureKeyboard)
			{
				GUIUtility.keyboardControl = id;
				e.type = EventType.KeyDown;
				e.keyCode = KeyCode.Return;
			}
			else
			{
				e.type = EventType.MouseDown;
			}
			Debug.Log("UI INJECT down type=" + e.type.ToString() + " mouse=" + e.mousePosition.ToString() + " screen=" + GUIUtility.GUIToScreenPoint(rect.center));
		}
		else if (GesturePhase == 1 && GestureRelease)
		{
			GesturePhase = 2;
			e.mousePosition = rect.center;
			e.button = 0;
			if (GestureKeyboard)
			{
				e.type = EventType.KeyUp;
				e.keyCode = KeyCode.Return;
			}
			else
			{
				e.type = EventType.MouseUp;
			}
			Debug.Log("UI INJECT up type=" + e.type.ToString() + " mouse=" + e.mousePosition);
		}
	}

	private void Start()
	{
		folder = OnlineProtocol.Argument("-ui-live");
		if (folder == null)
		{
			base.enabled = false;
		}
		else
		{
			Directory.CreateDirectory(folder);
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.F12))
		{
			StartCoroutine(Capture());
		}
	}

	private IEnumerator Capture()
	{
		yield return new WaitForEndOfFrame();
		capture++;
		ScreenCapture.CaptureScreenshot(Path.Combine(folder, "native-ui-" + capture.ToString("00") + ".png"));
		GameRoot instance = GameRoot.Instance;
		if (instance != null)
		{
			File.WriteAllText(Path.Combine(folder, "state-" + capture.ToString("00") + ".json"), instance.ReviewState());
		}
	}
}
