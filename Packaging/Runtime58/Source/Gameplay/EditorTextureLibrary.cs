using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class EditorTextureLibrary
{
	public sealed class Entry
	{
		public string name;

		public string category;

		public Texture2D texture;

		public Material material;
	}

	private static readonly List<Entry> entries = new List<Entry>();

	private static string[] names = new string[10] { "Бетон", "Красный кирпич", "Светлый кирпич", "Металл", "Ржавый металл", "Дерево", "Трава", "Земля", "Плитка", "Стекло" };

	private static string[] categories = new string[10] { "Камень", "Камень", "Камень", "Металл", "Металл", "Дерево", "Природа", "Природа", "Камень", "Стекло" };

	private static Color[] tones = new Color[10]
	{
		new Color(0.5f, 0.52f, 0.54f),
		new Color(0.55f, 0.22f, 0.14f),
		new Color(0.7f, 0.64f, 0.49f),
		new Color(0.3f, 0.37f, 0.42f),
		new Color(0.5f, 0.27f, 0.13f),
		new Color(0.45f, 0.29f, 0.13f),
		new Color(0.22f, 0.4f, 0.14f),
		new Color(0.3f, 0.22f, 0.13f),
		new Color(0.62f, 0.66f, 0.68f),
		new Color(0.3f, 0.7f, 0.8f, 0.35f)
	};

	public static List<Entry> All
	{
		get
		{
			Ensure();
			return entries;
		}
	}

	private static void Ensure()
	{
		if (entries.Count > 0 && entries[0].material != null)
		{
			return;
		}
		entries.Clear();
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(gameObject);
		Material sharedMaterial = gameObject.GetComponent<Renderer>().sharedMaterial;
		gameObject.SetActive(value: false);
		UnityEngine.Object.Destroy(gameObject);
		for (int i = 0; i < names.Length; i++)
		{
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
			{
				name = names[i],
				wrapMode = TextureWrapMode.Repeat,
				filterMode = FilterMode.Bilinear
			};
			Color[] array = new Color[4096];
			for (int j = 0; j < 64; j++)
			{
				for (int k = 0; k < 64; k++)
				{
					float num = (float)((k * 31 + j * 17 + k * j * 7) % 19) / 190f - 0.05f;
					float num2 = 1f + num;
					bool flag = i == 1 || i == 2;
					int num3 = k + ((flag && j / 16 % 2 == 1) ? 16 : 0);
					if (flag && (j % 16 < 2 || num3 % 32 < 2))
					{
						num2 = 0.4f;
					}
					if (i == 5)
					{
						num2 += Mathf.Sin((float)k * 0.9f + (float)j * 0.12f) * 0.12f;
					}
					if (i == 3 && (k % 16 < 1 || j % 16 < 1))
					{
						num2 = 0.6f;
					}
					if (i == 8 && (k % 32 < 2 || j % 32 < 2))
					{
						num2 = 0.35f;
					}
					Color color = tones[i] * num2;
					color.a = tones[i].a;
					array[j * 64 + k] = color;
				}
			}
			texture2D.SetPixels(array);
			texture2D.Apply();
			Material material = new Material(sharedMaterial)
			{
				name = names[i],
				mainTexture = texture2D
			};
			material.color = Color.white;
			if (i == 9)
			{
				material.SetFloat("_Mode", 3f);
				material.SetInt("_SrcBlend", 5);
				material.SetInt("_DstBlend", 10);
				material.SetInt("_ZWrite", 0);
				material.EnableKeyword("_ALPHABLEND_ON");
				material.renderQueue = 3000;
			}
			entries.Add(new Entry
			{
				name = names[i],
				category = categories[i],
				texture = texture2D,
				material = material
			});
		}
		string path = Path.Combine(UserMapFiles.DirectoryPath, "textures");
		if (Directory.Exists(path))
		{
			string[] files = Directory.GetFiles(path, "*.png");
			for (int l = 0; l < files.Length; l++)
			{
				LoadImport(files[l], sharedMaterial);
			}
		}
	}

	private static void LoadImport(string path, Material template)
	{
		if (new FileInfo(path).Length <= 16777216)
		{
			Texture2D texture2D = new Texture2D(2, 2);
			if (!texture2D.LoadImage(File.ReadAllBytes(path)))
			{
				UnityEngine.Object.Destroy(texture2D);
				return;
			}
			texture2D.wrapMode = TextureWrapMode.Repeat;
			Material material = new Material(template)
			{
				mainTexture = texture2D
			};
			material.color = Color.white;
			entries.Add(new Entry
			{
				name = "user/" + Path.GetFileName(path),
				category = "Свои",
				texture = texture2D,
				material = material
			});
		}
	}

	public static void Import(string path)
	{
		Ensure();
		if (!File.Exists(path) || new FileInfo(path).Length > 16777216)
		{
			throw new Exception("Нужен PNG/JPG до 16 МБ");
		}
		string text = Path.GetExtension(path).ToLowerInvariant();
		if (text != ".png" && text != ".jpg" && text != ".jpeg")
		{
			throw new Exception("Поддерживаются PNG и JPG");
		}
		Texture2D texture2D = new Texture2D(2, 2);
		if (!texture2D.LoadImage(File.ReadAllBytes(path)))
		{
			UnityEngine.Object.Destroy(texture2D);
			throw new Exception("Не удалось прочитать изображение");
		}
		if (texture2D.width > 4096 || texture2D.height > 4096)
		{
			UnityEngine.Object.Destroy(texture2D);
			throw new Exception("Максимальный размер 4096 × 4096");
		}
		string text2 = Path.Combine(UserMapFiles.DirectoryPath, "textures");
		Directory.CreateDirectory(text2);
		string path2 = Path.Combine(text2, Path.GetFileNameWithoutExtension(path) + ".png");
		if (File.Exists(path2))
		{
			UnityEngine.Object.Destroy(texture2D);
			throw new Exception("Текстура с таким именем уже есть");
		}
		File.WriteAllBytes(path2, texture2D.EncodeToPNG());
		UnityEngine.Object.Destroy(texture2D);
		LoadImport(path2, entries[0].material);
	}

	public static Material MaterialFor(string name)
	{
		Ensure();
		return (entries.Find((Entry e) => e.name == name) ?? entries[0]).material;
	}
}
