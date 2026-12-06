using System.Collections.Generic;
using UnityEngine;

public class VmfEntity : MonoBehaviour
{
	public struct Connection
	{
		public string outputName;

		public string target;

		public string input;

		public string param;

		public float delay;

		public int times;
	}

	public string classname = "";

	public readonly Dictionary<string, string> kv = new Dictionary<string, string>();

	public readonly List<Connection> outputs = new List<Connection>();

	public Transform moveRoot;

	public float boundsRadius;

	public Vector3 boundsCenter;

	public Vector3 boundsHalf;

	public static readonly List<VmfEntity> All = new List<VmfEntity>();

	public string Targetname => Get("targetname");

	public string Get(string key, string def = "")
	{
		if (!kv.TryGetValue(key, out var value))
		{
			return def;
		}
		return value;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRegistry()
	{
		All.Clear();
	}

	private void OnEnable()
	{
		if (!All.Contains(this))
		{
			All.Add(this);
		}
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	public static IEnumerable<VmfEntity> OfClass(string cls)
	{
		foreach (VmfEntity item in All)
		{
			if (item != null && item.classname == cls)
			{
				yield return item;
			}
		}
	}

	public static VmfEntity ByName(string name)
	{
		foreach (VmfEntity item in All)
		{
			if (item != null && item.Get("targetname") == name)
			{
				return item;
			}
		}
		return null;
	}
}
