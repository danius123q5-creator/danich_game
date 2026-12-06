using UnityEngine;

public sealed class MapSkyResource : MonoBehaviour
{
	public Material Material;

	private void OnDestroy()
	{
		if (Material != null)
		{
			Object.Destroy(Material);
		}
	}
}
