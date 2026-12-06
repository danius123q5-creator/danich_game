using UnityEngine;

public class Debris : MonoBehaviour
{
	public static void Shatter(GameObject src, Vector3 from)
	{
		if (!(src == null))
		{
			Buildable component = src.GetComponent<Buildable>();
			if (component != null)
			{
				component.EmitDestructionVoxels();
			}
			else
			{
				GpuDestructionWorld.Blast(src.transform.position, 1f, Color.gray, 192);
			}
		}
	}
}
