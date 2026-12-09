using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public static class FieldForest
{
	private sealed class Geometry
	{
		public readonly List<Vector3> p = new List<Vector3>();

		public readonly List<Vector2> uv = new List<Vector2>();

		public readonly List<int> triangles = new List<int>();

		public Mesh Finish(string name)
		{
			Mesh mesh = new Mesh
			{
				name = name
			};
			if (p.Count > 65535)
			{
				mesh.indexFormat = IndexFormat.UInt32;
			}
			mesh.SetVertices(p);
			mesh.SetUVs(0, uv);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		public void Limb(Vector3 start, Vector3 end, float r0, float r1)
		{
			Vector3 normalized = (end - start).normalized;
			Vector3 lhs = normalized;
			Vector3 normalized2 = Vector3.Cross(rhs: (Mathf.Abs(lhs.y) > 0.8f) ? Vector3.right : Vector3.up, lhs: lhs).normalized;
			Vector3 vector = Vector3.Cross(normalized, normalized2);
			int count = p.Count;
			for (int i = 0; i <= 7; i++)
			{
				float f = (float)(i * 2) * MathF.PI / 7f;
				Vector3 vector2 = normalized2 * Mathf.Cos(f) + vector * Mathf.Sin(f);
				p.Add(start + r0 * vector2);
				p.Add(end + r1 * vector2);
				uv.Add(new Vector2((float)i / 7f, 0f));
				uv.Add(new Vector2((float)i / 7f, (end - start).magnitude / 3f));
				if (i < 7)
				{
					int num = count + 2 * i;
					triangles.AddRange(new int[6]
					{
						num,
						num + 2,
						num + 1,
						num + 1,
						num + 2,
						num + 3
					});
				}
			}
		}

		public void Leaf(Vector3 center, Vector3 along, Vector3 side, float length, float width, float hue)
		{
			along = along.normalized * length;
			side = side.normalized * width;
			Vector3 vector = Vector3.Cross(along, side).normalized * width * 0.18f;
			int count = p.Count;
			p.Add(center - along * 0.5f);
			p.Add(center - along * 0.18f - side * 0.47f);
			p.Add(center + along * 0.2f - side * 0.42f);
			p.Add(center + along * 0.5f);
			p.Add(center + along * 0.2f + side * 0.42f);
			p.Add(center - along * 0.18f + side * 0.47f);
			p.Add(center + vector);
			for (int i = 0; i < 7; i++)
			{
				uv.Add(new Vector2(hue, (i == 6) ? 1f : 0.2f));
			}
			for (int j = 0; j < 7; j++)
			{
				p.Add(p[count + j]);
				uv.Add(uv[count + j]);
			}
			for (int k = 0; k < 6; k++)
			{
				int num = count + k;
				int num2 = count + (k + 1) % 6;
				int num3 = count + 6;
				triangles.AddRange(new int[6]
				{
					num,
					num2,
					num3,
					num + 7,
					num3 + 7,
					num2 + 7
				});
			}
		}

		public void SmallLeaf(Vector3 center, Vector3 along, Vector3 side, float length, float width, float hue)
		{
			along = along.normalized * length;
			side = side.normalized * width;
			Vector3 vector = Vector3.Cross(along, side).normalized * width * 0.11f;
			int count = p.Count;
			p.Add(center - along * 0.5f);
			p.Add(center - along * 0.18f - side * 0.47f + vector);
			p.Add(center + along * 0.2f - side * 0.42f);
			p.Add(center + along * 0.5f);
			p.Add(center + along * 0.2f + side * 0.42f);
			p.Add(center - along * 0.18f + side * 0.47f + vector);
			for (int i = 0; i < 6; i++)
			{
				uv.Add(new Vector2(hue, (i == 0 || i == 3) ? 0.28f : 0.76f));
			}
			for (int j = 0; j < 6; j++)
			{
				p.Add(p[count + j]);
				uv.Add(uv[count + j]);
			}
			int[] array = new int[12]
			{
				0, 1, 5, 1, 2, 5, 2, 4, 5, 2,
				3, 4
			};
			for (int k = 0; k < array.Length; k += 3)
			{
				triangles.Add(count + array[k]);
				triangles.Add(count + array[k + 1]);
				triangles.Add(count + array[k + 2]);
				triangles.Add(count + 6 + array[k]);
				triangles.Add(count + 6 + array[k + 2]);
				triangles.Add(count + 6 + array[k + 1]);
			}
		}

		public void Spray(Vector3 stem, Vector3 tip, Vector3 side)
		{
			int count = p.Count;
			p.Add(stem - side);
			p.Add(stem + side);
			p.Add(tip - side);
			p.Add(tip + side);
			uv.AddRange(new Vector2[4]
			{
				Vector2.zero,
				Vector2.right,
				Vector2.up,
				Vector2.one
			});
			triangles.AddRange(new int[6]
			{
				count,
				count + 2,
				count + 1,
				count + 1,
				count + 2,
				count + 3
			});
		}
	}

	private sealed class TreeForm
	{
		public Mesh wood;

		public Mesh foliage;

		public float trunkRadius;

		public float trunkHeight;
	}

	private static readonly TreeForm[] forms = new TreeForm[10];

	private static Material wood;

	private static Material pine;

	private static Material leaves;

	private static Material leafGeometry;

	private static Texture2D ground;

	private static readonly TreeForm[] tallForms = new TreeForm[10];

	private static readonly TreeForm[] otherForms = new TreeForm[10];

	private static readonly Material[] speciesMaterials = new Material[10];

	private static Material birchWood;

	private static readonly string[] speciesNames = new string[10] { "Broad oak", "Woodland spruce", "Silver birch", "Tall Scots pine", "Columnar poplar", "Mountain spruce", "Silver fir", "Rocky ridge pine", "Larch", "Alpine fir" };

	private static readonly float[] speciesHeights = new float[10] { 12.4f, 14f, 13.4f, 16.1f, 15.2f, 13.4f, 15.2f, 15.8f, 12.3f, 11.4f };

	private static readonly float[] speciesStarts = new float[10] { 0.31f, 0.15f, 0.4f, 0.53f, 0.3f, 0.15f, 0.18f, 0.52f, 0.27f, 0.12f };

	private static readonly float[] speciesWidths = new float[10] { 3.4f, 2.5f, 2.25f, 2.8f, 1.65f, 2.4f, 1.65f, 2.8f, 2.4f, 1.9f };

	private static Texture2D photoGrass;

	private static Texture2D photoFloor;

	private static Texture2D photoGrassNormal;

	private static Texture2D photoFloorNormal;

	private static readonly Texture2D[] photoMacro = new Texture2D[8];

	private static Material terrainMaterial;

	private static Renderer waterRenderer;

	private static Material waterMaterial;

	private static Bounds originalWaterBounds;

	private static Color daylightWater;

	private static Color daylightGround;

	private static float lastGroundPhase = -1f;

	private static Texture2D floorColor;

	private static Texture2D forestTile;

	private static readonly Texture2D[] biomeTiles = new Texture2D[8];

	private static readonly string[] biomeNames = new string[8] { "Forest", "Hills grass", "Arena compacted soil", "Desert dunes", "Snow drifts", "Canyon sandstone", "Islands grass and sand", "Mountain scree" };

	private static Texture2D waterTile;

	private static Texture2D gravel;

	private static Texture2D waterNormals;

	private static bool Photographic
	{
		get
		{
			if (!FieldCinematography.LegacyLight)
			{
				return !FieldTerrainVegetation.Disabled;
			}
			return false;
		}
	}

	public static Texture2D Texture(string file)
	{
		using Stream stream = typeof(FieldForest).Assembly.GetManifestResourceStream(file);
		using BinaryReader binaryReader = new BinaryReader(stream);
		Texture2D obj = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
		{
			name = file,
			anisoLevel = 4,
			filterMode = FilterMode.Trilinear
		};
		obj.LoadImage(binaryReader.ReadBytes((int)stream.Length), markNonReadable: true);
		return obj;
	}

	private static Material Finish(string name, string file, bool cutout)
	{
		bool flag = false;
		Shader shader = Shader.Find(cutout ? "Sprites/Default" : "Standard");
		Material material = new Material(shader ? shader : GameBootstrap.LineShader())
		{
			name = "Field572/" + name,
			enableInstancing = true
		};
		Texture2D value = (Texture2D)(material.mainTexture = Texture(file));
		if (material.HasProperty("_BaseMap"))
		{
			material.SetTexture("_BaseMap", value);
		}
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", cutout ? 0.08f : 0.2f);
		}
		if (material.HasProperty("_Smoothness"))
		{
			material.SetFloat("_Smoothness", cutout ? 0.08f : 0.2f);
		}
		if (cutout)
		{
			if (flag)
			{
				material.SetOverrideTag("RenderType", "TransparentCutout");
				if (material.HasProperty("_Mode"))
				{
					material.SetFloat("_Mode", 1f);
				}
				if (material.HasProperty("_Surface"))
				{
					material.SetFloat("_Surface", 0f);
				}
				if (material.HasProperty("_AlphaClip"))
				{
					material.SetFloat("_AlphaClip", 1f);
				}
				if (material.HasProperty("_Cutoff"))
				{
					material.SetFloat("_Cutoff", 0.34f);
				}
				if (material.HasProperty("_SrcBlend"))
				{
					material.SetFloat("_SrcBlend", 1f);
				}
				if (material.HasProperty("_DstBlend"))
				{
					material.SetFloat("_DstBlend", 0f);
				}
				if (material.HasProperty("_ZWrite"))
				{
					material.SetFloat("_ZWrite", 1f);
				}
				material.EnableKeyword("_ALPHATEST_ON");
				material.DisableKeyword("_ALPHABLEND_ON");
				material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
				material.renderQueue = 2450;
			}
			else
			{
				material.renderQueue = 2950;
			}
		}
		return material;
	}

	private static Material LeafMaterial()
	{
		if ((bool)leafGeometry)
		{
			return leafGeometry;
		}
		leafGeometry = new Material(Shader.Find("Standard"))
		{
			name = "Field572/Lit individual leaves",
			enableInstancing = true
		};
		Texture2D texture2D = new Texture2D(64, 16, TextureFormat.RGB24, mipChain: true)
		{
			name = "Leaf tones",
			wrapMode = TextureWrapMode.Clamp
		};
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 16; j++)
			{
				float t = Mathf.PerlinNoise((float)i * 0.18f, 4.5f);
				Color color = Color.Lerp(new Color(0.2f, 0.32f, 0.09f), new Color(0.37f, 0.49f, 0.16f), t);
				texture2D.SetPixel(i, j, color * Mathf.Lerp(0.78f, 1.17f, (float)j / 15f));
			}
		}
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		leafGeometry.mainTexture = texture2D;
		leafGeometry.SetFloat("_Glossiness", 0.08f);
		return leafGeometry;
	}

	public static void LightFoliage(float night)
	{
		if (!pine)
		{
			return;
		}
		Color color = (DayNight.Thermal ? new Color(0.31f, 0.48f, 0.36f) : Color.Lerp(new Color(1f, 0.99f, 0.94f), new Color(0.12f, 0.17f, 0.28f), night));
		pine.color = (Photographic ? (color * new Color(0.68f, 1.13f, 0.75f)) : color);
		leaves.color = color;
		if ((bool)leafGeometry)
		{
			leafGeometry.color = (DayNight.Thermal ? new Color(0.31f, 0.48f, 0.36f) : Color.white);
		}
		for (int i = 0; i < speciesMaterials.Length; i++)
		{
			if ((bool)speciesMaterials[i])
			{
				speciesMaterials[i].color = (Needles(i) ? color : (DayNight.Thermal ? new Color(0.31f, 0.48f, 0.36f) : Color.white)) * SpeciesTint(i);
			}
		}
	}

	private static TreeForm Make(int variant, bool spruce)
	{
		Geometry geometry = new Geometry();
		Geometry geometry2 = new Geometry();
		System.Random random = new System.Random(901 + variant * 17 + (spruce ? 87 : 0));
		float num = (spruce ? 7.8f : 6.5f) + (float)variant * 0.27f;
		Vector3 vector = new Vector3(0.19f, num, -0.13f);
		Vector3 vector2 = new Vector3((float)random.NextDouble() * 0.32f - 0.16f, num * 0.42f, (float)random.NextDouble() * 0.32f - 0.16f);
		geometry.Limb(Vector3.zero, vector2, 0.25f, 0.145f);
		geometry.Limb(vector2, vector, 0.145f, 0.016f);
		for (int i = 0; i < 5; i++)
		{
			float f = (float)i * 2.4f;
			Vector3 end = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 0.48f;
			geometry.Limb(vector2 * 0.13f, end, 0.13f, 0.035f);
		}
		int num2 = (spruce ? 9 : 6);
		for (int j = 0; j < num2; j++)
		{
			float num3 = (float)j / (float)num2;
			float num4 = (spruce ? (0.17f + 0.78f * num3) : (0.25f + 0.62f * num3));
			int num5 = (spruce ? 6 : 4);
			for (int k = 0; k < num5; k++)
			{
				float f2 = (float)k / (float)num5 * 2f * MathF.PI + (float)j * 2.4f + (float)random.NextDouble() * 0.35f;
				Vector3 vector3 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
				Vector3 vector4 = new Vector3(0f - vector3.z, 0f, vector3.x);
				float num6 = (spruce ? (2.1f * (1f - num3) + 0.3f) : (1.25f + Mathf.Sin(num3 * MathF.PI) * 1.25f)) * (0.84f + 0.3f * (float)random.NextDouble());
				num4 = Mathf.Clamp01(num4 + ((float)random.NextDouble() - 0.5f) * 0.035f);
				Vector3 vector5 = ((num4 < 0.42f) ? Vector3.Lerp(Vector3.zero, vector2, num4 / 0.42f) : Vector3.Lerp(vector2, vector, (num4 - 0.42f) / 0.58f));
				Vector3 vector6 = vector5 + vector3 * num6 + Vector3.up * (spruce ? (-0.1f) : 0.9f);
				Vector3 vector7 = Vector3.Lerp(vector5, vector6, 0.52f) + Vector3.up * (spruce ? (-0.19f) : 0.25f);
				bool flag = spruce && !FieldCinematography.LegacyLight;
				geometry.Limb(vector5, vector7, flag ? 0.043f : (spruce ? 0.058f : 0.1f), flag ? 0.026f : 0.045f);
				geometry.Limb(vector7, vector6, flag ? 0.026f : 0.045f, 0.012f);
				float num7 = (float)((k % 2 == 0) ? 1 : (-1)) * (0.5f + 0.45f * (float)random.NextDouble());
				Vector3 vector8 = vector6 + vector4 * num7 + Vector3.up * (spruce ? (-0.2f) : 0.5f);
				geometry.Limb(vector7, vector8, 0.035f, 0.008f);
				if (!Photographic || spruce)
				{
					geometry2.Spray(vector7, vector8 + vector3 * 0.4f, vector4 * 0.55f + Vector3.up * 0.15f);
				}
				Vector3 vector9 = Vector3.Lerp(vector5, vector6, 0.16f);
				Vector3 vector10 = vector6 + vector3 * (spruce ? 0.45f : 0.7f) + Vector3.up * (spruce ? 0.24f : 0.95f);
				if (Photographic && !spruce)
				{
					for (int l = 0; l < 7; l++)
					{
						float f3 = (float)l * 2.399f;
						Vector3 vector11 = vector4 * Mathf.Cos(f3) + Vector3.up * Mathf.Sin(f3);
						Vector3 vector12 = Vector3.Lerp(vector7, vector6, 0.14f + 0.14f * (float)l);
						Vector3 vector13 = vector12 + vector3 * 0.42f + vector11 * (0.42f + 0.23f * (float)random.NextDouble()) + Vector3.up * 0.19f;
						geometry.Limb(vector12, vector13, 0.012f, 0.004f);
						for (int m = 0; m < 22; m++)
						{
							float f4 = (float)random.NextDouble() * 6.283f;
							float num8 = Mathf.Sqrt((float)random.NextDouble()) * 0.52f;
							Vector3 vector14 = new Vector3(Mathf.Cos(f4) * num8, ((float)random.NextDouble() - 0.5f) * 0.7f, Mathf.Sin(f4) * num8);
							Vector3 normalized = new Vector3(Mathf.Cos(f4), ((float)random.NextDouble() - 0.5f) * 0.7f, Mathf.Sin(f4)).normalized;
							Vector3 side = Vector3.Cross(normalized, Vector3.up).normalized + Vector3.up * ((float)random.NextDouble() - 0.5f) * 0.8f;
							geometry2.Leaf(vector13 + vector14, normalized, side, 0.18f + 0.16f * (float)random.NextDouble(), 0.1f + 0.09f * (float)random.NextDouble(), (float)random.NextDouble());
						}
					}
				}
				else
				{
					geometry2.Spray(vector9, vector10, vector4 * (spruce ? 0.8f : 1.12f));
				}
				if (!Photographic || spruce)
				{
					geometry2.Spray(vector9 + Vector3.up * 0.09f, vector10 + Vector3.up * 0.3f, (vector4 * 0.55f + Vector3.up * 0.65f) * (spruce ? 0.92f : 1.1f));
				}
				if (flag)
				{
					Vector3 stem = Vector3.Lerp(vector5, vector6, 0.3f) + Vector3.up * 0.12f;
					Vector3 tip = Vector3.Lerp(vector7, vector6, 0.68f) + vector4 * (0.32f * num6) + Vector3.up * 0.28f;
					Vector3 tip2 = Vector3.Lerp(vector7, vector6, 0.78f) - vector4 * (0.31f * num6) - Vector3.up * 0.12f;
					geometry2.Spray(stem, tip, vector4 * 0.28f + Vector3.up * 0.57f);
					geometry2.Spray(stem, tip2, -vector4 * 0.46f + Vector3.up * 0.44f);
					if (Photographic)
					{
						Vector3 vector15 = Vector3.Lerp(vector7, vector6, 0.45f);
						Vector3 vector16 = Vector3.Lerp(vector7, vector6, 0.79f);
						geometry2.Spray(vector15, vector15 + vector3 * 0.34f + vector4 * 0.42f + Vector3.up * 0.46f, vector4 * 0.26f + Vector3.up * 0.23f);
						geometry2.Spray(vector16, vector16 + vector3 * 0.37f - vector4 * 0.36f + Vector3.up * 0.27f, -vector4 * 0.27f + Vector3.up * 0.35f);
					}
				}
			}
		}
		return new TreeForm
		{
			wood = geometry.Finish("Trunk and branches"),
			foliage = geometry2.Finish("Field canopy"),
			trunkRadius = 0.25f,
			trunkHeight = num
		};
	}

	private static MeshRenderer Place(Transform root, Mesh mesh, Material material, float size, string objectName = null)
	{
		GameObject gameObject = new GameObject(objectName ?? mesh.name);
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localScale = Vector3.one * size;
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		if (!FieldCinematography.LegacyLight && mesh.name == "Field canopy")
		{
			meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			if (material.renderQueue == 2450 || material == leafGeometry)
			{
				meshRenderer.shadowCastingMode = ShadowCastingMode.On;
				meshRenderer.receiveShadows = true;
			}
		}
		return meshRenderer;
	}

	private static bool Needles(int species)
	{
		if (species != 1 && species != 3)
		{
			return species >= 5;
		}
		return true;
	}

	private static Color SpeciesTint(int species)
	{
		return species switch
		{
			0 => new Color(0.84f, 0.92f, 0.68f), 
			1 => new Color(0.68f, 1.13f, 0.75f), 
			2 => new Color(1.02f, 1.13f, 0.83f), 
			3 => new Color(0.78f, 1.02f, 0.83f), 
			4 => new Color(0.76f, 1f, 0.92f), 
			5 => new Color(0.71f, 1.05f, 0.85f), 
			6 => new Color(0.61f, 0.95f, 0.78f), 
			7 => new Color(0.81f, 1.02f, 0.89f), 
			8 => new Color(0.96f, 1.14f, 0.71f), 
			_ => new Color(0.64f, 0.97f, 0.85f), 
		};
	}

	private static Material SpeciesMaterial(int species)
	{
		if ((bool)speciesMaterials[species])
		{
			return speciesMaterials[species];
		}
		Material material = new Material(Needles(species) ? pine : LeafMaterial())
		{
			name = "Field572/" + speciesNames[species] + " foliage",
			enableInstancing = true
		};
		material.color = SpeciesTint(species);
		speciesMaterials[species] = material;
		return material;
	}

	private static Material BirchMaterial()
	{
		if ((bool)birchWood)
		{
			return birchWood;
		}
		birchWood = new Material(wood)
		{
			name = "Field572/Silver birch bark",
			enableInstancing = true,
			color = Color.white
		};
		Texture2D texture2D = new Texture2D(64, 128, TextureFormat.RGB24, mipChain: true)
		{
			name = "Original pale bark with dark lenticels",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 4
		};
		Color32[] array = new Color32[8192];
		System.Random random = new System.Random(7079);
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = 0.69f + 0.19f * Mathf.PerlinNoise((float)j * 0.27f, (float)i * 0.09f) + 0.07f * (float)random.NextDouble();
				array[i * 64 + j] = new Color(num, num * 0.96f, num * 0.88f);
			}
		}
		for (int k = 0; k < 86; k++)
		{
			int num2 = random.Next(64);
			int num3 = random.Next(128);
			int num4 = 2 + random.Next(9);
			int num5 = 1 + random.Next(2);
			for (int l = 0; l < num5; l++)
			{
				for (int m = 0; m < num4; m++)
				{
					int num6 = (num3 + l) % 128 * 64 + (num2 + m) % 64;
					array[num6] = Color.Lerp((Color)array[num6], new Color(0.19f, 0.17f, 0.14f), 0.72f);
				}
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		birchWood.mainTexture = texture2D;
		if (birchWood.HasProperty("_BaseMap"))
		{
			birchWood.SetTexture("_BaseMap", texture2D);
		}
		return birchWood;
	}

	private static TreeForm MakeTall(int species)
	{
		Geometry geometry = new Geometry();
		Geometry geometry2 = new Geometry();
		System.Random random = new System.Random(12721 + species * 1193);
		bool flag = Needles(species);
		bool flag2 = species == 3 || species == 7;
		float num = speciesHeights[species];
		float a = speciesStarts[species];
		float num2 = speciesWidths[species];
		float num3 = species switch
		{
			4 => 0.24f, 
			2 => 0.2f, 
			0 => 0.34f, 
			_ => 0.28f, 
		};
		Vector3 vector = new Vector3(((float)random.NextDouble() - 0.5f) * 0.36f, num * 0.38f, ((float)random.NextDouble() - 0.5f) * 0.36f);
		Vector3 vector2 = new Vector3(((float)random.NextDouble() - 0.5f) * 0.62f, num * 0.72f, ((float)random.NextDouble() - 0.5f) * 0.62f);
		Vector3 vector3 = new Vector3(((float)random.NextDouble() - 0.5f) * 0.68f, num, ((float)random.NextDouble() - 0.5f) * 0.68f);
		geometry.Limb(Vector3.zero, vector, num3, num3 * 0.58f);
		geometry.Limb(vector, vector2, num3 * 0.58f, num3 * 0.27f);
		geometry.Limb(vector2, vector3, num3 * 0.27f, 0.012f);
		for (int i = 0; i < 5; i++)
		{
			float f = (float)i * 2.4f;
			Vector3 end = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num3 * 1.8f;
			geometry.Limb(vector * 0.1f, end, num3 * 0.51f, 0.025f);
		}
		int num4 = (flag ? 9 : 5);
		int num5 = (flag ? 5 : 5);
		for (int j = 0; j < num4; j++)
		{
			float num6 = (float)j / (float)(num4 - 1);
			float num7 = Mathf.Lerp(a, 0.94f, num6);
			float num8 = ((flag && !flag2) ? Mathf.Lerp(1f, 0.11f, Mathf.Pow(num6, 0.78f)) : Mathf.Max(0.15f, Mathf.Pow(Mathf.Sin(MathF.PI * Mathf.Lerp(0.12f, 0.94f, num6)), flag2 ? 0.59f : 0.72f)));
			if (species == 4)
			{
				num8 *= Mathf.Lerp(0.72f, 1.05f, 1f - num6);
			}
			for (int k = 0; k < num5; k++)
			{
				float num9 = Mathf.Clamp01(num7 + ((float)random.NextDouble() - 0.5f) * 0.045f);
				Vector3 vector4 = ((num9 < 0.38f) ? Vector3.Lerp(Vector3.zero, vector, num9 / 0.38f) : ((num9 < 0.72f) ? Vector3.Lerp(vector, vector2, (num9 - 0.38f) / 0.34f) : Vector3.Lerp(vector2, vector3, (num9 - 0.72f) / 0.28f)));
				float f2 = (float)(k * 2) * MathF.PI / (float)num5 + (float)j * 2.399f + (float)random.NextDouble() * 0.32f;
				Vector3 vector5 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
				Vector3 vector6 = new Vector3(0f - vector5.z, 0f, vector5.x);
				float num10 = num2 * num8 * (0.83f + 0.34f * (float)random.NextDouble());
				float num11 = ((!flag) ? (species switch
				{
					2 => 0.82f, 
					4 => 1.25f, 
					_ => 0.45f, 
				}) : (flag2 ? 0.56f : ((species == 8) ? 0.28f : (-0.11f))));
				Vector3 vector7 = vector4 + vector5 * num10 + Vector3.up * num11;
				Vector3 vector8 = Vector3.Lerp(vector4, vector7, 0.48f) + Vector3.up * (flag ? (-0.13f) : 0.27f);
				geometry.Limb(vector4, vector8, flag ? 0.052f : 0.11f, flag ? 0.03f : 0.056f);
				geometry.Limb(vector8, vector7, flag ? 0.03f : 0.056f, 0.009f);
				if (flag)
				{
					float num12 = 0.6f + 0.3f * num8;
					geometry2.Spray(Vector3.Lerp(vector4, vector7, 0.18f), vector7 + vector5 * 0.48f + Vector3.up * 0.16f, vector6 * num12);
					geometry2.Spray(vector8, vector7 + vector5 * 0.35f + Vector3.up * 0.42f, vector6 * 0.45f + Vector3.up * 0.61f);
					geometry2.Spray(Vector3.Lerp(vector4, vector8, 0.68f), vector7 + vector5 * 0.27f + Vector3.up * 0.23f, vector6 * 0.58f - Vector3.up * 0.37f);
					for (int l = 0; l < 3; l++)
					{
						float t = 0.38f + (float)l * 0.22f;
						Vector3 vector9 = Vector3.Lerp(vector4, vector7, t);
						float num13 = ((l % 2 == 0) ? 1 : (-1));
						Vector3 vector10 = vector9 + vector5 * 0.45f + vector6 * num13 * (0.37f + num8 * 0.35f) + Vector3.up * ((species == 6) ? 0.08f : 0.33f);
						geometry.Limb(vector9, vector10, 0.022f, 0.005f);
						geometry2.Spray(vector9, vector10, vector6 * num13 * 0.25f + Vector3.up * 0.23f);
					}
					continue;
				}
				for (int m = 0; m < 5; m++)
				{
					float f3 = (float)m * 2.399f;
					Vector3 vector11 = vector6 * Mathf.Cos(f3) + Vector3.up * Mathf.Sin(f3);
					Vector3 vector12 = Vector3.Lerp(vector8, vector7, 0.13f + (float)m * 0.19f);
					float num14 = species switch
					{
						2 => 0.63f, 
						0 => 0.86f, 
						_ => 0.57f, 
					};
					Vector3 vector13 = vector12 + vector5 * 0.41f + vector11 * num14 + Vector3.up * 0.22f;
					geometry.Limb(vector12, vector13, 0.013f, 0.004f);
					for (int n = 0; n < 27; n++)
					{
						float f4 = (float)random.NextDouble() * 6.283f;
						float num15 = Mathf.Sqrt((float)random.NextDouble()) * num14;
						Vector3 vector14 = new Vector3(Mathf.Cos(f4) * num15, ((float)random.NextDouble() - 0.5f) * num14 * 1.38f, Mathf.Sin(f4) * num15);
						Vector3 normalized = new Vector3(Mathf.Cos(f4), ((float)random.NextDouble() - 0.5f) * 0.86f, Mathf.Sin(f4)).normalized;
						Vector3 side = Vector3.Cross(normalized, Vector3.up).normalized + Vector3.up * ((float)random.NextDouble() - 0.5f) * 0.58f;
						float length = ((species == 0) ? 0.23f : 0.17f) + 0.14f * (float)random.NextDouble();
						geometry2.SmallLeaf(vector13 + vector14, normalized, side, length, 0.1f + 0.09f * (float)random.NextDouble(), (float)random.NextDouble());
					}
				}
			}
		}
		return new TreeForm
		{
			wood = geometry.Finish("Field canopy"),
			foliage = geometry2.Finish("Field canopy"),
			trunkRadius = num3,
			trunkHeight = num
		};
	}

	private static TreeForm MakeOther(int style, int variant)
	{
		Geometry geometry = new Geometry();
		Geometry geometry2 = new Geometry();
		System.Random random = new System.Random(31171 + style * 701 + variant * 321);
		bool flag = style == 4;
		float num = (flag ? (8.8f + (float)variant * 0.91f) : (6.4f + (float)variant * 0.75f));
		Vector3 vector = new Vector3(((float)random.NextDouble() - 0.3f) * 0.82f, num * 0.4f, ((float)random.NextDouble() - 0.5f) * 0.6f);
		Vector3 vector2 = new Vector3(((float)random.NextDouble() - 0.3f) * 1.3f, num * 0.76f, ((float)random.NextDouble() - 0.5f) * 0.64f);
		Vector3 vector3 = new Vector3(vector2.x * 1.3f, num, vector2.z * 1.3f);
		geometry.Limb(Vector3.zero, vector, flag ? 0.25f : 0.27f, flag ? 0.19f : 0.18f);
		geometry.Limb(vector, vector2, flag ? 0.19f : 0.18f, flag ? 0.16f : 0.08f);
		geometry.Limb(vector2, vector3, flag ? 0.16f : 0.08f, flag ? 0.12f : 0.014f);
		if (flag)
		{
			int num2 = 9 + variant;
			for (int i = 0; i < num2; i++)
			{
				float f = (float)i * 2.399f + (float)random.NextDouble() * 0.35f;
				Vector3 vector4 = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
				Vector3 vector5 = new Vector3(0f - vector4.z, 0f, vector4.x);
				float num3 = 2.4f + (float)variant * 0.12f + (float)random.NextDouble() * 0.8f;
				Vector3 start = vector3;
				for (int j = 1; j <= 8; j++)
				{
					float num4 = (float)j / 8f;
					Vector3 vector6 = vector3 + vector4 * (num4 * num3) + Vector3.up * (0.78f * Mathf.Sin(num4 * MathF.PI) - num4 * num4 * 0.78f);
					geometry.Limb(start, vector6, 0.027f * (1.15f - num4), 0.017f * (1.15f - num4));
					start = vector6;
					float num5 = (0.55f + 0.44f * Mathf.Sin(MathF.PI * num4)) * (1.05f - num4 * 0.46f);
					for (int k = -1; k <= 1; k += 2)
					{
						Vector3 normalized = (vector5 * k * 0.83f + vector4 * 0.55f + Vector3.down * 0.18f).normalized;
						Vector3 normalized2 = Vector3.Cross(Vector3.up, normalized).normalized;
						geometry2.Leaf(vector6 + normalized * num5 * 0.37f, normalized, normalized2, num5 * 1.45f, 0.15f + 0.08f * (1f - num4), (float)random.NextDouble());
					}
				}
			}
		}
		else
		{
			int num6 = 4 + variant % 3;
			for (int l = 0; l < num6; l++)
			{
				float f2 = (float)l * 2.399f + (float)variant * 0.6f;
				Vector3 vector7 = new Vector3(Mathf.Cos(f2), 0f, Mathf.Sin(f2));
				float value = 0.4f + (float)l * 0.075f;
				Vector3 vector8 = Vector3.Lerp(vector, vector2, Mathf.InverseLerp(0.4f, 0.76f, value));
				Vector3 vector9 = vector8 + vector7 * (0.6f + (float)random.NextDouble() * 0.5f) + Vector3.up * 0.48f;
				Vector3 end = vector9 + vector7 * (0.42f + (float)random.NextDouble() * 0.5f) + Vector3.up * (0.52f + (float)random.NextDouble() * 0.6f);
				geometry.Limb(vector8, vector9, 0.088f, 0.045f);
				geometry.Limb(vector9, end, 0.045f, 0.009f);
			}
		}
		return new TreeForm
		{
			wood = geometry.Finish("Field canopy"),
			foliage = (flag ? geometry2.Finish("Field canopy") : null),
			trunkRadius = (flag ? 0.25f : 0.27f),
			trunkHeight = num
		};
	}

	private static void EnsureMaterials()
	{
		if (!wood)
		{
			wood = Finish("Bark", Photographic ? "FieldPhotoBark.jpg" : "FieldBark.jpg", cutout: false);
			pine = Finish("Spruce", Photographic ? "FieldPhotoSpruce.png" : "FieldSpruce.png", cutout: true);
			leaves = Finish("Leaves", Photographic ? "FieldPhotoLeaves.png" : "FieldLeaves.png", cutout: true);
		}
	}

	private static float FormHeight(TreeForm form)
	{
		return Mathf.Max(form.wood ? form.wood.bounds.max.y : 0f, form.foliage ? form.foliage.bounds.max.y : 0f);
	}

	private static void MarkVisual(GameObject root, string species, float baseline, float visual, float trunkRadius, float trunkHeight)
	{
		FieldForestVisualInfo fieldForestVisualInfo = root.AddComponent<FieldForestVisualInfo>();
		fieldForestVisualInfo.Species = species;
		fieldForestVisualInfo.BaselineHeight = baseline;
		fieldForestVisualInfo.VisualHeight = visual;
		fieldForestVisualInfo.TrunkRadius = trunkRadius;
		fieldForestVisualInfo.TrunkHeight = trunkHeight;
	}

	public static void Forest(GameObject root, int seed, float scale)
	{
		Build(root, seed, scale, seed % 5 == 1 || seed % 5 == 3, coniferOnly: false);
	}

	public static void Conifer(GameObject root, int seed, float scale)
	{
		Build(root, seed, scale, spruce: true, coniferOnly: true);
	}

	private static void Build(GameObject root, int seed, float scale, bool spruce, bool coniferOnly)
	{
		EnsureMaterials();
		int num = Mathf.Abs(seed % 5);
		int num2 = (spruce ? 5 : 0) + num;
		TreeForm treeForm = forms[num2] ?? (forms[num2] = Make(num, spruce));
		if (!Photographic)
		{
			Place(root.transform, treeForm.wood, wood, scale);
			Place(root.transform, treeForm.foliage, spruce ? pine : leaves, scale);
			MarkVisual(root, spruce ? "Conifer" : "Forest tree", FormHeight(treeForm) * scale, FormHeight(treeForm) * scale, treeForm.trunkRadius * scale, treeForm.trunkHeight * scale);
			return;
		}
		int num3 = (coniferOnly ? 5 : 0) + num;
		TreeForm treeForm2 = tallForms[num3] ?? (tallForms[num3] = MakeTall(num3));
		Place(root.transform, treeForm.wood, wood, scale, "Original tree collision").enabled = false;
		Place(root.transform, treeForm2.wood, (num3 == 2) ? BirchMaterial() : wood, scale, "Visual tall trunk");
		Place(root.transform, treeForm2.foliage, SpeciesMaterial(num3), scale, "Visual crown");
		MarkVisual(root, speciesNames[num3], FormHeight(treeForm) * scale, FormHeight(treeForm2) * scale, treeForm2.trunkRadius * scale, treeForm2.trunkHeight * scale);
	}

	public static void OtherTree(GameObject root, int seed, int style)
	{
		if (!Photographic || !root || (bool)root.GetComponent<FieldForestVisualInfo>() || (style != 0 && style != 1 && style != 3 && style != 4))
		{
			return;
		}
		EnsureMaterials();
		int num = Mathf.Abs(seed % 5);
		int num2 = ((style == 4) ? 5 : 0) + num;
		float num3 = 0.1f;
		MeshRenderer[] componentsInChildren = root.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			num3 = Mathf.Max(num3, meshRenderer.bounds.max.y - root.transform.position.y);
			meshRenderer.enabled = false;
		}
		if (style == 0 || style == 1)
		{
			int num4 = ((style == 1) ? 5 : 0) + num;
			TreeForm treeForm = tallForms[num4] ?? (tallForms[num4] = MakeTall(num4));
			float num5 = 0.85f + (float)(seed * 17 % 35) * 0.01f;
			Place(root.transform, treeForm.wood, (num4 == 2) ? BirchMaterial() : wood, num5, "Visual tall trunk");
			Place(root.transform, treeForm.foliage, SpeciesMaterial(num4), num5, "Visual crown");
			MarkVisual(root, speciesNames[num4], num3, FormHeight(treeForm) * num5, treeForm.trunkRadius * num5, treeForm.trunkHeight * num5);
			return;
		}
		TreeForm treeForm2 = otherForms[num2] ?? (otherForms[num2] = MakeOther(style, num));
		float num6 = 0.85f + (float)(seed * 17 % 35) * 0.01f;
		Place(root.transform, treeForm2.wood, wood, num6, "Visual tall trunk");
		if ((bool)treeForm2.foliage)
		{
			Place(root.transform, treeForm2.foliage, SpeciesMaterial(4), num6, "Visual palm crown");
		}
		string[] array = new string[5] { "Coconut palm", "Fan palm", "Island palm", "Curved palm", "Tall palm" };
		string[] array2 = new string[5] { "Forked snag", "Weathered snag", "Silver snag", "Split snag", "Tall snag" };
		MarkVisual(root, (style == 4) ? array[num] : array2[num], num3, FormHeight(treeForm2) * num6, treeForm2.trunkRadius * num6, treeForm2.trunkHeight * num6);
	}

	private static Texture2D LinearNormal(string resource)
	{
		using Stream stream = typeof(FieldForest).Assembly.GetManifestResourceStream(resource);
		using BinaryReader binaryReader = new BinaryReader(stream);
		Texture2D obj = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear: true)
		{
			name = resource,
			anisoLevel = 8,
			filterMode = FilterMode.Trilinear,
			wrapMode = TextureWrapMode.Repeat
		};
		obj.LoadImage(binaryReader.ReadBytes((int)stream.Length), markNonReadable: true);
		return obj;
	}

	private static Texture2D MacroMask(int biome)
	{
		if ((bool)photoMacro[biome])
		{
			return photoMacro[biome];
		}
		Color32[] array = new Color32[16384];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float u = (float)j / 128f;
				float v = (float)i / 128f;
				float num = TileNoise(u, v, 5, 813);
				float num2 = TileNoise(u, v, 17, 821);
				float num3 = 0.32f + 0.34f * (0.76f * num + 0.24f * num2);
				float num4 = (num2 - 0.5f) * 0.05f;
				bool flag = biome == 0 || biome == 1;
				array[i * 128 + j] = (flag ? new Color(num3 + num4, num3 - num4 * 0.3f, num3 - num4 * 0.6f, 1f) : ((biome == 4) ? new Color(num3 - num4 * 0.4f, num3, num3 + num4 * 0.7f, 1f) : new Color(num3 + num4 * 0.6f, num3, num3 - num4 * 0.8f, 1f)));
			}
		}
		photoMacro[biome] = new Texture2D(128, 128, TextureFormat.RGB24, mipChain: true)
		{
			name = "Ground broad-scale variation",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear
		};
		photoMacro[biome].SetPixels32(array);
		photoMacro[biome].Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return photoMacro[biome];
	}

	public static void LightGround(float phase)
	{
		if (!terrainMaterial && !waterRenderer)
		{
			return;
		}
		float num = (DayNight.Thermal ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phase)));
		if (lastGroundPhase != num)
		{
			lastGroundPhase = num;
			Color color = Color.Lerp(Color.white, new Color(0.12f, 0.17f, 0.26f), num);
			if ((bool)terrainMaterial)
			{
				terrainMaterial.color = daylightGround * color;
			}
			if (!FieldCinematography.LegacyLight && (bool)waterRenderer && (bool)waterMaterial)
			{
				waterMaterial.color = daylightWater * Color.Lerp(Color.white, new Color(0.24f, 0.32f, 0.44f), num);
			}
		}
	}

	public static void Ground(GameObject terrain)
	{
		Material material = terrain.GetComponent<Renderer>().material;
		if (!ground)
		{
			ground = Texture("FieldGround.jpg");
		}
		if (!FieldCinematography.LegacyLight && (bool)ground)
		{
			ground.anisoLevel = 8;
			ground.filterMode = FilterMode.Trilinear;
		}
		material.name = "Field572/Map ground";
		Color floor = GameBootstrap.Cur.floor;
		int mapVariant = GameBootstrap.MapVariant;
		Color color = ((mapVariant != 0 && mapVariant != 1) ? Color.Lerp(Color.white, floor, 0.35f) : (FieldCinematography.LegacyLight ? new Color(0.84f, 0.89f, 0.71f) : new Color(0.76f, 0.82f, 0.77f)));
		if (!FieldCinematography.LegacyLight)
		{
			int num = Mathf.Clamp(mapVariant, 0, 7);
			float[] array = new float[8] { 12f, 10f, 7f, 16f, 10f, 14f, 12f, 9f };
			bool photographic = Photographic;
			if (photographic)
			{
				if (!photoGrass)
				{
					photoGrass = Texture("FieldPhotoGrass.jpg");
				}
				if (!photoFloor)
				{
					photoFloor = Texture("FieldPhotoForestFloor.jpg");
				}
				if (!photoGrassNormal)
				{
					photoGrassNormal = LinearNormal("FieldPhotoGrassNormal.jpg");
				}
				if (!photoFloorNormal)
				{
					photoFloorNormal = LinearNormal("FieldPhotoForestFloorNormal.jpg");
				}
				float num2;
				switch (num)
				{
				default:
					num2 = 9f;
					break;
				case 4:
					num2 = 5f;
					break;
				case 3:
				case 6:
					num2 = 6f;
					break;
				case 2:
					num2 = 4f;
					break;
				case 0:
				case 1:
					num2 = 2.7f;
					break;
				}
				array[num] = num2;
			}
			string[] array2 = new string[8] { "FieldPhotoForestFloor.jpg", "FieldPhotoGrass.jpg", "FieldPhotoConcrete.jpg", "FieldPhotoSand.jpg", "FieldPhotoSnow.jpg", "FieldMountainRock.jpg", "FieldPhotoSand.jpg", "FieldMountainRock.jpg" };
			string[] array3 = new string[8] { "FieldPhotoForestFloorNormal.jpg", "FieldPhotoGrassNormal.jpg", "FieldPhotoConcreteNormal.jpg", "FieldPhotoSandNormal.jpg", "FieldPhotoSnowNormal.jpg", "FieldMountainRockNormal.jpg", "FieldPhotoSandNormal.jpg", "FieldMountainRockNormal.jpg" };
			Texture2D texture2D = ((!photographic) ? ((num == 0) ? ForestTile() : BiomeTile(num)) : (num switch
			{
				1 => photoGrass, 
				0 => photoFloor, 
				_ => FieldPhotoMaterials.Load(array2[num]), 
			}));
			Vector3 size = terrain.GetComponent<Renderer>().bounds.size;
			Vector2 vector = new Vector2(Mathf.Max(1f, size.x / array[num]), Mathf.Max(1f, size.z / array[num]));
			material.mainTexture = texture2D;
			material.mainTextureScale = vector;
			if (material.HasProperty("_MainTex"))
			{
				material.SetTexture("_MainTex", texture2D);
				material.SetTextureScale("_MainTex", vector);
			}
			if (material.HasProperty("_BaseMap"))
			{
				material.SetTexture("_BaseMap", texture2D);
				material.SetTextureScale("_BaseMap", vector);
			}
			material.DisableKeyword("_DETAIL_MULX2");
			material.DisableKeyword("_DETAIL_SCALED");
			material.color = num switch
			{
				6 => new Color(0.57f, 0.65f, 0.72f), 
				4 => new Color(0.82f, 0.87f, 0.93f), 
				3 => new Color(0.86f, 0.91f, 0.98f), 
				0 => Color.Lerp(Color.white, color, 0.32f), 
				_ => Color.Lerp(Color.white, floor, 0.13f), 
			};
			if (material.HasProperty("_Glossiness"))
			{
				material.SetFloat("_Glossiness", (num == 4) ? 0.17f : 0.1f);
			}
			if (material.HasProperty("_Smoothness"))
			{
				material.SetFloat("_Smoothness", (num == 4) ? 0.17f : 0.1f);
			}
			if (photographic)
			{
				Color color2;
				switch (num)
				{
				default:
					color2 = new Color(0.88f, 0.62f, 0.44f);
					break;
				case 7:
					color2 = new Color(0.57f, 0.64f, 0.69f);
					break;
				case 6:
					color2 = new Color(0.76f, 0.88f, 0.73f);
					break;
				case 4:
					color2 = new Color(0.83f, 0.87f, 0.94f);
					break;
				case 3:
					color2 = new Color(0.9f, 0.79f, 0.6f);
					break;
				case 2:
					color2 = new Color(0.76f, 0.76f, 0.73f);
					break;
				case 0:
				case 1:
					color2 = new Color(0.52f, 0.7f, 0.53f);
					break;
				}
				material.color = color2;
				if (material.HasProperty("_BumpMap"))
				{
					material.SetTexture("_BumpMap", num switch
					{
						1 => photoGrassNormal, 
						0 => photoFloorNormal, 
						_ => FieldPhotoMaterials.Load(array3[num], linear: true), 
					});
					material.SetTextureScale("_BumpMap", vector);
					float value;
					switch (num)
					{
					default:
						value = 1.08f;
						break;
					case 4:
						value = 0.76f;
						break;
					case 3:
					case 6:
						value = 0.85f;
						break;
					}
					material.SetFloat("_BumpScale", value * 0.72f);
					material.EnableKeyword("_NORMALMAP");
					MeshFilter component = terrain.GetComponent<MeshFilter>();
					if ((bool)component && (bool)component.sharedMesh)
					{
						component.sharedMesh.RecalculateTangents();
					}
				}
				if (material.HasProperty("_DetailAlbedoMap"))
				{
					Texture2D texture2D2 = FieldLandscapeMacro.Build(terrain, num);
					material.SetTexture("_DetailAlbedoMap", texture2D2 ? texture2D2 : MacroMask(num));
					material.SetTextureScale("_DetailAlbedoMap", texture2D2 ? Vector2.one : new Vector2(Mathf.Max(1f, size.x / 52f), Mathf.Max(1f, size.z / 52f)));
					material.EnableKeyword("_DETAIL_MULX2");
				}
			}
			Debug.Log("FIELD TERRAIN detail map=" + mapVariant + " tile=" + texture2D.name + " repeats=" + vector.ToString() + " shader=" + material.shader.name);
		}
		else if (mapVariant == 4 || mapVariant == 3 || mapVariant == 5)
		{
			material.mainTexture = Texture2D.whiteTexture;
			material.color = Color.Lerp(floor, Color.white, (mapVariant == 4) ? 0.52f : 0.2f);
			if (material.HasProperty("_DetailAlbedoMap"))
			{
				material.SetTexture("_DetailAlbedoMap", ground);
				material.SetTextureScale("_DetailAlbedoMap", Vector2.one * 84f);
				material.EnableKeyword("_DETAIL_MULX2");
			}
		}
		else
		{
			if (!floorColor)
			{
				floorColor = Texture("FieldMeadow.jpg");
			}
			material.mainTexture = floorColor;
			material.mainTextureScale = Vector2.one;
			material.color = color;
			if (material.HasProperty("_DetailAlbedoMap"))
			{
				material.SetTexture("_DetailAlbedoMap", ground);
				material.SetTextureScale("_DetailAlbedoMap", Vector2.one * 74f);
				material.EnableKeyword("_DETAIL_MULX2");
			}
		}
		if (FieldCinematography.LegacyLight && material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.12f);
		}
		terrainMaterial = material;
		daylightGround = material.color;
		lastGroundPhase = -1f;
		LightGround(DayNight.Night01);
		FieldTerrainVegetation.Attach(terrain, mapVariant);
	}

	private static uint Hash(int x, int y, int seed)
	{
		int num = x * 374761393 + y * 668265263 + seed * 69069;
		int num2 = (num ^ (num >>> 13)) * 1274126177;
		return (uint)(num2 ^ (num2 >>> 16));
	}

	private static float Lattice(int x, int y, int scale, int seed)
	{
		x = (x % scale + scale) % scale;
		y = (y % scale + scale) % scale;
		return (float)(Hash(x, y, seed) & 0xFFFF) / 65535f;
	}

	private static float TileNoise(float u, float v, int size, int seed)
	{
		float num = u * (float)size;
		float num2 = v * (float)size;
		int num3 = Mathf.FloorToInt(num);
		int num4 = Mathf.FloorToInt(num2);
		float num5 = num - (float)num3;
		float num6 = num2 - (float)num4;
		num5 = num5 * num5 * (3f - 2f * num5);
		num6 = num6 * num6 * (3f - 2f * num6);
		return Mathf.Lerp(Mathf.Lerp(Lattice(num3, num4, size, seed), Lattice(num3 + 1, num4, size, seed), num5), Mathf.Lerp(Lattice(num3, num4 + 1, size, seed), Lattice(num3 + 1, num4 + 1, size, seed), num5), num6);
	}

	private static Texture2D ForestTile()
	{
		if ((bool)forestTile)
		{
			return forestTile;
		}
		Color32[] array = new Color32[262144];
		for (int i = 0; i < 512; i++)
		{
			for (int j = 0; j < 512; j++)
			{
				float u = (float)j / 512f;
				float v = (float)i / 512f;
				float value = TileNoise(u, v, 4, 17) * 0.52f + TileNoise(u, v, 13, 19) * 0.33f + TileNoise(u, v, 43, 23) * 0.15f;
				float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.24f, 0.65f, value));
				Color a = Color.Lerp(new Color(0.28f, 0.23f, 0.16f), new Color(0.48f, 0.41f, 0.28f), TileNoise(u, v, 32, 29));
				Color b = Color.Lerp(new Color(0.24f, 0.34f, 0.15f), new Color(0.48f, 0.52f, 0.23f), TileNoise(u, v, 27, 31));
				float num = 0.82f + 0.27f * TileNoise(u, v, 191, 32) + 0.09f * (float)(Hash(j, i, 33) & 0xFF) / 255f;
				array[i * 512 + j] = Color.Lerp(a, b, t) * num;
			}
		}
		System.Random random = new System.Random(5729);
		for (int k = 0; k < 14000; k++)
		{
			int num2 = random.Next(512);
			int num3 = random.Next(512);
			int num4 = 2 + random.Next(5);
			int num5 = random.Next(-3, 4);
			int num6 = random.Next(-3, 4);
			if (num5 == 0 && num6 == 0)
			{
				num6 = 1;
			}
			if (!(TileNoise((float)num2 / 512f, (float)num3 / 512f, 4, 17) < 0.22f) || k % 3 == 0)
			{
				Color b2 = ((k % 7 == 0) ? new Color(0.66f, 0.57f, 0.32f) : Color.Lerp(new Color(0.19f, 0.3f, 0.12f), new Color(0.57f, 0.62f, 0.31f), (float)random.NextDouble()));
				for (int l = 0; l < num4; l++)
				{
					int num7 = (num2 + num5 * l + 1024) % 512;
					int num8 = (num3 + num6 * l + 1024) % 512 * 512 + num7;
					array[num8] = Color.Lerp((Color)array[num8], b2, 0.33f + 0.38f * (float)l / (float)num4);
				}
			}
		}
		for (int m = 0; m < 350; m++)
		{
			int num9 = random.Next(512);
			int num10 = random.Next(512);
			int num11 = random.Next(2, 5);
			int num12 = random.Next(1, 4);
			for (int n = -num12; n <= num12; n++)
			{
				for (int num13 = -num11; num13 <= num11; num13++)
				{
					float num14 = (float)(num13 * num13) / (float)(num11 * num11) + (float)(n * n) / (float)(num12 * num12);
					if (!(num14 > 1f))
					{
						int num15 = (num10 + n + 512) % 512 * 512 + (num9 + num13 + 512) % 512;
						Color b3 = Color.Lerp(new Color(0.28f, 0.27f, 0.22f), new Color(0.62f, 0.6f, 0.51f), Mathf.Clamp01(0.52f - (float)n * 0.14f));
						array[num15] = Color.Lerp((Color)array[num15], b3, 0.76f * (1f - num14 * 0.5f));
					}
				}
			}
		}
		forestTile = new Texture2D(512, 512, TextureFormat.RGB24, mipChain: true)
		{
			name = "Field forest floor / close detail",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		forestTile.SetPixels32(array);
		forestTile.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return forestTile;
	}

	private static Texture2D BiomeTile(int biome)
	{
		if ((bool)biomeTiles[biome])
		{
			return biomeTiles[biome];
		}
		Color32[] array = new Color32[262144];
		int num = biome * 121 + 83;
		Color a = Color.gray;
		Color b = Color.gray;
		Color color = Color.gray;
		Color b2 = Color.gray;
		int num2 = 0;
		int num3 = 0;
		switch (biome)
		{
		case 1:
			a = new Color(0.31f, 0.34f, 0.17f);
			b = new Color(0.41f, 0.56f, 0.21f);
			color = new Color(0.42f, 0.4f, 0.32f);
			b2 = new Color(0.55f, 0.62f, 0.28f);
			num2 = 140;
			num3 = 12500;
			break;
		case 2:
			a = new Color(0.33f, 0.29f, 0.22f);
			b = new Color(0.58f, 0.51f, 0.38f);
			color = new Color(0.46f, 0.43f, 0.37f);
			b2 = new Color(0.67f, 0.61f, 0.44f);
			num2 = 1300;
			num3 = 450;
			break;
		case 3:
			a = new Color(0.34f, 0.29f, 0.22f);
			b = new Color(0.63f, 0.54f, 0.39f);
			color = new Color(0.43f, 0.35f, 0.26f);
			b2 = new Color(0.68f, 0.59f, 0.45f);
			num2 = 160;
			break;
		case 4:
			a = new Color(0.42f, 0.48f, 0.58f);
			b = new Color(0.78f, 0.83f, 0.88f);
			color = new Color(0.39f, 0.43f, 0.48f);
			b2 = new Color(0.84f, 0.87f, 0.92f);
			num2 = 220;
			break;
		case 5:
			a = new Color(0.34f, 0.18f, 0.1f);
			b = new Color(0.71f, 0.43f, 0.26f);
			color = new Color(0.56f, 0.3f, 0.19f);
			b2 = new Color(0.81f, 0.56f, 0.35f);
			num2 = 600;
			break;
		case 6:
			a = new Color(0.27f, 0.42f, 0.16f);
			b = new Color(0.82f, 0.75f, 0.49f);
			color = new Color(0.52f, 0.5f, 0.34f);
			b2 = new Color(0.59f, 0.72f, 0.26f);
			num2 = 180;
			num3 = 7000;
			break;
		case 7:
			a = new Color(0.28f, 0.3f, 0.33f);
			b = new Color(0.62f, 0.64f, 0.63f);
			color = new Color(0.45f, 0.46f, 0.44f);
			b2 = new Color(0.77f, 0.77f, 0.74f);
			num2 = 1600;
			break;
		}
		for (int i = 0; i < 512; i++)
		{
			for (int j = 0; j < 512; j++)
			{
				float num4 = (float)j / 512f;
				float num5 = (float)i / 512f;
				float num6 = TileNoise(num4, num5, 4, num);
				float num7 = TileNoise(num4, num5, 15, num + 1);
				float num8 = TileNoise(num4, num5, 77, num + 2);
				float num9 = (float)(Hash(j, i, num + 3) & 0xFF) / 255f;
				float num10 = Mathf.Clamp01(0.54f * num6 + 0.31f * num7 + 0.15f * num8);
				Color color2 = Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, num10));
				float num11 = 0.83f + 0.18f * num8 + 0.08f * num9;
				switch (biome)
				{
				case 1:
					color2 = Color.Lerp(color2, new Color(0.6f, 0.52f, 0.32f), 0.55f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 0f, num6)));
					break;
				case 3:
				{
					float t2 = 0.5f + 0.5f * Mathf.Sin(MathF.PI * 2f * (16f * num5 + 2f * num4 + 0.82f * num6 + 0.2f * num7));
					num11 *= 0.78f + 0.3f * Mathf.SmoothStep(0f, 1f, t2);
					break;
				}
				case 4:
				{
					color2 = Color.Lerp(color2, b, 0.12f);
					float t3 = 0.5f + 0.5f * Mathf.Sin(MathF.PI * 2f * (5f * num5 + num4 + 0.7f * num6));
					num11 = 0.76f + 0.205f * Mathf.SmoothStep(0f, 1f, t3) + 0.055f * num9;
					break;
				}
				case 5:
				case 7:
				{
					float f = MathF.PI * 2f * ((float)((biome == 5) ? 7 : 3) * num5 + num4 + num6 * 0.9f + num7 * 0.5f);
					num11 *= 0.88f + 0.18f * Mathf.Sin(f) * Mathf.Sin(f);
					float t = Mathf.Abs(num7 - 0.47f);
					num11 *= Mathf.Lerp(0.56f, 1f, Mathf.SmoothStep(0.012f, 0.07f, t));
					break;
				}
				case 6:
					color2 = Color.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.62f, num10)));
					break;
				}
				array[i * 512 + j] = color2 * num11;
			}
		}
		System.Random random = new System.Random(num);
		for (int k = 0; k < num3; k++)
		{
			int num12 = random.Next(512);
			int num13 = random.Next(512);
			int num14 = 2 + random.Next(5);
			int num15 = random.Next(-3, 4);
			int num16 = random.Next(-3, 4);
			if (num15 == 0 && num16 == 0)
			{
				num16 = 1;
			}
			if (biome != 6 || !(TileNoise((float)num12 / 512f, (float)num13 / 512f, 4, num) > 0.54f))
			{
				Color b3 = Color.Lerp(a, b2, (float)random.NextDouble());
				for (int l = 0; l < num14; l++)
				{
					int num17 = (num13 + num16 * l + 1024) % 512 * 512 + (num12 + num15 * l + 1024) % 512;
					array[num17] = Color.Lerp((Color)array[num17], b3, 0.3f + 0.35f * (float)l / (float)num14);
				}
			}
		}
		for (int m = 0; m < num2; m++)
		{
			int num18 = random.Next(512);
			int num19 = random.Next(512);
			int num20 = 1 + random.Next((biome == 7) ? 8 : 5);
			int num21 = 1 + random.Next((biome == 7) ? 6 : 4);
			if (biome == 4 && TileNoise((float)num18 / 512f, (float)num19 / 512f, 4, num) > 0.32f)
			{
				continue;
			}
			float num22 = 0.75f + 0.4f * (float)random.NextDouble();
			for (int n = -num21; n <= num21; n++)
			{
				for (int num23 = -num20; num23 <= num20; num23++)
				{
					float num24 = (float)(num23 * num23) / (float)(num20 * num20) + (float)(n * n) / (float)(num21 * num21);
					if (!(num24 > 1f))
					{
						int num25 = (num19 + n + 512) % 512 * 512 + (num18 + num23 + 512) % 512;
						Color b4 = Color.Lerp(color * 0.62f, color * 1.26f, Mathf.Clamp01(0.54f - (float)n / (float)(num21 * 2 + 1))) * num22;
						array[num25] = Color.Lerp((Color)array[num25], b4, 0.75f * (1f - num24 * 0.4f));
					}
				}
			}
		}
		Texture2D texture2D = new Texture2D(512, 512, TextureFormat.RGB24, mipChain: true)
		{
			name = biomeNames[biome] + " / close detail",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		biomeTiles[biome] = texture2D;
		return texture2D;
	}

	private static Texture2D RippleNormal()
	{
		if ((bool)waterNormals)
		{
			return waterNormals;
		}
		waterNormals = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true, linear: true)
		{
			name = "Water ripple normal",
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 4
		};
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num = (float)j / 256f * 6.283185f;
				float num2 = (float)i / 256f * 6.283185f;
				float x = 0.1f * Mathf.Cos(6f * num + 3f * num2) + 0.055f * Mathf.Cos(11f * num - 5f * num2) + 0.03f * Mathf.Cos(17f * num + 7f * num2);
				float y = 0.07f * Mathf.Cos(6f * num + 3f * num2) - 0.055f * Mathf.Cos(11f * num - 5f * num2) + 0.04f * Mathf.Cos(17f * num + 7f * num2);
				Vector3 normalized = new Vector3(x, y, 1f).normalized;
				waterNormals.SetPixel(j, i, new Color(normalized.x * 0.5f + 0.5f, normalized.y * 0.5f + 0.5f, normalized.z * 0.5f + 0.5f, 1f));
			}
		}
		waterNormals.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return waterNormals;
	}

	public static bool UnderWater(Vector3 p)
	{
		if (!waterRenderer)
		{
			return false;
		}
		Bounds bounds = originalWaterBounds;
		if (p.y < bounds.max.y + 0.025f && p.x >= bounds.min.x && p.x <= bounds.max.x && p.z >= bounds.min.z)
		{
			return p.z <= bounds.max.z;
		}
		return false;
	}

	public static void Water(GameObject go)
	{
		Renderer component = go.GetComponent<Renderer>();
		Material material = component.material;
		if (!waterTile)
		{
			waterTile = Texture("FieldWater.jpg");
		}
		originalWaterBounds = component.bounds;
		if (!FieldCinematography.LegacyLight)
		{
			Shader shader = Shader.Find("Sprites/Default");
			if ((bool)shader && shader.isSupported)
			{
				material.shader = shader;
				material.renderQueue = 3000;
				FieldWaterShore.Attach(go, originalWaterBounds);
			}
		}
		material.name = "Field572/Rippling water";
		material.mainTexture = waterTile;
		if (material.HasProperty("_MainTex"))
		{
			material.SetTexture("_MainTex", waterTile);
		}
		if (material.HasProperty("_BaseMap"))
		{
			material.SetTexture("_BaseMap", waterTile);
		}
		Vector3 size = originalWaterBounds.size;
		material.mainTextureScale = (go.GetComponent<FieldWaterShore>() ? Vector2.one : new Vector2(size.x / 8f, size.z / 8f));
		material.color = (FieldCinematography.LegacyLight ? new Color(0.83f, 0.93f, 0.97f) : new Color(0.62f, 0.77f, 0.82f, 0.72f));
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.9f);
		}
		if (!FieldCinematography.LegacyLight)
		{
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			waterRenderer = component;
			waterMaterial = material;
			daylightWater = material.color;
			lastGroundPhase = -1f;
			LightGround(DayNight.Night01);
			FieldWaterReflection.Attach(go);
		}
	}

	public static void Road(GameObject go)
	{
		if (!gravel)
		{
			gravel = Texture("FieldGravel.jpg");
		}
		Mesh sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
		Vector3[] vertices = sharedMesh.vertices;
		Vector2[] array = new Vector2[vertices.Length];
		for (int i = 0; i < vertices.Length; i++)
		{
			array[i] = new Vector2(vertices[i].x, vertices[i].z) * 0.38f;
		}
		sharedMesh.uv = array;
		Material sharedMaterial = go.GetComponent<Renderer>().sharedMaterial;
		sharedMaterial.name = "Field572/Gravel road";
		sharedMaterial.mainTexture = gravel;
		if (!FieldCinematography.LegacyLight && sharedMaterial.HasProperty("_BumpMap"))
		{
			sharedMaterial.SetTexture("_BumpMap", FieldPhotoMaterials.Load("FieldPhotoConcreteNormal.jpg", linear: true));
			sharedMaterial.SetFloat("_BumpScale", 0.72f);
			sharedMaterial.EnableKeyword("_NORMALMAP");
			sharedMesh.RecalculateTangents();
		}
		FieldTerrainVegetation.RegisterRoad(go);
	}

	public static void Air()
	{
		if (!RenderSettings.fog)
		{
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = new Color(0.67f, 0.73f, 0.75f);
			RenderSettings.fogDensity = 0.0017f;
			RenderSettings.fog = true;
		}
	}
}
