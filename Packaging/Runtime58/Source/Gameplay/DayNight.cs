using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public partial class DayNight : MonoBehaviour
{
	public const float Period = 720f;

	private const float StartPhase = 0.08f;

	private Transform world;

	private float t0;
    internal void SetArtHour(float phase) { t0 = Time.time - Period * phase; }

	private Light sun;

	private float dayInt;

	private Color dayCol;

	private Quaternion dayRot;

	private Color dayAmb;

	private bool dayFog;

	private Color dayFogCol;

	private float dayFogDen;

	private FogMode dayFogMode;

	private Material sky;

	private float skyExp = 1f;

	private bool skyHasExp;

	private bool camSolid;

	private Color camBg;

	private static readonly Dictionary<Material, float> skyOrig = new Dictionary<Material, float>();

	private bool captured;

	private bool nightHintShown;

	private static readonly Color MoonCol = new Color(0.55f, 0.62f, 0.85f);

	private static readonly Color DuskCol = new Color(1f, 0.55f, 0.3f);

	private static readonly Quaternion MoonRot = Quaternion.Euler(62f, 20f, 0f);

	private static readonly Quaternion DuskRot = Quaternion.Euler(6f, -60f, 0f);

	private static Material hotMat;

	private readonly Dictionary<Renderer, Material[]> saved = new Dictionary<Renderer, Material[]>();

	private readonly HashSet<Zombie> hotDone = new HashSet<Zombie>();

	private float nextHot;

	private Color dayAmbientEquator;

	private Color dayAmbientGround;

	public static float Night01 { get; private set; }

	public static bool IsNight => Night01 > 0.5f;

	public static bool Thermal { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("DayNight");
		obj.AddComponent<DayNight>();
		UnityEngine.Object.DontDestroyOnLoad(obj);
	}

	private void Update()
	{
		if (DeathTrain.Active != null)
		{
			Night01 = DeathTrain.Active.NightFactor;
			world = GameBootstrap.World;
			captured = false;
			if (Thermal)
			{
				SetThermal(on: false);
			}
			return;
		}
		if (GameBootstrap.World == null)
		{
			if (world != null)
			{
				foreach (KeyValuePair<Material, float> item in skyOrig)
				{
					if (item.Key != null)
					{
						item.Key.SetFloat("_Exposure", item.Value);
					}
				}
			}
			world = null;
			captured = false;
			Night01 = 0f;
			SetThermal(on: false);
			return;
		}
		if (world != GameBootstrap.World)
		{
			world = GameBootstrap.World;
			t0 = Time.time - 57.6f;
			captured = false;
			nightHintShown = false;
		}
		if (!captured)
		{
			Capture();
		}
		if (captured)
		{
			if (Input.GetKeyDown(KeyCode.N) && PlayerController.Me != null && Time.timeScale > 0f && !PlayerUpgrades.MenuOpen)
			{
				SetThermal(!Thermal);
			}
			float num = Mathf.Repeat((Time.time - t0) / 720f, 1f);
			float num2 = (Night01 = ((num < 0.4f) ? 0f : ((num < 0.5f) ? Smooth((num - 0.4f) / 0.1f) : ((num < 0.9f) ? 1f : (1f - Smooth((num - 0.9f) / 0.1f))))));
			if (num2 > 0.55f && !nightHintShown && PlayerController.Me != null)
			{
				nightHintShown = true;
				PlayerController.Me.Hint(Lang.T("Наступает ночь: выходят ночные зомби. N — тепловизор, фонари и прожекторы — в меню построек.", "Night falls: night zombies come out. N - thermal vision; lamps and searchlights are in the build menu."), 7f);
			}
			if (!EndgameCinematic.Active)
			{
				Apply(num2);
			}
		}
	}

	private static float Smooth(float x)
	{
		x = Mathf.Clamp01(x);
		return x * x * (3f - 2f * x);
	}

	private void Capture()
	{
		sun = GameBootstrap.SunLight;
		if (!(sun == null))
		{
			dayInt = sun.intensity;
			dayCol = sun.color;
			dayRot = sun.transform.rotation;
			dayAmb = RenderSettings.ambientLight;
			dayAmbientEquator = RenderSettings.ambientEquatorColor;
			dayAmbientGround = RenderSettings.ambientGroundColor;
			dayFog = RenderSettings.fog;
			dayFogCol = RenderSettings.fogColor;
			dayFogDen = RenderSettings.fogDensity;
			dayFogMode = RenderSettings.fogMode;
			sky = RenderSettings.skybox;
			skyHasExp = sky != null && sky.HasProperty("_Exposure");
			if (skyHasExp && !skyOrig.TryGetValue(sky, out skyExp))
			{
				skyExp = sky.GetFloat("_Exposure");
				skyOrig[sky] = skyExp;
			}
			Camera main = Camera.main;
			camSolid = main != null && main.clearFlags == CameraClearFlags.Color;
			if (camSolid)
			{
				camBg = main.backgroundColor;
			}
			captured = true;
		}
	}

	private void Apply(float n)
	{
		if (sun == null)
		{
			captured = false;
			return;
		}
		bool flag = !GameRoot.Sandbox && !GameRoot.ModTest && !GameRoot.IsTutorial && !GameRoot.IsZvZ && !GameRoot.IsPvp && DeathTrain.Active == null && TravelerMode.Active == null;
		float num = Mathf.Sin(Mathf.Clamp01(n) * MathF.PI);
		Color b = new Color(dayAmb.r * ((!flag) ? 0.25f : 0.1f) + ((!flag) ? 0.015f : 0.012f), dayAmb.g * ((!flag) ? 0.27f : 0.12f) + ((!flag) ? 0.02f : 0.018f), dayAmb.b * ((!flag) ? 0.33f : 0.18f) + ((!flag) ? 0.05f : 0.038f));
		Quaternion rotation = ((n < 0.5f) ? Quaternion.Slerp(dayRot, DuskRot, n * 2f) : Quaternion.Slerp(DuskRot, MoonRot, (n - 0.5f) * 2f));
		Color color = Color.Lerp(Color.Lerp(dayCol, MoonCol, n), DuskCol, num * 0.6f);
		float original = Mathf.Lerp(dayInt, (!flag) ? 0.2f : 0.06f, n);
		Color ambientLight = Color.Lerp(dayAmb, b, n);
		Color color2 = Color.Lerp(dayFog ? dayFogCol : new Color(0.6f, 0.7f, 0.75f), new Color(0.025f, 0.035f, 0.07f), n);
		float fogDensity = Mathf.Lerp(dayFog ? dayFogDen : 0f, Mathf.Max(dayFogDen, 0.008f), n);
		float value = Mathf.Lerp(skyExp, skyExp * 0.1f, n);
		Color backgroundColor = (camSolid ? Color.Lerp(camBg, new Color(0.02f, 0.025f, 0.05f), n) : Color.black);
		if (Thermal)
		{
			rotation = dayRot;
			color = new Color(0.6f, 0.7f, 0.62f);
			original = 0.25f;
			ambientLight = new Color(0.16f, 0.2f, 0.17f);
			color2 = new Color(0.1f, 0.13f, 0.11f);
			fogDensity = 0.012f;
			value = skyExp * 0.12f;
			backgroundColor = new Color(0.08f, 0.1f, 0.09f);
		}
		sun.transform.rotation = rotation;
		sun.color = FieldCinematography.Sun(color);
		float daylight = Thermal ? 0f : Mathf.SmoothStep(0f, 1f, 1f - n);
		sun.color *= Color.Lerp(Color.white, new Color(1.075f, 0.975f, 0.835f), daylight);
		sun.intensity = FieldCinematography.SunIntensity(original);
		RenderSettings.ambientLight = ambientLight * Color.Lerp(Color.white, new Color(0.83f, 0.91f, 1.13f), daylight);
		if (flag && RenderSettings.ambientMode == AmbientMode.Trilight)
		{
			RenderSettings.ambientEquatorColor = FieldCinematography.Shadows(Color.Lerp(dayAmbientEquator, b, n));
			RenderSettings.ambientGroundColor = Color.Lerp(dayAmbientGround, b, n);
		}
		if (RenderSettings.fog = dayFog || n > 0.01f || Thermal)
		{
			if (!dayFog)
			{
				RenderSettings.fogMode = FogMode.ExponentialSquared;
			}
			RenderSettings.fogColor = FieldCinematography.Haze(color2);
			RenderSettings.fogDensity = fogDensity;
		}
		if (skyHasExp && sky != null)
		{
			sky.SetFloat("_Exposure", value);
		}
		if (camSolid && Camera.main != null)
		{
			Camera.main.backgroundColor = backgroundColor;
		}
		FieldForest.LightGround(n);
	}

	private void SetThermal(bool on)
	{
		if (Thermal == on)
		{
			return;
		}
		Thermal = on;
		if (!on)
		{
			foreach (KeyValuePair<Renderer, Material[]> item in saved)
			{
				if (item.Key != null)
				{
					item.Key.sharedMaterials = item.Value;
				}
			}
			saved.Clear();
			hotDone.Clear();
		}
		nextHot = 0f;
	}

	private void LateUpdate()
	{
		if (!Thermal || Time.time < nextHot)
		{
			return;
		}
		nextHot = Time.time + 0.25f;
		if (hotMat == null)
		{
			hotMat = new Material(GameBootstrap.LineShader());
			Color color = new Color(1f, 0.85f, 0.55f);
			if (hotMat.HasProperty("_BaseColor"))
			{
				hotMat.SetColor("_BaseColor", color);
			}
			if (hotMat.HasProperty("_Color"))
			{
				hotMat.SetColor("_Color", color);
			}
			hotMat.color = color;
		}
		foreach (Zombie item in Zombie.All)
		{
			if (item == null || !hotDone.Add(item))
			{
				continue;
			}
			Renderer[] componentsInChildren = item.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (!(renderer == null) && !saved.ContainsKey(renderer))
				{
					saved[renderer] = renderer.sharedMaterials;
					Material[] array = new Material[renderer.sharedMaterials.Length];
					for (int j = 0; j < array.Length; j++)
					{
						array[j] = hotMat;
					}
					renderer.sharedMaterials = array;
				}
			}
		}
		if (saved.Count <= 400)
		{
			return;
		}
		List<Renderer> list = new List<Renderer>();
		foreach (KeyValuePair<Renderer, Material[]> item2 in saved)
		{
			if (item2.Key == null)
			{
				list.Add(item2.Key);
			}
		}
		foreach (Renderer item3 in list)
		{
			saved.Remove(item3);
		}
		hotDone.RemoveWhere((Zombie z) => z == null);
	}

	private void OnGUI()
	{
		if (Thermal && !(GameBootstrap.World == null))
		{
			GUIStyle gUIStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 18,
				fontStyle = FontStyle.Bold
			};
			gUIStyle.normal.textColor = new Color(0.6f, 1f, 0.6f);
			GUI.Label(new Rect(20f, (float)Screen.height * 0.5f - 160f, 400f, 30f), Lang.T("ТЕПЛОВИЗОР  [N]", "THERMAL  [N]"), gUIStyle);
		}
	}
}
