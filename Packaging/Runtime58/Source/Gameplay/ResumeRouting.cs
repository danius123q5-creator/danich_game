using System;
using System.IO;
using UnityEngine;

public static class ResumeRouting
{
	[Serializable]
	private sealed class Route
	{
		public int schema = 1;

		public int ordinarySlot;

		public string mode = "ordinary";
	}

	private static Route cache;

	private static string routePath;

	private static string PathName => Path.Combine(SaveSystem.BaseDir, "last-active-mode.json");

	public static bool TrainLast
	{
		get
		{
			if (Read().mode == "train")
			{
				return DeathTrain.HasSavedRun;
			}
			return false;
		}
	}

	public static bool TravelerLast => false;

	public static bool HasOrdinary
	{
		get
		{
			if (!GameRoot.HasSave)
			{
				return File.Exists(SaveSystem.GdfPath(Read().ordinarySlot));
			}
			return true;
		}
	}

	public static bool HasAny
	{
		get
		{
			if (!HasOrdinary && !DeathTrain.HasSavedRun)
			{
				return TravelerMode.HasSavedRun;
			}
			return true;
		}
	}

	public static int OrdinarySlot => Read().ordinarySlot;

	public static string Caption
	{
		get
		{
			if (TravelerLast || (!HasOrdinary && !DeathTrain.HasSavedRun && TravelerMode.HasSavedRun))
			{
				return "Продолжить · Путешественник";
			}
			if (TrainLast || (!HasOrdinary && DeathTrain.HasSavedRun))
			{
				try
				{
					DeathTrainSave deathTrainSave = JsonUtility.FromJson<DeathTrainSave>(File.ReadAllText(TrainSaveArchive.AutosavePath));
					return "Продолжить · Поезд смерти · день " + Mathf.Clamp((int)(deathTrainSave.elapsed / 720.0) + 1, 1, 10);
				}
				catch
				{
					return "Продолжить · Поезд смерти";
				}
			}
			if (!HasOrdinary)
			{
				return "Продолжить · нет сохранения";
			}
			return "Продолжить · Оборона · волна " + (PlayerPrefs.GetInt("save_wave") + 1);
		}
	}

	private static Route Read()
	{
		if (cache != null && routePath == PathName)
		{
			return cache;
		}
		routePath = PathName;
		cache = null;
		try
		{
			if (File.Exists(routePath))
			{
				cache = JsonUtility.FromJson<Route>(File.ReadAllText(routePath));
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("Resume route: " + ex.Message);
		}
		if (cache == null || cache.schema != 1 || (cache.mode != "train" && cache.mode != "ordinary" && cache.mode != "traveler"))
		{
			cache = new Route();
			DateTime dateTime = DateTime.MinValue;
			foreach (SaveSystem.SlotInfo item in SaveSystem.ListSlots())
			{
				if (item.exists)
				{
					DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(SaveSystem.GdfPath(item.slot));
					if (lastWriteTimeUtc > dateTime)
					{
						dateTime = lastWriteTimeUtc;
						cache.ordinarySlot = item.slot;
					}
				}
			}
			string autosavePath = TrainSaveArchive.AutosavePath;
			if (File.Exists(autosavePath) && File.GetLastWriteTimeUtc(autosavePath) > dateTime)
			{
				dateTime = File.GetLastWriteTimeUtc(autosavePath);
				cache.mode = "train";
			}
			string path = Path.Combine(SaveSystem.BaseDir, "traveler-run.json");
			if (File.Exists(path) && File.GetLastWriteTimeUtc(path) > dateTime)
			{
				cache.mode = "traveler";
			}
		}
		cache.ordinarySlot = Mathf.Clamp(cache.ordinarySlot, 0, 5);
		return cache;
	}

	public static void Mark(bool train)
	{
		Route route = Read();
		route.mode = (train ? "train" : "ordinary");
		if (!train)
		{
			route.ordinarySlot = SaveSystem.CurrentSlot;
		}
		Write(route);
	}

	internal static void MarkTraveler()
	{
		Route route = Read();
		route.mode = "traveler";
		Write(route);
	}

	private static void Write(Route route)
	{
		Directory.CreateDirectory(SaveSystem.BaseDir);
		string text = PathName + ".tmp";
		File.WriteAllText(text, JsonUtility.ToJson(route, prettyPrint: true));
		File.Copy(text, PathName, overwrite: true);
		File.Delete(text);
	}
}
