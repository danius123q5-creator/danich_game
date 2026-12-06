using System.Collections.Generic;
using UnityEngine;

public static class FieldViewFinish
{
	private static readonly Dictionary<Vector3, Mesh> shapes = new Dictionary<Vector3, Mesh>();

	private static readonly Dictionary<Color32, Material> finishes = new Dictionary<Color32, Material>();

	private static Texture2D grain;

	private static Texture2D brushed;

	internal static Mesh Bevel(Vector3 size)
	{
		if (shapes.TryGetValue(size, out var value))
		{
			return value;
		}
		List<Vector3> list = new List<Vector3>();
		List<Vector3> list2 = new List<Vector3>();
		List<Vector2> list3 = new List<Vector2>();
		List<int> list4 = new List<int>();
		float num = Mathf.Min(size.x, size.y, size.z) * 0.13f;
		if (num <= 0f)
		{
			return null;
		}
		Vector3 vector = size * 0.5f - Vector3.one * num;
		for (int i = 0; i < 3; i++)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				int count = list.Count;
				int index = (i + 1) % 3;
				int index2 = (i + 2) % 3;
				for (int k = 0; k < 4; k++)
				{
					for (int l = 0; l < 4; l++)
					{
						Vector3 zero = Vector3.zero;
						zero[i] = (float)j * size[i] * 0.5f;
						zero[index] = l switch
						{
							2 => vector[index], 
							1 => 0f - vector[index], 
							0 => (0f - size[index]) / 2f, 
							_ => size[index] / 2f, 
						};
						zero[index2] = k switch
						{
							2 => vector[index2], 
							1 => 0f - vector[index2], 
							0 => (0f - size[index2]) / 2f, 
							_ => size[index2] / 2f, 
						};
						Vector3 vector2 = new Vector3(Mathf.Clamp(zero.x, 0f - vector.x, vector.x), Mathf.Clamp(zero.y, 0f - vector.y, vector.y), Mathf.Clamp(zero.z, 0f - vector.z, vector.z));
						Vector3 normalized = (zero - vector2).normalized;
						Vector3 vector3 = vector2 + normalized * num;
						list.Add(new Vector3(vector3.x / size.x, vector3.y / size.y, vector3.z / size.z));
						list2.Add(Vector3.Scale(normalized, size).normalized);
						list3.Add(new Vector2(zero[index] / 0.18f, zero[index2] / 0.18f));
						if (l < 3 && k < 3)
						{
							int num2 = count + k * 4 + l;
							list4.AddRange((j <= 0) ? new int[6]
							{
								num2,
								num2 + 4,
								num2 + 1,
								num2 + 1,
								num2 + 4,
								num2 + 5
							} : new int[6]
							{
								num2,
								num2 + 1,
								num2 + 4,
								num2 + 1,
								num2 + 5,
								num2 + 4
							});
						}
					}
				}
			}
		}
		Mesh mesh = new Mesh
		{
			name = "Bevelled first-person part"
		};
		mesh.SetVertices(list);
		mesh.SetNormals(list2);
		mesh.SetUVs(0, list3);
		mesh.SetTriangles(list4, 0);
		mesh.RecalculateBounds();
		shapes[size] = mesh;
		return mesh;
	}

	public static void Apply(GameObject part, PrimitiveType type, Color tint)
	{
		if (type == PrimitiveType.Cube)
		{
			Mesh mesh = Bevel(part.transform.localScale);
			if ((bool)mesh)
			{
				part.GetComponent<MeshFilter>().sharedMesh = mesh;
			}
		}
		Renderer component = part.GetComponent<Renderer>();
		if (!component || !component.sharedMaterial)
		{
			return;
		}
		if (!finishes.TryGetValue(tint, out var value))
		{
			bool flag = tint.r > tint.g * 1.6f && tint.g > tint.b * 1.5f;
			if (!brushed)
			{
				brushed = FieldForest.Texture("FieldSteel.jpg");
			}
			if (flag && !grain)
			{
				grain = FieldForest.Texture("FieldWood.jpg");
			}
			value = new Material(component.sharedMaterial)
			{
				name = "Field572/View finish",
				mainTexture = (flag ? grain : brushed),
				enableInstancing = true
			};
			value.color = (flag ? Color.Lerp(tint, new Color(0.38f, 0.24f, 0.13f), 0.55f) : tint);
			if (value.HasProperty("_Metallic"))
			{
				value.SetFloat("_Metallic", flag ? 0.02f : 0.48f);
			}
			if (value.HasProperty("_Glossiness"))
			{
				value.SetFloat("_Glossiness", flag ? 0.3f : 0.47f);
			}
			finishes[tint] = value;
		}
		component.sharedMaterial = value;
	}
}
