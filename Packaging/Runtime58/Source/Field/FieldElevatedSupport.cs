using System.Collections.Generic;
using UnityEngine;

public sealed class FieldElevatedSupport : MonoBehaviour, IMeleeTargetSurface
{
	private static readonly Dictionary<Transform, Vector3> groundPositions = new Dictionary<Transform, Vector3>();

	private static Material steel;

	private static Material concrete;

	private static Material ghost;

	private static Material pipeMetal;

	private static Material flange;

	private static Material belt;

	private GameObject structure;
	public Transform DestructionVisual => structure && body && body.activeInHierarchy ? structure.transform : null;
	private readonly Dictionary<Collider, bool> hiddenColliders = new Dictionary<Collider, bool>();

	private GameObject body;

	private GameObject frame;

	private readonly Transform[] feet = new Transform[2];

	private readonly Transform[] posts = new Transform[2];

	private readonly Transform[] braces = new Transform[2];

	private readonly Transform[] joints = new Transform[2];

	private readonly Dictionary<Renderer, bool> hidden = new Dictionary<Renderer, bool>();

	private Transform legacyModel;

	private int type;

	private bool preview;

	private bool visible = true;

	private bool legacyHidden;

	private bool endpointFrame;

	private float next;

	private Vector3 last;

	private Quaternion lastRotation;

	private float Axis
	{
		get
		{
			if (type == 30)
			{
				return 0.5f;
			}
			return 0.95f;
		}
	}

	private float Half
	{
		get
		{
			if (type == 30)
			{
				return 0.67f;
			}
			return 0.42f;
		}
	}

	private float Top
	{
		get
		{
			if (type == 30)
			{
				return Axis - 0.08f;
			}
			return Axis - 0.29f;
		}
	}

	public bool HasFrame
	{
		get
		{
			if ((bool)frame)
			{
				return frame.activeSelf;
			}
			return false;
		}
	}

	public int VisualJointCount => (((bool)joints[0] && joints[0].gameObject.activeSelf) ? 1 : 0) + (((bool)joints[1] && joints[1].gameObject.activeSelf) ? 1 : 0);

	public static bool IsElevated(Transform tr, int t)
	{
		Vector3 position = tr.position;
		if (FieldElevatedLogistics.IsLine(t))
		{
			float height = position.y - GameBootstrap.Hill(position.x, position.z) + (t == 30 ? .5f : .95f);
			return height >= UISettings.MinLineHeight - .35f && height <= UISettings.MaxLineHeight + .35f;
		}
		return false;
	}

	public static Vector3 LogicalPosition(Transform tr)
	{
		if ((bool)tr && groundPositions.TryGetValue(tr, out var value))
		{
			return value;
		}
		return tr.position;
	}

	public Vector3 ClosestMeleePoint(Vector3 from)
	{
		Vector3 closest = transform.position;
		if (!HasFrame || !frame.activeInHierarchy || preview) return closest;
		foreach (Transform post in posts)
		{
			if (!post || !post.gameObject.activeInHierarchy) continue;
			Vector3 local = post.InverseTransformPoint(from);
			Vector3 point = post.TransformPoint(new Vector3(Mathf.Clamp(local.x, -.5f, .5f),
				Mathf.Clamp(local.y, -.5f, .5f), Mathf.Clamp(local.z, -.5f, .5f)));
			if ((point - from).sqrMagnitude < (closest - from).sqrMagnitude) closest = point;
		}
		return closest;
	}

	private static Material Make(string name, Color c, float metallic = 0f, float gloss = 0.12f)
	{
		Material material = new Material(GameBootstrap.StdShader())
		{
			name = "Field572/" + name,
			color = c,
			enableInstancing = true
		};
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", metallic);
		}
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", gloss);
		}
		if (material.HasProperty("_Smoothness"))
		{
			material.SetFloat("_Smoothness", gloss);
		}
		return material;
	}

	private Transform Part(Transform parent, string name, PrimitiveType shape, Vector3 center, Vector3 scale, Quaternion rotation, Material mat)
	{
		GameObject obj = GameObject.CreatePrimitive(shape);
		obj.name = name;
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.transform.localPosition = center;
		obj.transform.localScale = scale;
		obj.transform.localRotation = rotation;
		Collider component = obj.GetComponent<Collider>();
		if ((bool)component)
		{
			component.enabled = false;
			Object.Destroy(component);
		}
		obj.GetComponent<Renderer>().sharedMaterial = (preview ? ghost : mat);
		return obj.transform;
	}

	private Transform Box(Transform t, string name, Vector3 center, Vector3 dimensions, Material mat)
	{
		return Part(t, name, PrimitiveType.Cube, center, dimensions, Quaternion.identity, mat);
	}

	private Transform Cylinder(Transform t, string name, Vector3 center, Vector3 dimensions, Quaternion direction, Material mat)
	{
		return Part(t, name, PrimitiveType.Cylinder, center, dimensions, direction, mat);
	}

	private static GameObject Group(Transform parent, string name)
	{
		GameObject obj = new GameObject(name);
		obj.transform.SetParent(parent, worldPositionStays: false);
		return obj;
	}

	private static Material petrolFinish;
    private static Material PetrolFinish() {
        if(!petrolFinish) petrolFinish=Make("Petrol enamel",new Color(.1f,.65f,.52f),.5f);
        return petrolFinish;
    }
    private void BuildBody()
	{
		body = Group(structure.transform, "Elevated line visual");
		Transform t = body.transform;
		Quaternion direction = Quaternion.Euler(90f, 0f, 0f);
		float[] array;
		if (type != 30)
		{
			Cylinder(t, "Continuous metal housing", new Vector3(0f, Axis, 0f), new Vector3(0.5f, 1.53f, 0.5f), direction, type==61 ? PetrolFinish() : pipeMetal);
			array = new float[2] { -1.43f, 1.43f };
			foreach (float num in array)
			{
				Cylinder(t, "End flange", new Vector3(0f, Axis, num), new Vector3(0.63f, 0.085f, 0.63f), direction, steel);
				Cylinder(t, "Joint gasket", new Vector3(0f, Axis, num + Mathf.Sign(num) * 0.053f), new Vector3(0.65f, 0.035f, 0.65f), direction, flange);
			}
			return;
		}
		Box(t, "Continuous rubber deck", new Vector3(0f, Axis, 0f), new Vector3(1.04f, 0.13f, 3.06f), belt);
		array = new float[2] { -0.55f, 0.55f };
		foreach (float x in array)
		{
			Box(t, "Longitudinal steel rail", new Vector3(x, Axis - 0.035f, 0f), new Vector3(0.11f, 0.21f, 3.08f), steel);
			Box(t, "Upper rail trim", new Vector3(x, Axis + 0.08f, 0f), new Vector3(0.1f, 0.045f, 3.08f), flange);
		}
		array = new float[5] { -1.38f, -0.69f, 0f, 0.69f, 1.38f };
		foreach (float z in array)
		{
			Cylinder(t, "Slim return roller", new Vector3(0f, Axis - 0.095f, z), new Vector3(0.19f, 0.53f, 0.19f), Quaternion.Euler(0f, 0f, 90f), pipeMetal);
		}
	}

	private void BuildFrame()
	{
		frame = Group(structure.transform, "Support frame");
		Transform t = frame.transform;
		float half = Half;
		float top = Top;
		for (int i = 0; i < 2; i++)
		{
			float x = ((i == 0) ? (0f - half) : half);
			feet[i] = Box(t, "Concrete plinth", new Vector3(x, 0f, 0f), new Vector3(0.56f, 0.2f, 0.56f), concrete);
			posts[i] = Box(t, "Steel upright", new Vector3(x, 0f, 0f), new Vector3(0.16f, 1f, 0.16f), steel);
			braces[i] = Box(t, "Diagonal stiffener", Vector3.zero, new Vector3(0.1f, 1f, 0.1f), steel);
		}
		Box(t, "Top crossbeam", new Vector3(0f, top - 0.09f, 0f), new Vector3(2f * half + 0.24f, 0.18f, 0.24f), steel);
		if (type != 30)
		{
			Cylinder(t, "Pipe saddle", new Vector3(0f, Axis, 0f), new Vector3(0.61f, 0.12f, 0.61f), Quaternion.Euler(90f, 0f, 0f), steel);
			return;
		}
		float[] array = new float[2] { -0.38f, 0.38f };
		foreach (float x2 in array)
		{
			Box(t, "Deck saddle", new Vector3(x2, Top - 0.015f, 0f), new Vector3(0.24f, 0.08f, 0.29f), steel);
		}
	}

	private void RefreshFrameGeometry()
	{
		if ((bool)frame)
		{
			for (int i = 0; i < 2; i++)
			{
				float num = ((i == 0) ? (0f - Half) : Half);
				Vector3 vector = base.transform.TransformPoint(new Vector3(num, 0f, 0f));
				float y = base.transform.InverseTransformPoint(new Vector3(vector.x, GameBootstrap.Hill(vector.x, vector.z) + 0.01f, vector.z)).y;
				feet[i].localPosition = new Vector3(num, y + 0.1f, 0f);
				float num2 = y + 0.19f;
				posts[i].localPosition = new Vector3(num, (num2 + Top) * 0.5f, 0f);
				posts[i].localScale = new Vector3(0.16f, Mathf.Max(0.12f, Top - num2), 0.16f);
				Vector3 vector2 = new Vector3(num, Mathf.Max(num2, Top - 0.98f), 0f);
				Vector3 vector3 = new Vector3(num * 0.35f, Top - 0.09f, 0f);
				Vector3 vector4 = vector3 - vector2;
				braces[i].localPosition = (vector2 + vector3) * 0.5f;
				braces[i].localRotation = Quaternion.FromToRotation(Vector3.up, vector4.normalized);
				braces[i].localScale = new Vector3(0.1f, vector4.magnitude, 0.1f);
			}
		}
	}

	private void BuildJoints()
	{
		for (int i = 0; i < 2; i++)
		{
			GameObject gameObject = Group(structure.transform, "Decorative end joint " + i);
			joints[i] = gameObject.transform;
			if (type != 30)
			{
				Cylinder(gameObject.transform, "Connector sleeve", Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), Quaternion.Euler(90f, 0f, 0f), pipeMetal);
			}
			else
			{
				Box(gameObject.transform, "Belt connector", Vector3.zero, new Vector3(1.04f, 0.13f, 1f), belt);
				float[] array = new float[2] { -0.55f, 0.55f };
				foreach (float x in array)
				{
					Box(gameObject.transform, "Connector side rail", new Vector3(x, -0.035f, 0f), new Vector3(0.11f, 0.21f, 1f), steel);
				}
			}
			gameObject.SetActive(value: false);
		}
	}

	public void Configure(int t, bool isPreview)
	{
		type = t;
		preview = isPreview;
		last = base.transform.position;
		lastRotation = base.transform.rotation;
		if (!steel)
		{
			steel = Make("Elevated dark steel", new Color(0.25f, 0.29f, 0.34f), 0.38f, 0.38f);
			concrete = Make("Elevated concrete", new Color(0.47f, 0.45f, 0.4f));
			ghost = Make("Elevated preview", new Color(0.25f, 0.75f, 0.55f));
			pipeMetal = Make("Elevated pipe satin steel", new Color(0.4f, 0.43f, 0.47f), 0.53f, 0.47f);
			flange = Make("Elevated joint detail", new Color(0.46f, 0.35f, 0.2f), 0.28f, 0.29f);
			belt = Make("Elevated belt", new Color(0.11f, 0.12f, 0.13f), 0f, 0.24f);
		}
		structure = Group(base.transform, "Elevated supports");
		BuildBody();
		BuildFrame();
		BuildJoints();
		RefreshFrameGeometry();
		if (!preview)
		{
			var meshes=structure.GetComponentsInChildren<MeshFilter>(true);
			foreach (var mesh in meshes) FieldGeometry.AddHull(mesh);
			StructuralSupport.Register(structure,meshes);
			UpdateGround();
		}
		RefreshLegacy();
	}

	private void RestoreLegacy()
	{
		foreach (KeyValuePair<Renderer, bool> item in hidden)
		{
			if ((bool)item.Key)
			{
				item.Key.enabled = item.Value;
			}
		}
		hidden.Clear();
		foreach (var item in hiddenColliders)
			if (item.Key) item.Key.enabled = item.Value;
		hiddenColliders.Clear();
		legacyHidden = false;
	}

	private void RefreshLegacy()
	{
		Transform transform = (preview ? base.transform : base.transform.Find(type==61 ? "PetrolPipeModel" : (type==27 ? "OilPipeModel" : "ConveyorModel")));
		Buildable buildable = (preview ? null : GetComponent<Buildable>());
		bool flag = visible && (preview || !buildable || !buildable.Building);
		if (transform != legacyModel || flag != legacyHidden)
		{
			RestoreLegacy();
			legacyModel = transform;
			if (flag && (bool)transform)
			{
				Renderer[] componentsInChildren = transform.GetComponentsInChildren<Renderer>(includeInactive: true);
				foreach (Renderer renderer in componentsInChildren)
				{
					if ((bool)renderer && !renderer.transform.IsChildOf(structure.transform) && !renderer.GetComponent<TextMesh>())
					{
						hidden[renderer] = renderer.enabled;
						renderer.enabled = false;
					}
				}
				if (!preview)
				{
					foreach (var collider in transform.GetComponentsInChildren<Collider>(true))
					{
						if (collider.isTrigger) continue;
						hiddenColliders[collider] = collider.enabled;
						collider.enabled = false;
					}
				}
				legacyHidden = true;
			}
		}
		if ((bool)body)
		{
			body.SetActive(flag && legacyHidden);
		}
		if (flag && legacyHidden)
		{
			return;
		}
		Transform[] array = joints;
		foreach (Transform transform2 in array)
		{
			if ((bool)transform2)
			{
				transform2.gameObject.SetActive(value: false);
			}
		}
	}

	private void UpdateGround()
	{
		Vector3 position = base.transform.position;
		groundPositions[base.transform] = new Vector3(position.x, GameBootstrap.Hill(position.x, position.z) + 0.02f, position.z);
	}

	public void SetVisible(bool show)
	{
		visible = show;
		if ((bool)structure)
		{
			structure.SetActive(show);
		}
		if (show && ((last - base.transform.position).sqrMagnitude > 0.0001f || Quaternion.Angle(lastRotation, base.transform.rotation) > 0.1f))
		{
			last = base.transform.position;
			lastRotation = base.transform.rotation;
			RefreshFrameGeometry();
		}
		RefreshLegacy();
	}

	private Vector3 End(Transform t, int side, float reach = 1.5f)
	{
		return t.TransformPoint(new Vector3(0f, Axis, (side == 0) ? (0f - reach) : reach));
	}

	private void Candidate(Transform t, Transform[] nearest, int[] ends, Vector3[] anchors, float[] best)
	{
		if (!t || t == base.transform || !t.gameObject.activeInHierarchy)
		{
			return;
		}
		Vector3 vector = t.position - base.transform.position;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.65f || vector.sqrMagnitude > 19.802498f)
		{
			return;
		}
		for (int i = 0; i < 2; i++)
		{
			if (Vector3.Dot(vector.normalized, base.transform.forward * ((i != 0) ? 1 : (-1))) < 0.4f)
			{
				continue;
			}
			Vector3 vector2 = End(base.transform, i);
			for (int j = 0; j < 2; j++)
			{
				Vector3 vector3 = End(t, j);
				Vector3 vector4 = vector3 - vector2;
				bool flag = IsElevated(t, type);
				if (!flag || !(Mathf.Abs(vector4.y) > 1.8f))
				{
					float num = vector4.x * vector4.x + vector4.z * vector4.z + (flag ? 0f : 0.06f);
					if (num < best[i])
					{
						best[i] = num;
						nearest[i] = t;
						ends[i] = j;
						anchors[i] = vector3;
					}
				}
			}
			if (!IsElevated(t, type) || !(Mathf.Abs(Vector3.Dot(base.transform.forward, t.forward)) < 0.85f))
			{
				continue;
			}
			Vector3 vector5 = t.InverseTransformPoint(vector2);
			if (Mathf.Abs(vector5.z) < 1.3f)
			{
				Vector3 vector6 = t.TransformPoint(new Vector3(0f, Axis, vector5.z));
				Vector3 vector7 = vector6 - vector2;
				float num2 = new Vector3(vector7.x, 0f, vector7.z).sqrMagnitude + 0.015f;
				if (Mathf.Abs(vector7.y) <= 1.8f && num2 < best[i])
				{
					best[i] = num2;
					nearest[i] = t;
					ends[i] = -1;
					anchors[i] = vector6;
				}
			}
		}
	}

	private void SetLink(int i, Transform target, int end, Vector3 anchor)
	{
		Transform transform = joints[i];
		if (!transform)
		{
			return;
		}
		bool flag = (bool)target && IsElevated(target, type);
		if (!visible || !legacyHidden || !target || (flag && end >= 0 && base.transform.GetInstanceID() >= target.GetInstanceID()))
		{
			transform.gameObject.SetActive(value: false);
			return;
		}
		float reach = ((!flag && type == 30) ? 0.5f : 1.5f);
		Vector3 vector = base.transform.InverseTransformPoint(End(base.transform, i, reach));
		Vector3 vector2 = base.transform.InverseTransformPoint((end < 0) ? anchor : End(target, end, reach));
		Vector3 vector3 = vector2 - vector;
		float magnitude = vector3.magnitude;
		if (magnitude < 0.035f)
		{
			transform.gameObject.SetActive(value: false);
			return;
		}
		transform.gameObject.SetActive(value: true);
		transform.localPosition = (vector + vector2) * 0.5f;
		transform.localRotation = ((type != 30) ? Quaternion.FromToRotation(Vector3.forward, vector3.normalized) : Quaternion.LookRotation(vector3.normalized, Vector3.up));
		if (type != 30)
		{
			transform.GetChild(0).localScale = new Vector3(0.5f, (magnitude + 0.18f) * 0.5f, 0.5f);
			return;
		}
		for (int j = 0; j < transform.childCount; j++)
		{
			Transform child = transform.GetChild(j);
			Vector3 localScale = child.localScale;
			localScale.z = magnitude + 0.16f;
			child.localScale = localScale;
		}
	}

	private void SelectFrame(Transform[] near)
	{
		if (!frame)
		{
			return;
		}
		bool flag = !near[0] || !near[1] || !IsElevated(near[0], type) || !IsElevated(near[1], type);
		bool flag2 = ((bool)near[0] && Mathf.Abs(Vector3.Dot(base.transform.forward, near[0].forward)) < 0.88f) || ((bool)near[1] && Mathf.Abs(Vector3.Dot(base.transform.forward, near[1].forward)) < 0.88f);
		Vector3 vector = base.transform.forward;
		vector.y = 0f;
		vector.Normalize();
		if (vector.z < -0.001f || (Mathf.Abs(vector.z) < 0.001f && vector.x < 0f))
		{
			vector = -vector;
		}
		float num = Vector3.Dot(base.transform.position, vector);
		float num2 = Mathf.Abs(num - Mathf.Round(num / 10f) * 10f);
		float num3 = 1.5f;
		if (!flag)
		{
			Vector3 vector2 = near[0].position - base.transform.position;
			Vector3 vector3 = near[1].position - base.transform.position;
			vector2.y = 0f;
			vector3.y = 0f;
			num3 = .5f * Mathf.Max(vector2.magnitude, vector3.magnitude);
		}
		endpointFrame = flag || flag2;
		bool flag3 = false;
		if (!endpointFrame)
		{
			foreach (Transform transform in near)
			{
				if ((bool)transform)
				{
					FieldElevatedSupport component = transform.GetComponent<FieldElevatedSupport>();
					Vector3 vector4 = transform.position - base.transform.position;
					vector4.y = 0f;
					if ((bool)component && component.endpointFrame && vector4.sqrMagnitude < 18.490002f)
					{
						flag3 = true;
					}
				}
			}
		}
		float offset=Mathf.Round(num/10f)*10f-num;
        bool onGrid=offset>=-num3 && offset<num3;
        frame.transform.localPosition=endpointFrame?Vector3.zero:Vector3.forward*(offset*Vector3.Dot(vector,transform.forward));
        frame.SetActive(endpointFrame || (!flag3 && onGrid));
	}

	private void FinishLinks(Transform[] nearest, int[] ends, Vector3[] anchors)
	{
		for (int i = 0; i < 2; i++)
		{
			SetLink(i, nearest[i], ends[i], anchors[i]);
		}
		SelectFrame(nearest);
	}

	public void PreviewNeighbours(Transform a, Transform b)
	{
		if (!preview || !visible)
		{
			return;
		}
		Transform[] nearest = new Transform[2];
		int[] ends = new int[2];
		Vector3[] anchors = new Vector3[2];
		float[] best = new float[2] { 4f, 4f };
		Candidate(a, nearest, ends, anchors, best);
		Candidate(b, nearest, ends, anchors, best);
		if (!a || !b)
		{
			if (type == 27)
			{
				foreach (OilPipe item in OilPipe.All)
				{
					Candidate(item ? item.transform : null, nearest, ends, anchors, best);
				}
			}
			if (type == 30)
			{
				foreach (Conveyor item2 in Conveyor.All)
				{
					Candidate(item2 ? item2.transform : null, nearest, ends, anchors, best);
				}
			}
		}
		FinishLinks(nearest, ends, anchors);
	}

	private readonly List<Buildable> petrolNeighbors=new List<Buildable>();
	private void UpdateRaisedLinks()
	{
		Transform[] nearest = new Transform[2];
		int[] ends = new int[2];
		Vector3[] anchors = new Vector3[2];
		float[] best = new float[2] { 4f, 4f };
		if(type==61) { Buildable.QueryNear(transform.position,5f,petrolNeighbors); foreach(var pipe in petrolNeighbors) if(pipe.Type==61) Candidate(pipe.transform,nearest,ends,anchors,best); }
		if (type == 27)
		{
			foreach (OilPipe item in OilPipe.All)
			{
				Candidate(item ? item.transform : null, nearest, ends, anchors, best);
			}
		}
		if (type == 30)
		{
			foreach (Conveyor item2 in Conveyor.All)
			{
				Candidate(item2 ? item2.transform : null, nearest, ends, anchors, best);
			}
		}
		FinishLinks(nearest, ends, anchors);
	}

	private void LateUpdate()
	{
		if (!preview)
		{
			if ((last - base.transform.position).sqrMagnitude > 0.0001f || Quaternion.Angle(lastRotation, base.transform.rotation) > 0.1f)
			{
				last = base.transform.position;
				lastRotation = base.transform.rotation;
				UpdateGround();
				RefreshFrameGeometry();
			}
			if (!(Time.time < next))
			{
				next = Time.time + 1f;
				RefreshLegacy();
				UpdateRaisedLinks();
			}
		}
	}

	private void OnDestroy()
	{
		RestoreLegacy();
		if (!preview)
		{
			groundPositions.Remove(base.transform);
		}
	}
}
