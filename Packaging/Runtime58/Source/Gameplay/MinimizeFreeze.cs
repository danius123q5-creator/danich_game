using UnityEngine;

public sealed class MinimizeFreeze : MonoBehaviour
{
	private static MinimizeFreeze instance;

	private float previousScale = 1f;

	private bool froze;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Boot()
	{
		Application.runInBackground = true;
		if (!(instance != null))
		{
			GameObject obj = new GameObject("Freeze When Minimized");
			Object.DontDestroyOnLoad(obj);
			instance = obj.AddComponent<MinimizeFreeze>();
		}
	}

	private void OnApplicationFocus(bool focused)
	{
		SetFocused(focused);
	}

	private void OnApplicationPause(bool paused)
	{
		SetFocused(!paused);
	}

	private void SetFocused(bool focused)
	{
		if (OnlineProtocol.Argument("-qa-background") != null)
		{
			AudioListener.pause = false;
		}
		else if (LanManager.Instance != null && LanManager.Instance.Active)
		{
			if (froze)
			{
				Time.timeScale = previousScale;
				AudioListener.pause = false;
				froze = false;
			}
		}
		else if (!focused)
		{
			if (!froze)
			{
				previousScale = Time.timeScale;
				Time.timeScale = 0f;
				AudioListener.pause = true;
				froze = true;
			}
		}
		else if (froze)
		{
			Time.timeScale = previousScale;
			AudioListener.pause = false;
			froze = false;
		}
	}
}
