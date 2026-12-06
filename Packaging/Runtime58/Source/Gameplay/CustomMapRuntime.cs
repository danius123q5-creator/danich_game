using System.Collections.Generic;
using UnityEngine;

public static class CustomMapRuntime
{
	public static UserMapDocument Document;

	public static void Build(Transform world)
	{
		Document.Validate();
		foreach (UserMapBrush brush in Document.brushes)
		{
			FieldMapCulling.Decoration(UserBrushMesh.Create(brush, world));
		}
		foreach (UserMapEntity entity in Document.entities)
		{
			if (entity.kind == "building")
			{
				Buildable.Create(entity.type, entity.position, Quaternion.Euler(entity.rotation), null);
			}
		}
	}

	public static float Height(float x, float z)
	{
		if (Document == null)
		{
			return 0f;
		}
		float num = -100f;
		foreach (UserMapBrush brush in Document.brushes)
		{
			Quaternion quaternion = Quaternion.Inverse(Quaternion.Euler(brush.rotation));
			Ray ray = new Ray(quaternion * (new Vector3(x, 2000f, z) - brush.position), quaternion * Vector3.down);
			if (new Bounds(Vector3.zero, brush.size).IntersectRay(ray, out float distance))
			{
				num = Mathf.Max(num, 2000f - distance);
			}
		}
		return num;
	}

	public static Vector3 EnemySpawn()
	{
		List<UserMapEntity> list = Document.entities.FindAll((UserMapEntity e) => e.kind == "enemy");
		if (list.Count > 0)
		{
			return list[Random.Range(0, list.Count)].position;
		}
		Vector3 result = Document.playerSpawn + new Vector3(20f, 0f, 20f);
		result.y = Height(result.x, result.z) + 1.5f;
		return result;
	}
}
