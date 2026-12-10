using System;
using System.Collections.Generic;
using UnityEngine;

public static class Effects
{
	private static AudioClip upgradeClip;

	private static AudioClip gunClip;

	private static AudioClip boomClip;

	private static AudioClip turretClip;

	private static AudioClip zapClip;

	private static AudioClip cannonClip;

	private static AudioClip planeClip;

	private static AudioClip bigBoomClip;

	public static bool NetSuppress;

	private static Material _lineMat;

	private static readonly Stack<GameObject> _tracerPool = new Stack<GameObject>();

	private static AudioSource[] _audioPool;

	private static int _audioIdx;

	private const float DalekoDlyaKrasoty = 20f;

	public static float FxScale
	{
		get
		{
			GameManager instance = GameManager.Instance;
			int num = ((instance != null) ? instance.WaveNumber : 0);
			if (num <= 18)
			{
				return 1f;
			}
			return Mathf.Clamp(1f - (float)(num - 18) * 0.02f, 0.4f, 1f);
		}
	}

	private static void Net(char code, Vector3 p)
	{
		if (!NetSuppress)
		{
			LanManager instance = LanManager.Instance;
			if (instance != null && instance.Active)
			{
				instance.FxPoint(code, p);
			}
		}
	}

	private static Material LineMat()
	{
		if (_lineMat == null)
		{
			_lineMat = new Material(Resources.Load<Shader>("NearFx"));
		}
		return _lineMat;
	}

	internal static void ReturnTracer(GameObject go)
	{
		go.SetActive(value: false);
		_tracerPool.Push(go);
	}

	private static void PlayAt(AudioClip clip, Vector3 pos, float vol)
	{
		if (clip == null)
		{
			return;
		}
		if (_audioPool == null)
		{
			_audioPool = new AudioSource[16];
			for (int i = 0; i < _audioPool.Length; i++)
			{
				GameObject gameObject = new GameObject("FxAudio");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				AudioSource audioSource = gameObject.AddComponent<AudioSource>();
				audioSource.playOnAwake = false;
				audioSource.spatialBlend = 1f;
				_audioPool[i] = audioSource;
			}
		}
		AudioSource obj = _audioPool[_audioIdx];
		_audioIdx = (_audioIdx + 1) % _audioPool.Length;
		obj.transform.position = pos;
		obj.PlayOneShot(clip, vol);
	}

	private static bool VidnoTut(Vector3 p)
	{
		if (!WorldCuller.VidnoIgroku(p))
		{
			return false;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return true;
		}
		return (p - main.transform.position).sqrMagnitude <= 400f;
	}

	private static bool VidnoOtrezok(Vector3 a, Vector3 b)
	{
		if (!VidnoTut(a))
		{
			return VidnoTut(b);
		}
		return true;
	}

	public static void Upgrade(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			Burst(pos, new Color(1f, 0.85f, 0.3f), 14);
			if (upgradeClip == null)
			{
				upgradeClip = MakeTone(700f, 1350f, 0.25f);
			}
			PlayAt(upgradeClip, pos, 0.8f);
			Net('U', pos);
		}
	}

	public static void Tracer(Vector3 a, Vector3 b)
	{
		if (!VidnoOtrezok(a, b) || (!View.Visible(a, 1f) && !View.Visible(b, 1f)))
		{
			return;
		}
		GameObject gameObject = null;
		while (gameObject == null && _tracerPool.Count > 0)
		{
			gameObject = _tracerPool.Pop();
		}
		LineRenderer lineRenderer;
		if (gameObject == null)
		{
			gameObject = new GameObject("Tracer");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.sharedMaterial = LineMat();
			lineRenderer.startWidth = 0.04f;
			lineRenderer.endWidth = 0.04f;
			LineRenderer lineRenderer2 = lineRenderer;
			Color startColor = (lineRenderer.endColor = new Color(1f, 0.9f, 0.4f));
			lineRenderer2.startColor = startColor;
			gameObject.AddComponent<TracerFx>();
		}
		else
		{
			gameObject.SetActive(value: true);
			lineRenderer = gameObject.GetComponent<LineRenderer>();
		}
		lineRenderer.SetPosition(0, a);
		lineRenderer.SetPosition(1, b);
		gameObject.GetComponent<TracerFx>().Restart();
		if (!NetSuppress)
		{
			LanManager instance = LanManager.Instance;
			if (instance != null && instance.Active)
			{
				instance.FxLine(a, b);
			}
		}
	}

	public static void GunShot(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			if (gunClip == null)
			{
				gunClip = MakeTone(320f, 90f, 0.08f);
			}
			PlayAt(gunClip, pos, 0.5f);
			Net('G', pos);
		}
	}

	public static void TurretShot(Vector3 pos)
	{
		if (VidnoTut(pos) && View.Visible(pos))
		{
			if (turretClip == null)
			{
				turretClip = MakeTone(520f, 130f, 0.09f);
			}
			PlayAt(turretClip, pos, 0.55f);
			MuzzleFlash(pos);
			Net('S', pos);
		}
	}

	public static void MuzzleFlash(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			GameObject gameObject = Sprait.Sozdat(pos, 0.28f, new Color(1f, 0.85f, 0.4f));
			SetEmission(gameObject, new Color(1f, 0.8f, 0.35f), 3.5f);
			gameObject.AddComponent<MuzzleFlashFx>();
		}
	}

	public static void Zap(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			if (zapClip == null)
			{
				zapClip = MakeTone(1100f, 320f, 0.1f);
			}
			PlayAt(zapClip, pos, 0.5f);
			Net('Z', pos);
		}
	}

	public static void CannonFire(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			if (cannonClip == null)
			{
				cannonClip = MakeTone(120f, 32f, 0.5f, 0.95f);
			}
			PlayAt(cannonClip, pos, 1f);
			Burst(pos, new Color(1f, 0.7f, 0.25f), 16);
			Net('C', pos);
		}
	}

	public static void Explosion(Vector3 pos, bool playerGrenade = false)
	{
		FieldGameplay.Shock(pos);
		VoxelWallDamage.Blast(pos, 4.5f, 42f, playerGrenade);
		GpuDestructionWorld.Blast(pos, 3.2f, new Color(0.42f, 0.36f, 0.28f), 768);
		if (NearEffects.Visible(pos))
		{
			Fireball(pos, 3.2f);
			bool flag = TravelerMode.Active != null;
			for (int i = 0; i < 4; i++)
			{
				Sprait.Sozdat(pos + Vector3.up * 0.4f + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f)), UnityEngine.Random.Range(0.6f, 1.1f), flag ? new Color(0.31f, 0.28f, 0.24f) : new Color(0.2f, 0.2f, 0.2f), flag).AddComponent<SmokeFx>().vel = new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(1.4f, 2.6f), UnityEngine.Random.Range(-0.5f, 0.5f));
			}
			Burst(pos, new Color(1f, 0.5f, 0.15f), 22);
			FlashLight(pos, 7f, 24f);
			if (boomClip == null)
			{
				boomClip = MakeTone(180f, 40f, 0.3f);
			}
			PlayAt(boomClip, pos, 0.7f);
			Net('X', pos);
		}
	}

	public static void HeavyRailExplosion(Vector3 position)
	{
		Explosion(position);
		Fireball(position + Vector3.up * 0.8f, 8.2f);
		Vector3 position2 = position + Vector3.up * 0.28f;
		GameObject gameObject = new GameObject("460 mm blast wave");
		gameObject.transform.SetParent(GameBootstrap.World);
		gameObject.transform.position = position2;
		gameObject.AddComponent<HeavyRailBlastWave>();
	}

	public static void FlashLight(Vector3 pos, float intensity = 6f, float range = 22f, Color? color = null)
	{
		if (NearEffects.Visible(pos))
		{
			GameObject gameObject = new GameObject("BoomLight");
			gameObject.AddComponent<DistanceLimitedFx>();
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World);
			}
			gameObject.transform.position = pos + Vector3.up * 1.5f;
			Light light = gameObject.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = color ?? new Color(1f, 0.6f, 0.25f);
			light.intensity = intensity;
			light.range = range;
			gameObject.AddComponent<LightFlash>();
		}
	}

	public static void Dirt(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			Burst(pos, new Color(0.4f, 0.3f, 0.18f), 8);
			if (turretClip == null)
			{
				turretClip = MakeTone(520f, 130f, 0.09f);
			}
			PlayAt(turretClip, pos, 0.2f);
			Net('I', pos);
		}
	}

	public static void Vaporize(Vector3 pos, Color tint)
	{
		if (View.Visible(pos))
		{
			int num = Scaled(16);
			for (int i = 0; i < num; i++)
			{
				GameObject gameObject = Sprait.Sozdat(pos + new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(-0.6f, 0.8f), UnityEngine.Random.Range(-0.4f, 0.4f)), 0.15f, tint);
				SetEmission(gameObject, tint, 2.4f);
				gameObject.AddComponent<VaporizeSpark>().vel = new Vector3(UnityEngine.Random.Range(-0.7f, 0.7f), UnityEngine.Random.Range(2.5f, 4.8f), UnityEngine.Random.Range(-0.7f, 0.7f));
			}
		}
	}

	private static void SetEmission(GameObject go, Color c, float intensity)
	{
		Renderer component = go.GetComponent<Renderer>();
		if (!(component == null))
		{
			Material material = component.material;
			material.EnableKeyword("_EMISSION");
			if (material.HasProperty("_EmissionColor"))
			{
				material.SetColor("_EmissionColor", c * intensity);
			}
		}
	}

	private static int Scaled(int n)
	{
		return Mathf.Max(1, Mathf.RoundToInt((float)n * FxScale));
	}

	public static void Burst(Vector3 pos, Color c, int count)
	{
		if (View.Visible(pos))
		{
			count = Scaled(count);
			for (int i = 0; i < count; i++)
			{
				Sprait.Sozdat(pos, 0.16f, c).AddComponent<SparkFx>().vel = new Vector3(UnityEngine.Random.Range(-2.5f, 2.5f), UnityEngine.Random.Range(2.5f, 5.5f), UnityEngine.Random.Range(-2.5f, 2.5f));
			}
		}
	}

	public static void AirStrikeRun(Vector3 center, List<Vector3> points, float radius, Action<Vector3> onImpact)
	{
		new GameObject("Bomber").AddComponent<Bomber>().Init(center, points, radius, onImpact);
		if (planeClip == null)
		{
			planeClip = MakeTone(230f, 150f, 1.6f, 0.5f);
		}
		PlayAt(planeClip, center + Vector3.up * 30f, 1f);
	}

	public static void AirBlast(Vector3 pos, float radius)
	{
		if (!NearEffects.Visible(pos, radius))
		{
			return;
		}
		Fireball(pos, radius);
		SmokePlume(pos, radius);
		Shockwave(pos, radius);
		Burst(pos, new Color(1f, 0.55f, 0.15f), 38);
		Burst(pos, new Color(0.35f, 0.28f, 0.18f), 14);
		FlashLight(pos, Mathf.Clamp(radius * 0.5f, 5f, 14f), radius * 1.8f);
		if (bigBoomClip == null)
		{
			bigBoomClip = MakeTone(95f, 26f, 0.65f, 0.95f);
		}
		PlayAt(bigBoomClip, pos, 1f);
		if (!NetSuppress)
		{
			LanManager instance = LanManager.Instance;
			if (instance != null && instance.Active)
			{
				instance.FxAirBlast(pos, radius);
			}
		}
	}

	public static void FreezeWave(Vector3 pos)
	{
		if (VidnoTut(pos))
		{
			GameObject gameObject = new GameObject("FreezeWave");
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.sharedMaterial = LineMat();
			lineRenderer.loop = true;
			lineRenderer.useWorldSpace = true;
			int seg = (lineRenderer.positionCount = 44);
			float startWidth = (lineRenderer.endWidth = 0.45f);
			lineRenderer.startWidth = startWidth;
			Color startColor = (lineRenderer.endColor = new Color(0.45f, 0.8f, 1f));
			lineRenderer.startColor = startColor;
			ShockwaveFx shockwaveFx = gameObject.AddComponent<ShockwaveFx>();
			shockwaveFx.lr = lineRenderer;
			shockwaveFx.center = pos + Vector3.up * 0.12f;
			shockwaveFx.seg = seg;
			shockwaveFx.maxR = 70f;
			Burst(pos, new Color(0.6f, 0.9f, 1f), 26);
			if (zapClip == null)
			{
				zapClip = MakeTone(1100f, 320f, 0.1f);
			}
			PlayAt(zapClip, pos, 0.5f);
		}
	}

	public static void Laser(Vector3 from, Vector3 to, Color c)
	{
		if (VidnoOtrezok(from, to))
		{
			GameObject gameObject = new GameObject("Laser");
			if (GameBootstrap.World != null)
			{
				gameObject.transform.SetParent(GameBootstrap.World);
			}
			LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
			lineRenderer.sharedMaterial = LineMat();
			lineRenderer.useWorldSpace = true;
			lineRenderer.positionCount = 2;
			lineRenderer.SetPosition(0, from);
			lineRenderer.SetPosition(1, to);
			float startWidth = (lineRenderer.endWidth = 0.35f);
			lineRenderer.startWidth = startWidth;
			Color startColor = (lineRenderer.endColor = c);
			lineRenderer.startColor = startColor;
			UnityEngine.Object.Destroy(gameObject, 0.12f);
			Burst(to, c, 8);
		}
	}

	public static void Fireball(Vector3 pos, float radius)
	{
		Sprait.Sozdat(pos + Vector3.up * 0.6f, radius * 0.35f, new Color(1f, 0.65f, 0.18f), TravelerMode.Active != null).AddComponent<FireballFx>().maxScale = radius * 1.5f;
	}

	public static void SmokePlume(Vector3 pos, float radius)
	{
		int num = Scaled(10);
		for (int i = 0; i < num; i++)
		{
			Sprait.Sozdat(pos + Vector3.up * 0.5f + new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)), UnityEngine.Random.Range(0.8f, 1.7f), new Color(0.18f, 0.18f, 0.18f)).AddComponent<SmokeFx>().vel = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(1.6f, 3.2f), UnityEngine.Random.Range(-0.6f, 0.6f));
		}
	}

	public static void Shockwave(Vector3 pos, float radius)
	{
		GameObject gameObject = new GameObject("Shockwave");
		gameObject.transform.position = pos;
		gameObject.AddComponent<DistanceLimitedFx>();
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.sharedMaterial = LineMat();
		lineRenderer.loop = true;
		lineRenderer.useWorldSpace = true;
		int seg = (lineRenderer.positionCount = 40);
		float startWidth = (lineRenderer.endWidth = 0.35f);
		lineRenderer.startWidth = startWidth;
		Color startColor = (lineRenderer.endColor = new Color(1f, 0.8f, 0.4f));
		lineRenderer.startColor = startColor;
		ShockwaveFx shockwaveFx = gameObject.AddComponent<ShockwaveFx>();
		shockwaveFx.lr = lineRenderer;
		shockwaveFx.center = pos + Vector3.up * 0.12f;
		shockwaveFx.seg = seg;
		shockwaveFx.maxR = radius * 1.4f;
	}

	private static AudioClip MakeTone(float f0, float f1, float dur, float amp = 0.4f)
	{
		int num = Mathf.Max(1, (int)(44100f * dur));
		float[] array = new float[num];
		for (int i = 0; i < num; i++)
		{
			float num2 = (float)i / 44100f;
			float num3 = Mathf.Lerp(f0, f1, num2 / dur);
			array[i] = Mathf.Sin(MathF.PI * 2f * num3 * num2) * Mathf.Exp(-4f * num2 / dur) * amp;
		}
		AudioClip audioClip = AudioClip.Create("tone", num, 1, 44100, stream: false);
		audioClip.SetData(array, 0);
		return audioClip;
	}
}
