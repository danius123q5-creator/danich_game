using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class VisualFx
{
	public static void Apply(Transform worldParent, Light sun)
	{
		StyleLight(sun);
		SetupSunsetSky(sun);
		CreateGlobalVolume(worldParent);
	}

	private static void SetupSunsetSky(Light sun)
	{
		Texture2D texture2D = Resources.Load<Texture2D>("game_sky");
		Shader shader = Shader.Find("Skybox/Panoramic");
		Shader shader2 = Shader.Find("Skybox/Procedural");
		if (shader2 != null)
		{
			Material material = new Material(shader2);
			if (material.HasProperty("_SkyTint"))
			{
				material.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.9f));
			}
			if (material.HasProperty("_GroundColor"))
			{
				material.SetColor("_GroundColor", new Color(0.35f, 0.4f, 0.45f));
			}
			if (material.HasProperty("_AtmosphereThickness"))
			{
				material.SetFloat("_AtmosphereThickness", 1f);
			}
			if (material.HasProperty("_Exposure"))
			{
				material.SetFloat("_Exposure", 1.25f);
			}
			RenderSettings.skybox = material;
		}
		RenderSettings.sun = sun;
		if (sun != null)
		{
			sun.color = new Color(1f, 0.97f, 0.9f);
			sun.intensity = 1.25f;
			sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
		}
		RenderSettings.ambientMode = AmbientMode.Flat;
		RenderSettings.ambientLight = new Color(0.5f, 0.54f, 0.6f);
		RenderSettings.fog = true;
		RenderSettings.fogMode = FogMode.ExponentialSquared;
		RenderSettings.fogColor = new Color(0.66f, 0.74f, 0.86f);
		RenderSettings.fogDensity = 0.006f;
		DynamicGI.UpdateEnvironment();
	}

	private static void StyleLight(Light sun)
	{
		if (!(sun == null))
		{
			sun.shadows = LightShadows.Soft;
			sun.shadowStrength = 0.65f;
			sun.shadowNormalBias = 0.4f;
		}
	}

	private static void CreateGlobalVolume(Transform parent)
	{
		GameObject gameObject = new GameObject("PostFX Volume");
		if (parent != null)
		{
			gameObject.transform.SetParent(parent);
		}
		Volume volume = gameObject.AddComponent<Volume>();
		volume.isGlobal = true;
		volume.priority = 10f;
		VolumeProfile volumeProfile = (volume.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>());
		Bloom bloom = volumeProfile.Add<Bloom>(overrides: true);
		bloom.intensity.Override(1.1f);
		bloom.threshold.Override(0.9f);
		bloom.scatter.Override(0.7f);
		volumeProfile.Add<Tonemapping>(overrides: true).mode.Override(TonemappingMode.ACES);
		ColorAdjustments colorAdjustments = volumeProfile.Add<ColorAdjustments>(overrides: true);
		colorAdjustments.contrast.Override(12f);
		colorAdjustments.saturation.Override(20f);
		colorAdjustments.postExposure.Override(0.1f);
		Vignette vignette = volumeProfile.Add<Vignette>(overrides: true);
		vignette.intensity.Override(0.28f);
		vignette.smoothness.Override(0.45f);
	}

	public static void EnablePostFx(Camera cam)
	{
		if (cam == null)
		{
			return;
		}
		if (GraphicsSettings.currentRenderPipeline == null)
		{
			BuiltinUltraCamera.Attach(cam);
			return;
		}
		UniversalAdditionalCameraData universalAdditionalCameraData = cam.GetUniversalAdditionalCameraData();
		if (!(universalAdditionalCameraData == null))
		{
			universalAdditionalCameraData.renderPostProcessing = true;
			universalAdditionalCameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			universalAdditionalCameraData.antialiasingQuality = AntialiasingQuality.Medium;
		}
	}
}
