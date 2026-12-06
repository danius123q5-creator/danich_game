using UnityEngine;

public sealed class FieldMountainSurface : MonoBehaviour
{
	private Mesh last;

	public static void Apply(Renderer renderer)
	{
		MeshFilter component = renderer.GetComponent<MeshFilter>();
		if (!component || !component.sharedMesh)
		{
			return;
		}
		FieldMountainSurface fieldMountainSurface = renderer.GetComponent<FieldMountainSurface>();
		if (!fieldMountainSurface)
		{
			fieldMountainSurface = renderer.gameObject.AddComponent<FieldMountainSurface>();
		}
		Mesh sharedMesh = component.sharedMesh;
		if (!(fieldMountainSurface.last == sharedMesh))
		{
			fieldMountainSurface.last = sharedMesh;
			Vector3[] vertices = sharedMesh.vertices;
			Vector2[] array = new Vector2[vertices.Length];
			for (int i = 0; i < vertices.Length; i++)
			{
				Vector3 vector = renderer.transform.TransformPoint(vertices[i]);
				array[i] = new Vector2(vector.z / 28f, (vector.x * 0.65f + vector.y * 0.75f) / 28f);
			}
			sharedMesh.uv = array;
			sharedMesh.RecalculateTangents();
		}
	}
}
