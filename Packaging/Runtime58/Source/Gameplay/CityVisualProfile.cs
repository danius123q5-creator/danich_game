using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CityVisualProfile
{
	private struct CameraState
	{
		public bool hdr;

		public bool msaa;

		public bool post;

		public float farClip;

		public AntialiasingMode antialiasing;
	}

	private static bool captured;

	private static AnisotropicFiltering anisotropic;

	private static float lodBias;

	private static float shadowDistance;

	private static float fogDensity;

	private static int maximumLod;

	private static int shadowCascades;

	private static bool reflections;

	private static bool fog;

	private static AmbientMode ambientMode;

	private static Color ambientSky;

	private static Color ambientEquator;

	private static Color ambientGround;

	private static Color fogColor;

	private static readonly Dictionary<Camera, CameraState> cameras = new Dictionary<Camera, CameraState>();

	public static void Apply(bool ultra = false)
	{
		if (!captured)
		{
			Capture();
		}
		QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
		QualitySettings.lodBias = (ultra ? 3.5f : 2.2f);
		QualitySettings.maximumLODLevel = 0;
		QualitySettings.shadowDistance = (ultra ? 280f : 180f);
		QualitySettings.shadowCascades = 4;
		QualitySettings.realtimeReflectionProbes = true;
		RenderSettings.ambientMode = AmbientMode.Trilight;
		RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
		RenderSettings.ambientEquatorColor = new Color(0.44f, 0.49f, 0.52f);
		RenderSettings.ambientGroundColor = new Color(0.19f, 0.22f, 0.2f);
		RenderSettings.fog = true;
		RenderSettings.fogMode = FogMode.ExponentialSquared;
		RenderSettings.fogColor = new Color(0.64f, 0.73f, 0.82f);
		RenderSettings.fogDensity = 0.0024f;
		Camera[] array = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
		foreach (Camera camera in array)
		{
			if (!cameras.ContainsKey(camera))
			{
				CameraState value = new CameraState
				{
					hdr = camera.allowHDR,
					msaa = camera.allowMSAA,
					farClip = camera.farClipPlane
				};
				if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var component))
				{
					value.post = component.renderPostProcessing;
					value.antialiasing = component.antialiasing;
				}
				cameras[camera] = value;
			}
			camera.allowHDR = true;
			camera.allowMSAA = true;
			camera.farClipPlane = Mathf.Max(camera.farClipPlane, ultra ? 1000f : 600f);
			if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var component2))
			{
				component2.renderPostProcessing = true;
				component2.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			}
		}
	}

	public static void Restore()
	{
		if (!captured)
		{
			return;
		}
		QualitySettings.anisotropicFiltering = anisotropic;
		QualitySettings.lodBias = lodBias;
		QualitySettings.maximumLODLevel = maximumLod;
		QualitySettings.shadowDistance = shadowDistance;
		QualitySettings.shadowCascades = shadowCascades;
		QualitySettings.realtimeReflectionProbes = reflections;
		RenderSettings.ambientMode = ambientMode;
		RenderSettings.ambientSkyColor = ambientSky;
		RenderSettings.ambientEquatorColor = ambientEquator;
		RenderSettings.ambientGroundColor = ambientGround;
		RenderSettings.fog = fog;
		RenderSettings.fogColor = fogColor;
		RenderSettings.fogDensity = fogDensity;
		foreach (KeyValuePair<Camera, CameraState> camera in cameras)
		{
			Camera key = camera.Key;
			if (!(key == null))
			{
				CameraState value = camera.Value;
				key.allowHDR = value.hdr;
				key.allowMSAA = value.msaa;
				key.farClipPlane = value.farClip;
				if (key.TryGetComponent<UniversalAdditionalCameraData>(out var component))
				{
					component.renderPostProcessing = value.post;
					component.antialiasing = value.antialiasing;
				}
			}
		}
		cameras.Clear();
		captured = false;
	}

	private static void Capture()
	{
		captured = true;
		anisotropic = QualitySettings.anisotropicFiltering;
		lodBias = QualitySettings.lodBias;
		maximumLod = QualitySettings.maximumLODLevel;
		shadowDistance = QualitySettings.shadowDistance;
		shadowCascades = QualitySettings.shadowCascades;
		reflections = QualitySettings.realtimeReflectionProbes;
		ambientMode = RenderSettings.ambientMode;
		ambientSky = RenderSettings.ambientSkyColor;
		ambientEquator = RenderSettings.ambientEquatorColor;
		ambientGround = RenderSettings.ambientGroundColor;
		fog = RenderSettings.fog;
		fogColor = RenderSettings.fogColor;
		fogDensity = RenderSettings.fogDensity;
	}
}
