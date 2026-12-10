using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class EngineerGraphics : MonoBehaviour
{
	public static float RenderScale = 1f;

	public static float Shadows = 90f;

	public static float Lod = 1.2f;

	public static float ViewDistance = 600f;

	public static float Effects = 1f;

	public static int AA = 2;

	public static int TextureLimit = 0;

	public static int ReflectionSize = 128;

	public static bool Reflections = true;

	public static bool Loaded;

	private EngineerReflections probe;

	private Transform world;

	private float next;

	public static void Load()
	{
		if (!Loaded)
		{
			Loaded = true;
			bool flag = PlayerPrefs.GetInt("ultra_graphics_on") == 1;
			bool flag2 = PlayerPrefs.GetInt("krasota_on") == 1;
			RenderScale = PlayerPrefs.GetFloat("ze_render", flag ? 1.75f : (flag2 ? 1.35f : 1f));
			Shadows = PlayerPrefs.GetFloat("ze_shadows", flag ? 260 : (flag2 ? 150 : 115));
			Lod = PlayerPrefs.GetFloat("ze_lod", flag ? 3.5f : 1.2f);
			ViewDistance = PlayerPrefs.GetFloat("ze_view", flag ? 1200 : 600);
			Effects = PlayerPrefs.GetFloat("ze_effects", (!flag) ? 1 : 2);
			AA = PlayerPrefs.GetInt("ze_aa", flag2 ? 8 : 2);
			TextureLimit = PlayerPrefs.GetInt("ze_texture");
			ReflectionSize = PlayerPrefs.GetInt("ze_refsize", 128);
			Reflections = PlayerPrefs.GetInt("ze_reflections", 1) == 1;
		}
	}

	public static void Save()
	{
		PlayerPrefs.SetFloat("ze_render", RenderScale);
		PlayerPrefs.SetFloat("ze_shadows", Shadows);
		PlayerPrefs.SetFloat("ze_lod", Lod);
		PlayerPrefs.SetFloat("ze_view", ViewDistance);
		PlayerPrefs.SetFloat("ze_effects", Effects);
		PlayerPrefs.SetInt("ze_aa", AA);
		PlayerPrefs.SetInt("ze_texture", TextureLimit);
		PlayerPrefs.SetInt("ze_refsize", ReflectionSize);
		PlayerPrefs.SetInt("ze_reflections", Reflections ? 1 : 0);
		PlayerPrefs.Save();
	}

	public static void Preset(bool ultra)
	{
		Load();
		Krasota.Ultra = ultra;
		Krasota.Vklyuchena = ultra;
		RenderScale = (ultra ? 1.75f : 1f);
		Shadows = (ultra ? 260 : 115);
		Lod = (ultra ? 3.5f : 1.2f);
		ViewDistance = (ultra ? 1200 : 500);
		Effects = (ultra ? 2f : 0.6f);
		AA = (ultra ? 8 : 2);
		TextureLimit = (ultra ? 0 : 0);
		ReflectionSize = (ultra ? 512 : 128);
		Reflections = true;
		Apply();
		Save();
	}

	public static void LegacyUltraSelected()
	{
		Load();
		RenderScale = 1.75f;
		Shadows = 260f;
		Lod = 3.5f;
		ViewDistance = 1200f;
		Effects = 2f;
		AA = 8;
		TextureLimit = 0;
		ReflectionSize = 512;
		Reflections = true;
		Apply();
		Save();
	}

	public static void Apply()
	{
		Load();
		QualitySettings.antiAliasing = AA;
		QualitySettings.shadowDistance = Shadows;
		QualitySettings.shadows = ((!(Shadows < 1f)) ? UnityEngine.ShadowQuality.All : UnityEngine.ShadowQuality.Disable);
		QualitySettings.shadowResolution = ((Shadows > 150f) ? UnityEngine.ShadowResolution.VeryHigh : UnityEngine.ShadowResolution.High);
		QualitySettings.shadowCascades = ((Shadows > 150f) ? 4 : 2);
		QualitySettings.lodBias = Lod;
		QualitySettings.globalTextureMipmapLimit = TextureLimit;
		QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
		QualitySettings.pixelLightCount = (Krasota.Ultra ? 8 : 4);
		QualitySettings.realtimeReflectionProbes = Reflections;
		QualitySettings.particleRaycastBudget = Mathf.RoundToInt(128f * Effects);
		UniversalRenderPipelineAsset universalRenderPipelineAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
		if (universalRenderPipelineAsset != null)
		{
			universalRenderPipelineAsset.renderScale = RenderScale;
			universalRenderPipelineAsset.msaaSampleCount = Mathf.Max(1, AA);
			universalRenderPipelineAsset.shadowDistance = Shadows;
			universalRenderPipelineAsset.shadowCascadeCount = ((Shadows > 150f) ? 4 : 2);
			universalRenderPipelineAsset.mainLightShadowmapResolution = ((Shadows > 150f) ? FieldCinematography.BasicShadowResolution(8192) : 2048);
		}
		Camera[] array = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
		foreach (Camera camera in array)
		{
			if (!camera.name.Contains("presentation") && !camera.name.Contains("ArtCapture"))
			{
				camera.farClipPlane = ViewDistance;
				camera.allowMSAA = AA > 0;
				camera.allowHDR = Krasota.Vklyuchena;
				BuiltinUltraCamera.Attach(camera);
				if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var component))
				{
					component.renderPostProcessing = Krasota.Vklyuchena;
				}
			}
		}
		if (GameBootstrap.SunLight != null)
		{
			GameBootstrap.SunLight.shadows = ((!(Shadows < 1f)) ? LightShadows.Soft : LightShadows.None);
			GameBootstrap.SunLight.shadowCustomResolution = ((Shadows > 150f) ? FieldCinematography.BasicShadowResolution(8192) : 2048);
		}
		FieldFrameTiming.ReadCameraSettings();
	}

	private void Awake()
	{
		Load();
		Apply();
	}

	private void LateUpdate()
	{
		if (Time.unscaledTime < next)
		{
			return;
		}
		next = Time.unscaledTime + 1f;
		FieldFrameTiming.RefreshCameras();
		if (world != GameBootstrap.World)
		{
			world = GameBootstrap.World;
			if (probe != null)
			{
				Object.Destroy(probe.gameObject);
			}
			probe = null;
		}
		if (!Reflections)
		{
			if (probe != null)
			{
				probe.gameObject.SetActive(value: false);
			}
		}
		else if (!(world == null))
		{
			if (probe == null)
			{
				GameObject gameObject = new GameObject("Engineer local environment reflection");
				gameObject.transform.SetParent(world, worldPositionStays: false);
				gameObject.transform.position = (GameBootstrap.HasBaseSpawn ? (GameBootstrap.BaseSpawn + Vector3.up * 3f) : (Vector3.up * 4f));
				probe = gameObject.AddComponent<EngineerReflections>();
			}
			if (DeathTrain.Active != null)
			{
				probe.transform.position = DeathTrain.Active.Consist.position + Vector3.up * 4f;
			}
			probe.gameObject.SetActive(value: true);
			FieldCinematography.RefreshEnvironmentProbe(probe, ReflectionSize);
		}
	}

	public static void Draw(float x, ref float y, float width, GUIStyle label, GUIStyle button)
	{
		Load();
		if (EngineerUI.Button(new Rect(x, y, width * 0.49f, 36f), Lang.T("Обычная графика", "Standard"), button))
		{
			Preset(ultra: false);
		}
		if (EngineerUI.Button(new Rect(x + width * 0.51f, y, width * 0.49f, 36f), Lang.T("УЛЬТРА — применить", "ULTRA — apply"), button))
		{
			Preset(ultra: true);
		}
		y += 46f;
		bool flag = false;
		flag |= Slider(x, ref y, width, Lang.T("Масштаб рендера", "Render scale"), ref RenderScale, 0.7f, 1.75f, label);
		flag |= Slider(x, ref y, width, Lang.T("Дальность теней, м", "Shadow distance, m"), ref Shadows, 0f, 300f, label);
		flag |= Slider(x, ref y, width, Lang.T("Дальность камеры, м", "View distance, m"), ref ViewDistance, 200f, 1600f, label);
		flag |= Slider(x, ref y, width, Lang.T("Детализация моделей LOD", "Model detail LOD"), ref Lod, 0.5f, 4f, label);
		flag |= Slider(x, ref y, width, Lang.T("Количество обломков / эффектов", "Debris / effects detail"), ref Effects, 0.25f, 2f, label);
		if (EngineerUI.Button(new Rect(x, y, width, 32f), Lang.T($"Сглаживание MSAA: {AA}x", $"MSAA: {AA}x"), button))
		{
			AA = ((AA == 0) ? 2 : ((AA == 2) ? 4 : ((AA == 4) ? 8 : 0)));
			flag = true;
		}
		y += 40f;
		if (EngineerUI.Button(new Rect(x, y, width, 32f), Lang.T("Текстуры: " + ((TextureLimit == 0) ? "полные" : "половина"), "Textures: " + ((TextureLimit == 0) ? "full" : "half")), button))
		{
			TextureLimit = 1 - TextureLimit;
			flag = true;
		}
		y += 40f;
		bool flag2 = EngineerUI.Toggle(new Rect(x, y, width, 30f), Reflections, Lang.T("Отражения окружения (реальная cubemap)", "Environment reflections (captured cubemap)"));
		if (flag2 != Reflections)
		{
			Reflections = flag2;
			flag = true;
		}
		y += 36f;
		if (EngineerUI.Button(new Rect(x, y, width, 32f), Lang.T($"Разрешение отражений: {ReflectionSize}", $"Reflection resolution: {ReflectionSize}"), button))
		{
			ReflectionSize = ((ReflectionSize == 128) ? 256 : ((ReflectionSize == 256) ? 512 : 128));
			flag = true;
		}
		y += 42f;
		if (flag)
		{
			Apply();
			Save();
		}
	}

	private static bool Slider(float x, ref float y, float w, string name, ref float value, float min, float max, GUIStyle style)
	{
		GUI.Label(new Rect(x, y, w, 28f), name + ": " + value.ToString("0.00"), style);
		y += 30f;
		float num = EngineerUI.HorizontalSlider(new Rect(x, y, w, 20f), value, min, max);
		y += 30f;
		if (Mathf.Abs(num - value) < 0.001f)
		{
			return false;
		}
		value = num;
		return true;
	}
}
