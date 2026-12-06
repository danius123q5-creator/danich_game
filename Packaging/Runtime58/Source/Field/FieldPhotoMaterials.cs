using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class FieldPhotoMaterials
{
	private static readonly Dictionary<string, Texture2D> color = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, Texture2D> normals = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, Texture2D> neutral = new Dictionary<string, Texture2D>();

	public static Texture2D Load(string resource, bool linear = false)
	{
		Dictionary<string, Texture2D> dictionary = (linear ? normals : color);
		if (dictionary.TryGetValue(resource, out var value) && (bool)value)
		{
			return value;
		}
		using (Stream stream = typeof(FieldPhotoMaterials).Assembly.GetManifestResourceStream(resource))
		{
			using BinaryReader binaryReader = new BinaryReader(stream);
			value = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true, linear)
			{
				name = resource,
				anisoLevel = 8,
				filterMode = FilterMode.Trilinear,
				wrapMode = TextureWrapMode.Repeat
			};
			value.LoadImage(binaryReader.ReadBytes((int)stream.Length), markNonReadable: false);
		}
		dictionary[resource] = value;
		return value;
	}

	public static Texture2D Neutral(string resource)
	{
		if (neutral.TryGetValue(resource, out var value) && (bool)value)
		{
			return value;
		}
		Texture2D texture2D = Load(resource);
		Color32[] array = new Color32[262144];
		float num = 0f;
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				num += texture2D.GetPixelBilinear((float)j / 32f, (float)i / 32f).grayscale;
			}
		}
		num = Mathf.Max(0.05f, num / 1024f);
		for (int k = 0; k < 512; k++)
		{
			for (int l = 0; l < 512; l++)
			{
				float grayscale = texture2D.GetPixelBilinear((float)l / 512f, (float)k / 512f).grayscale;
				float num2 = Mathf.Clamp(0.79f + (grayscale / num - 1f) * 0.37f, 0.28f, 1f);
				array[k * 512 + l] = new Color(num2, num2, num2, 1f);
			}
		}
		value = new Texture2D(512, 512, TextureFormat.RGB24, mipChain: true)
		{
			name = "Field572/Photographic " + resource,
			anisoLevel = 8,
			filterMode = FilterMode.Trilinear,
			wrapMode = TextureWrapMode.Repeat
		};
		value.SetPixels32(array);
		value.Apply(updateMipmaps: true, makeNoLongerReadable: true);
		neutral[resource] = value;
		return value;
	}
}
