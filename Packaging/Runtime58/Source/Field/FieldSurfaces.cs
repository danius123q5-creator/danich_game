using System;
using System.Collections.Generic;
using UnityEngine;

public static class FieldSurfaces
{
	private enum Surface
	{
		Steel,
		Wood,
		Concrete,
		Soil,
		Foliage,
		Fabric,
		Rubber,
		Stone,
		Skin,
		Glass
	}

	private static readonly Dictionary<Surface, Texture2D> tiles = new Dictionary<Surface, Texture2D>();

	private static readonly Dictionary<long, Material> materials = new Dictionary<long, Material>();

	private const string Prefix = "Field572/";

	private static float Noise(int x, int y, int seed)
	{
		int num = x * 374761393 + y * 668265263 + seed * 69069;
		int num2 = (num ^ (num >>> 13)) * 1274126177;
		return (float)(uint)((num2 ^ (num2 >>> 16)) & 0xFFFF) / 65535f;
	}

	private static Texture2D LegacyTile(Surface s)
	{
		if (tiles.TryGetValue(s, out var value))
		{
			return value;
		}
		Color32[] array = new Color32[4096];
		float num = MathF.PI / 32f;
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num2 = Noise(j, i, (int)s);
				float value2 = 0.79f + 0.17f * num2;
				switch (s)
				{
				case Surface.Steel:
					value2 = 0.84f + 0.1f * Noise(0, i, 2) + 0.04f * num2 - ((j % 32 == 0) ? 0.12f : 0f);
					break;
				case Surface.Wood:
					value2 = 0.77f + 0.14f * Mathf.Sin((float)(8 * j) * num + 1.8f * Mathf.Sin((float)i * num)) + 0.08f * num2;
					break;
				case Surface.Concrete:
					value2 = 0.77f + 0.2f * num2 - ((num2 < 0.035f) ? 0.26f : 0f);
					break;
				case Surface.Soil:
					value2 = 0.71f + 0.2f * num2 + 0.08f * Mathf.Cos((float)(3 * i) * num + Mathf.Sin((float)(2 * j) * num));
					break;
				case Surface.Foliage:
					value2 = 0.72f + 0.14f * Mathf.Cos((float)(4 * (j + i)) * num) + 0.12f * num2;
					break;
				case Surface.Fabric:
					value2 = 0.78f + 0.075f * Mathf.Cos((float)j * MathF.PI) + 0.075f * Mathf.Cos((float)i * MathF.PI) + 0.05f * num2;
					break;
				case Surface.Rubber:
					value2 = 0.81f + 0.07f * num2 - (((j + i) % 16 < 2) ? 0.2f : 0f);
					break;
				case Surface.Stone:
					value2 = 0.78f + 0.16f * num2 + 0.055f * Mathf.Sin((float)(3 * j) * num + Mathf.Sin((float)i * num));
					break;
				case Surface.Skin:
					value2 = 0.87f + 0.085f * num2 + 0.025f * Mathf.Sin((float)(4 * i) * num);
					break;
				case Surface.Glass:
					value2 = 0.94f + 0.035f * Mathf.Cos((float)(j + i) * num);
					break;
				}
				byte b = (byte)(Mathf.Clamp01(value2) * 255f);
				array[i * 64 + j] = new Color32(b, b, b, byte.MaxValue);
			}
		}
		value = new Texture2D(64, 64, TextureFormat.RGB24, mipChain: true)
		{
			name = "Field572/" + s,
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear
		};
		value.SetPixels32(array);
		value.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		tiles.Add(s, value);
		return value;
	}

	private static float PeriodicNoise(int x, int y, int cells, int size, int seed)
	{
		float num = (float)x * (float)cells / (float)size;
		float num2 = (float)y * (float)cells / (float)size;
		int num3 = (int)num;
		int num4 = (int)num2;
		float num5 = num - (float)num3;
		float num6 = num2 - (float)num4;
		num5 = num5 * num5 * (3f - 2f * num5);
		num6 = num6 * num6 * (3f - 2f * num6);
		int x2 = (num3 + 1) % cells;
		int y2 = (num4 + 1) % cells;
		return Mathf.Lerp(Mathf.Lerp(Noise(num3, num4, seed), Noise(x2, num4, seed), num5), Mathf.Lerp(Noise(num3, y2, seed), Noise(x2, y2, seed), num5), num6);
	}

	private static Texture2D Tile(Surface s)
	{
		if (FieldCinematography.LegacyLight)
		{
			return LegacyTile(s);
		}
		if (tiles.TryGetValue(s, out var value))
		{
			return value;
		}
		int num = ((s == Surface.Fabric || s == Surface.Rubber || s == Surface.Glass) ? 128 : 256);
		Color32[] array = new Color32[num * num];
		float num2 = MathF.PI * 2f / (float)num;
		int num3 = 173 + (int)s * 29;
		for (int i = 0; i < num; i++)
		{
			for (int j = 0; j < num; j++)
			{
				float num4 = PeriodicNoise(j, i, 4, num, num3);
				float num5 = PeriodicNoise(j, i, 16, num, num3 + 17);
				float num6 = PeriodicNoise(j, i, 64, num, num3 + 41);
				float num7 = Noise(j, i, num3 + 59);
				float value2 = 0.91f + 0.12f * (num4 - 0.5f) + 0.08f * (num5 - 0.5f) + 0.06f * (num6 - 0.5f);
				switch (s)
				{
				case Surface.Steel:
				{
					float num11 = Noise(0, i, num3 + 7);
					float num12 = PeriodicNoise(j, i, 32, num, num3 + 8);
					float num13 = ((num11 > 0.91f) ? (0.12f * num12) : 0f);
					float num14 = Mathf.Clamp01((num5 - 0.63f) * 4.2f) * 0.13f;
					value2 = 0.91f + 0.09f * (num4 - 0.5f) + 0.065f * (num11 - 0.5f) + 0.045f * (num7 - 0.5f) + num13 - num14;
					break;
				}
				case Surface.Wood:
				{
					float num16 = 1.4f * Mathf.Sin((float)i * num2) + 0.65f * Mathf.Sin((float)(3 * i) * num2) + 1.9f * (num4 - 0.5f);
					float num17 = 0.5f + 0.5f * Mathf.Sin((float)(15 * j) * num2 + num16 + 0.6f * Mathf.Sin((float)(3 * j) * num2));
					float num18 = Noise(j, 0, num3 + 3);
					value2 = 0.8f + 0.16f * num17 + 0.1f * (num5 - 0.5f) + 0.09f * (num18 - 0.5f) + 0.05f * (num7 - 0.5f);
					break;
				}
				case Surface.Concrete:
				{
					float num9 = Mathf.Clamp01((num6 - 0.56f) * 2.7f);
					float num10 = ((num7 < 0.035f && num5 < 0.58f) ? 0.11f : 0f);
					value2 = 0.91f + 0.14f * (num4 - 0.5f) + 0.15f * (num5 - 0.5f) - 0.11f * num9 + 0.06f * (num7 - 0.5f) - num10;
					break;
				}
				case Surface.Stone:
				{
					float f = 1f - Mathf.Abs(2f * num5 - 1f);
					value2 = 0.84f + 0.19f * (num4 - 0.5f) + 0.12f * (num6 - 0.5f) + 0.12f * Mathf.Pow(f, 8f) + 0.05f * (num7 - 0.5f);
					break;
				}
				case Surface.Fabric:
				{
					float num15 = (((j & 3) == 0 || (i & 3) == 0) ? (-0.075f) : 0.025f);
					value2 = 0.91f + 0.09f * (num5 - 0.5f) + 0.065f * (num7 - 0.5f) + num15;
					break;
				}
				case Surface.Rubber:
				{
					float num8 = ((num7 < 0.15f) ? (-0.07f) : 0.01f);
					value2 = 0.9f + 0.095f * (num5 - 0.5f) + 0.04f * (num6 - 0.5f) + num8;
					break;
				}
				case Surface.Glass:
					value2 = 0.975f + 0.03f * (num4 - 0.5f) + 0.014f * (num6 - 0.5f);
					break;
				}
				byte b = (byte)(255f * Mathf.Clamp01(value2));
				array[i * num + j] = new Color32(b, b, b, byte.MaxValue);
			}
		}
		value = new Texture2D(num, num, TextureFormat.RGB24, mipChain: true)
		{
			name = "Field572/Detail/" + s,
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 4
		};
		value.SetPixels32(array);
		value.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		tiles.Add(s, value);
		return value;
	}

	private static bool PlainTexture(Material m, string property)
	{
		if (!m.HasProperty(property))
		{
			return true;
		}
		Texture texture = m.GetTexture(property);
		if ((bool)texture)
		{
			return texture == Texture2D.whiteTexture;
		}
		return true;
	}

	private static bool OpaqueLit(Material m)
	{
		string name = m.shader.name;
		if (name != "Standard" && name != "Standard (Specular setup)" && name != "Universal Render Pipeline/Lit" && name != "Universal Render Pipeline/Simple Lit" && name != "Legacy Shaders/Diffuse" && name != "Legacy Shaders/Specular" && name != "Legacy Shaders/Bumped Diffuse" && name != "Legacy Shaders/Bumped Specular")
		{
			return false;
		}
		if (m.GetTag("RenderType", searchFallbacks: false, "Opaque") != "Opaque" || m.renderQueue >= 2450)
		{
			return false;
		}
		if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.01f)
		{
			return false;
		}
		if (m.HasProperty("_Mode") && m.GetFloat("_Mode") > 0.01f)
		{
			return false;
		}
		if (m.HasProperty("_Color") && m.GetColor("_Color").a < 0.999f)
		{
			return false;
		}
		if (m.HasProperty("_BaseColor") && m.GetColor("_BaseColor").a < 0.999f)
		{
			return false;
		}
		if (PlainTexture(m, "_MainTex"))
		{
			return PlainTexture(m, "_BaseMap");
		}
		return false;
	}

	private static bool HasSurfaceMap(Material m, string property)
	{
		if (m.HasProperty(property))
		{
			return m.GetTexture(property);
		}
		return false;
	}

	private static Surface Kind(string n, Color c)
	{
		if (n.Contains("glass") || n.Contains("window"))
		{
			return Surface.Glass;
		}
		if (n.Contains("ground") || n.Contains("terrain") || n.Contains("sand") || n.Contains("road"))
		{
			return Surface.Soil;
		}
		if (n.Contains("leaf") || n.Contains("foliage") || n.Contains("grass") || n.Contains("crown"))
		{
			return Surface.Foliage;
		}
		if (n.Contains("trunk") || n.Contains("timber") || n.Contains("wood") || n.Contains("crate") || n.Contains("watchtower") || n.Contains("plank"))
		{
			return Surface.Wood;
		}
		if (n.Contains("tree") || n.Contains("pine"))
		{
			if (!(c.g > c.r))
			{
				return Surface.Wood;
			}
			return Surface.Foliage;
		}
		if (n.Contains("concrete") || n.Contains("wall") || n.Contains("foundation"))
		{
			return Surface.Concrete;
		}
		if (n.Contains("stone") || n.Contains("rock") || n.Contains("rubble"))
		{
			return Surface.Stone;
		}
		if (n.Contains("rubber") || n.Contains("tyre") || n.Contains("wheel"))
		{
			return Surface.Rubber;
		}
		if (n.Contains("head") || n.Contains("skin") || n.Contains("arm"))
		{
			return Surface.Skin;
		}
		if (n.Contains("zombie") || n.Contains("cloth") || n.Contains("torso") || n.Contains("leg"))
		{
			return Surface.Fabric;
		}
		return Surface.Steel;
	}

	private static Surface DetailedKind(string name, Color color)
	{
		if (name.Contains("concrete") || name.Contains("cement"))
		{
			return Surface.Concrete;
		}
		if (name.Contains("glass") || name.Contains("window"))
		{
			return Surface.Glass;
		}
		if (name.Contains("wood") || name.Contains("timber") || name.Contains("plank"))
		{
			return Surface.Wood;
		}
		if (name.Contains("rubber") || name.Contains("tyre") || name.Contains("wheel"))
		{
			return Surface.Rubber;
		}
		if (name.Contains("steel") || name.Contains("metal") || name.Contains("iron") || name.Contains("sheet") || name.Contains("panel") || name.Contains("beam") || name.Contains("rail"))
		{
			return Surface.Steel;
		}
		return Kind(name, color);
	}

	public static void Apply(Renderer r)
	{
		if ((!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) || (bool)r.GetComponent<TextMesh>())
		{
			return;
		}
		bool legacyLight = FieldCinematography.LegacyLight;
		Material[] sharedMaterials = r.sharedMaterials;
		bool flag = false;
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			Material material = sharedMaterials[i];
			if (!material || !material.shader || material.name.StartsWith("Field572/", StringComparison.Ordinal) || (!material.HasProperty("_MainTex") && !material.HasProperty("_BaseMap")))
			{
				continue;
			}
			if (legacyLight)
			{
				if (material.renderQueue >= 2450 || material.shader.name.Contains("Unlit") || material.shader.name.Contains("Text"))
				{
					continue;
				}
			}
			else if (!OpaqueLit(material))
			{
				continue;
			}
			Color color = (material.HasProperty("_Color") ? material.color : Color.white);
			string text = material.name + " " + r.name;
			Transform parent = r.transform.parent;
			int num = 0;
			while ((bool)parent && num < 3)
			{
				text = text + " " + parent.name;
				num++;
				parent = parent.parent;
			}
			text = text.ToLowerInvariant();
			Surface surface = (legacyLight ? Kind(text, color) : DetailedKind(text, color));
			if (!legacyLight && (surface == Surface.Soil || surface == Surface.Foliage || surface == Surface.Skin || text.Contains("weapon") || text.Contains("rifle") || text.Contains("gun") || text.Contains("turret") || text.Contains("projectile") || text.Contains("ammo") || text.Contains("tree") || text.Contains("pine") || text.Contains("spruce") || text.Contains("particle") || text.Contains("hologram") || text.Contains("ghost") || text.Contains("terrain") || text.Contains("ground") || text.Contains("water")))
			{
				continue;
			}
			long key = ((long)material.GetInstanceID() << 8) | (byte)surface;
			if (!materials.TryGetValue(key, out var value) || !value)
			{
				value = new Material(material)
				{
					name = "Field572/" + surface.ToString() + " " + material.name,
					enableInstancing = true
				};
				bool num2 = !legacyLight && (surface == Surface.Wood || surface == Surface.Concrete || surface == Surface.Stone);
				string resource = surface switch
				{
					Surface.Concrete => "FieldPhotoConcrete.jpg", 
					Surface.Wood => "FieldPhotoTimber.jpg", 
					_ => "FieldMountainRock.jpg", 
				};
				string resource2 = surface switch
				{
					Surface.Concrete => "FieldPhotoConcreteNormal.jpg", 
					Surface.Wood => "FieldPhotoTimberNormal.jpg", 
					_ => "FieldMountainRockNormal.jpg", 
				};
				Texture2D value2 = (num2 ? FieldPhotoMaterials.Neutral(resource) : Tile(surface));
				if (value.HasProperty("_MainTex"))
				{
					value.SetTexture("_MainTex", value2);
				}
				if (value.HasProperty("_BaseMap"))
				{
					value.SetTexture("_BaseMap", value2);
				}
				if (num2 && value.HasProperty("_BumpMap") && !HasSurfaceMap(material, "_BumpMap"))
				{
					value.SetTexture("_BumpMap", FieldPhotoMaterials.Load(resource2, linear: true));
					value.SetFloat("_BumpScale", 0.42f);
					value.EnableKeyword("_NORMALMAP");
				}
				float value3 = ((!legacyLight) ? (surface switch
				{
					Surface.Fabric => 0.1f, 
					Surface.Stone => 0.19f, 
					Surface.Rubber => 0.17f, 
					Surface.Wood => 0.2f, 
					Surface.Steel => 0.48f, 
					Surface.Glass => 0.83f, 
					_ => 0.13f, 
				}) : (surface switch
				{
					Surface.Rubber => 0.27f, 
					Surface.Steel => 0.52f, 
					Surface.Glass => 0.88f, 
					_ => 0.18f, 
				}));
				if (legacyLight || (!HasSurfaceMap(material, "_MetallicGlossMap") && !HasSurfaceMap(material, "_SpecGlossMap") && !HasSurfaceMap(material, "_MaskMap")))
				{
					if (value.HasProperty("_Metallic"))
					{
						value.SetFloat("_Metallic", (surface != Surface.Steel) ? 0f : (legacyLight ? 0.44f : 0.28f));
					}
					if (value.HasProperty("_Glossiness"))
					{
						value.SetFloat("_Glossiness", value3);
					}
					if (value.HasProperty("_Smoothness"))
					{
						value.SetFloat("_Smoothness", value3);
					}
				}
				materials[key] = value;
			}
			sharedMaterials[i] = value;
			flag = true;
		}
		if (flag)
		{
			r.sharedMaterials = sharedMaterials;
		}
	}

	public static void SurfaceRoot(GameObject root)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Apply(componentsInChildren[i]);
		}
	}

	public static void Ground(GameObject root, bool desert)
	{
		SurfaceRoot(root);
	}

	public static void Attach(GameRoot root)
	{
		if (!root.GetComponent<FieldScene>())
		{
			root.gameObject.AddComponent<FieldScene>();
		}
		if (!root.GetComponent<FieldCinematography>())
		{
			root.gameObject.AddComponent<FieldCinematography>();
		}
		if (!root.GetComponent<FieldContextHints>())
		{
			root.gameObject.AddComponent<FieldContextHints>();
		}
		if (!root.GetComponent<FieldBirdAmbience>())
		{
			root.gameObject.AddComponent<FieldBirdAmbience>();
		}
	}
}
