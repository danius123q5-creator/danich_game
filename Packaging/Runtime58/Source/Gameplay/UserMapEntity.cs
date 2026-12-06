using System;
using UnityEngine;

[Serializable]
public class UserMapEntity
{
	public int id;

	public int type;

	public string kind = "building";

	public Vector3 position;

	public Vector3 rotation;
}
