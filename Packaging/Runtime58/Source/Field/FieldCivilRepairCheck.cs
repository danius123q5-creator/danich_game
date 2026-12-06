using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldCivilRepairCheck
{
	private sealed class Fixture
	{
		public Buildable Building;

		public MeshFilter Filter;

		public Mesh Mesh;

		public Collider Normal;

		public MeshCollider Broken;

		public Material[] Materials;

		public Vector3 Position;
	}

	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string label)
	{
		if (!pass)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("CIVIL REPAIR " + label);
	}

	private static Fixture MissingModel(Buildable b, bool blank)
	{
		FieldBounds component = b.GetComponent<FieldBounds>();
		Check((bool)component && component.structure != null, "ordinary civilian cached model");
		MeshFilter meshFilter = null;
		Collider collider = null;
		MeshFilter[] structure = component.structure;
		foreach (MeshFilter meshFilter2 in structure)
		{
			if (!meshFilter2 || !meshFilter2.sharedMesh || !meshFilter2.GetComponent<MeshRenderer>())
			{
				continue;
			}
			Collider[] components = meshFilter2.GetComponents<Collider>();
			foreach (Collider collider2 in components)
			{
				if (collider2.enabled && !collider2.isTrigger)
				{
					meshFilter = meshFilter2;
					collider = collider2;
					break;
				}
			}
			if ((bool)meshFilter)
			{
				break;
			}
		}
		Check((bool)meshFilter && (bool)collider, "actual civil visual and original collider");
		MeshRenderer component2 = meshFilter.GetComponent<MeshRenderer>();
		Mesh sharedMesh = meshFilter.sharedMesh;
		Material[] sharedMaterials = component2.sharedMaterials;
		BreakablePart breakablePart = meshFilter.gameObject.AddComponent<BreakablePart>();
		breakablePart.Init(meshFilter, collider);
		Mesh mesh = UnityEngine.Object.Instantiate(sharedMesh);
		mesh.name = "QA altered civilian model";
		Vector3[] vertices = mesh.vertices;
		for (int k = 0; k < vertices.Length; k++)
		{
			vertices[k] *= 0.6f;
		}
		mesh.vertices = vertices;
		mesh.RecalculateBounds();
		MeshCollider meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();
		meshCollider.sharedMesh = mesh;
		typeof(BreakablePart).GetField("damaged", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(breakablePart, mesh);
		typeof(BreakablePart).GetField("collision", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(breakablePart, meshCollider);
		meshFilter.sharedMesh = (blank ? null : mesh);
		collider.enabled = false;
		b.Health = b.MaxHealth * 0.45f;
		return new Fixture
		{
			Building = b,
			Filter = meshFilter,
			Mesh = sharedMesh,
			Normal = collider,
			Broken = meshCollider,
			Materials = sharedMaterials,
			Position = b.transform.position
		};
	}

	private static void Restored(Fixture f)
	{
		Check(f.Building.Health >= f.Building.MaxHealth - 0.01f, "full repair health");
		Check(f.Filter.sharedMesh == f.Mesh && f.Normal.enabled, "exact original visual mesh and collider restored");
		Material[] sharedMaterials = f.Filter.GetComponent<Renderer>().sharedMaterials;
		Check(sharedMaterials.Length == f.Materials.Length, "original material count");
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			Check(sharedMaterials[i] == f.Materials[i], "original material reference");
		}
		Check(!f.Broken || !f.Broken.enabled, "old damaged collider disabled");
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated profile");
		GameRoot.Sandbox = false;
		GameRoot.Hardcore = false;
		GameBootstrap.MapVariant = 2;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 30f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying || root.LoadingWorld || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && GameRoot.IsPlaying && !root.LoadingWorld, "world ready");
		PlayerController playerController = PlayerController.All[0];
		Vector3 vector = playerController.transform.position + new Vector3(24f, 0f, 23f);
		List<Buildable> objects = new List<Buildable>();
		int num = 0;
		int[] array = new int[18]
		{
			1, 4, 5, 6, 12, 20, 26, 27, 29, 30,
			31, 47, 48, 50, 51, 52, 55, 56
		};
		for (int i = 0; i < array.Length; i++)
		{
			int type = array[i];
			Vector3 groundPos = vector + new Vector3((num % 5 - 2) * 12, 0f, num / 5 * 13);
			num++;
			groundPos.y = GameBootstrap.Hill(groundPos.x, groundPos.z);
			GameObject gameObject = Buildable.Create(type, groundPos, Quaternion.identity, playerController);
			Buildable buildable = (gameObject ? gameObject.GetComponent<Buildable>() : null);
			Check(FieldCivilRepair.Eligible(buildable), "ordinary civil/industrial structure " + type);
			buildable.LoadState(1, 100f, buildable.BuildCost);
			buildable.Health = buildable.MaxHealth;
			objects.Add(buildable);
		}
		yield return null;
		yield return null;
		List<Fixture> fixtures = new List<Fixture>();
		foreach (Buildable item in objects)
		{
			Check(!item.Building, "construction complete");
			Fixture fixture = MissingModel(item, item.Type == 6 || item.Type == 29 || item.Type == 50);
			fixtures.Add(fixture);
			item.Repair(item.MaxHealth * 0.1f);
			Check(item.Health < item.MaxHealth && fixture.Filter.sharedMesh != fixture.Mesh && !fixture.Normal.enabled, "partial repair does not force full model");
			item.Repair(item.MaxHealth);
			Restored(fixture);
			item.Repair(0f);
			Restored(fixture);
		}
		yield return null;
		yield return null;
		foreach (Fixture item2 in fixtures)
		{
			Restored(item2);
			Check(!item2.Broken, "old damaged collider removed");
		}
		root.Save();
		SaveSystem.WriteSlot(0, null);
		root.ExitToMenu();
		yield return null;
		yield return null;
		root.LoadSlot(0);
		until = Time.realtimeSinceStartup + 30f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying || root.LoadingWorld || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		foreach (Fixture item3 in fixtures)
		{
			Buildable buildable2 = null;
			foreach (Buildable item4 in Buildable.All)
			{
				if (FieldCivilRepair.Eligible(item4) && (item4.transform.position - item3.Position).sqrMagnitude < 0.4f)
				{
					buildable2 = item4;
					break;
				}
			}
			Check((bool)buildable2 && buildable2.Health >= buildable2.MaxHealth - 0.01f, "repaired civil object persisted at full health");
			MeshFilter[] structure = buildable2.GetComponent<FieldBounds>().structure;
			foreach (MeshFilter meshFilter in structure)
			{
				Check((bool)meshFilter && (bool)meshFilter.sharedMesh, "reloaded original geometry present");
			}
			Check(buildable2.GetComponentInChildren<Collider>(), "reloaded original collision present");
		}
	}
}
