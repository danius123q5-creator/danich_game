using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class FieldConstructionCrane : MonoBehaviour
{
	private sealed class Sculpture
	{
		private readonly List<Vector3> vertices = new List<Vector3>();

		private readonly List<Vector3> normals = new List<Vector3>();

		private readonly List<Vector2> uv = new List<Vector2>();

		private readonly List<int> triangles = new List<int>();

		public void Box(Vector3 center, Vector3 size, Quaternion rotation)
		{
			Vector3[] array = new Vector3[6]
			{
				Vector3.right,
				Vector3.left,
				Vector3.up,
				Vector3.down,
				Vector3.forward,
				Vector3.back
			};
			for (int i = 0; i < array.Length; i++)
			{
				Vector3 vector = array[i];
				Vector3 vector2 = ((Mathf.Abs(vector.y) > 0.9f) ? Vector3.right : Vector3.up);
				Vector3 vector3 = Vector3.Cross(vector, vector2);
				int count = vertices.Count;
				Vector3[] array2 = new Vector3[4]
				{
					vector - vector2 - vector3,
					vector + vector2 - vector3,
					vector + vector2 + vector3,
					vector - vector2 + vector3
				};
				foreach (Vector3 a in array2)
				{
					vertices.Add(center + rotation * Vector3.Scale(a, size * 0.5f));
					normals.Add(rotation * vector);
				}
				uv.Add(Vector2.zero);
				uv.Add(Vector2.right);
				uv.Add(Vector2.one);
				uv.Add(Vector2.up);
				triangles.AddRange(new int[6]
				{
					count,
					count + 1,
					count + 2,
					count,
					count + 2,
					count + 3
				});
			}
		}

		public void Beam(Vector3 a, Vector3 b, float thickness)
		{
			Vector3 vector = b - a;
			if (!(vector.sqrMagnitude < 0.001f))
			{
				Box((a + b) * 0.5f, new Vector3(thickness, vector.magnitude, thickness), Quaternion.FromToRotation(Vector3.up, vector.normalized));
			}
		}

		public Mesh Finish(string name)
		{
			Mesh mesh = new Mesh();
			mesh.name = "Field crane visual/" + name;
			mesh.SetVertices(vertices);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateBounds();
			return mesh;
		}
	}

	private const int MaximumVisuals = 3;

	private static readonly HashSet<FieldConstructionCrane> liveVisuals = new HashSet<FieldConstructionCrane>();

	private static Material yellow;

	private static Material dark;

	private static Material baseMaterial;

	private static readonly Dictionary<int, Mesh[]> shapes = new Dictionary<int, Mesh[]>();

	private Buildable owner;

	private GameObject visual;

	private Transform pivot;

	private Transform hoist;

	private Transform cable;

	private Transform hook;

	private float height;

	private float side;

	private float phase;

	private bool visible;

	public bool HasVisual
	{
		get
		{
			if ((bool)visual)
			{
				return visual.activeSelf;
			}
			return false;
		}
	}

	public static int LiveVisualCount => liveVisuals.Count;

	public Quaternion JibRotation
	{
		get
		{
			if (!pivot)
			{
				return Quaternion.identity;
			}
			return pivot.localRotation;
		}
	}

	public float CableLength
	{
		get
		{
			if (!cable)
			{
				return 0f;
			}
			return cable.localScale.y;
		}
	}

	public GameObject VisualRoot => visual;

	public static bool Eligible(int type)
	{
		if (type != 26 && type != 28 && type != OilDispenser.BuildType && type != 29 && type != 31 && type != 32)
		{
			return type == 35;
		}
		return true;
	}

	public static GameObject Decorate(GameObject root)
	{
		if (!root || (bool)DeathTrain.Active)
		{
			return root;
		}
		Buildable component = root.GetComponent<Buildable>();
		if ((bool)component && Eligible(component.Type) && !root.GetComponent<FieldConstructionCrane>())
		{
			root.AddComponent<FieldConstructionCrane>().owner = component;
		}
		return root;
	}

	private static Material Mat(string name, Color c, float metallic)
	{
		Material material = new Material(GameBootstrap.StdShader())
		{
			name = "Field572/Crane " + name,
			color = c,
			enableInstancing = true
		};
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.26f);
		}
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", metallic);
		}
		return material;
	}

	private static void Materials()
	{
		if (!yellow)
		{
			yellow = Mat("ochre painted steel", new Color(0.88f, 0.56f, 0.12f), 0.2f);
			dark = Mat("dark frame", new Color(0.2f, 0.24f, 0.27f), 0.34f);
			baseMaterial = Mat("concrete base", new Color(0.48f, 0.46f, 0.41f), 0f);
		}
	}

	private static Mesh[] Geometry(int profile, float height)
	{
		if (shapes.TryGetValue(profile, out var value))
		{
			return value;
		}
		Sculpture sculpture = new Sculpture();
		Sculpture sculpture2 = new Sculpture();
		Sculpture sculpture3 = new Sculpture();
		Sculpture sculpture4 = new Sculpture();
		float[] array = new float[2] { -0.29f, 0.29f };
		foreach (float x in array)
		{
			float[] array2 = new float[2] { -0.29f, 0.29f };
			foreach (float z in array2)
			{
				sculpture.Beam(new Vector3(x, 0.18f, z), new Vector3(x, height, z), 0.1f);
			}
		}
		for (int k = 0; k < 7; k++)
		{
			float y = 0.22f + (height - 0.27f) * (float)k / 7f;
			float y2 = 0.22f + (height - 0.27f) * (float)(k + 1) / 7f;
			array = new float[2] { -1f, 1f };
			foreach (float num in array)
			{
				sculpture.Beam(new Vector3(-0.29f, y, num * 0.29f), new Vector3(0.29f, y, num * 0.29f), 0.075f);
				sculpture.Beam(new Vector3(num * 0.29f, y, -0.29f), new Vector3(num * 0.29f, y, 0.29f), 0.075f);
				sculpture.Beam(new Vector3(-0.29f, y, num * 0.29f), new Vector3(0.29f, y2, num * 0.29f), 0.06f);
				sculpture.Beam(new Vector3(num * 0.29f, y, -0.29f), new Vector3(num * 0.29f, y2, 0.29f), 0.06f);
			}
		}
		sculpture2.Box(new Vector3(0f, 0.1f, 0f), new Vector3(1.24f, 0.2f, 1.24f), Quaternion.identity);
		sculpture2.Box(new Vector3(0f, height - 0.15f, 0f), new Vector3(0.86f, 0.28f, 0.86f), Quaternion.identity);
		array = new float[2] { -0.18f, 0.18f };
		foreach (float z2 in array)
		{
			sculpture3.Beam(new Vector3(-3.55f, 0f, z2), new Vector3(1.28f, 0f, z2), 0.11f);
			sculpture3.Beam(new Vector3(-3.55f, 0f, z2), new Vector3(0f, 0.44f, z2), 0.09f);
			sculpture3.Beam(new Vector3(0f, 0.44f, z2), new Vector3(1.28f, 0f, z2), 0.09f);
			for (int l = 0; l < 5; l++)
			{
				float num2 = -3.38f + (float)l * 0.88f;
				sculpture3.Beam(new Vector3(num2, 0f, z2), new Vector3(Mathf.Min(1.14f, num2 + 0.68f), Mathf.Max(0.12f, 0.43f * (1f - Mathf.Abs(num2) / 3.6f)), z2), 0.055f);
			}
		}
		for (int m = 0; m < 6; m++)
		{
			float x2 = -3.38f + (float)m * 0.91f;
			sculpture3.Beam(new Vector3(x2, 0f, -0.18f), new Vector3(x2, 0f, 0.18f), 0.065f);
		}
		sculpture4.Box(new Vector3(0.94f, -0.18f, 0f), new Vector3(0.72f, 0.38f, 0.6f), Quaternion.identity);
		sculpture4.Box(new Vector3(0.34f, -0.32f, 0.38f), new Vector3(0.42f, 0.48f, 0.4f), Quaternion.identity);
		Sculpture sculpture5 = new Sculpture();
		sculpture5.Box(Vector3.zero, new Vector3(0.025f, 1f, 0.025f), Quaternion.identity);
		Sculpture sculpture6 = new Sculpture();
		sculpture6.Box(Vector3.zero, new Vector3(0.16f, 0.13f, 0.16f), Quaternion.identity);
		sculpture6.Beam(new Vector3(0f, -0.03f, 0f), new Vector3(0f, -0.25f, 0f), 0.05f);
		value = new Mesh[6]
		{
			sculpture.Finish("mast"),
			sculpture2.Finish("base"),
			sculpture3.Finish("jib"),
			sculpture4.Finish("trim"),
			sculpture5.Finish("cord"),
			sculpture6.Finish("hook")
		};
		shapes.Add(profile, value);
		return value;
	}

	private static Transform Part(Transform parent, string name, Mesh mesh, Material material)
	{
		GameObject obj = new GameObject(name);
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = true;
		meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		meshRenderer.lightProbeUsage = LightProbeUsage.Off;
		return obj.transform;
	}

	private bool WithinView()
	{
		Camera main = Camera.main;
		if (!main)
		{
			return false;
		}
		if (!CullingSettings.Enabled)
		{
			return true;
		}
		Vector3 vector = base.transform.position - main.transform.position;
		float num = Mathf.Min(95f, CullingSettings.Radius);
		if (vector.sqrMagnitude > num * num)
		{
			return false;
		}
		if (vector.sqrMagnitude < 225f)
		{
			return true;
		}
		Vector3 forward = main.transform.forward;
		forward.y = 0f;
		vector.y = 0f;
		if (forward.sqrMagnitude < 0.001f || vector.sqrMagnitude < 0.001f)
		{
			return true;
		}
		float f = Mathf.Min(CullingSettings.ActiveAngle, 360f - CullingSettings.BlindAngle) * 0.5f * (MathF.PI / 180f);
		return Vector3.Dot(forward.normalized, vector.normalized) >= Mathf.Cos(f) - 0.09f;
	}

	private void CreateVisual()
	{
		Materials();
		int num = ((owner.Type == 29 || owner.Type == 32) ? 2 : ((owner.Type == 26 || owner.Type == 35) ? 1 : 0));
		height = num switch
		{
			1 => 5.8f, 
			2 => 6.8f, 
			_ => 4.8f, 
		};
		side = num switch
		{
			2 => 3.4f, 
			1 => 3.8f, 
			_ => 2.7f, 
		};
		phase = Time.time;
		Mesh[] array = Geometry(num, height);
		visual = new GameObject("Field construction crane VFX");
		visual.transform.SetParent(base.transform, worldPositionStays: false);
		Vector3 position = base.transform.TransformPoint(new Vector3(side, 0f, -0.35f));
		position.y = GameBootstrap.Hill(position.x, position.z) + 0.02f;
		visual.transform.position = position;
		Part(visual.transform, "Lattice mast", array[0], yellow);
		Part(visual.transform, "Base", array[1], baseMaterial);
		GameObject gameObject = new GameObject("Rotating jib");
		gameObject.transform.SetParent(visual.transform, worldPositionStays: false);
		pivot = gameObject.transform;
		pivot.localPosition = Vector3.up * height;
		Part(pivot, "Lattice jib", array[2], yellow);
		Part(pivot, "Counterweight and cab", array[3], dark);
		GameObject gameObject2 = new GameObject("Decorative trolley");
		gameObject2.transform.SetParent(pivot, worldPositionStays: false);
		hoist = gameObject2.transform;
		cable = Part(hoist, "Animated decorative cord", array[4], dark);
		hook = Part(hoist, "Visual hook", array[5], dark);
		liveVisuals.Add(this);
		visible = true;
	}

	private void Release()
	{
		if ((bool)visual)
		{
			visual.SetActive(value: false);
			UnityEngine.Object.Destroy(visual);
		}
		visual = null;
		liveVisuals.Remove(this);
	}

	private void Update()
	{
		if (!owner || !owner.Building || (bool)DeathTrain.Active)
		{
			Release();
			UnityEngine.Object.Destroy(this);
			return;
		}
		if (!GameRoot.IsPlaying || GameRoot.InMenu || owner.BeingMoved)
		{
			if ((bool)visual)
			{
				visual.SetActive(value: false);
			}
			visible = false;
			return;
		}
		bool flag = WithinView();
		if (!visual)
		{
			if (!flag)
			{
				return;
			}
			liveVisuals.RemoveWhere((FieldConstructionCrane f) => !f);
			if (liveVisuals.Count >= 3)
			{
				return;
			}
			CreateVisual();
		}
		if (flag != visible)
		{
			visible = flag;
			visual.SetActive(flag);
		}
		if (flag)
		{
			float num = Time.time - phase;
			pivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(num * 1.45f) * 24f, 0f);
			hoist.localPosition = new Vector3(-2.15f - 0.5f * Mathf.Sin(num * 1.65f), -0.09f, 0f);
			float num2 = 0.65f + height * 0.42f * (Mathf.Sin(num * 1.9f) + 1f) * 0.5f;
			cable.localScale = new Vector3(1f, num2, 1f);
			cable.localPosition = Vector3.down * num2 * 0.5f;
			hook.localPosition = Vector3.down * num2;
		}
	}

	private void OnDestroy()
	{
		Release();
	}
}
