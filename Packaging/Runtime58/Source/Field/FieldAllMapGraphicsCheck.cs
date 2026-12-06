using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class FieldAllMapGraphicsCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string label)
	{
		if (!pass)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("ALL GRAPHICS " + label);
	}

	private static Vector3 Ground(Renderer terrain, Vector3 near)
	{
		Collider component = terrain.GetComponent<Collider>();
		if ((bool)component && component.Raycast(new Ray(near + Vector3.up * 180f, Vector3.down), out var hitInfo, 360f))
		{
			return hitInfo.point;
		}
		return near;
	}

	private static float GroundBrightness(string label)
	{
		Texture2D texture2D = new Texture2D(2, 2);
		try
		{
			texture2D.LoadImage(File.ReadAllBytes(Path.Combine(PlayerPrefs.IsolatedDirectory(), label + ".jpg")));
			float num = 0f;
			int num2 = 0;
			for (int i = 110; i < 330; i += 9)
			{
				for (int j = 450; j < 1150; j += 9)
				{
					num += texture2D.GetPixel(j, i).grayscale;
					num2++;
				}
			}
			return num / (float)num2;
		}
		finally
		{
			UnityEngine.Object.Destroy(texture2D);
		}
	}

	private static void DefensePhoto(int map, GameRoot root)
	{
		Renderer component = GameBootstrap.World.Find("Terrain").GetComponent<Renderer>();
		PlayerController playerController = PlayerController.All[0];
		Vector3 vector = Ground(component, playerController.transform.position + new Vector3(9f, 0f, 9f));
		DayNight dayNight = UnityEngine.Object.FindFirstObjectByType<DayNight>();
		MethodInfo method = typeof(DayNight).GetMethod("Apply", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo method2 = typeof(DayNight).GetMethod("set_Night01", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		bool enabled = dayNight.enabled;
		dayNight.enabled = false;
		try
		{
			int num = 0;
			float[] array = new float[3];
			float[] array2 = new float[3] { 0f, 1f, 0f };
			foreach (float num2 in array2)
			{
				method2.Invoke(null, new object[1] { num2 });
				method.Invoke(dayNight, new object[1] { num2 });
				string text = "map-" + map + "-" + num switch
				{
					1 => "night", 
					0 => "day", 
					_ => "dawn", 
				};
				FieldCameraCheck.Photo(text, vector + new Vector3(0f, 4f, -8f), vector + new Vector3(0f, 1f, 14f));
				array[num++] = GroundBrightness(text);
			}
			Debug.Log("ALL GRAPHICS map " + map + " day=" + array[0] + " night=" + array[1] + " dawn=" + array[2]);
			Check(array[1] < array[0] * 0.78f && Mathf.Abs(array[0] - array[2]) < 0.04f, "map " + map + " night and dawn");
		}
		finally
		{
			dayNight.enabled = enabled;
		}
		Material sharedMaterial = component.sharedMaterial;
		Check((bool)sharedMaterial && (bool)sharedMaterial.mainTexture, "map " + map + " ground texture=" + sharedMaterial.mainTexture.name + " scale=" + sharedMaterial.mainTextureScale);
	}

	public static IEnumerator Defense(GameRoot root)
	{
		for (int map = 0; map < 8; map++)
		{
			GameBootstrap.MapVariant = map;
			GameRoot.Sandbox = true;
			typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
			float until = Time.realtimeSinceStartup + 20f;
			while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < until)
			{
				yield return null;
			}
			Check((bool)GameBootstrap.World && (bool)Camera.main && PlayerController.All.Count > 0, "map " + map + " ready");
			EngineerGraphics.Preset(ultra: false);
			EngineerGraphics.Reflections = true;
			EngineerGraphics.Apply();
			yield return new WaitForSecondsRealtime(1.2f);
			DefensePhoto(map, root);
			root.ExitToMenu();
			yield return null;
			yield return null;
		}
	}

	public static IEnumerator Other(GameRoot root)
	{
		string[] array = new string[5] { "tutorial", "sandbox", "hardcore", "infinite", "zvz" };
		string[] array2 = array;
		foreach (string mode in array2)
		{
			GameBootstrap.MapVariant = 0;
			GameRoot.Sandbox = mode == "sandbox";
			GameRoot.Hardcore = mode == "hardcore";
			GameRoot.Infinite = mode == "infinite";
			if (mode == "tutorial")
			{
				typeof(GameRoot).GetMethod("StartTutorial", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, null);
			}
			else if (mode == "zvz")
			{
				typeof(GameRoot).GetMethod("StartZvZ", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { 0 });
			}
			else
			{
				typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
			}
			float until = Time.realtimeSinceStartup + 20f;
			while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < until)
			{
				yield return null;
			}
			Check((bool)GameBootstrap.World && (bool)Camera.main && PlayerController.All.Count > 0, "mode " + mode + " ready");
			EngineerGraphics.Preset(ultra: false);
			EngineerGraphics.Reflections = true;
			EngineerGraphics.Apply();
			yield return new WaitForSecondsRealtime(1.2f);
			Renderer component = GameBootstrap.World.Find("Terrain").GetComponent<Renderer>();
			PlayerController playerController = PlayerController.All[0];
			Vector3 vector = Ground(component, playerController.transform.position + new Vector3(9f, 0f, 9f));
			FieldCameraCheck.Photo("mode-" + mode, vector + new Vector3(-4f, 6f, -12f), vector + new Vector3(0f, 2f, 8f));
			Check((bool)component.sharedMaterial && (bool)component.sharedMaterial.mainTexture, "mode " + mode + " terrain present");
			root.ExitToMenu();
			yield return null;
			yield return null;
		}
	}


}
