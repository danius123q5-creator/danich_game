using System.Collections;
using UnityEngine;

public sealed class EngineerMenuTransitions : MonoBehaviour
{
	private static EngineerMenuTransitions instance;

	private Texture2D previous;

	private float captured = -100f;

	private float began = -100f;

	private bool capturing;

	private static EngineerMenuTransitions Instance
	{
		get
		{
			if (instance == null)
			{
				GameObject obj = new GameObject("Shared engineer menu transitions");
				Object.DontDestroyOnLoad(obj);
				instance = obj.AddComponent<EngineerMenuTransitions>();
			}
			return instance;
		}
	}

	public static void Prepare()
	{
		EngineerMenuTransitions engineerMenuTransitions = Instance;
		if (!engineerMenuTransitions.capturing)
		{
			engineerMenuTransitions.StartCoroutine(engineerMenuTransitions.Capture());
		}
	}

	private IEnumerator Capture()
	{
		capturing = true;
		yield return new WaitForEndOfFrame();
		Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
		if (previous != null)
		{
			Object.Destroy(previous);
		}
		previous = texture2D;
		captured = Time.unscaledTime;
		capturing = false;
	}

	public static void Begin()
	{
		EngineerMenuTransitions engineerMenuTransitions = Instance;
		if (engineerMenuTransitions.previous != null && Time.unscaledTime - engineerMenuTransitions.captured < 2f)
		{
			engineerMenuTransitions.began = Time.unscaledTime;
		}
	}

	public static void Back()
	{
		EngineerMenuTransitions engineerMenuTransitions = Instance;
		Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
		if (engineerMenuTransitions.previous != null)
		{
			Object.Destroy(engineerMenuTransitions.previous);
		}
		engineerMenuTransitions.previous = texture2D;
		engineerMenuTransitions.captured = (engineerMenuTransitions.began = Time.unscaledTime);
	}

	private void OnGUI()
	{
		if (!(previous == null) && !(Time.unscaledTime - began > 0.24f))
		{
			Matrix4x4 matrix = GUI.matrix;
			Color color = GUI.color;
			int depth = GUI.depth;
			GUI.matrix = Matrix4x4.identity;
			GUI.depth = -10000;
			GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - began) / 0.24f));
			GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), previous, ScaleMode.StretchToFill);
			GUI.color = color;
			GUI.matrix = matrix;
			GUI.depth = depth;
		}
	}

	private void OnDestroy()
	{
		if (previous != null)
		{
			Object.Destroy(previous);
		}
		if (instance == this)
		{
			instance = null;
		}
	}
}
