using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class FieldWaterShore : MonoBehaviour
{
	private sealed class PebbleBatch
	{
		public readonly List<Vector3> points = new List<Vector3>();

		public readonly List<Vector2> uv = new List<Vector2>();

		public readonly List<int> faces = new List<int>();

		public void Stone(Transform parent, Vector3 p, float radius, float height, float ratio, float spin)
		{
			int count = points.Count;
			points.Add(parent.InverseTransformPoint(p + Vector3.up * height));
			points.Add(parent.InverseTransformPoint(p + Vector3.up * 0.002f));
			uv.Add(new Vector2(p.x * 0.9f, p.z * 0.9f));
			uv.Add(new Vector2(p.x * 0.9f + 0.1f, p.z * 0.9f));
			for (int i = 0; i < 7; i++)
			{
				float num = spin + (float)i * 6.283185f / 7f;
				float num2 = 1f + 0.1f * Mathf.Sin(num * 3f + spin);
				Vector3 position = p + new Vector3(Mathf.Cos(num) * radius * num2, height * 0.3f, Mathf.Sin(num) * radius * ratio * num2);
				points.Add(parent.InverseTransformPoint(position));
				uv.Add(new Vector2(position.x * 0.9f, position.z * 0.9f));
			}
			for (int j = 0; j < 7; j++)
			{
				int item = count + 2 + j;
				int item2 = count + 2 + (j + 1) % 7;
				faces.Add(count);
				faces.Add(item2);
				faces.Add(item);
				faces.Add(count + 1);
				faces.Add(item);
				faces.Add(item2);
			}
		}
	}

	private Mesh surface;

	private Mesh bed;

	private Material bedMaterial;

	private Material pebbleMaterial;

	private Renderer bedRenderer;

	private static Texture2D riverBed;

	private bool thermalState;

	private bool thermalKnown;

	private readonly List<Mesh> pebbleMeshes = new List<Mesh>();

	private readonly List<Renderer> pebbleRenderers = new List<Renderer>();

	public static void Attach(GameObject water, Bounds original)
	{
		Transform transform = (GameBootstrap.World ? GameBootstrap.World.Find("Terrain") : null);
		MeshFilter meshFilter = (transform ? transform.GetComponent<MeshFilter>() : null);
		MeshFilter component = water.GetComponent<MeshFilter>();
		if (!meshFilter || !meshFilter.sharedMesh || !component)
		{
			return;
		}
		Mesh bottom;
		Mesh mesh = Build(meshFilter, water.transform, original, out bottom);
		if ((bool)mesh)
		{
			FieldWaterShore fieldWaterShore = water.AddComponent<FieldWaterShore>();
			fieldWaterShore.surface = mesh;
			component.sharedMesh = mesh;
			if ((bool)bottom)
			{
				fieldWaterShore.AddBed(water.transform, bottom);
			}
		}
	}

	private static int Clip(Vector3[] input, int count, Vector3[] result, int axis, float limit, bool lower)
	{
		if (count == 0)
		{
			return 0;
		}
		int result2 = 0;
		Vector3 a = input[count - 1];
		float num = (lower ? 1f : (-1f)) * (a[axis] - limit);
		for (int i = 0; i < count; i++)
		{
			Vector3 vector = input[i];
			float num2 = (lower ? 1f : (-1f)) * (vector[axis] - limit);
			bool num3 = num >= 0f;
			bool flag = num2 >= 0f;
			if (num3 != flag)
			{
				result[result2++] = Vector3.LerpUnclamped(a, vector, num / (num - num2));
			}
			if (flag)
			{
				result[result2++] = vector;
			}
			a = vector;
			num = num2;
		}
		return result2;
	}

	private static Texture2D BedTile()
	{
		if ((bool)riverBed)
		{
			return riverBed;
		}
		Texture2D texture2D = FieldPhotoMaterials.Load("FieldPhotoSand.jpg");
		Texture2D texture2D2 = FieldPhotoMaterials.Load("FieldGravel.jpg");
		Color32[] array = new Color32[65536];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num = (float)j / 256f;
				float num2 = (float)i / 256f;
				float num3 = num * 6.283185f;
				float num4 = num2 * 6.283185f;
				float num5 = Mathf.Clamp01(0.42f + 0.28f * Mathf.Sin(num3 * 2f + num4) + 0.19f * Mathf.Cos(num3 - num4 * 3f));
				Color pixelBilinear = texture2D.GetPixelBilinear(num, num2);
				Color pixelBilinear2 = texture2D2.GetPixelBilinear(num, num2);
				Color color = Color.Lerp(pixelBilinear, pixelBilinear2, 0.1f + num5 * 0.67f);
				array[i * 256 + j] = new Color(color.r * 0.91f, color.g * 0.89f, color.b * 0.82f, 1f);
			}
		}
		System.Random random = new System.Random(58319);
		for (int k = 0; k < 520; k++)
		{
			int num6 = random.Next(256);
			int num7 = random.Next(256);
			int num8 = 1 + random.Next(5);
			int num9 = 1 + random.Next(4);
			float num10 = 0.28f + 0.37f * (float)random.NextDouble();
			Color color2 = new Color(num10, num10 * (0.92f + 0.1f * (float)random.NextDouble()), num10 * 0.81f, 1f);
			for (int l = -num9; l <= num9; l++)
			{
				for (int m = -num8; m <= num8; m++)
				{
					float num11 = (float)(m * m) / (float)(num8 * num8) + (float)(l * l) / (float)(num9 * num9);
					if (!(num11 > 1f))
					{
						int num12 = (num7 + l + 256) % 256 * 256 + (num6 + m + 256) % 256;
						float num13 = Mathf.Lerp(0.64f, 1.26f, Mathf.Clamp01(0.5f - (float)l / (float)(num9 * 2 + 1)));
						array[num12] = Color.Lerp((Color)array[num12], color2 * num13, Mathf.Lerp(0.48f, 0.83f, 1f - num11));
					}
				}
			}
		}
		riverBed = new Texture2D(256, 256, TextureFormat.RGB24, mipChain: true)
		{
			name = "Riverbed sand and natural gravel",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		riverBed.SetPixels32(array);
		riverBed.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return riverBed;
	}

	private void AddBed(Transform parent, Mesh mesh)
	{
		bed = mesh;
		Shader shader = Shader.Find("Sprites/Default");
		if (!shader)
		{
			UnityEngine.Object.Destroy(mesh);
			bed = null;
			return;
		}
		GameObject obj = new GameObject("Field river bed");
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.layer = 2;
		obj.AddComponent<MeshFilter>().sharedMesh = bed;
		MeshRenderer meshRenderer = (MeshRenderer)(bedRenderer = obj.AddComponent<MeshRenderer>());
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		bedMaterial = new Material(shader)
		{
			name = "River bed sand and pebble finish",
			mainTexture = BedTile(),
			renderQueue = 2950,
			color = Color.white
		};
		meshRenderer.sharedMaterial = bedMaterial;
		AddPebbles(parent, mesh);
		UpdateBed();
	}

	private void AddPebbles(Transform parent, Mesh bottom)
	{
		Shader shader = GameBootstrap.StdShader();
		if (!shader || !shader.isSupported)
		{
			return;
		}
		pebbleMaterial = new Material(shader)
		{
			name = "Field572/River stone surface",
			color = new Color(0.43f, 0.46f, 0.41f),
			enableInstancing = true
		};
		pebbleMaterial.mainTexture = FieldPhotoMaterials.Neutral("FieldMountainRock.jpg");
		if (pebbleMaterial.HasProperty("_Glossiness"))
		{
			pebbleMaterial.SetFloat("_Glossiness", 0.16f);
		}
		if (pebbleMaterial.HasProperty("_BumpMap"))
		{
			pebbleMaterial.SetTexture("_BumpMap", FieldPhotoMaterials.Load("FieldMountainRockNormal.jpg", linear: true));
			pebbleMaterial.SetFloat("_BumpScale", 0.45f);
			pebbleMaterial.EnableKeyword("_NORMALMAP");
		}
		Vector3[] vertices = bottom.vertices;
		int[] triangles = bottom.triangles;
		for (int i = 0; i < vertices.Length; i++)
		{
			vertices[i] = parent.TransformPoint(vertices[i]);
		}
		System.Random random = new System.Random(8211 + GameBootstrap.MapVariant * 31);
		Dictionary<Vector2Int, PebbleBatch> dictionary = new Dictionary<Vector2Int, PebbleBatch>();
		float y = parent.position.y;
		bool flag = GetComponent<Renderer>().bounds.size.x < GetComponent<Renderer>().bounds.size.z * 0.25f;
		int num = 0;
		for (int j = 0; j < triangles.Length; j += 3)
		{
			Vector3 vector = vertices[triangles[j]];
			Vector3 vector2 = vertices[triangles[j + 1]];
			Vector3 vector3 = vertices[triangles[j + 2]];
			float num2 = Mathf.Abs((vector2.x - vector.x) * (vector3.z - vector.z) - (vector2.z - vector.z) * (vector3.x - vector.x)) * 0.5f;
			float num3 = (flag ? 0.46f : 0.058f);
			int num4 = Mathf.FloorToInt(num2 * num3 + (float)random.NextDouble());
			for (int k = 0; k < num4; k++)
			{
				float num5 = (float)random.NextDouble();
				float num6 = (float)random.NextDouble();
				if (num5 + num6 > 1f)
				{
					num5 = 1f - num5;
					num6 = 1f - num6;
				}
				Vector3 p = vector + (vector2 - vector) * num5 + (vector3 - vector) * num6;
				float num7 = y - p.y;
				if (!(num7 < 0.12f) && !(num7 > 2.6f) && num < 3200)
				{
					Vector2Int key = new Vector2Int(Mathf.FloorToInt(p.x / 48f), Mathf.FloorToInt(p.z / 48f));
					if (!dictionary.TryGetValue(key, out var value))
					{
						value = new PebbleBatch();
						dictionary.Add(key, value);
					}
					float num8 = 0.035f + 0.14f * Mathf.Pow((float)random.NextDouble(), 2.5f);
					float height = num8 * (0.37f + 0.3f * (float)random.NextDouble());
					value.Stone(parent, p, num8, height, 0.64f + 0.53f * (float)random.NextDouble(), (float)random.NextDouble() * 6.283f);
					num++;
				}
			}
		}
		foreach (KeyValuePair<Vector2Int, PebbleBatch> item in dictionary)
		{
			PebbleBatch value2 = item.Value;
			Mesh mesh = new Mesh
			{
				name = "River pebble group " + item.Key
			};
			if (value2.points.Count > 65535)
			{
				mesh.indexFormat = IndexFormat.UInt32;
			}
			mesh.SetVertices(value2.points);
			mesh.SetUVs(0, value2.uv);
			mesh.SetTriangles(value2.faces, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();
			GameObject obj = new GameObject("Field river pebbles");
			obj.layer = 2;
			obj.transform.SetParent(parent, worldPositionStays: false);
			obj.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = pebbleMaterial;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = true;
			pebbleMeshes.Add(mesh);
			pebbleRenderers.Add(meshRenderer);
		}
		Debug.Log("FIELD RIVER PEBBLES " + num + " chunks=" + dictionary.Count);
	}

	private void LateUpdate()
	{
		UpdateBed();
	}

	private void UpdateBed()
	{
		if (!bedMaterial || !bedRenderer)
		{
			return;
		}
		bool thermal = DayNight.Thermal;
		if (!thermalKnown || thermal != thermalState)
		{
			thermalKnown = true;
			thermalState = thermal;
			bedRenderer.enabled = !thermal;
			foreach (Renderer pebbleRenderer in pebbleRenderers)
			{
				if ((bool)pebbleRenderer)
				{
					pebbleRenderer.enabled = !thermal;
				}
			}
		}
		float t = Mathf.SmoothStep(0f, 1f, DayNight.Night01);
		bedMaterial.color = Color.Lerp(new Color(0.96f, 0.94f, 0.88f), new Color(0.16f, 0.22f, 0.3f), t);
		if ((bool)pebbleMaterial)
		{
			pebbleMaterial.color = Color.Lerp(new Color(0.43f, 0.46f, 0.41f), new Color(0.16f, 0.21f, 0.28f), t);
		}
	}

	private static Mesh Build(MeshFilter terrain, Transform water, Bounds original, out Mesh bottom)
	{
		bottom = null;
		Mesh sharedMesh = terrain.sharedMesh;
		Vector3[] vertices = sharedMesh.vertices;
		int[] triangles = sharedMesh.triangles;
		for (int i = 0; i < vertices.Length; i++)
		{
			vertices[i] = terrain.transform.TransformPoint(vertices[i]);
		}
		float y = original.center.y;
		bool flag = original.size.x < original.size.z * 0.25f;
		float num = (flag ? 4f : 0f);
		float num2 = original.min.x - num;
		float num3 = original.max.x + num;
		float z = original.min.z;
		float z2 = original.max.z;
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		List<Color32> list3 = new List<Color32>();
		List<Vector2> list4 = new List<Vector2>();
		List<Vector3> list5 = new List<Vector3>();
		List<Color32> list6 = new List<Color32>();
		List<Vector2> list7 = new List<Vector2>();
		Vector3[] array = new Vector3[12];
		Vector3[] array2 = new Vector3[12];
		int[] array3 = new int[12];
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		for (int j = 0; j < triangles.Length; j += 3)
		{
			array[0] = vertices[triangles[j]];
			array[1] = vertices[triangles[j + 1]];
			array[2] = vertices[triangles[j + 2]];
			if ((array[0].x < num2 && array[1].x < num2 && array[2].x < num2) || (array[0].x > num3 && array[1].x > num3 && array[2].x > num3) || (array[0].y > y && array[1].y > y && array[2].y > y))
			{
				continue;
			}
			int count = Clip(array, 3, array2, 1, y, lower: false);
			count = Clip(array2, count, array, 0, num2, lower: true);
			count = Clip(array, count, array2, 0, num3, lower: false);
			count = Clip(array2, count, array, 2, z, lower: true);
			count = Clip(array, count, array2, 2, z2, lower: false);
			if (count < 3)
			{
				continue;
			}
			for (int k = 0; k < count; k++)
			{
				Vector3 vector = array2[k];
				long key = ((long)Mathf.RoundToInt(vector.x * 1000f) << 32) | (uint)Mathf.RoundToInt(vector.z * 1000f);
				if (dictionary.TryGetValue(key, out var value))
				{
					array3[k] = value;
					continue;
				}
				array3[k] = list.Count;
				dictionary.Add(key, list.Count);
				float value2 = Mathf.Max(0f, y - vector.y);
				float num4 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.42f, value2));
				if (flag)
				{
					float num5 = Mathf.Max(0f, Mathf.Max(original.min.x - vector.x, vector.x - original.max.x));
					num4 *= 1f - Mathf.SmoothStep(0f, 1f, num5 / num);
				}
				float num6 = Mathf.Clamp01(num4 * Mathf.Lerp(0.46f, 1f, Mathf.InverseLerp(0.35f, 1.6f, value2)));
				list3.Add(new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(num6 * 255f)));
				list4.Add(new Vector2(vector.x / 8f, vector.z / 8f));
				list.Add(water.InverseTransformPoint(new Vector3(vector.x, y + 0.003f, vector.z)));
				list5.Add(water.InverseTransformPoint(new Vector3(vector.x, vector.y + 0.016f, vector.z)));
				list7.Add(new Vector2(vector.x / 2.1f, vector.z / 2.1f));
				float num7 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.28f, value2));
				float num8 = 1f;
				if (flag)
				{
					float num9 = Mathf.Max(0f, Mathf.Max(original.min.x - vector.x, vector.x - original.max.x));
					num8 = 1f - Mathf.SmoothStep(0f, 1f, num9 / num);
				}
				Color color = Color.Lerp(new Color(0.97f, 0.94f, 0.78f), new Color(0.47f, 0.56f, 0.56f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 2.2f, value2)));
				color.a = num7 * num8 * 0.94f;
				list6.Add(color);
			}
			for (int l = 1; l < count - 1; l++)
			{
				int num10 = array3[0];
				int num11 = array3[l];
				int num12 = array3[l + 1];
				if (num10 != num11 && num10 != num12 && num11 != num12)
				{
					list2.Add(num10);
					list2.Add(num11);
					list2.Add(num12);
				}
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		Mesh mesh = new Mesh
		{
			name = "Terrain-conforming shallow water"
		};
		if (list.Count > 65535)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.SetVertices(list);
		mesh.SetUVs(0, list4);
		mesh.SetColors(list3);
		mesh.SetTriangles(list2, 0);
		mesh.RecalculateBounds();
		mesh.RecalculateNormals();
		bottom = new Mesh
		{
			name = "Conforming sand and pebble river bed"
		};
		if (list5.Count > 65535)
		{
			bottom.indexFormat = IndexFormat.UInt32;
		}
		bottom.SetVertices(list5);
		bottom.SetUVs(0, list7);
		bottom.SetColors(list6);
		bottom.SetTriangles(list2, 0);
		bottom.RecalculateBounds();
		bottom.RecalculateNormals();
		Debug.Log("FIELD WATER SHORE vertices=" + list.Count + " level=" + y + " river=" + flag + " original=" + original);
		return mesh;
	}

	private void OnDestroy()
	{
		if ((bool)surface)
		{
			UnityEngine.Object.Destroy(surface);
		}
		if ((bool)bed)
		{
			UnityEngine.Object.Destroy(bed);
		}
		if ((bool)bedMaterial)
		{
			UnityEngine.Object.Destroy(bedMaterial);
		}
		if ((bool)pebbleMaterial)
		{
			UnityEngine.Object.Destroy(pebbleMaterial);
		}
		foreach (Mesh pebbleMesh in pebbleMeshes)
		{
			if ((bool)pebbleMesh)
			{
				UnityEngine.Object.Destroy(pebbleMesh);
			}
		}
	}
}
