using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public static class FieldLandscapeMacroCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string msg)
	{
		if (!pass)
		{
			throw new InvalidOperationException(msg);
		}
		Debug.Log("LANDSCAPE QA " + msg);
	}

	public static IEnumerator Run(GameRoot root)
	{
		int[] array = new int[7] { 0, 1, 3, 4, 5, 6, 7 };
		for (int i = 0; i < array.Length; i++)
		{
			int map = (GameBootstrap.MapVariant = array[i]);
			GameRoot.Sandbox = true;
			typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
			float until = Time.realtimeSinceStartup + 30f;
			while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0 || root.LoadingWorld) && Time.realtimeSinceStartup < until)
			{
				yield return null;
			}
			Transform terrain = GameBootstrap.World.Find("Terrain");
			Check(terrain, "terrain map " + map);
			Material sharedMaterial = terrain.GetComponent<Renderer>().sharedMaterial;
			Texture texture = sharedMaterial.GetTexture("_DetailAlbedoMap");
			Check((bool)texture && texture.width == 512 && texture.height == 512 && texture.name.Contains("Unique terrain") && sharedMaterial.GetTextureScale("_DetailAlbedoMap") == Vector2.one, "map " + map + " unique 512 macro and untiled terrain coordinates");
			MeshCollider component = terrain.GetComponent<MeshCollider>();
			Check((bool)component && component.sharedMesh == terrain.GetComponent<MeshFilter>().sharedMesh, "map " + map + " original physical terrain mesh");
			EngineerGraphics.Preset(ultra: false);
			CullingSettings.Enabled = true;
			yield return new WaitForSecondsRealtime(1.4f);
			FieldTerrainVegetation component2 = terrain.GetComponent<FieldTerrainVegetation>();
			Check((bool)component2 && component2.ChunkCount > 0, "map " + map + " visual chunk cover");
			Debug.Log("LANDSCAPE QA vegetation map=" + map + " shrubs=" + component2.ShrubCount + " outcrops=" + component2.OutcropCount + " chunks=" + component2.ChunkCount);
			if (map == 0 || map == 1 || map == 6)
			{
				Check(component2.ShrubCount > 0, "map " + map + " actual shrub clusters");
			}
			if (map == 5 || map == 7)
			{
				Check(component2.OutcropCount > 0, "map " + map + " actual outcrop clusters");
			}
			MeshFilter[] componentsInChildren = terrain.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				if (!(meshFilter.gameObject == terrain.gameObject) && meshFilter.name.StartsWith("Field terrain grass"))
				{
					Check(meshFilter.GetComponentsInChildren<Collider>(includeInactive: true).Length == 0, "map " + map + " visual foliage and rocks have no colliders");
				}
			}
			Vector3 position = PlayerController.All[0].transform.position;
			FieldCameraCheck.Photo("landscape-map" + map, position + new Vector3(-4f, 5f, -9f), position + new Vector3(0f, 2f, 15f));
			root.ExitToMenu();
			yield return null;
			yield return null;
		}
	}
}
