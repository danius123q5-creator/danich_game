using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class PlayerPrefs
{
	[Serializable]
	public class Entry
	{
		public string key;

		public string text;

		public int integer;

		public float number;

		public int kind;
	}

	[Serializable]
	public class Data
	{
		public List<Entry> entries = new List<Entry>();
	}

	private static Data data;

	private static readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();

	private static bool loaded;

	public static string ProfileDirectory { get; private set; }

	private static bool Isolated
	{
		get
		{
			if (!loaded)
			{
				loaded = true;
				string[] commandLineArgs = Environment.GetCommandLineArgs();
				for (int i = 0; i + 1 < commandLineArgs.Length; i++)
				{
					if (commandLineArgs[i] == "-ze-profile")
					{
						ProfileDirectory = Path.GetFullPath(commandLineArgs[i + 1]);
					}
				}
				if (ProfileDirectory != null)
				{
					Directory.CreateDirectory(ProfileDirectory);
					string path = Path.Combine(ProfileDirectory, "preferences.json");
					data = (File.Exists(path) ? JsonUtility.FromJson<Data>(File.ReadAllText(path)) : new Data());
					if (data == null)
					{
						data = new Data();
					}
					foreach (Entry entry in data.entries)
					{
						cache[entry.key] = entry;
					}
				}
			}
			return ProfileDirectory != null;
		}
	}

	private static Entry Find(string key)
	{
		if (!cache.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private static Entry Put(string key, int kind)
	{
		Entry entry = Find(key);
		if (entry == null)
		{
			entry = new Entry
			{
				key = key
			};
			data.entries.Add(entry);
			cache[key] = entry;
		}
		entry.kind = kind;
		return entry;
	}

	public static int GetInt(string key, int value = 0)
	{
		if (!Isolated)
		{
			return UnityEngine.PlayerPrefs.GetInt(key, value);
		}
		Entry entry = Find(key);
		if (entry == null || entry.kind != 0)
		{
			return value;
		}
		return entry.integer;
	}

	public static float GetFloat(string key, float value = 0f)
	{
		if (!Isolated)
		{
			return UnityEngine.PlayerPrefs.GetFloat(key, value);
		}
		Entry entry = Find(key);
		if (entry == null || entry.kind != 1)
		{
			return value;
		}
		return entry.number;
	}

	public static string GetString(string key, string value = "")
	{
		if (!Isolated)
		{
			return UnityEngine.PlayerPrefs.GetString(key, value);
		}
		Entry entry = Find(key);
		if (entry == null || entry.kind != 2)
		{
			return value;
		}
		return entry.text;
	}

	public static void SetInt(string key, int value)
	{
		if (Isolated)
		{
			Put(key, 0).integer = value;
		}
		else
		{
			UnityEngine.PlayerPrefs.SetInt(key, value);
		}
	}

	public static void SetFloat(string key, float value)
	{
		if (Isolated)
		{
			Put(key, 1).number = value;
		}
		else
		{
			UnityEngine.PlayerPrefs.SetFloat(key, value);
		}
	}

	public static void SetString(string key, string value)
	{
		if (Isolated)
		{
			Put(key, 2).text = value;
		}
		else
		{
			UnityEngine.PlayerPrefs.SetString(key, value);
		}
	}

	public static void DeleteKey(string key)
	{
		if (Isolated)
		{
			cache.Remove(key);
			data.entries.RemoveAll((Entry e) => e.key == key);
		}
		else
		{
			UnityEngine.PlayerPrefs.DeleteKey(key);
		}
	}

	public static void Save()
	{
		if (!Isolated)
		{
			UnityEngine.PlayerPrefs.Save();
			return;
		}
		string text = Path.Combine(ProfileDirectory, "preferences.json");
		string text2 = text + ".tmp";
		File.WriteAllText(text2, JsonUtility.ToJson(data, prettyPrint: true));
		File.Copy(text2, text, overwrite: true);
		File.Delete(text2);
	}

	public static string IsolatedDirectory()
	{
		_ = Isolated;
		return ProfileDirectory;
	}
}
