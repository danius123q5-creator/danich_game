using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class Krasota
{
	public const string Klyuch = "krasota_on";

	public const string UltraKlyuch = "ultra_graphics_on";

	private static Volume tom;

	private static bool primeneno;

	private static int bylMsaa = -1;

	private static int bylShadowRes = -1;

	private static int bylCascades = -1;

	private static float bylShadowDist = -1f;

	private static float bylRenderScale = -1f;

	public static bool Vklyuchena
	{
		get
		{
			return PlayerPrefs.GetInt("krasota_on") == 1;
		}
		set
		{
			PlayerPrefs.SetInt("krasota_on", value ? 1 : 0);
			PlayerPrefs.Save();
			Primenit(value);
		}
	}

	public static bool Ultra
	{
		get
		{
			return PlayerPrefs.GetInt("ultra_graphics_on") == 1;
		}
		set
		{
			PlayerPrefs.SetInt("ultra_graphics_on", value ? 1 : 0);
			if (value)
			{
				PlayerPrefs.SetInt("krasota_on", 1);
			}
			PlayerPrefs.Save();
			Primenit(Vklyuchena);
			if (value)
			{
				EngineerGraphics.LegacyUltraSelected();
			}
		}
	}

	private static UniversalRenderPipelineAsset Asset => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Start()
	{
		Primenit(Vklyuchena);
	}

	public static void Primenit(bool vkl)
	{
		UniversalRenderPipelineAsset asset = Asset;
		if (asset == null)
		{
			BuiltinUltraCamera.ApplyQuality(vkl, Ultra);
			primeneno = vkl;
			return;
		}
		if (vkl && !primeneno)
		{
			bylMsaa = asset.msaaSampleCount;
			bylShadowRes = asset.mainLightShadowmapResolution;
			bylCascades = asset.shadowCascadeCount;
			bylShadowDist = asset.shadowDistance;
			bylRenderScale = asset.renderScale;
		}
		if (vkl)
		{
			asset.msaaSampleCount = 8;
			asset.mainLightShadowmapResolution = (Ultra ? 8192 : 4096);
			asset.shadowCascadeCount = 4;
			asset.shadowDistance = (Ultra ? 260f : 150f);
			asset.renderScale = (Ultra ? 1.75f : 1.35f);
			CityVisualProfile.Apply(Ultra);
			SobratTom(Ultra);
		}
		else if (primeneno)
		{
			if (bylMsaa > 0)
			{
				asset.msaaSampleCount = bylMsaa;
			}
			if (bylShadowRes > 0)
			{
				asset.mainLightShadowmapResolution = bylShadowRes;
			}
			if (bylCascades > 0)
			{
				asset.shadowCascadeCount = bylCascades;
			}
			if (bylShadowDist > 0f)
			{
				asset.shadowDistance = bylShadowDist;
			}
			if (bylRenderScale > 0f)
			{
				asset.renderScale = bylRenderScale;
			}
			if (tom != null)
			{
				tom.enabled = false;
			}
			CityVisualProfile.Restore();
		}
		primeneno = vkl;
	}

	private static void SobratTom(bool ultra)
	{
		if (tom != null)
		{
			tom.enabled = false;
			UnityEngine.Object.Destroy(tom.gameObject);
			tom = null;
		}
		GameObject gameObject = new GameObject("КрасотаТом");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		gameObject.hideFlags = HideFlags.HideInHierarchy;
		tom = gameObject.AddComponent<Volume>();
		tom.isGlobal = true;
		tom.priority = 100f;
		VolumeProfile volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
		tom.sharedProfile = volumeProfile;
		Tonemapping tonemapping = volumeProfile.Add<Tonemapping>(overrides: true);
		tonemapping.mode.overrideState = true;
		tonemapping.mode.value = TonemappingMode.ACES;
		Bloom bloom = volumeProfile.Add<Bloom>(overrides: true);
		bloom.intensity.overrideState = true;
		bloom.intensity.value = (ultra ? 0.8f : 0.55f);
		bloom.threshold.overrideState = true;
		bloom.threshold.value = 1.1f;
		bloom.scatter.overrideState = true;
		bloom.scatter.value = 0.72f;
		bloom.highQualityFiltering.overrideState = true;
		bloom.highQualityFiltering.value = true;
		ColorAdjustments colorAdjustments = volumeProfile.Add<ColorAdjustments>(overrides: true);
		colorAdjustments.postExposure.overrideState = true;
		colorAdjustments.postExposure.value = 0.25f;
		colorAdjustments.contrast.overrideState = true;
		colorAdjustments.contrast.value = (ultra ? 18f : 12f);
		colorAdjustments.saturation.overrideState = true;
		colorAdjustments.saturation.value = (ultra ? 14f : 10f);
		Vignette vignette = volumeProfile.Add<Vignette>(overrides: true);
		vignette.intensity.overrideState = true;
		vignette.intensity.value = 0.22f;
		vignette.smoothness.overrideState = true;
		vignette.smoothness.value = 0.4f;
		try
		{
			Type type = Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceLensFlare, Unity.RenderPipelines.Universal.Runtime");
			if (type != null)
			{
				volumeProfile.Add(type, overrides: true);
			}
		}
		catch
		{
		}
	}
}
