using System;
using System.Collections;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public static class FieldFrameTiming
{
	private static Transform world;

	private static Light sun;

	private static Camera[] current = new Camera[8];

	private static Camera[] previous = new Camera[8];

	private static int previousCount = -1;

	private static float nextLog;

	private static bool nativeOutput;

	public static void ReadCameraSettings()
	{
		nativeOutput = !Krasota.Vklyuchena && !Krasota.Ultra && Mathf.Approximately(EngineerGraphics.RenderScale, 1f);
	}

	public static bool UseNativeOutput()
	{
		return nativeOutput;
	}

	public static IEnumerator ReadReflection(RenderTexture source, Texture2D pixels)
	{
		if (SystemInfo.supportsAsyncGPUReadback)
		{
			AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(source, 0, TextureFormat.RGBA32);
			while (!request.done)
			{
				yield return null;
			}
			if (!request.hasError)
			{
				pixels.LoadRawTextureData(request.GetData<byte>());
				yield break;
			}
		}
		RenderTexture active = RenderTexture.active;
		try
		{
			RenderTexture.active = source;
			pixels.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0, recalculateMipMaps: false);
		}
		finally
		{
			RenderTexture.active = active;
		}
	}

	public static float CopyReflectionFace(Texture2D pixels, Cubemap cube, int face)
	{
		NativeArray<Color32> pixelData = pixels.GetPixelData<Color32>(0);
		cube.SetPixelData(pixelData, 0, (CubemapFace)face);
		float num = 0f;
		int num2 = 0;
		for (int i = 0; i < pixelData.Length; i += 127)
		{
			num += ((Color)pixelData[i]).grayscale;
			num2++;
		}
		return num / (float)num2;
	}

	public static byte[] CaptureThumbnail()
	{
		RenderTexture temporary = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
		RenderTexture active = RenderTexture.active;
		RenderTexture renderTexture = null;
		Texture2D texture2D = null;
		try
		{
			ScreenCapture.CaptureScreenshotIntoRenderTexture(temporary);
			renderTexture = RenderTexture.GetTemporary(320, 180, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(temporary, renderTexture);
			RenderTexture.active = renderTexture;
			texture2D = new Texture2D(320, 180, TextureFormat.RGB24, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, 320f, 180f), 0, 0, recalculateMipMaps: false);
			return texture2D.EncodeToPNG();
		}
		finally
		{
			RenderTexture.active = active;
			if ((bool)texture2D)
			{
				UnityEngine.Object.Destroy(texture2D);
			}
			if ((bool)renderTexture)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
			RenderTexture.ReleaseTemporary(temporary);
		}
	}

	public static bool IsIsolatedCheck()
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		if (Array.IndexOf(commandLineArgs, "-ui-carousel") >= 0 && Array.IndexOf(commandLineArgs, "-ui-test") >= 0)
			return PlayerPrefs.IsolatedDirectory() != null;
		if (Array.IndexOf(commandLineArgs,"-fuel-grid-check")>=0 || Array.IndexOf(commandLineArgs, "-field572-check") >= 0 || Array.IndexOf(commandLineArgs, "-idle-save-check") >= 0)
		{
			return PlayerPrefs.IsolatedDirectory() != null;
		}
		return false;
	}

	public static void RequestDepth(Camera camera)
	{
		if (Krasota.Ultra && (camera.depthTextureMode & DepthTextureMode.Depth) == 0)
		{
			camera.depthTextureMode |= DepthTextureMode.Depth;
		}
	}

	public static void RefreshCameras()
	{
		int allCamerasCount = Camera.allCamerasCount;
		if (current.Length < allCamerasCount)
		{
			Array.Resize(ref current, allCamerasCount);
		}
		allCamerasCount = Camera.GetAllCameras(current);
		bool flag = allCamerasCount != previousCount || world != GameBootstrap.World || sun != GameBootstrap.SunLight;
		int num = 0;
		while (!flag && num < allCamerasCount)
		{
			flag = current[num] != previous[num];
			num++;
		}
		if (flag)
		{
			Camera[] array = previous;
			previous = current;
			current = array;
			previousCount = allCamerasCount;
			world = GameBootstrap.World;
			sun = GameBootstrap.SunLight;
			EngineerGraphics.Apply();
		}
	}

	public static string LogPath(string normalPath)
	{
		string text = PlayerPrefs.IsolatedDirectory();
		string text2 = ((text == null) ? normalPath : Path.Combine(text, "hitch_log.txt"));
		try
		{
			FileInfo fileInfo = new FileInfo(text2);
			if (fileInfo.Exists && fileInfo.Length >= 2000000)
			{
				fileInfo.MoveTo(Path.Combine(fileInfo.DirectoryName, "hitch-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff") + ".txt"));
			}
		}
		catch (IOException)
		{
		}
		catch (UnauthorizedAccessException)
		{
		}
		return text2;
	}

	public static bool RecordFrame()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup < nextLog)
		{
			return false;
		}
		nextLog = realtimeSinceStartup + 0.5f;
		return true;
	}
}
