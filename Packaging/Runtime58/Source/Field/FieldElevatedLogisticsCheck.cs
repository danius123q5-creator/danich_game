using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldElevatedLogisticsCheck
{
	private static void Check(bool ok, string label)
	{
		if (!ok)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("ELEVATED " + label);
	}

	private static Vector3 Ground(float x, float z)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z), z);
	}

	private static Buildable Create(int type, Vector3 p, PlayerController owner)
	{
		GameObject gameObject = Buildable.Create(type, p, Quaternion.identity, owner);
		Buildable buildable = (gameObject ? gameObject.GetComponent<Buildable>() : null);
		Check(buildable, "created type=" + type);
		buildable.LoadState(1, 100f, buildable.BuildCost);
		return buildable;
	}

	private static void ExpectPreview(PlayerController p, int type, int groundHead, int raised, int groundTail)
	{
		int num = groundHead + raised + groundTail;
		List<GameObject> list = p.dragGhosts.FindAll((GameObject g) => (bool)g && g.activeSelf);
		Check(list.Count == num, "mixed preview count=" + num + " type=" + type);
		for (int num2 = 0; num2 < num; num2++)
		{
			bool flag = num2 >= groundHead && num2 < groundHead + raised;
			Check(FieldElevatedSupport.IsElevated(list[num2].transform, type) == flag, "mixed preview retained section " + num2 + " raised=" + flag);
		}
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated profile");
		Check(CullingSettings.Enabled && Mathf.Abs(CullingSettings.Radius - 200f) < 0.01f && Mathf.Abs(CullingSettings.ActiveAngle - 134f) < 0.01f && Mathf.Abs(CullingSettings.BlindAngle - 226f) < 0.01f, "default culling 200 / 134 / 226");
		GameBootstrap.MapVariant = 0;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float timeout = Time.realtimeSinceStartup + 20f;
		while ((!GameBootstrap.World || PlayerController.All.Count == 0) && Time.realtimeSinceStartup < timeout)
		{
			yield return null;
		}
		PlayerController p = PlayerController.All[0];
		p.Metal = 10000;
		Vector3 position = p.transform.position;
		float x = position.x + 31f;
		float z = position.z + 23f;
		OilDerrick oil = Create(29, Ground(x, z), p) as OilDerrick;
		MetalDrill metal = Create(32, Ground(x + 15f, z), p) as MetalDrill;
		Check((bool)oil && (bool)metal, "resource sources created");
		int total = 0;
		List<(int type, Vector3 pos, bool raised)> placed = new List<(int, Vector3, bool)>();
		int[] array = new int[2] { 27, 30 };
		for (int i = 0; i < array.Length; i++)
		{
			int num = array[i];
			float num2 = ((num == 27) ? x : (x + 15f));
			Vector3 a = Ground(num2, z + 3f);
			Vector3 b = Ground(num2, z + 12f);
			Vector3 b2 = Ground(num2, z + 24f);
			Vector3 b3 = Ground(num2, z + 30f);
			Create(num, Ground(num2, z + 33f), p);
			p.SelectedBuild = num;
			p.lmbArmed = true;
			p.layingDrag = true;
			float num3 = p.PlaceY(num, a.x, a.z);
			p.ShowDragPath(a, b);
			ExpectPreview(p, num, 4, 0, 0);
			Check(FieldElevatedLogistics.Toggle(p), "toggle next sections raised " + num);
			Check(Mathf.Abs(p.PlaceY(num, a.x, a.z) - num3 - FieldElevatedLogistics.Offset(num)) < 0.01f, "3.5 m expected next height for line " + num);
			p.ShowDragPath(a, b);
			ExpectPreview(p, num, 4, 0, 0);
			p.ShowDragPath(a, b2);
			ExpectPreview(p, num, 4, 4, 0);
			Check(FieldElevatedLogistics.Toggle(p), "toggle next sections ground " + num);
			p.ShowDragPath(a, b2);
			ExpectPreview(p, num, 4, 4, 0);
			p.ShowDragPath(a, b3);
			ExpectPreview(p, num, 4, 4, 2);
			Check(p.dragGhosts.Exists((GameObject g) => (bool)g && g.activeSelf && (bool)g.GetComponent<FieldElevatedSupport>() && g.transform.Find("Elevated supports").gameObject.activeSelf), "raised ghost supports " + num);
			int count = Buildable.All.Count;
			p.lmbArmed = false;
			p.layingDrag = false;
			p.LayLine(num, a, b3);
			List<Buildable> list = new List<Buildable>();
			foreach (Buildable item in Buildable.All)
			{
				if ((bool)item && item.Type == num && Mathf.Abs(item.transform.position.x - num2) < 0.15f && item.transform.position.z >= z + 2.9f && item.transform.position.z <= z + 30.1f)
				{
					list.Add(item);
				}
			}
			list.Sort((Buildable u, Buildable v) => u.transform.position.z.CompareTo(v.transform.position.z));
			Check(Buildable.All.Count > count && list.Count == 10, "one drag committed ten mixed sections " + num);
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				Buildable buildable = list[num4];
				buildable.LoadState(1, 100f, buildable.BuildCost);
				bool flag = num4 >= 4 && num4 < 8;
				Check(FieldElevatedSupport.IsElevated(buildable.transform, num) == flag, "commit height section " + num4 + " raised=" + flag);
				placed.Add((num, buildable.transform.position, flag));
				if (flag)
				{
					total++;
				}
			}
			Check(Mathf.Abs(p.PlaceY(num, a.x, a.z) - num3) < 0.01f, "next separate drag resets ground mode " + num);
			p.HideDragPath();
		}
		yield return new WaitForSecondsRealtime(1.4f);
		List<IOilSource> list2 = new List<IOilSource>();
		List<IMetalSource> list3 = new List<IMetalSource>();
		OilPipe.CollectSources(Ground(x, z + 35f), list2);
		Conveyor.CollectSources(Ground(x + 15f, z + 35f), list3);
		Debug.Log("ELEVATED sources oil=" + list2.Count + " contains=" + list2.Contains(oil) + " metal=" + list3.Count + " contains=" + list3.Contains(metal));
		Check(list2.Contains(oil) && list3.Contains(metal), "ordinary and elevated chains reach the correct resource sources");
		Check(oil.DrawOil(1f) > 0f && metal.DrawMetal(1f) > 0f, "actual resource pools supply both networks");
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		foreach (Buildable item2 in Buildable.All)
		{
			if ((bool)item2 && (bool)item2.GetComponent<FieldElevatedSupport>())
			{
				FieldElevatedSupport component = item2.GetComponent<FieldElevatedSupport>();
				Transform transform = item2.transform.Find("Elevated supports");
				Transform transform2 = (transform ? transform.Find("Elevated line visual") : null);
				Check((bool)transform2 && transform2.gameObject.activeSelf && transform2.GetComponentsInChildren<Renderer>().Length >= 5, "continuous elevated visual " + item2.Type);
				num6++;
				num7 += component.VisualJointCount;
				Collider[] componentsInChildren = transform.GetComponentsInChildren<Collider>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					Check(!componentsInChildren[i].enabled, "decorative part has no enabled collider");
				}
				if (component.HasFrame)
				{
					num5++;
					Transform transform3 = transform.Find("Support frame");
					Bounds bounds = transform3.Find("Top crossbeam").GetComponent<Renderer>().bounds;
					Bounds bounds2 = transform3.Find((item2.Type == 27) ? "Pipe saddle" : "Deck saddle").GetComponent<Renderer>().bounds;
					Check(bounds.max.y >= bounds2.min.y - 0.025f, "support beam touches saddle");
				}
			}
		}
		Check(num6 == total && num5 >= 4 && num5 < num6, "sparse complete trestles: " + num5 + " for " + num6 + " sections; joints=" + num7);
		CullingSettings.Enabled = false;
		yield return new WaitForSecondsRealtime(1f);
		FieldCameraCheck.Photo("elevated-lines", Ground(x + 7f, z + 20f) + new Vector3(0f, 7f, -14f), Ground(x + 7f, z + 21f) + Vector3.up * 2f);
		CullingSettings.Enabled = true;
		root.Save();
		SaveSystem.WriteSlot(0, null);
		root.ExitToMenu();
		yield return null;
		yield return null;
		root.LoadSlot(0);
		timeout = Time.realtimeSinceStartup + 25f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying) && Time.realtimeSinceStartup < timeout)
		{
			yield return null;
		}
		int num8 = 0;
		foreach (Buildable item3 in Buildable.All)
		{
			if ((bool)item3 && (bool)item3.GetComponent<FieldElevatedSupport>())
			{
				num8++;
			}
		}
		Check(num8 == total, "both elevated chains restored from save: " + num8);
		foreach (var item4 in placed)
		{
			bool ok = false;
			foreach (Buildable item5 in Buildable.All)
			{
				if ((bool)item5 && item5.Type == item4.type && (item5.transform.position - item4.pos).sqrMagnitude < 0.0025f)
				{
					ok = true;
					Check(FieldElevatedSupport.IsElevated(item5.transform, item5.Type) == item4.raised, "saved mixed height preserved");
					break;
				}
			}
			Check(ok, "saved section position restored");
		}
		p = PlayerController.All[0];
		p.Metal = 10000;
		int[] array2 = new int[2] { 27, 30 };
		for (int num9 = 0; num9 < array2.Length; num9++)
		{
			int type = array2[num9];
			float xx = ((type == 27) ? x : (x + 15f));
			Vector3 a2 = Ground(xx + 3f, z + 18f);
			Vector3 b4 = Ground(xx + 6f, z + 18f);
			p.SelectedBuild = type;
			p.lmbArmed = true;
			p.layingDrag = true;
			Check(FieldElevatedLogistics.Toggle(p), "new raised branch mode " + type);
			p.ShowDragPath(a2, b4);
			ExpectPreview(p, type, 0, 2, 0);
			GameObject gameObject = p.dragGhosts.Find((GameObject g) => (bool)g && g.activeSelf);
			Check((bool)gameObject && (bool)gameObject.GetComponent<FieldElevatedSupport>() && gameObject.GetComponent<FieldElevatedSupport>().VisualJointCount > 0, "preview joins existing raised trunk " + type);
			p.lmbArmed = false;
			p.layingDrag = false;
			p.LayLine(type, a2, b4);
			p.HideDragPath();
			Buildable branch = null;
			int num10 = 0;
			foreach (Buildable item6 in Buildable.All)
			{
				if ((bool)item6 && item6.Type == type && Mathf.Abs(item6.transform.position.z - (z + 18f)) < 0.2f && item6.transform.position.x > xx + 2.8f && item6.transform.position.x < xx + 6.2f)
				{
					item6.LoadState(1, 100f, item6.BuildCost);
					num10++;
					if (Mathf.Abs(item6.transform.position.x - (xx + 3f)) < 0.2f)
					{
						branch = item6;
					}
				}
			}
			Check(num10 == 2 && (bool)branch && FieldElevatedSupport.IsElevated(branch.transform, type), "separate raised branch committed " + type);
			yield return new WaitForSecondsRealtime(1.5f);
			Check(branch.GetComponent<FieldElevatedSupport>().VisualJointCount > 0, "actual raised T joint " + type);
			if (type == 27)
			{
				List<IOilSource> list4 = new List<IOilSource>();
				OilPipe.CollectSources(Ground(xx + 7f, z + 18f), list4);
				Check(list4.Exists((IOilSource q) => q is OilDerrick), "oil path across separate raised T joint");
			}
			else
			{
				List<IMetalSource> list5 = new List<IMetalSource>();
				Conveyor.CollectSources(Ground(xx + 7f, z + 18f), list5);
				Check(list5.Exists((IMetalSource q) => q is MetalDrill), "metal path across separate raised T joint");
			}
		}
		CullingSettings.Enabled = false;
		yield return new WaitForSecondsRealtime(1f);
		FieldCameraCheck.Photo("elevated-tee-joins", Ground(x + 7f, z + 19f) + new Vector3(0f, 8f, -13f), Ground(x + 7f, z + 18f) + Vector3.up * 2.6f);
		root.Save();
		SaveSystem.WriteSlot(0, null);
		root.ExitToMenu();
		yield return null;
		yield return null;
		root.LoadSlot(0);
		timeout = Time.realtimeSinceStartup + 25f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying) && Time.realtimeSinceStartup < timeout)
		{
			yield return null;
		}
		yield return new WaitForSecondsRealtime(1.5f);
		List<IOilSource> list6 = new List<IOilSource>();
		OilPipe.CollectSources(Ground(x + 7f, z + 18f), list6);
		List<IMetalSource> list7 = new List<IMetalSource>();
		Conveyor.CollectSources(Ground(x + 22f, z + 18f), list7);
		Check(list6.Exists((IOilSource q) => q is OilDerrick) && list7.Exists((IMetalSource q) => q is MetalDrill), "T branches connected after save/load");
	}
}
