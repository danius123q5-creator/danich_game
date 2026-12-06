using UnityEngine;

public sealed class GpuDestructionWorld : MonoBehaviour
{
	public static void SetEnabled(bool value)
	{
	}

	public static void Blast(Vector3 point, float radius, Color color, int voxels = 256)
	{
		if (NearEffects.Visible(point))
		{
			BuildingVoxelDebris.Burst(point, radius, color, Mathf.Clamp(voxels / 12, 4, 48));
		}
	}
}
