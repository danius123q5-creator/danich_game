using System.Collections.Generic;
using UnityEngine;

public sealed class UserBrushMesh : MonoBehaviour
{
	private Mesh mesh;

	public static GameObject Create(UserMapBrush brush, Transform parent, int layer = 0)
	{
		GameObject gameObject = new GameObject("Brush " + brush.id);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.layer = layer;
		gameObject.transform.position = brush.position;
		gameObject.transform.rotation = Quaternion.Euler(brush.rotation);
		gameObject.AddComponent<UserMapPick>().id = brush.id;
		UserBrushMesh userBrushMesh = gameObject.AddComponent<UserBrushMesh>();
		userBrushMesh.mesh = new Mesh
		{
			name = "Six-face brush"
		};
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<Vector3> list3 = new List<Vector3>();
		Vector3[] array = new Vector3[6]
		{
			Vector3.right,
			Vector3.left,
			Vector3.up,
			Vector3.down,
			Vector3.forward,
			Vector3.back
		};
		userBrushMesh.mesh.subMeshCount = 6;
		int[][] array2 = new int[6][];
		for (int i = 0; i < 6; i++)
		{
			Vector3 vector = array[i];
			Vector3 vector2 = ((i < 2) ? Vector3.forward : Vector3.right);
			Vector3 vector3 = Vector3.Cross(vector, vector2);
			int count = list.Count;
			for (int j = 0; j < 4; j++)
			{
				float num = ((j != 0 && j != 3) ? 1 : (-1));
				float num2 = ((j >= 2) ? 1 : (-1));
				list.Add(Vector3.Scale(vector + vector2 * num + vector3 * num2, brush.size) * 0.5f);
				list2.Add(new Vector2((num + 1f) * 0.5f * Vector3.Scale(vector2, brush.size).magnitude / brush.tileSize, (num2 + 1f) * 0.5f * Vector3.Scale(vector3, brush.size).magnitude / brush.tileSize));
				list3.Add(vector);
			}
			array2[i] = new int[6]
			{
				count,
				count + 1,
				count + 2,
				count,
				count + 2,
				count + 3
			};
		}
		userBrushMesh.mesh.SetVertices(list);
		userBrushMesh.mesh.SetUVs(0, list2);
		userBrushMesh.mesh.SetNormals(list3);
		for (int k = 0; k < 6; k++)
		{
			userBrushMesh.mesh.SetTriangles(array2[k], k);
		}
		userBrushMesh.mesh.RecalculateBounds();
		gameObject.AddComponent<MeshFilter>().sharedMesh = userBrushMesh.mesh;
		Material[] array3 = new Material[6];
		for (int l = 0; l < 6; l++)
		{
			array3[l] = EditorTextureLibrary.MaterialFor(brush.materials[l]);
		}
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterials = array3;
		gameObject.AddComponent<MeshCollider>().sharedMesh = userBrushMesh.mesh;
		return gameObject;
	}

	private void OnDestroy()
	{
		if (mesh != null)
		{
			Object.Destroy(mesh);
		}
	}
}
