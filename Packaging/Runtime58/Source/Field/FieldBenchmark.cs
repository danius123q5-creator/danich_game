using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

public sealed class FieldBenchmark : MonoBehaviour
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private IEnumerator Start()
	{
		IEnumerator run = Run();
		while (true)
		{
			object current;
			try
			{
				if (!run.MoveNext())
				{
					break;
				}
				current = run.Current;
				goto IL_0071;
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogError("FOREST FAIL " + ex);
				Application.Quit(3);
				yield break;
			}
			IL_0071:
			yield return current;
		}
		UnityEngine.Debug.Log("FOREST PASS");
		Application.Quit(0);
	}

	private static string Ms(double value)
	{
		return value.ToString("F2", CultureInfo.InvariantCulture);
	}

	private static void SaveView(RenderTexture target, string path)
	{
		RenderTexture active = RenderTexture.active;
		RenderTexture.active = target;
		Texture2D texture2D = new Texture2D(target.width, target.height, TextureFormat.RGB24, mipChain: false);
		try
		{
			texture2D.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
			File.WriteAllBytes(path, texture2D.EncodeToJPG(89));
		}
		finally
		{
			UnityEngine.Object.Destroy(texture2D);
			RenderTexture.active = active;
		}
	}

	private IEnumerator Run()
	{
		yield return null;
		UnityEngine.Random.InitState(573);
		GameRoot.Sandbox = true;
		GameBootstrap.MapVariant = 0;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(GetComponent<GameRoot>(), new object[1] { false });
		double limit = Time.realtimeSinceStartupAsDouble + 90.0;
		while ((!GameRoot.IsPlaying || PlayerController.All.Count == 0 || !Camera.main) && Time.realtimeSinceStartupAsDouble < limit)
		{
			yield return null;
		}
		if (!GameRoot.IsPlaying || !Camera.main || GameBootstrap.Maps[0].trees != 950)
		{
			throw new Exception("Forest did not load");
		}
		PlayerController player = PlayerController.All[0];
		Camera camera = Camera.main;
		Vector3 ground = player.transform.position + player.transform.forward * 23f;
		ground.y = GameBootstrap.Hill(ground.x, ground.z);
		Buildable tower = Buildable.Create(23, ground, Quaternion.identity, player).GetComponent<Buildable>();
		tower.LoadState(1, 600f, 0);
		Buildable.Create(57, ground + Vector3.right * 8f, Quaternion.identity, player).GetComponent<Buildable>().LoadState(1, 600f, 0);
		yield return new WaitForSecondsRealtime(4f);
		Time.timeScale = 0f;
		QualitySettings.vSyncCount = 0;
		Application.targetFrameRate = -1;
		camera.transform.LookAt(ground + Vector3.up * 4f);
		Camera view = new GameObject("Forest benchmark camera").AddComponent<Camera>();
		view.CopyFrom(camera);
		view.enabled = false;
		view.aspect = 1.7777778f;
		view.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
		RenderTexture target = (view.targetTexture = RenderTexture.GetTemporary(1280, 720, 24));
		Texture2D probe = new Texture2D(1, 1, TextureFormat.RGB24, mipChain: false);
		List<double> frames = new List<double>();
		FieldScene scene = GetComponent<FieldScene>();
		PropertyInfo counter = typeof(FieldScene).GetProperty("Inspected");
		int initial = ((!(counter == null)) ? ((int)counter.GetValue(scene, null)) : 0);
		double previous = Time.realtimeSinceStartupAsDouble;
		double start = previous;
		while (previous - start < 10.0 || frames.Count < 60)
		{
			view.Render();
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = target;
			probe.ReadPixels(new Rect(640f, 360f, 1f, 1f), 0, 0, recalculateMipMaps: false);
			RenderTexture.active = active;
			yield return null;
			double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
			frames.Add((realtimeSinceStartupAsDouble - previous) * 1000.0);
			previous = realtimeSinceStartupAsDouble;
		}
		frames.Sort();
		if (counter != null)
		{
			UnityEngine.Debug.Log("FOREST inspected_renderers=" + ((int)counter.GetValue(scene, null) - initial));
		}
		UnityEngine.Debug.Log("FOREST frames=" + frames.Count + " median_ms=" + Ms(frames[frames.Count / 2]) + " p95_ms=" + Ms(frames[(frames.Count - 1) * 95 / 100]) + " max_ms=" + Ms(frames[frames.Count - 1]));
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		int num = Array.IndexOf(commandLineArgs, "-gallery");
		if (num >= 0 && num + 1 < commandLineArgs.Length)
		{
			Directory.CreateDirectory(commandLineArgs[num + 1]);
			SaveView(target, Path.Combine(commandLineArgs[num + 1], "forest-defense.jpg"));
			Bounds local = tower.GetComponent<FieldBounds>().local;
			Vector3 vector = tower.transform.TransformPoint(local.center + Vector3.up * (local.extents.y * 0.86f));
			view.transform.position = vector + Vector3.forward * 3f;
			view.transform.LookAt(player.transform.position + Vector3.up * 2f);
			view.Render();
			SaveView(target, Path.Combine(commandLineArgs[num + 1], "watchtower-view.jpg"));
		}
		view.targetTexture = null;
		RenderTexture.ReleaseTemporary(target);
		UnityEngine.Object.Destroy(probe);
		UnityEngine.Object.Destroy(view.gameObject);
		GameObject cluster = new GameObject("Blast benchmark");
		cluster.transform.position = new Vector3(2000f, 100f, 2000f);
		for (int i = 0; i < 96; i++)
		{
			GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
			obj.transform.SetParent(cluster.transform, worldPositionStays: false);
			obj.transform.localPosition = Quaternion.Euler(0f, (float)i * 360f / 96f, 0f) * Vector3.forward * 12f;
			obj.transform.localScale = new Vector3(1.5f, 3f, 1.5f);
		}
		FieldGeometry.Scenery(cluster);
		yield return null;
		Physics.SyncTransforms();
		Stopwatch stopwatch = Stopwatch.StartNew();
		FieldGeometry.Blast(cluster.transform.position, 12f);
		stopwatch.Stop();
		UnityEngine.Debug.Log("FOREST blast_dispatch_ms=" + Ms(stopwatch.Elapsed.TotalMilliseconds));
		MeshFilter[] filters = cluster.GetComponentsInChildren<MeshFilter>();
		int drainFrames = 0;
		int num2;
		do
		{
			yield return null;
			drainFrames++;
			num2 = 0;
			MeshFilter[] array = filters;
			foreach (MeshFilter meshFilter in array)
			{
				if (!meshFilter.sharedMesh || meshFilter.sharedMesh.name == "Damaged surface")
				{
					num2++;
				}
			}
		}
		while (num2 < 96 && drainFrames < 600);
		if (num2 != 96)
		{
			throw new Exception("Missing blast damage: " + num2 + "/96");
		}
		UnityEngine.Debug.Log("FOREST damaged=" + num2 + " drain_frames=" + drainFrames);
		Time.timeScale = 1f;
		UnityEngine.Object.Destroy(cluster);
	}
}
