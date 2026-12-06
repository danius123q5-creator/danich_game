using System;
using System.IO;
using UnityEngine;

public class SimEscape : MonoBehaviour
{
	private enum Phase
	{
		BootFade,
		CubeOpen,
		Lab,
		ExitOpen,
		Space,
		Done
	}

	public static bool Active;

	private Phase phase;

	private float pt;

	private float fade = 1f;

	private string subRu = "";

	private string subEn = "";

	private Texture2D spaceSky;

	private Transform root;

	private Transform cubeDoor;

	private Transform exitDoor;

	private Transform spaceFill;

	private EpilogueWalker walker;

	private const float CubeZ = 3.2f;

	private const float ExitZ = 36f;

	private Vector3 exitTrigger;

	private bool sawCube0;

	private bool sawLog;

	private bool bigText;

	private bool finished;

	private Vector3 _finaleSpawn;

	private bool _hasFinaleSpawn;

	private float _finaleYaw;

	private static Texture2D _starTex;

	public static void Begin()
	{
		if (!Active && !GameRoot.IsPvp && (!(LanManager.Instance != null) || !LanManager.Instance.Active || LanManager.Instance.IsHost))
		{
			new GameObject("SimEscape").AddComponent<SimEscape>();
		}
	}

	private void Awake()
	{
		Active = true;
	}

	private void Start()
	{
		GameBootstrap.DestroyWorld();
		Camera[] array = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
		for (int i = 0; i < array.Length; i++)
		{
			UnityEngine.Object.Destroy(array[i].gameObject);
		}
		AudioListener[] array2 = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
		for (int i = 0; i < array2.Length; i++)
		{
			UnityEngine.Object.Destroy(array2[i]);
		}
		RenderSettings.fog = false;
		RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.08f);
		spaceSky = MakeStarfield();
		root = new GameObject("EpilogueWorld").transform;
		try
		{
			string text = FinaleMapPath();
			if (text != null)
			{
				Transform transform = new GameObject("FinaleMap").transform;
				transform.SetParent(root, worldPositionStays: false);
				VmfImporter.Result result = VmfImporter.Import(File.ReadAllText(text), transform);
				VmfRuntime.Ensure(transform);
				if (result.hasSpawn)
				{
					_finaleSpawn = result.spawn;
					_hasFinaleSpawn = true;
					_finaleYaw = result.spawnYaw;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Финал: импорт VMF не удался: " + ex.Message);
		}
		if (!_hasFinaleSpawn)
		{
			BuildFloor();
			BuildCube();
			BuildLab();
			BuildSpace();
		}
		SpawnWalker();
		exitTrigger = new Vector3(0f, 1f, 33.6f);
		if (GameRoot.Instance != null)
		{
			GameRoot.Instance.EnterEpilogue();
		}
		SetSub("// СБОЙ ИЗОЛЯЦИИ · ПРОБУЖДЕНИЕ СУБЪЕКТА //", "// CONTAINMENT FAILURE · SUBJECT WAKE //");
		if (!_hasFinaleSpawn)
		{
			return;
		}
		base.transform.position = _finaleSpawn;
		base.transform.rotation = Quaternion.Euler(0f, _finaleYaw, 0f);
		if (walker != null)
		{
			walker.transform.position = _finaleSpawn;
			walker.transform.rotation = Quaternion.Euler(0f, _finaleYaw, 0f);
		}
		RenderSettings.ambientLight = new Color(0.42f, 0.44f, 0.5f);
		RenderSettings.fog = false;
		GameObject obj = new GameObject("FinaleLabSun");
		Light light = obj.AddComponent<Light>();
		light.type = LightType.Directional;
		light.color = new Color(1f, 0.97f, 0.9f);
		light.intensity = 1.15f;
		light.shadows = LightShadows.Soft;
		obj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
		VmfRuntime.OnEndZone = delegate
		{
			if (phase != Phase.Space && phase != Phase.Done)
			{
				Go(Phase.Space);
			}
		};
	}

	private void Update()
	{
		float deltaTime = Time.deltaTime;
		pt += deltaTime;
		if (Input.GetKeyDown(KeyCode.Escape) && phase != Phase.Done)
		{
			Go(Phase.Done);
		}
		switch (phase)
		{
		case Phase.BootFade:
			fade = Mathf.MoveTowards(fade, 0f, deltaTime / 2.5f);
			if (pt > 3.2f)
			{
				SetSub("Найди выход.", "Find the way out.");
				Go(Phase.CubeOpen);
			}
			break;
		case Phase.CubeOpen:
			if (cubeDoor != null)
			{
				Vector3 localPosition2 = cubeDoor.localPosition;
				localPosition2.y = Mathf.MoveTowards(localPosition2.y, 7f, 3.2f * deltaTime);
				cubeDoor.localPosition = localPosition2;
			}
			if (walker != null && pt > 0.6f)
			{
				walker.CanMove = true;
			}
			if (pt > 2.4f)
			{
				ClearSub();
				Go(Phase.Lab);
			}
			break;
		case Phase.Lab:
			LabAmbient();
			if (PlanarDist(Feet(), exitTrigger) < 3f)
			{
				Go(Phase.ExitOpen);
			}
			break;
		case Phase.ExitOpen:
			if (walker != null && walker.Cam != null)
			{
				walker.Cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f);
			}
			if (exitDoor != null)
			{
				Vector3 localPosition = exitDoor.localPosition;
				localPosition.y = Mathf.MoveTowards(localPosition.y, 7f, 3f * deltaTime);
				exitDoor.localPosition = localPosition;
			}
			if (spaceFill != null)
			{
				Light component = spaceFill.GetComponent<Light>();
				if (component != null)
				{
					component.intensity = Mathf.MoveTowards(component.intensity, 1.1f, deltaTime * 0.6f);
				}
			}
			if (pt > 2.2f || Feet().z > 36.5f)
			{
				Go(Phase.Space);
			}
			break;
		case Phase.Space:
			if (pt > 1.5f && string.IsNullOrEmpty(subRu))
			{
				SetSub("Глубокий космос.", "Deep space.");
			}
			if (pt > 5f)
			{
				bigText = true;
			}
			if (pt > 11f)
			{
				Go(Phase.Done);
			}
			break;
		case Phase.Done:
			fade = Mathf.MoveTowards(fade, 1f, deltaTime / 2f);
			if (fade >= 1f && !finished)
			{
				finished = true;
				Active = false;
				if (root != null)
				{
					UnityEngine.Object.Destroy(root.gameObject);
				}
				if (GameRoot.Instance != null)
				{
					GameRoot.Instance.ReturnToMenuFromEpilogue();
				}
				UnityEngine.Object.Destroy(base.gameObject);
			}
			break;
		}
	}

	private void Go(Phase p)
	{
		phase = p;
		pt = 0f;
	}

	private void LabAmbient()
	{
		float z = Feet().z;
		if (!sawCube0 && z > 10f && z < 16f)
		{
			sawCube0 = true;
			SetSub("КАМЕРА 0-Г · СУБЪЕКТ ПРЕКРАЩЁН", "CELL 0-G · SUBJECT TERMINATED");
		}
		else if (!sawLog && z > 22f && z < 30f)
		{
			sawLog = true;
			SetSub("ЖУРНАЛ: волна 12 — предел. Ты дошёл дальше.", "LOG: wave 12 — the limit. You went further.");
		}
		else if ((!sawLog || !(z > 31f)) && sawCube0 && z > 16f)
		{
			_ = 22f;
		}
	}

	private Transform Box(Vector3 pos, Vector3 scale, Color c, bool collide)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		if (!collide)
		{
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		}
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localScale = scale;
		GameBootstrap.SetColor(gameObject, c);
		return gameObject.transform;
	}

	private void PointLight(Vector3 pos, Color c, float range, float intensity)
	{
		GameObject obj = new GameObject("L");
		obj.transform.SetParent(root, worldPositionStays: false);
		obj.transform.localPosition = pos;
		Light light = obj.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = c;
		light.range = range;
		light.intensity = intensity;
	}

	private void BuildFloor()
	{
		Box(new Vector3(0f, -0.25f, 15.5f), new Vector3(8.2f, 0.5f, 46f), new Color(0.09f, 0.1f, 0.11f), collide: true);
	}

	private void BuildCube()
	{
		Color c = new Color(0.1f, 0.11f, 0.13f);
		Color c2 = new Color(0.13f, 0.15f, 0.18f);
		Box(new Vector3(0f, 1.5f, -3.2f), new Vector3(7f, 3f, 0.4f), c, collide: true);
		Box(new Vector3(-3.2f, 1.5f, 0f), new Vector3(0.4f, 3f, 7f), c, collide: true);
		Box(new Vector3(3.2f, 1.5f, 0f), new Vector3(0.4f, 3f, 7f), c, collide: true);
		Box(new Vector3(0f, 3.1f, 0f), new Vector3(7.2f, 0.4f, 7.2f), c, collide: true);
		cubeDoor = Box(new Vector3(0f, 1.5f, 3.2f), new Vector3(7f, 3f, 0.35f), c2, collide: true);
		GameBootstrap.SetColor(Box(new Vector3(0f, 2.95f, 0f), new Vector3(3.2f, 0.08f, 0.5f), new Color(0.5f, 0.7f, 0.95f), collide: false).gameObject, new Color(0.5f, 0.7f, 0.95f));
		PointLight(new Vector3(0f, 2.6f, 0f), new Color(0.45f, 0.6f, 0.85f), 8f, 0.9f);
	}

	private void BuildLab()
	{
		Color c = new Color(0.11f, 0.12f, 0.14f);
		Color c2 = new Color(0.85f, 0.9f, 1f);
		float z = 19.6f;
		float z2 = 33.2f;
		Box(new Vector3(-3.7f, 1.7f, z), new Vector3(0.4f, 3.6f, z2), c, collide: true);
		Box(new Vector3(3.7f, 1.7f, z), new Vector3(0.4f, 3.6f, z2), c, collide: true);
		Box(new Vector3(0f, 3.4f, z), new Vector3(7.8f, 0.4f, z2), c, collide: true);
		for (float num = 6.2f; num < 36f; num += 7.5f)
		{
			GameBootstrap.SetColor(Box(new Vector3(0f, 3.12f, num), new Vector3(1.4f, 0.1f, 3f), c2, collide: false).gameObject, c2);
			PointLight(new Vector3(0f, 2.9f, num), new Color(0.8f, 0.85f, 1f), 9f, 1f);
		}
		DeadCube(new Vector3(2.9f, 1f, 12f));
		DeadCube(new Vector3(-2.9f, 1f, 26f));
		Box(new Vector3(-2.9f, 0.6f, 20f), new Vector3(0.6f, 1.2f, 1.4f), new Color(0.14f, 0.15f, 0.17f), collide: true);
		GameBootstrap.SetColor(Box(new Vector3(-2.55f, 1.1f, 20f), new Vector3(0.05f, 0.5f, 0.9f), new Color(0.3f, 0.9f, 0.6f), collide: false).gameObject, new Color(0.3f, 0.9f, 0.6f));
	}

	private void DeadCube(Vector3 pos)
	{
		Box(pos, new Vector3(1.7f, 2.1f, 1.7f), new Color(0.08f, 0.09f, 0.1f), collide: true);
		float num = ((pos.x > 0f) ? (-1f) : 1f);
		GameBootstrap.SetColor(Box(pos + new Vector3(num * 0.9f, 0f, 0f), new Vector3(0.05f, 1.6f, 1.3f), new Color(0.2f, 0.35f, 0.4f), collide: false).gameObject, new Color(0.2f, 0.35f, 0.4f));
		PointLight(pos + new Vector3(num * 0.6f, 0.4f, 0f), new Color(0.25f, 0.5f, 0.55f), 3.5f, 0.5f);
	}

	private void BuildSpace()
	{
		exitDoor = Box(c: new Color(0.13f, 0.15f, 0.18f), pos: new Vector3(0f, 1.7f, 36f), scale: new Vector3(7.4f, 3.4f, 0.35f), collide: true);
		Box(new Vector3(0f, -0.35f, 150f), new Vector3(300f, 0.6f, 300f), new Color(0.06f, 0.055f, 0.05f), collide: true);
		BuildLandscape();
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(root, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 80f, 340f);
		obj.transform.localScale = new Vector3(640f, 380f, 1f);
		obj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		Material material = new Material(GameBootstrap.LineShader());
		if (material.HasProperty("_Cull"))
		{
			material.SetFloat("_Cull", 0f);
		}
		if (spaceSky != null)
		{
			if (material.HasProperty("_BaseMap"))
			{
				material.SetTexture("_BaseMap", spaceSky);
			}
			if (material.HasProperty("_MainTex"))
			{
				material.SetTexture("_MainTex", spaceSky);
			}
			material.mainTexture = spaceSky;
			if (material.HasProperty("_BaseColor"))
			{
				material.SetColor("_BaseColor", Color.white);
			}
			if (material.HasProperty("_Color"))
			{
				material.SetColor("_Color", Color.white);
			}
			material.EnableKeyword("_EMISSION");
			if (material.HasProperty("_EmissionColor"))
			{
				material.SetColor("_EmissionColor", Color.white);
			}
			if (material.HasProperty("_EmissionMap"))
			{
				material.SetTexture("_EmissionMap", spaceSky);
			}
		}
		else
		{
			Color color = new Color(0.02f, 0.03f, 0.06f);
			if (material.HasProperty("_BaseColor"))
			{
				material.SetColor("_BaseColor", color);
			}
			material.color = color;
		}
		obj.GetComponent<Renderer>().material = material;
		GameObject gameObject = new GameObject("SpaceFill");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 12f, 42f);
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = new Color(0.55f, 0.6f, 0.8f);
		light.range = 90f;
		light.intensity = 0f;
		spaceFill = gameObject.transform;
		BuildBFG();
	}

	private static string FinaleMapPath()
	{
		try
		{
			string directoryName = Path.GetDirectoryName(Application.dataPath);
			string[] array = new string[3]
			{
				Path.Combine(directoryName, "maps"),
				directoryName,
				Application.persistentDataPath
			};
			foreach (string path in array)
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
		}
		catch
		{
		}
		return null;
	}

	public static Texture2D MakeStarfield()
	{
		if (_starTex != null)
		{
			return _starTex;
		}
		int num = 1024;
		int num2 = 512;
		Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGB24, mipChain: true);
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.filterMode = FilterMode.Bilinear;
		Color32[] array = new Color32[num * num2];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new Color32(3, 4, 10, byte.MaxValue);
		}
		System.Random random = new System.Random(20260713);
		for (int j = 0; j < 2600; j++)
		{
			int num3 = random.Next(num);
			int num4 = random.Next(num2);
			int num5 = 120 + random.Next(135);
			byte b = (byte)num5;
			array[num4 * num + num3] = new Color32(b, b, (byte)Mathf.Min(255, num5 + 15), byte.MaxValue);
			if (random.Next(70) != 0)
			{
				continue;
			}
			for (int k = -1; k <= 1; k++)
			{
				for (int l = -1; l <= 1; l++)
				{
					int num6 = (num3 + l + num) % num;
					int num7 = (num4 + k + num2) % num2;
					array[num7 * num + num6] = new Color32(205, 210, 235, byte.MaxValue);
				}
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply();
		_starTex = texture2D;
		return texture2D;
	}

	private void BuildLandscape()
	{
		Color color = new Color(0.075f, 0.068f, 0.06f);
		Color color2 = new Color(0.055f, 0.052f, 0.055f);
		for (int i = 0; i < 70; i++)
		{
			float num = UnityEngine.Random.Range(-130f, 130f);
			float num2 = UnityEngine.Random.Range(46f, 250f);
			if (!(Mathf.Abs(num) < 6f) || !(num2 < 72f))
			{
				float num3 = UnityEngine.Random.Range(1.4f, 7.5f);
				Box(new Vector3(num, UnityEngine.Random.Range(-0.3f, num3 * 0.3f), num2), new Vector3(num3, num3 * UnityEngine.Random.Range(0.5f, 1.2f), num3 * UnityEngine.Random.Range(0.7f, 1.3f)), (UnityEngine.Random.value < 0.5f) ? color : color2, collide: true).localEulerAngles = new Vector3(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-14f, 14f));
			}
		}
		for (int j = 0; j < 10; j++)
		{
			float x = UnityEngine.Random.Range(-170f, 170f);
			float z = UnityEngine.Random.Range(150f, 300f);
			float x2 = UnityEngine.Random.Range(22f, 55f);
			float num4 = UnityEngine.Random.Range(9f, 30f);
			Box(new Vector3(x, num4 * 0.4f, z), new Vector3(x2, num4, UnityEngine.Random.Range(12f, 34f)), color2, collide: true).localEulerAngles = new Vector3(0f, UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(-7f, 7f));
		}
	}

	private void BuildBFG()
	{
		Color c = new Color(0.03f, 0.035f, 0.05f);
		Color color = new Color(0.35f, 0.95f, 0.45f);
		Vector3 vector = new Vector3(-110f, 0f, 210f);
		Prim(PrimitiveType.Cube, vector + new Vector3(0f, 3f, 0f), new Vector3(38f, 6f, 30f), Vector3.zero, c);
		Prim(PrimitiveType.Cube, vector + new Vector3(0f, 17f, 0f), new Vector3(16f, 28f, 16f), Vector3.zero, c);
		Prim(PrimitiveType.Cube, vector + new Vector3(-9.5f, 12f, 0f), new Vector3(4f, 22f, 12f), Vector3.zero, c);
		Prim(PrimitiveType.Cube, vector + new Vector3(9.5f, 12f, 0f), new Vector3(4f, 22f, 12f), Vector3.zero, c);
		Prim(PrimitiveType.Cube, vector + new Vector3(0f, 30f, 0f), new Vector3(11f, 8f, 11f), Vector3.zero, c);
		Transform transform = new GameObject("BFG_Barrel").transform;
		transform.SetParent(root, worldPositionStays: false);
		transform.localPosition = vector + new Vector3(0f, 30f, 3f);
		transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);
		PrimUnder(transform, PrimitiveType.Cylinder, new Vector3(0f, 11f, 0f), new Vector3(6f, 12f, 6f), c, unlit: false);
		PrimUnder(transform, PrimitiveType.Cylinder, new Vector3(0f, 22f, 0f), new Vector3(7.6f, 1.8f, 7.6f), c, unlit: false);
		PrimUnder(transform, PrimitiveType.Sphere, new Vector3(0f, 23.5f, 0f), new Vector3(4.6f, 4.6f, 4.6f), color, unlit: true);
		GameObject obj = new GameObject("BFGGlow");
		obj.transform.SetParent(transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 23.5f, 0f);
		Light light = obj.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = color;
		light.range = 70f;
		light.intensity = 2.4f;
	}

	private Transform Prim(PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color c)
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(root, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localEulerAngles = euler;
		obj.transform.localScale = scale;
		GameBootstrap.SetColor(obj, c);
		return obj.transform;
	}

	private void PrimUnder(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c, bool unlit)
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		GameObject gameObject = obj;
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localScale = scale;
		if (unlit)
		{
			Material material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? GameBootstrap.StdShader());
			if (material.HasProperty("_BaseColor"))
			{
				material.SetColor("_BaseColor", c);
			}
			material.color = c;
			gameObject.GetComponent<Renderer>().material = material;
		}
		else
		{
			GameBootstrap.SetColor(gameObject, c);
		}
	}

	private void SpawnWalker()
	{
		GameObject gameObject = new GameObject("EpilogueWalker");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.2f, 0f);
		gameObject.transform.localRotation = Quaternion.identity;
		walker = gameObject.AddComponent<EpilogueWalker>();
	}

	private Vector3 Feet()
	{
		if (!(walker != null))
		{
			return Vector3.zero;
		}
		return walker.transform.position;
	}

	private static float PlanarDist(Vector3 a, Vector3 b)
	{
		a.y = 0f;
		b.y = 0f;
		return Vector3.Distance(a, b);
	}

	private void SetSub(string ru, string en)
	{
		subRu = ru;
		subEn = en;
	}

	private void ClearSub()
	{
		subRu = "";
		subEn = "";
	}

	private void OnGUI()
	{
		UI.Begin();
		float w = UI.W;
		float h = UI.H;
		if (!string.IsNullOrEmpty(subRu))
		{
			GUIStyle style = new GUIStyle(GUI.skin.label)
			{
				fontSize = 26,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter,
				wordWrap = true
			};
			GUI.color = new Color(0.85f, 0.92f, 0.85f, Mathf.Clamp01(1f - fade * 0.4f));
			GUI.Label(new Rect(w * 0.1f, h - 150f, w * 0.8f, 80f), Lang.T(subRu, subEn), style);
			GUI.color = Color.white;
		}
		if (bigText)
		{
			GUIStyle style2 = new GUIStyle(GUI.skin.label)
			{
				fontSize = 48,
				fontStyle = FontStyle.Bold,
				alignment = TextAnchor.MiddleCenter
			};
			GUI.color = new Color(0.9f, 0.92f, 0.95f, 0.9f);
			GUI.Label(new Rect(0f, h * 0.5f - 40f, w, 90f), Lang.T("ПРОДОЛЖЕНИЕ СЛЕДУЕТ", "TO BE CONTINUED"), style2);
			GUI.color = Color.white;
		}
		if (fade > 0.001f)
		{
			GUI.color = new Color(0f, 0f, 0f, fade);
			GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
	}
}
