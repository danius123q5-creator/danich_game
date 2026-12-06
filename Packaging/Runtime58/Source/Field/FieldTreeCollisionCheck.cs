using System;
using System.Collections;
using UnityEngine;

public static class FieldTreeCollisionCheck
{
	private static void Check(bool ok, string label)
	{
		if (!ok)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("TREE COLLISION " + label);
	}

	private static Vector3 Ground(float x, float z)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z), z);
	}

	private static int ValidateForest()
	{
		int num = 0;
		FieldForestVisualInfo[] componentsInChildren = GameBootstrap.World.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true);
		foreach (FieldForestVisualInfo fieldForestVisualInfo in componentsInChildren)
		{
			CapsuleCollider standingCollider = fieldForestVisualInfo.StandingCollider;
			if (!standingCollider || !standingCollider.enabled || fieldForestVisualInfo.TrunkRadius <= 0.06f)
			{
				throw new InvalidOperationException("Missing compact trunk: " + fieldForestVisualInfo.Species);
			}
			Vector3 extents = standingCollider.bounds.extents;
			if (Mathf.Abs(Mathf.Max(extents.x, extents.z) - fieldForestVisualInfo.TrunkRadius) >= 0.09f)
			{
				throw new InvalidOperationException("Trunk width mismatch: " + fieldForestVisualInfo.Species + " expected=" + fieldForestVisualInfo.TrunkRadius + " actual=" + extents);
			}
			int num2 = 0;
			Collider[] componentsInChildren2 = fieldForestVisualInfo.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren2)
			{
				if (collider.enabled && !collider.isTrigger)
				{
					num2++;
				}
			}
			if (num2 != 1)
			{
				throw new InvalidOperationException("Extra tree collider: " + fieldForestVisualInfo.Species + " count=" + num2);
			}
			num++;
		}
		Debug.Log("TREE COLLISION validated " + num + " compact trunks and no crown colliders");
		return num;
	}

	private static IEnumerator WaitLoad(GameRoot root)
	{
		float until = Time.realtimeSinceStartup + 45f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying || root.LoadingWorld || FieldLoad.Active || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && GameRoot.IsPlaying && !root.LoadingWorld && PlayerController.All.Count > 0, "existing defense profile loaded");
	}

	private static void SetPlayer(PlayerController player, CharacterController cc, Vector3 p)
	{
		cc.enabled = false;
		player.transform.position = p;
		cc.enabled = true;
		Physics.SyncTransforms();
	}

	private static Vector3 FeetPosition(CharacterController cc, float x, float z)
	{
		return Ground(x, z) + Vector3.up * (cc.height * 0.5f - cc.center.y + 0.06f);
	}

	private static Transform AddTree(float x, float z, int seed)
	{
		int childCount = GameBootstrap.World.childCount;
		GameBootstrap.BuildTree(Ground(x, z), seed, 0);
		Check(GameBootstrap.World.childCount > childCount, "test tree placed");
		return GameBootstrap.World.GetChild(childCount);
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated profile");
		root.LoadSlot(0);
		IEnumerator load = WaitLoad(root);
		while (load.MoveNext())
		{
			yield return load.Current;
		}
		Physics.SyncTransforms();
		int count = ValidateForest();
		int buildings = Buildable.All.Count;
		Check(count > 100 && buildings > 0, "existing tree belts preserved count=" + count + " buildings=" + buildings);
		PlayerController playerController = PlayerController.All[0];
		CharacterController component = playerController.GetComponent<CharacterController>();
		Check((bool)component && component.enabled, "real player character controller");
		Vector3 position = playerController.transform.position;
		float num = 215f;
		float num2 = 215f;
		float num3 = 0.84f;
		Transform transform = AddTree(num - num3, num2, 2);
		Transform transform2 = AddTree(num + num3, num2, 1);
		Physics.SyncTransforms();
		FieldForestVisualInfo component2 = transform.GetComponent<FieldForestVisualInfo>();
		FieldForestVisualInfo component3 = transform2.GetComponent<FieldForestVisualInfo>();
		Check((bool)component2 && (bool)component3 && (bool)component2.StandingCollider && (bool)component3.StandingCollider, "two compact trunks form a narrow gap");
		float num4 = 2f * num3 - component2.TrunkRadius - component3.TrunkRadius;
		Check(num4 > component.radius * 2f && num4 < component.radius * 2f + 0.7f, "gap measured against actual player width " + num4);
		SetPlayer(playerController, component, FeetPosition(component, num, num2 - 3f));
		for (int i = 0; i < 12; i++)
		{
			Vector3 position2 = playerController.transform.position;
			Vector3 vector = FeetPosition(component, num, num2 - 3f + (float)(i + 1) * 0.5f);
			component.Move(new Vector3(vector.x - position2.x, vector.y - position2.y, vector.z - position2.z));
		}
		Check(playerController.transform.position.z > num2 + 2.55f, "real player passes between two close trunks");
		SetPlayer(playerController, component, FeetPosition(component, num - num3, num2 - 2f));
		for (int j = 0; j < 8; j++)
		{
			Vector3 position3 = playerController.transform.position;
			Vector3 vector2 = FeetPosition(component, num - num3, num2 - 2f + (float)(j + 1) * 0.5f);
			component.Move(new Vector3(vector2.x - position3.x, vector2.y - position3.y, vector2.z - position3.z));
		}
		Check(playerController.transform.position.z < num2 - 0.3f, "visible trunk still blocks direct movement");
		SetPlayer(playerController, component, position);
		DestroySample(transform);
		DestroySample(transform2);
		yield return null;
		root.Save();
		SaveSystem.WriteSlot(0, null);
		root.ExitToMenu();
		yield return null;
		yield return null;
		root.LoadSlot(0);
		load = WaitLoad(root);
		while (load.MoveNext())
		{
			yield return load.Current;
		}
		Physics.SyncTransforms();
		Check(ValidateForest() == count && Buildable.All.Count == buildings, "same tree belts/buildings reload from isolated save");
		Debug.Log("TREE COLLISION PASS");
	}

	private static void DestroySample(Transform tree)
	{
		if ((bool)tree)
		{
			UnityEngine.Object.Destroy(tree.gameObject);
		}
	}
}
