using System;
using System.IO;
using System.Linq;
using UnityEngine;

public static class ZombieArtRuntime
{
	private static Texture2D[] art = new Texture2D[4];

	private static bool[] tried = new bool[4];

	public static Texture2D Palette(Texture2D fallback, int visualKey)
	{
		int num = Math.Abs(visualKey % 4);
		if ((bool)art[num])
		{
			return art[num];
		}
		if (tried[num])
		{
			return fallback;
		}
		tried[num] = true;
		try
		{
			string path = Path.Combine(Application.streamingAssetsPath, "EngineerZombieVisuals", "zombie-palette-" + num + ".png");
			if (!File.Exists(path))
			{
				return fallback;
			}
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
			if (!texture2D.LoadImage(File.ReadAllBytes(path), markNonReadable: false))
			{
				UnityEngine.Object.Destroy(texture2D);
				return fallback;
			}
			texture2D.name = "Zombie visual art palette " + num;
			texture2D.wrapMode = ((!fallback) ? TextureWrapMode.Clamp : fallback.wrapMode);
			texture2D.filterMode = FilterMode.Trilinear;
			art[num] = texture2D;
			Debug.Log("ZOMBIE ART PALETTE LOADED " + num + " " + texture2D.width + "x" + texture2D.height);
			return texture2D;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Zombie art palette fallback: " + ex.Message);
			return fallback;
		}
	}

	public static void StartArtDisplay()
	{
		if (Environment.GetCommandLineArgs().Contains("-ze-zombie-art-display"))
		{
			new GameObject("ISOLATED ZOMBIE ART DISPLAY ONLY").AddComponent<ZombieArtDisplay>();
		}
	}
}
