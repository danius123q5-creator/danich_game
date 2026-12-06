using UnityEngine;

public sealed class MapGeneratedMesh : MonoBehaviour
{
	private void OnDestroy()
	{
		MeshFilter component = GetComponent<MeshFilter>();
		if (component != null && component.sharedMesh != null)
		{
			Object.Destroy(component.sharedMesh);
		}
	}
}
