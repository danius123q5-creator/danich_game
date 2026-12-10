using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class FieldSaveArchive
{
	public sealed class Row
	{
		public SaveSystem.SlotInfo Defense;

		public TrainSaveArchive.Entry Train;

		public DateTime Time;

		public string Key
		{
			get
			{
				if (Train == null)
				{
					return "defense:" + Defense.slot;
				}
				return "train:" + Train.Path;
			}
		}

		public bool CanLoad
		{
			get
			{
				if (Train != null)
				{
					return Train.Readable;
				}
				return true;
			}
		}
	}

	private static List<Row> cached;

	private static float nextRefresh;

	private static string pending;

	private static string error = "";

	public static int LastDrawRows { get; private set; } = -1;

	public static void Invalidate()
	{
		cached = null;
		pending = null;
		error = "";
	}

	public static List<Row> List()
	{
		List<Row> list = new List<Row>();
		foreach (SaveSystem.SlotInfo item in SaveSystem.ListSlots())
		{
			if (item.exists)
			{
				if (!DateTime.TryParse(item.time, out var result))
				{
					result = File.GetLastWriteTime(SaveSystem.GdfPath(item.slot));
				}
				list.Add(new Row
				{
					Defense = item,
					Time = result
				});
			}
		}
		foreach (TrainSaveArchive.Entry item2 in TrainSaveArchive.List())
		{
			list.Add(new Row
			{
				Train = item2,
				Time = item2.Time
			});
		}
		list.Sort(delegate(Row a, Row b)
		{
			int num = b.Time.CompareTo(a.Time);
			return (num == 0) ? string.CompareOrdinal(a.Key, b.Key) : num;
		});
		return list;
	}

	public static void Delete(Row row)
	{
		if (row == null)
		{
			throw new ArgumentNullException("row");
		}
		if (row.Train == null)
		{
			if (row.Defense.slot < 0 || row.Defense.slot >= 6)
			{
				throw new InvalidOperationException("invalid defense slot");
			}
			SaveSystem.DeleteSlot(row.Defense.slot);
			return;
		}
		TrainSaveArchive.Entry train = row.Train;
		if (train.Auto)
		{
			string fullPath = Path.GetFullPath(TrainSaveArchive.AutosavePath);
			if (!string.Equals(Path.GetFullPath(train.Path), fullPath, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidOperationException("invalid autosave");
			}
			File.Delete(fullPath);
			return;
		}
		string fullPath2 = Path.GetFullPath(train.Path);
		string b = Path.GetFullPath(TrainSaveArchive.DirectoryPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
		if (!string.Equals(Path.GetDirectoryName(fullPath2), b, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(fullPath2).StartsWith("train-", StringComparison.OrdinalIgnoreCase) || !fullPath2.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException("invalid archive file");
		}
		TrainSaveArchive.Delete(train);
	}

	public static bool Load(GameRoot root, Row row)
	{
		if (row.Train == null)
		{
			root.LoadSlot(row.Defense.slot);
			return true;
		}
		if (!row.Train.Readable)
		{
			return false;
		}
		return root.TryStartStoredTrain(row.Train.Auto ? null : row.Train.Path);
	}

	private static string Label(Row row)
	{
		if (row.Train != null)
		{
			TrainSaveArchive.Entry train = row.Train;
			return Lang.T("Поезд смерти", "Death Train") + "  •  " + (train.Auto ? Lang.T("Автосохранение", "Autosave") : Lang.T("Ручное сохранение", "Manual save")) + "  •  " + Lang.T("день ", "day ") + train.Day + "  •  " + (train.Night ? Lang.T("ночь", "night") : Lang.T("день", "day")) + "  •  " + train.Distance.ToString("N0") + Lang.T(" м", " m") + ((!train.Readable) ? Lang.T("  •  файл не читается", "  •  unreadable file") : "");
		}
		SaveSystem.SlotInfo defense = row.Defense;
		return Lang.T("Оборона", "Defense") + "  •  " + Lang.T("слот ", "slot ") + (defense.slot + 1) + "  •  " + Lang.T("волна ", "wave ") + defense.wave + (defense.infinite ? Lang.T("  •  бесконечный", "  •  endless") : "") + (defense.night ? Lang.T("  •  ночь", "  •  night") : "");
	}

	public static void Draw(GameRoot root)
	{
		EngineerUI.Backdrop(Lang.T("Архив сохранений", "Save archive"));
		float num = Mathf.Min(UI.W - 80f, 1120f);
		float num2 = UI.W * 0.5f;
		float num3 = num2 - num * 0.5f;
		GUIStyle style = new GUIStyle(GUI.skin.label)
		{
			fontSize = 42,
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};
		GUIStyle style2 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 21,
			fontStyle = FontStyle.Bold
		};
		GUIStyle style3 = new GUIStyle(GUI.skin.label)
		{
			fontSize = 16
		};
		GUIStyle style4 = new GUIStyle(GUI.skin.button)
		{
			fontSize = 19,
			fontStyle = FontStyle.Bold
		};
		GUI.color = new Color(0.61f, 0.79f, 0.28f);
		GUI.Label(new Rect(num3, 32f, num, 62f), Lang.T("СОХРАНЕНИЯ", "SAVES"), style);
		GUI.color = Color.white;
		GUI.Label(new Rect(num3 + 12f, 98f, num - 24f, 35f), Lang.T("Все режимы · новые сохранения сверху", "All modes · newest first"), style3);
		if (cached == null || Time.unscaledTime >= nextRefresh)
		{
			try
			{
				cached = List();
				nextRefresh = Time.unscaledTime + 2f;
			}
			catch (Exception ex)
			{
				Debug.LogWarning(ex.Message);
				cached = cached ?? new List<Row>();
				nextRefresh = Time.unscaledTime + 2f;
			}
		}
		float num4 = Mathf.Max(130f, UI.H - 220f);
		float num5 = 116f;
		List<Row> list = cached;
		if (Event.current != null && Event.current.type == EventType.Repaint)
		{
			LastDrawRows = list.Count;
		}
		root.savesScroll = GUI.BeginScrollView(new Rect(num3, 138f, num, num4), root.savesScroll, new Rect(0f, 0f, num - 24f, Mathf.Max(num4, (float)list.Count * num5 + 12f)));
		Row row = null;
		Row row2 = null;
		float num6 = 4f;
		if (list.Count == 0)
		{
			GUI.Label(new Rect(14f, num6, num - 60f, 40f), Lang.T("Пока нет сохранений", "No saves yet"), style2);
		}
		foreach (Row item in list)
		{
			EngineerUI.Panel(new Rect(4f, num6, num - 36f, num5 - 8f), 0.87f);
			float num7 = 18f;
			if (item.Defense != null)
			{
				Texture2D thumb = root.GetThumb(item.Defense.slot, exists: true);
				if ((bool)thumb)
				{
					GUI.DrawTexture(new Rect(15f, num6 + 11f, 144f, 82f), thumb, ScaleMode.ScaleToFit);
					num7 = 172f;
				}
			}
			float num8 = num - 290f;
			GUI.Label(new Rect(num7, num6 + 10f, num8 - num7 - 8f, 43f), Label(item), style2);
			GUI.Label(new Rect(num7, num6 + 52f, num8 - num7 - 8f, 31f), (item.Time == DateTime.MinValue) ? "" : item.Time.ToString("yyyy-MM-dd HH:mm:ss"), style3);
			if (pending == item.Key)
			{
				GUI.color = new Color(1f, 0.75f, 0.48f);
				GUI.Label(new Rect(num8, num6 + 3f, 252f, 28f), Lang.T("Точно удалить?", "Confirm deletion?"), style3);
				GUI.color = Color.white;
				if (EngineerUI.Button(new Rect(num8, num6 + 35f, 116f, 46f), Lang.T("Удалить", "Delete"), style4))
				{
					row = item;
				}
				if (EngineerUI.Button(new Rect(num8 + 120f, num6 + 35f, 118f, 46f), Lang.T("Отмена", "Cancel"), style4))
				{
					pending = null;
				}
			}
			else
			{
				bool enabled = GUI.enabled;
				GUI.enabled = enabled && item.CanLoad;
				if (EngineerUI.Button(new Rect(num8, num6 + 30f, 120f, 48f), Lang.T("Загрузить", "Load"), style4))
				{
					row2 = item;
				}
				GUI.enabled = enabled;
				if (EngineerUI.Button(new Rect(num8 + 125f, num6 + 30f, 118f, 48f), Lang.T("Удалить", "Delete"), style4))
				{
					pending = item.Key;
				}
			}
			num6 += num5;
		}
		GUI.EndScrollView();
		if (row != null)
		{
			try
			{
				Delete(row);
				if (row.Defense != null)
				{
					root.DropThumb(row.Defense.slot);
				}
				Invalidate();
			}
			catch (Exception ex2)
			{
				Debug.LogWarning(ex2.Message);
				error = Lang.T("Не удалось удалить сохранение", "Could not delete save");
				pending = null;
			}
		}
		if (row2 != null)
		{
			try
			{
				if (Load(root, row2))
				{
					root.inSaves = false;
					Invalidate();
				}
				else
				{
					error = Lang.T("Не удалось загрузить сохранение", "Could not load save");
				}
			}
			catch (Exception ex3)
			{
				Debug.LogWarning(ex3.Message);
				error = Lang.T("Не удалось загрузить сохранение", "Could not load save");
			}
		}
		if (!string.IsNullOrEmpty(error))
		{
			GUI.Label(new Rect(num3 + 10f, UI.H - 78f, num - 220f, 34f), error, style3);
		}
		if (EngineerUI.Button(new Rect(num2 - 100f, UI.H - 66f, 200f, 46f), Lang.T("Назад", "Back"), style4))
		{
			root.inSaves = false;
			Invalidate();
		}
	}
}
