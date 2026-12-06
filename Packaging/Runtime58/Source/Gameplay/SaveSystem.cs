using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public static class SaveSystem
{
	public class SlotInfo
	{
		public int slot;

		public int wave;

		public bool infinite;

		public bool night;

		public string time = "";

		public bool exists;
	}

	public const int MaxSlots = 6;

	private const string Magic = "GDF";

	private static readonly CultureInfo CI = CultureInfo.InvariantCulture;

	public static int CurrentSlot = 0;

	private static bool migrated;

	public static string BaseDir
	{
		get
		{
			string text = PlayerPrefs.IsolatedDirectory();
			if (text != null)
			{
				return text;
			}
			if (Application.platform == RuntimePlatform.WebGLPlayer)
			{
				return Application.persistentDataPath;
			}
			string text2 = null;
			try
			{
				text2 = Directory.GetParent(Application.dataPath)?.FullName;
			}
			catch
			{
			}
			string text3 = text2;
			try
			{
				if (!string.IsNullOrEmpty(text2))
				{
					string path = Path.Combine(text2, "savepath.txt");
					if (File.Exists(path))
					{
						string text4 = File.ReadAllText(path).Trim();
						if (!string.IsNullOrEmpty(text4) && Path.IsPathRooted(text4) && Directory.Exists(text4))
						{
							return Path.GetFullPath(text4);
						}
					}
				}
			}
			catch
			{
			}
			if (text2 != null && File.Exists(Path.Combine(text2, "steam-release.marker")))
			{
				return Path.Combine(Application.persistentDataPath, "ZombieEngineer");
			}
			if (!string.IsNullOrEmpty(text3))
			{
				return text3;
			}
			return Application.persistentDataPath;
		}
	}

	private static string Dir
	{
		get
		{
			string text = Path.Combine(BaseDir, "saves");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			MigrateOldSaves(text);
			return text;
		}
	}

	private static void MigrateOldSaves(string newDir)
	{
		if (migrated || PlayerPrefs.IsolatedDirectory() != null)
		{
			return;
		}
		migrated = true;
		try
		{
			string path = Path.Combine(Application.persistentDataPath, "saves");
			if (!Directory.Exists(path) || string.Equals(Path.GetFullPath(path).TrimEnd('\\', '/'), Path.GetFullPath(newDir).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			string[] files = Directory.GetFiles(path);
			foreach (string text in files)
			{
				string text2 = Path.Combine(newDir, Path.GetFileName(text));
				if (!File.Exists(text2))
				{
					File.Copy(text, text2);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[gdf] migrate old saves: " + ex.Message);
		}
	}

	public static string GdfPath(int slot)
	{
		return Path.Combine(Dir, $"slot{slot}.gdf");
	}

	public static string PngPath(int slot)
	{
		return Path.Combine(Dir, $"slot{slot}.png");
	}

	public static int NextFreeSlot()
	{
		for (int i = 0; i < 6; i++)
		{
			if (!File.Exists(GdfPath(i)))
			{
				return i;
			}
		}
		return 0;
	}

	public static List<SlotInfo> ListSlots()
	{
		List<SlotInfo> list = new List<SlotInfo>();
		for (int i = 0; i < 6; i++)
		{
			list.Add(ReadHeader(i));
		}
		return list;
	}

	public static SlotInfo ReadHeader(int slot)
	{
		SlotInfo slotInfo = new SlotInfo
		{
			slot = slot
		};
		try
		{
			string path = GdfPath(slot);
			if (!File.Exists(path))
			{
				return slotInfo;
			}
			string[] array = File.ReadAllLines(path);
			for (int i = 0; i < array.Length; i++)
			{
				(string, string) tuple = Split(array[i]);
				switch (tuple.Item1)
				{
				case "wave":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out slotInfo.wave);
					break;
				case "infinite":
					slotInfo.infinite = tuple.Item2 == "1";
					break;
				case "night":
					slotInfo.night = tuple.Item2 == "1";
					break;
				case "time":
					slotInfo.time = tuple.Item2;
					break;
				}
			}
			slotInfo.exists = true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning($"[gdf] read header {slot}: {ex.Message}");
		}
		return slotInfo;
	}

	public static void WriteSlot(int slot, byte[] pngBytes)
	{
		try
		{
			PlayerController playerController = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
			GameManager gameManager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
			int num = PlayerPrefs.GetInt("save_wave");
			int num2 = PlayerPrefs.GetInt("save_metal");
			int num3 = PlayerPrefs.GetInt("save_oil");
			bool flag = PlayerPrefs.GetInt("save_infinite") == 1;
			string text = PlayerPrefs.GetString("save_builds");
			string text2 = PlayerPrefs.GetString("save_refineries");
			string text3 = PlayerPrefs.GetString("save_mines");
			int num4 = ((playerController != null) ? Mathf.RoundToInt(playerController.Health) : 0);
			int num5 = ((playerController != null) ? playerController.Deaths : 0);
			int num6 = ((playerController != null) ? playerController.Score : 0);
			Vector3 vector = ((playerController != null) ? playerController.transform.position : Vector3.zero);
			int num7 = ((gameManager != null) ? gameManager.ZombiesLeft : 0);
			Dispenser dispenser = null;
			foreach (Dispenser item in Dispenser.All)
			{
				if (item != null && item.Critical)
				{
					dispenser = item;
					break;
				}
			}
			if (dispenser == null)
			{
				foreach (Dispenser item2 in Dispenser.All)
				{
					if (item2 != null)
					{
						dispenser = item2;
						break;
					}
				}
			}
			int num8 = ((dispenser != null) ? Mathf.RoundToInt(dispenser.Health) : (-1));
			int num9 = ((dispenser != null) ? dispenser.Level : 0);
			Vector3 vector2 = ((dispenser != null) ? dispenser.transform.position : Vector3.zero);
			PlayerPrefs.SetString("save_disp_pos", (dispenser != null) ? (vector2.x.ToString("0.##", CI) + "," + vector2.z.ToString("0.##", CI)) : "");
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("GDF "+GameVersion.Current);
			stringBuilder.AppendLine($"slot {slot}");
			stringBuilder.AppendLine($"time {DateTime.Now:yyyy-MM-dd HH:mm}");
			stringBuilder.AppendLine($"wave {num}");
			stringBuilder.AppendLine(string.Format("achievement_streak {0}", PlayerPrefs.GetInt("save_achievement_streak")));
			stringBuilder.AppendLine($"achievement_epoch {Achievements.Epoch}");
			stringBuilder.AppendLine($"map {GameBootstrap.MapVariant}");
			stringBuilder.AppendLine($"zpw {num7}");
			stringBuilder.AppendLine($"landscape {(GameManager.LandscapeChanged ? 1 : 0)}");
			stringBuilder.AppendLine($"night {(GameBootstrap.Night ? 1 : 0)}");
			stringBuilder.AppendLine($"infinite {(flag ? 1 : 0)}");
			stringBuilder.AppendLine($"p1_hp {num4}");
			stringBuilder.AppendLine($"p1_metal {num2}");
			stringBuilder.AppendLine($"p1_oil {num3}");
			stringBuilder.AppendLine("had_source "+PlayerPrefs.GetInt("save_had_source"));
			stringBuilder.AppendLine("p1_petrol "+PlayerPrefs.GetInt("save_petrol"));
			stringBuilder.AppendLine($"p1_deaths {num5}");
			stringBuilder.AppendLine($"p1_kills {num6}");
			stringBuilder.AppendLine("p1_pos " + vector.x.ToString("0.##", CI) + "," + vector.z.ToString("0.##", CI));
			stringBuilder.AppendLine($"dispenser_hp {num8}");
			stringBuilder.AppendLine($"dispenser_lvl {num9}");
			stringBuilder.AppendLine($"dispenser_alive {((dispenser != null) ? 1 : 0)}");
			stringBuilder.AppendLine("dispenser_pos " + vector2.x.ToString("0.##", CI) + "," + vector2.z.ToString("0.##", CI));
			stringBuilder.AppendLine("builds=" + text);
			stringBuilder.AppendLine("refineries=" + text2);
			stringBuilder.AppendLine("mines=" + text3);
			File.WriteAllText(GdfPath(slot), stringBuilder.ToString());
			if (pngBytes != null && pngBytes.Length != 0)
			{
				File.WriteAllBytes(PngPath(slot), pngBytes);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError($"[gdf] write slot {slot}: {ex.Message}");
		}
	}

	public static bool ApplySlotToPrefs(int slot)
	{
		try
		{
			string path = GdfPath(slot);
			if (!File.Exists(path))
			{
				return false;
			}
			int result = 0;
			int result2 = 250;
			int result3 = 500, petrol=0, hadSource=0;
			int result4 = 0;
			int result5 = 0;
			int result6 = 0;
			int result7 = 0;
			bool flag = false;
			string value = "";
			string value2 = "";
			string value3 = "";
			string value4 = "";
			string[] array = File.ReadAllLines(path);
			for (int i = 0; i < array.Length; i++)
			{
				(string, string) tuple = Split(array[i]);
				switch (tuple.Item1)
				{
				case "map":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result5);
					break;
				case "p1_kills":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result4);
					break;
				case "wave":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result);
					break;
				case "achievement_streak":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result6);
					break;
				case "achievement_epoch":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result7);
					break;
				case "p1_metal":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result2);
					break;
				case "had_source": int.TryParse(tuple.Item2,out hadSource); break;
				case "p1_petrol": int.TryParse(tuple.Item2,out petrol); break;
				case "p1_oil":
					int.TryParse(tuple.Item2, NumberStyles.Integer, CI, out result3);
					break;
				case "infinite":
					flag = tuple.Item2 == "1";
					break;
				case "builds":
					value = tuple.Item2;
					break;
				case "refineries":
					value2 = tuple.Item2;
					break;
				case "mines":
					value3 = tuple.Item2;
					break;
				case "dispenser_pos":
					value4 = tuple.Item2;
					break;
				}
			}
			PlayerPrefs.SetInt("save_exists", 1);
			PlayerPrefs.SetInt("save_wave", result);
			PlayerPrefs.SetInt("save_achievement_streak", (result7 == Achievements.Epoch) ? Mathf.Clamp(result6, 0, Mathf.Max(0, result)) : 0);
			PlayerPrefs.SetInt("save_map", Mathf.Clamp(result5, 0, GameBootstrap.MapCount - 1));
			PlayerPrefs.SetInt("save_score", result4);
			PlayerPrefs.SetInt("save_metal", result2);
			PlayerPrefs.SetInt("save_had_source",hadSource==1?1:0);
			PlayerPrefs.SetInt("save_petrol",Math.Max(0,petrol));
			PlayerPrefs.SetInt("save_oil", result3);
			PlayerPrefs.SetInt("save_infinite", flag ? 1 : 0);
			PlayerPrefs.SetString("save_builds", value);
			PlayerPrefs.SetString("save_refineries", value2);
			PlayerPrefs.SetString("save_mines", value3);
			PlayerPrefs.SetString("save_disp_pos", value4);
			PlayerPrefs.Save();
			CurrentSlot = slot;
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError($"[gdf] apply slot {slot}: {ex.Message}");
			return false;
		}
	}

	public static void DeleteSlot(int slot)
	{
		try
		{
			if (File.Exists(GdfPath(slot)))
			{
				File.Delete(GdfPath(slot));
			}
			if (File.Exists(PngPath(slot)))
			{
				File.Delete(PngPath(slot));
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning($"[gdf] delete slot {slot}: {ex.Message}");
		}
	}

	public static Texture2D LoadThumb(int slot)
	{
		try
		{
			string path = PngPath(slot);
			if (!File.Exists(path))
			{
				return null;
			}
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGB24, mipChain: false);
			if (texture2D.LoadImage(File.ReadAllBytes(path)))
			{
				return texture2D;
			}
		}
		catch
		{
		}
		return null;
	}

	private static (string, string) Split(string line)
	{
		if (string.IsNullOrEmpty(line))
		{
			return ("", "");
		}
		int num = line.IndexOf('=');
		if (num >= 0)
		{
			return (line.Substring(0, num).Trim(), line.Substring(num + 1));
		}
		int num2 = line.IndexOf(' ');
		if (num2 >= 0)
		{
			return (line.Substring(0, num2).Trim(), line.Substring(num2 + 1).Trim());
		}
		return (line.Trim(), "");
	}
}
