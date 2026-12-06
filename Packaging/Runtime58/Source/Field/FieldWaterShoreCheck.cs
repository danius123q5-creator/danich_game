using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public static class FieldWaterShoreCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static void Check(bool pass, string label)
	{
		if (!pass)
		{
			throw new InvalidOperationException(label);
		}
		Debug.Log("SHORE QA " + label);
	}

	private static float Height(Collider terrain, Vector3 p)
	{
		if (!terrain.Raycast(new Ray(new Vector3(p.x, 180f, p.z), Vector3.down), out var hitInfo, 360f))
		{
			return float.NaN;
		}
		return hitInfo.point.y;
	}

	public static IEnumerator Run(GameRoot root)
	{
		int[] array = new int[5] { 0, 1, 4, 6, 7 };
		for (int i = 0; i < array.Length; i++)
		{
			int map = (GameBootstrap.MapVariant = array[i]);
			GameRoot.Sandbox = true;
			typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
			float until = Time.realtimeSinceStartup + 30f;
			while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0 || root.LoadingWorld) && Time.realtimeSinceStartup < until)
			{
				yield return null;
			}
			Transform transform = GameBootstrap.World.Find("Water");
			Check((bool)transform && (bool)transform.GetComponent<FieldWaterShore>(), "map " + map + " water terrain-conforming mesh");
			Mesh sharedMesh = transform.GetComponent<MeshFilter>().sharedMesh;
			Color32[] colors = sharedMesh.colors32;
			Vector3[] vertices = sharedMesh.vertices;
			Collider terrain = GameBootstrap.World.Find("Terrain").GetComponent<Collider>();
			float level = GameBootstrap.Cur.water;
			int num = 0;
			int num2 = 0;
			float num3 = float.MaxValue;
			Vector3 shore = Vector3.zero;
			Vector3 landward = Vector3.zero;
			for (int j = 0; j < vertices.Length; j++)
			{
				Vector3 vector = transform.TransformPoint(vertices[j]);
				if (Mathf.Abs(vector.y - level) > 0.012f)
				{
					throw new InvalidOperationException("non-horizontal water face");
				}
				if (colors[j].a > 140)
				{
					num2++;
				}
				if (colors[j].a > 8)
				{
					continue;
				}
				num++;
				if ((map != 6 && Mathf.Abs(vector.x - 40f) > 9f) || Mathf.Abs(Height(terrain, vector) - level) > 0.1f || vector.sqrMagnitude > num3)
				{
					continue;
				}
				Vector3[] array2 = new Vector3[4]
				{
					Vector3.right,
					Vector3.left,
					Vector3.forward,
					Vector3.back
				};
				foreach (Vector3 vector2 in array2)
				{
					if (Height(terrain, vector + vector2 * 2.5f) > level + 0.18f && Height(terrain, vector - vector2 * 2.5f) < level - 0.15f)
					{
						shore = vector;
						landward = vector2;
						num3 = vector.sqrMagnitude;
						break;
					}
				}
			}
			Check(colors.Length == vertices.Length && num > 0 && num2 > 0, "map " + map + " depth opacity range faded=" + num + " deep=" + num2);
			Check(landward.sqrMagnitude > 0.5f, "map " + map + " real shoreline intersection " + shore);
			Transform transform2 = transform.Find("Field river bed");
			Check((bool)transform2 && transform2.GetComponentsInChildren<Collider>(includeInactive: true).Length == 0, "map " + map + " visual-only sand/pebble river bed");
			Mesh sharedMesh2 = transform2.GetComponent<MeshFilter>().sharedMesh;
			Vector3[] vertices2 = sharedMesh2.vertices;
			Material sharedMaterial = transform2.GetComponent<Renderer>().sharedMaterial;
			Check(sharedMesh2.vertexCount == sharedMesh.vertexCount && sharedMaterial.mainTexture.name.Contains("Riverbed sand"), "map " + map + " bed follows identical shoreline topology and textured material");
			int num4 = 0;
			float num5 = 0f;
			for (int l = 0; l < vertices2.Length; l += Mathf.Max(1, vertices2.Length / 32))
			{
				Vector3 p = transform2.TransformPoint(vertices2[l]);
				if (!float.IsNaN(Height(terrain, p)))
				{
					Check(Mathf.Abs(p.y - Height(terrain, p) - 0.016f) < 0.045f, "map " + map + " bed conforms to actual terrain sample " + l);
					num5 = Mathf.Max(num5, level - p.y);
					num4++;
				}
			}
			Check(num4 > 0 && num5 > 0.15f, "map " + map + " actual depth is preserved " + num5);
			Renderer component = transform.GetComponent<Renderer>();
			FieldWaterReflection component2 = transform.GetComponent<FieldWaterReflection>();
			Check(component.sharedMaterial.shader.name == "Sprites/Default" && component.sharedMaterial.color.a < 0.8f && (bool)component2, "map " + map + " transparent base and real reflection");
			EngineerGraphics.Preset(ultra: false);
			EngineerGraphics.Reflections = true;
			EngineerGraphics.Apply();
			yield return new WaitForSecondsRealtime(0.8f);
			DayNight dayNight = UnityEngine.Object.FindFirstObjectByType<DayNight>();
			MethodInfo method = typeof(DayNight).GetMethod("Apply", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo method2 = typeof(DayNight).GetMethod("set_Night01", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			bool enabled = dayNight.enabled;
			dayNight.enabled = false;
			try
			{
				Vector3 vector3 = shore + landward * 1.6f;
				vector3.y = Height(terrain, vector3) + 1.8f;
				Vector3 eye = vector3 + landward * 10f + Vector3.up * 7f;
				int num6 = 0;
				float[] array3 = new float[3];
				float[] array4 = new float[3] { 0f, 1f, 0f };
				foreach (float num7 in array4)
				{
					method2.Invoke(null, new object[1] { num7 });
					method.Invoke(dayNight, new object[1] { num7 });
					array3[num6] = GameBootstrap.SunLight.intensity;
					string text = "shore-map" + map + "-" + num6 switch
					{
						1 => "night", 
						0 => "day", 
						_ => "dawn", 
					};
					Vector3 vector4 = ((map == 6) ? (shore - landward * 8f) : new Vector3(40f, level, shore.z));
					FieldCameraCheck.Photo(text + "-near", vector3, vector4);
					FieldCameraCheck.Photo(text + "-far", eye, vector4 + Vector3.forward * 9f);
					if (num6 < 2)
					{
						Vector3 vector5 = ((map == 6) ? (shore - landward * 3f) : new Vector3(40f, level, shore.z));
						if (Height(terrain, vector5) < level - 0.22f)
						{
							vector5.y = level - 0.1f;
							Vector3 vector6 = vector5 + Vector3.forward * 2.7f;
							vector6.y = Height(terrain, vector6) + 0.08f;
							if (!float.IsNaN(vector6.y))
							{
								FieldCameraCheck.Photo(text + "-bottom", vector5, vector6);
							}
						}
					}
					num6++;
				}
				Check(array3[0] > array3[1] && Mathf.Abs(array3[0] - array3[2]) < 0.02f, "map " + map + " sun day=" + array3[0] + " night=" + array3[1] + " dawn=" + array3[2]);
			}
			finally
			{
				dayNight.enabled = enabled;
			}
			root.ExitToMenu();
			yield return null;
			yield return null;
		}
	}
}
