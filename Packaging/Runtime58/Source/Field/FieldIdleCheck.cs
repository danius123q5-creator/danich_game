using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

public sealed class FieldIdleCheck : MonoBehaviour
{
	private Camera panCamera;

	private Quaternion heading;

	private float panStart;

	private int cameraFrames;

	private int guiFrames;

	private void CountCamera(Camera camera)
	{
		if (camera == panCamera)
		{
			cameraFrames++;
		}
	}

	private void OnGUI()
	{
		if (Event.current.type == EventType.Repaint)
		{
			guiFrames++;
		}
	}

	private void LateUpdate()
	{
		if ((bool)panCamera)
		{
			panCamera.transform.rotation = heading * Quaternion.Euler(0f, 45f * Mathf.Sin((Time.unscaledTime - panStart) * 0.7f), 0f);
		}
	}

	private void AimAtBase(Camera cam)
	{
		int num = -1;
		for (int i = 0; i < 360; i += 10)
		{
			Quaternion quaternion = Quaternion.Euler(0f, i, 0f);
			int num2 = 0;
			foreach (Buildable item in Buildable.All)
			{
				Vector3 vector = item.transform.position - cam.transform.position;
				if (vector.sqrMagnitude < 4225f && Vector3.Dot(quaternion * Vector3.forward, vector.normalized) > 0.82f)
				{
					num2++;
				}
			}
			if (num2 > num)
			{
				num = num2;
				heading = quaternion;
			}
		}
		panCamera = cam;
		panStart = Time.unscaledTime;
		LateUpdate();
		UnityEngine.Debug.Log("IDLE sweep nearby buildings in center sector=" + num + " eye=" + cam.transform.position);
	}

	private static string Ms(double ms)
	{
		return ms.ToString("F2", CultureInfo.InvariantCulture);
	}

	private IEnumerator Start()
	{
		if (PlayerPrefs.IsolatedDirectory() == null)
		{
			UnityEngine.Debug.LogError("IDLE needs -ze-profile");
			Application.Quit(2);
			yield break;
		}
		yield return null;
		UnityEngine.Random.InitState(5731);
		Application.runInBackground = true;
		string[] args = Environment.GetCommandLineArgs();
		bool trace = Array.IndexOf(args, "-trace-frames") >= 0;
		if (trace)
		{
			FieldPlayerLoopCheck.Start();
		}
		if (Array.IndexOf(args, "-qa-standard") >= 0)
		{
			EngineerGraphics.Preset(ultra: false);
		}
		if (Array.IndexOf(args, "-qa-ultra") >= 0)
		{
			EngineerGraphics.Preset(ultra: true);
		}
		if (Array.IndexOf(args, "-qa-reflections") >= 0)
		{
			EngineerGraphics.Reflections = true;
			EngineerGraphics.Apply();
		}
		double loadingStart = Time.realtimeSinceStartupAsDouble;
		double lastLoad = loadingStart;
		double maxLoadFrame = 0.0;
		int loadingFrames = 0;
		GetComponent<GameRoot>().LoadSlot(0);
		double selectMs = (Time.realtimeSinceStartupAsDouble - loadingStart) * 1000.0;
		double deadline = Time.realtimeSinceStartupAsDouble + 60.0;
		while ((!GameRoot.IsPlaying || GameRoot.Instance.LoadingWorld || !Camera.main || Buildable.All.Count == 0) && Time.realtimeSinceStartupAsDouble < deadline)
		{
			yield return null;
			double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			double num = (realtimeSinceStartupAsDouble - lastLoad) * 1000.0;
			if (num > 45.0)
			{
				UnityEngine.Debug.Log("LOAD slow frameMs=" + Ms(num) + " progress=" + GameRoot.Instance.loadProgress + " stage=" + GameRoot.Instance.loadStage);
			}
			maxLoadFrame = Math.Max(maxLoadFrame, num);
			lastLoad = realtimeSinceStartupAsDouble;
			loadingFrames++;
		}
		if (!GameRoot.IsPlaying || Buildable.All.Count == 0)
		{
			UnityEngine.Debug.LogError("IDLE save load failed");
			Application.Quit(2);
			yield break;
		}
		PlayerController player = PlayerController.All[0];
		string[] array = PlayerPrefs.GetString("save_builds").Split(new char[1] { '|' }, StringSplitOptions.RemoveEmptyEntries);
		if (GameRoot.Instance.LoadingWorld || FieldLoad.Active || Buildable.All.Count != array.Length || Buildable.All.Exists((Buildable b) => !b || b.visualLevel != b.Level))
		{
			UnityEngine.Debug.LogError("IDLE incomplete saved world");
			Application.Quit(2);
			yield break;
		}
		int num2 = 0;
		foreach (Transform item in GameBootstrap.World)
		{
			if (item.name == "Tree")
			{
				num2++;
			}
		}
		UnityEngine.Debug.Log("LOAD complete selectMs=" + Ms(selectMs) + " elapsedMs=" + Ms((Time.realtimeSinceStartupAsDouble - loadingStart) * 1000.0) + " maxFrameMs=" + Ms(maxLoadFrame) + " frames=" + loadingFrames + " trees=" + num2);
		Camera cam = Camera.main;
		if (Array.IndexOf(args, "-base-center") >= 0)
		{
			Vector3 position = Buildable.All[0].transform.position;
			player.transform.position = position + new Vector3(0f, 2f, -22f);
			yield return null;
		}
		if (Array.IndexOf(args, "-base-pan") >= 0)
		{
			AimAtBase(cam);
		}
		Vector3 anchor = player.transform.position;
		cam.Render();
		BuiltinUltraCamera component = cam.GetComponent<BuiltinUltraCamera>();
		UnityEngine.Debug.Log("IDLE camera effects=" + ((bool)component && component.IsRendering) + " target=" + (component ? component.RenderSize : Vector2Int.zero));
		bool extended = Array.IndexOf(Environment.GetCommandLineArgs(), "-idle-long") >= 0;
		bool screenOnly = Array.IndexOf(args, "-screen-frames") >= 0;
		RenderTexture target = RenderTexture.GetTemporary(extended ? 1920 : 1280, extended ? 1080 : 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, ((bool)component && component.IsRendering) ? 1 : Mathf.Max(1, QualitySettings.antiAliasing));
		Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGB24, mipChain: false);
		List<double> frames = new List<double>(3000);
		FieldInfo last = typeof(HitchProbe).GetField("last", BindingFlags.Static | BindingFlags.NonPublic);
		Dictionary<string, double> peaks = new Dictionary<string, double>();
		Application.runInBackground = true;
		if (Array.IndexOf(args, "-keep-pacing") < 0)
		{
			Application.targetFrameRate = -1;
			QualitySettings.vSyncCount = 0;
		}
		if (Array.IndexOf(args, "-qa-limit60") >= 0)
		{
			Application.targetFrameRate = 60;
			QualitySettings.vSyncCount = 0;
		}
		UnityEngine.Debug.Log("IDLE start buildings=" + Buildable.All.Count + " gpu=" + SystemInfo.graphicsDeviceName + " clock=" + Time.timeScale + " screen=" + Screen.width + "x" + Screen.height + " renderScale=" + EngineerGraphics.RenderScale + " AA=" + EngineerGraphics.AA);
		double start = Time.realtimeSinceStartupAsDouble;
		double previous = start;
		int presented = 0;
		double warmupMax = 0.0;
		bool quick = Array.IndexOf(Environment.GetCommandLineArgs(), "-load-quick") >= 0;
		bool takePhoto = Array.IndexOf(args, "-photos") >= 0;
		Camera.onPostRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPostRender, new Camera.CameraCallback(CountCamera));
		guiFrames = 0;
		while (previous - start < (double)(quick ? 14 : (extended ? 115 : 32)))
		{
			BuiltinUltraCamera component2 = cam.GetComponent<BuiltinUltraCamera>();
			if (takePhoto && previous - start > 3.0)
			{
				Vector3 position2 = Buildable.All[0].transform.position;
				FieldCameraCheck.Photo("forest-base", position2 + new Vector3(-17f, 10f, -25f), position2 + new Vector3(4f, 2f, 6f));
				if (screenOnly)
				{
					ScreenCapture.CaptureScreenshot(Path.Combine(PlayerPrefs.IsolatedDirectory(), "gameplay-full.png"));
				}
				takePhoto = false;
			}
			if ((bool)panCamera)
			{
				LateUpdate();
			}
			if (!screenOnly)
			{
				if (extended && (bool)component2 && component2.IsRendering)
				{
					cam.Render();
					component2.Present(cam.targetTexture, target);
					presented++;
				}
				else
				{
					RenderTexture targetTexture = cam.targetTexture;
					try
					{
						cam.targetTexture = target;
						cam.Render();
					}
					finally
					{
						cam.targetTexture = targetTexture;
					}
				}
				RenderTexture active = RenderTexture.active;
				RenderTexture.active = target;
				pixel.ReadPixels(new Rect(600f, 320f, 1f, 1f), 0, 0, recalculateMipMaps: false);
				RenderTexture.active = active;
			}
			double gpuDone = Time.realtimeSinceStartupAsDouble;
			yield return null;
			double realtimeSinceStartupAsDouble2 = Time.realtimeSinceStartupAsDouble;
			if (trace)
			{
				FieldPlayerLoopCheck.Sample(realtimeSinceStartupAsDouble2 - previous > 0.045);
			}
			if (realtimeSinceStartupAsDouble2 - previous > 0.045)
			{
				UnityEngine.Debug.Log("IDLE long frame renderMs=" + Ms((gpuDone - previous) * 1000.0) + " nextUpdateMs=" + Ms((realtimeSinceStartupAsDouble2 - gpuDone) * 1000.0) + " at=" + Ms(realtimeSinceStartupAsDouble2 - start));
			}
			if (previous - start < 7.0)
			{
				warmupMax = Math.Max(warmupMax, (realtimeSinceStartupAsDouble2 - previous) * 1000.0);
			}
			else
			{
				frames.Add((realtimeSinceStartupAsDouble2 - previous) * 1000.0);
				if (last != null && last.GetValue(null) is Dictionary<string, long> dictionary)
				{
					foreach (KeyValuePair<string, long> item2 in dictionary)
					{
						double num3 = (double)item2.Value * 1000.0 / (double)Stopwatch.Frequency;
						if (!peaks.TryGetValue(item2.Key, out var value) || num3 > value)
						{
							peaks[item2.Key] = num3;
						}
					}
				}
			}
			previous = realtimeSinceStartupAsDouble2;
		}
		frames.Sort();
		Camera.onPostRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPostRender, new Camera.CameraCallback(CountCamera));
		if (Time.timeScale <= 0f || frames.Count == 0)
		{
			UnityEngine.Debug.LogError("IDLE simulation did not advance");
			Application.Quit(2);
			yield break;
		}
		EngineerReflections engineerReflections = UnityEngine.Object.FindFirstObjectByType<EngineerReflections>();
		UnityEngine.Debug.Log("IDLE screenPass=" + screenOnly + " cameraFrames=" + cameraFrames + " GUI=" + guiFrames + " reflection=" + (engineerReflections ? engineerReflections.MeanBrightness : 0f));
		if ((screenOnly && (cameraFrames < 2 || guiFrames < 2)) || (EngineerGraphics.Reflections && (!engineerReflections || engineerReflections.MeanBrightness <= 0f)))
		{
			UnityEngine.Debug.LogError("IDLE render validation failed");
			Application.Quit(2);
			yield break;
		}
		List<KeyValuePair<string, double>> list = new List<KeyValuePair<string, double>>(peaks);
		list.Sort((KeyValuePair<string, double> a, KeyValuePair<string, double> b) => b.Value.CompareTo(a.Value));
		for (int num4 = 0; num4 < Math.Min(10, list.Count); num4++)
		{
			UnityEngine.Debug.Log("IDLE peak " + list[num4].Key + " " + Ms(list[num4].Value));
		}
		UnityEngine.Debug.Log("IDLE PASS presented=" + presented + " frames=" + frames.Count + " warmupMax=" + Ms(warmupMax) + " median=" + Ms(frames[frames.Count / 2]) + " p95=" + Ms(frames[(frames.Count - 1) * 95 / 100]) + " p99=" + Ms(frames[(frames.Count - 1) * 99 / 100]) + " max=" + Ms(frames[frames.Count - 1]) + " over45=" + frames.FindAll((double f) => f > 45.0).Count + " moved=" + Ms((player.transform.position - anchor).magnitude));
		if (RenderTexture.active == target)
		{
			RenderTexture.active = null;
		}
		RenderTexture.ReleaseTemporary(target);
		UnityEngine.Object.Destroy(pixel);
		Application.Quit(0);
	}
}
