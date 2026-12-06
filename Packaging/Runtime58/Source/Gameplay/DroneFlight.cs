using UnityEngine;

public static class DroneFlight
{
	public const float CruiseAlt = 10f;

	public static Vector3 Path(Vector3 launch, Vector3 aim, float t01)
	{
		return FieldGameplay.Flight(launch, aim, t01);
	}
}
