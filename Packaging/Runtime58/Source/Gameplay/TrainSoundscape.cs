using System;
using UnityEngine;

public sealed class TrainSoundscape : MonoBehaviour
{
	public AudioSource Travel;

	public AudioSource Finale;

	public AudioSource Rolling;

	private DeathTrain train;

	private float finaleStarted = -1f;

	private static AudioClip travelClip;

	private static AudioClip finaleClip;

	private static AudioClip rollingClip;

	private AudioSource Source(AudioClip clip)
	{
		AudioSource audioSource = base.gameObject.AddComponent<AudioSource>();
		audioSource.clip = clip;
		audioSource.loop = true;
		audioSource.playOnAwake = false;
		audioSource.spatialBlend = 0f;
		audioSource.priority = 8;
		audioSource.volume = 0f;
		return audioSource;
	}

	private void Awake()
	{
		train = GetComponent<DeathTrain>();
		if (travelClip == null)
		{
			travelClip = Compose(victory: false);
		}
		if (finaleClip == null)
		{
			finaleClip = Compose(victory: true);
		}
		if (rollingClip == null)
		{
			rollingClip = RailLoop();
		}
		Travel = Source(travelClip);
		Finale = Source(finaleClip);
		Rolling = Source(rollingClip);
	}

	private void Update()
	{
		if (train == null)
		{
			return;
		}
		if (train.Ending && finaleStarted < 0f)
		{
			finaleStarted = Time.unscaledTime;
		}
		int num;
		float num2;
		if (UISettings.MusicOn)
		{
			if (!(CustomMusic.Instance == null))
			{
				num = ((!CustomMusic.Instance.IsPlaying) ? 1 : 0);
				if (num == 0)
				{
					goto IL_0096;
				}
			}
			else
			{
				num = 1;
			}
			if (train.Ending || train.Won)
			{
				num2 = Mathf.Lerp(0.15f, 0.34f, Mathf.Clamp01((Time.unscaledTime - finaleStarted) / 18f));
				goto IL_00c6;
			}
		}
		else
		{
			num = 0;
		}
		goto IL_0096;
		IL_0096:
		num2 = 0f;
		goto IL_00c6;
		IL_00c6:
		float num3 = num2;
		float num4 = ((num == 0 || train.Ending || train.Won) ? 0f : ((train.AliveTotal > 0) ? 0.3f : 0.25f));
		if (!GameRoot.IsPlaying)
		{
			num4 *= 0.35f;
			num3 *= 0.35f;
		}
		Fade(Travel, num4, 0.35f);
		Fade(Finale, train.Won ? (num3 * 0.5f) : num3, 0.18f);
		float num5 = (train.Ending ? 6f : train.Speed);
		Rolling.pitch = Mathf.Lerp(0.65f, 1.4f, Mathf.Clamp01(num5 / 8f));
		Fade(Rolling, GameRoot.IsPlaying ? Mathf.Lerp(0.025f, 0.1f, Mathf.Clamp01(num5 / 8f)) : 0f, 0.25f);
	}

	private void Fade(AudioSource source, float level, float rate)
	{
		if (level > 0f && !source.isPlaying)
		{
			source.Play();
		}
		source.volume = Mathf.MoveTowards(source.volume, level, rate * Time.unscaledDeltaTime);
		if (level == 0f && source.volume < 0.0001f && source.isPlaying)
		{
			source.Pause();
		}
	}

	private static AudioClip Compose(bool victory)
	{
		double num = 60.0 / (double)(victory ? 92 : 84);
		double num2 = 32.0 * num;
		int num3 = (int)(24000.0 * num2);
		float[] array = new float[num3];
		int[] array2 = ((!victory) ? new int[8] { 40, 40, 36, 38, 40, 43, 38, 35 } : new int[8] { 40, 43, 48, 47, 40, 43, 45, 47 });
		int[] array3 = ((!victory) ? new int[8] { 64, 0, 67, 62, 59, 0, 57, 59 } : new int[8] { 64, 67, 71, 76, 74, 71, 67, 64 });
		for (int i = 0; i < num3; i++)
		{
			double num4 = (double)i / 24000.0;
			double num5 = num4 / num;
			double num6 = num5 % 1.0;
			double num7 = num5 % 4.0 / 4.0;
			int num8 = (int)(num5 / 4.0) % 8;
			int num9 = array2[num8];
			double num10 = 440.0 * Math.Pow(2.0, (double)(num9 - 69) / 12.0);
			double num11 = Math.Sin(Math.PI * num7);
			num11 *= num11;
			double num12 = (Math.Sin(Math.PI * 2.0 * num10 * num4) + 0.35 * Math.Sin(Math.PI * 2.0 * num10 * 1.5 * num4) + 0.18 * Math.Sin(Math.PI * 2.0 * num10 * 2.0 * num4)) * 0.11 * num11;
			double num13 = Math.Sin(Math.PI * 2.0 * num10 * 0.5 * num4) * Math.Exp((0.0 - num6) * 7.0) * 0.11;
			int num14 = array3[(int)(num5 / 2.0) % 8];
			double num15 = num5 % 2.0 / 2.0;
			double num16 = ((num14 == 0) ? 0.0 : (Math.Sin(Math.PI * 880.0 * Math.Pow(2.0, (double)(num14 - 69) / 12.0) * num4) * Math.Sin(Math.PI * num15) * Math.Exp((0.0 - num15) * 2.0) * 0.09));
			double num17 = Math.Sin(Math.PI * 2.0 * (48.0 * num6 + 18.0 * (1.0 - Math.Exp((0.0 - num6) * 18.0)))) * Math.Exp((0.0 - num6) * 20.0) * 0.14;
			double num18 = Math.Sin(Math.PI * 3462.0 * num4) * Math.Sin(Math.PI * 4798.0 * num4) * Math.Exp((0.0 - num5 % 0.5) * 45.0) * 0.025;
			double num19 = Math.Min(1.0, Math.Min(num4 / 0.015, (num2 - num4) / 0.015));
			double num20 = (num12 + num13 + num16 + num17 + num18) * (victory ? 1.15 : 1.0) * num19;
			array[i] = (float)(Math.Tanh(num20 * 1.3) * 0.7);
		}
		array[0] = (array[num3 - 1] = 0f);
		AudioClip audioClip = AudioClip.Create(victory ? "Original bastion arrival crescendo" : "Original death train desert score", num3, 1, 24000, stream: false);
		audioClip.SetData(array, 0);
		return audioClip;
	}

	private static AudioClip RailLoop()
	{
		float[] array = new float[96000];
		uint num = 73219u;
		float num2 = 0f;
		for (int i = 0; i < array.Length; i++)
		{
			double num3 = (double)i / 24000.0;
			num = 1664525 * num + 1013904223;
			float num4 = (float)((num >> 8) & 0xFFFF) / 32768f - 1f;
			num2 = num2 * 0.94f + num4 * 0.06f;
			double num5 = num3 % 0.5;
			float num6 = (float)(Math.Sin(Math.PI * 360.0 * num5) * Math.Exp((0.0 - num5) * 65.0));
			float num7 = Mathf.Min(1f, Mathf.Min((float)i / 480f, (float)(array.Length - 1 - i) / 480f));
			array[i] = (num2 * 0.3f + num6 * 0.24f + (float)Math.Sin(num3 * 2.0 * Math.PI * 42.0) * 0.09f) * num7;
		}
		AudioClip audioClip = AudioClip.Create("Original mechanical rail rhythm and desert wind", array.Length, 1, 24000, stream: false);
		audioClip.SetData(array, 0);
		return audioClip;
	}
}
