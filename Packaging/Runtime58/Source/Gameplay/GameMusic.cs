using System;
using UnityEngine;

public class GameMusic : MonoBehaviour
{
	private const int Rate = 44100;

	private const float BaseVolume = 0.32f;

	private AudioSource _calm;

	private AudioSource _combat;

	private bool _menuMode;

	private static System.Random _rng = new System.Random(20260716);

	public static void Spawn(Transform parent)
	{
		GameObject gameObject = new GameObject("GameMusic");
		if (parent != null)
		{
			gameObject.transform.SetParent(parent);
		}
		gameObject.AddComponent<GameMusic>();
	}

	public static void SpawnMenu(Transform parent)
	{
		EngineerMenuMusic.Ensure();
	}

	public void Start()
	{
		if (FieldScore.GameReady(this))
		{
			_calm = MakeSource(BuildCalmTrack());
			_calm.Play();
			if (_menuMode)
			{
				_calm.volume = (UISettings.MusicOn ? 0.32f : 0f);
				return;
			}
			_combat = MakeSource(BuildCombatTrack());
			_combat.Play();
		}
	}

	private AudioSource MakeSource(AudioClip clip)
	{
		AudioSource audioSource = base.gameObject.AddComponent<AudioSource>();
		audioSource.clip = clip;
		audioSource.loop = true;
		audioSource.volume = 0f;
		audioSource.spatialBlend = 0f;
		audioSource.playOnAwake = false;
		audioSource.priority = 0;
		return audioSource;
	}

	private void Update()
	{
		if ((object)_calm != null)
		{
			if (_menuMode)
			{
				_calm.volume = Mathf.MoveTowards(_calm.volume, UISettings.MusicOn ? 0.32f : 0f, 0.6f * Time.deltaTime);
				return;
			}
			GameManager instance = GameManager.Instance;
			bool num = instance != null && !instance.IsPrep && !EndgameCinematic.Active;
			bool flag = EndgameCinematic.Active || !UISettings.MusicOn;
			float target = ((num && !flag) ? 0.32f : 0f);
			float target2 = ((!num && !flag) ? 0.32f : 0f);
			float maxDelta = 0.6f * Time.deltaTime;
			_combat.volume = Mathf.MoveTowards(_combat.volume, target, maxDelta);
			_calm.volume = Mathf.MoveTowards(_calm.volume, target2, maxDelta);
		}
	}

	private static float Midi(int m)
	{
		return 440f * Mathf.Pow(2f, (float)(m - 69) / 12f);
	}

	private AudioClip BuildCalmTrack()
	{
		return FieldScore.Clip(1);
	}

	private AudioClip BuildCombatTrack()
	{
		return FieldScore.Clip(2);
	}

	public static AudioClip BuildEngineerMenuTrack()
	{
		return FieldScore.Clip(0);
	}

	private static void AddTone(float[] buf, float freq, float start, float dur, float amp, int type)
	{
		int num = (int)(start * 44100f);
		int num2 = (int)(dur * 44100f);
		float num3 = 352.80002f;
		float num4 = 2646f;
		for (int i = 0; i < num2; i++)
		{
			int num5 = num + i;
			if (num5 >= 0 && num5 < buf.Length)
			{
				float num6 = freq * ((float)i / 44100f);
				float num7 = num6 - Mathf.Floor(num6);
				float num8 = type switch
				{
					1 => (num7 < 0.5f) ? 1f : (-1f), 
					2 => 2f * num7 - 1f, 
					3 => 4f * Mathf.Abs(num7 - 0.5f) - 1f, 
					_ => Mathf.Sin(MathF.PI * 2f * num6), 
				};
				float num9 = 1f;
				if ((float)i < num3)
				{
					num9 = (float)i / num3;
				}
				else if ((float)i > (float)num2 - num4)
				{
					num9 = (float)(num2 - i) / num4;
				}
				buf[num5] += num8 * amp * num9;
			}
		}
	}

	private static void AddKick(float[] buf, float start, float amp)
	{
		int num = (int)(start * 44100f);
		int num2 = 7056;
		float num3 = 0f;
		for (int i = 0; i < num2; i++)
		{
			int num4 = num + i;
			if (num4 >= 0 && num4 < buf.Length)
			{
				float num5 = (float)i / 44100f;
				float num6 = 45f + 110f * Mathf.Exp((0f - num5) * 30f);
				num3 += num6 / 44100f;
				float num7 = Mathf.Exp((0f - num5) * 16f);
				buf[num4] += Mathf.Sin(MathF.PI * 2f * num3) * amp * num7;
			}
		}
	}

	private static void AddHit(float[] buf, float start, float dur, float amp, bool bright)
	{
		int num = (int)(start * 44100f);
		int num2 = (int)(dur * 44100f);
		if (num2 < 1)
		{
			num2 = 1;
		}
		float num3 = 0f;
		float num4 = (bright ? 20f : 11f);
		for (int i = 0; i < num2; i++)
		{
			int num5 = num + i;
			if (num5 >= 0 && num5 < buf.Length)
			{
				float num6 = (float)(_rng.NextDouble() * 2.0 - 1.0);
				if (bright)
				{
					float num7 = num6 - num3;
					num3 = num6;
					num6 = num7;
				}
				float num8 = Mathf.Exp((0f - (float)i / (float)num2) * num4);
				buf[num5] += num6 * amp * num8;
			}
		}
	}

	public static AudioClip ToClip(float[] buf, string name)
	{
		for (int i = 0; i < buf.Length; i++)
		{
			buf[i] = Mathf.Clamp(buf[i], -0.97f, 0.97f);
		}
		AudioClip audioClip = AudioClip.Create(name, buf.Length, 1, 44100, stream: false);
		audioClip.SetData(buf, 0);
		return audioClip;
	}

	public static float[] MenuSamples()
	{
		float num = 15f / 26f;
		float[] array = new float[Mathf.RoundToInt(2822400f * num)];
		int[][] array2 = new int[4][]
		{
			new int[3] { 50, 53, 57 },
			new int[3] { 46, 50, 53 },
			new int[3] { 53, 57, 60 },
			new int[3] { 48, 52, 55 }
		};
		int[] array3 = new int[8] { 0, 7, 12, 3, 10, 7, 15, 12 };
		for (int i = 0; i < 16; i++)
		{
			int[] array4 = array2[i % 4];
			float num2 = (float)(i * 4) * num;
			int[] array5 = array4;
			foreach (int m in array5)
			{
				AddTone(array, Midi(m), num2, 4f * num, 0.052f, 0);
				AddTone(array, Midi(m) * 1.002f, num2, 4f * num, 0.023f, 3);
			}
			for (int k = 0; k < 8; k++)
			{
				float num3 = num2 + (float)k * 0.5f * num;
				AddTone(array, Midi(array4[0] - 12 + ((k % 4 == 3) ? 12 : 0)), num3, num * 0.42f, 0.12f, 3);
				AddTone(array, Midi(array4[0] + 12 + array3[k]), num3 + num * 0.18f, num * 0.34f, (i < 4) ? 0.018f : 0.032f, 0);
				AddHit(array, num3, 0.055f, (k % 2 == 0) ? 0.018f : 0.012f, bright: true);
			}
			for (int l = 0; l < 4; l++)
			{
				AddKick(array, num2 + (float)l * num, 0.18f);
			}
			AddHit(array, num2 + num, 0.14f, 0.065f, bright: false);
			AddHit(array, num2 + 3f * num, 0.14f, 0.065f, bright: false);
			if (i % 4 == 3)
			{
				AddTone(array, Midi(array4[2] + 12), num2 + 3f * num, num, 0.065f, 0);
			}
		}
		float[] array6 = (float[])array.Clone();
		int num4 = Mathf.RoundToInt(num * 0.75f * 44100f);
		for (int n = 0; n < array.Length; n++)
		{
			array[n] = (float)Math.Tanh((array6[n] + array6[(n - num4 + array.Length) % array.Length] * 0.26f + array6[(n - num4 * 2 + array.Length) % array.Length] * 0.11f) * 1.35f) * 0.8f;
		}
		float a = (array[0] + array[^1]) * 0.5f;
		for (int num5 = 0; num5 < 128; num5++)
		{
			float t = Mathf.SmoothStep(0f, 1f, (float)num5 / 127f);
			array[num5] = Mathf.Lerp(a, array[num5], t);
			int num6 = array.Length - 1 - num5;
			array[num6] = Mathf.Lerp(a, array[num6], t);
		}
		return array;
	}

	public static float[] CalmSamples()
	{
		float num = 0.90909094f;
		int num2 = 8;
		float num3 = (float)(num2 * 4) * num;
		float[] array = new float[(int)(44100f * num3)];
		int[][] array2 = new int[4][]
		{
			new int[3] { 45, 48, 52 },
			new int[3] { 41, 45, 48 },
			new int[3] { 48, 52, 55 },
			new int[3] { 43, 47, 50 }
		};
		for (int i = 0; i < num2; i++)
		{
			int[] array3 = array2[i % 4];
			float num4 = (float)(i * 4) * num;
			float dur = 4f * num;
			int[] array4 = array3;
			foreach (int num5 in array4)
			{
				AddTone(array, Midi(num5 + 12), num4, dur, 0.085f, 0);
			}
			AddTone(array, Midi(array3[0] - 12), num4, dur, 0.11f, 3);
			AddTone(array, Midi(array3[2] + 24), num4 + 2f * num, num * 1.2f, 0.05f, 0);
		}
		return array;
	}

	public static float[] CombatSamples()
	{
		float num = 0.4f;
		int num2 = 8;
		float num3 = (float)(num2 * 4) * num;
		float[] array = new float[(int)(44100f * num3)];
		int[] array2 = new int[4] { 45, 41, 43, 40 };
		for (int i = 0; i < num2; i++)
		{
			int num4 = array2[i % 4];
			float num5 = (float)(i * 4) * num;
			bool flag = i % 8 >= 4;
			for (int j = 0; j < 4; j++)
			{
				AddKick(array, num5 + (float)j * num, 0.55f);
			}
			if (flag)
			{
				AddKick(array, num5 + 3.5f * num, 0.45f);
			}
			AddHit(array, num5 + 1f * num, 0.13f, 0.3f, bright: false);
			AddHit(array, num5 + 3f * num, 0.13f, 0.3f, bright: false);
			int num6 = (flag ? 16 : 8);
			for (int k = 0; k < num6; k++)
			{
				float num7 = 4f * num / (float)num6;
				float amp = ((k % 2 == 0) ? 0.055f : 0.032f);
				AddHit(array, num5 + (float)k * num7, 0.03f, amp, bright: true);
			}
			for (int l = 0; l < 8; l++)
			{
				int m = num4 - 12;
				if (l == 3 || l == 6)
				{
					m = num4;
				}
				AddTone(array, Midi(m), num5 + (float)l * num * 0.5f, num * 0.45f, 0.16f, 2);
			}
			if (flag)
			{
				int[] array3 = new int[4]
				{
					num4,
					num4 + 3,
					num4 + 7,
					num4 + 12
				};
				for (int n = 0; n < 16; n++)
				{
					AddTone(array, Midi(array3[n % 4] + 12), num5 + (float)n * num * 0.25f, num * 0.2f, 0.06f, 1);
				}
				int[] array4 = new int[4]
				{
					num4 + 12,
					num4 + 19,
					num4 + 15,
					num4 + 17
				};
				for (int num8 = 0; num8 < 4; num8++)
				{
					AddTone(array, Midi(array4[num8]), num5 + (float)num8 * num, num * 0.9f, 0.09f, 3);
				}
			}
		}
		return array;
	}
}
