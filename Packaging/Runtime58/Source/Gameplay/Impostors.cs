using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Impostors
{
	public class Snap
	{
		public Material mat;

		public float size;

		public Vector3 center;

		public bool ok;
	}

	public const int SnapLayer = 21;

	private const int Res = 128;

	private static readonly Dictionary<int, Snap> snaps = new Dictionary<int, Snap>();

	private static Camera cam;

	public static int Budget = 3;

	public static bool LastDeferred;

	private static Mesh quad;

	public static Snap Get(int type)
	{
		LastDeferred = false;
		if (snaps.TryGetValue(type, out var value))
		{
			if (!value.ok)
			{
				return null;
			}
			return value;
		}
		if (Budget <= 0)
		{
			LastDeferred = true;
			return null;
		}
		Budget--;
		value = Bake(type);
		snaps[type] = value;
		if (!value.ok)
		{
			return null;
		}
		return value;
	}

	private static Snap Bake(int type)
	{
		Snap snap = new Snap();
		GameObject gameObject = null;
		RenderTexture renderTexture = null;
		try
		{
			gameObject = Models.BuildVisual(type, 1);
			if (gameObject == null)
			{
				return snap;
			}
			gameObject.transform.position = new Vector3(0f, -4000f, 0f);
			WorldCuller.SetLayerRecursive(gameObject, 21);
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>();
			if (componentsInChildren.Length == 0)
			{
				return snap;
			}
			Bounds bounds = componentsInChildren[0].bounds;
			Renderer[] array = componentsInChildren;
			foreach (Renderer renderer in array)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			if (cam == null)
			{
				GameObject gameObject2 = new GameObject("ImpostorCamera");
				Object.DontDestroyOnLoad(gameObject2);
				cam = gameObject2.AddComponent<Camera>();
				cam.enabled = false;
				cam.orthographic = true;
				cam.clearFlags = CameraClearFlags.Color;
				cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
				cam.cullingMask = 2097152;
				cam.allowHDR = false;
				cam.allowMSAA = false;
			}
			float num = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) * 0.6f + 0.2f;
			Vector3 normalized = new Vector3(0.45f, 0.35f, 1f).normalized;
			cam.transform.position = bounds.center + normalized * (num * 6f);
			cam.transform.LookAt(bounds.center);
			cam.orthographicSize = num;
			cam.nearClipPlane = 0.1f;
			cam.farClipPlane = num * 14f;
			renderTexture = RenderTexture.GetTemporary(128, 128, 16, RenderTextureFormat.ARGB32);
			cam.targetTexture = renderTexture;
			cam.Render();
			Texture2D texture2D = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: false);
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = renderTexture;
			texture2D.ReadPixels(new Rect(0f, 0f, 128f, 128f), 0, 0);
			texture2D.Apply();
			RenderTexture.active = active;
			cam.targetTexture = null;
			Color32[] pixels = texture2D.GetPixels32();
			int num2 = 0;
			for (int j = 0; j < pixels.Length; j += 7)
			{
				if (pixels[j].a > 20)
				{
					num2++;
				}
			}
			if (num2 < 10)
			{
				Object.Destroy(texture2D);
				return snap;
			}
			texture2D.wrapMode = TextureWrapMode.Clamp;
			Material material = new Material(GameBootstrap.LineShader());
			material.SetOverrideTag("RenderType", "TransparentCutout");
			if (material.HasProperty("_BaseMap"))
			{
				material.SetTexture("_BaseMap", texture2D);
			}
			if (material.HasProperty("_MainTex"))
			{
				material.SetTexture("_MainTex", texture2D);
			}
			material.mainTexture = texture2D;
			if (material.HasProperty("_AlphaClip"))
			{
				material.SetFloat("_AlphaClip", 1f);
				material.EnableKeyword("_ALPHATEST_ON");
			}
			if (material.HasProperty("_Cutoff"))
			{
				material.SetFloat("_Cutoff", 0.35f);
			}
			material.renderQueue = 2450;
			snap.mat = material;
			snap.size = num * 2f;
			snap.center = bounds.center - gameObject.transform.position;
			snap.ok = true;
			return snap;
		}
		catch
		{
			return snap;
		}
		finally
		{
			if (renderTexture != null)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
			if (gameObject != null)
			{
				Object.Destroy(gameObject);
			}
		}
	}

	public static GameObject Make(Buildable b)
	{
		Snap snap = Get(b.Type);
		if (snap == null)
		{
			return null;
		}
		if (quad == null)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
			FieldScene.Changed(gameObject);
			quad = gameObject.GetComponent<MeshFilter>().sharedMesh;
			Object.Destroy(gameObject);
		}
		GameObject gameObject2 = new GameObject("Impostor");
		if (GameBootstrap.World != null)
		{
			gameObject2.transform.SetParent(GameBootstrap.World, worldPositionStays: false);
		}
		gameObject2.AddComponent<MeshFilter>().sharedMesh = quad;
		MeshRenderer meshRenderer = gameObject2.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = snap.mat;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		gameObject2.transform.position = b.transform.position + b.transform.rotation * snap.center;
		gameObject2.transform.localScale = Vector3.one * snap.size;
		gameObject2.SetActive(value: false);
		return gameObject2;
	}
}
