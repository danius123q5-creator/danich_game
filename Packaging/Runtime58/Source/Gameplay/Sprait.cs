using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Sprait
{
	private static Mesh _setka;

	private static Mesh roundMesh;

	private static readonly Dictionary<int, Material> _materialy = new Dictionary<int, Material>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Sbros()
	{
		_setka = null;
		roundMesh = null;
		_materialy.Clear();
	}

	private static Mesh Setka()
	{
		if (_setka != null)
		{
			return _setka;
		}
		_setka = new Mesh
		{
			name = "СпрайтКвадрат"
		};
		_setka.vertices = new Vector3[4]
		{
			new Vector3(-0.5f, -0.5f, 0f),
			new Vector3(0.5f, -0.5f, 0f),
			new Vector3(-0.5f, 0.5f, 0f),
			new Vector3(0.5f, 0.5f, 0f)
		};
		_setka.uv = new Vector2[4]
		{
			new Vector2(0f, 0f),
			new Vector2(1f, 0f),
			new Vector2(0f, 1f),
			new Vector2(1f, 1f)
		};
		_setka.triangles = new int[12]
		{
			0, 2, 1, 2, 3, 1, 1, 2, 0, 1,
			3, 2
		};
		_setka.normals = new Vector3[4]
		{
			-Vector3.forward,
			-Vector3.forward,
			-Vector3.forward,
			-Vector3.forward
		};
		_setka.RecalculateBounds();
		return _setka;
	}

	private static Mesh RoundMesh()
	{
		if (roundMesh != null)
		{
			return roundMesh;
		}
		Vector3[] array = new Vector3[17];
		Vector3[] array2 = new Vector3[array.Length];
		Vector2[] array3 = new Vector2[array.Length];
		array2[0] = -Vector3.forward;
		array3[0] = Vector2.one * 0.5f;
		int[] array4 = new int[96];
		for (int i = 0; i < 16; i++)
		{
			float f = (float)(i * 2) * MathF.PI / 16f;
			int num = i + 1;
			int num2 = (i + 1) % 16 + 1;
			int num3 = i * 6;
			array[num] = new Vector3(Mathf.Cos(f), Mathf.Sin(f), 0f) * 0.5f;
			array2[num] = -Vector3.forward;
			array3[num] = (Vector2)array[num] + Vector2.one * 0.5f;
			array4[num3] = 0;
			array4[num3 + 1] = num2;
			array4[num3 + 2] = num;
			array4[num3 + 3] = 0;
			array4[num3 + 4] = num;
			array4[num3 + 5] = num2;
		}
		roundMesh = new Mesh
		{
			name = "Round explosion billboard",
			vertices = array,
			normals = array2,
			uv = array3,
			triangles = array4
		};
		roundMesh.RecalculateBounds();
		return roundMesh;
	}

	private static Material Material(Color c)
	{
		int key = (Mathf.RoundToInt(c.r * 31f) << 16) | (Mathf.RoundToInt(c.g * 31f) << 8) | Mathf.RoundToInt(c.b * 31f);
		if (_materialy.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		Shader shader = Resources.Load<Shader>("NearFx");
		if (shader == null)
		{
			shader = Shader.Find("Unlit/Color");
		}
		if (shader == null)
		{
			shader = Shader.Find("Standard");
		}
		value = new Material(shader)
		{
			color = c,
			enableInstancing = true
		};
		_materialy[key] = value;
		return value;
	}

	public static GameObject Sozdat(Vector3 pos, float razmer, Color cvet, bool round = false)
	{
		GameObject gameObject = new GameObject("спрайт");
		gameObject.transform.position = pos;
		gameObject.transform.localScale = Vector3.one * razmer;
		gameObject.AddComponent<MeshFilter>().sharedMesh = (round ? RoundMesh() : Setka());
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.sharedMaterial = Material(cvet);
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		meshRenderer.lightProbeUsage = LightProbeUsage.Off;
		meshRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
		gameObject.AddComponent<SpraitLicom>();
		gameObject.AddComponent<DistanceLimitedFx>();
		return gameObject;
	}
}
