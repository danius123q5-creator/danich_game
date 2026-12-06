using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed class EngineerMenuArt : MonoBehaviour
{
	public static EngineerMenuArt Current;

	public Camera source;

	private Texture[] art = new Texture[3];

	private float start;

	public int Captured { get; private set; }

	private void Awake()
	{
		Current = this;
	}

	private IEnumerator Start()
	{
		string path = Path.Combine(Application.streamingAssetsPath, "EngineerMenuArt");
		string[] array = (Directory.Exists(path) ? Directory.GetFiles(path, "*.png") : new string[0]);
		Array.Sort(array, StringComparer.Ordinal);
		if (array.Length >= 3)
		{
			art = new Texture[array.Length];
			for (int i = 0; i < array.Length; i++)
			{
				Texture2D texture2D = new Texture2D(2, 2);
				if (!texture2D.LoadImage(File.ReadAllBytes(array[i])))
				{
					throw new Exception("Cannot decode menu art " + array[i]);
				}
				art[i] = texture2D;
				Captured++;
			}
			start = Time.unscaledTime;
			yield break;
		}
		yield return new WaitForSecondsRealtime(0.6f);
		GameObject go = new GameObject("ArtCapture");
		go.transform.SetParent(base.transform, worldPositionStays: false);
		Camera c = go.AddComponent<Camera>();
		c.CopyFrom(source);
		c.enabled = false;
		c.fieldOfView = 48f;
		Vector3[] eyes = new Vector3[3]
		{
			new Vector3(2f, 12f, -23f),
			new Vector3(36f, 7f, -12f),
			new Vector3(-13f, 6f, 4f)
		};
		Vector3[] aims = new Vector3[3]
		{
			new Vector3(13f, 2f, 9f),
			new Vector3(19f, 1.8f, 8f),
			new Vector3(5f, 2f, 17f)
		};
		for (int j = 0; j < 3; j++)
		{
			RenderTexture renderTexture = new RenderTexture(1280, 720, 24)
			{
				name = "Zombie Engineer original menu art " + j
			};
			renderTexture.Create();
			art[j] = renderTexture;
			c.targetTexture = renderTexture;
			c.transform.position = eyes[j];
			c.transform.LookAt(aims[j]);
			c.Render();
			Captured++;
			yield return null;
		}
		UnityEngine.Object.Destroy(go);
		start = Time.unscaledTime;
	}

	public void Draw(Rect rect)
	{
		if (Captured >= 3)
		{
			float num = (Time.unscaledTime - start) / 8f;
			int num2 = Mathf.FloorToInt(num) % art.Length;
			float value = num - Mathf.Floor(num);
			GUI.color = Color.white;
			GUI.DrawTexture(rect, art[num2], ScaleMode.ScaleAndCrop);
			float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, value));
			GUI.color = new Color(1f, 1f, 1f, a);
			GUI.DrawTexture(rect, art[(num2 + 1) % art.Length], ScaleMode.ScaleAndCrop);
			GUI.color = Color.white;
		}
	}

	private void OnDestroy()
	{
		if (Current == this)
		{
			Current = null;
		}
		Texture[] array = art;
		foreach (Texture texture in array)
		{
			if (texture != null)
			{
				if (texture is RenderTexture renderTexture)
				{
					renderTexture.Release();
				}
				UnityEngine.Object.Destroy(texture);
			}
		}
	}
}
