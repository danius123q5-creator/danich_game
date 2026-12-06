using System;
using System.Collections.Generic;
using UnityEngine;

public static class FieldCivilMaterials
{
	private static readonly Dictionary<long, Material> civil = new Dictionary<long, Material>();

	private static readonly Dictionary<long, Material> grass = new Dictionary<long, Material>();

	private static readonly Dictionary<Material, Color> grassDay = new Dictionary<Material, Color>();

	private static float grassPhase = -1f;

	private static readonly HashSet<int> tangents = new HashSet<int>();

	private static readonly Dictionary<Vector3Int, Mesh> bevels = new Dictionary<Vector3Int, Mesh>();

	private static Texture2D steelColor;

	private static Texture2D steelNormal;

	private static bool Eligible(int type)
	{
		switch (type)
		{
		case 1:
		case 26:
		case 27:
		case OilDispenser.BuildType:
		case 28:
		case 29:
		case 30:
		case 31:
		case 32:
		case 33:
		case 35:
		case 45:
		case 47:
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 55:
		case 56:
			return true;
		default:
			return false;
		}
	}

	private static float Grain(int x, int y, int seed)
	{
		int num = x * 374761393 + y * 668265263 + seed * 69069;
		int num2 = (num ^ (num >>> 13)) * 1274126177;
		return (float)(uint)((num2 ^ (num2 >>> 16)) & 0xFFFF) / 65535f;
	}

	private static void Steel()
	{
		if ((bool)steelColor && (bool)steelNormal)
		{
			return;
		}
		float[] array = new float[65536];
		Color32[] array2 = new Color32[65536];
		Color32[] array3 = new Color32[65536];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num = MathF.PI * 2f * (float)j / 256f;
				float num2 = MathF.PI * 2f * (float)i / 256f;
				float num3 = Grain(0, i, 41) - 0.5f;
				float num4 = Mathf.Clamp01((Mathf.Sin(num * 3f + num2 * 2f) + 0.65f * Mathf.Sin(num * 5f - num2 * 4f) + 0.5f * Mathf.Cos(num - num2 * 7f) - 1.12f) * 0.75f);
				float num5 = ((Grain(0, i, 57) > 0.95f) ? (0.13f * (0.55f + 0.45f * Mathf.Sin(num * 8f))) : 0f);
				float num6 = Grain(j, i, 63) - 0.5f;
				float num7 = 0.5f + 0.1f * num3 + 0.025f * num6 - 0.05f * num4 + num5;
				array[i * 256 + j] = num7;
				float num8 = Mathf.Clamp01(0.83f + 0.14f * num3 + 0.05f * num6 - 0.15f * num4 + num5);
				array2[i * 256 + j] = new Color(num8, num8 * (1f - 0.045f * num4), num8 * (1f - 0.09f * num4), 1f);
			}
		}
		for (int k = 0; k < 256; k++)
		{
			for (int l = 0; l < 256; l++)
			{
				float num9 = (array[k * 256 + (l + 1) % 256] - array[k * 256 + (l + 256 - 1) % 256]) * 2.1f;
				float num10 = (array[(k + 1) % 256 * 256 + l] - array[(k + 256 - 1) % 256 * 256 + l]) * 2.1f;
				Vector3 normalized = new Vector3(0f - num9, 0f - num10, 1f).normalized;
				array3[k * 256 + l] = new Color(normalized.x * 0.5f + 0.5f, normalized.y * 0.5f + 0.5f, normalized.z * 0.5f + 0.5f, 1f);
			}
		}
		steelColor = new Texture2D(256, 256, TextureFormat.RGB24, mipChain: true)
		{
			name = "Civil brushed steel and weathering",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		steelColor.SetPixels32(array2);
		steelColor.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		steelNormal = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true, linear: true)
		{
			name = "Civil steel relief",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		steelNormal.SetPixels32(array3);
		steelNormal.Apply(updateMipmaps: true, makeNoLongerReadable: true);
	}

	private static bool Lit(Material m)
	{
		if (!m || !m.shader || m.renderQueue >= 2450 || !m.HasProperty("_MainTex") || !m.HasProperty("_BumpMap"))
		{
			return false;
		}
		if (m.shader.name != "Standard" && m.shader.name != "Standard (Specular setup)")
		{
			return false;
		}
		if (m.HasProperty("_Mode") && m.GetFloat("_Mode") > 0.01f)
		{
			return false;
		}
		if (m.color.a < 0.999f)
		{
			return false;
		}
		if (m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.01f)
		{
			return false;
		}
		Texture mainTexture = m.mainTexture;
		if ((bool)mainTexture && !(mainTexture == Texture2D.whiteTexture))
		{
			return m.name.StartsWith("Field572/", StringComparison.Ordinal);
		}
		return true;
	}

	private static int Kind(string name)
	{
		if (name.Contains("glass") || name.Contains("window") || name.Contains("light") || name.Contains("indicator") || name.Contains("ghost"))
		{
			return -1;
		}
		if (name.Contains("concrete") || name.Contains("cement") || name.Contains("foundation"))
		{
			return 1;
		}
		if (name.Contains("wood") || name.Contains("timber") || name.Contains("plank"))
		{
			return 2;
		}
		if (name.Contains("stone") || name.Contains("rock"))
		{
			return 3;
		}
		if (name.Contains("rubber") || name.Contains("wheel"))
		{
			return -1;
		}
		return 0;
	}

	private static Mesh BeveledBox(Vector3 size)
	{
		Vector3Int key = new Vector3Int(Mathf.RoundToInt(size.x * 20f), Mathf.RoundToInt(size.y * 20f), Mathf.RoundToInt(size.z * 20f));
		if (bevels.TryGetValue(key, out var value) && (bool)value)
		{
			return value;
		}
		size = new Vector3(Mathf.Max(0.05f, (float)key.x / 20f), Mathf.Max(0.05f, (float)key.y / 20f), Mathf.Max(0.05f, (float)key.z / 20f));
		float num = Mathf.Min(0.1f, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.085f);
		Vector3 vector = size * 0.5f - Vector3.one * num;
		List<Vector3> list = new List<Vector3>();
		List<Vector3> list2 = new List<Vector3>();
		List<Vector2> list3 = new List<Vector2>();
		List<int> list4 = new List<int>();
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
						list3.Add(new Vector2(zero[index] / Mathf.Max(0.05f, size[index]) + 0.5f, zero[index2] / Mathf.Max(0.05f, size[index2]) + 0.5f));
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
		value = new Mesh
		{
			name = "Civil rounded panel edges"
		};
		value.SetVertices(list);
		value.SetNormals(list2);
		value.SetUVs(0, list3);
		value.SetTriangles(list4, 0);
		value.RecalculateBounds();
		value.RecalculateTangents();
		bevels[key] = value;
		return value;
	}

	private static void RefinePrimitive(Renderer r)
	{
		MeshFilter component = r.GetComponent<MeshFilter>();
		if (!component || !component.sharedMesh || component.sharedMesh.name != "Cube")
		{
			return;
		}
		string text = r.name.ToLowerInvariant();
		if (!text.Contains("light") && !text.Contains("indicator") && !text.Contains("ghost") && !text.Contains("glass") && !text.Contains("window"))
		{
			Vector3 lossyScale = r.transform.lossyScale;
			Vector3 size = new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
			if (!(Mathf.Min(size.x, Mathf.Min(size.y, size.z)) < 0.18f) && !(Mathf.Max(size.x, Mathf.Max(size.y, size.z)) > 15f))
			{
				component.sharedMesh = BeveledBox(size);
			}
		}
	}

	private static void FinishRenderer(Renderer r)
	{
		if (!(r is MeshRenderer) || (bool)r.GetComponent<TextMesh>())
		{
			return;
		}
		RefinePrimitive(r);
		Material[] sharedMaterials = r.sharedMaterials;
		bool flag = false;
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			Material material = sharedMaterials[i];
			if (!Lit(material) || material.name.StartsWith("Field572/Civil ", StringComparison.Ordinal))
			{
				continue;
			}
			int num = Kind((material.name + " " + r.name).ToLowerInvariant());
			if (num < 0)
			{
				continue;
			}
			Vector3 size = r.bounds.size;
			int num2 = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(size.x, Mathf.Max(size.y, size.z)) / 2.3f), 1, 8);
			long key = (long)((ulong)((long)material.GetInstanceID() << 8) | ((ulong)(byte)num << 4) | (byte)num2);
			if (!civil.TryGetValue(key, out var value) || !value)
			{
				value = new Material(material)
				{
					name = "Field572/Civil " + num + " " + material.name,
					enableInstancing = true
				};
				Texture2D mainTexture;
				Texture2D value2;
				if (num == 0)
				{
					Steel();
					mainTexture = steelColor;
					value2 = steelNormal;
				}
				else
				{
					object obj = num switch
					{
						2 => "FieldPhotoTimber", 
						1 => "FieldPhotoConcrete", 
						_ => "FieldMountainRock", 
					};
					mainTexture = FieldPhotoMaterials.Neutral((string)obj + ".jpg");
					value2 = FieldPhotoMaterials.Load((string)obj + "Normal.jpg", linear: true);
				}
				value.mainTexture = mainTexture;
				value.mainTextureScale = Vector2.one * num2;
				value.SetTexture("_BumpMap", value2);
				value.SetTextureScale("_BumpMap", Vector2.one * num2);
				value.SetFloat("_BumpScale", (num == 0) ? 0.68f : 0.78f);
				value.EnableKeyword("_NORMALMAP");
				if (value.HasProperty("_Metallic"))
				{
					value.SetFloat("_Metallic", (num == 0) ? 0.4f : 0f);
				}
				if (value.HasProperty("_Glossiness"))
				{
					value.SetFloat("_Glossiness", (num == 0) ? 0.43f : 0.16f);
				}
				civil[key] = value;
			}
			sharedMaterials[i] = value;
			flag = true;
		}
		if (flag)
		{
			r.sharedMaterials = sharedMaterials;
			MeshFilter component = r.GetComponent<MeshFilter>();
			if ((bool)component && (bool)component.sharedMesh && component.sharedMesh.isReadable && tangents.Add(component.sharedMesh.GetInstanceID()) && component.sharedMesh.tangents.Length == 0)
			{
				component.sharedMesh.RecalculateTangents();
			}
		}
	}

	public static GameObject Finish(GameObject root)
	{
		if ((bool)root)
		{
			Buildable component = root.GetComponent<Buildable>();
			if ((bool)component)
			{
				Rebuild(component);
			}
		}
		return root;
	}

	public static void Rebuild(Buildable b)
	{
		if ((bool)b && !FieldCinematography.LegacyLight && Eligible(b.Type))
		{
			Renderer[] componentsInChildren = b.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				FinishRenderer(componentsInChildren[i]);
			}
		}
	}

	public static void Landmark(GameObject root)
	{
		if (!root || FieldCinematography.LegacyLight)
		{
			return;
		}
		string name = root.name;
		if (name.StartsWith("Station") || name.StartsWith("Wind") || name.StartsWith("WaterTank") || name.StartsWith("TankLeg") || name.StartsWith("PortContainer") || name == "BoundaryPost" || name == "CrossingPost" || name == "DoorLintel")
		{
			Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				FinishRenderer(componentsInChildren[i]);
			}
		}
	}

	public static void LightGrass(float night)
	{
		night = (DayNight.Thermal ? 0f : Mathf.SmoothStep(0f, 1f, night));
		if (Mathf.Abs(grassPhase - night) < 0.004f)
		{
			return;
		}
		grassPhase = night;
		Color color = Color.Lerp(Color.white, new Color(0.24f, 0.3f, 0.42f), night);
		foreach (KeyValuePair<Material, Color> item in grassDay)
		{
			if ((bool)item.Key)
			{
				item.Key.color = item.Value * color;
			}
		}
	}

	public static void NaturalGrass(Transform root)
	{
		if (!root || FieldCinematography.LegacyLight)
		{
			return;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform child = root.GetChild(i);
			float num = ((child.name.IndexOf("flower", StringComparison.OrdinalIgnoreCase) >= 0) ? 0.25f : 0.38f) + 0.035f * (float)(i % 3);
			child.localScale *= num;
		}
		int mapVariant = GameBootstrap.MapVariant;
		Color color;
		switch (mapVariant)
		{
		default:
			color = new Color(0.83f, 0.78f, 0.39f);
			break;
		case 4:
			color = new Color(0.7f, 0.72f, 0.58f);
			break;
		case 3:
		case 5:
			color = new Color(0.82f, 0.66f, 0.35f);
			break;
		case 6:
			color = new Color(0.76f, 0.6f, 0.35f);
			break;
		case 7:
			color = new Color(0.67f, 0.56f, 0.33f);
			break;
		}
		Color color2 = color;
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int k = 0; k < sharedMaterials.Length; k++)
			{
				Material material = sharedMaterials[k];
				if ((bool)material && (bool)material.shader && !material.name.StartsWith("Field572/Natural grass") && material.HasProperty("_Color"))
				{
					long key = ((long)material.GetInstanceID() << 8) | (byte)mapVariant;
					if (!grass.TryGetValue(key, out var value) || !value)
					{
						value = new Material(material)
						{
							name = "Field572/Natural grass " + material.name,
							enableInstancing = true
						};
						Color color3 = material.color;
						value.color = new Color(color3.r * color2.r, color3.g * color2.g, color3.b * color2.b, color3.a);
						grass[key] = value;
						grassDay[value] = value.color;
						grassPhase = -1f;
					}
					sharedMaterials[k] = value;
					flag = true;
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
	}
}
