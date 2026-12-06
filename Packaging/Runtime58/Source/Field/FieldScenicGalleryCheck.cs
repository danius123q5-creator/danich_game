using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public static class FieldScenicGalleryCheck
{
	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static Vector3 Ground(float x, float z, float lift = 0f)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z) + lift, z);
	}

	private static IEnumerator Shot(string name, Vector3 eye, Vector3 look)
	{
		Camera cam = Camera.main;
		Quaternion rotation = Quaternion.LookRotation(look - eye);
		float until = Time.realtimeSinceStartup + 0.85f;
		while (Time.realtimeSinceStartup < until)
		{
			cam.transform.SetPositionAndRotation(eye, rotation);
			yield return null;
		}
		cam.transform.SetPositionAndRotation(eye, rotation);
		FieldMapCulling.VegetationStats(out var trees, out var visibleTrees, out var grasses, out var visibleGrasses);
		Debug.Log("SCENIC shot " + name + " trees=" + visibleTrees + "/" + trees + " grass=" + visibleGrasses + "/" + grasses);
		FieldCameraCheck.Photo(name, eye, look);
		yield return null;
	}

	private static void ForestComposition(int map, out Vector3 eye, out Vector3 look)
	{
		FieldForestVisualInfo[] componentsInChildren = GameBootstrap.World.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true);
		float num = float.MinValue;
		eye = Ground(25f, 5f, 2.8f);
		look = Ground(40f, 30f, 3f);
		for (int i = -84; i <= 84; i += 12)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					Vector3 vector = Ground(40f + (float)j * 13.5f, i, (map == 1 || map == 7) ? 5f : 2.8f);
					Vector3 vector2 = new Vector3(40f + (float)j * 2f, GameBootstrap.Cur.water + 1.7f, (float)i + (float)k * 36f);
					Vector3 normalized = (vector2 - vector).normalized;
					float num2 = 0f;
					FieldForestVisualInfo[] array = componentsInChildren;
					foreach (FieldForestVisualInfo fieldForestVisualInfo in array)
					{
						if ((bool)fieldForestVisualInfo)
						{
							Vector3 vector3 = fieldForestVisualInfo.transform.position - vector;
							float magnitude = vector3.magnitude;
							if (magnitude < 3.3f)
							{
								num2 -= 35f;
							}
							else if (!(magnitude > 87f) && Vector3.Dot(vector3.normalized, normalized) > 0.68f)
							{
								num2 += Mathf.Lerp(0.5f, 2.4f, 1f - magnitude / 87f);
							}
						}
					}
					if (num2 > num)
					{
						num = num2;
						eye = vector;
						look = vector2;
					}
				}
			}
		}
		Debug.Log("SCENIC gallery map=" + map + " selected trees score=" + num + " eye=" + eye.ToString() + " look=" + look);
	}

	public static IEnumerator Run(GameRoot root)
	{
		int[] array = new int[6] { 0, 1, 3, 4, 6, 7 };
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
			if (!GameBootstrap.World || !Camera.main)
			{
				throw new InvalidOperationException("gallery world " + map);
			}
			CullingSettings.Enabled = true;
			EngineerGraphics.Preset(ultra: false);
			EngineerGraphics.Apply();
			yield return new WaitForSecondsRealtime(1f);
			DayNight day = UnityEngine.Object.FindFirstObjectByType<DayNight>();
			MethodInfo phase = typeof(DayNight).GetMethod("set_Night01", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo apply = typeof(DayNight).GetMethod("Apply", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			bool prior = day.enabled;
			day.enabled = false;
			try
			{
				phase.Invoke(null, new object[1] { 0f });
				apply.Invoke(day, new object[1] { 0f });
				switch (map)
				{
				case 0:
				case 1:
				case 4:
				case 7:
				{
					float num = map switch
					{
						4 => 13f, 
						1 => -24f, 
						0 => 25f, 
						_ => 42f, 
					};
					float x = 26f;
					Vector3 eye = Ground(x, num, (map == 1 || map == 7) ? 8f : 2.3f);
					Vector3 look = new Vector3(43f, GameBootstrap.Cur.water + 0.8f, num + 25f);
					if (map == 0 || map == 1 || map == 7)
					{
						ForestComposition(map, out eye, out look);
					}
					IEnumerator shot = Shot("gallery-map" + map + "-river", eye, look);
					while (shot.MoveNext())
					{
						yield return shot.Current;
					}
					Vector3 eye2 = eye + Vector3.up * 16f - (look - eye).normalized * 9f;
					shot = Shot("gallery-map" + map + "-landscape", eye2, look + Vector3.up * 3f);
					while (shot.MoveNext())
					{
						yield return shot.Current;
					}
					if (map == 0)
					{
						Vector3 vector = -GameBootstrap.SunLight.transform.forward;
						Vector3 normalized = new Vector3(vector.x, 0f, vector.z).normalized;
						shot = Shot("gallery-map0-sun", eye, eye + normalized * 30f + Vector3.up * 8f);
						while (shot.MoveNext())
						{
							yield return shot.Current;
						}
					}
					if (map == 0)
					{
						phase.Invoke(null, new object[1] { 0.7f });
						apply.Invoke(day, new object[1] { 0.7f });
						shot = Shot("gallery-map0-evening", eye, look);
						while (shot.MoveNext())
						{
							yield return shot.Current;
						}
					}
					break;
				}
				case 6:
				{
					Vector3 eye3 = Ground(10f, -9f, 2.5f);
					Vector3 look2 = new Vector3(27f, GameBootstrap.Cur.water + 1.4f, 15f);
					IEnumerator shot = Shot("gallery-islands-shore", eye3, look2);
					while (shot.MoveNext())
					{
						yield return shot.Current;
					}
					shot = Shot("gallery-islands-panorama", Ground(5f, -12f, 14f), Ground(45f, 25f, 1f));
					while (shot.MoveNext())
					{
						yield return shot.Current;
					}
					break;
				}
				default:
				{
					Vector3 position = PlayerController.All[0].transform.position;
					IEnumerator shot = Shot("gallery-desert", Ground(position.x - 16f, position.z - 24f, 12f), Ground(position.x + 20f, position.z + 30f, 1f));
					while (shot.MoveNext())
					{
						yield return shot.Current;
					}
					break;
				}
				}
			}
			finally
			{
				day.enabled = prior;
			}
			root.ExitToMenu();
			yield return null;
			yield return null;
		}
		Debug.Log("SCENIC GALLERY PASS");
	}
}
