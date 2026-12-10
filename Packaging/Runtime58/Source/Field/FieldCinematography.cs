using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(1200)]
public sealed class FieldCinematography : MonoBehaviour
{
	private MeshRenderer dome;

	private Mesh mesh;

	private Material clouds;

	private Texture2D panorama;

	private bool unavailable;

	internal static readonly bool LegacyLight = FieldTrainForest.LegacyLight;

	private Renderer glow;

	private Material glowMaterial;

	private Texture2D glowTexture;

	private float horizonWarmth;

	private Light shapedSun;

	private Quaternion inputSun;

	private Quaternion outputSun;

	private float savedShadowStrength;

	private float savedShadowBias;

	private float savedNormalBias;

	private LightShadows savedShadows;

	private bool haveShapedSun;

	private bool fogPushed;

	private bool oldFog;

	private FogMode oldFogMode;

	private Color oldFogColor;

	private float oldFogStart;

	private float oldFogEnd;

	private float oldFogDensity;

	private Camera fogCamera;

	private static EngineerReflections environmentProbe;

	private static float environmentPhase;

	private static float environmentRefresh;

	private ReflectionProbe localProbe;

	private Transform probeWorld;

	private int probeRender = -1;

	private float nextProbe;

	private float probeNight = -1f;

	private Vector3 lastProbe;

	public static Color Sun(Color color)
	{
		if (DayNight.Thermal)
		{
			return color;
		}
		DeathTrain active = DeathTrain.Active;
		if ((bool)active && (bool)active.Consist && active.NightFactor < 0.6f && FieldWinterRoute.Region(active.Consist.position.z) >= 5)
		{
			float maxColorComponent = color.maxColorComponent;
			color = Color.Lerp(color, new Color(maxColorComponent, 0.98f * maxColorComponent, 0.95f * maxColorComponent), 0.66f);
		}
		if ((bool)active && (bool)active.Consist && FieldTrainForest.IsForest(active.Consist.position.z) && active.NightFactor < 0.55f)
		{
			float maxColorComponent2 = color.maxColorComponent;
			float num = 1f - Mathf.SmoothStep(0f, 1f, active.NightFactor / 0.55f);
			color = Color.Lerp(color, new Color(maxColorComponent2 * 0.91f, maxColorComponent2 * 0.98f, maxColorComponent2 * 0.94f, color.a), 0.86f * num);
		}
		if (LegacyLight)
		{
			return new Color(color.r * 1.025f, color.g * 0.987f, color.b * 0.94f, color.a);
		}
		float t = Mathf.Clamp01(Mathf.InverseLerp(0.06f, 0.33f, color.r - color.b));
		float value = (DeathTrain.Active ? (1f - DeathTrain.Active.NightFactor) : (1f - DayNight.Night01));
		float num2 = 1f + 0.17f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.9f, value));
		return new Color(color.r * Mathf.Lerp(1.035f, 1.13f, t) * num2, color.g * Mathf.Lerp(1.005f, 0.985f, t) * num2, color.b * Mathf.Lerp(0.975f, 0.79f, t) * num2, color.a);
	}

	public static int BasicShadowResolution(int original)
	{
		if (LegacyLight || EngineerGraphics.Shadows < 100f || Krasota.Ultra || original != 2048)
		{
			return original;
		}
		return 4096;
	}

	public static float SunIntensity(float original)
	{
		if (LegacyLight || DayNight.Thermal)
		{
			return original;
		}
		DeathTrain active = DeathTrain.Active;
		float value = 1f - (active ? active.NightFactor : DayNight.Night01);
		float num = 0.43f;
		if ((bool)active && (bool)active.Consist && FieldWinterRoute.Region(active.Consist.position.z) >= 5)
		{
			num = 0.14f;
		}
		else if (!active)
		{
			switch (GameBootstrap.MapVariant)
			{
			case 4:
				num = 0.1f;
				break;
			case 3:
			case 6:
				num = 0.23f;
				break;
			}
		}
		return original * (1f + num * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.95f, value)));
	}

	public static Color Shadows(Color color)
	{
		if (DayNight.Thermal)
		{
			return color;
		}
		if (LegacyLight)
		{
			return new Color(color.r * 0.92f, color.g * 1.02f, color.b * 1.13f, color.a);
		}
		float value = (DeathTrain.Active ? (1f - DeathTrain.Active.NightFactor) : (1f - DayNight.Night01));
		float num = Mathf.Lerp(1f, 0.88f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.95f, value)));
		return new Color(color.r * 0.86f * num, color.g * 0.96f * num, color.b * 1.14f * num, color.a);
	}

	public static Color Haze(Color color)
	{
		if (DayNight.Thermal)
		{
			return color;
		}
		float grayscale = color.grayscale;
		if (LegacyLight)
		{
			return Color.Lerp(color, new Color(grayscale * 0.96f, grayscale * 1.03f, grayscale * 1.11f, color.a), 0.34f);
		}
		return Color.Lerp(color, new Color(grayscale * 0.94f, grayscale * 1.04f, grayscale * 1.18f, color.a), 0.41f);
	}

	private void BuildGlow()
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (!shader)
		{
			return;
		}
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = ((float)j + 0.5f - 32f) / 32f;
				float num2 = ((float)i + 0.5f - 32f) / 32f;
				float num3 = Mathf.Sqrt(num * num + num2 * num2);
				float num4 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.67f, 1f, num3));
				float num5 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.055f, 0.115f, num3));
				float num6 = Mathf.Exp((0f - num3) * 5f) * 0.78f + Mathf.Exp((0f - num3) * num3 * 3.1f) * 0.18f;
				array[i * 64 + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(255f * Mathf.Clamp01((num5 * 0.9f + num6) * num4)));
			}
		}
		glowTexture = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
		{
			name = "Sun atmospheric scattering",
			wrapMode = TextureWrapMode.Clamp
		};
		glowTexture.SetPixels32(array);
		glowTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		glowMaterial = new Material(shader)
		{
			name = "Sun atmospheric glow",
			mainTexture = glowTexture,
			renderQueue = 2502
		};
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
		gameObject.name = "Sun atmospheric glow";
		gameObject.layer = 2;
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		Collider component = gameObject.GetComponent<Collider>();
		if ((bool)component)
		{
			component.enabled = false;
			UnityEngine.Object.Destroy(component);
		}
		glow = gameObject.GetComponent<MeshRenderer>();
		glow.sharedMaterial = glowMaterial;
		glow.shadowCastingMode = ShadowCastingMode.Off;
		glow.receiveShadows = false;
		glow.lightProbeUsage = LightProbeUsage.Off;
		glow.reflectionProbeUsage = ReflectionProbeUsage.Off;
		glow.allowOcclusionWhenDynamic = false;
		glow.enabled = false;
	}

	private void ShapeSun(Light sun, bool visible)
	{
		if (LegacyLight)
		{
			return;
		}
		bool flag = (bool)sun && visible && !DayNight.Thermal && !EndgameCinematic.Active;
		if (!flag || shapedSun != sun)
		{
			if (haveShapedSun && (bool)shapedSun)
			{
				if (Quaternion.Angle(shapedSun.transform.rotation, outputSun) < 0.03f)
				{
					shapedSun.transform.rotation = inputSun;
				}
				shapedSun.shadowStrength = savedShadowStrength;
				shapedSun.shadowBias = savedShadowBias;
				shapedSun.shadowNormalBias = savedNormalBias;
				shapedSun.shadows = savedShadows;
			}
			haveShapedSun = false;
			shapedSun = sun;
			if (!flag)
			{
				return;
			}
		}
		Quaternion rotation = sun.transform.rotation;
		if (!haveShapedSun)
		{
			savedShadowStrength = sun.shadowStrength;
			savedShadowBias = sun.shadowBias;
			savedNormalBias = sun.shadowNormalBias;
			savedShadows = sun.shadows;
			inputSun = rotation;
			haveShapedSun = true;
		}
		else if (Quaternion.Angle(rotation, outputSun) >= 0.03f)
		{
			inputSun = rotation;
		}
		Vector3 vector = inputSun * Vector3.back;
		float y = vector.y;
		Vector3 vector2 = new Vector3(vector.x, 0f, vector.z);
		if (!DeathTrain.Active && y > 0.15f && vector2.sqrMagnitude > 0.008f)
		{
			float num = Mathf.Lerp(y, Mathf.Clamp(y * 0.55f, 0.21f, 0.44f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.55f, y)));
			vector = vector2.normalized * Mathf.Sqrt(1f - num * num) + Vector3.up * num;
			outputSun = Quaternion.LookRotation(-vector, Vector3.up);
			sun.shadowStrength = Mathf.Min(1f, Mathf.Max(0.99f, savedShadowStrength));
			if (savedShadows != LightShadows.None)
			{
				sun.shadows = LightShadows.Soft;
			}
		}
		else
		{
			outputSun = inputSun;
			sun.shadowStrength = savedShadowStrength;
			sun.shadows = savedShadows;
		}
		sun.transform.rotation = outputSun;
		if ((DeathTrain.Active ? DeathTrain.Active.NightFactor : DayNight.Night01) < 0.5f && EngineerGraphics.Shadows >= 1f && savedShadows != LightShadows.None)
		{
			sun.shadowStrength = Mathf.Max(savedShadowStrength, 0.99f);
			sun.shadowBias = Mathf.Min(savedShadowBias, Mathf.Max(0.018f, savedShadowBias * 0.78f));
			sun.shadowNormalBias = Mathf.Min(savedNormalBias, Mathf.Max(0.09f, savedNormalBias * 0.75f));
			sun.shadows = LightShadows.Soft;
			return;
		}
		sun.shadowBias = savedShadowBias;
		sun.shadowNormalBias = savedNormalBias;
		if (EngineerGraphics.Shadows < 1f)
		{
			sun.shadows = LightShadows.None;
		}
	}

	private void AlignGlow(Camera camera, Light sun, bool visible, float day)
	{
		if (LegacyLight)
		{
			return;
		}
		Vector3 vector = (sun ? (-sun.transform.forward) : Vector3.down);
		horizonWarmth = Mathf.Clamp01(1f - Mathf.Abs(vector.y) * 3.2f);
		float num = day * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.025f, 0.115f, vector.y));
		bool flag = visible && num > 0.025f && Vector3.Dot(camera.transform.forward, vector) > 0.03f;
		if (!glow && flag)
		{
			BuildGlow();
		}
		if ((bool)glow)
		{
			glow.enabled = flag;
			if (flag)
			{
				float num2 = camera.farClipPlane * 0.91f;
				Transform obj = glow.transform;
				obj.SetPositionAndRotation(camera.transform.position + vector * num2, Quaternion.LookRotation(vector, Vector3.up));
				obj.localScale = Vector3.one * (num2 * Mathf.Lerp(0.16f, 0.27f, horizonWarmth));
				glowMaterial.color = Color.Lerp(new Color(1f, 0.94f, 0.78f, num * 0.94f), new Color(1f, 0.62f, 0.33f, num * 0.63f), horizonWarmth);
			}
		}
	}

	private void OnEnable()
	{
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Combine(Camera.onPreCull, new Camera.CameraCallback(PrepareSky));
		Camera.onPreRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPreRender, new Camera.CameraCallback(BeforeView));
		Camera.onPostRender = (Camera.CameraCallback)Delegate.Combine(Camera.onPostRender, new Camera.CameraCallback(AfterView));
	}

	private void OnDisable()
	{
		Camera.onPreCull = (Camera.CameraCallback)Delegate.Remove(Camera.onPreCull, new Camera.CameraCallback(PrepareSky));
		Camera.onPreRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPreRender, new Camera.CameraCallback(BeforeView));
		Camera.onPostRender = (Camera.CameraCallback)Delegate.Remove(Camera.onPostRender, new Camera.CameraCallback(AfterView));
		RestoreFog();
	}

	private void PrepareSky(Camera camera)
	{
		if ((bool)dome && dome.enabled && !(camera != Camera.main))
		{
			float num = Mathf.Min(camera.farClipPlane, Mathf.Max(30f, EngineerGraphics.ViewDistance)) * 0.56f;
			dome.transform.position = camera.transform.position;
			dome.transform.localScale = Vector3.one * num;
		}
	}

	private void BeforeView(Camera camera)
	{
		if (LegacyLight || fogPushed || camera != Camera.main || !GameBootstrap.World || GameRoot.InMenu || DayNight.Thermal || (bool)DeathTrain.Active || EndgameCinematic.Active || camera.cullingMask == 0)
		{
			return;
		}
		fogCamera = camera;
		fogPushed = true;
		oldFog = RenderSettings.fog;
		oldFogMode = RenderSettings.fogMode;
		oldFogColor = RenderSettings.fogColor;
		oldFogStart = RenderSettings.fogStartDistance;
		oldFogEnd = RenderSettings.fogEndDistance;
		oldFogDensity = RenderSettings.fogDensity;
		float night = DayNight.Night01;
		if (FieldForest.UnderWater(camera.transform.position))
		{
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = Color.Lerp(new Color(0.18f, 0.33f, 0.36f), new Color(0.035f, 0.075f, 0.11f), night);
			RenderSettings.fogDensity = 0.065f;
			return;
		}
		RenderSettings.fog = true;
		RenderSettings.fogMode = FogMode.Linear;
		Color a = new Color(0.57f, 0.69f, 0.76f);
		Color b = new Color(0.095f, 0.14f, 0.205f);
		switch (GameBootstrap.MapVariant)
		{
		case 0:
			a = new Color(0.54f, 0.67f, 0.66f);
			break;
		case 1:
			a = new Color(0.65f, 0.73f, 0.72f);
			break;
		case 2:
			a = new Color(0.62f, 0.65f, 0.68f);
			break;
		case 3:
			a = new Color(0.84f, 0.73f, 0.54f);
			b = new Color(0.13f, 0.13f, 0.17f);
			break;
		case 4:
			a = new Color(0.76f, 0.84f, 0.92f);
			b = new Color(0.13f, 0.17f, 0.23f);
			break;
		case 5:
			a = new Color(0.78f, 0.55f, 0.43f);
			b = new Color(0.12f, 0.12f, 0.17f);
			break;
		case 6:
			a = new Color(0.57f, 0.77f, 0.77f);
			break;
		case 7:
			a = new Color(0.6f, 0.66f, 0.7f);
			break;
		}
		RenderSettings.fogColor = Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, night));
		RenderSettings.fogStartDistance = 34f;
		RenderSettings.fogEndDistance = Mathf.Lerp(170f, 130f, night);
	}

	private void AfterView(Camera camera)
	{
		if (fogPushed && camera == fogCamera)
		{
			RestoreFog();
		}
	}

	private void RestoreFog()
	{
		if (fogPushed)
		{
			RenderSettings.fog = oldFog;
			RenderSettings.fogMode = oldFogMode;
			RenderSettings.fogColor = oldFogColor;
			RenderSettings.fogStartDistance = oldFogStart;
			RenderSettings.fogEndDistance = oldFogEnd;
			RenderSettings.fogDensity = oldFogDensity;
			fogPushed = false;
			fogCamera = null;
		}
	}

	private void Build()
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (!shader)
		{
			unavailable = true;
			return;
		}
		using (Stream stream = typeof(FieldCinematography).Assembly.GetManifestResourceStream("FieldSky.jpg"))
		{
			byte[] data;
			using (BinaryReader binaryReader = new BinaryReader(stream))
			{
				data = binaryReader.ReadBytes((int)stream.Length);
			}
			panorama = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: true);
			if (!panorama.LoadImage(data, markNonReadable: true))
			{
				unavailable = true;
				return;
			}
		}
		panorama.wrapModeU = TextureWrapMode.Repeat;
		panorama.wrapModeV = TextureWrapMode.Clamp;
		clouds = new Material(shader)
		{
			name = "Original daylight cloud layer",
			mainTexture = panorama,
			renderQueue = 2501
		};
		Vector3[] array = new Vector3[1105];
		Vector2[] array2 = new Vector2[array.Length];
		int[] array3 = new int[6144];
		int num = 0;
		Color32[] array4 = new Color32[array.Length];
		for (int i = 0; i <= 16; i++)
		{
			for (int j = 0; j <= 64; j++)
			{
				float t = (float)i / 16f;
				float num2 = (float)j / 64f;
				float num3 = Mathf.Lerp(-0.055f, MathF.PI / 2f, t);
				float f = MathF.PI * 2f * num2;
				int num4 = i * 65 + j;
				array[num4] = new Vector3(Mathf.Cos(f) * Mathf.Cos(num3), Mathf.Sin(num3), Mathf.Sin(f) * Mathf.Cos(num3));
				array2[num4] = new Vector2(num2, Mathf.Clamp01(num3 / (MathF.PI / 2f)));
				float sunward = Mathf.Clamp01(0.5f + 0.5f * Mathf.Cos(f));
				float horizon = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(num3 / 0.8f));
				Color sky = Color.Lerp(new Color(0.73f, 0.81f, 1f), new Color(1f, 0.69f, 0.53f), horizon * (0.25f + 0.75f * sunward));
				sky.a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.055f, 0.09f, num3));
				array4[num4] = sky;
				if (i != 16 && j != 64)
				{
					array3[num++] = num4;
					array3[num++] = num4 + 1;
					array3[num++] = num4 + 64 + 1;
					array3[num++] = num4 + 1;
					array3[num++] = num4 + 64 + 2;
					array3[num++] = num4 + 64 + 1;
				}
			}
		}
		mesh = new Mesh
		{
			name = "Cloud hemisphere",
			vertices = array,
			uv = array2,
			colors32 = array4,
			triangles = array3
		};
		mesh.RecalculateBounds();
		GameObject gameObject = new GameObject("Photographic cloud layer");
		gameObject.layer = 2;
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		dome = gameObject.AddComponent<MeshRenderer>();
		dome.sharedMaterial = clouds;
		dome.shadowCastingMode = ShadowCastingMode.Off;
		dome.receiveShadows = false;
		dome.lightProbeUsage = LightProbeUsage.Off;
		dome.reflectionProbeUsage = ReflectionProbeUsage.Off;
		dome.allowOcclusionWhenDynamic = false;
	}

	public void Align(Camera camera)
	{
		if (!camera || unavailable)
		{
			return;
		}
		bool flag = (bool)GameBootstrap.World && !GameRoot.InMenu && !DayNight.Thermal;
		if (!dome && flag)
		{
			Build();
		}
		if (!dome)
		{
			return;
		}
		float num = (DeathTrain.Active ? DeathTrain.Active.NightFactor : DayNight.Night01);
		if (!DeathTrain.Active)
		{
			FieldForest.LightFoliage(num);
			FieldCivilMaterials.LightGrass(num);
		}
		float num2 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.89f, num));
		dome.enabled = flag && num2 > 0.002f;
		Light sunLight = GameBootstrap.SunLight;
		ShapeSun(sunLight, flag);
		AlignGlow(camera, sunLight, flag, num2);
		if (dome.enabled)
		{
			Transform transform = dome.transform;
			transform.position = camera.transform.position;
			transform.localScale = Vector3.one * (Mathf.Min(camera.farClipPlane, Mathf.Max(30f, EngineerGraphics.ViewDistance)) * 0.56f);
			if ((bool)sunLight)
			{
				Vector3 vector = -sunLight.transform.forward;
				transform.rotation = Quaternion.Euler(0f, (0f - Mathf.Atan2(vector.z, vector.x)) * 57.29578f, 0f);
			}
			float num3 = 1f - num2;
			clouds.color = (LegacyLight ? new Color(1f, 1f - 0.19f * num3, 1f - 0.32f * num3, num2 * 0.96f) : Color.Lerp(new Color(0.93f, 0.97f, 1f, num2 * 0.9f), new Color(1f, 0.76f, 0.56f, num2 * 0.92f), Mathf.Clamp01(0.58f * num3 + 0.35f * horizonWarmth)));
		}
	}

	public static void RefreshEnvironmentProbe(EngineerReflections probe, int resolution)
	{
		if ((bool)probe)
		{
			float num = (DeathTrain.Active ? DeathTrain.Active.NightFactor : DayNight.Night01);
			if (environmentProbe != probe)
			{
				environmentProbe = probe;
				environmentPhase = num;
				environmentRefresh = Time.unscaledTime;
			}
			else if (!LegacyLight && probe.Ready && Mathf.Abs(num - environmentPhase) > 0.32f && Time.unscaledTime - environmentRefresh >= 18f)
			{
				probe.Ready = false;
				environmentPhase = num;
				environmentRefresh = Time.unscaledTime;
			}
			probe.Refresh(resolution);
		}
	}

	private void ClearLocalProbe()
	{
		if ((bool)localProbe)
		{
			UnityEngine.Object.Destroy(localProbe.gameObject);
		}
		localProbe = null;
		probeWorld = null;
		probeRender = -1;
		probeNight = -1f;
	}

	private void UpdateLocalProbe(Camera camera)
	{
		if (LegacyLight || EngineerGraphics.Reflections || !camera || !GameBootstrap.World || GameRoot.InMenu || DayNight.Thermal || (bool)DeathTrain.Active || EndgameCinematic.Active)
		{
			if ((bool)localProbe)
			{
				ClearLocalProbe();
			}
			return;
		}
		if (probeWorld != GameBootstrap.World || !localProbe)
		{
			ClearLocalProbe();
			probeWorld = GameBootstrap.World;
			GameObject gameObject = new GameObject("Field local environment reflection");
			gameObject.transform.SetParent(probeWorld, worldPositionStays: false);
			localProbe = gameObject.AddComponent<ReflectionProbe>();
			localProbe.mode = ReflectionProbeMode.Realtime;
			localProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
			localProbe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
			localProbe.resolution = 64;
			localProbe.hdr = true;
			localProbe.boxProjection = true;
			localProbe.size = new Vector3(104f, 45f, 104f);
			localProbe.importance = 5;
			localProbe.intensity = 0.72f;
			localProbe.nearClipPlane = 0.3f;
			localProbe.farClipPlane = 85f;
			localProbe.shadowDistance = 22f;
			localProbe.clearFlags = ReflectionProbeClearFlags.Skybox;
			localProbe.cullingMask = camera.cullingMask & -5;
			localProbe.transform.position = camera.transform.position + Vector3.up * 2f;
			nextProbe = Time.unscaledTime + 2f;
		}
		if (probeRender >= 0)
		{
			if (!localProbe.IsFinishedRendering(probeRender))
			{
				return;
			}
			Debug.Log("FIELD LOCAL REFLECTIONS ready=" + (bool)localProbe.texture + " resolution=" + localProbe.resolution);
			probeRender = -1;
		}
		if (!(Time.unscaledTime < nextProbe))
		{
			float night = DayNight.Night01;
			Vector3 vector = camera.transform.position + Vector3.up * 2f;
			if (!(probeNight >= 0f) || !((vector - lastProbe).sqrMagnitude < 784f) || !(Mathf.Abs(night - probeNight) < 0.5f))
			{
				localProbe.transform.position = vector;
				lastProbe = vector;
				probeNight = night;
				nextProbe = Time.unscaledTime + 12f;
				probeRender = localProbe.RenderProbe();
			}
		}
	}

	private void LateUpdate()
	{
		Camera main = Camera.main;
		Align(main);
		UpdateLocalProbe(main);
		FieldTrainForest.Update();
	}

	private void OnGUI()
	{
		FieldTrainForest.Label();
	}

	private void OnDestroy()
	{
		FieldTrainForest.Clear();
		ClearLocalProbe();
		ShapeSun(null, visible: false);
		if ((bool)mesh)
		{
			UnityEngine.Object.Destroy(mesh);
		}
		if ((bool)clouds)
		{
			UnityEngine.Object.Destroy(clouds);
		}
		if ((bool)panorama)
		{
			UnityEngine.Object.Destroy(panorama);
		}
		if ((bool)glowMaterial)
		{
			UnityEngine.Object.Destroy(glowMaterial);
		}
		if ((bool)glowTexture)
		{
			UnityEngine.Object.Destroy(glowTexture);
		}
	}
}
