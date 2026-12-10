using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class TrainSaveArchive
{
	public sealed class Entry
	{
		public string Path;

		public bool Auto;

		public int Day;

		public int Distance;

		public DateTime Time;

		public bool Night;

		public bool Readable;
	}

	public static string AutosavePath => Path.Combine(SaveSystem.BaseDir, "death-train-run.json");

	public static string DirectoryPath => Path.Combine(SaveSystem.BaseDir, "saves", "death-train");

	internal static void Write(string path, string contents)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		string text = path + ".tmp";
		try
		{
			File.WriteAllText(text, contents);
			if (File.Exists(path))
			{
				File.Copy(text, path, overwrite: true);
			}
			else
			{
				File.Move(text, path);
			}
		}
		finally
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
	}

	internal static void Create(string contents)
	{
		string path = $"train-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.json";
		Write(Path.Combine(DirectoryPath, path), contents);
	}

	private static Entry ReadEntry(string path, bool auto)
	{
		Entry entry = new Entry
		{
			Path = path,
			Auto = auto,
			Time = File.GetLastWriteTime(path)
		};
		try
		{
			DeathTrainSave deathTrainSave = JsonUtility.FromJson<DeathTrainSave>(File.ReadAllText(path));
			if (deathTrainSave == null || deathTrainSave.schema < 1 || deathTrainSave.schema > 3 || deathTrainSave.resources == null || deathTrainSave.spawned == null)
			{
				return entry;
			}
			entry.Day = Mathf.Clamp((int)(deathTrainSave.elapsed / 720.0) + 1, 1, 10);
			entry.Distance = Mathf.RoundToInt(deathTrainSave.trainZ);
			entry.Night = deathTrainSave.elapsed < 7200.0 && deathTrainSave.elapsed % 720.0 >= 480.0;
			entry.Readable = true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Train save archive: " + ex.Message);
		}
		return entry;
	}

	public static List<Entry> List()
	{
		List<Entry> list = new List<Entry>();
		if (Directory.Exists(DirectoryPath))
		{
			foreach (string item in Directory.EnumerateFiles(DirectoryPath, "train-*.json"))
			{
				list.Add(ReadEntry(item, auto: false));
			}
		}
		list.Sort((Entry a, Entry b) => b.Time.CompareTo(a.Time));
		if (File.Exists(AutosavePath))
		{
			list.Insert(0, ReadEntry(AutosavePath, auto: true));
		}
		return list;
	}

	public static void Delete(Entry entry)
	{
		if (!entry.Auto)
		{
			File.Delete(entry.Path);
		}
	}
}
