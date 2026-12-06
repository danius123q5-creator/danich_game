using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

public class HitchProbe : MonoBehaviour
{
	private static readonly Stopwatch clock = Stopwatch.StartNew();

	private static Dictionary<string, long> cur = new Dictionary<string, long>();

	private static Dictionary<string, long> last = new Dictionary<string, long>();

	private static readonly Dictionary<Type, string> names = new Dictionary<Type, string>();

	private string path;

	private int lastGc;

	private float started;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("HitchProbe");
		obj.AddComponent<HitchProbe>();
		UnityEngine.Object.DontDestroyOnLoad(obj);
	}

	public static long T()
	{
		return clock.ElapsedTicks;
	}

	public static void Add(string key, long t0)
	{
		long num = clock.ElapsedTicks - t0;
		cur.TryGetValue(key, out var value);
		cur[key] = value + num;
	}

	public static void Add(Type type, long t0)
	{
		if (!names.TryGetValue(type, out var value))
		{
			value = (names[type] = type.Name);
		}
		Add(value, t0);
	}

	private void Awake()
	{
		path = FieldFrameTiming.LogPath(Path.Combine(Application.persistentDataPath, "hitch_log.txt"));
		started = Time.realtimeSinceStartup;
		try
		{
			File.AppendAllText(path, string.Format("\n=== старт {0:dd.MM HH:mm:ss}, версия {1} ===\n", DateTime.Now, GameVersion.Current));
		}
		catch
		{
		}
	}

	private void LateUpdate()
	{
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		int num = GC.CollectionCount(0);
		if (unscaledDeltaTime > 0.045f && Time.realtimeSinceStartup - started > 5f && GameBootstrap.World != null)
		{
			Log(unscaledDeltaTime, num - lastGc);
		}
		lastGc = num;
		Dictionary<string, long> dictionary = last;
		last = cur;
		cur = dictionary;
		cur.Clear();
	}

	private void Log(float dt, int gcs)
	{
		if (!FieldFrameTiming.RecordFrame())
		{
			return;
		}
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			if (fileInfo.Exists && fileInfo.Length > 2000000)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append($"{DateTime.Now:HH:mm:ss} кадр {dt * 1000f:F0} мс | GC {gcs} | куча {GC.GetTotalMemory(forceFullCollection: false) / 1048576} МБ | " + $"построек {Buildable.All.Count} зомби {Zombie.All.Count} |");
			List<KeyValuePair<string, long>> list = new List<KeyValuePair<string, long>>(last);
			list.Sort((KeyValuePair<string, long> a, KeyValuePair<string, long> b) => b.Value.CompareTo(a.Value));
			double num = 0.0;
			foreach (KeyValuePair<string, long> item in list)
			{
				num += ms(item.Value);
			}
			for (int num2 = 0; num2 < list.Count && num2 < 8; num2++)
			{
				stringBuilder.Append($" {list[num2].Key} {ms(list[num2].Value):F1}");
			}
			stringBuilder.Append($" | наш код {num:F1} мс из кадра\n");
			File.AppendAllText(path, stringBuilder.ToString());
		}
		catch
		{
		}
		static double ms(long ticks)
		{
			return (double)ticks * 1000.0 / (double)Stopwatch.Frequency;
		}
	}
}
