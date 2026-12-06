using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldCivilMaterialsCheck
{
	private static void Check(bool ok, string msg)
	{
		if (!ok)
		{
			throw new InvalidOperationException(msg);
		}
		Debug.Log("CIVIL MATERIAL QA " + msg);
	}

	private static Vector3 Ground(float x, float z)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z), z);
	}

	public static IEnumerator Run(GameRoot root)
	{
		GameBootstrap.MapVariant = 2;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 30f;
		while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0 || root.LoadingWorld) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && PlayerController.All.Count > 0, "civil world");
		EngineerGraphics.Preset(ultra: false);
		CullingSettings.Enabled = false;
		PlayerController playerController = PlayerController.All[0];
		Vector3 start = playerController.transform.position + Vector3.forward * 12f;
		List<Buildable> builds = new List<Buildable>();
		int num = 0;
		int[] array = new int[6] { 27, 29, 31, 35, 47, 55 };
		for (int i = 0; i < array.Length; i++)
		{
			int type = array[i];
			Vector3 groundPos = Ground(start.x + (float)(num % 3) * 5.5f, start.z + (float)(num / 3) * 6.5f);
			num++;
			GameObject gameObject = Buildable.Create(type, groundPos, Quaternion.identity, playerController);
			Buildable buildable = (gameObject ? gameObject.GetComponent<Buildable>() : null);
			Check(buildable, "civil resource object " + type);
			buildable.LoadState(1, 100f, buildable.BuildCost);
			builds.Add(buildable);
		}
		yield return new WaitForSecondsRealtime(1.1f);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		foreach (Buildable item in builds)
		{
			MeshRenderer[] componentsInChildren = item.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			foreach (MeshRenderer meshRenderer in componentsInChildren)
			{
				Material[] sharedMaterials = meshRenderer.sharedMaterials;
				foreach (Material material in sharedMaterials)
				{
					if ((bool)material && material.name.StartsWith("Field572/Civil "))
					{
						Check(material.HasProperty("_BumpMap") && (bool)material.GetTexture("_BumpMap"), "relief on civil material " + item.Type);
						num2++;
					}
				}
				MeshFilter component = meshRenderer.GetComponent<MeshFilter>();
				if ((bool)component && (bool)component.sharedMesh && !(component.sharedMesh.name != "Civil rounded panel edges"))
				{
					num3++;
					Collider[] components = component.GetComponents<Collider>();
					for (int j = 0; j < components.Length; j++)
					{
						MeshCollider meshCollider = components[j] as MeshCollider;
						Check(!meshCollider || meshCollider.sharedMesh != component.sharedMesh, "physical collider does not use visual bevel");
						num4++;
					}
				}
			}
		}
		Check(num2 > 0 && num3 > 0, "enhanced actual material slots=" + num2 + " rounded=" + num3 + " colliders inspected=" + num4);
		Vector3 eye = Ground(start.x + 5f, start.z - 7f) + Vector3.up * 3.1f;
		Vector3 interest = Ground(start.x + 5f, start.z + 6f) + Vector3.up * 1.8f;
		FieldCameraCheck.Photo("civil-materials-close", eye, interest);
		Debug.Log("CIVIL MATERIAL QA PASS");
	}
}
