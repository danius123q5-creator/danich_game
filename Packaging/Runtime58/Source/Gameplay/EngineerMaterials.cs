using System.Collections.Generic;
using System.IO;
using EngineerDefense;
using UnityEngine;

public static class EngineerMaterials
{
	private sealed class Surface
	{
		public Texture2D color;

		public Texture2D normal;

		public Texture2D mask;

		public float metal;
	}

	private static Texture2D grain;

	private static Texture2D normal;

	private static readonly Dictionary<string, Surface> surfaces = new Dictionary<string, Surface>();

	public static readonly HashSet<string> BoundSurfaces = new HashSet<string>();

	private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

	private static Texture2D Read(string path, bool linear)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear);
		if (!texture2D.LoadImage(StreamingAssetFile.ReadAllBytes(path)))
		{
			throw new IOException("Invalid original surface " + path);
		}
		texture2D.name = Path.GetFileNameWithoutExtension(path);
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.anisoLevel = 8;
		return texture2D;
	}

	private static Surface Load(string kind)
	{
		if (surfaces.TryGetValue(kind, out var value))
		{
			return value;
		}
		string text = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "Materials", kind);
		value = new Surface
		{
			color = Read(text + "-albedo.png", linear: false),
			normal = Read(text + "-normal.png", linear: true),
			metal = ((kind == "aged-brass") ? 0.8f : ((kind == "oxidized-steel") ? 0.72f : 0f))
		};
		Color32[] pixels = value.normal.GetPixels32();
		for (int i = 0; i < pixels.Length; i++)
		{
			pixels[i].a = pixels[i].r;
		}
		value.normal.SetPixels32(pixels);
		value.normal.Apply();
		Texture2D texture2D = Read(text + "-roughness.png", linear: true);
		Color32[] pixels2 = texture2D.GetPixels32();
		for (int j = 0; j < pixels2.Length; j++)
		{
			pixels2[j] = new Color32((byte)(value.metal * 255f), 0, 0, (byte)(255 - pixels2[j].r));
		}
		value.mask = new Texture2D(texture2D.width, texture2D.height, TextureFormat.RGBA32, mipChain: true, linear: true)
		{
			name = kind + " metallic smoothness",
			wrapMode = TextureWrapMode.Repeat,
			anisoLevel = 8
		};
		value.mask.SetPixels32(pixels2);
		value.mask.Apply();
		Object.Destroy(texture2D);
		surfaces[kind] = value;
		return value;
	}

	private static string Kind(MeshRenderer r)
	{
		string text = r.name.ToLowerInvariant();
		Color color = r.sharedMaterial.color;
		if (text.Contains("curtain wall") || text.Contains("tower shaft") || text.Contains("concrete") || text.Contains("plinth"))
		{
			return "cast-concrete";
		}
		if (text.Contains("brass") || text.Contains("busbar") || text.Contains("terminal") || text.Contains("rivet") || text.Contains("handrail") || text.Contains("bearing cap"))
		{
			return "aged-brass";
		}
		if (!(Mathf.Max(color.r, Mathf.Max(color.g, color.b)) - Mathf.Min(color.r, Mathf.Min(color.g, color.b)) < 0.12f) && !text.Contains("steel") && !text.Contains("chassis") && !text.Contains("wheel") && !text.Contains("coupler"))
		{
			return "weathered-painted-metal-neutral";
		}
		return "oxidized-steel";
	}

	private static void Textures()
	{
		if (grain != null)
		{
			return;
		}
		grain = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true);
		normal = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true, linear: true);
		grain.name = "Original brushed paint grain";
		normal.name = "Original brushed paint micro normals";
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 128; j++)
			{
				float num = Mathf.PerlinNoise((float)j * 0.9f, (float)i * 0.13f);
				float num2 = (((j * 37 + i * 13) % 211 == 0) ? 0.3f : 0f);
				float num3 = 0.86f + num * 0.14f - num2;
				grain.SetPixel(j, i, new Color(num3, num3, num3, 1f));
				float num4 = (Mathf.PerlinNoise((float)(j + 1) * 0.9f, (float)i * 0.13f) - num) * 0.15f;
				normal.SetPixel(j, i, new Color(0.5f + num4, 0.5f, 1f, 0.5f + num4));
			}
		}
		Texture2D texture2D = grain;
		TextureWrapMode wrapMode = (normal.wrapMode = TextureWrapMode.Repeat);
		texture2D.wrapMode = wrapMode;
		Texture2D texture2D2 = grain;
		int anisoLevel = (normal.anisoLevel = 8);
		texture2D2.anisoLevel = anisoLevel;
		grain.Apply();
		normal.Apply();
	}

	public static void Apply(GameObject model)
	{
		FieldSurfaces.SurfaceRoot(model);
	}

	public static void Ground(GameObject go, bool meshUv)
	{
		FieldSurfaces.Ground(go, meshUv);
	}
}
