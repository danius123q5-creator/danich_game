using UnityEngine;

internal sealed class TravelerMeshes : MonoBehaviour
{
	public Mesh[] Meshes;

	private void OnDestroy()
	{
		Mesh[] meshes = Meshes;
		foreach (Mesh mesh in meshes)
		{
			if (mesh != null)
			{
				Object.Destroy(mesh);
			}
		}
	}
}
