using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class UserMapDocument
{
	public int formatVersion = 1;

	public int nextId = 2;

	public string name = "Моя карта";

	public Vector3 playerSpawn = new Vector3(0f, 2f, -12f);

	public List<UserMapBrush> brushes = new List<UserMapBrush>();

	public List<UserMapEntity> entities = new List<UserMapEntity>();

	public static UserMapDocument New()
	{
		return new UserMapDocument
		{
			brushes = 
			{
				new UserMapBrush
				{
					id = 1,
					position = new Vector3(0f, -0.5f, 0f),
					size = new Vector3(256f, 1f, 256f)
				}
			}
		};
	}

	public UserMapDocument Copy()
	{
		return JsonUtility.FromJson<UserMapDocument>(JsonUtility.ToJson(this));
	}

	public void Validate()
	{
		if (formatVersion != 1 || brushes == null || brushes.Count > 2000 || entities == null || entities.Count > 500)
		{
			throw new Exception("Некорректный формат или слишком большая карта");
		}
		HashSet<int> hashSet = new HashSet<int>();
		int num = 0;
		foreach (UserMapBrush brush in brushes)
		{
			if (!hashSet.Add(brush.id) || !Finite(brush.position) || !Finite(brush.size) || !Finite(brush.rotation) || brush.position.magnitude > 10000f || brush.size.x < 0.1f || brush.size.y < 0.1f || brush.size.z < 0.1f || brush.size.magnitude > 2000f || brush.materials == null || brush.materials.Length != 6 || brush.tileSize < 0.1f || brush.tileSize > 128f)
			{
				throw new Exception("Некорректный браш");
			}
			num = Mathf.Max(num, brush.id);
		}
		foreach (UserMapEntity entity in entities)
		{
			if (!hashSet.Add(entity.id) || !Finite(entity.position) || !Finite(entity.rotation) || entity.type < 0 || entity.type > 57 || (entity.kind != "building" && entity.kind != "enemy"))
			{
				throw new Exception("Некорректный объект");
			}
			num = Mathf.Max(num, entity.id);
		}
		if (!Finite(playerSpawn))
		{
			throw new Exception("Некорректная точка игрока");
		}
		nextId = Mathf.Max(nextId, num + 1);
	}

	private static bool Finite(Vector3 v)
	{
		if (!float.IsNaN(v.x + v.y + v.z))
		{
			return !float.IsInfinity(v.x + v.y + v.z);
		}
		return false;
	}
}
