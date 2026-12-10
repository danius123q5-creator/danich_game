using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(1210)]
public sealed class FieldBirdAmbience : MonoBehaviour
{
	private const int ClipCount = 10;

	private AudioClip[] clips;

	private AudioSource voice;

	private Transform sampledWorld;

	private FieldForestVisualInfo[] trees;

	private float nextCall;

	private float nextSurvey;

	private int lastClip = -1;

	private int nearby;

	private readonly System.Random rng = new System.Random();

	private Vector3 perch;

	internal AudioSource Voice => voice;

	internal int Nearby => nearby;

	internal int Available
	{
		get
		{
			if (clips != null)
			{
				return clips.Length;
			}
			return 0;
		}
	}

	internal static bool ForestMap(int variant)
	{
		if (variant != 0 && variant != 1)
		{
			return variant == 7;
		}
		return true;
	}

	internal static float DayGain(float night)
	{
		return Mathf.Lerp(1f, 0.06f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.93f, night)));
	}

	internal static float Interval(float night, float roll)
	{
		return Mathf.Lerp(5f, 13f, roll) * Mathf.Lerp(1f, 3.2f, Mathf.Clamp01(night));
	}

	internal void Due()
	{
		nextCall = 0f;
		nextSurvey = 0f;
	}

	private void Awake()
	{
		GameObject gameObject = new GameObject("Forest bird ambience (CC0)");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		voice = gameObject.AddComponent<AudioSource>();
		voice.playOnAwake = false;
		voice.loop = false;
		voice.spatialBlend = 1f;
		voice.dopplerLevel = 0f;
		voice.rolloffMode = AudioRolloffMode.Linear;
		voice.minDistance = 9f;
		voice.maxDistance = 55f;
		voice.priority = 180;
		voice.ignoreListenerPause = false;
		voice.ignoreListenerVolume = false;
	}

	private static AudioClip Decode(int id)
	{
		string text = "FieldBird" + id.ToString("00") + ".wav";
		using Stream stream = typeof(FieldBirdAmbience).Assembly.GetManifestResourceStream(text);
		if (stream == null)
		{
			throw new InvalidDataException("Missing " + text);
		}
		using BinaryReader binaryReader = new BinaryReader(stream);
		if (new string(binaryReader.ReadChars(4)) != "RIFF")
		{
			throw new InvalidDataException(text + " RIFF");
		}
		binaryReader.ReadUInt32();
		if (new string(binaryReader.ReadChars(4)) != "WAVE")
		{
			throw new InvalidDataException(text + " WAVE");
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		byte[] array = null;
		while (stream.Position + 8 <= stream.Length)
		{
			string text2 = new string(binaryReader.ReadChars(4));
			int num5 = binaryReader.ReadInt32();
			if (num5 < 0 || stream.Position + num5 > stream.Length)
			{
				throw new InvalidDataException(text + " chunk");
			}
			long num6 = stream.Position + num5;
			if (text2 == "fmt " && num5 >= 16)
			{
				num4 = binaryReader.ReadUInt16();
				num = binaryReader.ReadUInt16();
				num2 = binaryReader.ReadInt32();
				binaryReader.ReadUInt32();
				binaryReader.ReadUInt16();
				num3 = binaryReader.ReadUInt16();
			}
			if (text2 == "data")
			{
				array = binaryReader.ReadBytes(num5);
			}
			stream.Position = Math.Min(stream.Length, num6 + (num5 & 1));
		}
		if (num4 != 1 || num != 1 || num3 != 16 || num2 < 8000 || array == null || array.Length < num2)
		{
			throw new InvalidDataException(text + " PCM");
		}
		float[] array2 = new float[array.Length / 2];
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0.05f;
		float num10 = Mathf.Exp(MathF.PI * -310f / (float)num2);
		for (int i = 0; i < array2.Length; i++)
		{
			float num11 = (float)(short)(array[i * 2] | (array[i * 2 + 1] << 8)) / 32768f;
			num8 = num10 * (num8 + num11 - num7);
			num7 = num11;
			array2[i] = num8;
			num9 = Mathf.Max(num9, Mathf.Abs(num8));
		}
		int num12 = Mathf.Min(num2 / 20, array2.Length / 4);
		for (int j = 0; j < array2.Length; j++)
		{
			array2[j] *= 0.82f / num9 * Mathf.Min(1f, (float)Mathf.Min(j, array2.Length - 1 - j) / (float)num12);
		}
		AudioClip audioClip = AudioClip.Create("Forest bird field recording " + id, array2.Length, 1, num2, stream: false);
		if (!audioClip.SetData(array2, 0))
		{
			UnityEngine.Object.Destroy(audioClip);
			throw new InvalidDataException(text + " could not load");
		}
		return audioClip;
	}

	private bool LoadClips()
	{
		if (clips != null)
		{
			return clips.Length != 0;
		}
		List<AudioClip> list = new List<AudioClip>();
		for (int i = 1; i <= 10; i++)
		{
			try
			{
				list.Add(Decode(i));
			}
			catch (Exception ex)
			{
				Debug.LogWarning("Bird ambience: " + ex.Message);
			}
		}
		clips = list.ToArray();
		return clips.Length != 0;
	}

	private void Survey(Vector3 eye)
	{
		nearby = 0;
		if (trees == null)
		{
			return;
		}
		FieldForestVisualInfo[] array = trees;
		foreach (FieldForestVisualInfo fieldForestVisualInfo in array)
		{
			if (!fieldForestVisualInfo || !fieldForestVisualInfo.gameObject.activeInHierarchy || fieldForestVisualInfo.VisualHeight < 2f)
			{
				continue;
			}
			Vector3 position = fieldForestVisualInfo.transform.position;
			float num = position.x - eye.x;
			float num2 = position.z - eye.z;
			float num3 = num * num + num2 * num2;
			if (num3 < 64f || num3 > 1225f)
			{
				continue;
			}
			Vector3 vector = position + Vector3.up * Mathf.Clamp(fieldForestVisualInfo.VisualHeight * 0.64f, 2f, 12f);
			if (!((vector - eye).sqrMagnitude > 2500f))
			{
				nearby++;
				if (rng.Next(nearby) == 0)
				{
					perch = vector;
				}
			}
		}
	}

	private void Silence()
	{
		if ((bool)voice && voice.isPlaying)
		{
			voice.Stop();
		}
		nearby = 0;
		nextCall = 0f;
		nextSurvey = 0f;
	}

	internal void Tick()
	{
		Transform world = GameBootstrap.World;
		Camera main = Camera.main;
		bool flag = (bool)world && GameRoot.IsPlaying && !GameRoot.InMenu && !DeathTrain.Active && ForestMap(GameBootstrap.MapVariant);
		if (!flag || !main || Time.timeScale <= 0f || AudioListener.pause || AudioListener.volume <= 0.001f || UISettings.SfxVolume <= 0.001f)
		{
			Silence();
			if (!flag)
			{
				sampledWorld = null;
				trees = null;
			}
			return;
		}
		if (sampledWorld != world)
		{
			Silence();
			sampledWorld = world;
			trees = world.GetComponentsInChildren<FieldForestVisualInfo>(includeInactive: true);
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime >= nextSurvey)
		{
			Survey(main.transform.position);
			nextSurvey = unscaledTime + 2f;
		}
		if (nearby < 3)
		{
			if (voice.isPlaying)
			{
				voice.Stop();
			}
			nextCall = unscaledTime + 2f;
			return;
		}
		float night = DayNight.Night01;
		voice.volume = 0.24f * Mathf.Clamp01(UISettings.SfxVolume) * DayGain(night);
		if (nextCall <= 0f)
		{
			nextCall = unscaledTime + 1.5f;
		}
		else
		{
			if (unscaledTime < nextCall || voice.isPlaying)
			{
				return;
			}
			Survey(main.transform.position);
			nextSurvey = unscaledTime + 2f;
			if (nearby < 3)
			{
				nextCall = unscaledTime + 2f;
			}
			else if (LoadClips())
			{
				int num = rng.Next(clips.Length);
				if (clips.Length > 1 && num == lastClip)
				{
					num = (num + 1) % clips.Length;
				}
				lastClip = num;
				voice.transform.position = perch;
				voice.pitch = 0.93f + (float)rng.NextDouble() * 0.14f;
				voice.clip = clips[num];
				voice.Play();
				nextCall = unscaledTime + voice.clip.length / voice.pitch + Interval(night, (float)rng.NextDouble());
			}
		}
	}

	private void Update()
	{
		Tick();
	}

	private void OnDisable()
	{
		Silence();
	}

	private void OnDestroy()
	{
		if (clips == null)
		{
			return;
		}
		AudioClip[] array = clips;
		foreach (AudioClip audioClip in array)
		{
			if ((bool)audioClip)
			{
				UnityEngine.Object.Destroy(audioClip);
			}
		}
	}
}
