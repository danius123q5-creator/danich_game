using System;
using UnityEngine;

public static class FieldVisualPost
{
	private static Material blend;

	private static readonly bool Disabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-qa-original-ultra-grade") >= 0;

	public static void Present(Texture source, RenderTexture destination, Material original)
	{
		if (Disabled || FieldCinematography.LegacyLight || !Krasota.Ultra || DayNight.Thermal)
		{
			Graphics.Blit(source, destination, original);
			return;
		}
		if (!blend)
		{
			Shader shader = Shader.Find("Sprites/Default");
			if ((bool)shader && shader.isSupported)
			{
				blend = new Material(shader)
				{
					name = "Balanced cinematic compositing",
					color = new Color(1f, 1f, 1f, 0.4f)
				};
			}
		}
		if (!blend)
		{
			Graphics.Blit(source, destination, original);
			return;
		}
		int width = (destination ? destination.width : Screen.width);
		int height = (destination ? destination.height : Screen.height);
		RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
		try
		{
			original.SetFloat("_Ultra", 0.55f);
			Graphics.Blit(source, temporary, original);
			Graphics.Blit(source, destination);
			Graphics.Blit(temporary, destination, blend);
		}
		finally
		{
			RenderTexture.ReleaseTemporary(temporary);
		}
	}
}
