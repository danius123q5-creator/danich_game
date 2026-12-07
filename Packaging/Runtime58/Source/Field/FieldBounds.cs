using UnityEngine;

public sealed class FieldBounds : MonoBehaviour
{
	public Bounds local;

	public Buildable owner;

	public MeshFilter[] structure;

	internal bool voxelLine;

	public Matrix4x4 lastTransform;

	public Bounds world;

	public int testedView = -1;

	public bool visible;

	private void OnDestroy()
	{
		if ((object)owner != null)
		{
			FieldGeometry.Unregister(owner);
		}
	}
}
