using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class LodSpriteClusters
{
	private sealed class Cluster
	{
		public GameObject go;

		public Mesh mesh;
	}

	private static readonly Dictionary<long, Cluster> mid = new Dictionary<long, Cluster>();

	private static readonly Dictionary<long, Cluster> far = new Dictionary<long, Cluster>();

	private static Material haze;

	private static long Key(Vector3 p, float cell)
	{
		int num = Mathf.FloorToInt(p.x / cell);
		int num2 = Mathf.FloorToInt(p.z / cell);
		return ((long)num << 32) ^ (uint)num2;
	}

	private static Cluster Get(Dictionary<long, Cluster> map, long key, string name)
	{
		if (map.TryGetValue(key, out var value))
		{
			return value;
		}
		value = new Cluster();
		value.go = new GameObject(name);
		if (GameBootstrap.World != null)
		{
			value.go.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
		}
		value.mesh = new Mesh
		{
			name = name + "Mesh"
		};
		value.mesh.MarkDynamic();
		value.go.AddComponent<MeshFilter>().sharedMesh = value.mesh;
		MeshRenderer meshRenderer = value.go.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		map[key] = value;
		return value;
	}

	private static void RemoveMissing(Dictionary<long, Cluster> map, HashSet<long> used)
	{
		List<long> list = new List<long>();
		foreach (KeyValuePair<long, Cluster> item in map)
		{
			if (!used.Contains(item.Key))
			{
				list.Add(item.Key);
			}
		}
		foreach (long item2 in list)
		{
			Cluster cluster = map[item2];
			if (cluster.go != null)
			{
				Object.Destroy(cluster.go);
			}
			if (cluster.mesh != null)
			{
				Object.Destroy(cluster.mesh);
			}
			map.Remove(item2);
		}
	}

	private static void Quad(List<Vector3> v, List<Vector2> uv, List<int> tri, Vector3 center, float size, Vector3 right)
	{
		int count = v.Count;
		Vector3 vector = right * (size * 0.5f);
		Vector3 vector2 = Vector3.up * (size * 0.5f);
		v.Add(center - vector - vector2);
		v.Add(center + vector - vector2);
		v.Add(center + vector + vector2);
		v.Add(center - vector + vector2);
		uv.Add(new Vector2(0f, 0f));
		uv.Add(new Vector2(1f, 0f));
		uv.Add(new Vector2(1f, 1f));
		uv.Add(new Vector2(0f, 1f));
		tri.Add(count);
		tri.Add(count + 2);
		tri.Add(count + 1);
		tri.Add(count);
		tri.Add(count + 3);
		tri.Add(count + 2);
	}

	private static void UpdateMid(Camera cam, List<Buildable> items)
	{
		Dictionary<long, List<Buildable>> dictionary = new Dictionary<long, List<Buildable>>();
		foreach (Buildable item in items)
		{
			long key = Key(item.transform.position, 20f);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<Buildable>());
			}
			value.Add(item);
		}
		HashSet<long> hashSet = new HashSet<long>();
		Vector3 right = ((cam != null) ? cam.transform.right : Vector3.right);
		right.y = 0f;
		if (right.sqrMagnitude < 0.01f)
		{
			right = Vector3.right;
		}
		else
		{
			right.Normalize();
		}
		foreach (KeyValuePair<long, List<Buildable>> item2 in dictionary)
		{
			Dictionary<Material, List<Buildable>> dictionary2 = new Dictionary<Material, List<Buildable>>();
			Dictionary<Buildable, Impostors.Snap> dictionary3 = new Dictionary<Buildable, Impostors.Snap>();
			foreach (Buildable item3 in item2.Value)
			{
				Impostors.Snap snap = Impostors.Get(item3.Type);
				if (snap != null && !(snap.mat == null))
				{
					dictionary3[item3] = snap;
					if (!dictionary2.TryGetValue(snap.mat, out var value2))
					{
						value2 = (dictionary2[snap.mat] = new List<Buildable>());
					}
					value2.Add(item3);
				}
			}
			if (dictionary3.Count == 0)
			{
				continue;
			}
			hashSet.Add(item2.Key);
			Cluster cluster = Get(mid, item2.Key, "LOD40_120_Group");
			List<Vector3> list3 = new List<Vector3>();
			List<Vector2> list4 = new List<Vector2>();
			List<List<int>> list5 = new List<List<int>>();
			List<Material> list6 = new List<Material>();
			foreach (KeyValuePair<Material, List<Buildable>> item4 in dictionary2)
			{
				List<int> list7 = new List<int>();
				foreach (Buildable item5 in item4.Value)
				{
					Impostors.Snap snap2 = dictionary3[item5];
					Vector3 center = item5.transform.position + item5.transform.rotation * snap2.center;
					Quad(list3, list4, list7, center, snap2.size, right);
				}
				list6.Add(item4.Key);
				list5.Add(list7);
			}
			cluster.mesh.Clear();
			cluster.mesh.SetVertices(list3);
			cluster.mesh.SetUVs(0, list4);
			cluster.mesh.subMeshCount = list5.Count;
			for (int i = 0; i < list5.Count; i++)
			{
				cluster.mesh.SetTriangles(list5[i], i, calculateBounds: false);
			}
			cluster.mesh.RecalculateBounds();
			cluster.go.GetComponent<MeshRenderer>().sharedMaterials = list6.ToArray();
			cluster.go.SetActive(value: true);
		}
		RemoveMissing(mid, hashSet);
	}

	private static Material HazeMaterial()
	{
		if (haze != null)
		{
			return haze;
		}
		Texture2D texture2D = new Texture2D(16, 16, TextureFormat.RGBA32, mipChain: false);
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		for (int i = 0; i < 16; i++)
		{
			for (int j = 0; j < 16; j++)
			{
				float num = ((float)j + 0.5f) / 16f * 2f - 1f;
				float num2 = ((float)i + 0.5f) / 16f * 2f - 1f;
				float num3 = Mathf.Clamp01(1f - Mathf.Sqrt(num * num + num2 * num2));
				texture2D.SetPixel(j, i, new Color(0.24f, 0.28f, 0.22f, num3 * 0.58f));
			}
		}
		texture2D.Apply();
		haze = new Material(GameBootstrap.LineShader());
		if (haze.HasProperty("_BaseMap"))
		{
			haze.SetTexture("_BaseMap", texture2D);
		}
		if (haze.HasProperty("_MainTex"))
		{
			haze.SetTexture("_MainTex", texture2D);
		}
		haze.mainTexture = texture2D;
		haze.renderQueue = 3000;
		return haze;
	}

	private static void UpdateFar(Camera cam, List<Buildable> items)
	{
		Dictionary<long, Vector4> dictionary = new Dictionary<long, Vector4>();
		foreach (Buildable item in items)
		{
			long key = Key(item.transform.position, 50f);
			Vector3 position = item.transform.position;
			dictionary.TryGetValue(key, out var value);
			dictionary[key] = value + new Vector4(position.x, position.y, position.z, 1f);
		}
		HashSet<long> hashSet = new HashSet<long>();
		Vector3 right = ((cam != null) ? cam.transform.right : Vector3.right);
		right.y = 0f;
		if (right.sqrMagnitude < 0.01f)
		{
			right = Vector3.right;
		}
		else
		{
			right.Normalize();
		}
		foreach (KeyValuePair<long, Vector4> item2 in dictionary)
		{
			hashSet.Add(item2.Key);
			Vector4 value2 = item2.Value;
			Vector3 center = new Vector3(value2.x / value2.w, value2.y / value2.w + 5f, value2.z / value2.w);
			float size = Mathf.Clamp(7f + Mathf.Sqrt(value2.w) * 3f, 10f, 34f);
			Cluster cluster = Get(far, item2.Key, "LOD120_BlurryDistance");
			List<Vector3> list = new List<Vector3>();
			List<Vector2> list2 = new List<Vector2>();
			List<int> list3 = new List<int>();
			Quad(list, list2, list3, center, size, right);
			cluster.mesh.Clear();
			cluster.mesh.SetVertices(list);
			cluster.mesh.SetUVs(0, list2);
			cluster.mesh.SetTriangles(list3, 0);
			cluster.mesh.RecalculateBounds();
			cluster.go.GetComponent<MeshRenderer>().sharedMaterial = HazeMaterial();
			cluster.go.SetActive(value: true);
		}
		RemoveMissing(far, hashSet);
	}

	public static void Update(Camera cam, List<Buildable> middle, List<Buildable> distant)
	{
		UpdateMid(cam, middle);
		UpdateFar(cam, distant);
	}

	public static void Clear()
	{
		RemoveMissing(mid, new HashSet<long>());
		RemoveMissing(far, new HashSet<long>());
		FieldSpriteClusters.Invalidate();
	}
}
