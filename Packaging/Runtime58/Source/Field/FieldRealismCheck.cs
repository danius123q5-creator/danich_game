using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public static class FieldRealismCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string text)
	{
		if (!pass)
		{
			throw new InvalidOperationException(text);
		}
		Debug.Log("REALISM " + text);
	}

	public static IEnumerator Run(GameRoot root)
	{
		if (string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()))
		{
			throw new InvalidOperationException("isolated profile required");
		}
		UnityEngine.Random.InitState(57291);
		GameBootstrap.MapVariant = 0;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 20f;
		while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && (bool)Camera.main, "forest ready");
		EngineerGraphics.Preset(ultra: false);
		EngineerGraphics.Reflections = true;
		EngineerGraphics.Apply();
		yield return new WaitForSecondsRealtime(2f);
		Transform transform = GameBootstrap.World.Find("Terrain");
		FieldTerrainVegetation component = transform.GetComponent<FieldTerrainVegetation>();
		if (!FieldTerrainVegetation.Disabled)
		{
			Check((bool)component && component.ChunkCount >= 16 && component.BladeCount > 1000, "batched grass meshes " + component.ChunkCount + " chunks " + component.BladeCount + " blades");
			Check(component.GetComponentsInChildren<Collider>().Length == 1, "vegetation adds no colliders");
			Check(component.PebbleCount > 0, "decorative pebbles " + component.PebbleCount);
			Material sharedMaterial = transform.GetComponent<Renderer>().sharedMaterial;
			Check((bool)sharedMaterial.mainTexture && sharedMaterial.mainTexture.name == "FieldPhotoForestFloor.jpg", "photographic albedo present");
			Check(sharedMaterial.HasProperty("_BumpMap") && (bool)sharedMaterial.GetTexture("_BumpMap") && sharedMaterial.GetTexture("_BumpMap").name == "FieldPhotoForestFloorNormal.jpg", "normal texture bound");
		}
		Vector3 position = PlayerController.All[0].transform.position;
		Collider component2 = transform.GetComponent<Collider>();
		Transform transform2 = null;
		float num = 99999f;
		foreach (Transform item in GameBootstrap.World)
		{
			if (!(item.name != "Tree"))
			{
				float sqrMagnitude = (item.position - position).sqrMagnitude;
				if (sqrMagnitude > 64f && sqrMagnitude < num)
				{
					num = sqrMagnitude;
					transform2 = item;
				}
			}
		}
		Vector3 vector = (transform2 ? new Vector3(transform2.position.x - position.x, 0f, transform2.position.z - position.z).normalized : Vector3.forward);
		if (vector.sqrMagnitude < 0.1f)
		{
			vector = Vector3.forward;
		}
		Vector3 vector2 = position + vector * 3f;
		if ((bool)component2 && component2.Raycast(new Ray(vector2 + Vector3.up * 100f, Vector3.down), out var hitInfo, 200f))
		{
			vector2 = hitInfo.point;
		}
		if ((bool)component2)
		{
			for (int i = -4; i <= 4; i++)
			{
				for (int j = -4; j <= 4; j++)
				{
					Vector3 vector3 = position + new Vector3(i * 2, 0f, j * 2);
					if (component2.Raycast(new Ray(vector3 + Vector3.up * 100f, Vector3.down), out hitInfo, 200f) && hitInfo.point.y > vector2.y + 0.05f)
					{
						vector2 = hitInfo.point;
					}
				}
			}
		}
		FieldCameraCheck.Photo("realism-landscape", vector2 + Vector3.up * 1.65f, vector2 + vector * 30f + Vector3.up * 2f);
		FieldCameraCheck.Photo("realism-ground", vector2 + Vector3.up * 0.9f - vector * 0.6f, vector2 + vector * 1.2f);
		if ((bool)transform2)
		{
			Vector3 position2 = transform2.position;
			FieldCameraCheck.Photo("realism-tree", position2 - vector * 7f + Vector3.up * 2.1f, position2 + Vector3.up * 4f);
		}
		Debug.Log("REALISM pictures captured");
	}
}
