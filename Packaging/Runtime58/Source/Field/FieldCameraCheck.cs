using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class FieldCameraCheck
{
	public static void Photo(string name, Vector3 eye, Vector3 interest)
	{
		Camera main = Camera.main;
		Transform transform = main.transform;
		Vector3 position = transform.position;
		Quaternion rotation = transform.rotation;
		RenderTexture temporary = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32);
		RenderTexture active = RenderTexture.active;
		RenderTexture targetTexture = main.targetTexture;
		Texture2D texture2D = new Texture2D(1600, 900, TextureFormat.RGB24, mipChain: false);
		float aspect = main.aspect;
		List<Renderer> list = new List<Renderer>();
		try
		{
			Renderer[] componentsInChildren = main.GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (renderer.enabled)
				{
					list.Add(renderer);
					renderer.enabled = false;
				}
			}
			transform.SetPositionAndRotation(eye, Quaternion.LookRotation(interest - eye));
			main.aspect = 1.7777778f;
			if ((bool)GameBootstrap.World)
			{
				FieldWaterReflection[] componentsInChildren2 = GameBootstrap.World.GetComponentsInChildren<FieldWaterReflection>();
				for (int i = 0; i < componentsInChildren2.Length; i++)
				{
					componentsInChildren2[i].Refresh(main, force: true);
				}
			}
			Component component = GameRoot.Instance.GetComponent("FieldCinematography");
			if ((bool)component)
			{
				component.SendMessage("Align", main);
			}
			BuiltinUltraCamera component2 = main.GetComponent<BuiltinUltraCamera>();
			if ((bool)component2 && component2.IsRendering)
			{
				main.Render();
				component2.Present(main.targetTexture, temporary);
			}
			else
			{
				main.targetTexture = temporary;
				main.Render();
			}
			RenderTexture.active = temporary;
			texture2D.ReadPixels(new Rect(0f, 0f, 1600f, 900f), 0, 0, recalculateMipMaps: false);
			File.WriteAllBytes(Path.Combine(PlayerPrefs.IsolatedDirectory(), name + ".jpg"), texture2D.EncodeToJPG(93));
			Debug.Log("FIELD PHOTO " + name + " world=" + (bool)GameBootstrap.World + " biome=" + ((-1)) + " camera=" + main.clearFlags.ToString() + " night=" + (DayNight.Night01));
		}
		finally
		{
			transform.SetPositionAndRotation(position, rotation);
			main.aspect = aspect;
			main.targetTexture = targetTexture;
			foreach (Renderer item in list)
			{
				if ((bool)item)
				{
					item.enabled = true;
				}
			}
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			Object.Destroy(texture2D);
		}
	}
}
