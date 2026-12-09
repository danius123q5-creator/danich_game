using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class UpdateChecker : MonoBehaviour
{
	private const string LatestUrl = "https://github.com/danius123q5-creator/danich_game/releases/latest";

	public const string ReleasesUrl = "https://github.com/danius123q5-creator/danich_game/releases";

	private const string ApiUrl = "https://api.github.com/repos/danius123q5-creator/danich_game/releases/latest";

	public static bool Checked { get; private set; }

	public static bool UpdateAvailable { get; private set; }

	public static string Latest { get; private set; } = "";

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Boot()
	{
		GameObject obj = new GameObject("UpdateChecker");
		Object.DontDestroyOnLoad(obj);
		obj.AddComponent<UpdateChecker>();
	}

	private void Start()
	{
		if (GameVersion.IsSteamBuild || (OnlineProtocol.Argument("-check-loading-art") != null && PlayerPrefs.IsolatedDirectory() != null))
		{
			Checked = true;
		}
		else
		{
			StartCoroutine(Check());
		}
	}

	private IEnumerator Check()
	{
		yield return Resolve("https://github.com/danius123q5-creator/danich_game/releases/latest", api: false);
		if (string.IsNullOrEmpty(Latest))
		{
			yield return Resolve("https://api.github.com/repos/danius123q5-creator/danich_game/releases/latest", api: true);
		}
		Checked = true;
		if (!string.IsNullOrEmpty(Latest))
		{
			UpdateAvailable = IsNewer(Latest, TrailingVersion(GameVersion.Current));
		}
	}

	private IEnumerator Resolve(string url, bool api)
	{
		using UnityWebRequest req = UnityWebRequest.Get(url);
		req.SetRequestHeader("User-Agent", "ZombieEngineer");
		if (api)
		{
			req.SetRequestHeader("Accept", "application/vnd.github+json");
		}
		req.timeout = 8;
		yield return req.SendWebRequest();
		if (req.result != UnityWebRequest.Result.Success)
		{
			yield break;
		}
		if (!api)
		{
			string text = TrailingVersion(req.url);
			if (!string.IsNullOrEmpty(text) && text.Contains("."))
			{
				Latest = text;
			}
			yield break;
		}
		string text2 = req.downloadHandler.text;
		int num = text2.IndexOf("\"tag_name\"");
		if (num >= 0)
		{
			int num2 = text2.IndexOf('"', num + 10);
			int num3 = ((num2 >= 0) ? text2.IndexOf('"', num2 + 1) : (-1));
			if (num3 > num2)
			{
				Latest = TrailingVersion(text2.Substring(num2 + 1, num3 - num2 - 1));
			}
		}
	}

	private static string TrailingVersion(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int num = s.Length - 1; num >= 0; num--)
		{
			char c = s[num];
			if (char.IsDigit(c) || c == '.')
			{
				stringBuilder.Insert(0, c);
			}
			else if (stringBuilder.Length > 0)
			{
				break;
			}
		}
		return stringBuilder.ToString().Trim('.');
	}

	private static bool IsNewer(string remote, string local)
	{
		string[] array = remote.Split('.');
		string[] array2 = local.Split('.');
		int num = Mathf.Max(array.Length, array2.Length);
		for (int i = 0; i < num; i++)
		{
			int result;
			int num2 = ((i < array.Length && int.TryParse(array[i], out result)) ? result : 0);
			int result2;
			int num3 = ((i < array2.Length && int.TryParse(array2[i], out result2)) ? result2 : 0);
			if (num2 != num3)
			{
				return num2 > num3;
			}
		}
		return false;
	}
}
