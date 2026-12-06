using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

public sealed class RuntimeMapEditor : MonoBehaviour
{
	private bool resizingHandle;

	private Vector3 handleSigns;

	private Quaternion handleRotation;

	private static readonly Vector2[] handleCorners = new Vector2[8]
	{
		new Vector2(-1f, -1f),
		new Vector2(0f, -1f),
		new Vector2(1f, -1f),
		new Vector2(-1f, 0f),
		new Vector2(1f, 0f),
		new Vector2(-1f, 1f),
		new Vector2(0f, 1f),
		new Vector2(1f, 1f)
	};

	public static RuntimeMapEditor Active;

	public UserMapDocument Document;

	public Action<UserMapDocument> onPlay;

	public Action onClose;

	private const int Layer = 30;

	private readonly Camera[] cameras = new Camera[4];

	private readonly RenderTexture[] targets = new RenderTexture[4];

	private readonly Rect[] views = new Rect[4];

	private Transform content;

	private Material lines;

	private GUISkin editorSkin;

	private readonly Stack<string> undo = new Stack<string>();

	private readonly Stack<string> redo = new Stack<string>();

	private Vector2 sidebarScroll;

	private Vector2 textureScroll;

	private Vector2 fileScroll;

	private int selected = -2;

	private int face;

	private int tool;

	private int entityType;

	private bool selectedEntity;

	private bool allFaces = true;

	private bool dirty;

	private bool showTextures;

	private bool showFiles;

	private bool confirmDiscard;

	private string materialName = "Бетон";

	private string search = "";

	private string category = "Все";

	private string status = "B — браш · V — выбор · T — текстуры · СКМ — панорама · колесо — масштаб";

	private string positionText = "0 0 0";

	private string sizeText = "2 2 2";

	private string rotationText = "0 0 0";

	private string tileText = "2";

	private string entityText = "0";

	private string importPath = "";

	private float grid = 1f;

	private bool snap = true;

	private bool dragging;

	private Vector3 dragStart;

	private Vector3 initialPosition;

	private Vector3 initialSize;

	private int dragView;

	private UserMapBrush created;

	private string[] toolNames = new string[8] { "Выбор [V]", "Браш [B]", "Переместить", "Размер", "Текстура [T]", "Игрок", "Спавн зомби", "Постройка" };

	private Texture2D editorDiagonal;

	private void HandleAxes(int view, UserMapBrush brush, out int horizontal, out int vertical)
	{
		Quaternion quaternion = Quaternion.Euler(brush.rotation);
		horizontal = 0;
		vertical = 1;
		float num = -1f;
		for (int i = 0; i < 3; i++)
		{
			Vector3 zero = Vector3.zero;
			zero[i] = 1f;
			float num2 = Mathf.Abs(Vector3.Dot(quaternion * zero, cameras[view].transform.right));
			if (num2 > num)
			{
				num = num2;
				horizontal = i;
			}
		}
		num = -1f;
		for (int j = 0; j < 3; j++)
		{
			if (j != horizontal)
			{
				Vector3 zero2 = Vector3.zero;
				zero2[j] = 1f;
				float num3 = Mathf.Abs(Vector3.Dot(quaternion * zero2, cameras[view].transform.up));
				if (num3 > num)
				{
					num = num3;
					vertical = j;
				}
			}
		}
	}

	private Vector3 HandleSign(int view, UserMapBrush brush, int index)
	{
		HandleAxes(view, brush, out var horizontal, out var vertical);
		Vector3 zero = Vector3.zero;
		zero[horizontal] = handleCorners[index].x;
		zero[vertical] = handleCorners[index].y;
		return zero;
	}

	private Vector2 HandleScreen(int view, UserMapBrush brush, Vector3 sign)
	{
		Vector3 position = brush.position + Quaternion.Euler(brush.rotation) * Vector3.Scale(brush.size * 0.5f, sign);
		Vector3 vector = cameras[view].WorldToViewportPoint(position);
		Vector2 result = new Vector2(views[view].x + vector.x * views[view].width, views[view].y + (1f - vector.y) * views[view].height);
		Vector3 vector2 = cameras[view].WorldToViewportPoint(brush.position);
		for (int i = 0; i < 3; i++)
		{
			if (sign[i] != 0f)
			{
				Vector3 zero = Vector3.zero;
				zero[i] = sign[i];
				Vector3 vector3 = cameras[view].WorldToViewportPoint(brush.position + Quaternion.Euler(brush.rotation) * zero);
				result += new Vector2((vector3.x - vector2.x) * views[view].width, (0f - (vector3.y - vector2.y)) * views[view].height).normalized * 8f;
			}
		}
		return result;
	}

	private bool BeginHandleResize(int view, Vector2 mouse)
	{
		UserMapBrush userMapBrush = Brush();
		if (view == 0 || userMapBrush == null || (tool != 0 && tool != 2 && tool != 3))
		{
			return false;
		}
		int num = -1;
		float num2 = float.PositiveInfinity;
		for (int i = 0; i < 8; i++)
		{
			Vector3 sign = HandleSign(view, userMapBrush, i);
			Vector2 vector = HandleScreen(view, userMapBrush, sign);
			if (new Rect(vector.x - 7f, vector.y - 7f, 14f, 14f).Contains(mouse))
			{
				float sqrMagnitude = (vector - mouse).sqrMagnitude;
				if (sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					num = i;
				}
			}
		}
		if (num >= 0)
		{
			Vector3 vector2 = HandleSign(view, userMapBrush, num);
			PushUndo();
			resizingHandle = true;
			dragging = true;
			dragView = view;
			created = null;
			initialPosition = userMapBrush.position;
			initialSize = userMapBrush.size;
			handleSigns = vector2;
			handleRotation = Quaternion.Euler(userMapBrush.rotation);
			dragStart = HandlePlanePoint(view, mouse, initialPosition);
			status = "Размер: тяни квадрат · противоположная сторона закреплена · Ctrl+Z — отмена";
			return true;
		}
		return false;
	}

	private Vector3 HandlePlanePoint(int view, Vector2 mouse, Vector3 anchor)
	{
		Ray ray = ViewRay(view, mouse);
		if (!new Plane(cameras[view].transform.forward, anchor).Raycast(ray, out float enter))
		{
			return anchor;
		}
		return ray.GetPoint(enter);
	}

	public static void ResizeFromHandle(Vector3 position, Vector3 size, Quaternion rotation, Vector3 signs, Vector3 localDelta, float step, out Vector3 newPosition, out Vector3 newSize)
	{
		Vector3 zero = Vector3.zero;
		newSize = size;
		float num = ((step > 0f) ? step : 0.1f);
		for (int i = 0; i < 3; i++)
		{
			if (signs[i] != 0f)
			{
				float num2 = ((step > 0f) ? (Mathf.Round(localDelta[i] / step) * step) : localDelta[i]);
				float num3 = (0f - signs[i]) * size[i] * 0.5f;
				float b = signs[i] * size[i] * 0.5f + num2;
				b = ((signs[i] > 0f) ? Mathf.Max(num3 + num, b) : Mathf.Min(num3 - num, b));
				newSize[i] = Mathf.Abs(b - num3);
				zero[i] = (b + num3) * 0.5f;
			}
		}
		newPosition = position + rotation * zero;
	}

	private void DragResizeHandle(Vector2 mouse)
	{
		UserMapBrush userMapBrush = Brush();
		if (userMapBrush != null)
		{
			Vector3 localDelta = Quaternion.Inverse(handleRotation) * (HandlePlanePoint(dragView, mouse, initialPosition) - dragStart);
			ResizeFromHandle(initialPosition, initialSize, handleRotation, handleSigns, localDelta, snap ? grid : 0f, out userMapBrush.position, out userMapBrush.size);
			Rebuild();
			Fields();
		}
	}

	private void DrawResizeHandles(int view)
	{
		UserMapBrush userMapBrush = Brush();
		if (view == 0 || userMapBrush == null || (tool != 0 && tool != 2 && tool != 3) || showTextures || showFiles || confirmDiscard)
		{
			return;
		}
		GUI.BeginGroup(views[view]);
		for (int i = 0; i < 8; i++)
		{
			Vector2 vector = HandleScreen(view, userMapBrush, HandleSign(view, userMapBrush, i)) - views[view].position;
			if (!(vector.y < 29f))
			{
				GUI.color = Color.black;
				GUI.DrawTexture(new Rect(vector.x - 6f, vector.y - 6f, 12f, 12f), Texture2D.whiteTexture);
				GUI.color = (resizingHandle ? new Color(1f, 0.7f, 0.2f) : Color.white);
				GUI.DrawTexture(new Rect(vector.x - 4f, vector.y - 4f, 8f, 8f), Texture2D.whiteTexture);
			}
		}
		GUI.color = Color.white;
		GUI.EndGroup();
	}

	private void FocusSelection()
	{
		UserMapBrush userMapBrush = Brush();
		UserMapEntity userMapEntity = Entity();
		Vector3 vector = userMapBrush?.position ?? userMapEntity?.position ?? Document.playerSpawn;
		float num = ((userMapBrush != null) ? Mathf.Max(userMapBrush.size.x, userMapBrush.size.y, userMapBrush.size.z) : 8f);
		for (int i = 1; i < 4; i++)
		{
			cameras[i].transform.position = vector - cameras[i].transform.forward * 2048f;
			cameras[i].orthographicSize = Mathf.Max(5f, num * 0.7f);
		}
		cameras[0].transform.position = vector + new Vector3(1f, 0.8f, -1f).normalized * Mathf.Max(12f, num * 1.6f);
		cameras[0].transform.LookAt(vector);
	}

	private void ExpandGround()
	{
		UserMapBrush userMapBrush = null;
		foreach (UserMapBrush brush in Document.brushes)
		{
			if (brush.position.y <= 0f && brush.size.y <= 2f && brush.rotation == Vector3.zero && (userMapBrush == null || brush.size.x * brush.size.z > userMapBrush.size.x * userMapBrush.size.z))
			{
				userMapBrush = brush;
			}
		}
		if (userMapBrush == null)
		{
			AddBrush(new Vector3(0f, -0.5f, 0f), new Vector3(256f, 1f, 256f));
		}
		else
		{
			PushUndo();
			userMapBrush.size.x = Mathf.Max(256f, userMapBrush.size.x);
			userMapBrush.size.z = Mathf.Max(256f, userMapBrush.size.z);
			selected = userMapBrush.id;
			selectedEntity = false;
			Rebuild();
			Fields();
		}
		FocusSelection();
		status = "Площадка расширена до 256 × 256 м · Ctrl+Z — отмена";
	}

	private void DrawEditorGrid(int view)
	{
		Camera camera = cameras[view];
		float num = grid;
		float num2 = ((view == 0) ? 256f : (camera.orthographicSize * Mathf.Max(1f, camera.aspect) * 1.2f));
		float num3 = ((view == 0) ? 2f : (camera.orthographicSize * 2f / Mathf.Max(1f, views[view].height) * 18f));
		while (num < num3 || num2 * 2f / num > 256f)
		{
			num *= 2f;
		}
		Vector3 position = camera.transform.position;
		float num4 = ((view == 3) ? position.z : position.x);
		float num5 = ((view < 2) ? position.z : position.y);
		float num6 = Mathf.Floor((num4 - num2) / num) * num;
		float num7 = Mathf.Ceil((num4 + num2) / num) * num;
		float num8 = Mathf.Floor((num5 - num2) / num) * num;
		float num9 = Mathf.Ceil((num5 + num2) / num) * num;
		for (float num10 = num6; num10 <= num7; num10 += num)
		{
			GL.Color((Mathf.Abs(num10) < 0.001f) ? new Color(0.35f, 0.5f, 0.65f, 0.6f) : new Color(0.35f, 0.38f, 0.42f, (view == 0) ? 0.18f : 0.35f));
			if (view < 2)
			{
				GL.Vertex3(num10, 0.01f, num8);
				GL.Vertex3(num10, 0.01f, num9);
			}
			else if (view == 2)
			{
				GL.Vertex3(num10, num8, 0f);
				GL.Vertex3(num10, num9, 0f);
			}
			else
			{
				GL.Vertex3(0f, num8, num10);
				GL.Vertex3(0f, num9, num10);
			}
		}
		for (float num11 = num8; num11 <= num9; num11 += num)
		{
			GL.Color((Mathf.Abs(num11) < 0.001f) ? new Color(0.35f, 0.5f, 0.65f, 0.6f) : new Color(0.35f, 0.38f, 0.42f, (view == 0) ? 0.18f : 0.35f));
			if (view < 2)
			{
				GL.Vertex3(num6, 0.01f, num11);
				GL.Vertex3(num7, 0.01f, num11);
			}
			else if (view == 2)
			{
				GL.Vertex3(num6, num11, 0f);
				GL.Vertex3(num7, num11, 0f);
			}
			else
			{
				GL.Vertex3(0f, num11, num6);
				GL.Vertex3(0f, num11, num7);
			}
		}
	}

	public static RuntimeMapEditor Open(UserMapDocument doc, Action<UserMapDocument> play, Action close)
	{
		RuntimeMapEditor runtimeMapEditor = new GameObject("Runtime brush map editor").AddComponent<RuntimeMapEditor>();
		runtimeMapEditor.Document = (doc ?? UserMapDocument.New()).Copy();
		runtimeMapEditor.onPlay = play;
		runtimeMapEditor.onClose = close;
		runtimeMapEditor.Initialize();
		return runtimeMapEditor;
	}

	private void Initialize()
	{
		Active = this;
		Time.timeScale = 1f;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		lines = new Material(Resources.Load<Shader>("EditorLines"));
		for (int i = 0; i < 4; i++)
		{
			GameObject obj = new GameObject("Editor view " + i);
			obj.transform.SetParent(base.transform, worldPositionStays: false);
			Camera camera = obj.AddComponent<Camera>();
			camera.cullingMask = ((i == 0) ? 1073741824 : 0);
			camera.clearFlags = CameraClearFlags.Color;
			camera.backgroundColor = new Color(0.09f, 0.105f, 0.12f);
			camera.nearClipPlane = 0.1f;
			camera.farClipPlane = 8192f;
			camera.orthographic = i > 0;
			camera.orthographicSize = 160f;
			camera.fieldOfView = 65f;
			cameras[i] = camera;
		}
		cameras[0].transform.position = new Vector3(27f, 24f, -32f);
		cameras[0].transform.LookAt(Vector3.zero);
		cameras[1].transform.position = new Vector3(0f, 2048f, 0f);
		cameras[1].transform.rotation = Quaternion.Euler(90f, 0f, 0f);
		cameras[2].transform.position = new Vector3(0f, 12f, -2048f);
		cameras[2].transform.rotation = Quaternion.identity;
		cameras[3].transform.position = new Vector3(2048f, 12f, 0f);
		cameras[3].transform.rotation = Quaternion.Euler(0f, -90f, 0f);
		GameObject obj2 = new GameObject("Editor light");
		obj2.transform.SetParent(base.transform, worldPositionStays: false);
		obj2.transform.rotation = Quaternion.Euler(48f, -25f, 0f);
		Light light = obj2.AddComponent<Light>();
		light.type = LightType.Directional;
		light.intensity = 1.1f;
		light.cullingMask = 1073741824;
		Rebuild();
		Layout();
	}

	private void Layout()
	{
		float num = 6f;
		float num2 = 8f;
		float num3 = Mathf.Max(320f, (float)Screen.width * 0.65f - 12f);
		float num4 = Mathf.Max(250f, (float)Screen.height - num2 - 26f);
		for (int i = 0; i < 4; i++)
		{
			views[i] = new Rect(num + (float)(i % 2) * (num3 * 0.5f + 2f), num2 + (float)(i / 2) * (num4 * 0.5f + 2f), num3 * 0.5f - 2f, num4 * 0.5f - 2f);
			int num5 = Mathf.Max(32, (int)views[i].width);
			int num6 = Mathf.Max(32, (int)views[i].height);
			if (targets[i] == null || targets[i].width != num5 || targets[i].height != num6)
			{
				if (targets[i] != null)
				{
					cameras[i].targetTexture = null;
					targets[i].Release();
					UnityEngine.Object.Destroy(targets[i]);
				}
				targets[i] = new RenderTexture(num5, num6, 24)
				{
					name = "Editor viewport " + i
				};
				targets[i].Create();
				cameras[i].targetTexture = targets[i];
			}
		}
	}

	private void PushUndo()
	{
		undo.Push(JsonUtility.ToJson(Document));
		if (undo.Count > 50)
		{
			string[] array = undo.ToArray();
			undo.Clear();
			for (int num = 49; num >= 0; num--)
			{
				undo.Push(array[num]);
			}
		}
		redo.Clear();
		dirty = true;
	}

	public void Undo()
	{
		if (undo.Count != 0)
		{
			redo.Push(JsonUtility.ToJson(Document));
			Document = JsonUtility.FromJson<UserMapDocument>(undo.Pop());
			dirty = true;
			selected = -2;
			Rebuild();
		}
	}

	public void Redo()
	{
		if (redo.Count != 0)
		{
			undo.Push(JsonUtility.ToJson(Document));
			Document = JsonUtility.FromJson<UserMapDocument>(redo.Pop());
			dirty = true;
			selected = -2;
			Rebuild();
		}
	}

	public int AddBrush(Vector3 position, Vector3 size)
	{
		PushUndo();
		UserMapBrush userMapBrush = new UserMapBrush
		{
			id = Document.nextId++,
			position = position,
			size = size
		};
		for (int i = 0; i < 6; i++)
		{
			userMapBrush.materials[i] = materialName;
		}
		Document.brushes.Add(userMapBrush);
		selected = userMapBrush.id;
		selectedEntity = false;
		Rebuild();
		Fields();
		return userMapBrush.id;
	}

	public void Paint(string name, bool entireBrush, int selectedFace = 0)
	{
		materialName = name;
		UserMapBrush userMapBrush = Brush();
		if (userMapBrush == null)
		{
			return;
		}
		PushUndo();
		for (int i = 0; i < 6; i++)
		{
			if (entireBrush || i == selectedFace)
			{
				userMapBrush.materials[i] = name;
			}
		}
		Rebuild();
	}

	private UserMapBrush Brush()
	{
		if (!selectedEntity)
		{
			return Document.brushes.Find((UserMapBrush b) => b.id == selected);
		}
		return null;
	}

	private UserMapEntity Entity()
	{
		if (!selectedEntity)
		{
			return null;
		}
		return Document.entities.Find((UserMapEntity e) => e.id == selected);
	}

	public void Rebuild()
	{
		if (content != null)
		{
			content.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(content.gameObject);
		}
		content = new GameObject("Editable map geometry").transform;
		content.SetParent(base.transform, worldPositionStays: false);
		foreach (UserMapBrush brush in Document.brushes)
		{
			UserBrushMesh.Create(brush, content, 30);
		}
		Marker(-1, Document.playerSpawn, new Color(0.2f, 0.7f, 1f), "Игрок");
		foreach (UserMapEntity entity in Document.entities)
		{
			if (entity.kind == "enemy")
			{
				Marker(entity.id, entity.position, new Color(1f, 0.3f, 0.15f), "Спавн зомби");
				continue;
			}
			GameObject gameObject = new GameObject("Object " + entity.id);
			gameObject.transform.SetParent(content, worldPositionStays: false);
			gameObject.transform.position = entity.position;
			gameObject.transform.rotation = Quaternion.Euler(entity.rotation);
			Models.BuildVisual(entity.type, 1).transform.SetParent(gameObject.transform, worldPositionStays: false);
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = 30;
			}
			gameObject.AddComponent<BoxCollider>().size = new Vector3(2f, 3f, 2f);
			UserMapPick userMapPick = gameObject.AddComponent<UserMapPick>();
			userMapPick.id = entity.id;
			userMapPick.entity = true;
		}
	}

	private void Marker(int id, Vector3 position, Color color, string name)
	{
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		FieldScene.Changed(obj);
		obj.name = name;
		obj.layer = 30;
		obj.transform.SetParent(content, worldPositionStays: false);
		obj.transform.position = position;
		obj.transform.localScale = new Vector3(0.7f, 1f, 0.7f);
		GameBootstrap.SetColor(obj, color);
		UserMapPick userMapPick = obj.AddComponent<UserMapPick>();
		userMapPick.id = id;
		userMapPick.entity = true;
	}

	private void Fields()
	{
		UserMapBrush userMapBrush = Brush();
		UserMapEntity userMapEntity = Entity();
		Vector3 v = ((selected == -1) ? Document.playerSpawn : (userMapBrush?.position ?? userMapEntity?.position ?? Vector3.zero));
		positionText = VectorText(v);
		sizeText = VectorText(userMapBrush?.size ?? (Vector3.one * 2f));
		rotationText = VectorText(userMapBrush?.rotation ?? userMapEntity?.rotation ?? Vector3.zero);
		tileText = (userMapBrush?.tileSize ?? 2f).ToString(CultureInfo.InvariantCulture);
	}

	private static string VectorText(Vector3 v)
	{
		return v.x.ToString("0.###", CultureInfo.InvariantCulture) + " " + v.y.ToString("0.###", CultureInfo.InvariantCulture) + " " + v.z.ToString("0.###", CultureInfo.InvariantCulture);
	}

	private static Vector3 ParseVector(string text)
	{
		string[] array = text.Split(new char[2] { ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
		if (array.Length != 3)
		{
			throw new Exception("Нужно три числа: X Y Z");
		}
		return new Vector3(Number(array[0]), Number(array[1]), Number(array[2]));
	}

	private static float Number(string s)
	{
		return float.Parse(s.Replace(',', '.'), CultureInfo.InvariantCulture);
	}

	private void ApplyFields()
	{
		Vector3 vector = ParseVector(positionText);
		Vector3 size = ParseVector(sizeText);
		Vector3 rotation = ParseVector(rotationText);
		float num = Number(tileText);
		if (size.x < 0.1f || size.y < 0.1f || size.z < 0.1f || num < 0.1f || num > 128f || float.IsNaN(vector.sqrMagnitude + size.sqrMagnitude + rotation.sqrMagnitude + num) || float.IsInfinity(vector.sqrMagnitude + size.sqrMagnitude + rotation.sqrMagnitude + num))
		{
			throw new Exception("Проверь координаты и положительный размер");
		}
		PushUndo();
		if (selected == -1)
		{
			Document.playerSpawn = vector;
		}
		else if (Brush() != null)
		{
			UserMapBrush userMapBrush = Brush();
			userMapBrush.position = vector;
			userMapBrush.size = size;
			userMapBrush.rotation = rotation;
			userMapBrush.tileSize = num;
		}
		else if (Entity() != null)
		{
			Entity().position = vector;
			Entity().rotation = rotation;
		}
		Rebuild();
		status = "Свойства применены";
	}

	private void Delete()
	{
		if (selected == -2 || selected == -1)
		{
			return;
		}
		PushUndo();
		if (selectedEntity)
		{
			Document.entities.RemoveAll((UserMapEntity e) => e.id == selected);
		}
		else
		{
			Document.brushes.RemoveAll((UserMapBrush b) => b.id == selected);
		}
		selected = -2;
		Rebuild();
	}

	private void Duplicate()
	{
		if (Brush() != null)
		{
			UserMapBrush userMapBrush = JsonUtility.FromJson<UserMapBrush>(JsonUtility.ToJson(Brush()));
			PushUndo();
			userMapBrush.id = Document.nextId++;
			userMapBrush.position += Vector3.right * grid;
			Document.brushes.Add(userMapBrush);
			selected = userMapBrush.id;
			Rebuild();
			Fields();
		}
		else if (Entity() != null)
		{
			UserMapEntity userMapEntity = JsonUtility.FromJson<UserMapEntity>(JsonUtility.ToJson(Entity()));
			PushUndo();
			userMapEntity.id = Document.nextId++;
			userMapEntity.position += Vector3.right * grid;
			Document.entities.Add(userMapEntity);
			selected = userMapEntity.id;
			Rebuild();
			Fields();
		}
	}

	private Vector3 Snap(Vector3 v)
	{
		if (!snap)
		{
			return v;
		}
		return new Vector3(Mathf.Round(v.x / grid) * grid, Mathf.Round(v.y / grid) * grid, Mathf.Round(v.z / grid) * grid);
	}

	private Ray ViewRay(int index, Vector2 point)
	{
		return cameras[index].ViewportPointToRay(new Vector3((point.x - views[index].x) / views[index].width, 1f - (point.y - views[index].y) / views[index].height, 0f));
	}

	private Vector3 PlanePoint(int index, Vector2 mouse, Vector3 anchor)
	{
		Vector3 vector;
		switch (index)
		{
		default:
			vector = Vector3.right;
			break;
		case 2:
			vector = Vector3.forward;
			break;
		case 0:
		case 1:
			vector = Vector3.up;
			break;
		}
		Vector3 inNormal = vector;
		Plane plane = new Plane(inNormal, anchor);
		Ray ray = ViewRay(index, mouse);
		if (!plane.Raycast(ray, out float enter))
		{
			return anchor;
		}
		return ray.GetPoint(enter);
	}

	private void InputView(int index, Event ev)
	{
		if (showTextures || showFiles || confirmDiscard)
		{
			return;
		}
		Camera camera = cameras[index];
		if (ev.type == EventType.ScrollWheel)
		{
			if (index == 0)
			{
				camera.transform.position += camera.transform.forward * ((0f - ev.delta.y) * 2f);
			}
			else
			{
				camera.orthographicSize = Mathf.Clamp(camera.orthographicSize * (1f + ev.delta.y * 0.07f), 2f, 2000f);
			}
			ev.Use();
		}
		if (ev.type == EventType.MouseDrag && ev.button == 2)
		{
			float num = ((index == 0) ? 0.07f : (camera.orthographicSize * 2f / views[index].height));
			camera.transform.position += (-camera.transform.right * ev.delta.x + camera.transform.up * ev.delta.y) * num;
			ev.Use();
		}
		if (ev.type == EventType.MouseDrag && ev.button == 1 && index == 0)
		{
			Vector3 eulerAngles = camera.transform.eulerAngles;
			eulerAngles.x = Mathf.Clamp(Mathf.DeltaAngle(0f, eulerAngles.x) + ev.delta.y * 0.3f, -85f, 85f);
			eulerAngles.y += ev.delta.x * 0.3f;
			camera.transform.rotation = Quaternion.Euler(eulerAngles.x, eulerAngles.y, 0f);
			ev.Use();
		}
		if (ev.type != EventType.MouseDown || ev.button != 0)
		{
			return;
		}
		GUI.FocusControl(null);
		if (BeginHandleResize(index, ev.mousePosition))
		{
			ev.Use();
			return;
		}
		RaycastHit hitInfo;
		bool flag = Physics.Raycast(ViewRay(index, ev.mousePosition), out hitInfo, 1000f, 1073741824);
		UserMapPick userMapPick = (flag ? hitInfo.collider.GetComponentInParent<UserMapPick>() : null);
		if (tool == 1)
		{
			dragStart = Snap(PlanePoint(index, ev.mousePosition, Vector3.zero));
			int id = AddBrush(dragStart + Vector3.up * grid * 0.5f, Vector3.one * grid);
			created = Document.brushes.Find((UserMapBrush b) => b.id == id);
			dragging = true;
			dragView = index;
		}
		else if (tool >= 5)
		{
			Vector3 vector = Snap(flag ? hitInfo.point : PlanePoint(index, ev.mousePosition, Vector3.zero));
			PushUndo();
			if (tool == 5)
			{
				Document.playerSpawn = vector + Vector3.up * 1.5f;
				selected = -1;
				selectedEntity = true;
			}
			else
			{
				UserMapEntity userMapEntity = new UserMapEntity
				{
					id = Document.nextId++,
					kind = ((tool == 6) ? "enemy" : "building"),
					type = Mathf.Clamp(entityType, 0, 57),
					position = vector + ((tool == 6) ? (Vector3.up * 1.5f) : Vector3.zero)
				};
				Document.entities.Add(userMapEntity);
				selected = userMapEntity.id;
				selectedEntity = true;
			}
			Rebuild();
			Fields();
		}
		else if (userMapPick != null)
		{
			selected = userMapPick.id;
			selectedEntity = userMapPick.entity;
			face = Mathf.Clamp(hitInfo.triangleIndex / 2, 0, 5);
			Fields();
			if (tool == 4)
			{
				Paint(materialName, allFaces, face);
			}
			else if (tool == 2 || tool == 3)
			{
				PushUndo();
				initialPosition = ((selected == -1) ? Document.playerSpawn : ((Brush() != null) ? Brush().position : Entity().position));
				initialSize = ((Brush() != null) ? Brush().size : Vector3.one);
				dragStart = PlanePoint(index, ev.mousePosition, initialPosition);
				dragging = true;
				dragView = index;
			}
		}
		else
		{
			selected = -2;
		}
		ev.Use();
	}

	private void Drag(Event ev)
	{
		if (!dragging)
		{
			return;
		}
		if (ev.type == EventType.MouseDrag && ev.button == 0)
		{
			if (resizingHandle)
			{
				DragResizeHandle(ev.mousePosition);
				ev.Use();
				return;
			}
			Vector3 vector = PlanePoint(dragView, ev.mousePosition, (created != null) ? Vector3.zero : initialPosition);
			Vector3 vector2 = Snap(vector - dragStart);
			if (created != null)
			{
				Vector3 vector3 = Vector3.Min(dragStart, dragStart + vector2);
				Vector3 vector4 = Vector3.Max(dragStart, dragStart + vector2);
				Vector3 vector5 = vector4 - vector3;
				if (dragView < 2)
				{
					vector5.y = grid;
					vector3.y = 0f;
					vector4.y = grid;
				}
				else if (dragView == 2)
				{
					vector5.z = grid;
					vector4.z = vector3.z + grid;
				}
				else
				{
					vector5.x = grid;
					vector4.x = vector3.x + grid;
				}
				vector5 = new Vector3(Mathf.Max(grid, vector5.x), Mathf.Max(grid, vector5.y), Mathf.Max(grid, vector5.z));
				created.size = vector5;
				created.position = vector3 + vector5 * 0.5f;
			}
			else if (tool == 3 && Brush() != null)
			{
				Brush().size = new Vector3(Mathf.Max(grid, initialSize.x + vector2.x), Mathf.Max(grid, initialSize.y + vector2.y), Mathf.Max(grid, initialSize.z + vector2.z));
			}
			else if (selected == -1)
			{
				Document.playerSpawn = initialPosition + vector2;
			}
			else if (Brush() != null)
			{
				Brush().position = initialPosition + vector2;
			}
			else if (Entity() != null)
			{
				Entity().position = initialPosition + vector2;
			}
			Rebuild();
			Fields();
			ev.Use();
		}
		if (ev.type == EventType.MouseUp && ev.button == 0)
		{
			dragging = false;
			resizingHandle = false;
			created = null;
			ev.Use();
		}
	}

	private void Update()
	{
		if (!showFiles && !showTextures && Input.GetMouseButton(1) && views[0].Contains(new Vector2(Input.mousePosition.x, (float)Screen.height - Input.mousePosition.y)))
		{
			float num = (float)(Input.GetKey(KeyCode.LeftShift) ? 30 : 12) * Time.unscaledDeltaTime;
			cameras[0].transform.position += (cameras[0].transform.forward * (Input.GetKey(KeyCode.W) ? 1 : (Input.GetKey(KeyCode.S) ? (-1) : 0)) + cameras[0].transform.right * (Input.GetKey(KeyCode.D) ? 1 : (Input.GetKey(KeyCode.A) ? (-1) : 0)) + Vector3.up * (Input.GetKey(KeyCode.E) ? 1 : (Input.GetKey(KeyCode.Q) ? (-1) : 0))) * num;
		}
	}

	private void Safe(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			status = ex.Message;
			Debug.LogWarning("Map editor: " + ex.Message);
		}
	}

	public void Save()
	{
		string text = UserMapFiles.Save(Document);
		dirty = false;
		status = "Сохранено: " + text;
	}

	private void Close()
	{
		onClose?.Invoke();
		UnityEngine.Object.Destroy(base.gameObject);
	}

	public void Play()
	{
		Document.Validate();
		Save();
		onPlay?.Invoke(Document.Copy());
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private void RequestNew()
	{
		if (dirty)
		{
			confirmDiscard = true;
		}
		else
		{
			NewDocument();
		}
	}

	private void NewDocument()
	{
		Document = UserMapDocument.New();
		undo.Clear();
		redo.Clear();
		selected = -2;
		dirty = false;
		Rebuild();
	}

	private void OnGUI()
	{
		GUI.matrix = Matrix4x4.identity;
		GUI.depth = -50;
		EngineerUI.Apply();
		GUI.color = new Color(0.14f, 0.15f, 0.17f);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
		GUI.color = Color.white;
		if (editorDiagonal == null)
		{
			editorDiagonal = EngineerUI.Diagonal(0.7f, 0.66f, EngineerUI.Ink);
		}
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), editorDiagonal);
		GUISkin skin = GUI.skin;
		if (editorSkin == null)
		{
			GUISkin obj = UnityEngine.Object.Instantiate(GUI.skin);
			FieldScene.Cloned(obj);
			editorSkin = obj;
			editorSkin.label.fontSize = 14;
			editorSkin.button.fontSize = 14;
			editorSkin.textField.fontSize = 14;
			editorSkin.toggle.fontSize = 14;
		}
		GUI.skin = editorSkin;
		GUI.enabled = !showTextures && !showFiles && !confirmDiscard;
		Layout();
		float x = (float)Screen.width * 0.72f;
		float width = (float)Screen.width * 0.27f - 8f;
		GUILayout.BeginArea(new Rect(x, 12f, width, Screen.height - 40));
		sidebarScroll = GUILayout.BeginScrollView(sidebarScroll);
		GUILayout.Label("РЕДАКТОР КАРТ");
		Document.name = EngineerUI.LayoutTextField(Document.name);
		GUILayout.BeginHorizontal();
		if (EngineerUI.LayoutButton("Новая"))
		{
			RequestNew();
		}
		if (EngineerUI.LayoutButton("Открыть"))
		{
			showFiles = true;
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal();
		if (EngineerUI.LayoutButton("Сохранить"))
		{
			Safe(Save);
		}
		if (EngineerUI.LayoutButton("Тест карты ▶"))
		{
			Safe(Play);
		}
		GUILayout.EndHorizontal();
		if (EngineerUI.LayoutButton("В меню"))
		{
			if (dirty)
			{
				confirmDiscard = true;
				status = "exit";
			}
			else
			{
				Close();
			}
		}
		GUILayout.BeginHorizontal();
		if (EngineerUI.LayoutButton("↶ Отменить"))
		{
			Undo();
		}
		if (EngineerUI.LayoutButton("↷ Повторить"))
		{
			Redo();
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal();
		if (EngineerUI.LayoutButton("Дубликат"))
		{
			Duplicate();
		}
		if (EngineerUI.LayoutButton("Удалить"))
		{
			Delete();
		}
		GUILayout.EndHorizontal();
		snap = EngineerUI.LayoutToggle(snap, "Привязка");
		GUILayout.BeginHorizontal();
		GUILayout.Label("Сетка " + grid.ToString("0.##"));
		if (EngineerUI.LayoutButton("−", GUILayout.Width(36f)))
		{
			grid = Mathf.Max(0.125f, grid * 0.5f);
		}
		if (EngineerUI.LayoutButton("+", GUILayout.Width(36f)))
		{
			grid = Mathf.Min(16f, grid * 2f);
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("ИНСТРУМЕНТЫ");
		tool = GUILayout.SelectionGrid(tool, toolNames, 1);
		if (EngineerUI.LayoutButton("Вписать выделение [F]"))
		{
			FocusSelection();
		}
		if (EngineerUI.LayoutButton("Площадка 256 × 256 м"))
		{
			ExpandGround();
		}
		if (EngineerUI.LayoutButton("Браузер текстур…"))
		{
			showTextures = true;
		}
		GUILayout.Label("Материал: " + materialName);
		allFaces = EngineerUI.LayoutToggle(allFaces, "На весь браш (иначе грань)");
		GUILayout.Space(8f);
		GUILayout.Label("ОБЪЕКТ #" + selected + (selectedEntity ? " · entity" : " · brush"));
		GUILayout.Label("Координаты X Y Z");
		positionText = EngineerUI.LayoutTextField(positionText);
		GUILayout.Label("Размер X Y Z");
		sizeText = EngineerUI.LayoutTextField(sizeText);
		GUILayout.Label("Углы X Y Z");
		rotationText = EngineerUI.LayoutTextField(rotationText);
		GUILayout.Label("Размер плитки, м");
		tileText = EngineerUI.LayoutTextField(tileText);
		if (EngineerUI.LayoutButton("Применить свойства"))
		{
			Safe(ApplyFields);
		}
		if (tool == 7)
		{
			GUILayout.Label("Тип постройки 0–57");
			entityText = EngineerUI.LayoutTextField(entityText);
			int.TryParse(entityText, out entityType);
			entityType = Mathf.Clamp(entityType, 0, 57);
			GUILayout.Label(PlayerController.BuildName(entityType));
		}
		GUILayout.Space(8f);
		GUILayout.Label("ОБЪЕКТЫ КАРТЫ");
		foreach (UserMapBrush brush in Document.brushes)
		{
			if (EngineerUI.LayoutButton("Браш #" + brush.id + ((selected == brush.id) ? " ◀" : "")))
			{
				selected = brush.id;
				selectedEntity = false;
				Fields();
			}
		}
		foreach (UserMapEntity entity in Document.entities)
		{
			if (EngineerUI.LayoutButton(entity.kind + " #" + entity.id))
			{
				selected = entity.id;
				selectedEntity = true;
				Fields();
			}
		}
		if (EngineerUI.LayoutButton("Точка игрока"))
		{
			selected = -1;
			selectedEntity = true;
			Fields();
		}
		GUILayout.EndScrollView();
		GUILayout.EndArea();
		string[] array = new string[4] { "3D · ПКМ + WASD / Q E", "ВИД СВЕРХУ · X/Z", "ВИД СПЕРЕДИ · X/Y", "ВИД СБОКУ · Z/Y" };
		Event current3 = Event.current;
		for (int i = 0; i < 4; i++)
		{
			GUI.DrawTexture(views[i], targets[i], ScaleMode.StretchToFill);
			GUI.color = new Color(0f, 0f, 0f, 0.7f);
			GUI.DrawTexture(new Rect(views[i].x, views[i].y, views[i].width, 23f), Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUI.Label(new Rect(views[i].x + 6f, views[i].y + 2f, views[i].width - 12f, 21f), array[i]);
			DrawResizeHandles(i);
			if (views[i].Contains(current3.mousePosition) && current3.mousePosition.y > views[i].y + 23f)
			{
				InputView(i, current3);
			}
		}
		Drag(current3);
		GUI.Label(new Rect(7f, Screen.height - 23, Screen.width - 14, 22f), (dirty ? "● " : "") + status);
		if (current3.type == EventType.KeyDown && GUIUtility.keyboardControl == 0 && !showTextures && !showFiles)
		{
			if (current3.control && current3.keyCode == KeyCode.Z)
			{
				Undo();
				current3.Use();
			}
			else if (current3.control && current3.keyCode == KeyCode.Y)
			{
				Redo();
				current3.Use();
			}
			else if (current3.control && current3.keyCode == KeyCode.S)
			{
				Safe(Save);
				current3.Use();
			}
			else if (current3.control && current3.keyCode == KeyCode.D)
			{
				Duplicate();
				current3.Use();
			}
			else if (current3.keyCode == KeyCode.Delete)
			{
				Delete();
				current3.Use();
			}
			else if (current3.keyCode == KeyCode.F)
			{
				FocusSelection();
				current3.Use();
			}
			else if (current3.keyCode == KeyCode.B)
			{
				tool = 1;
			}
			else if (current3.keyCode == KeyCode.V)
			{
				tool = 0;
			}
			else if (current3.keyCode == KeyCode.T)
			{
				showTextures = true;
			}
		}
		GUI.enabled = true;
		if (showTextures)
		{
			TextureBrowser();
		}
		if (showFiles)
		{
			FileBrowser();
		}
		if (confirmDiscard)
		{
			Rect rect = new Rect((float)Screen.width * 0.72f, (float)Screen.height * 0.5f - 90f, (float)Screen.width * 0.27f - 8f, 180f);
			Panel(rect);
			GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 12f, rect.width - 24f, rect.height - 24f));
			GUILayout.Label("Есть несохранённые изменения.");
			if (EngineerUI.LayoutButton("Сохранить и продолжить"))
			{
				Safe(delegate
				{
					bool num = status == "exit";
					Save();
					confirmDiscard = false;
					if (num)
					{
						Close();
					}
					else
					{
						NewDocument();
					}
				});
			}
			if (EngineerUI.LayoutButton("Не сохранять"))
			{
				confirmDiscard = false;
				if (status == "exit")
				{
					Close();
				}
				else
				{
					NewDocument();
				}
			}
			if (EngineerUI.LayoutButton("Отмена"))
			{
				confirmDiscard = false;
				status = "Изменения сохранены в редакторе";
			}
			GUILayout.EndArea();
		}
		GUI.skin = skin;
	}

	private void TextureBrowser()
	{
		Rect rect = new Rect((float)Screen.width * 0.71f, 12f, (float)Screen.width * 0.28f - 8f, Screen.height - 40);
		Panel(rect);
		GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 20f));
		GUILayout.BeginHorizontal();
		GUILayout.Label("БРАУЗЕР ТЕКСТУР", GUILayout.Width(190f));
		search = EngineerUI.LayoutTextField(search);
		if (EngineerUI.LayoutButton("Закрыть", GUILayout.Width(90f)))
		{
			showTextures = false;
		}
		GUILayout.EndHorizontal();
		string[] array = new string[7] { "Все", "Камень", "Металл", "Дерево", "Природа", "Стекло", "Свои" };
		int b = Array.IndexOf(array, category);
		category = array[GUILayout.SelectionGrid(Mathf.Max(0, b), array, 2)];
		GUILayout.Label("Нажми миниатюру: выбрать материал и назначить выделенному брашу. " + (allFaces ? "Все грани" : ("Грань " + face)));
		textureScroll = GUILayout.BeginScrollView(textureScroll);
		int num = Mathf.Max(1, (int)(rect.width / 165f));
		int num2 = 0;
		foreach (EditorTextureLibrary.Entry item in EditorTextureLibrary.All)
		{
			if ((!(category != "Все") || !(item.category != category)) && item.name.ToLowerInvariant().Contains(search.ToLowerInvariant()))
			{
				if (num2 == 0)
				{
					GUILayout.BeginHorizontal();
				}
				GUILayout.BeginVertical(GUILayout.Width(145f));
				if (EngineerUI.LayoutButton(item.texture, GUILayout.Width(140f), GUILayout.Height(100f)))
				{
					Paint(item.name, allFaces, face);
					status = "Материал: " + item.name;
				}
				GUILayout.Label(item.name);
				GUILayout.EndVertical();
				num2++;
				if (num2 == num)
				{
					GUILayout.EndHorizontal();
					num2 = 0;
				}
			}
		}
		if (num2 != 0)
		{
			GUILayout.EndHorizontal();
		}
		GUILayout.EndScrollView();
		GUILayout.Label("Импорт своей текстуры: полный путь к PNG/JPG (до 4096 × 4096)");
		GUILayout.BeginHorizontal();
		importPath = EngineerUI.LayoutTextField(importPath);
		if (EngineerUI.LayoutButton("Импорт", GUILayout.Width(100f)))
		{
			Safe(delegate
			{
				EditorTextureLibrary.Import(importPath.Trim('"'));
				category = "Свои";
				search = "";
				status = "Текстура импортирована";
			});
		}
		GUILayout.EndHorizontal();
		GUILayout.EndArea();
	}

	private void FileBrowser()
	{
		Rect rect = new Rect((float)Screen.width * 0.71f, 12f, (float)Screen.width * 0.28f - 8f, Screen.height - 40);
		Panel(rect);
		GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 20f));
		GUILayout.Label("КАРТЫ .zsmap");
		GUILayout.Label(UserMapFiles.DirectoryPath);
		fileScroll = GUILayout.BeginScrollView(fileScroll);
		Directory.CreateDirectory(UserMapFiles.DirectoryPath);
		string[] files = Directory.GetFiles(UserMapFiles.DirectoryPath, "*.zsmap");
		foreach (string path in files)
		{
			if (!EngineerUI.LayoutButton(Path.GetFileNameWithoutExtension(path)))
			{
				continue;
			}
			Safe(delegate
			{
				if (dirty)
				{
					Save();
				}
				Document = UserMapFiles.Load(path);
				undo.Clear();
				redo.Clear();
				selected = -2;
				dirty = false;
				showFiles = false;
				Rebuild();
				status = "Открыта " + Document.name;
			});
		}
		GUILayout.EndScrollView();
		if (EngineerUI.LayoutButton("Открыть папку"))
		{
			Application.OpenURL(new Uri(UserMapFiles.DirectoryPath).AbsoluteUri);
		}
		if (EngineerUI.LayoutButton("Закрыть"))
		{
			showFiles = false;
		}
		GUILayout.EndArea();
	}

	private void OnRenderObject()
	{
		Camera current = Camera.current;
		int num = Array.IndexOf(cameras, current);
		if (num < 0 || lines == null)
		{
			return;
		}
		lines.SetPass(0);
		GL.PushMatrix();
		GL.MultMatrix(Matrix4x4.identity);
		GL.Begin(1);
		DrawEditorGrid(num);
		UserMapBrush userMapBrush = Brush();
		foreach (UserMapBrush brush in Document.brushes)
		{
			if (num == 0 && brush != userMapBrush)
			{
				continue;
			}
			GL.Color((brush == userMapBrush) ? new Color(1f, 0.65f, 0.12f) : new Color(0.7f, 0.76f, 0.82f));
			Vector3[] array = new Vector3[8];
			Quaternion quaternion = Quaternion.Euler(brush.rotation);
			for (int i = 0; i < 8; i++)
			{
				array[i] = brush.position + quaternion * Vector3.Scale(brush.size * 0.501f, new Vector3(((i & 1) != 0) ? 1 : (-1), ((i & 2) != 0) ? 1 : (-1), ((i & 4) != 0) ? 1 : (-1)));
			}
			for (int j = 0; j < 8; j++)
			{
				for (int k = 0; k < 3; k++)
				{
					int num2 = j ^ (1 << k);
					if (num2 > j)
					{
						GL.Vertex(array[j]);
						GL.Vertex(array[num2]);
					}
				}
			}
		}
		GL.End();
		GL.PopMatrix();
	}

	private static void Panel(Rect rect)
	{
		EngineerUI.Panel(rect);
	}

	private void OnDestroy()
	{
		if (Active == this)
		{
			Active = null;
		}
		for (int i = 0; i < 4; i++)
		{
			if (targets[i] != null)
			{
				if (cameras[i] != null)
				{
					cameras[i].targetTexture = null;
				}
				targets[i].Release();
				UnityEngine.Object.Destroy(targets[i]);
			}
		}
		if (lines != null)
		{
			UnityEngine.Object.Destroy(lines);
		}
		if (editorSkin != null)
		{
			UnityEngine.Object.Destroy(editorSkin);
		}
		if (editorDiagonal != null)
		{
			UnityEngine.Object.Destroy(editorDiagonal);
		}
	}
}
