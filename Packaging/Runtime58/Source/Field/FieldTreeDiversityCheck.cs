using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldTreeDiversityCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool ok, string message)
	{
		if (!ok)
		{
			throw new InvalidOperationException(message);
		}
		Debug.Log("TREE VISUAL " + message);
	}

	private static Vector3 Ground(float x, float z)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z), z);
	}

	private static bool Culled(Renderer[] parts, bool wantMesh)
	{
		foreach (Renderer renderer in parts)
		{
			if ((bool)renderer && renderer.enabled && renderer.forceRenderingOff == wantMesh)
			{
				return false;
			}
		}
		return true;
	}

	private static IEnumerator WaitState(Transform tree, object entry, Renderer[] parts, bool mesh, bool sprite, string label)
	{
		FieldInfo cardField = entry.GetType().GetField("card", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		float until = Time.realtimeSinceStartup + 10f;
		bool ok = false;
		while (Time.realtimeSinceStartup < until)
		{
			Transform transform = (Transform)cardField.GetValue(entry);
			ok = Culled(parts, mesh) && ((bool)transform && transform.gameObject.activeSelf) == sprite;
			if (ok)
			{
				break;
			}
			yield return null;
		}
		Check(ok, label + " all visual renderers and LOD");
		FieldTree component = tree.GetComponent<FieldTree>();
		Collider collider = (component ? FieldGeometry.Surface(component.stem) : null);
		Check(tree.gameObject.activeSelf && (bool)collider && collider.enabled, label + " retained original collider");
	}

	private static IEnumerator HoldView(Camera cam, Vector3 eye, Quaternion rotation, float fov, float seconds)
	{
		float end = Time.realtimeSinceStartup + seconds;
		do
		{
			cam.transform.SetPositionAndRotation(eye, rotation);
			cam.fieldOfView = fov;
			yield return null;
		}
		while (Time.realtimeSinceStartup < end);
	}

	private static void ReadVegetation(FieldTerrainVegetation cover, string label, out int total, out int visible, out int chunks)
	{
		FieldMapCulling.VegetationStats(out total, out visible, out var grasses, out var visibleGrasses);
		chunks = cover.VisibleChunkCount;
		Debug.Log("VEGETATION LIVE " + label + " trees=" + visible + "/" + total + " grassEntries=" + visibleGrasses + "/" + grasses + " chunks=" + chunks + "/" + cover.RenderableChunkCount + " blades=" + cover.VisibleBladeCount + "/" + cover.BladeCount);
	}

	private static IEnumerator RealMap(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "real vegetation isolated profile");
		root.LoadSlot(0);
		float end = Time.realtimeSinceStartup + 45f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying || root.LoadingWorld || FieldLoad.Active || PlayerController.All.Count == 0 || !Camera.main) && Time.realtimeSinceStartup < end)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && (bool)Camera.main && GameRoot.IsPlaying && !root.LoadingWorld && !FieldLoad.Active, "existing map loaded");
		Transform world = GameBootstrap.World;
		Camera cam = Camera.main;
		FieldForestVisualInfo[] info = world.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true);
		int buildings = Buildable.All.Count;
		Check(info.Length > 100 && buildings > 0, "untouched existing forest " + info.Length + " trees and " + buildings + " buildings");
		Transform transform = world.Find("Terrain");
		Check(transform, "actual terrain");
		FieldTerrainVegetation cover = transform.GetComponent<FieldTerrainVegetation>();
		Check(cover, "actual generated 3D grass component");
		end = Time.realtimeSinceStartup + 15f;
		while ((cover.ChunkCount < 25 || cover.BladeCount < 1000) && Time.realtimeSinceStartup < end)
		{
			yield return null;
		}
		Check(cover.ChunkCount >= 25 && cover.BladeCount > 1000, "all 25 near-ground cells generated");
		Vector3 eye = cam.transform.position;
		Quaternion rotation = cam.transform.rotation;
		float fov = cam.fieldOfView;
		Quaternion heading = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
		float wide = 140f;
		bool enabled = CullingSettings.Enabled;
		float radius = CullingSettings.Radius;
		float angle = CullingSettings.ActiveAngle;
		try
		{
			CullingSettings.Enabled = false;
			CullingSettings.Radius = 10f;
			CullingSettings.ActiveAngle = 30f;
			IEnumerator hold = HoldView(cam, eye, heading, wide, 1.1f);
			while (hold.MoveNext())
			{
				yield return hold.Current;
			}
			ReadVegetation(cover, "disabled", out var total, out var allTrees, out var allGrass);
			Check(total == info.Length && allTrees == total && allGrass == cover.RenderableChunkCount, "every real map tree and grass chunk registered and restored with culling off");
			FieldForestVisualInfo[] array = info;
			foreach (FieldForestVisualInfo fieldForestVisualInfo in array)
			{
				CheckQuiet((bool)fieldForestVisualInfo && FieldMapCulling.TreeRegistered(fieldForestVisualInfo.gameObject) && (bool)fieldForestVisualInfo.StandingCollider && fieldForestVisualInfo.StandingCollider.enabled, "missing real tree collider or registration");
			}
			CullingSettings.Enabled = true;
			CullingSettings.Radius = 200f;
			CullingSettings.ActiveAngle = 360f;
			hold = HoldView(cam, eye, heading, wide, 1.1f);
			while (hold.MoveNext())
			{
				yield return hold.Current;
			}
			ReadVegetation(cover, "200m/360deg", out total, out var broadTrees, out var broadGrass);
			Check(broadTrees > 0 && broadGrass > 0 && broadTrees < allTrees && broadGrass < allGrass, "visible-sector draws fewer real trees and grass chunks");
			FieldCameraCheck.Photo("vegetation-live-wide", eye, eye + heading * Vector3.forward * 20f);
			CullingSettings.Radius = 10f;
			hold = HoldView(cam, eye, heading, wide, 0.9f);
			while (hold.MoveNext())
			{
				yield return hold.Current;
			}
			ReadVegetation(cover, "10m/360deg", out total, out var visible, out var chunks);
			Check(visible < broadTrees && chunks < broadGrass, "configured radius cuts real forest and grass");
			FieldCameraCheck.Photo("vegetation-live-radius10", eye, eye + heading * Vector3.forward * 20f);
			CullingSettings.Radius = 200f;
			CullingSettings.ActiveAngle = 30f;
			hold = HoldView(cam, eye, heading, wide, 0.9f);
			while (hold.MoveNext())
			{
				yield return hold.Current;
			}
			ReadVegetation(cover, "200m/30deg", out total, out var visible2, out var chunks2);
			Check(visible2 < broadTrees && chunks2 < broadGrass, "configured angle cuts real forest and grass even inside wide camera frustum");
			FieldCameraCheck.Photo("vegetation-live-angle30", eye, eye + heading * Vector3.forward * 20f);
			HashSet<GameObject> seen = new HashSet<GameObject>();
			array = info;
			foreach (FieldForestVisualInfo fieldForestVisualInfo2 in array)
			{
				if (FieldMapCulling.TreeVisible(fieldForestVisualInfo2.gameObject))
				{
					seen.Add(fieldForestVisualInfo2.gameObject);
				}
			}
			Quaternion rotation2 = heading * Quaternion.Euler(0f, 180f, 0f);
			hold = HoldView(cam, eye, rotation2, wide, 1.1f);
			while (hold.MoveNext())
			{
				yield return hold.Current;
			}
			ReadVegetation(cover, "turned 180deg", out total, out var _, out var chunks3);
			int num = 0;
			array = info;
			foreach (FieldForestVisualInfo fieldForestVisualInfo3 in array)
			{
				if (!seen.Contains(fieldForestVisualInfo3.gameObject) && FieldMapCulling.TreeVisible(fieldForestVisualInfo3.gameObject))
				{
					num++;
				}
			}
			Check(num > 0 && chunks3 > 0, "rotation restores previously hidden real trees " + num + " and grass");
			CullingSettings.Enabled = false;
			hold = HoldView(cam, eye, heading, wide, 0.9f);
			while (hold.MoveNext())
			{
				yield return hold.Current;
			}
			ReadVegetation(cover, "disabled again", out total, out var visible4, out var chunks4);
			Check(visible4 == allTrees && chunks4 == allGrass && Buildable.All.Count == buildings && world.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true).Length == info.Length, "off restores visuals without removing terrain trees or buildings");
			array = info;
			foreach (FieldForestVisualInfo fieldForestVisualInfo4 in array)
			{
				CheckQuiet((bool)fieldForestVisualInfo4 && fieldForestVisualInfo4.gameObject.activeInHierarchy && (bool)fieldForestVisualInfo4.StandingCollider && fieldForestVisualInfo4.StandingCollider.enabled, "culling touched real tree collision/state");
			}
		}
		finally
		{
			CullingSettings.Enabled = enabled;
			CullingSettings.Radius = radius;
			CullingSettings.ActiveAngle = angle;
			if ((bool)cam)
			{
				cam.fieldOfView = fov;
				cam.transform.SetPositionAndRotation(eye, rotation);
			}
		}
		Debug.Log("VEGETATION LIVE PASS");
	}

	private static void CheckQuiet(bool ok, string text)
	{
		if (!ok)
		{
			throw new InvalidOperationException(text);
		}
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated profile");
		if (Array.IndexOf(Environment.GetCommandLineArgs(), "-real-vegetation-culling-check") >= 0)
		{
			IEnumerator actual = RealMap(root);
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
			yield break;
		}
		GameBootstrap.MapVariant = 0;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 35f;
		while ((!GameBootstrap.World || PlayerController.All.Count == 0 || !GameRoot.IsPlaying || root.LoadingWorld) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && GameRoot.IsPlaying && PlayerController.All.Count > 0, "world loaded");
		EngineerGraphics.Preset(ultra: false);
		CullingSettings.Enabled = true;
		Vector3 position = PlayerController.All[0].transform.position;
		float x = position.x + 23f;
		float z = position.z + 31f;
		Transform sample = null;
		int[] array = new int[4] { 0, 1, 3, 4 };
		for (int i = 0; i < array.Length; i++)
		{
			int num = array[i];
			HashSet<string> hashSet = new HashSet<string>();
			float num2 = float.MaxValue;
			float num3 = 0f;
			for (int j = 0; j < 5; j++)
			{
				Vector3 pos = Ground(x + (float)(j * 7), z + (float)(num * 9));
				int childCount = GameBootstrap.World.childCount;
				GameBootstrap.BuildTree(pos, j, num);
				Check(GameBootstrap.World.childCount > childCount, "created tree style=" + num + " variant=" + j);
				Transform child = GameBootstrap.World.GetChild(childCount);
				FieldForestVisualInfo component = child.GetComponent<FieldForestVisualInfo>();
				Check((bool)component && component.VisualHeight > component.BaselineHeight * 1.15f, "taller visual " + (component ? component.Species : "missing"));
				hashSet.Add(component.Species);
				num2 = Mathf.Min(num2, component.VisualHeight);
				num3 = Mathf.Max(num3, component.VisualHeight);
				long num4 = 0L;
				MeshFilter[] componentsInChildren = child.GetComponentsInChildren<MeshFilter>(includeInactive: true);
				foreach (MeshFilter meshFilter in componentsInChildren)
				{
					if (!meshFilter.sharedMesh || !meshFilter.GetComponent<Renderer>() || !meshFilter.GetComponent<Renderer>().enabled)
					{
						continue;
					}
					for (int l = 0; l < meshFilter.sharedMesh.subMeshCount; l++)
					{
						num4 += meshFilter.sharedMesh.GetIndexCount(l) / 3;
					}
					if (meshFilter.sharedMesh.name == "Field canopy")
					{
						Collider[] components = meshFilter.GetComponents<Collider>();
						for (int m = 0; m < components.Length; m++)
						{
							Check(!components[m].enabled, "decorative tree part has no collider");
						}
					}
				}
				FieldTree component2 = child.GetComponent<FieldTree>();
				Collider collider = (component2 ? FieldGeometry.Surface(component2.stem) : null);
				Check(collider is CapsuleCollider && collider == component.StandingCollider && collider.enabled && num4 > 0 && num4 < 65000, "compact trunk collision and bounded visible geometry " + num4 + " tris");
				if (num == 0 && j == 0)
				{
					sample = child;
				}
			}
			Check(hashSet.Count == 5 && num3 - num2 > 0.7f, "five distinct silhouettes style=" + num + " height range=" + num2 + ".." + num3);
			yield return null;
		}
		Check(sample, "sample tree available");
		FieldMapCulling component3 = GameBootstrap.World.GetComponent<FieldMapCulling>();
		IDictionary dictionary = (IDictionary)typeof(FieldMapCulling).GetField("roots", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(component3);
		Check(dictionary.Contains(sample.gameObject), "tree registered with map culler");
		object entry = dictionary[sample.gameObject];
		Renderer[] parts = sample.GetComponentsInChildren<Renderer>(includeInactive: true);
		Bounds bounds = default(Bounds);
		bool flag = true;
		Renderer[] array2 = parts;
		foreach (Renderer renderer in array2)
		{
			if ((bool)renderer && renderer.enabled)
			{
				Bounds bounds2 = FieldMapCulling.WorldBounds(renderer);
				if (flag)
				{
					bounds = bounds2;
					flag = false;
				}
				else
				{
					bounds.Encapsulate(bounds2);
				}
			}
		}
		Check(!flag, "whole crown and trunk bounds");
		Camera camera = Camera.main;
		Camera observer = new GameObject("Tree visual QA camera").AddComponent<Camera>();
		observer.CopyFrom(camera);
		observer.depth = -200f;
		observer.cullingMask = 0;
		camera.tag = "Untagged";
		observer.tag = "MainCamera";
		try
		{
			observer.transform.SetPositionAndRotation(bounds.center - Vector3.forward * 40f, Quaternion.identity);
			IEnumerator actual = WaitState(sample, entry, parts, mesh: true, sprite: false, "near");
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
			observer.transform.position = bounds.center - Vector3.forward * 82f;
			actual = WaitState(sample, entry, parts, mesh: false, sprite: true, "distant visible LOD");
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
			observer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
			actual = WaitState(sample, entry, parts, mesh: false, sprite: false, "behind camera");
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
			observer.transform.rotation = Quaternion.identity;
			actual = WaitState(sample, entry, parts, mesh: false, sprite: true, "turn back restores LOD");
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
			observer.transform.position = bounds.center - Vector3.forward * (CullingSettings.Radius + 45f);
			actual = WaitState(sample, entry, parts, mesh: false, sprite: false, "beyond configured radius");
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
			float num5 = Mathf.Min(CullingSettings.ActiveAngle, 360f - CullingSettings.BlindAngle);
			if (num5 < 150f && CullingSettings.Radius > 105f)
			{
				float y = Mathf.Min(79f, num5 * 0.5f + 12f);
				Vector3 dir = Quaternion.Euler(0f, y, 0f) * Vector3.forward;
				observer.fieldOfView = 155f;
				observer.aspect = 1.7777778f;
				observer.transform.SetPositionAndRotation(bounds.center - dir * 100f, Quaternion.identity);
				Check(GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(observer), bounds), "wide camera sees tree outside configured sector");
				actual = WaitState(sample, entry, parts, mesh: false, sprite: false, "outside configured sector");
				while (actual.MoveNext())
				{
					yield return actual.Current;
				}
				observer.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
				actual = WaitState(sample, entry, parts, mesh: false, sprite: true, "turn into configured sector restores LOD");
				while (actual.MoveNext())
				{
					yield return actual.Current;
				}
			}
			observer.transform.SetPositionAndRotation(bounds.center + Vector3.forward * (CullingSettings.Radius + 45f), Quaternion.identity);
			CullingSettings.Enabled = false;
			actual = WaitState(sample, entry, parts, mesh: true, sprite: false, "culling disabled restores geometry");
			while (actual.MoveNext())
			{
				yield return actual.Current;
			}
		}
		finally
		{
			observer.tag = "Untagged";
			camera.tag = "MainCamera";
			UnityEngine.Object.Destroy(observer.gameObject);
			CullingSettings.Enabled = true;
		}
		FieldCameraCheck.Photo("tree-diversity-forest", Ground(x + 14f, z - 15f) + Vector3.up * 4f, Ground(x + 14f, z) + Vector3.up * 7f);
		FieldCameraCheck.Photo("tree-diversity-conifer", Ground(x + 14f, z + 1f) + Vector3.up * 4f, Ground(x + 14f, z + 9f) + Vector3.up * 8f);
		Debug.Log("TREE VISUAL PASS");
	}
}
