using UnityEngine;

public sealed class EngineerMenuMusic : MonoBehaviour
{
	public static EngineerMenuMusic Instance;

	private static AudioClip theme;

	public AudioSource Source { get; private set; }

	public static void Ensure()
	{
		if (!(Instance != null))
		{
			GameObject obj = new GameObject("Zombie Engineer original menu theme");
			Object.DontDestroyOnLoad(obj);
			obj.AddComponent<EngineerMenuMusic>();
		}
	}

	public void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		Instance = this;
		if (FieldScore.MenuReady(this))
		{
			if (theme == null)
			{
				theme = GameMusic.BuildEngineerMenuTrack();
			}
			Source = base.gameObject.AddComponent<AudioSource>();
			Source.clip = theme;
			Source.loop = true;
			Source.playOnAwake = false;
			Source.spatialBlend = 0f;
			Source.priority = 0;
			Source.volume = 0f;
		}
	}

	private void Update()
	{
		if ((object)Source != null)
		{
			bool flag = GameRoot.InMenu && UISettings.MusicOn && (CustomMusic.Instance == null || !CustomMusic.Instance.IsPlaying);
			if (flag && !Source.isPlaying)
			{
				Source.Play();
			}
			Source.volume = Mathf.MoveTowards(Source.volume, flag ? 0.32f : 0f, (flag ? 0.18f : 0.38f) * Time.unscaledDeltaTime);
			if (!flag && Source.volume < 0.0001f && Source.isPlaying)
			{
				Source.Pause();
			}
		}
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}
}
