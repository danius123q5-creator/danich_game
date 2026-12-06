using System;
using System.IO;
using UnityEngine;

public class DebugOverlay : MonoBehaviour
{
	public static bool Shown;

	private static string _bunkerMsg = "";

	private static GameObject _vmfRoot;

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.F1))
		{
			Shown = !Shown;
		}
		if (!Shown || !GameRoot.IsPlaying)
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.F2))
		{
			GiveMetal();
		}
		if (Input.GetKeyDown(KeyCode.F3))
		{
			GiveOil();
		}
		if (Input.GetKeyDown(KeyCode.F4))
		{
			GameManager instance = GameManager.Instance;
			if (instance != null)
			{
				instance.DebugClearWave();
			}
		}
		if (Input.GetKeyDown(KeyCode.F5))
		{
			GameManager instance2 = GameManager.Instance;
			if (instance2 != null)
			{
				instance2.DebugSkipPrep();
			}
		}
		if (Input.GetKeyDown(KeyCode.F6))
		{
			GameManager instance3 = GameManager.Instance;
			if (instance3 != null)
			{
				instance3.DebugAddWaves(5);
			}
		}
		if (Input.GetKeyDown(KeyCode.F7))
		{
			PlayerController.GodMode = !PlayerController.GodMode;
		}
		if (Input.GetKeyDown(KeyCode.F8))
		{
			HealPlayer();
		}
		if (Input.GetKeyDown(KeyCode.F9))
		{
			SimEscape.Begin();
		}
		if (Input.GetKeyDown(KeyCode.F10))
		{
			LoadBunker();
		}
	}

	private static PlayerController P()
	{
		return UnityEngine.Object.FindFirstObjectByType<PlayerController>();
	}

	private static void GiveMetal()
	{
		PlayerController playerController = P();
		if (playerController != null)
		{
			playerController.AddMetal(1000);
		}
	}

	private static void GiveOil()
	{
		PlayerController playerController = P();
		if (playerController != null)
		{
			playerController.AddOil(500);
		}
	}

	private static void HealPlayer()
	{
		PlayerController playerController = P();
		if (playerController != null)
		{
			playerController.Heal(9999f);
		}
	}

	private static void LoadBunker()
	{
		string text = FindVmf();
		if (text == null)
		{
			_bunkerMsg = Lang.T("не найден .vmf — положи карту в: ", "no .vmf found — put a map in: ") + Path.Combine(GameFolder(), "maps");
			return;
		}
		try
		{
			if (_vmfRoot != null)
			{
				UnityEngine.Object.Destroy(_vmfRoot);
			}
			_vmfRoot = new GameObject("VmfImport");
			if (GameBootstrap.World != null)
			{
				_vmfRoot.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
			}
			VmfImporter.Result result = VmfImporter.Import(File.ReadAllText(text), _vmfRoot.transform);
			PlayerController playerController = P();
			if (playerController != null && result.hasSpawn)
			{
				playerController.transform.position = result.spawn;
			}
			if (RenderSettings.skybox == null)
			{
				Shader shader = Shader.Find("Skybox/Procedural");
				if (shader != null)
				{
					RenderSettings.skybox = new Material(shader);
				}
				RenderSettings.fog = false;
				DynamicGI.UpdateEnvironment();
			}
			if (Camera.main != null && Camera.main.clearFlags == CameraClearFlags.Color)
			{
				Camera.main.clearFlags = CameraClearFlags.Skybox;
			}
			VmfRuntime.Ensure(_vmfRoot.transform);
			string fileName = Path.GetFileName(text);
			_bunkerMsg = Lang.T(fileName + ": " + result.brushes + " брашей, " + result.entities + " энтити, " + result.tris + " треуг.", fileName + ": " + result.brushes + " brushes, " + result.entities + " entities, " + result.tris + " tris");
		}
		catch (Exception ex)
		{
			_bunkerMsg = Lang.T("ошибка VMF: ", "VMF error: ") + ex.Message;
		}
	}

	private static string GameFolder()
	{
		try
		{
			return Path.GetDirectoryName(Application.dataPath);
		}
		catch
		{
			return Application.persistentDataPath;
		}
	}

	private static string FindVmf()
	{
		string[] array = new string[3]
		{
			Path.Combine(GameFolder(), "maps"),
			GameFolder(),
			Application.persistentDataPath
		};
		foreach (string path in array)
		{
			try
			{
				if (Directory.Exists(path))
				{
					string[] files = Directory.GetFiles(path, "*.vmf");
					if (files.Length != 0)
					{
						return files[0];
					}
				}
			}
			catch
			{
			}
		}
		string text = Path.Combine(Application.persistentDataPath, "bunker.vmf");
		if (File.Exists(text))
		{
			return text;
		}
		return null;
	}

	private void OnGUI()
	{
		if (!Shown || !GameRoot.IsPlaying)
		{
			return;
		}
		UI.Begin();
		float num = 300f;
		float height = 362f;
		float num2 = 120f;
		GUI.color = new Color(0f, 0f, 0f, 0.75f);
		GUI.DrawTexture(new Rect(12f, num2, num, height), Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(style: new GUIStyle(GUI.skin.label)
		{
			fontSize = 18,
			fontStyle = FontStyle.Bold
		}, position: new Rect(12f + 10f, num2 + 6f, num - 20f, 24f), text: Lang.T("DEBUG  (F1 закрыть)", "DEBUG  (F1 close)"));
		GUIStyle style = new GUIStyle(GUI.skin.button)
		{
			fontSize = 14,
			alignment = TextAnchor.MiddleLeft
		};
		float num3 = num2 + 36f;
		float num4 = 26f;
		float width = num - 20f;
		float x = 12f + 10f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F2] +1000 металл", "[F2] +1000 metal"), style))
		{
			GiveMetal();
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F3] +500 нефть", "[F3] +500 oil"), style))
		{
			GiveOil();
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F4] убить всех зомби", "[F4] kill all zombies"), style))
		{
			GameManager instance = GameManager.Instance;
			if (instance != null)
			{
				instance.DebugClearWave();
			}
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F5] скип подготовки", "[F5] skip prep"), style))
		{
			GameManager instance2 = GameManager.Instance;
			if (instance2 != null)
			{
				instance2.DebugSkipPrep();
			}
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F6] +5 волн", "[F6] +5 waves"), style))
		{
			GameManager instance3 = GameManager.Instance;
			if (instance3 != null)
			{
				instance3.DebugAddWaves(5);
			}
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), "[F7] " + Lang.T("бессмертие", "godmode") + ": " + (PlayerController.GodMode ? Lang.T("ВКЛ", "ON") : Lang.T("выкл", "off")), style))
		{
			PlayerController.GodMode = !PlayerController.GodMode;
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F8] полное лечение", "[F8] full heal"), style))
		{
			HealPlayer();
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F9] эпилог (АРГ-тест)", "[F9] epilogue (ARG test)"), style))
		{
			SimEscape.Begin();
		}
		num3 += num4 + 2f;
		if (EngineerUI.Button(new Rect(x, num3, width, num4), Lang.T("[F10] импорт .vmf карты", "[F10] import .vmf map"), style))
		{
			LoadBunker();
		}
		num3 += num4 + 4f;
		if (!string.IsNullOrEmpty(_bunkerMsg))
		{
			GUIStyle style2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 11,
				wordWrap = true
			};
			GUI.color = new Color(0.8f, 0.9f, 0.8f);
			GUI.Label(new Rect(x, num3, width, 40f), _bunkerMsg, style2);
			GUI.color = Color.white;
		}
	}
}
