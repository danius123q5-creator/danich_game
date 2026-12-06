using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public class CustomMusic : MonoBehaviour
{
	public static CustomMusic Instance;

	private AudioSource src;

	public string Status = "";

	public bool IsPlaying
	{
		get
		{
			if (src != null)
			{
				return src.isPlaying;
			}
			return false;
		}
	}

	public float Volume
	{
		get
		{
			if (!(src != null))
			{
				return 0.6f;
			}
			return src.volume;
		}
	}

	private void Update()
	{
		if (src != null)
		{
			src.mute = !UISettings.MusicOn;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Boot()
	{
		if (!(Instance != null))
		{
			GameObject gameObject = new GameObject("CustomMusic");
			Object.DontDestroyOnLoad(gameObject);
			Instance = gameObject.AddComponent<CustomMusic>();
			Instance.src = gameObject.AddComponent<AudioSource>();
			Instance.src.loop = true;
			Instance.src.volume = PlayerPrefs.GetFloat("custom_music_vol", 0.6f);
			string text = PlayerPrefs.GetString("custom_music_path");
			if (!string.IsNullOrEmpty(text))
			{
				Instance.Play(text);
			}
		}
	}

	public void Play(string path)
	{
		path = (path ?? "").Trim().Trim('"');
		PlayerPrefs.SetString("custom_music_path", path);
		PlayerPrefs.Save();
		StopAllCoroutines();
		if (string.IsNullOrEmpty(path))
		{
			if (src != null)
			{
				src.Stop();
			}
			Status = "";
		}
		else
		{
			StartCoroutine(Load(path));
		}
	}

	public void Stop()
	{
		StopAllCoroutines();
		if (src != null)
		{
			src.Stop();
		}
		Status = Lang.T("выключено", "off");
	}

	public void SetVolume(float v)
	{
		if (src != null)
		{
			src.volume = Mathf.Clamp01(v);
		}
		PlayerPrefs.SetFloat("custom_music_vol", Mathf.Clamp01(v));
	}

	private IEnumerator Load(string path)
	{
		Status = Lang.T("загрузка…", "loading…");
		if (!File.Exists(path))
		{
			Status = Lang.T("файл не найден", "file not found");
			yield break;
		}
		string text = Path.GetExtension(path).ToLowerInvariant();
		AudioType audioType = ((text == ".ogg") ? AudioType.OGGVORBIS : ((text == ".wav") ? AudioType.WAV : AudioType.MPEG));
		string uri = "file:///" + path.Replace("\\", "/");
		using UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(uri, audioType);
		yield return uwr.SendWebRequest();
		if (uwr.result != UnityWebRequest.Result.Success)
		{
			Status = Lang.T("ошибка: ", "error: ") + uwr.error;
			yield break;
		}
		AudioClip content = DownloadHandlerAudioClip.GetContent(uwr);
		if (content == null || content.length < 0.05f)
		{
			Status = Lang.T("не декодируется — попробуй .ogg или .wav", "can't decode — try .ogg or .wav");
			yield break;
		}
		src.clip = content;
		src.Play();
		Status = Lang.T("играет: ", "playing: ") + Path.GetFileName(path);
	}
}
