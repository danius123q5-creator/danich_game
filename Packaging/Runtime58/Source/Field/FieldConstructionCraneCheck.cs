using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class FieldConstructionCraneCheck
{
	private static void Check(bool ok, string label)
	{
		if (!ok)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("CRANE VISUAL " + label);
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(!string.IsNullOrEmpty(PlayerPrefs.IsolatedDirectory()), "isolated profile");
		GameBootstrap.MapVariant = 2;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 30f;
		while ((!GameBootstrap.World || !GameRoot.IsPlaying || PlayerController.All.Count == 0 || root.LoadingWorld) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && GameRoot.IsPlaying && PlayerController.All.Count > 0, "civil test world");
		float settle = Time.realtimeSinceStartup + 8f;
		while (Buildable.All.Exists((Buildable b) => (bool)b && FieldConstructionCrane.Eligible(b.Type) && b.Building) && Time.realtimeSinceStartup < settle)
		{
			yield return null;
		}
		CullingSettings.Enabled = false;
		PlayerController playerController = PlayerController.All[0];
		Camera cam = Camera.main;
		Vector3 forward = cam.transform.forward;
		forward.y = 0f;
		if (forward.sqrMagnitude < 0.01f)
		{
			forward = Vector3.forward;
		}
		forward.Normalize();
		Vector3 vector = new Vector3(forward.z, 0f, 0f - forward.x);
		Vector3 center = playerController.transform.position + forward * 12f;
		List<Buildable> items = new List<Buildable>();
		List<float> times = new List<float>();
		List<int> costs = new List<int>();
		for (int num = 0; num < 5; num++)
		{
			int type = ((num == 0) ? 26 : 31);
			Vector3 groundPos = center + vector * ((float)(num - 2) * 5f);
			groundPos.y = GameBootstrap.Hill(groundPos.x, groundPos.z);
			GameObject gameObject = Buildable.Create(type, groundPos, Quaternion.identity, playerController);
			Buildable buildable = (gameObject ? gameObject.GetComponent<Buildable>() : null);
			Check((bool)buildable && buildable.Building && FieldConstructionCrane.Eligible(buildable.Type), "civil construction uses existing animation");
			items.Add(buildable);
			times.Add(buildable.BuildTime);
			costs.Add(buildable.BuildCost);
		}
		yield return null;
		yield return new WaitForSecondsRealtime(0.1f);
		List<FieldConstructionCrane> list = new List<FieldConstructionCrane>();
		foreach (Buildable item in items)
		{
			FieldConstructionCrane component = item.GetComponent<FieldConstructionCrane>();
			Debug.Log("CRANE VISUAL diagnostic type=" + item.Type + " Building=" + item.Building + " BuildTime=" + item.BuildTime + " effect=" + (bool)component + " visible=" + ((bool)component && component.HasVisual));
			if ((bool)component && component.HasVisual)
			{
				list.Add(component);
			}
		}
		Check(list.Count > 0 && list.Count <= 3 && FieldConstructionCrane.LiveVisualCount <= 3, "bounded decorative crane count; visible=" + list.Count + " live=" + FieldConstructionCrane.LiveVisualCount + " menu=" + GameRoot.InMenu + " playing=" + GameRoot.IsPlaying);
		FieldConstructionCrane sample = list[0];
		Quaternion initial = sample.JibRotation;
		float cable = sample.CableLength;
		foreach (FieldConstructionCrane item2 in list)
		{
			Check(item2.VisualRoot.GetComponentsInChildren<Collider>(includeInactive: true).Length == 0, "no extra physics colliders");
		}
		FieldCameraCheck.Photo("civil-construction-crane", center - forward * 14f + Vector3.up * 5f, center + Vector3.up * 3f);
		yield return new WaitForSecondsRealtime(0.24f);
		Check((bool)sample && sample.HasVisual && Quaternion.Angle(initial, sample.JibRotation) > 0.1f && Mathf.Abs(sample.CableLength - cable) > 0.01f, "jib and cord visibly animate");
		Camera observer = new GameObject("Civil crane culling QA").AddComponent<Camera>();
		observer.CopyFrom(cam);
		observer.cullingMask = 0;
		observer.depth = -200f;
		cam.tag = "Untagged";
		observer.tag = "MainCamera";
		bool culling = CullingSettings.Enabled;
		CullingSettings.Enabled = true;
		try
		{
			observer.transform.SetPositionAndRotation(center + forward * 130f, Quaternion.identity);
			yield return null;
			yield return null;
			Check((bool)sample && !sample.HasVisual, "distant decorative crane culled");
			observer.transform.SetPositionAndRotation(center - forward * 12f, Quaternion.LookRotation(forward));
			yield return null;
			yield return null;
			Check((bool)sample && sample.HasVisual, "near decorative crane restored");
		}
		finally
		{
			observer.tag = "Untagged";
			cam.tag = "MainCamera";
			UnityEngine.Object.Destroy(observer.gameObject);
			CullingSettings.Enabled = culling;
		}
		for (int num2 = 0; num2 < items.Count; num2++)
		{
			Check(items[num2].BuildTime == times[num2] && items[num2].BuildCost == costs[num2], "unchanged construction duration and cost");
		}
		float deadline = Time.realtimeSinceStartup + 20f;
		while (items.Exists((Buildable b) => (bool)b && b.Building) && Time.realtimeSinceStartup < deadline)
		{
			yield return null;
		}
		Check(!items.Exists((Buildable b) => (bool)b && b.Building), "original construction naturally completed");
		yield return null;
		yield return null;
		foreach (Buildable item3 in items)
		{
			Check(!item3.GetComponent<FieldConstructionCrane>() && !item3.transform.Find("Field construction crane VFX"), "crane removed after completion");
		}
		Check(FieldConstructionCrane.LiveVisualCount == 0, "decorative budget released");
		Debug.Log("CRANE VISUAL PASS");
	}
}
