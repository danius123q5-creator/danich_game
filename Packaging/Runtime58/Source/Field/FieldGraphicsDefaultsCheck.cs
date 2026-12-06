using System;
using UnityEngine;

public static class FieldGraphicsDefaultsCheck
{
	private static void Check(bool ok, string msg)
	{
		if (!ok)
		{
			throw new InvalidOperationException(msg);
		}
		Debug.Log("BASIC GRAPHICS QA " + msg);
	}

	public static void Run()
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated fresh profile");
		EngineerGraphics.Load();
		Check(!Krasota.Ultra && EngineerGraphics.TextureLimit == 0 && EngineerGraphics.Reflections && EngineerGraphics.ReflectionSize == 128 && Mathf.Abs(EngineerGraphics.Shadows - 115f) < 0.01f, "clean profile ordinary full textures, real 128 reflection, 115m shadows");
		EngineerGraphics.Preset(ultra: false);
		Check(!Krasota.Ultra && EngineerGraphics.RenderScale == 1f && EngineerGraphics.AA == 2 && EngineerGraphics.TextureLimit == 0 && EngineerGraphics.Reflections && EngineerGraphics.ReflectionSize == 128 && Mathf.Abs(EngineerGraphics.Shadows - 115f) < 0.01f, "ordinary preset remains native scale, full textures and real reflections");
		Check(FieldCinematography.BasicShadowResolution(2048) == 4096, "ordinary sharp shadows 4096");
		EngineerGraphics.Preset(ultra: true);
		Check(Krasota.Ultra && EngineerGraphics.RenderScale > 1f && EngineerGraphics.AA == 8 && EngineerGraphics.ReflectionSize == 512, "Ultra still offers expensive extra quality");
		PlayerPrefs.SetFloat("ze_shadows", 42f);
		PlayerPrefs.SetInt("ze_texture", 1);
		PlayerPrefs.SetInt("ze_reflections", 0);
		EngineerGraphics.Loaded = false;
		EngineerGraphics.Load();
		Check(Mathf.Abs(EngineerGraphics.Shadows - 42f) < 0.01f && EngineerGraphics.TextureLimit == 1 && !EngineerGraphics.Reflections, "custom saved settings preserved");
	}
}
