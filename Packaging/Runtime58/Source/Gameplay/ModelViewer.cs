using UnityEngine;

public class ModelViewer : MonoBehaviour
{
	public const int MaxType = 46;

	private Camera cam;

	private int type;

	private int level = 1;

	private GameObject model;

	private Transform stage;

	private Light key;

	private float yaw;

	private Vector3 center = Vector3.up;

	private float dist = 8f;

	private float pitch = 16f;

	private float zoom = 1f;

	private bool autoSpin = true;

	private bool dragging;

	private const float MouseSens = 4f;

	private const float PitchMin = -75f;

	private const float PitchMax = 85f;

	private const float ZoomMin = 0.35f;

	private const float ZoomMax = 3f;

	private Rect savedRect;

	private CameraClearFlags savedFlags;

	private Color savedBg;

	private Vector3 savedPos;

	private Quaternion savedRot;

	public string ModelName
	{
		get
		{
			if (!(model != null))
			{
				return "?";
			}
			return model.name.Replace("Model", "");
		}
	}

	public void Init(Camera menuCam)
	{
		cam = menuCam;
		if (cam != null)
		{
			savedRect = cam.rect;
			cam.rect = new Rect(0f, 0f, 0.44f, 1f);
			savedFlags = cam.clearFlags;
			savedBg = cam.backgroundColor;
			savedPos = cam.transform.position;
			savedRot = cam.transform.rotation;
			cam.clearFlags = CameraClearFlags.Color;
			cam.backgroundColor = new Color(0.14f, 0.16f, 0.2f);
		}
		GameObject gameObject = new GameObject("ViewerLight");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.rotation = Quaternion.Euler(38f, 40f, 0f);
		key = gameObject.AddComponent<Light>();
		key.type = LightType.Directional;
		key.intensity = 1.2f;
		key.color = new Color(1f, 0.96f, 0.9f);
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj);
		Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(6f, 0.1f, 6f);
		obj.transform.position = new Vector3(0f, -0.05f, 0f);
		GameBootstrap.SetColor(obj, new Color(0.24f, 0.26f, 0.3f));
		stage = new GameObject("ViewerStage").transform;
		stage.SetParent(base.transform, worldPositionStays: false);
		Rebuild();
	}

	private void Rebuild()
	{
		if (model != null)
		{
			Object.Destroy(model);
		}
		type = Mathf.Clamp(type, 0, 46);
		model = Models.BuildVisual(type, level);
		model.transform.SetParent(stage, worldPositionStays: false);
		model.transform.localPosition = Vector3.zero;
		Renderer[] componentsInChildren = model.GetComponentsInChildren<Renderer>();
		if (componentsInChildren.Length != 0)
		{
			Bounds bounds = componentsInChildren[0].bounds;
			for (int i = 1; i < componentsInChildren.Length; i++)
			{
				bounds.Encapsulate(componentsInChildren[i].bounds);
			}
			center = bounds.center;
			dist = Mathf.Max(3.5f, bounds.size.magnitude * 0.95f);
		}
		else
		{
			center = Vector3.up;
			dist = 8f;
		}
	}

	private bool OverControls()
	{
		float num = Mathf.Clamp01(200f / Mathf.Max(1f, UI.H));
		return Input.mousePosition.y < (float)Screen.height * num;
	}

	private void HandleMouse()
	{
		if (Input.GetMouseButtonDown(0) && !OverControls())
		{
			dragging = true;
		}
		if (!Input.GetMouseButton(0))
		{
			dragging = false;
		}
		if (dragging)
		{
			yaw += Input.GetAxis("Mouse X") * 4f;
			pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 4f, -75f, 85f);
			autoSpin = false;
		}
		float axis = Input.GetAxis("Mouse ScrollWheel");
		if (Mathf.Abs(axis) > 0.0001f)
		{
			zoom = Mathf.Clamp(zoom * (1f - axis * 1.4f), 0.35f, 3f);
		}
	}

	private void Update()
	{
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		HandleMouse();
		if (Input.GetKey(KeyCode.LeftArrow))
		{
			yaw -= 90f * unscaledDeltaTime;
			autoSpin = false;
		}
		if (Input.GetKey(KeyCode.RightArrow))
		{
			yaw += 90f * unscaledDeltaTime;
			autoSpin = false;
		}
		if (Input.GetKey(KeyCode.UpArrow))
		{
			pitch = Mathf.Clamp(pitch + 60f * unscaledDeltaTime, -75f, 85f);
			autoSpin = false;
		}
		if (Input.GetKey(KeyCode.DownArrow))
		{
			pitch = Mathf.Clamp(pitch - 60f * unscaledDeltaTime, -75f, 85f);
			autoSpin = false;
		}
		if (Input.GetKeyDown(KeyCode.Space))
		{
			autoSpin = !autoSpin;
		}
		if (Input.GetKeyDown(KeyCode.R))
		{
			pitch = 16f;
			zoom = 1f;
			autoSpin = true;
		}
		if (autoSpin && !dragging)
		{
			yaw += 22f * unscaledDeltaTime;
		}
		if (!(cam == null))
		{
			Quaternion quaternion = Quaternion.Euler(pitch, yaw, 0f);
			float num = dist * zoom;
			Vector3 vector = center + quaternion * new Vector3(0f, 0f, 0f - num);
			cam.transform.position = vector;
			cam.transform.rotation = Quaternion.LookRotation(center - vector);
		}
	}

	public bool DrawGUI()
	{
		EngineerUI.ModalBackdrop(Lang.T("ПРОСМОТР МОДЕЛЕЙ", "MODEL VIEWER"), retainScene: true);
		float num = UI.W * 0.74f;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 34,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.color = new Color(0.6f, 0.9f, 0.5f);
		GUI.Label(new Rect(num - 320f, 26f, 640f, 44f), Lang.T("ПРОСМОТР МОДЕЛЕЙ", "MODEL VIEWER"), style);
		GUI.color = Color.white;
		GUIStyle style2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 24,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.Label(new Rect(num - 320f, 74f, 640f, 34f), string.Format("[{0}]  {1}   ·   {2} {3}", type, ModelName, Lang.T("уровень", "level"), level), style2);
		GUIStyle style3 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 22,
			fontStyle = FontStyle.Bold
		};
		GUIStyle style4 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 16,
			fontStyle = FontStyle.Bold
		};
		float num2 = UI.H - 150f;
		GUI.Label(new Rect(num - 260f, num2 - 26f, 520f, 22f), Lang.T("Тип постройки", "Build type"), new GUIStyle(GUI.skin.label)
		{
			alignment = TextAnchor.MiddleCenter,
			fontSize = 14
		});
		if (EngineerUI.Button(new Rect(num - 260f, num2, 90f, 46f), "◀", style3))
		{
			type = (type + 46) % 47;
			level = 1;
			Rebuild();
		}
		if (EngineerUI.Button(new Rect(num + 170f, num2, 90f, 46f), "▶", style3))
		{
			type = (type + 1) % 47;
			level = 1;
			Rebuild();
		}
		float y = UI.H - 90f;
		if (EngineerUI.Button(new Rect(num - 160f, y, 70f, 40f), Lang.T("◀ ур.", "◀ lvl"), style4))
		{
			level = Mathf.Max(1, level - 1);
			Rebuild();
		}
		if (EngineerUI.Button(new Rect(num + 90f, y, 70f, 40f), Lang.T("ур. ▶", "lvl ▶"), style4))
		{
			level = Mathf.Min(3, level + 1);
			Rebuild();
		}
		bool result = EngineerUI.Button(new Rect(num - 70f, UI.H - 44f, 140f, 38f), Lang.T("Назад", "Back"), style4);
		if (Input.GetKeyDown(KeyCode.Escape))
		{
			result = true;
		}
		GUIStyle style5 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 13,
			alignment = TextAnchor.MiddleCenter
		};
		GUI.color = new Color(0.8f, 0.85f, 0.9f);
		GUI.Label(new Rect(num - 420f, UI.H - 176f, 840f, 20f), Lang.T("Крути мышью (зажми ЛКМ) · колесо — приблизить · ←→↑↓ — тоже крутит · Пробел — автоповорот · R — сброс · Esc — назад", "Drag with LMB to rotate · wheel to zoom · arrows rotate too · Space — auto-spin · R — reset · Esc to go back"), style5);
		GUI.color = Color.white;
		return result;
	}

	public void Cleanup()
	{
		if (cam != null)
		{
			cam.rect = savedRect;
			cam.clearFlags = savedFlags;
			cam.backgroundColor = savedBg;
			cam.transform.position = savedPos;
			cam.transform.rotation = savedRot;
		}
		Object.Destroy(base.gameObject);
	}
}
