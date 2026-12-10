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
	private readonly System.Random random = new System.Random();
	private Material wallpaperMaterial;
	private int left = -1, right, nextLeft, nextRight;
	private float pairStart;
	private const float Interval = 8f;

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
				Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGB24, false);
				if (!texture2D.LoadImage(File.ReadAllBytes(array[i]), true))
				{
					throw new Exception("Cannot decode menu art " + array[i]);
				}
				art[i] = texture2D;
				Captured++;
			}
			Debug.Log("Menu wallpapers loaded: " + Captured);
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

	// Reservoir sampling picks uniformly from the eligible pictures.
	private int PickWallpaper(int skipA, int skipB, int skipC = -1)
	{
		int selected = -1, count = 0;
		for (int i = 0; i < Captured; i++) {
			if (i == skipA || i == skipB || i == skipC) continue;
			if (random.Next(++count) == 0) selected = i;
		}
		return selected;
	}

	private void ChooseNextPair()
	{
		nextLeft = PickWallpaper(left, right);
		nextRight = PickWallpaper(left, right, nextLeft);
		if (nextRight < 0) nextRight = left; // Three-camera fallback.
	}

	public void DrawMainWallpapers()
	{
		if (Event.current.type != EventType.Repaint || Captured < 3) return;
		float now = Time.unscaledTime;
		if (left < 0) {
			left = PickWallpaper(-1, -1);
			right = PickWallpaper(left, -1);
			ChooseNextPair();
			pairStart = now;
			wallpaperMaterial = new Material(Shader.Find("Sprites/Default"));
		}
		if (now - pairStart >= Interval) {
			left = nextLeft;
			right = nextRight;
			ChooseNextPair();
			pairStart = now;
		}
		float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.25f, Interval, now - pairStart));
		const float top = .375f, bottom = .245f, border = .012f;
		bool previousSrgbWrite = GL.sRGBWrite;
		GL.PushMatrix();
		try {
			GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
			GL.LoadOrtho();
			DrawPane(art[right], top, bottom, 1, 1, Color.white);
			if (blend > 0) DrawPane(art[nextRight], top, bottom, 1, 1, new Color(1,1,1,blend));
			Color shade = new Color(.72f,.72f,.72f,1);
			if (GL.sRGBWrite) shade = shade.linear;
			DrawPane(art[left], 0, 0, top, bottom, shade);
			shade.a = blend;
			if (blend > 0) DrawPane(art[nextLeft], 0, 0, top, bottom, shade);
			Color ink = new Color(.025f,.03f,.035f);
			DrawPane(Texture2D.whiteTexture, top-border, bottom-border, top, bottom, GL.sRGBWrite ? ink.linear : ink);
		} finally {
			GL.PopMatrix();
			GL.sRGBWrite = previousSrgbWrite;
		}
	}

	private void DrawPane(Texture photo, float topLeft, float bottomLeft, float topRight, float bottomRight, Color tint)
	{
		float xMin = Mathf.Min(topLeft, bottomLeft);
		float width = Mathf.Max(topRight, bottomRight) - xMin;
		float aspect = width * Screen.width / Screen.height;
		float photoAspect = (float)photo.width / photo.height;
		float uSpan = Mathf.Min(1, aspect / photoAspect);
		float vSpan = Mathf.Min(1, photoAspect / aspect);
		wallpaperMaterial.mainTexture = photo;
		if (!wallpaperMaterial.SetPass(0)) return;
		GL.Begin(GL.QUADS);
		GL.Color(tint);
		Vertex(bottomLeft, 0); Vertex(topLeft, 1); Vertex(topRight, 1); Vertex(bottomRight, 0);
		GL.End();
		void Vertex(float x, float y) {
			GL.TexCoord2(.5f + ((x-xMin)/width-.5f)*uSpan, .5f+(y-.5f)*vSpan);
			GL.Vertex3(x,y,0);
		}
	}

	private void OnDestroy()
	{
		if (wallpaperMaterial) Destroy(wallpaperMaterial);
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
