using UnityEngine;

public static class View
{
	private static readonly Plane[] planes = new Plane[6];

	private static int frame = -1;

	private static Camera cam;

	private static void Refresh()
	{
		if (frame != Time.frameCount)
		{
			frame = Time.frameCount;
			if (cam == null)
			{
				cam = Camera.main;
			}
			if (cam != null)
			{
				GeometryUtility.CalculateFrustumPlanes(cam, planes);
			}
		}
	}

	public static bool Visible(Vector3 pos, float radius = 2.5f)
	{
		Refresh();
		if (cam == null)
		{
			return true;
		}
		return GeometryUtility.TestPlanesAABB(planes, new Bounds(pos, new Vector3(radius * 2f, radius * 2f, radius * 2f)));
	}
}
