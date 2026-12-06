using System;
using UnityEngine;

[Serializable]
public class UserMapBrush
{
	public int id;

	public Vector3 position;

	public Vector3 size = Vector3.one * 2f;

	public Vector3 rotation;

	public string[] materials = new string[6] { "Бетон", "Бетон", "Бетон", "Бетон", "Бетон", "Бетон" };

	public float tileSize = 2f;
}
