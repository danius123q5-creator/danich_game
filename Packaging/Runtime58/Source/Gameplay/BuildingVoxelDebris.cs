using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class BuildingVoxelDebris : MonoBehaviour
{
	private struct Piece
	{
		public Vector3 p;

		public Vector3 v;

		public Quaternion q;

		public Quaternion spin;

		public float size;

		public float life;

		public float expires;

		public float ground;

		public Color color;
	}

	private const int Capacity = 1024;

	private static BuildingVoxelDebris instance;

	private readonly List<Piece> pieces = new List<Piece>(1024);

	private Mesh mesh;

	private Material material;

	private readonly List<Vector3> vertices = new List<Vector3>(8192);

	private readonly List<Color> colors = new List<Color>(8192);

	private readonly List<int> indices = new List<int>(36864);

	private static readonly Vector3[] corners = new Vector3[8]
	{
		new Vector3(-1f, -1f, -1f),
		new Vector3(1f, -1f, -1f),
		new Vector3(1f, 1f, -1f),
		new Vector3(-1f, 1f, -1f),
		new Vector3(-1f, -1f, 1f),
		new Vector3(1f, -1f, 1f),
		new Vector3(1f, 1f, 1f),
		new Vector3(-1f, 1f, 1f)
	};

	private static readonly int[] triangles = new int[36]
	{
		0, 2, 1, 0, 3, 2, 4, 5, 6, 4,
		6, 7, 0, 4, 7, 0, 7, 3, 1, 2,
		6, 1, 6, 5, 0, 1, 5, 0, 5, 4,
		3, 7, 6, 3, 6, 2
	};

	public static int ActiveCount
	{
		get
		{
			if (!(instance == null))
			{
				return instance.pieces.Count;
			}
			return 0;
		}
	}

	public static int TotalEmitted { get; private set; }

	public static int Shatter(Transform visual, Vector3 origin)
	{
		if (!UISettings.RealisticDestruction || visual == null)
		{
			return 0;
		}
		MeshFilter[] componentsInChildren = Array.FindAll(visual.GetComponentsInChildren<MeshFilter>(),
			mesh => mesh.sharedMesh && mesh.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled && !mesh.GetComponent<TextMesh>());
		if (componentsInChildren.Length == 0)
		{
			return 0;
		}
		if (instance == null)
		{
			GameObject gameObject = new GameObject("Building voxel fragments");
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
			}
			instance = gameObject.AddComponent<BuildingVoxelDebris>();
		}
		System.Random random = new System.Random(visual.GetInstanceID());
		float num = 0f;
		MeshFilter[] array = componentsInChildren;
		foreach (MeshFilter meshFilter in array)
		{
			if (!(meshFilter.sharedMesh == null))
			{
				Vector3 vector = Vector3.Scale(meshFilter.sharedMesh.bounds.size, meshFilter.transform.lossyScale);
				num += Mathf.Abs(vector.x * vector.y * vector.z);
			}
		}
		int num2 = 0;
		array = componentsInChildren;
		foreach (MeshFilter meshFilter2 in array)
		{
			Renderer component = meshFilter2.GetComponent<Renderer>();
			if (component == null || meshFilter2.sharedMesh == null)
			{
				continue;
			}
			Bounds bounds = meshFilter2.sharedMesh.bounds;
			Vector3 vector2 = Vector3.Scale(bounds.size, meshFilter2.transform.lossyScale);
			vector2 = new Vector3(Mathf.Abs(vector2.x), Mathf.Abs(vector2.y), Mathf.Abs(vector2.z));
			float num3 = ((num > 0f) ? (vector2.x * vector2.y * vector2.z / num) : 0f);
			int num4 = Mathf.Clamp(Mathf.RoundToInt(160f * EngineerGraphics.Effects * (num3 * 0.7f + 0.3f / (float)componentsInChildren.Length)), 1, 160);
			float num5 = Mathf.Clamp(Mathf.Pow(Mathf.Max(0.001f, vector2.x * vector2.y * vector2.z) / (float)num4, 1f / 3f), 0.07f, 0.6f);
			int num6 = Mathf.Clamp(Mathf.CeilToInt(vector2.x / num5), 1, 40);
			int num7 = Mathf.Clamp(Mathf.CeilToInt(vector2.y / num5), 1, 40);
			int num8 = Mathf.Clamp(Mathf.CeilToInt(vector2.z / num5), 1, 40);
			int num9 = num6 * num7 * num8;
			int num10 = Mathf.Min(num4, num9);
			Color color = Color.gray;
			Material sharedMaterial = component.sharedMaterial;
			if (sharedMaterial != null)
			{
				color = (sharedMaterial.HasProperty("_BaseColor") ? sharedMaterial.GetColor("_BaseColor") : (sharedMaterial.HasProperty("_Color") ? sharedMaterial.GetColor("_Color") : color));
			}
			for (int j = 0; j < num10; j++)
			{
				int num11 = Mathf.Min(num9 - 1, (int)(((float)j + 0.5f) * (float)num9 / (float)num10));
				int num12 = num11 % num6;
				int num13 = num11 / num6 % num7;
				int num14 = num11 / (num6 * num7);
				Vector3 position = bounds.min + Vector3.Scale(bounds.size, new Vector3(((float)num12 + 0.5f) / (float)num6, ((float)num13 + 0.5f) / (float)num7, ((float)num14 + 0.5f) / (float)num8));
				Vector3 vector3 = meshFilter2.transform.TransformPoint(position);
				if (!NearEffects.Visible(vector3))
				{
					continue;
				}
				Vector3 vector4 = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble(), (float)random.NextDouble() - 0.5f);
				Vector3 vector5 = (vector3 - origin).normalized + vector4 + Vector3.up * 0.8f;
				Piece item = new Piece
				{
					p = vector3,
					v = vector5.normalized * (3f + (float)random.NextDouble() * 5f),
					q = meshFilter2.transform.rotation,
					spin = Quaternion.Euler(2f, 3f, 1f),
					size = Mathf.Clamp(Mathf.Min(num5, Mathf.Min(vector2.x, Mathf.Min(vector2.y, vector2.z))), 0.045f, 0.6f),
					life = 1.8f + (float)random.NextDouble() * 1.2f,
					ground = GameBootstrap.Hill(vector3.x, vector3.z),
					color = color
				};
				item.expires = Time.realtimeSinceStartup + item.life;
				if (GpuFragmentPhysics.TrySpawn(item.p, item.v, item.q, item.size, item.expires, item.ground, item.color))
				{
					num2++;
					continue;
				}
				if (instance.pieces.Count >= 1024)
				{
					instance.pieces[0] = instance.pieces[instance.pieces.Count - 1];
					instance.pieces.RemoveAt(instance.pieces.Count - 1);
				}
				instance.pieces.Add(item);
				num2++;
			}
		}
		TotalEmitted += num2;
		instance.Rebuild();
		return num2;
	}

	public static void Burst(Vector3 point, float radius, Color color, int count)
	{
		if (!UISettings.RealisticDestruction || !NearEffects.Visible(point))
		{
			return;
		}
		if (instance == null)
		{
			GameObject gameObject = new GameObject("Bounded voxel fragments");
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
			}
			instance = gameObject.AddComponent<BuildingVoxelDebris>();
		}
		System.Random random = new System.Random(Time.frameCount ^ point.GetHashCode());
		count = Mathf.Clamp(Mathf.RoundToInt((float)count * EngineerGraphics.Effects), 1, 96);
		for (int i = 0; i < count; i++)
		{
			Vector3 normalized = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() + 0.2f, (float)random.NextDouble() - 0.5f).normalized;
			Vector3 vector = point + normalized * Mathf.Min(radius, 0.8f) * (float)random.NextDouble();
			if (!NearEffects.Visible(vector))
			{
				continue;
			}
			Piece item = new Piece
			{
				p = vector,
				v = normalized * (3f + (float)random.NextDouble() * 4f),
				q = Quaternion.identity,
				spin = Quaternion.Euler(2f, 3f, 1f),
				size = 0.08f + (float)random.NextDouble() * 0.08f,
				life = 0.6f + (float)random.NextDouble() * 0.8f,
				ground = GameBootstrap.Hill(vector.x, vector.z),
				color = color
			};
			item.expires = Time.realtimeSinceStartup + item.life;
			if (GpuFragmentPhysics.TrySpawn(item.p, item.v, item.q, item.size, item.expires, item.ground, item.color))
			{
				TotalEmitted++;
				continue;
			}
			if (instance.pieces.Count >= 1024)
			{
				instance.pieces[0] = instance.pieces[instance.pieces.Count - 1];
				instance.pieces.RemoveAt(instance.pieces.Count - 1);
			}
			instance.pieces.Add(item);
			TotalEmitted++;
		}
	}

	private void Awake()
	{
		mesh = new Mesh
		{
			name = "Batched building voxels"
		};
		mesh.MarkDynamic();
		base.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		material = new Material(Resources.Load<Shader>("BuildingDebris"));
		MeshRenderer meshRenderer = base.gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
	}

	private void LateUpdate()
	{
		if (!UISettings.RealisticDestruction && pieces.Count > 0)
		{
			pieces.Clear();
			mesh.Clear();
		}
		float num = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
		if (num <= 0f || pieces.Count == 0)
		{
			return;
		}
		for (int num2 = pieces.Count - 1; num2 >= 0; num2--)
		{
			Piece value = pieces[num2];
			value.life = value.expires - Time.realtimeSinceStartup;
			if (value.life <= 0f)
			{
				pieces[num2] = pieces[pieces.Count - 1];
				pieces.RemoveAt(pieces.Count - 1);
			}
			else
			{
				value.v += Vector3.down * (16f * num);
				value.p += value.v * num;
				if (value.p.y < value.ground + value.size * 0.5f)
				{
					value.p.y = value.ground + value.size * 0.5f;
					value.v = new Vector3(value.v.x * 0.7f, Mathf.Abs(value.v.y) * 0.28f, value.v.z * 0.7f);
				}
				value.q = Quaternion.SlerpUnclamped(Quaternion.identity, value.spin, num * 60f) * value.q;
				pieces[num2] = value;
			}
		}
		Rebuild();
	}

	private void Rebuild()
	{
		vertices.Clear();
		colors.Clear();
		indices.Clear();
		Camera camera = NearEffects.Camera;
		if (!(camera == null))
		{
			_ = camera.transform.position;
		}
		else
		{
			_ = Vector3.zero;
		}
		foreach (Piece piece in pieces)
		{
			if (UISettings.RealisticDestruction && NearEffects.Visible(piece.p, piece.size * 0.8661f))
			{
				int count = vertices.Count;
				float num = piece.size * Mathf.Min(1f, piece.life * 2f) * 0.5f;
				for (int i = 0; i < 8; i++)
				{
					vertices.Add(base.transform.InverseTransformPoint(piece.p + piece.q * (corners[i] * num)));
					colors.Add(piece.color * ((corners[i].y > 0f) ? 1f : 0.65f));
				}
				int[] array = triangles;
				foreach (int num2 in array)
				{
					indices.Add(count + num2);
				}
			}
		}
		mesh.Clear();
		mesh.SetVertices(vertices);
		mesh.SetColors(colors);
		mesh.SetTriangles(indices, 0);
		mesh.RecalculateBounds();
	}

	private void OnDestroy()
	{
		if (mesh != null)
		{
			UnityEngine.Object.Destroy(mesh);
		}
		if (material != null)
		{
			UnityEngine.Object.Destroy(material);
		}
		if (instance == this)
		{
			instance = null;
		}
	}
}
