using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class FieldWaterReflection : MonoBehaviour
{
	private Camera mirror;

	private RenderTexture image;

	private Mesh mesh;

	private Mesh baseMesh;

	private Mesh glintMesh;

	private MeshRenderer overlay;

	private MeshRenderer glint;

	private Renderer water;

	private Material material;

	private Material baseWaterMaterial;

	private Material glintMaterial;

	private Vector3[] world;

	private Vector2[] uv;

	private Vector2[] baseUV;

	private Vector2[] animatedUV;

	private Color32[] reflectionTint;

	private Color32[] shoreTint;

	private Color32[] glintTint;

	private float next;

	private float nextBaseWave;

	private float level;

	public static void Attach(GameObject go)
	{
		if ((bool)go && !FieldCinematography.LegacyLight && !FieldTerrainVegetation.Disabled && !go.GetComponent<FieldWaterReflection>())
		{
			go.AddComponent<FieldWaterReflection>();
		}
	}

	private static Mesh Subdivide(Mesh original)
	{
		Vector3[] vertices = original.vertices;
		int[] triangles = original.triangles;
		List<Vector3> list = new List<Vector3>();
		List<int> list2 = new List<int>();
		for (int i = 0; i < triangles.Length; i += 3)
		{
			Vector3 vector = vertices[triangles[i]];
			Vector3 vector2 = vertices[triangles[i + 1]];
			Vector3 vector3 = vertices[triangles[i + 2]];
			_ = list.Count;
			int[] array = new int[11];
			for (int j = 0; j <= 10; j++)
			{
				array[j] = list.Count;
				for (int k = 0; k <= 10 - j; k++)
				{
					list.Add(vector + (vector2 - vector) * ((float)k / 10f) + (vector3 - vector) * ((float)j / 10f));
				}
			}
			for (int l = 0; l < 10; l++)
			{
				for (int m = 0; m < 10 - l; m++)
				{
					int num = array[l] + m;
					int num2 = array[l] + m + 1;
					int num3 = array[l + 1] + m;
					list2.AddRange(new int[3] { num, num2, num3 });
					if (m < 10 - l - 1)
					{
						list2.AddRange(new int[3]
						{
							num2,
							array[l + 1] + m + 1,
							num3
						});
					}
				}
			}
		}
		Mesh mesh = new Mesh();
		if (list.Count > 65535)
		{
			mesh.indexFormat = IndexFormat.UInt32;
		}
		mesh.SetVertices(list);
		mesh.SetTriangles(list2, 0);
		mesh.RecalculateBounds();
		return mesh;
	}

	private void Awake()
	{
		water = GetComponent<Renderer>();
		if ((bool)water)
		{
			baseWaterMaterial = water.sharedMaterial;
		}
		MeshFilter component = GetComponent<MeshFilter>();
		Shader shader = Shader.Find("Sprites/Default");
		if (!water || !component || !component.sharedMesh || !shader)
		{
			base.enabled = false;
			return;
		}
		level = water.bounds.center.y;
		if ((bool)GetComponent<FieldWaterShore>())
		{
			baseMesh = component.sharedMesh;
			baseUV = baseMesh.uv;
			animatedUV = new Vector2[baseUV.Length];
		}
		mesh = (GetComponent<FieldWaterShore>() ? UnityEngine.Object.Instantiate(component.sharedMesh) : Subdivide(component.sharedMesh));
		mesh.name = "Water reflection surface";
		shoreTint = mesh.colors32;
		Vector3[] vertices = mesh.vertices;
		world = new Vector3[vertices.Length];
		uv = new Vector2[vertices.Length];
		reflectionTint = new Color32[vertices.Length];
		glintTint = new Color32[vertices.Length];
		for (int i = 0; i < vertices.Length; i++)
		{
			world[i] = base.transform.TransformPoint(vertices[i]);
		}
		GameObject gameObject = new GameObject("Planar lake reflection");
		gameObject.layer = 2;
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.position += Vector3.up * 0.003f;
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		overlay = gameObject.AddComponent<MeshRenderer>();
		overlay.shadowCastingMode = ShadowCastingMode.Off;
		overlay.receiveShadows = false;
		overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
		material = new Material(shader)
		{
			name = "Water reflection overlay",
			color = new Color(0.87f, 0.95f, 1f, 0.32f),
			renderQueue = 3001
		};
		overlay.sharedMaterial = material;
		overlay.enabled = false;
		glintMesh = UnityEngine.Object.Instantiate(mesh);
		glintMesh.name = "Water sun glints";
		GameObject gameObject2 = new GameObject("Water sunlight sheen");
		gameObject2.layer = 2;
		gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject2.transform.position += Vector3.up * 0.005f;
		gameObject2.AddComponent<MeshFilter>().sharedMesh = glintMesh;
		glint = gameObject2.AddComponent<MeshRenderer>();
		glint.shadowCastingMode = ShadowCastingMode.Off;
		glint.receiveShadows = false;
		glint.reflectionProbeUsage = ReflectionProbeUsage.Off;
		glintMaterial = new Material(shader)
		{
			name = "Water sunlight highlights",
			color = new Color(1f, 0.94f, 0.76f, 0.72f),
			mainTexture = Texture2D.whiteTexture,
			renderQueue = 3002
		};
		glint.sharedMaterial = glintMaterial;
		glint.enabled = false;
		GameObject gameObject3 = new GameObject("Planar water camera");
		gameObject3.transform.SetParent(base.transform, worldPositionStays: false);
		mirror = gameObject3.AddComponent<Camera>();
		mirror.enabled = false;
		image = new RenderTexture(768, 432, 16, RenderTextureFormat.ARGB32)
		{
			name = "Planar water reflection",
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp
		};
		image.Create();
		material.mainTexture = image;
	}

	private void LateUpdate()
	{
		Camera main = Camera.main;
		if ((bool)main && (bool)water && water.bounds.SqrDistance(main.transform.position) < 6400f && (bool)baseMesh && baseUV.Length == animatedUV.Length && GameRoot.IsPlaying && !DayNight.Thermal && Time.unscaledTime >= nextBaseWave)
		{
			float unscaledTime = Time.unscaledTime;
			nextBaseWave = unscaledTime + 0.085f;
			Vector2 vector = new Vector2(unscaledTime * 0.013f, unscaledTime * 0.008f);
			for (int i = 0; i < baseUV.Length; i++)
			{
				animatedUV[i] = baseUV[i] + vector;
			}
			baseMesh.uv = animatedUV;
		}
		Refresh(main, force: false);
	}

	public void Refresh(Camera source, bool force)
	{
		if (!mirror || !overlay || !water)
		{
			return;
		}
		if (!source || GameRoot.InMenu || !GameRoot.IsPlaying || DayNight.Thermal || (bool)DeathTrain.Active || source.transform.position.y < level + 0.1f || water.bounds.SqrDistance(source.transform.position) > 3600f)
		{
			overlay.enabled = false;
			if ((bool)glint)
			{
				glint.enabled = false;
			}
		}
		else if (!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(source), water.bounds))
		{
			overlay.enabled = false;
			if ((bool)glint)
			{
				glint.enabled = false;
			}
		}
		else
		{
			if (!force && Time.unscaledTime < next)
			{
				return;
			}
			next = Time.unscaledTime + 0.22f;
			mirror.CopyFrom(source);
			mirror.enabled = false;
			mirror.targetTexture = image;
			mirror.cullingMask = source.cullingMask & -5;
			mirror.allowMSAA = false;
			mirror.allowHDR = false;
			mirror.useOcclusionCulling = false;
			mirror.depth = -100f;
			mirror.clearFlags = CameraClearFlags.Skybox;
			mirror.farClipPlane = Mathf.Min(source.farClipPlane, 200f);
			Vector3 position = source.transform.position;
			Matrix4x4 identity = Matrix4x4.identity;
			identity.m11 = -1f;
			identity.m13 = 2f * level;
			mirror.transform.SetPositionAndRotation(new Vector3(position.x, 2f * level - position.y, position.z), Quaternion.LookRotation(Vector3.Reflect(source.transform.forward, Vector3.up), Vector3.Reflect(source.transform.up, Vector3.up)));
			mirror.worldToCameraMatrix = source.worldToCameraMatrix * identity;
			mirror.ResetProjectionMatrix();
			Matrix4x4 worldToCameraMatrix = mirror.worldToCameraMatrix;
			Vector3 lhs = worldToCameraMatrix.MultiplyPoint(new Vector3(0f, level + 0.03f, 0f));
			Vector3 normalized = worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
			mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(normalized.x, normalized.y, normalized.z, 0f - Vector3.Dot(lhs, normalized)));
			float unscaledTime = Time.unscaledTime;
			float num = 1f - Mathf.SmoothStep(0f, 1f, DayNight.Night01);
			Light sunLight = GameBootstrap.SunLight;
			Vector3 vector = (sunLight ? (-sunLight.transform.forward) : Vector3.down);
			bool flag = num > 0.14f && vector.y > 0.035f;
			for (int i = 0; i < world.Length; i++)
			{
				Vector3 vector2 = mirror.WorldToViewportPoint(world[i]);
				Vector3 vector3 = world[i];
				float num2 = unscaledTime;
				float num3 = Mathf.Sin(vector3.x * 0.26f + vector3.z * 0.19f + num2 * 0.81f) + 0.38f * Mathf.Sin(vector3.x * 0.55f - vector3.z * 0.31f - num2 * 0.97f);
				float num4 = Mathf.Sin(vector3.z * 0.32f - vector3.x * 0.17f - num2 * 0.57f) + 0.32f * Mathf.Sin(vector3.z * 0.59f + vector3.x * 0.38f + num2 * 0.71f);
				uv[i] = new Vector2(vector2.x + num3 * 0.0014f, vector2.y + num4 * 0.00085f);
				float num5 = Mathf.Abs(Vector3.Dot((position - vector3).normalized, Vector3.up));
				float num6 = 1f - num5;
				float num7 = num6 * num6 * num6 * num6 * num6;
				float num8 = Mathf.Lerp(0.22f, 0.92f, Mathf.Clamp01(num7 + 0.24f * num6 * num6));
				float num9 = ((shoreTint != null && shoreTint.Length == world.Length) ? Mathf.Clamp01((float)(int)shoreTint[i].a / 220f) : 1f);
				reflectionTint[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(num8 * num9 * 255f));
				if (flag)
				{
					Vector3 normalized2 = (vector + (position - vector3).normalized).normalized;
					float f = Mathf.Clamp01(Vector3.Dot(new Vector3(num3 * 0.047f, 1f, num4 * 0.052f).normalized, normalized2));
					float value = (Mathf.Pow(f, 44f) * 0.85f + Mathf.Pow(f, 12f) * 0.085f) * num * num9;
					glintTint[i] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)(Mathf.Clamp01(value) * 255f));
				}
			}
			mesh.uv = uv;
			mesh.colors32 = reflectionTint;
			if (flag && (bool)glintMesh)
			{
				glintMesh.colors32 = glintTint;
			}
			float t = Mathf.SmoothStep(0f, 1f, DayNight.Night01);
			material.color = new Color(0.87f, 0.95f, 1f, Mathf.Lerp(0.72f, 0.24f, t));
			bool invertCulling = GL.invertCulling;
			bool forceRenderingOff = water.forceRenderingOff;
			try
			{
				water.forceRenderingOff = true;
				overlay.enabled = false;
				GL.invertCulling = !invertCulling;
				mirror.Render();
				overlay.enabled = true;
				if ((bool)glint)
				{
					glint.enabled = flag;
				}
				if (force)
				{
					Debug.Log("FIELD WATER REFLECTION captured " + image.width + "x" + image.height + " vertices=" + world.Length);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("Water reflection skipped: " + ex.GetType().Name);
				overlay.enabled = false;
				if ((bool)glint)
				{
					glint.enabled = false;
				}
			}
			finally
			{
				GL.invertCulling = invertCulling;
				water.forceRenderingOff = forceRenderingOff;
			}
		}
	}

	private void OnDestroy()
	{
		if ((bool)image)
		{
			image.Release();
			UnityEngine.Object.Destroy(image);
		}
		if ((bool)mesh)
		{
			UnityEngine.Object.Destroy(mesh);
		}
		if ((bool)glintMesh)
		{
			UnityEngine.Object.Destroy(glintMesh);
		}
		if ((bool)material)
		{
			UnityEngine.Object.Destroy(material);
		}
		if ((bool)glintMaterial)
		{
			UnityEngine.Object.Destroy(glintMaterial);
		}
	}
}
