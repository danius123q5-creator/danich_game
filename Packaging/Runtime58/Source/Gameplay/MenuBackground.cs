using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class MenuBackground : MonoBehaviour
{
	private class Walker
	{
		public Transform tr;

		public float speed;

		public float phase;
	}

	public Camera cam;

	private static readonly Vector3 Base = new Vector3(20f, 0f, 8f);

	private readonly List<Walker> walkers = new List<Walker>();

	private readonly List<Transform> sentries = new List<Transform>();

	private float t;

	private float nextShot;

	private void Start()
	{
		if (GameBootstrap.World != null)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		BuildScene();
		GameMusic.SpawnMenu(base.transform);
	}

	private float G(float x, float z)
	{
		return GameBootstrap.Hill(x, z);
	}

	private void BuildScene()
	{
		GameObject obj = new GameObject("MenuLight");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.rotation = Quaternion.Euler(46f, 32f, 0f);
		Light light = obj.AddComponent<Light>();
		light.type = LightType.Directional;
		light.intensity = 1.15f;
		light.color = new Color(1f, 0.94f, 0.84f);
		RenderSettings.fog = true;
		RenderSettings.fogMode = FogMode.ExponentialSquared;
		RenderSettings.fogColor = new Color(0.52f, 0.6f, 0.66f);
		RenderSettings.fogDensity = 0.01f;
		BuildTerrain();
		Place(Models.BuildDispenser(3), Base, 0f);
		for (int i = 0; i < 12; i++)
		{
			float num = (float)i / 12f * MathF.PI * 2f;
			Vector3 pos = Base + new Vector3(Mathf.Cos(num), 0f, Mathf.Sin(num)) * 5f;
			GameObject go = ((i % 3 == 0) ? Models.BuildWallTall(1) : Models.BuildWall(2));
			Place(go, pos, num * 57.29578f + 90f);
		}
		for (int j = 0; j < 5; j++)
		{
			float f = ((float)j / 5f + 0.1f) * MathF.PI * 2f;
			Vector3 pos2 = Base + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * 3.4f;
			sentries.Add(Place(Models.BuildSentry(3), pos2, 0f).transform);
		}
		for (int k = 0; k < 16; k++)
		{
			float f2 = (float)k * 2.39996f;
			float num2 = 18f + (float)(k % 6) * 11f;
			Vector3 vector = new Vector3(Mathf.Cos(f2) * num2 + 6f, 0f, Mathf.Sin(f2) * num2 + 4f);
			if (!((vector - Base).sqrMagnitude < 144f))
			{
				BuildTree(vector);
			}
		}
		BuildIndustry();
		for (int l = 0; l < 30; l++)
		{
			SpawnWalker();
		}
	}

	private void BuildIndustry()
	{
		Vector3 vector = new Vector3(-3f, 0f, 16f);
		Vector3 vector2 = new Vector3(5f, 0f, 19f);
		Vector3 vector3 = new Vector3(10f, 0f, 14f);
		Vector3 pos = new Vector3(12f, 0f, 17.5f);
		Vector3 vector4 = new Vector3(1f, 0f, 20.5f);
		Place(Models.BuildOilDerrick(1), vector, 20f);
		Place(Models.BuildMetalDrill(1), vector2, -25f);
		Place(Models.BuildMetalVat(1), vector3, 0f);
		Place(Models.BuildOreHub(1), pos, 0f);
		Place(Models.BuildOilHub(1), vector4, 0f);
		Place(Models.BuildZipLine(1), new Vector3(15f, 0f, 12f), 0f);
		LayRun(vector2, vector3, 1.6f, delegate(Vector3 p, float yaw)
		{
			Place(Models.BuildConveyor(1), p, yaw);
		});
		LayRun(vector, vector4, 1.8f, delegate(Vector3 p, float yaw)
		{
			Place(Models.BuildOilPipe(1), p, yaw);
		});
	}

	private void LayRun(Vector3 a, Vector3 b, float step, Action<Vector3, float> place)
	{
		Vector3 vector = b - a;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (!(magnitude < 0.01f))
		{
			float arg = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
			int num = Mathf.Max(1, Mathf.RoundToInt(magnitude / step));
			for (int i = 1; i < num; i++)
			{
				Vector3 arg2 = a + vector.normalized * ((float)i * step);
				place(arg2, arg);
			}
		}
	}

	private void BuildTerrain()
	{
		int num = 91;
		Vector3[] array = new Vector3[num * num];
		for (int i = 0; i <= 90; i++)
		{
			for (int j = 0; j <= 90; j++)
			{
				float x = -110f + (float)j * 2.4444444f;
				float z = -110f + (float)i * 2.4444444f;
				array[i * num + j] = new Vector3(x, G(x, z), z);
			}
		}
		int[] array2 = new int[48600];
		int num2 = 0;
		for (int k = 0; k < 90; k++)
		{
			for (int l = 0; l < 90; l++)
			{
				int num3 = k * num + l;
				array2[num2++] = num3;
				array2[num2++] = num3 + num;
				array2[num2++] = num3 + 1;
				array2[num2++] = num3 + 1;
				array2[num2++] = num3 + num;
				array2[num2++] = num3 + num + 1;
			}
		}
		Mesh mesh = new Mesh
		{
			indexFormat = IndexFormat.UInt32
		};
		mesh.vertices = array;
		mesh.triangles = array2;
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		GameObject obj = new GameObject("MenuTerrain");
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		meshRenderer.material = new Material(GameBootstrap.StdShader());
		GameBootstrap.SetColor(obj, new Color(0.3f, 0.36f, 0.22f));
	}

	private void BuildTree(Vector3 pos)
	{
		float num = G(pos.x, pos.z);
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.position = new Vector3(pos.x, num + 1.6f, pos.z);
		obj.transform.localScale = new Vector3(0.4f, 1.6f, 0.4f);
		GameBootstrap.SetColor(obj, new Color(0.3f, 0.22f, 0.14f));
		GameObject obj2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
		FieldScene.Changed(obj2);
		UnityEngine.Object.Destroy(obj2.GetComponent<Collider>());
		obj2.transform.SetParent(base.transform, worldPositionStays: false);
		obj2.transform.position = new Vector3(pos.x, num + 3.9f, pos.z);
		obj2.transform.localScale = new Vector3(3.2f, 3.4f, 3.2f);
		GameBootstrap.SetColor(obj2, new Color(0.16f, 0.3f, 0.16f));
	}

	private GameObject Place(GameObject go, Vector3 pos, float yaw)
	{
		go.transform.SetParent(base.transform, worldPositionStays: false);
		go.transform.position = new Vector3(pos.x, G(pos.x, pos.z), pos.z);
		go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
		return go;
	}

	private void SpawnWalker()
	{
		GameObject gameObject = Models.BuildZombieVisual((!(UnityEngine.Random.value < 0.72f)) ? UnityEngine.Random.Range(1, 5) : 0);
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		Reset(new Walker
		{
			tr = gameObject.transform,
			speed = UnityEngine.Random.Range(1.4f, 2.8f),
			phase = UnityEngine.Random.value * 6.28f
		}, add: true);
	}

	private void Reset(Walker w, bool add = false)
	{
		float f = UnityEngine.Random.value * MathF.PI * 2f;
		float num = UnityEngine.Random.Range(30f, 72f);
		Vector3 vector = Base + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num;
		w.tr.position = new Vector3(vector.x, G(vector.x, vector.z), vector.z);
		w.speed = UnityEngine.Random.Range(1.4f, 2.8f);
		if (add)
		{
			walkers.Add(w);
		}
	}

	private void Update()
	{
		if (!GameRoot.InMenu)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		t += unscaledDeltaTime;
		if (cam != null)
		{
			float x = Mathf.Sin(t * 0.1f) * 7f;
			Vector3 vector = new Vector3(x, 16f, -30f);
			cam.transform.position = vector;
			cam.transform.rotation = Quaternion.LookRotation(new Vector3(6f, 1.5f, 9f) - vector);
		}
		for (int i = 0; i < walkers.Count; i++)
		{
			Walker walker = walkers[i];
			if (walker.tr == null)
			{
				Reset(walker);
				continue;
			}
			Vector3 vector2 = Base - walker.tr.position;
			vector2.y = 0f;
			float magnitude = vector2.magnitude;
			if (magnitude < 5.5f)
			{
				Reset(walker);
				continue;
			}
			Vector3 vector3 = vector2 / magnitude;
			float num = Mathf.Abs(Mathf.Sin(t * 5f + walker.phase)) * 0.16f;
			Vector3 vector4 = walker.tr.position + vector3 * walker.speed * unscaledDeltaTime;
			walker.tr.position = new Vector3(vector4.x, G(vector4.x, vector4.z) + num, vector4.z);
			walker.tr.rotation = Quaternion.Slerp(walker.tr.rotation, Quaternion.LookRotation(vector3), 8f * unscaledDeltaTime);
		}
		if (!(t >= nextShot) || sentries.Count <= 0 || walkers.Count <= 0)
		{
			return;
		}
		nextShot = t + UnityEngine.Random.Range(0.08f, 0.24f);
		Transform transform = sentries[UnityEngine.Random.Range(0, sentries.Count)];
		Transform transform2 = null;
		float num2 = 999f;
		foreach (Walker walker2 in walkers)
		{
			if (!(walker2.tr == null))
			{
				float sqrMagnitude = (walker2.tr.position - Base).sqrMagnitude;
				if (sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					transform2 = walker2.tr;
				}
			}
		}
		if (transform != null && transform2 != null)
		{
			Effects.Tracer(transform.position + Vector3.up * 1.1f, transform2.position + Vector3.up * 0.9f);
		}
	}
}
