using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(1000)]
public sealed class EngineerCrowdRenderer : MonoBehaviour
{
	private struct Key : IEquatable<Key>
	{
		public Mesh mesh;

		public Material material;

		public int submesh;

		public int layer;

		public ShadowCastingMode shadow;

		public override int GetHashCode()
		{
			return mesh.GetHashCode() ^ material.GetHashCode() ^ submesh ^ (layer << 8) ^ ((int)shadow << 16);
		}

		public bool Equals(Key k)
		{
			if (k.mesh == mesh && k.material == material && k.submesh == submesh && k.layer == layer)
			{
				return k.shadow == shadow;
			}
			return false;
		}

		public override bool Equals(object value)
		{
			if (value is Key k)
			{
				return Equals(k);
			}
			return false;
		}
	}

	private class Visual
	{
		public Zombie zombie;

		public MeshRenderer[] renderers;

		public MeshFilter[] filters;

		public Material[][] materials;

		public bool[] supported;

		public bool[] forced;

		public Matrix4x4[] local;
	}

	private readonly Dictionary<int, Visual> visuals = new Dictionary<int, Visual>();

	private readonly Dictionary<Key, List<Matrix4x4>> batches = new Dictionary<Key, List<Matrix4x4>>();

	private readonly List<int> remove = new List<int>();

	private readonly List<Matrix4x4> draw = new List<Matrix4x4>(1023);

	public static bool Enabled = true;

	public static int DrawCalls;

	public static int DrawnInstances;

	public void Register(Zombie zombie)
	{
		int instanceID = zombie.GetInstanceID();
		if (visuals.ContainsKey(instanceID))
		{
			return;
		}
		MeshRenderer[] componentsInChildren = zombie.GetComponentsInChildren<MeshRenderer>();
		MeshFilter[] array = new MeshFilter[componentsInChildren.Length];
		Material[][] array2 = new Material[componentsInChildren.Length][];
		bool[] array3 = new bool[componentsInChildren.Length];
		Matrix4x4[] array4 = new Matrix4x4[componentsInChildren.Length];
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			array[i] = componentsInChildren[i].GetComponent<MeshFilter>();
			array2[i] = componentsInChildren[i].sharedMaterials;
			array3[i] = true;
			Material[] array5 = array2[i];
			foreach (Material material in array5)
			{
				array3[i] &= material != null && material.enableInstancing;
			}
			array4[i] = zombie.transform.worldToLocalMatrix * componentsInChildren[i].transform.localToWorldMatrix;
		}
		visuals[instanceID] = new Visual
		{
			zombie = zombie,
			renderers = componentsInChildren,
			filters = array,
			materials = array2,
			supported = array3,
			forced = new bool[componentsInChildren.Length],
			local = array4
		};
	}

	private void LateUpdate()
	{
		bool flag = Enabled && SystemInfo.supportsInstancing && Zombie.All.Count >= 128;
		DrawCalls = (DrawnInstances = 0);
		foreach (List<Matrix4x4> value4 in batches.Values)
		{
			value4.Clear();
		}
		remove.Clear();
		foreach (KeyValuePair<int, Visual> visual in visuals)
		{
			Visual value = visual.Value;
			if (value.zombie == null)
			{
				remove.Add(visual.Key);
				continue;
			}
			Matrix4x4 localToWorldMatrix = value.zombie.transform.localToWorldMatrix;
			for (int i = 0; i < value.renderers.Length; i++)
			{
				MeshRenderer meshRenderer = value.renderers[i];
				MeshFilter meshFilter = value.filters[i];
				if (meshRenderer == null || meshFilter == null || meshFilter.sharedMesh == null)
				{
					continue;
				}
				bool flag2 = flag && value.supported[i] && value.zombie.kind != Zombie.Kind.Armor;
				if (value.forced[i] != flag2)
				{
					meshRenderer.forceRenderingOff = flag2;
					value.forced[i] = flag2;
				}
				if (!flag2 || !meshRenderer.enabled || !meshRenderer.gameObject.activeInHierarchy)
				{
					continue;
				}
				Mesh sharedMesh = meshFilter.sharedMesh;
				Matrix4x4 item = localToWorldMatrix * value.local[i];
				for (int j = 0; j < sharedMesh.subMeshCount && j < value.materials[i].Length; j++)
				{
					Key key = new Key
					{
						mesh = sharedMesh,
						material = value.materials[i][j],
						submesh = j,
						layer = meshRenderer.gameObject.layer,
						shadow = meshRenderer.shadowCastingMode
					};
					if (!batches.TryGetValue(key, out var value2))
					{
						value2 = new List<Matrix4x4>(2048);
						batches.Add(key, value2);
					}
					value2.Add(item);
				}
			}
		}
		foreach (int item2 in remove)
		{
			visuals.Remove(item2);
		}
		foreach (KeyValuePair<Key, List<Matrix4x4>> batch in batches)
		{
			Key key2 = batch.Key;
			List<Matrix4x4> value3 = batch.Value;
			for (int k = 0; k < value3.Count; k += 1023)
			{
				draw.Clear();
				int num = Mathf.Min(1023, value3.Count - k);
				for (int l = 0; l < num; l++)
				{
					draw.Add(value3[k + l]);
				}
				Graphics.DrawMeshInstanced(key2.mesh, key2.submesh, key2.material, draw, null, key2.shadow, receiveShadows: true, key2.layer, null, LightProbeUsage.Off);
				DrawCalls++;
				DrawnInstances += num;
			}
		}
	}

	private void OnDisable()
	{
		foreach (Visual value in visuals.Values)
		{
			MeshRenderer[] renderers = value.renderers;
			foreach (MeshRenderer meshRenderer in renderers)
			{
				if (meshRenderer != null)
				{
					meshRenderer.forceRenderingOff = false;
				}
			}
		}
	}
}
