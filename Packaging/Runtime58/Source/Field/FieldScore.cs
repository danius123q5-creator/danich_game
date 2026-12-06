using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

public static class FieldScore
{
	private static Task<float[][]> samples;

	private static readonly string[] names = new string[3] { "Zombie Engineer - original industrial night drive", "music_calm", "music_combat" };

	private static readonly AudioClip[] clips = new AudioClip[3];

	private static void Begin()
	{
		if (samples == null)
		{
			samples = Task.Run(() => new float[3][]
			{
				GameMusic.MenuSamples(),
				GameMusic.CalmSamples(),
				GameMusic.CombatSamples()
			});
		}
	}

	public static AudioClip Clip(int index)
	{
		if ((bool)clips[index])
		{
			return clips[index];
		}
		Begin();
		float[][] result = samples.GetAwaiter().GetResult();
		clips[index] = GameMusic.ToClip(result[index], names[index]);
		result[index] = null;
		return clips[index];
	}

	public static bool MenuReady(EngineerMenuMusic music)
	{
		Begin();
		if (samples.IsCompleted)
		{
			return true;
		}
		music.StartCoroutine(Wait(music, null));
		return false;
	}

	public static bool GameReady(GameMusic music)
	{
		Begin();
		if (samples.IsCompleted)
		{
			return true;
		}
		music.StartCoroutine(Wait(null, music));
		return false;
	}

	private static IEnumerator Wait(EngineerMenuMusic menu, GameMusic game)
	{
		while (!samples.IsCompleted)
		{
			yield return null;
		}
		if ((bool)menu)
		{
			menu.Awake();
		}
		if ((bool)game)
		{
			game.Start();
		}
	}
}
