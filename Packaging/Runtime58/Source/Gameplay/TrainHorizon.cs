using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class TrainHorizon : MonoBehaviour
{
	private const int Sides = 96;

	private static readonly float[] Heights = new float[7] { -0.36f, -0.055f, -0.012f, 0.02f, 0.056f, 0.099f, 0.158f };

	private static readonly byte[] Opacity = new byte[7] { 255, 255, 248, 205, 116, 37, 0 };

	private DeathTrain train;

	private Transform belt;

	private Mesh mesh;

	private Material material;

	private Transform ranges;

	private Mesh rangeMesh;

	private Material rangeMaterial;

	public void Initialize(DeathTrain owner)
	{
		train = owner;
		Shader shader = Shader.Find("Sprites/Default");
		if (!(shader == null))
		{
			material = new Material(shader)
			{
				name = "Canyon horizon haze",
				mainTexture = Texture2D.whiteTexture,
				renderQueue = 1001
			};
			GameObject gameObject = new GameObject("Far horizon fog skirt");
			belt = gameObject.transform;
			belt.SetParent(base.transform, worldPositionStays: false);
			mesh = BuildMesh();
			gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			FieldScene.Changed(meshRenderer);
			meshRenderer.sharedMaterial = material;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			meshRenderer.lightProbeUsage = LightProbeUsage.Off;
			meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
			if (TrainCanyon.ErodedRoute)
			{
				ranges = new GameObject("Distant desert mesas").transform;
				ranges.SetParent(belt, worldPositionStays: false);
				rangeMesh = BuildRanges();
				rangeMaterial = new Material(shader)
				{
					name = "Distant lithic silhouettes",
					mainTexture = Texture2D.whiteTexture,
					renderQueue = 1002
				};
				ranges.gameObject.AddComponent<MeshFilter>().sharedMesh = rangeMesh;
				MeshRenderer meshRenderer2 = ranges.gameObject.AddComponent<MeshRenderer>();
				FieldScene.Changed(meshRenderer2);
				meshRenderer2.sharedMaterial = rangeMaterial;
				meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer2.receiveShadows = false;
				meshRenderer2.lightProbeUsage = LightProbeUsage.Off;
				meshRenderer2.reflectionProbeUsage = ReflectionProbeUsage.Off;
			}
			gameObject.SetActive(value: false);
		}
	}

	private void LateUpdate()
	{
		if (belt == null || train == null)
		{
			return;
		}
		Camera landscapeCamera = train.LandscapeCamera;
		if (landscapeCamera == null || !landscapeCamera.enabled)
		{
			belt.gameObject.SetActive(value: false);
			return;
		}
		float num = Mathf.Min(landscapeCamera.farClipPlane * 0.79f, 1110f);
		belt.position = landscapeCamera.transform.position;
		belt.localScale = Vector3.one * num;
		Color fogColor = RenderSettings.fogColor;
		fogColor.a = 1f;
		material.color = fogColor;
		if (rangeMaterial != null)
		{
			Color color = Color.Lerp(fogColor, new Color(0.27f, 0.32f, 0.38f), 0.3f);
			color.a = (train.SandstormActive ? 0f : Mathf.Lerp(0.72f, 0.23f, train.NightFactor));
			rangeMaterial.color = color;
		}
		belt.gameObject.SetActive(value: true);
	}

	private static Mesh BuildRanges()
	{
		Vector3[] array = new Vector3[772];
		Color32[] array2 = new Color32[array.Length];
		Vector2[] array3 = new Vector2[array.Length];
		int[] array4 = new int[2304];
		for (int i = 0; i < 2; i++)
		{
			for (int j = 0; j < 193; j++)
			{
				float f = (float)(j % 192) * (MathF.PI / 96f);
				float num = Mathf.Cos(f);
				float num2 = Mathf.Sin(f);
				float num3 = ((i == 0) ? 0.945f : 0.873f);
				float num4 = Mathf.PerlinNoise(17f + 4f * num + (float)(i * 9), 21f + 4f * num2);
				float num5 = Mathf.PerlinNoise(43f + 14f * num, 51f + 14f * num2 + (float)(i * 7));
				float y = ((i == 0) ? 0.022f : 0.005f) + Mathf.SmoothStep(0.008f, 0.105f, (num4 - 0.3f) * 1.68f) + 0.014f * num5;
				int num6 = i * 193 * 2 + j * 2;
				array[num6] = new Vector3(num * num3, -0.08f, num2 * num3);
				array[num6 + 1] = new Vector3(num * num3, y, num2 * num3);
				array2[num6] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, 0);
				array2[num6 + 1] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)((i == 0) ? 111u : 153u));
				array3[num6] = (array3[num6 + 1] = new Vector2(0.5f, 0.5f));
				if (j != 192)
				{
					int num7 = i * 192 * 6 + j * 6;
					array4[num7] = num6;
					array4[num7 + 1] = num6 + 1;
					array4[num7 + 2] = num6 + 2;
					array4[num7 + 3] = num6 + 2;
					array4[num7 + 4] = num6 + 1;
					array4[num7 + 5] = num6 + 3;
				}
			}
		}
		return new Mesh
		{
			name = "Two layered distant ridge contours",
			vertices = array,
			colors32 = array2,
			uv = array3,
			triangles = array4
		};
	}

	private static Mesh BuildMesh()
	{
		int num = 97;
		Vector3[] array = new Vector3[Heights.Length * num];
		Color32[] array2 = new Color32[array.Length];
		Vector2[] array3 = new Vector2[array.Length];
		for (int i = 0; i < Heights.Length; i++)
		{
			for (int j = 0; j <= 96; j++)
			{
				float f = (float)(j % 96) * MathF.PI * 2f / 96f;
				int num2 = i * num + j;
				array[num2] = new Vector3(Mathf.Cos(f), Heights[i], Mathf.Sin(f));
				array2[num2] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, Opacity[i]);
				array3[num2] = new Vector2(0.5f, 0.5f);
			}
		}
		int[] array4 = new int[(Heights.Length - 1) * 96 * 6];
		int num3 = 0;
		for (int k = 0; k < Heights.Length - 1; k++)
		{
			for (int l = 0; l < 96; l++)
			{
				int num4 = k * num + l;
				int num5 = num4 + 1;
				int num6 = num4 + num;
				int num7 = num6 + 1;
				array4[num3++] = num4;
				array4[num3++] = num6;
				array4[num3++] = num5;
				array4[num3++] = num5;
				array4[num3++] = num6;
				array4[num3++] = num7;
			}
		}
		Mesh obj = new Mesh();
		obj.name = "Continuous horizon mesh";
		obj.vertices = array;
		obj.colors32 = array2;
		obj.uv = array3;
		obj.triangles = array4;
		obj.RecalculateBounds();
		return obj;
	}

	private void OnDestroy()
	{
		if (mesh != null)
		{
			UnityEngine.Object.Destroy(mesh);
		}
		if (material != null)
		{
			UnityEngine.Object.Destroy(material);
		}
		if (rangeMesh != null)
		{
			UnityEngine.Object.Destroy(rangeMesh);
		}
		if (rangeMaterial != null)
		{
			UnityEngine.Object.Destroy(rangeMaterial);
		}
	}
}
