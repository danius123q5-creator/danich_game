using UnityEngine;

public static class NearEffects
{
	public const float Distance = 20f;

	public const float DistanceSquared = 400f;

	private static Camera camera;

	private static int frame = -1;

	private static int planeFrame = -1;

	private static readonly Plane[] planes = new Plane[6];

	private static readonly Vector4[] vectors = new Vector4[6];

	public static Camera Camera
	{
		get
		{
			if (frame != Time.frameCount || camera == null)
			{
				frame = Time.frameCount;
				camera = Camera.main;
			}
			return camera;
		}
	}

	public static Vector4[] FrustumVectors
	{
		get
		{
			if (planeFrame != Time.frameCount && Camera != null)
			{
				planeFrame = Time.frameCount;
				GeometryUtility.CalculateFrustumPlanes(Camera, planes);
				for (int i = 0; i < 6; i++)
				{
					vectors[i] = new Vector4(planes[i].normal.x, planes[i].normal.y, planes[i].normal.z, planes[i].distance);
				}
			}
			return vectors;
		}
	}

	public static bool Visible(Vector3 point, float radius = 0.1f)
	{
		if (Camera == null || (point - Camera.transform.position).sqrMagnitude > 400f)
		{
			return false;
		}
		if (!CullingSettings.Enabled)
		{
			return true;
		}
		Vector3 vector = point - Camera.transform.position;
		if (vector.sqrMagnitude > CullingSettings.Radius * CullingSettings.Radius)
		{
			return false;
		}
		if (vector.sqrMagnitude > 0.001f && Vector3.Dot(Camera.transform.forward, vector.normalized) < CullingSettings.Cosine)
		{
			return false;
		}
		Vector4[] frustumVectors = FrustumVectors;
		for (int i = 0; i < 6; i++)
		{
			if (frustumVectors[i].x * point.x + frustumVectors[i].y * point.y + frustumVectors[i].z * point.z + frustumVectors[i].w < 0f - radius)
			{
				return false;
			}
		}
		return true;
	}
}
