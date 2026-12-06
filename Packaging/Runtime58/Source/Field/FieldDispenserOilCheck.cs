using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldDispenserOilCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool ok, string label)
	{
		if (!ok)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("DISPENSER OIL QA " + label);
	}

	private static Vector3 Ground(float x, float z)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z), z);
	}

	private static Buildable Create(int type, Vector3 pos, PlayerController p)
	{
		GameObject gameObject = Buildable.Create(type, pos, Quaternion.identity, p);
		Buildable buildable = (gameObject ? gameObject.GetComponent<Buildable>() : null);
		Check(buildable, "civil object created " + type);
		buildable.LoadState(1, 100f, buildable.BuildCost);
		return buildable;
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated profile");
		GameBootstrap.MapVariant = 2;
		GameRoot.Sandbox = false;
		GameRoot.Hardcore = false;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 30f;
		while ((!GameBootstrap.World || PlayerController.All.Count == 0 || root.LoadingWorld) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		PlayerController p = (PlayerController.Me ? PlayerController.Me : PlayerController.All[0]);
		Check((bool)p && GameRoot.IsPlaying, "ordinary world loaded");
		Vector3 origin = Ground(p.transform.position.x + 45f, p.transform.position.z + 32f);
		Dispenser d = Create(1, origin, p) as Dispenser;
		OilDerrick source = Create(29, Ground(origin.x + 18f, origin.z), p) as OilDerrick;
		Check((bool)d && (bool)source, "civil dispenser and oil source");
		FieldInfo pool = typeof(OilDerrick).GetField("pool", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		pool.SetValue(source, 120f);
		List<IOilSource> sourceList = new List<IOilSource>();
		OilPipe.CollectSources(d.transform.position, sourceList);
		Check(sourceList.Count == 0, "source disconnected initially");
		p.transform.position = d.transform.position + Vector3.right * 1.3f;
		p.Oil = 0;
		int metal = p.Metal;
		float num = (float)pool.GetValue(source);
		FieldDispenserOil.Give(d, p);
		Check(p.Oil == 0 && p.Metal == metal && Mathf.Abs((float)pool.GetValue(source) - num) < 0.001f, "no free oil without connection; metal untouched");
		for (int i = 1; i <= 5; i++)
		{
			Create(27, Ground(origin.x + (float)(i * 3), origin.z), p);
		}
		yield return new WaitForSecondsRealtime(0.65f);
		OilPipe.CollectSources(d.transform.position, sourceList);
		Check(sourceList.Contains(source), "actual pipe network reaches source");
		p.transform.position = d.transform.position + Vector3.right * 1.3f;
		p.Oil = 0;
		metal = p.Metal;
		num = (float)pool.GetValue(source);
		FieldDispenserOil.Give(d, p);
		Debug.Log("DISPENSER OIL QA diagnostic oil=" + p.Oil + " metal=" + p.Metal + "/" + metal + " source=" + num + "/" + (float)pool.GetValue(source) + " distance=" + Vector3.Distance(p.transform.position, d.transform.position) + " building=" + d.Building + " dead=" + p.IsDead + " puppet=" + d.IsPuppet);
		Check(p.Oil > 0 && p.Metal == metal && Mathf.Abs(num - (float)pool.GetValue(source) - (float)p.Oil) < 0.02f, "connected player receives conserved oil without changing metal");
		p.Oil = PlayerController.OilMax - 2;
		num = (float)pool.GetValue(source);
		metal = p.Metal;
		FieldDispenserOil.Give(d, p);
		Check(p.Oil == PlayerController.OilMax && p.Metal == metal && Mathf.Abs(num - (float)pool.GetValue(source) - 2f) < 0.03f, "oil cap respected and exact two units withdrawn");
		p.transform.position = d.transform.position + Vector3.back * 10f;
		p.Oil = 0;
		num = (float)pool.GetValue(source);
		metal = p.Metal;
		FieldDispenserOil.Give(d, p);
		Check(p.Oil == 0 && p.Metal == metal && Mathf.Abs(num - (float)pool.GetValue(source)) < 0.001f, "outside radius no withdrawal");
		p.Oil = 95;
		p.Metal = 123;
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
		p = (PlayerController.Me ? PlayerController.Me : PlayerController.All[0]);
		Check((bool)p && p.Oil == 95 && p.Metal == 123, "oil and metal inventory persisted");
		Dispenser dispenser = null;
		foreach (Dispenser item in Dispenser.All)
		{
			if ((bool)item && (item.transform.position - origin).sqrMagnitude < 1f)
			{
				dispenser = item;
				break;
			}
		}
		Check(dispenser, "ordinary dispenser persisted");
		OilPipe.CollectSources(dispenser.transform.position, sourceList);
		Check(sourceList.Exists((IOilSource x) => x is OilDerrick), "connected oil network persisted in existing save format");
	}
}
