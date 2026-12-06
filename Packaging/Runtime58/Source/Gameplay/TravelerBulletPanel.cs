using System.Collections.Generic;
using UnityEngine;

internal sealed class TravelerBulletPanel : MonoBehaviour
{
	internal const int GridAxisLimit = 64;

	internal const int CellSlots = 4096;

	private BoxCollider intact;

	private MeshFilter filter;

	private MeshCollider damaged;

	private Mesh cutMesh;

	private int depth;

	private int u;

	private int v;

	private int columns;

	private int rows;

	internal int Key { get; private set; }

	internal void Initialize(int key, BoxCollider box)
	{
		Key = key;
		intact = box;
		filter = GetComponent<MeshFilter>();
		Vector3 lossyScale = base.transform.lossyScale;
		depth = ((!(lossyScale.x < lossyScale.y)) ? ((lossyScale.y < lossyScale.z) ? 1 : 2) : ((!(lossyScale.x < lossyScale.z)) ? 2 : 0));
		u = (depth + 1) % 3;
		v = (depth + 2) % 3;
		columns = Mathf.Clamp(Mathf.CeilToInt(lossyScale[u] / 0.23f), 1, 64);
		rows = Mathf.Clamp(Mathf.CeilToInt(lossyScale[v] / 0.23f), 1, 64);
	}

	internal int CellAt(Vector3 point)
	{
		Vector3 vector = base.transform.InverseTransformPoint(point);
		int num = Mathf.Clamp(Mathf.FloorToInt((vector[u] + 0.5f) * (float)columns), 0, columns - 1);
		return Mathf.Clamp(Mathf.FloorToInt((vector[v] + 0.5f) * (float)rows), 0, rows - 1) * 64 + num;
	}

	internal Vector3 CellCenter(int cell)
	{
		Vector3 zero = Vector3.zero;
		zero[u] = ((float)(cell % 64) + 0.5f) / (float)columns - 0.5f;
		zero[v] = ((float)(cell / 64) + 0.5f) / (float)rows - 0.5f;
		return base.transform.TransformPoint(zero);
	}

	internal void Rebuild(HashSet<int> holes)
	{
		List<Vector3> vertices = new List<Vector3>();
		List<Vector3> normals = new List<Vector3>();
		List<Vector2> uv = new List<Vector2>();
		List<int> indices = new List<int>();
		Vector3 half = Vector3.one * 0.5f;
		half[u] /= columns;
		half[v] /= rows;
		for (int i = 0; i < rows; i++)
		{
			for (int j = 0; j < columns; j++)
			{
				if (Alive(j, i))
				{
					Vector3 zero = Vector3.zero;
					zero[u] = ((float)j + 0.5f) / (float)columns - 0.5f;
					zero[v] = ((float)i + 0.5f) / (float)rows - 0.5f;
					Face(zero, depth, 1);
					Face(zero, depth, -1);
					if (!Alive(j - 1, i))
					{
						Face(zero, u, -1);
					}
					if (!Alive(j + 1, i))
					{
						Face(zero, u, 1);
					}
					if (!Alive(j, i - 1))
					{
						Face(zero, v, -1);
					}
					if (!Alive(j, i + 1))
					{
						Face(zero, v, 1);
					}
				}
			}
		}
		Mesh mesh = new Mesh
		{
			name = "House wall with bullet holes"
		};
		mesh.SetVertices(vertices);
		mesh.SetNormals(normals);
		mesh.SetUVs(0, uv);
		mesh.SetTriangles(indices, 0);
		if (damaged == null)
		{
			damaged = base.gameObject.AddComponent<MeshCollider>();
		}
		intact.enabled = false;
		damaged.sharedMesh = null;
		damaged.sharedMesh = ((vertices.Count == 0) ? null : mesh);
		filter.sharedMesh = mesh;
		if (cutMesh != null)
		{
			Object.Destroy(cutMesh);
		}
		cutMesh = mesh;
		bool Alive(int x, int y)
		{
			if (x >= 0 && y >= 0 && x < columns && y < rows)
			{
				return !holes.Contains(y * 64 + x);
			}
			return false;
		}
		void Face(Vector3 center, int axis, int sign)
		{
			Vector3 normal = Vector3.zero;
			Vector3 zero2 = Vector3.zero;
			Vector3 zero3 = Vector3.zero;
			int firstAxis = (axis + 1) % 3;
			int secondAxis = (axis + 2) % 3;
			normal[axis] = sign;
			zero2[firstAxis] = half[firstAxis];
			zero3[secondAxis] = half[secondAxis] * (float)sign;
			Vector3 vector = center + normal * half[axis];
			int count = vertices.Count;
			Vertex(vector - zero2 - zero3);
			Vertex(vector + zero2 - zero3);
			Vertex(vector + zero2 + zero3);
			Vertex(vector - zero2 + zero3);
			indices.Add(count);
			indices.Add(count + 1);
			indices.Add(count + 2);
			indices.Add(count);
			indices.Add(count + 2);
			indices.Add(count + 3);
			void Vertex(Vector3 position)
			{
				vertices.Add(position);
				normals.Add(normal);
				uv.Add(new Vector2(position[firstAxis] + 0.5f, position[secondAxis] + 0.5f));
			}
		}
	}

	private void OnDestroy()
	{
		if (cutMesh != null)
		{
			Object.Destroy(cutMesh);
		}
	}
}
