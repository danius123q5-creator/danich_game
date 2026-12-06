using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public sealed class FieldCheck : MonoBehaviour
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string label)
	{
		if (!pass)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("FIELD572 OK " + label);
	}

	private IEnumerator Start()
	{
		IEnumerator steps = Run();
		while (true)
		{
			object current;
			try
			{
				if (!steps.MoveNext())
				{
					break;
				}
				current = steps.Current;
				goto IL_0071;
			}
			catch (Exception ex)
			{
				Debug.LogError("FIELD572 FAIL " + ex);
				Application.Quit(2);
				yield break;
			}
			IL_0071:
			yield return current;
		}
		Debug.Log("FIELD572 PASS");
		Application.Quit(0);
	}

	private IEnumerator Run()
	{
		yield return null;
		GameRoot root = GetComponent<GameRoot>();
		Application.runInBackground = true;
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-civil-repair-check") >= 0)
		{
			IEnumerator repair = FieldCivilRepairCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-forest-birds-check") >= 0)
		{
			IEnumerator repair = FieldBirdAmbienceCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-landscape-macro-check") >= 0)
		{
			IEnumerator repair = FieldLandscapeMacroCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-civil-materials-check") >= 0)
		{
			IEnumerator repair = FieldCivilMaterialsCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-basic-graphics-check") >= 0)
		{
			FieldGraphicsDefaultsCheck.Run();
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-scenic-gallery-check") >= 0)
		{
			IEnumerator repair = FieldScenicGalleryCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dispenser-oil-check") >= 0)
		{
			IEnumerator repair = FieldDispenserOilCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-water-shore-check") >= 0)
		{
			IEnumerator repair = FieldWaterShoreCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-panel-controls-check") >= 0)
		{
			IEnumerator repair = FieldPanelControlsCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-civil-crane-check") >= 0)
		{
			IEnumerator repair = FieldConstructionCraneCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tree-collision-check") >= 0)
		{
			IEnumerator repair = FieldTreeCollisionCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-tree-diversity-check") >= 0)
		{
			IEnumerator repair = FieldTreeDiversityCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-elevated-logistics-check") >= 0)
		{
			IEnumerator repair = FieldElevatedLogisticsCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-save-archive-check") >= 0)
		{
			IEnumerator repair = FieldSaveArchiveCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-realism-check") >= 0)
		{
			IEnumerator repair = FieldRealismCheck.Run(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-other-mode-graphics-check") >= 0)
		{
			IEnumerator repair = FieldAllMapGraphicsCheck.Other(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-all-defense-graphics-check") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-all-train-graphics-check") >= 0)
		{
			IEnumerator repair=FieldAllMapGraphicsCheck.Defense(root);
			while (repair.MoveNext())
			{
				yield return repair.Current;
			}
			yield break;
		}
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		bool flag = Array.IndexOf(commandLineArgs, "-train-save-motion-check") >= 0;
		bool flag2 = Array.IndexOf(commandLineArgs, "-train-save-motion-reload") >= 0;
		{}
		FieldScene component = GetComponent<FieldScene>();
		component.enabled = false;
		int originalRate = Application.targetFrameRate;
		int originalSync = QualitySettings.vSyncCount;
		Application.targetFrameRate = 90;
		QualitySettings.vSyncCount = 0;
		component.enabled = true;
		yield return new WaitForSecondsRealtime(1f);
		Check(GameRoot.InMenu && Application.targetFrameRate == 30, "menu frame limit active");
		double startTime = Time.realtimeSinceStartupAsDouble;
		int frames = 0;
		do
		{
			yield return null;
			frames++;
		}
		while (Time.realtimeSinceStartupAsDouble - startTime < 4.0);
		double num3 = (double)frames / (Time.realtimeSinceStartupAsDouble - startTime);
		Check(frames >= 2 && num3 <= 33.0, "menu measured FPS " + num3.ToString("F1", CultureInfo.InvariantCulture));
		GameRoot.Sandbox = Array.IndexOf(Environment.GetCommandLineArgs(), "-wave-recovery-check") < 0 && Array.IndexOf(Environment.GetCommandLineArgs(), "-ruin-check") < 0;
		GameBootstrap.MapVariant = 0;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float timeout = Time.realtimeSinceStartup + 90f;
		while ((PlayerController.All.Count == 0 || !GameRoot.IsPlaying) && Time.realtimeSinceStartup < timeout)
		{
			yield return null;
		}
		Check(PlayerController.All.Count > 0 && GameRoot.IsPlaying, "defense gameplay started");
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ruin-check") >= 0)
		{
			PlayerController builder = PlayerController.All[0];
			Vector3 original = builder.transform.position + Vector3.right * 17f;
			original.y = GameBootstrap.Hill(original.x, original.z);
			Buildable structure = Buildable.Create(23, original, Quaternion.identity, builder).GetComponent<Buildable>();
			structure.LoadState(1, structure.MaxHealth, 0);
			yield return null;
			MeshFilter[] structure2 = structure.GetComponent<FieldBounds>().structure;
			int num4 = 0;
			MeshFilter[] array4 = structure2;
			foreach (MeshFilter meshFilter in array4)
			{
				Collider collider = FieldGeometry.Surface(meshFilter);
				if ((bool)meshFilter && (bool)meshFilter.sharedMesh && (bool)collider)
				{
					BreakablePart breakablePart = meshFilter.gameObject.AddComponent<BreakablePart>();
					breakablePart.Init(meshFilter, collider);
					breakablePart.Carve(collider.bounds.center, 100f);
					num4++;
					if (num4 == 1)
					{
						Check(structure.Health > 0f, "partially damaged tower survives");
					}
				}
			}
			Check(num4 > 1 && structure.Health <= 0f, "loss of final structural part destroys tower");
			Collider[] componentsInChildren = structure.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Check(!componentsInChildren[j].enabled, "destroyed building collider disabled");
			}
			yield return null;
			Check(!structure && !Buildable.All.Contains(structure), "destroyed tower leaves world registry");
			List<Buildable> list = new List<Buildable>();
			Buildable.QueryNear(original, 2f, list);
			Check(!list.Contains(structure), "destroyed tower leaves build grid");
			MethodInfo method2 = typeof(PlayerController).GetMethod("PlaceOne", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
			{
				typeof(int),
				typeof(Vector3),
				typeof(float),
				typeof(int)
			}, null);
			builder.Metal = 900;
			builder.Oil = 210;
			Check((bool)method2.Invoke(builder, new object[4]
			{
				57,
				original,
				0f,
				PlayerController.BuildPrice(57).x
			}), "different building placed on same plot");
			Dispenser dispenser = UnityEngine.Object.FindFirstObjectByType<Dispenser>();
			if (!dispenser)
			{
				dispenser = Buildable.Create(1, original + Vector3.forward * 14f, Quaternion.identity, builder).GetComponent<Dispenser>();
			}
			Check(dispenser, "base dispenser present");
			dispenser.Critical = true;
			dispenser.LoadState(1, dispenser.MaxHealth, 0);
			yield return null;
			array4 = dispenser.GetComponent<FieldBounds>().structure;
			foreach (MeshFilter meshFilter2 in array4)
			{
				Collider collider2 = FieldGeometry.Surface(meshFilter2);
				if ((bool)meshFilter2 && (bool)meshFilter2.sharedMesh && (bool)collider2)
				{
					BreakablePart breakablePart2 = meshFilter2.gameObject.AddComponent<BreakablePart>();
					breakablePart2.Init(meshFilter2, collider2);
					breakablePart2.Carve(collider2.bounds.center, 100f);
				}
			}
			yield return null;
			yield return null;
			Check(GameRoot.BaseLost && FieldDefeat.Active() && Time.timeScale == 0f, "destroyed dispenser ends defense");
			FieldDefeat.Leave();
			yield return null;
			Check(GameRoot.InMenu && Time.timeScale > 0f, "defeat returns to menu");
			yield break;
		}
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-wave-recovery-check") >= 0)
		{
			GameManager gm = GameManager.Instance;
			float untilStopped = Time.realtimeSinceStartup + 10f;
			while (!gm.player && Time.realtimeSinceStartup < untilStopped)
			{
				yield return null;
			}
			Check(gm.player, "wave manager tracks player");
			typeof(GameManager).GetMethod("StartWave", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(gm, null);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
			gm.zombiesToSpawn = 0;
			typeof(GameManager).GetField("nextBird", bindingAttr).SetValue(gm, Time.time + 999f);
			Zombie[] array5 = Zombie.All.ToArray();
			for (int j = 0; j < array5.Length; j++)
			{
				array5[j].gameObject.SetActive(value: false);
			}
			Zombie zombie = Zombie.Create(gm.player.transform.position + Vector3.right * 48f);
			CharacterController component2 = zombie.GetComponent<CharacterController>();
			Vector3 position3 = zombie.transform.position;
			int score = gm.player.Score;
			FieldWaveRecovery.Tick(gm);
			FieldWaveRecovery component3 = gm.GetComponent<FieldWaveRecovery>();
			Check(component3, "watch active in defense");
			float time = Time.time;
			component3.Sample(gm, time + 20f);
			Check(zombie.transform.position == position3, "no early relocation");
			zombie.lastAttack += 1f;
			component3.Sample(gm, time + 39f);
			component3.Sample(gm, time + 60f);
			Check(zombie.transform.position == position3, "attacking zombie stays in place");
			component3.Sample(gm, time + 81f);
			Check((zombie.transform.position - position3).sqrMagnitude > 9f && component2.enabled && Zombie.All.Contains(zombie), "blocked zombie relocated alive");
			component3.Sample(gm, time + 123f);
			Check(!Zombie.All.Contains(zombie) && gm.player.Score == score, "persistent blockage clears without kill credit");
			yield return null;
			yield return null;
			Check(gm.IsPrep, "wave ends through normal completion");
			yield break;
		}
		float[] array7;
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-night-ground-check") >= 0)
		{
			yield return new WaitForSecondsRealtime(1f);
			DayNight dayNight = UnityEngine.Object.FindFirstObjectByType<DayNight>();
			MethodInfo method3 = typeof(DayNight).GetMethod("Apply", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo method4 = typeof(DayNight).GetMethod("set_Night01", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			Renderer component4 = GameBootstrap.World.Find("Terrain").GetComponent<Renderer>();
			Collider component5 = component4.GetComponent<Collider>();
			Ray ray = new Ray(new Vector3(24f, 100f, 36f), Vector3.down);
			Check(component5.Raycast(ray, out var hitInfo, 200f), "terrain sample location");
			Vector3 point = hitInfo.point;
			Vector3 eye = point + new Vector3(0f, 4f, -3f);
			dayNight.enabled = false;
			EngineerGraphics.Preset(ultra: false);
			int num5 = 0;
			float[] array6 = new float[4];
			array7 = new float[4] { 0f, 0.5f, 1f, 0f };
			foreach (float num6 in array7)
			{
				method4.Invoke(null, new object[1] { num6 });
				method3.Invoke(dayNight, new object[1] { num6 });
				string text3 = ((num6 == 1f) ? "night" : ((num6 == 0.5f) ? "dusk" : "day"));
				FieldCameraCheck.Photo("ground-" + text3, eye, point);
				Texture2D texture2D = new Texture2D(2, 2);
				texture2D.LoadImage(File.ReadAllBytes(Path.Combine(PlayerPrefs.IsolatedDirectory(), "ground-" + text3 + ".jpg")));
				float num7 = 0f;
				int num8 = 0;
				for (int k = 300; k < 550; k += 10)
				{
					for (int l = 560; l < 1040; l += 10)
					{
						num7 += texture2D.GetPixel(l, k).grayscale;
						num8++;
					}
				}
				array6[num5++] = num7 / (float)num8;
				UnityEngine.Object.Destroy(texture2D);
				Debug.Log("GROUND " + text3 + " shader=" + component4.sharedMaterial.shader.name + " tint=" + component4.sharedMaterial.color);
			}
			Check(array6[2] < array6[0] * 0.55f && array6[2] < array6[1] && array6[1] < array6[0], "rendered terrain darkens from day through dusk to night");
			Check(Mathf.Abs(array6[0] - array6[3]) < 0.02f, "day terrain returns after dawn");
			yield break;
		}
		GameMusic music = UnityEngine.Object.FindFirstObjectByType<GameMusic>();
		EngineerMenuMusic menuMusic = UnityEngine.Object.FindFirstObjectByType<EngineerMenuMusic>();
		double musicDeadline = Time.realtimeSinceStartupAsDouble + 8.0;
		while ((bool)music && music.GetComponents<AudioSource>().Length < 2 && Time.realtimeSinceStartupAsDouble < musicDeadline)
		{
			yield return null;
		}
		AudioSource[] components = music.GetComponents<AudioSource>();
		Check(components.Length == 2 && Array.TrueForAll(components, (AudioSource s) => (bool)s.clip && s.clip.samples > 0), "calm and combat scores initialized");
		Check((bool)menuMusic && menuMusic.GetComponent<AudioSource>().clip.samples > 0, "menu score initialized");
		yield return null;
		Check(Application.targetFrameRate == 90 && QualitySettings.vSyncCount == 0, "game restores previous frame limit");
		Application.targetFrameRate = originalRate;
		QualitySettings.vSyncCount = originalSync;
		PlayerController pc = PlayerController.All[0];
		Camera main = Camera.main;
		BuiltinUltraCamera component6 = main.GetComponent<BuiltinUltraCamera>();
		EngineerGraphics.Preset(ultra: false);
		main.Render();
		Check((bool)component6 && !component6.IsRendering, "standard renders directly");
		EngineerGraphics.RenderScale = 0.8f;
		EngineerGraphics.Apply();
		main.Render();
		Check(component6.IsRendering, "custom resolution renders at requested scale");
		EngineerGraphics.Preset(ultra: false);
		main.Render();
		Check(!component6.IsRendering && main.targetTexture == null, "camera releases intermediate surface");
		IEnumerator save = (IEnumerator)typeof(GameRoot).GetMethod("CaptureAndAutosave", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		Check(save.MoveNext() && save.Current is WaitForEndOfFrame, "pause schedules autosave");
		yield return null;
		Check(!save.MoveNext() && File.Exists(SaveSystem.GdfPath(SaveSystem.CurrentSlot)), "pause saves slot");
		Texture2D texture2D2 = new Texture2D(1, 1);
		Check(texture2D2.LoadImage(File.ReadAllBytes(SaveSystem.PngPath(SaveSystem.CurrentSlot))) && texture2D2.width == 320 && texture2D2.height == 180, "pause thumbnail round trip");
		UnityEngine.Object.Destroy(texture2D2);
		int[][] array8 = (int[][])typeof(PlayerController).GetField("BuildCategoryItems", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
		int num9 = Array.IndexOf(array8[6], 57);
		Check(num9 >= 0, "MLRS present in heavy catalogue");
		float num10 = 0f;
		for (int num11 = 0; num11 < 6; num11++)
		{
			num10 += (float)(38 + 90 * Mathf.CeilToInt((float)array8[num11].Length / 3f));
		}
		Rect view = new Rect(460f, 105f, 476f, 780f);
		Rect rect = new Rect((float)(num9 % 3) * 156.66667f, num10 + 34f + (float)(num9 / 3 * 90), 152.66667f, 84f);
		Vector2 vector5 = new Vector2(0f, rect.y - 120f);
		Vector2 mouse = view.position + rect.center - vector5;
		Vector2? vector6 = FieldGameplay.ContentPoint(view, mouse, vector5);
		Check(vector6.HasValue && rect.Contains(vector6.Value), "scrolled pointer maps to MLRS button");
		Check(!FieldGameplay.ContentPoint(view, view.position - Vector2.one, vector5).HasValue, "click outside catalogue ignored");
		Check(GameBootstrap.Maps[0].trees == 950, "forest density");
		GameObject later = GameObject.CreatePrimitive(PrimitiveType.Cube);
		later.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
		GameBootstrap.SetColor(later, Color.gray);
		FieldScene.Changed(later);
		float materialDeadline = Time.realtimeSinceStartup + 12f;
		while (!FieldGeometry.Surface(later.GetComponent<MeshFilter>()) && Time.realtimeSinceStartup < materialDeadline)
		{
			yield return null;
		}
		Check((bool)FieldGeometry.Surface(later.GetComponent<MeshFilter>()) && later.GetComponent<Renderer>().sharedMaterial.name.StartsWith("Field572/"), "new scenery receives collision and texture after initial scene load");
		UnityEngine.Object.Destroy(later);
		Check(!TravelerMode.HasSavedRun && !(bool)typeof(GameRoot).GetMethod("StartTraveler", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false }), "Traveler routes removed");
		Check(PlayerController.BuildPrice(58) == new Vector2Int(900, 210), "fixed price");
		Check(!string.IsNullOrEmpty((string)typeof(PlayerController).GetMethod("BDesc", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, new object[1] { 57 })), "MLRS hover description");
		MethodInfo method5 = typeof(PlayerController).GetMethod("PlaceOne", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[4]
		{
			typeof(int),
			typeof(Vector3),
			typeof(float),
			typeof(int)
		}, null);
		pc.Metal = 900;
		pc.Oil = 210;
		Vector3 p = pc.transform.position + Vector3.right * 12f;
		p.y = GameBootstrap.Hill(p.x, p.z);
		Check((bool)method5.Invoke(pc, new object[4] { 58, p, 0f, 900 }) && pc.Metal == 0 && pc.Oil == 0, "ballistic placement consumes exact price");
		pc.Metal = 900;
		pc.Oil = 210;
		Check((bool)method5.Invoke(pc, new object[4]
		{
			57,
			p + Vector3.right * 8f,
			0f,
			PlayerController.BuildPrice(57).x
		}), "MLRS placement");
		Buildable tower = Buildable.Create(23, p + Vector3.forward * 15f, Quaternion.identity, pc).GetComponent<Buildable>();
		yield return null;
		yield return null;
		Check(tower.GetComponentInChildren<Worksite>() != null, "construction tools");
		Check(Array.Exists(tower.GetComponentsInChildren<MeshFilter>(), (MeshFilter m) => FieldGeometry.Surface(m)), "tower mesh physics");
		tower.LoadState(1, 600f, 0);
		Time.timeScale = 3f;
		yield return new WaitForSeconds(2f);
		Check(!tower.GetComponent<Worksite>(), "completed construction removes tools");
		FieldBounds component7 = tower.GetComponent<FieldBounds>();
		Check((bool)component7 && component7.local.size.y > 18f, "full tower bounds");
		Camera camera = Camera.main;
		Camera observer = new GameObject("ArtCapture scenery test").AddComponent<Camera>();
		observer.CopyFrom(camera);
		observer.depth = -200f;
		observer.cullingMask = 0;
		camera.tag = "Untagged";
		observer.tag = "MainCamera";
		FieldMapCulling component8 = GameBootstrap.World.GetComponent<FieldMapCulling>();
		IDictionary scenery = (IDictionary)typeof(FieldMapCulling).GetField("roots", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(component8);
		string[] array9 = new string[2] { "Tree", "Wreckage/CarWreck" };
		foreach (string moving in array9)
		{
			Transform transform2 = GameBootstrap.World.Find(moving);
			Check((bool)transform2 && scenery.Contains(transform2.gameObject), "map culling registered " + moving);
			object entry = scenery[transform2.gameObject];
			FieldInfo cardField = entry.GetType().GetField("card", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MeshRenderer meshRenderer = transform2.GetComponentInChildren<MeshRenderer>();
			Collider collider3 = FieldGeometry.Surface(meshRenderer.GetComponent<MeshFilter>());
			Bounds bounds = FieldMapCulling.WorldBounds(meshRenderer);
			MeshRenderer[] componentsInChildren2 = transform2.GetComponentsInChildren<MeshRenderer>();
			foreach (MeshRenderer renderer in componentsInChildren2)
			{
				bounds.Encapsulate(FieldMapCulling.WorldBounds(renderer));
			}
			float[] obj3 = new float[5] { 64f, 66f, -40f, 0f, 60f };
			obj3[3] = CullingSettings.Radius + 30f;
			float[] array10 = obj3;
			for (int boundary = 0; boundary < array10.Length; boundary++)
			{
				float untilStopped = array10[boundary];
				observer.transform.SetPositionAndRotation(bounds.center - Vector3.forward * untilStopped, Quaternion.identity);
				bool wantMesh = untilStopped > 0f && untilStopped < 65f;
				bool wantSprite = untilStopped == 66f;
				double endTime = Time.realtimeSinceStartupAsDouble + 8.0;
				Transform transform3;
				do
				{
					yield return null;
					transform3 = (Transform)cardField.GetValue(entry);
				}
				while ((meshRenderer.forceRenderingOff == wantMesh || ((bool)transform3 && transform3.gameObject.activeSelf) != wantSprite) && Time.realtimeSinceStartupAsDouble < endTime);
				if (meshRenderer.forceRenderingOff == wantMesh || ((bool)transform3 && transform3.gameObject.activeSelf) != wantSprite)
				{
					Bounds bounds2 = (Bounds)entry.GetType().GetField("bounds", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(entry);
					Debug.Log("SCENERY distance=" + Vector3.Distance(bounds2.center, observer.transform.position) + " size=" + bounds2.size.ToString() + " culling=" + CullingSettings.Enabled + " radius=" + CullingSettings.Radius + " hidden=" + meshRenderer.forceRenderingOff + " card=" + ((bool)transform3 && transform3.gameObject.activeSelf) + " shader=" + Shader.Find("Sprites/Default")?.ToString() + " viewport=" + observer.WorldToViewportPoint(bounds2.center).ToString() + " observer=" + (Camera.main == observer) + " detailedOnly=" + entry.GetType().GetField("detailedOnly", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(entry));
				}
				Check(meshRenderer.forceRenderingOff != wantMesh && ((bool)transform3 && transform3.gameObject.activeSelf) == wantSprite && (bool)collider3 && collider3.enabled, moving + " mesh/sprite/collision at " + untilStopped + " m");
				if (wantSprite)
				{
					RenderTexture renderTexture = (RenderTexture)transform3.GetComponent<Renderer>().sharedMaterial.mainTexture;
					RenderTexture active = RenderTexture.active;
					RenderTexture.active = renderTexture;
					Texture2D texture2D3 = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, mipChain: false);
					texture2D3.ReadPixels(new Rect(0f, 0f, renderTexture.width, renderTexture.height), 0, 0);
					RenderTexture.active = active;
					Color32[] pixels = texture2D3.GetPixels32();
					Check(Array.Exists(pixels, (Color32 c) => c.a > 128) && Array.Exists(pixels, (Color32 c) => c.a == 0), moving + " sprite has visible shape and transparent background");
					UnityEngine.Object.Destroy(texture2D3);
				}
			}
		}
		FieldTree liveTree = GameBootstrap.World.Find("Tree").GetComponent<FieldTree>();
		MeshFilter wood = liveTree.stem;
		Vector3 vector7 = liveTree.transform.position + Vector3.up * 0.55f;
		Ray ray2 = new Ray(vector7 - Vector3.forward * 2f, Vector3.forward);
		Check(FieldGeometry.Surface(wood).Raycast(ray2, out var hitInfo2, 4f), "tree trunk blocks real ray");
		for (int num12 = 0; num12 < 5; num12++)
		{
			if ((bool)liveTree.GetComponent<Rigidbody>())
			{
				break;
			}
			FieldGeometry.Hit(hitInfo2);
		}
		Rigidbody body = liveTree.GetComponent<Rigidbody>();
		Check((bool)body && body.useGravity && liveTree.GetComponent<CapsuleCollider>().enabled, "severed tree has gravity and contact collider");
		Quaternion beforeFall = body.rotation;
		yield return new WaitForSeconds(0.5f);
		Check(Quaternion.Angle(beforeFall, body.rotation) > 2f, "fallen tree rotates with canopy");
		yield return new WaitForSeconds(1.7f);
		Check(!liveTree && !wood && !body, "felled tree, canopy and physics removed");
		FieldTree second = Array.Find(GameBootstrap.World.GetComponentsInChildren<FieldTree>(), (FieldTree candidate) => candidate != liveTree);
		FieldGeometry.Blast(second.transform.position, 20f);
		while (FieldGeometry.PendingBlasts > 0)
		{
			FieldGeometry.FlushBlasts();
			yield return null;
		}
		yield return null;
		Check(!second || !second.gameObject.activeInHierarchy, "destroyed tree removes entire canopy");
		observer.tag = "Untagged";
		observer.enabled = false;
		camera.tag = "MainCamera";
		UnityEngine.Object.Destroy(observer.gameObject);
		yield return null;
		Vector3 position4 = tower.transform.position;
		WorldCuller obj4 = UnityEngine.Object.FindFirstObjectByType<WorldCuller>();
		MethodInfo method6 = typeof(WorldCuller).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		List<Buildable> list2 = (List<Buildable>)typeof(WorldCuller).GetField("lodMiddle", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(obj4);
		float lod = EngineerGraphics.Lod;
		array7 = new float[2] { 0.5f, 4f };
		for (int j = 0; j < array7.Length; j++)
		{
			float num13 = (EngineerGraphics.Lod = array7[j]);
			Check(WorldCuller.FullModelDistance == 65f, "65 m sprite threshold at LOD " + num13);
		}
		EngineerGraphics.Lod = lod;
		MeshRenderer component9 = Array.Find(tower.GetComponentsInChildren<MeshFilter>(), (MeshFilter m) => FieldGeometry.Surface(m)).GetComponent<MeshRenderer>();
		array7 = new float[3] { 64.5f, 65.5f, 64.5f };
		for (int j = 0; j < array7.Length; j++)
		{
			float num14 = array7[j];
			tower.transform.position = camera.transform.position + camera.transform.forward * num14;
			method6.Invoke(obj4, null);
			Check(component9.enabled == num14 < 65f && list2.Contains(tower) == num14 >= 65f, "tower mesh and sprite selection at " + num14 + " m");
		}
		tower.transform.position = camera.transform.position + camera.transform.forward * 30f;
		Check(FieldGeometry.Visible(Vector3.forward, Vector3.forward, tower) > 0f, "tower enters view");
		tower.transform.position = camera.transform.position - camera.transform.forward * 100f;
		Check(FieldGeometry.Visible(Vector3.forward, Vector3.forward, tower) < 0f, "moved tower invalidates cached bounds");
		tower.transform.position = position4;
		Camera camera2 = new GameObject("Camera refresh test").AddComponent<Camera>();
		FieldFrameTiming.RefreshCameras();
		Check(Mathf.Approximately(camera2.farClipPlane, EngineerGraphics.ViewDistance), "new camera inherits graphics settings");
		int value2 = PlayerPrefs.GetInt("ultra_graphics_on");
		PlayerPrefs.SetInt("ultra_graphics_on", 0);
		camera2.depthTextureMode = DepthTextureMode.None;
		FieldFrameTiming.RequestDepth(camera2);
		Check(camera2.depthTextureMode == DepthTextureMode.None, "standard shading skips depth prepass");
		camera2.depthTextureMode = DepthTextureMode.DepthNormals;
		PlayerPrefs.SetInt("ultra_graphics_on", 1);
		FieldFrameTiming.RequestDepth(camera2);
		Check(camera2.depthTextureMode == (DepthTextureMode.Depth | DepthTextureMode.DepthNormals), "ultra depth preserves existing camera flags");
		PlayerPrefs.SetInt("ultra_graphics_on", value2);
		UnityEngine.Object.Destroy(camera2.gameObject);
		Physics.SyncTransforms();
		Check(!Array.Exists(Physics.RaycastAll(tower.transform.position + Vector3.up * 2f + Vector3.back * 5f, Vector3.forward, 10f, -5, QueryTriggerInteraction.Ignore), (RaycastHit h) => h.collider.GetComponentInParent<WatchTower>() == tower), "open sightline between tower supports");
		RaycastHit[] array11 = Physics.RaycastAll(tower.transform.position + new Vector3(2.1f, 2f, -6f), Vector3.forward, 12f, -5, QueryTriggerInteraction.Ignore);
		Check(Array.Exists(array11, (RaycastHit h) => h.collider.GetComponentInParent<WatchTower>() == tower), "tower post remains solid");
		RaycastHit hit = Array.Find(array11, (RaycastHit h) => h.collider.GetComponentInParent<WatchTower>() == tower);
		FieldGeometry.Hit(hit);
		MeshFilter component10 = hit.collider.GetComponent<MeshFilter>();
		BreakablePart component11 = component10.GetComponent<BreakablePart>();
		Check(component11, "first impact activates voxel damage on the hit mesh");
		component11.Carve(component10.transform.TransformPoint(component10.sharedMesh.bounds.center), 0.9f);
		Check(!component10.sharedMesh || component10.sharedMesh.name == "Damaged surface", "voxel mesh carved");
		ClusterBattery clusterBattery = UnityEngine.Object.FindFirstObjectByType<ClusterBattery>();
		Check((bool)clusterBattery && (bool)clusterBattery.GetComponentInChildren<MeshRenderer>(), "ballistic visual");
		Texture mainTexture = clusterBattery.GetComponentInChildren<MeshRenderer>().sharedMaterial.mainTexture;
		Check((bool)mainTexture && mainTexture.name.StartsWith("Field572/"), "original material tile");
		Vector3 vector8 = new Vector3(0f, 2f, 0f);
		Vector3 vector9 = new Vector3(15f, 3f, 20f);
		Check(FieldGameplay.Flight(vector8, vector9, 0f) == vector8 && FieldGameplay.Flight(vector8, vector9, 1f) == vector9 + Vector3.up * 0.4f, "drone path endpoints");
		Vector3 end = p + Vector3.right * 80f;
		ClusterFlight.Launch(p, end);
		ClusterFlight obj5 = UnityEngine.Object.FindFirstObjectByType<ClusterFlight>();
		FieldInfo field2 = typeof(ClusterFlight).GetField("age", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo method7 = typeof(ClusterFlight).GetMethod("Update", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		field2.SetValue(obj5, 3.2f);
		method7.Invoke(obj5, null);
		field2.SetValue(obj5, 19.9f);
		method7.Invoke(obj5, null);
		Vector3[] array12 = (Vector3[])typeof(ClusterFlight).GetField("impacts", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(obj5);
		Check(array12.Length == 5 && !float.IsInfinity(array12[0].y), "five pending impacts before descent");
		field2.SetValue(obj5, 21.99f);
		method7.Invoke(obj5, null);
		Check(Array.TrueForAll(array12, (Vector3 v) => float.IsPositiveInfinity(v.y)), "five separate explosions");
		Vector3 vector10 = pc.transform.position + Vector3.up * 35f;
		MethodInfo method8 = typeof(Bird).GetMethod("Make", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		Bird target = (Bird)method8.Invoke(null, new object[3]
		{
			vector10 + Vector3.forward * 36f,
			Vector3.forward,
			Enum.ToObject(method8.GetParameters()[2].ParameterType, 0)
		});
		SamMissile.Launch(vector10, target);
		FieldSamTrail fieldSamTrail = UnityEngine.Object.FindFirstObjectByType<FieldSamTrail>();
		Check(fieldSamTrail, "SAM exhaust at launch");
		TrailRenderer trail = fieldSamTrail.GetComponent<TrailRenderer>();
		yield return new WaitForSeconds(0.18f);
		Check((bool)trail && trail.positionCount > 2, "SAM moving smoke ribbon");
		float interceptDeadline = Time.time + 12f;
		while ((bool)trail && trail.emitting && Time.time < interceptDeadline)
		{
			yield return null;
		}
		Check((bool)trail && !trail.emitting, "SAM smoke survives interception");
		yield return new WaitForSeconds(trail.time + 0.2f);
		Check(!trail, "SAM smoke dissipates");
		Vector3 vector11 = p + Vector3.left * 120f;
		Buildable component12 = Buildable.Create(23, vector11 + Vector3.right * 34f, Quaternion.identity, pc).GetComponent<Buildable>();
		Buildable component13 = Buildable.Create(23, vector11 + Vector3.right * 36f, Quaternion.identity, pc).GetComponent<Buildable>();
		component12.LoadState(1, 600f, 0);
		component13.LoadState(1, 600f, 0);
		Zombie zombie2 = Zombie.Create(vector11 + Vector3.forward * 30f);
		FieldGameplay.Strike(vector11);
		Check(zombie2.Defeated && component12.Health <= 0f && component13.Health > 0f, "friendly and enemy damage across the 35 m boundary");
		Check((bool)GameObject.Find("Torso") && (bool)GameObject.Find("Head"), "zombie separates into physical limbs");
		yield return null;
	}

	private static void ExportCatalogue()
	{
		List<string> list = new List<string>();
		for (int i = 0; i < GameBootstrap.Maps.Length; i++)
		{
			list.Add("MAP\t" + GameBootstrap.Maps[i].name + "\t" + MapLandscape.Description(i));
		}
		int[][] array = (int[][])typeof(PlayerController).GetField("BuildCategoryItems", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
		MethodInfo method = typeof(PlayerController).GetMethod("BDesc", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo method2 = typeof(PlayerController).GetMethod("BName", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		HashSet<int> hashSet = new HashSet<int>();
		for (int j = 0; j < array.Length; j++)
		{
			int[] array2 = array[j];
			for (int k = 0; k < array2.Length; k++)
			{
				int num = array2[k];
				hashSet.Add(num);
				string text = (string)method.Invoke(null, new object[1] { num });
				list.Add("BUILD\t" + j + "\t" + num + "\t" + method2.Invoke(null, new object[1] { num })?.ToString() + "\t" + (text ?? "").Replace('\n', ' ').Replace('\r', ' '));
			}
		}
		string[] array3 = (string[])typeof(PlayerController).GetField("BuildNames", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
		for (int l = 0; l < array3.Length; l++)
		{
			if (!hashSet.Contains(l) && !string.IsNullOrEmpty(array3[l]))
			{
				list.Add("OTHER\t" + array3[l] + "\t" + (((string)method.Invoke(null, new object[1] { l })) ?? "").Replace('\n', ' '));
			}
		}
		File.WriteAllLines(Path.Combine(PlayerPrefs.IsolatedDirectory(), "catalogue.tsv"), list);
	}
}
