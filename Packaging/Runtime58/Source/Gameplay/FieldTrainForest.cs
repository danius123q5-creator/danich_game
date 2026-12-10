using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class FieldTrainForest
{
    public static readonly bool LegacyLight = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-qa-legacy-light") >= 0;
	public const float StartKm = 64000f;

	private const float Cell = 80f;

	private static readonly Dictionary<int, GameObject> chunks = new Dictionary<int, GameObject>();

	private static readonly List<int> stale = new List<int>();

	private static Transform world;

	private static Texture2D floor;

	public static int TreeCount
	{
		get
		{
			int num = 0;
			foreach (GameObject value in chunks.Values)
			{
				if ((bool)value)
				{
					num += value.transform.childCount;
				}
			}
			return num;
		}
	}

	public static int CollisionCount
	{
		get
		{
			int num = 0;
			foreach (GameObject value in chunks.Values)
			{
				if ((bool)value)
				{
					num += value.GetComponentsInChildren<Collider>(includeInactive: true).Length;
				}
			}
			return num;
		}
	}

	public static bool IsForest(float z)
	{
		return z >= 64000f;
	}

	public static int VisualRegion(float z)
	{
		if (!IsForest(z))
		{
			return FieldWinterRoute.Region(z);
		}
		return 9;
	}

	public static void Paint(Renderer renderer, MaterialPropertyBlock block, int chunk)
	{
		if (IsForest(((float)chunk + 0.5f) * 320f) && !LegacyLight)
		{
			if (!floor)
			{
				floor = FieldPhotoMaterials.Load("FieldPhotoForestFloor.jpg");
			}
			Color color = block.GetColor("_Color");
			block.SetColor("_Color", new Color(0.36f, 0.65f, 0.34f, 1f));
			block.SetTexture("_MainTex", floor);
			block.SetTexture("_BaseMap", floor);
			block.SetFloat("_Glossiness", 0.07f);
			block.SetFloat("_Smoothness", 0.07f);
			renderer.SetPropertyBlock(block);
			block.SetColor("_Color", color);
		}
	}

	public static void Clear()
	{
		foreach (GameObject value in chunks.Values)
		{
			if ((bool)value)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		chunks.Clear();
		world = null;
	}

	private static bool GroundAt(Vector3 p, out Vector3 result)
	{
		if (Physics.Raycast(p + Vector3.up * 220f, Vector3.down, out var hitInfo, 440f, -1, QueryTriggerInteraction.Ignore) && hitInfo.normal.y > 0.36f)
		{
			result = hitInfo.point;
			return true;
		}
		result = p;
		return false;
	}

	private static GameObject Create(int index, DeathTrain train)
	{
		GameObject gameObject = new GameObject("Visual woodland sector " + index);
		gameObject.transform.SetParent(world, worldPositionStays: false);
		System.Random random = new System.Random(index * 197 + 9057);
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = 0; j < 30; j++)
			{
				float z = (float)index * 80f + 5f + (float)random.NextDouble() * 70f;
				if (IsForest(z) && GroundAt(new Vector3(train.CenterOfTrackAt(z) + (float)i * (24f + (float)random.NextDouble() * 100f), train.Consist.position.y, z), out var result))
				{
					GameObject gameObject2 = new GameObject("Woodland visual tree");
					gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
					gameObject2.transform.position = result;
					gameObject2.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
					FieldForest.Forest(gameObject2, random.Next(1, 100000), 0.68f + (float)random.NextDouble() * 0.43f);
					MeshRenderer[] componentsInChildren = gameObject2.GetComponentsInChildren<MeshRenderer>();
					foreach (MeshRenderer obj in componentsInChildren)
					{
						obj.shadowCastingMode = ShadowCastingMode.On;
						obj.receiveShadows = true;
					}
				}
			}
		}
		return gameObject;
	}

	public static void Update()
	{
		DeathTrain active = DeathTrain.Active;
		if (!active || !active.Consist || !GameBootstrap.World || active.Consist.position.z < 63720f || LegacyLight)
		{
			if (chunks.Count > 0)
			{
				Clear();
			}
			return;
		}
		if (world != GameBootstrap.World)
		{
			Clear();
			world = GameBootstrap.World;
		}
		int num = Mathf.FloorToInt(active.Consist.position.z / 80f);
		stale.Clear();
		foreach (KeyValuePair<int, GameObject> chunk in chunks)
		{
			if (Mathf.Abs(chunk.Key - num) > 3)
			{
				stale.Add(chunk.Key);
			}
		}
		foreach (int item in stale)
		{
			if ((bool)chunks[item])
			{
				UnityEngine.Object.Destroy(chunks[item]);
			}
			chunks.Remove(item);
		}
		for (int i = 0; i <= 3; i++)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				int num2 = num + j * i;
				if (!((float)(num2 + 1) * 80f <= 64000f) && !chunks.ContainsKey(num2))
				{
					chunks.Add(num2, Create(num2, active));
					return;
				}
			}
		}
	}

	public static void Label()
	{
		DeathTrain active = DeathTrain.Active;
		if ((bool)active && (bool)active.Consist && IsForest(active.Consist.position.z))
		{
			GUI.Label(new Rect(18f, Screen.height - 88, 180f, 25f), "Биом: Лес");
		}
	}
}
