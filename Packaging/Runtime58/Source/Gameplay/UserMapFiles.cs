using System;
using System.IO;
using UnityEngine;

public static class UserMapFiles
{
	internal static string TestDirectory;

	public static string DirectoryPath => TestDirectory ?? Path.Combine((Application.productName == "ZombieShooterMapEditor") ? Path.Combine(Path.GetDirectoryName(Application.persistentDataPath), "My project (2)") : Application.persistentDataPath, "CustomMaps");

	public static string Save(UserMapDocument doc)
	{
		doc.Validate();
		Directory.CreateDirectory(DirectoryPath);
		string text = doc.name;
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			text = text.Replace(oldChar, '_');
		}
		text = Path.GetFileName(text).Trim();
		if (string.IsNullOrEmpty(text))
		{
			text = "map";
		}
		string text2 = Path.Combine(DirectoryPath, text + ".zsmap");
		string text3 = text2 + ".tmp";
		File.WriteAllText(text3, JsonUtility.ToJson(doc, prettyPrint: true));
		if (File.Exists(text2))
		{
			File.Replace(text3, text2, text2 + ".bak");
		}
		else
		{
			File.Move(text3, text2);
		}
		return text2;
	}

	public static UserMapDocument Load(string path)
	{
		if (new FileInfo(path).Length > 8388608)
		{
			throw new Exception("Слишком большой файл карты");
		}
		UserMapDocument obj = JsonUtility.FromJson<UserMapDocument>(File.ReadAllText(path)) ?? throw new Exception("Пустая карта");
		obj.Validate();
		return obj;
	}
}
