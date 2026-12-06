using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldBirdAmbienceCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string label)
	{
		if (!pass)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("BIRDS OK " + label);
	}

	private static IEnumerator Load(GameRoot root, int map)
	{
		GameBootstrap.MapVariant = map;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 25f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying || root.LoadingWorld || !Camera.main) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && GameRoot.IsPlaying && !root.LoadingWorld && (bool)Camera.main, "world " + map + " loaded");
	}

	private static Vector3 ForestPoint()
	{
		FieldForestVisualInfo[] componentsInChildren = GameBootstrap.World.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true);
		Check(componentsInChildren.Length > 100, "actual forest tree data");
		Vector3 result = componentsInChildren[0].transform.position;
		int num = 0;
		FieldForestVisualInfo[] array = componentsInChildren;
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i].transform.position + Vector3.right * 2.5f + Vector3.up * 2f;
			int num2 = 0;
			FieldForestVisualInfo[] array2 = componentsInChildren;
			foreach (FieldForestVisualInfo fieldForestVisualInfo in array2)
			{
				if ((bool)fieldForestVisualInfo && fieldForestVisualInfo.gameObject.activeInHierarchy && !(fieldForestVisualInfo.VisualHeight < 2f))
				{
					Vector3 position = fieldForestVisualInfo.transform.position;
					float sqrMagnitude = new Vector2(position.x - vector.x, position.z - vector.z).sqrMagnitude;
					Vector3 vector2 = position + Vector3.up * Mathf.Clamp(fieldForestVisualInfo.VisualHeight * 0.64f, 2f, 12f);
					if (sqrMagnitude >= 64f && sqrMagnitude <= 1225f && (vector2 - vector).sqrMagnitude <= 2500f)
					{
						num2++;
					}
				}
			}
			if (num2 > num)
			{
				num = num2;
				result = vector;
			}
		}
		Check(num >= 3, "actual woodland density " + num);
		Debug.Log("BIRDS fixed QA forest point " + result);
		return result;
	}

	private static Camera CreateObserver()
	{
		Camera main = Camera.main;
		main.tag = "Untagged";
		AudioListener component = main.GetComponent<AudioListener>();
		if ((bool)component)
		{
			component.enabled = false;
		}
		GameObject gameObject = new GameObject("Forest ambience QA observer");
		gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: true);
		Vector3 vector = ForestPoint();
		gameObject.transform.position = vector;
		Camera camera = gameObject.AddComponent<Camera>();
		camera.CopyFrom(main);
		camera.cullingMask = 0;
		camera.depth = -100f;
		camera.tag = "MainCamera";
		gameObject.AddComponent<AudioListener>();
		gameObject.AddComponent<FieldBirdQAObserver>().Anchor = vector;
		gameObject.transform.position = vector;
		return camera;
	}

	private static IEnumerator WaitCall(FieldBirdAmbience birds)
	{
		AudioListener.pause = false;
		birds.Due();
		birds.Tick();
		float until = Time.realtimeSinceStartup + 9f;
		while (!birds.Voice.isPlaying && Time.realtimeSinceStartup < until)
		{
			FieldBirdQAObserver fieldBirdQAObserver = UnityEngine.Object.FindFirstObjectByType<FieldBirdQAObserver>();
			if ((bool)fieldBirdQAObserver)
			{
				fieldBirdQAObserver.transform.position = fieldBirdQAObserver.Anchor;
				Camera[] allCameras = Camera.allCameras;
				foreach (Camera camera in allCameras)
				{
					if (camera != fieldBirdQAObserver.GetComponent<Camera>() && camera.CompareTag("MainCamera"))
					{
						camera.tag = "Untagged";
					}
				}
				fieldBirdQAObserver.tag = "MainCamera";
			}
			birds.Tick();
			yield return null;
		}
		Debug.Log("BIRDS diagnostic playing=" + birds.Voice.isPlaying + " near=" + birds.Nearby + " loaded=" + birds.Available + " camera=" + (Camera.main ? Camera.main.transform.position : Vector3.zero).ToString() + " timeScale=" + Time.timeScale + " pause=" + AudioListener.pause + " volume=" + AudioListener.volume + " effects=" + UISettings.SfxVolume + " game=" + GameRoot.IsPlaying);
		Check(birds.Voice.isPlaying && birds.Nearby >= 3 && birds.Available == 10, "real forest has audible call and ten recordings");
	}

	public static IEnumerator Run(GameRoot root)
	{
		FieldBirdAmbience birds = root.GetComponent<FieldBirdAmbience>();
		Check((bool)birds && root.GetComponents<FieldBirdAmbience>().Length == 1, "single persistent ambience");
		Check(!birds.Voice.isPlaying, "silent in menu");
		Check(FieldBirdAmbience.ForestMap(0) && FieldBirdAmbience.ForestMap(1) && FieldBirdAmbience.ForestMap(7) && !FieldBirdAmbience.ForestMap(3) && !FieldBirdAmbience.ForestMap(4) && !FieldBirdAmbience.ForestMap(6), "only appropriate forest maps");
		Check(FieldBirdAmbience.DayGain(0f) > FieldBirdAmbience.DayGain(1f) * 10f && FieldBirdAmbience.Interval(1f, 0.5f) > FieldBirdAmbience.Interval(0f, 0.5f) * 3f, "night quieter and less frequent");
		float old = UISettings.SfxVolume;
		float global = AudioListener.volume;
		bool paused = AudioListener.pause;
		try
		{
			UISettings.SfxVolume = 1f;
			AudioListener.volume = 1f;
			IEnumerator stage = Load(root, 0);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			Camera cam = CreateObserver();
			Vector3 eye = cam.transform.position;
			AudioListener.pause = false;
			DayNight dayNight = UnityEngine.Object.FindFirstObjectByType<DayNight>();
			MethodInfo phase = typeof(DayNight).GetMethod("set_Night01", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			dayNight.enabled = false;
			phase.Invoke(null, new object[1] { 0f });
			stage = WaitCall(birds);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			AudioSource source = birds.Voice;
			float daytime = source.volume;
			AudioClip clip = source.clip;
			float[] array = new float[clip.samples];
			Check(clip.GetData(array, 0), "decoded recorded PCM");
			float num = 0f;
			float[] array2 = array;
			foreach (float num2 in array2)
			{
				num += num2 * num2;
			}
			Check(Mathf.Sqrt(num / (float)array.Length) > 0.015f && clip.length > 1f, "nonzero audio waveform");
			int previous = source.timeSamples;
			AudioListener[] array3 = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
			foreach (AudioListener audioListener in array3)
			{
				Debug.Log("BIRDS listener " + audioListener.name + " active=" + audioListener.isActiveAndEnabled + " position=" + audioListener.transform.position);
			}
			Check(Vector3.Distance(cam.transform.position, source.transform.position) <= 51f, "bird source near actual forest camera");
			Debug.Log("BIRDS voice distance=" + Vector3.Distance(cam.transform.position, source.transform.position) + " virtual=" + source.isVirtual + " vol=" + source.volume + " pitch=" + source.pitch + " samples=" + previous + " focus=" + Application.isFocused);
			AudioSource[] array4 = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
			List<AudioSource> muted = new List<AudioSource>();
			AudioSource[] array5 = array4;
			foreach (AudioSource audioSource in array5)
			{
				if (audioSource != source && !audioSource.mute)
				{
					audioSource.mute = true;
					muted.Add(audioSource);
				}
			}
			float[] output = new float[512];
			float peak = 0f;
			float mixed = 0f;
			float deadline = Time.realtimeSinceStartup + 0.6f;
			while (Time.realtimeSinceStartup < deadline)
			{
				source.GetOutputData(output, 0);
				float num3 = 0f;
				array2 = output;
				foreach (float num4 in array2)
				{
					num3 += num4 * num4;
				}
				peak = Mathf.Max(peak, Mathf.Sqrt(num3 / (float)output.Length));
				AudioListener.GetOutputData(output, 0);
				num3 = 0f;
				array2 = output;
				foreach (float num5 in array2)
				{
					num3 += num5 * num5;
				}
				mixed = Mathf.Max(mixed, Mathf.Sqrt(num3 / (float)output.Length));
				yield return null;
			}
			foreach (AudioSource item in muted)
			{
				if ((bool)item)
				{
					item.mute = false;
				}
			}
			Debug.Log("BIRDS sampled PCM source=" + peak + " isolated mix=" + mixed + " timeSamples=" + source.timeSamples + " virtual=" + source.isVirtual);
			Check(peak > 1E-05f || mixed > 1E-05f, "actual bird source or isolated audio mix produced PCM RMS");
			Check(source.isPlaying && source.timeSamples != previous, "source advances");
			phase.Invoke(null, new object[1] { 1f });
			birds.Tick();
			Check(source.volume < daytime * 0.1f, "actual night source quieter");
			phase.Invoke(null, new object[1] { 0f });
			birds.Tick();
			UISettings.SfxVolume = 0f;
			birds.Tick();
			Check(!source.isPlaying, "effects mute stops sound");
			UISettings.SfxVolume = 0.35f;
			stage = WaitCall(birds);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			Check(source.volume < daytime * 0.4f && source.volume > daytime * 0.3f, "effects slider scales call");
			AudioClip before = source.clip;
			UISettings.SfxVolume = 0f;
			birds.Tick();
			UISettings.SfxVolume = 1f;
			stage = WaitCall(birds);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			Check(source.clip != before, "successive calls vary clip");
			cam.transform.position = eye + new Vector3(0f, 0f, 5000f);
			birds.Due();
			birds.Tick();
			Check(!source.isPlaying && birds.Nearby == 0, "no bird calls in open zone far from trees");
			cam.transform.position = eye;
			birds.Due();
			birds.Tick();
			AudioListener.volume = 0f;
			birds.Tick();
			Check(!source.isPlaying, "master mute respected");
			AudioListener.volume = 1f;
			stage = WaitCall(birds);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			root.ExitToMenu();
			yield return null;
			birds.Tick();
			Check(!source.isPlaying, "menu stops ambience");
			stage = Load(root, 3);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			birds.Due();
			birds.Tick();
			Check(!source.isPlaying && birds.Nearby == 0, "desert silent");
			root.ExitToMenu();
			yield return null;
			stage = Load(root, 0);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			CreateObserver();
			AudioListener.pause = false;
			stage = WaitCall(birds);
			while (stage.MoveNext())
			{
				yield return stage.Current;
			}
			Check(root.GetComponents<FieldBirdAmbience>().Length == 1 && birds.Voice == source, "reload reuses single source");
			root.ExitToMenu();
			yield return null;
		}
		finally
		{
			UISettings.SfxVolume = old;
			AudioListener.volume = global;
			AudioListener.pause = paused;
		}
		Check(UISettings.SfxVolume == old && AudioListener.volume == global, "settings restored");
	}
}
