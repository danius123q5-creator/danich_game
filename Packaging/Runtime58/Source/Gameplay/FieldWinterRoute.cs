using System;
using System.IO;
using UnityEngine;

public static class FieldWinterRoute
{
	private static readonly int[] order = new int[9] { 0, 5, 1, 6, 2, 8, 3, 7, 4 };

	private static readonly float[] starts = new float[9] { 0f, 5000f, 10000f, 20200f, 24000f, 33000f, 41500f, 48000f, 55500f };

	private const float Fade = 850f;

	private static Texture2D snow;

	private static Texture2D ice;

	private static readonly Texture2D[,] regionTile = new Texture2D[9, 2];

	private static readonly string[] tileNames = new string[9] { "Route dune ripples", "Route canyon strata", "Route salt polygons", "Route basalt fractures", "Route foothill gravel", "Route wind-packed snow", "Route wind-packed snow", "Route wind-packed snow", "Route ice fissures" };

	private static Texture2D photoRock;

	private static Texture2D normalRock;

	private static readonly Color[] terrainGrade = new Color[9]
	{
		new Color(0.58f, 0.67f, 0.83f),
		new Color(0.61f, 0.72f, 0.79f),
		new Color(0.6f, 0.64f, 0.77f),
		new Color(0.69f, 0.87f, 1.03f),
		new Color(0.57f, 0.65f, 0.79f),
		new Color(0.72f, 0.72f, 0.76f),
		new Color(0.88f, 0.88f, 0.92f),
		new Color(0.61f, 0.63f, 0.69f),
		new Color(0.7f, 0.72f, 0.76f)
	};

	private static int Section(float z)
	{
		for (int num = starts.Length - 1; num > 0; num--)
		{
			if (z >= starts[num])
			{
				return num;
			}
		}
		return 0;
	}

	public static int Region(float z)
	{
		return order[Section(z)];
	}

	public static bool WinterChunk(int chunk)
	{
		return Region(((float)chunk + 0.5f) * 320f) >= 5;
	}

	public static bool LakeAtChunkOrigin(float origin)
	{
		return Region(origin + 160f) == 8;
	}

	public static bool HideWeatheredOutcrops(float origin)
	{
		int num = Region(origin + 160f);
		if (num != 6 && num != 7)
		{
			return num == 8;
		}
		return true;
	}

	public static float Blend(float z, out int left, out int right)
	{
		int num = Section(z);
		int num2 = ((num > 0 && z < starts[num] + 850f) ? num : (num + 1));
		if (num2 < starts.Length && Mathf.Abs(z - starts[num2]) <= 850f)
		{
			left = order[num2 - 1];
			right = order[num2];
			return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(starts[num2] - 850f, starts[num2] + 850f, z));
		}
		left = (right = order[num]);
		return 0f;
	}

	private static T[] Append<T>(T[] current, params T[] values)
	{
		int num = current.Length;
		Array.Resize(ref current, num + values.Length);
		Array.Copy(values, 0, current, num, values.Length);
		return current;
	}

	public static void Extend(ref string[] names, ref Color[] ridge, ref Color[] floor, ref Color[] haze, ref float[] scale)
	{
		names = Append(names, "Снежные равнины", "Снежные скалы", "Снежные горы", "Ледовое озеро");
		ridge = Append(ridge, new Color(0.86f, 0.91f, 0.96f), new Color(0.54f, 0.63f, 0.73f), new Color(0.9f, 0.94f, 1f), new Color(0.79f, 0.88f, 0.93f));
		floor = Append(floor, new Color(0.93f, 0.96f, 1f), new Color(0.81f, 0.88f, 0.93f), new Color(0.87f, 0.93f, 0.98f), new Color(0.52f, 0.79f, 0.88f));
		haze = Append(haze, new Color(0.77f, 0.83f, 0.89f), new Color(0.64f, 0.72f, 0.82f), new Color(0.63f, 0.75f, 0.88f), new Color(0.74f, 0.88f, 0.91f));
		scale = Append(scale, 0.16f, 1.06f, 1.75f, 0.055f);
	}

	public static float Relief(float original, float x, float z, int side)
	{
		if (x < 38f)
		{
			return original;
		}
		int left;
		int right;
		float t = Blend(z, out left, out right);
		if (!Mountain(left) && !Mountain(right) && left < 5 && right < 5)
		{
			return original;
		}
		return Mathf.Lerp(WinterHeight(left, original, x, z, side), WinterHeight(right, original, x, z, side), t);
	}

	private static bool Mountain(int region)
	{
		if (region != 1 && region != 3 && region != 4 && region != 6)
		{
			return region == 7;
		}
		return true;
	}

	private static float Fold(float x, float z, float frequency, int side)
	{
		return 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * frequency + (float)side * 13.7f, z * frequency + 37.1f) - 1f);
	}

	private static float MountainHeight(int region, float original, float x, float z, int side)
	{
		float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(55f, 155f, x));
		float num = 35f * (Mathf.PerlinNoise(z * 0.0028f + 17f, (float)side * 2.93f) - 0.5f);
		float num2 = x + num + 12f * (Mathf.PerlinNoise(z * 0.013f, (float)side * 9.1f) - 0.5f);
		float num3 = z + 25f * (Mathf.PerlinNoise(x * 0.011f + (float)side, z * 0.0047f) - 0.5f);
		float num4 = Fold(num2, num3, 0.0065f, side);
		float num5 = Fold(num2 + 47f, num3 + 81f, 0.018f, side);
		float num6 = Fold(num2 - 82f, num3 + 177f, 0.048f, side);
		float num7 = 235f + 55f * Mathf.Sin(z * 0.0061f + (float)side * 2.1f) + 25f * Mathf.Sin(z * 0.013f + (float)side);
		float a = 1f - Mathf.Clamp01(Mathf.Abs(num2 - num7) / 195f);
		float num8 = 1f - Mathf.Clamp01(Mathf.Abs(num2 - 360f - 25f * Mathf.Sin(z * 0.009f)) / 180f);
		float num9 = region switch
		{
			1 => 95, 
			3 => 125, 
			6 => 115, 
			7 => 185, 
			_ => 72, 
		};
		float num10 = Mathf.Pow(Mathf.Max(a, 0.8f * num8), 1.32f);
		float num11 = num9 * num10 * (0.23f + 0.63f * num4 * num4 + 0.19f * num5);
		num11 += num10 * (14f * num5 + 6f * num6);
		float num12 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 150f, x)) * (4f + 14f * Mathf.PerlinNoise(x * 0.016f + (float)(side * 4), z * 0.009f));
		return Mathf.Lerp(original, Mathf.Lerp(original * 0.12f + num12, num11 + num12, t), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 75f, x)));
	}

	private static float WinterHeight(int region, float h, float x, float z, int side)
	{
		if (Mountain(region))
		{
			return MountainHeight(region, h, x, z, side);
		}
		float num = Mathf.Clamp01((x - 38f) / 80f);
		switch (region)
		{
		case 5:
			return h * 0.2f + num * (1.5f + Mathf.Sin(z * 0.011f + x * 0.027f) * 1.4f);
		case 6:
			return h * 0.62f + num * 5f * Mathf.Floor(Mathf.PerlinNoise(x * 0.022f, z * 0.009f + (float)side) * 5f);
		case 7:
		{
			float num2 = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(x * 0.006f + (float)(side * 12), z * 0.0038f) - 1f);
			float num3 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(48f, 235f, x));
			return h * (0.11f + 0.48f * num3) + num3 * num2 * num2 * 145f;
		}
		case 8:
			return Mathf.Lerp(h, -0.12f, Mathf.Clamp01((x - 38f) / 6f)) + Mathf.Clamp01((x - 180f) / 95f) * 9f * Mathf.PerlinNoise(x * 0.018f, z * 0.006f);
		default:
			return h;
		}
	}

	private static int Hash(int x, int y)
	{
		int num = x * 374761393 + y * 668265263;
		return (num ^ (num >> 13)) * 1274126177;
	}

	private static Texture2D LegacyTile(bool frozen)
	{
		Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true)
		{
			name = (frozen ? "Route ice fissures" : "Route wind-packed snow"),
			wrapMode = TextureWrapMode.Repeat,
			anisoLevel = 4
		};
		Color32[] array = new Color32[16384];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = (float)(Hash(j, i) & 0xFF) / 255f;
				float num2 = Mathf.Sin(MathF.PI * 2f * ((float)i * 3f / 128f + 0.2f * Mathf.Sin(MathF.PI * 2f * (float)j / 128f)));
				float num3 = 0.92f + 0.012f * num2 + 0.047f * num;
				if (frozen)
				{
					float num4 = 10f;
					float num5 = 10f;
					for (int k = -1; k <= 1; k++)
					{
						for (int l = -1; l <= 1; l++)
						{
							int num6 = j / 32 + l;
							int num7 = i / 32 + k;
							int num8 = Hash(num6 & 3, num7 & 3);
							float num9 = (float)j / 32f - ((float)num6 + 0.15f + 0.7f * (float)(num8 & 0xFF) / 255f);
							float num10 = (float)i / 32f - ((float)num7 + 0.15f + 0.7f * (float)((num8 >> 8) & 0xFF) / 255f);
							float num11 = num9 * num9 + num10 * num10;
							if (num11 < num4)
							{
								num5 = num4;
								num4 = num11;
							}
							else
							{
								num5 = Mathf.Min(num5, num11);
							}
						}
					}
					num3 = Mathf.Lerp(0.79f + 0.035f * num, 0.96f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((num5 - num4) * 28f)));
				}
				array[i * 128 + j] = new Color(num3, num3, Mathf.Min(1f, num3 + 0.025f), 1f);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	private static float RandomValue(int x, int y, int seed)
	{
		return (float)(Hash(x + seed * 13, y - seed * 19) & 0xFFFF) / 65535f;
	}

	private static float Noise(float u, float v, int cells, int seed)
	{
		float num = u * (float)cells;
		float num2 = v * (float)cells;
		int num3 = Mathf.FloorToInt(num);
		int num4 = Mathf.FloorToInt(num2);
		float num5 = num - (float)num3;
		float num6 = num2 - (float)num4;
		num5 = num5 * num5 * (3f - 2f * num5);
		num6 = num6 * num6 * (3f - 2f * num6);
		int num7 = cells - 1;
		float a = RandomValue(num3 & num7, num4 & num7, seed);
		float b = RandomValue((num3 + 1) & num7, num4 & num7, seed);
		float a2 = RandomValue(num3 & num7, (num4 + 1) & num7, seed);
		return Mathf.Lerp(b: Mathf.Lerp(a2, RandomValue((num3 + 1) & num7, (num4 + 1) & num7, seed), num5), a: Mathf.Lerp(a, b, num5), t: num6);
	}

	private static float CellEdge(float u, float v, int cells, int seed)
	{
		float num = u * (float)cells;
		float num2 = v * (float)cells;
		int num3 = Mathf.FloorToInt(num);
		int num4 = Mathf.FloorToInt(num2);
		int num5 = cells - 1;
		float num6 = 10f;
		float num7 = 10f;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				int num8 = num3 + j;
				int num9 = num4 + i;
				int num10 = Hash((num8 & num5) + seed * 11, (num9 & num5) - seed * 17);
				float num11 = num - (float)num8 - 0.18f - 0.64f * (float)(num10 & 0xFF) / 255f;
				float num12 = num2 - (float)num9 - 0.18f - 0.64f * (float)((num10 >> 8) & 0xFF) / 255f;
				float num13 = num11 * num11 + num12 * num12;
				if (num13 < num6)
				{
					num7 = num6;
					num6 = num13;
				}
				else
				{
					num7 = Mathf.Min(num7, num13);
				}
			}
		}
		return num7 - num6;
	}

	private static Texture2D RockResource(string name, bool linear)
	{
		using Stream stream = typeof(FieldPhotoMaterials).Assembly.GetManifestResourceStream(name);
		using BinaryReader binaryReader = new BinaryReader(stream);
		Texture2D obj = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear)
		{
			name = name,
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		obj.LoadImage(binaryReader.ReadBytes((int)stream.Length), markNonReadable: false);
		return obj;
	}

	private static Texture2D MountainTile(int region)
	{
		if (!photoRock)
		{
			photoRock = RockResource("FieldMountainRock.jpg", linear: false);
		}
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGB24, mipChain: true)
		{
			name = "Photo mountain rock " + region,
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		Color32[] array = new Color32[65536];
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float u = (float)j / 256f;
				float v = (float)i / 256f;
				Color pixelBilinear = photoRock.GetPixelBilinear(u, v);
				float grayscale = pixelBilinear.grayscale;
				Color color = ((region == 1) ? (pixelBilinear * new Color(0.94f, 0.79f, 0.59f)) : Color.Lerp(pixelBilinear, new Color(grayscale * 0.91f, grayscale * 0.97f, grayscale * 1.02f), 0.78f));
				if (region == 6 || region == 7)
				{
					float value = Noise(u, v, 4, 77) * 0.51f + Noise(u, v, 16, 87) * 0.31f + Noise(u, v, 64, 97) * 0.18f;
					float num = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.41f, 0.61f, value));
					if (region == 7)
					{
						num = Mathf.Clamp01(num + 0.16f);
					}
					color = Color.Lerp(color, new Color(0.78f, 0.84f, 0.88f) * (0.88f + 0.18f * grayscale), num);
				}
				array[i * 256 + j] = color;
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	private static Texture2D RouteTile(int region, bool floor)
	{
		int num = region * 17 + (floor ? 1 : 8);
		string name = ((region == 8 && !floor) ? "Route wind-packed snow" : tileNames[region]);
		Texture2D texture2D = new Texture2D(256, 256, TextureFormat.RGBA32, mipChain: true)
		{
			name = name,
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Trilinear,
			anisoLevel = 8
		};
		Color32[] array = new Color32[65536];
		Texture2D texture2D2 = FieldPhotoMaterials.Load((region >= 5) ? "FieldPhotoSnow.jpg" : ((region == 1 || region == 3 || region == 4) ? "FieldMountainRock.jpg" : "FieldPhotoSand.jpg"));
		for (int i = 0; i < 256; i++)
		{
			for (int j = 0; j < 256; j++)
			{
				float num2 = (float)j / 256f;
				float num3 = (float)i / 256f;
				float num4 = Noise(num2, num3, 4, num);
				float num5 = Noise(num2, num3, 16, num + 5);
				float num6 = Noise(num2, num3, 64, num + 7);
				float num7 = RandomValue(j, i, num + 9);
				float value = 1f;
				float num8 = 0f;
				float num9 = MathF.PI * 2f * (num4 - 0.5f);
				switch (region)
				{
				case 0:
				{
					float num18 = Mathf.Sin(MathF.PI * 2f * (num3 * (float)(floor ? 7 : 4) + num2) + 1.9f * num9 + num5 * 3.2f);
					float num19 = (1f + num18) * 0.5f;
					value = 0.67f + 0.16f * num4 + 0.11f * num5 + 0.08f * num6 + 0.055f * num7 + 0.07f * num19 * (0.3f + 0.7f * num5);
					num8 = (1f - num5) * 0.065f;
					break;
				}
				case 1:
				{
					float num21 = Mathf.Sin(MathF.PI * 2f * (num3 * (float)(floor ? 5 : 9) + num5 * 0.44f + num4 * 0.65f));
					float num22 = Mathf.SmoothStep(0f, 1f, (num21 + 1f) * 0.5f);
					value = 0.68f + (floor ? 0.025f : 0.075f) * num22 + 0.16f * num4 + 0.095f * num5 + 0.085f * num6 + 0.035f * num7;
					num8 = 0.015f + 0.035f * (1f - num22);
					break;
				}
				case 2:
				{
					float value4 = CellEdge(num2 + 0.018f * num5, num3 + 0.018f * num4, floor ? 8 : 4, num);
					float num20 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.005f, 0.085f, value4));
					value = 0.72f + 0.2f * num20 + 0.075f * num6 + 0.025f * num7;
					num8 = 0.01f * (1f - num20);
					break;
				}
				case 3:
				{
					float value3 = CellEdge(num2, num3, floor ? 16 : 8, num);
					float num13 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.12f, value3));
					value = 0.66f + 0.19f * num13 + 0.15f * num4 + 0.075f * num6 + 0.035f * num7;
					break;
				}
				case 4:
				{
					float num12 = Mathf.SmoothStep(0.48f, 0.73f, num5 * 0.44f + num6 * 0.56f);
					value = 0.73f + 0.13f * num4 + 0.11f * num12 + 0.105f * num7;
					num8 = 0.04f + (1f - num12) * 0.045f;
					break;
				}
				case 5:
				{
					float num23 = (1f + Mathf.Sin(MathF.PI * 2f * (num3 * 6f + num2) + 0.4f * num9)) * 0.5f;
					value = 0.78f + 0.035f * num23 + 0.1f * num4 + 0.075f * num5 + 0.055f * num7;
					break;
				}
				case 6:
				{
					float num16 = (1f + Mathf.Sin(MathF.PI * 2f * num3 * (float)(floor ? 4 : 9) + num9)) * 0.5f;
					float num17 = Mathf.SmoothStep(0.26f, 0.66f, num5 * 0.45f + num4 * 0.55f + num16 * 0.13f);
					value = 0.63f + 0.29f * num17 + 0.085f * num6 + 0.05f * num7;
					num8 = (1f - num17) * 0.03f;
					break;
				}
				case 7:
				{
					float num14 = Mathf.SmoothStep(0.35f, 0.61f, num4 * 0.55f + num5 * 0.3f + num6 * 0.15f);
					float num15 = (1f + Mathf.Sin(MathF.PI * 2f * (num3 * 3f + num2 * 2f) + 0.55f * num9)) * 0.5f;
					value = 0.7f + 0.2f * num14 + 0.028f * num15 + 0.085f * num6 + 0.035f * num7;
					break;
				}
				case 8:
					if (floor)
					{
						float value2 = CellEdge(num2 + 0.025f * num5, num3 + 0.025f * num4, 4, num);
						float num10 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.002f, 0.065f, value2));
						float num11 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.002f, 0.035f, CellEdge(num2, num3, 16, num + 2)));
						value = 0.71f + 0.17f * num4 + 0.09f * num10 + 0.06f * num11 + 0.045f * num6;
					}
					else
					{
						value = 0.79f + 0.15f * num4 + 0.055f * num5 + 0.045f * num7;
					}
					break;
				}
				value = Mathf.Clamp01(value);
				bool flag = region >= 5 || region == 3;
				float r = value * (flag ? 0.97f : 1f);
				float g = value * (1f - num8 * 0.38f);
				float b = Mathf.Min(1f, value * (1f - num8) + (flag ? 0.025f : 0f));
				Color color = new Color(r, g, b, 1f);
				float grayscale = texture2D2.GetPixelBilinear(num2, num3).grayscale;
				Color color2 = region switch
				{
					7 => new Color(0.96f, 0.98f, 1f), 
					6 => new Color(0.88f, 0.94f, 1f), 
					5 => new Color(0.95f, 0.98f, 1f), 
					4 => new Color(0.95f, 0.9f, 0.78f), 
					3 => new Color(0.78f, 0.89f, 0.98f), 
					2 => new Color(1f, 0.99f, 0.93f), 
					1 => new Color(1f, 0.8f, 0.66f), 
					0 => new Color(1f, 0.95f, 0.79f), 
					_ => new Color(0.91f, 0.98f, 1f), 
				};
				array[i * 256 + j] = ((region == 8) ? (color * color2) : (color * color2 * Mathf.Lerp(0.8f, 1.08f, Mathf.Clamp01(grayscale * 1.35f))));
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		return texture2D;
	}

	public static void Paint(Renderer renderer, MaterialPropertyBlock properties, int chunk, bool floor)
	{
		int num = Region(((float)chunk + 0.5f) * 320f);
		bool legacyLight = FieldTrainForest.LegacyLight;
		bool flag = floor && num == 8;
		Texture2D texture2D = null;
		if (legacyLight)
		{
			if (num >= 5)
			{
				if (!snow)
				{
					snow = LegacyTile(frozen: false);
				}
				if (flag && !ice)
				{
					ice = LegacyTile(frozen: true);
				}
				texture2D = (flag ? ice : snow);
			}
		}
		else
		{
			int num2 = (floor ? 1 : 0);
			texture2D = regionTile[num, num2];
			if (!texture2D)
			{
				texture2D = (regionTile[num, num2] = ((!floor && Mountain(num)) ? MountainTile(num) : RouteTile(num, floor)));
			}
		}
		if ((bool)texture2D)
		{
			properties.SetTexture("_MainTex", texture2D);
			properties.SetTexture("_BaseMap", texture2D);
		}
		if (!legacyLight && !floor && Mountain(num))
		{
			FieldMountainSurface.Apply(renderer);
			properties.SetVector("_MainTex_ST", new Vector4(1f, 1f, 0f, 0f));
			properties.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
			properties.SetVector("_BumpMap_ST", new Vector4(1f, 1f, 0f, 0f));
		}
		if (!legacyLight && !floor && Mountain(num) && (bool)renderer.sharedMaterial && renderer.sharedMaterial.HasProperty("_BumpMap"))
		{
			if (!normalRock)
			{
				normalRock = RockResource("FieldMountainRockNormal.jpg", linear: true);
			}
			properties.SetTexture("_BumpMap", normalRock);
			renderer.sharedMaterial.EnableKeyword("_NORMALMAP");
		}
		if (num >= 5)
		{
			properties.SetFloat("_Glossiness", flag ? 0.85f : 0.14f);
			properties.SetFloat("_Smoothness", flag ? 0.85f : 0.14f);
			properties.SetFloat("_BumpScale", flag ? 0.04f : 0.16f);
		}
		if (!legacyLight && !floor && Mountain(num))
		{
			properties.SetFloat("_BumpScale", 0.48f);
		}
		if (!legacyLight && !flag)
		{
			Color color = properties.GetColor("_Color");
			int left;
			int right;
			float t = Blend(((float)chunk + 0.5f) * 320f, out left, out right);
			Color color2 = Color.Lerp(terrainGrade[left], terrainGrade[right], t);
			properties.SetColor("_Color", new Color(color.r * color2.r, color.g * color2.g, color.b * color2.b, color.a));
			renderer.SetPropertyBlock(properties);
			properties.SetColor("_Color", color);
		}
		else
		{
			renderer.SetPropertyBlock(properties);
		}
		FieldTrainForest.Paint(renderer, properties, chunk);
	}
}
