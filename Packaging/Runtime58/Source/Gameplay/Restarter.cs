using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class Restarter : MonoBehaviour
{
	private const string DownloadBase = "https://github.com/danius123q5-creator/danich_game/releases/download/";

	private static Restarter inst;

	public static bool Busy { get; private set; }

	public static string Status { get; private set; } = "";

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Boot()
	{
		GameObject obj = new GameObject("Restarter");
		UnityEngine.Object.DontDestroyOnLoad(obj);
		inst = obj.AddComponent<Restarter>();
	}

	public static void Go(Action quit)
	{
		if (!Busy && !(inst == null))
		{
			if (UpdateChecker.UpdateAvailable && !string.IsNullOrEmpty(UpdateChecker.Latest))
			{
				inst.StartCoroutine(inst.UpdateAndRestart(UpdateChecker.Latest, quit));
			}
			else
			{
				RelaunchSelf(quit);
			}
		}
	}

	private static void RelaunchSelf(Action quit)
	{
		try
		{
			string fileName = Process.GetCurrentProcess().MainModule.FileName;
			Process.Start(new ProcessStartInfo(fileName)
			{
				UseShellExecute = true,
				WorkingDirectory = Path.GetDirectoryName(fileName)
			});
			Status = Lang.T("перезапуск…", "restarting…");
			quit?.Invoke();
		}
		catch (Exception ex)
		{
			Status = Lang.T("не удалось перезапустить: ", "restart failed: ") + ex.Message;
			Busy = false;
		}
	}

	private IEnumerator UpdateAndRestart(string ver, Action quit)
	{
		Busy = true;
		string uri = "https://github.com/danius123q5-creator/danich_game/releases/download/" + ver + "/ZombieShooterSetup_" + ver + ".exe";
		string path = Path.Combine(Path.GetTempPath(), "ZombieShooterSetup_" + ver + ".exe");
		using (UnityWebRequest req = UnityWebRequest.Get(uri))
		{
			req.downloadHandler = new DownloadHandlerFile(path)
			{
				removeFileOnAbort = true
			};
			req.SetRequestHeader("User-Agent", "ZombieShooter");
			UnityWebRequestAsyncOperation op = req.SendWebRequest();
			while (!op.isDone)
			{
				Status = Lang.T($"скачиваю {ver}: {Mathf.RoundToInt(req.downloadProgress * 100f)}%", $"downloading {ver}: {Mathf.RoundToInt(req.downloadProgress * 100f)}%");
				yield return null;
			}
			if (req.result != UnityWebRequest.Result.Success)
			{
				Status = Lang.T("не скачалось (" + req.error + ") — перезапускаю эту версию", "download failed (" + req.error + ") — restarting this version");
				Busy = false;
				yield return new WaitForSeconds(1.5f);
				RelaunchSelf(quit);
				yield break;
			}
		}
		Status = Lang.T("ставлю " + ver + "…", "installing " + ver + "…");
		yield return null;
		try
		{
			Process.Start(new ProcessStartInfo(path)
			{
				UseShellExecute = true
			});
			quit?.Invoke();
		}
		catch (Exception ex)
		{
			Status = Lang.T("установщик не запустился: ", "installer failed to start: ") + ex.Message;
			Busy = false;
		}
	}
}
