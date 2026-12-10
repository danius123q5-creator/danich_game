using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class MapLandscape
{
	public static readonly float[] Crossings = new float[3] { -140f, 0f, 140f };

	private static readonly Vector2[] Centres = new Vector2[8]
	{
		new Vector2(-112f, -104f),
		new Vector2(-142f, 112f),
		new Vector2(0f, 0f),
		new Vector2(-124f, -112f),
		new Vector2(-116f, 112f),
		new Vector2(-132f, -112f),
		new Vector2(-140f, 0f),
		new Vector2(-132f, 112f)
	};

	private static readonly string[] Descriptions = new string[8] { "Лесничество, лесные дороги и три перехода через реку.", "Каменоломня, ветряки и дороги по пересечённой местности.", "Симметричные укрытия и открытые прострелы для одиночных боёв и ЗвЗ против ИИ.", "Заброшенная заправка, водонапорная башня и караванный путь.", "Полярная станция, антенна и переходы через зимнюю реку.", "Шахтёрский лагерь и три укреплённых перехода через ущелье.", "Портовый лагерь и сеть сухих дамб между островами.", "Горный приют, радиомачта и перевалы через реку." };

	private static Transform root;

	private static Material roadMaterial;

	private static readonly Color Metal = new Color(0.31f, 0.35f, 0.38f);

	private static readonly Color Concrete = new Color(0.52f, 0.51f, 0.45f);

	private static readonly Color Wood = new Color(0.36f, 0.24f, 0.13f);

	public static Vector2 Centre(int map)
	{
		return Centres[Mathf.Clamp(map, 0, 7)];
	}

	public static string Description(int map)
	{
		return Descriptions[Mathf.Clamp(map, 0, 7)];
	}

	private static float Falloff(float start, float end, float value)
	{
		return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
	}

	public static bool Reserved(float x, float z, float margin = 0f)
	{
		return Vector2.Distance(new Vector2(x, z), Centre(GameBootstrap.MapVariant)) < (float)((GameBootstrap.MapVariant == 2) ? 34 : 22) + margin;
	}

	public static bool ClearScenery(float x, float z)
	{
		if (Reserved(x, z, 4f))
		{
			return true;
		}
		if (GameBootstrap.Cur.waterPlane == 2)
		{
			float[] crossings = Crossings;
			foreach (float num in crossings)
			{
				if (Mathf.Abs(x - num) < 9f || Mathf.Abs(z - num) < 9f)
				{
					return true;
				}
			}
		}
		else if (Mathf.Abs(z) < 8f || Mathf.Abs(x + 90f) < 8f || (GameBootstrap.Cur.channel && x > -100f && x < 220f && (Mathf.Abs(z - 140f) < 8f || Mathf.Abs(z + 140f) < 8f)))
		{
			return true;
		}
		Vector2 vector = Centre(GameBootstrap.MapVariant);
		Vector2 vector2 = new Vector2((GameBootstrap.Cur.waterPlane == 2) ? vector.x : (-90f), 0f);
		Vector2 vector3 = new Vector2(x, z);
		return Vector2.Distance(vector3, Vector2.Lerp(t: Mathf.Clamp01(Vector2.Dot(vector3 - vector, vector2 - vector) / Mathf.Max(0.01f, (vector2 - vector).sqrMagnitude)), a: vector, b: vector2)) < 8f;
	}

	public static float ShapeHeight(int map, float x, float z, float raw)
	{
		GameBootstrap.MapDef mapDef = GameBootstrap.Maps[Mathf.Clamp(map, 0, 7)];
		float a = raw;
		if (mapDef.channel)
		{
			float num = Crossings[0];
			float[] crossings = Crossings;
			foreach (float num2 in crossings)
			{
				if (Mathf.Abs(z - num2) < Mathf.Abs(z - num))
				{
					num = num2;
				}
			}
			float num3 = Falloff(6f, 12f, Mathf.Abs(z - num));
			float num4 = Falloff(20f, 55f, Mathf.Abs(x - 40f));
			if (num3 * num4 > 0f)
			{
				float b = Mathf.Max(GameBootstrap.BaseHeight(map, 18f, num), GameBootstrap.BaseHeight(map, 62f, num), mapDef.water + 1.2f) + 0.5f;
				a = Mathf.Lerp(a, Mathf.Max(a, b), num3 * num4);
			}
		}
		if (mapDef.waterPlane == 2)
		{
			float num5 = float.MaxValue;
			float[] crossings = Crossings;
			foreach (float num6 in crossings)
			{
				num5 = Mathf.Min(num5, Mathf.Abs(x - num6), Mathf.Abs(z - num6));
			}
			float t = Falloff(6f, 15f, num5);
			a = Mathf.Lerp(a, Mathf.Max(a, mapDef.water + 1.4f), t);
		}
		Vector2 b2 = Centre(map);
		float t2 = Falloff(17f, 28f, Vector2.Distance(new Vector2(x, z), b2));
		float num7 = GameBootstrap.BaseHeight(map, b2.x, b2.y);
		if (mapDef.waterPlane == 2)
		{
			num7 = Mathf.Max(num7, mapDef.water + 1.4f);
		}
		return Mathf.Lerp(a, num7, t2);
	}

	public static bool SpawnGround(float x, float z)
	{
		float num = 237.5f;
		if (Mathf.Abs(x) < num && Mathf.Abs(z) < num && MapSites.Land(x, z, 3f))
		{
			return !Reserved(x, z, 5f);
		}
		return false;
	}

	private static bool ResourceGround(float x, float z, IReadOnlyList<Vector3> avoid)
	{
		if (!MapSites.Land(x, z, 6f) || Reserved(x, z, 10f))
		{
			return false;
		}
		if (avoid != null)
		{
			foreach (Vector3 item in avoid)
			{
				if (Vector2.Distance(new Vector2(x, z), new Vector2(item.x, item.z)) < 26f)
				{
					return false;
				}
			}
		}
		return true;
	}

	public static Vector3 ResourcePoint(float x, float z, IReadOnlyList<Vector3> avoid = null)
	{
		if (ResourceGround(x, z, avoid))
		{
			return Ground(x, z);
		}
		for (float num = 6f; num <= 150f; num += 6f)
		{
			for (int i = 0; i < 32; i++)
			{
				float f = (float)i * MathF.PI / 16f;
				float num2 = x + Mathf.Cos(f) * num;
				float num3 = z + Mathf.Sin(f) * num;
				if (!(Mathf.Abs(num2) > 225f) && !(Mathf.Abs(num3) > 225f) && ResourceGround(num2, num3, avoid))
				{
					return Ground(num2, num3);
				}
			}
		}
		return Ground(0f, 0f);
	}

	public static Vector3 EnemySpawn(Vector3 player, float minimum, bool far)
	{
		if (CustomMapRuntime.Document != null)
		{
			return CustomMapRuntime.EnemySpawn();
		}
		Vector3 result = Vector3.zero;
		float num = -1f;
		for (int i = 0; i < 80; i++)
		{
			float x = UnityEngine.Random.Range(-235f, 235f);
			float num2 = UnityEngine.Random.Range(-235f, 235f);
			if (SpawnGround(x, num2))
			{
				float num3 = Vector2.Distance(new Vector2(x, num2), new Vector2(player.x, player.z));
				if (num3 > num)
				{
					num = num3;
					result = new Vector3(x, GameBootstrap.Hill(x, num2) + 1f, num2);
				}
				if (num3 >= minimum && (!far || num3 > 220f))
				{
					return result;
				}
			}
		}
		if (num < minimum)
		{
			for (float num4 = -220f; num4 <= 220f; num4 += 22f)
			{
				for (float num5 = -220f; num5 <= 220f; num5 += 22f)
				{
					if (SpawnGround(num4, num5))
					{
						float num6 = Vector2.Distance(new Vector2(num4, num5), new Vector2(player.x, player.z));
						if (num6 > num)
						{
							num = num6;
							result = new Vector3(num4, GameBootstrap.Hill(num4, num5) + 1f, num5);
						}
					}
				}
			}
		}
		return result;
	}

	public static Vector3 NavigationTarget(Vector3 from, Vector3 target)
	{
		if (CustomMapRuntime.Document != null || DeathTrain.Active != null || TravelerMode.Active != null)
		{
			return target;
		}
		if (GameBootstrap.Cur.waterPlane == 2)
		{
			bool flag = true;
			for (int i = 1; i <= 12; i++)
			{
				Vector3 vector = Vector3.Lerp(from, target, (float)i / 12f);
				if (GameBootstrap.Hill(vector.x, vector.z) < GameBootstrap.Cur.water + 0.35f)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				return target;
			}
			float num = NearestLine(from.x);
			float num2 = NearestLine(from.z);
			float num3 = NearestLine(target.x);
			float num4 = NearestLine(target.z);
			bool flag2 = Mathf.Abs(from.z - num2) < 5f;
			bool flag3 = Mathf.Abs(from.x - num) < 5f;
			Vector2 vector2;
			if (!flag2 && !flag3)
			{
				vector2 = ((Mathf.Abs(from.z - num2) < Mathf.Abs(from.x - num)) ? new Vector2(from.x, num2) : new Vector2(num, from.z));
			}
			else if (flag2 && Mathf.Abs(from.x - num3) > 5f)
			{
				vector2 = new Vector2(num3, num2);
			}
			else if (flag3 && Mathf.Abs(from.z - num4) > 5f)
			{
				vector2 = new Vector2(num, num4);
			}
			else
			{
				if (!(Mathf.Abs(num2 - num4) > 5f) && !(Mathf.Abs(num - num3) > 5f))
				{
					return target;
				}
				vector2 = new Vector2(num3, num4);
			}
			return Ground(vector2.x, vector2.y);
		}
		if (!GameBootstrap.Cur.channel)
		{
			return target;
		}
		float num5 = from.x - 40f;
		float num6 = target.x - 40f;
		if (num5 * num6 >= 0f && Mathf.Abs(num5) > 27f)
		{
			return target;
		}
		float num7 = Crossings[0];
		float num8 = float.MaxValue;
		float[] crossings = Crossings;
		foreach (float num9 in crossings)
		{
			float num10 = Mathf.Abs(from.z - num9) * 1.05f + Mathf.Abs(target.z - num9);
			if (num10 < num8)
			{
				num8 = num10;
				num7 = num9;
			}
		}
		if (num5 * num6 >= 0f && Mathf.Abs(from.z - num7) > 10f)
		{
			return target;
		}
		float num11 = ((Mathf.Abs(from.z - num7) > 4f && Mathf.Abs(num5) > 16f) ? Mathf.Sign(num5) : Mathf.Sign(num6));
		float x = 40f + num11 * 36f;
		return new Vector3(x, GameBootstrap.Hill(x, num7), num7);
	}

	private static float NearestLine(float value)
	{
		float num = Crossings[0];
		float[] crossings = Crossings;
		foreach (float num2 in crossings)
		{
			if (Mathf.Abs(num2 - value) < Mathf.Abs(num - value))
			{
				num = num2;
			}
		}
		return num;
	}

	public static void ApplyAtmosphere(Transform world, Light light)
	{
		GameBootstrap.MapDef cur = GameBootstrap.Cur;
		light.color = cur.sun;
		light.intensity = cur.sunInt;
		RenderSettings.ambientLight = cur.ambient;
		RenderSettings.fog = cur.fogDensity > 0f;
		RenderSettings.fogMode = FogMode.ExponentialSquared;
		RenderSettings.fogColor = cur.fog;
		RenderSettings.fogDensity = cur.fogDensity;
		Shader shader = Resources.Load<Shader>("MapSky");
		if (shader != null)
		{
			Material material = new Material(shader);
			material.SetColor("_HorizonColor", Color.Lerp(new Color(0.72f, 0.82f, 0.92f), cur.fog, 0.45f));
			material.SetColor("_ZenithColor", (GameBootstrap.MapVariant == 4) ? new Color(0.48f, 0.62f, 0.79f) : new Color(0.24f, 0.46f, 0.75f));
			material.SetFloat("_Exposure", 1f);
			RenderSettings.skybox = material;
			world.gameObject.AddComponent<MapSkyResource>().Material = material;
		}
		FieldForest.Air();
	}

	private static GameObject Part(string name, Vector3 position, Vector3 scale, Color colour, PrimitiveType shape = PrimitiveType.Cube, bool solid = true)
	{
		GameObject gameObject = GameObject.CreatePrimitive(shape);
		FieldScene.Changed(gameObject);
		GameObject gameObject2 = gameObject;
		gameObject2.name = name;
		gameObject2.transform.SetParent(root, worldPositionStays: false);
		gameObject2.transform.position = position;
		gameObject2.transform.localScale = scale;
		gameObject2.isStatic = true;
		GameBootstrap.SetColor(gameObject2, colour);
		if (!solid)
		{
			UnityEngine.Object.Destroy(gameObject2.GetComponent<Collider>());
		}
		FieldGeometry.Scenery(gameObject2);
		FieldCivilMaterials.Landmark(gameObject2);
		FieldMapCulling.Decoration(gameObject2);
		return gameObject2;
	}

	private static Vector3 Ground(float x, float z, float up = 0f)
	{
		return new Vector3(x, GameBootstrap.Hill(x, z) + up, z);
	}

	public static void Build(Transform world)
	{
		root = new GameObject("MapLandscape_5.0").transform;
		root.SetParent(world, worldPositionStays: false);
		BuildBoundaries();
		BuildRoutes();
		BuildLandmark();
		Debug.Log("MAP READY index=" + GameBootstrap.MapVariant + " theme=" + GameBootstrap.Cur.name + " landmark=" + Centre(GameBootstrap.MapVariant));
	}

	private static void BuildBoundaries()
	{
		for (int i = 0; i < 4; i++)
		{
			GameObject gameObject = new GameObject("MapBoundary");
			gameObject.transform.SetParent(root, worldPositionStays: false);
			bool flag = i < 2;
			float num = ((i % 2 != 0) ? 1 : (-1)) * 247;
			gameObject.transform.position = (flag ? new Vector3(0f, 12f, num) : new Vector3(num, 12f, 0f));
			gameObject.AddComponent<BoxCollider>().size = (flag ? new Vector3(496f, 80f, 1f) : new Vector3(1f, 80f, 496f));
			for (int j = 0; j < 25; j++)
			{
				float num2 = -240 + j * 20;
				float x = (flag ? num2 : num);
				float z = (flag ? num : num2);
				Part("BoundaryPost", Ground(x, z, 1.35f), new Vector3(0.4f, 2.7f, 0.4f), Metal);
				float x2 = (flag ? (num2 + 20f) : num);
				float z2 = (flag ? num : (num2 + 20f));
				if (j != 24)
				{
					Vector3 a = Ground(x, z, 1.6f);
					Vector3 b = Ground(x2, z2, 1.6f);
					Beam("BoundaryRail", a, b, 0.18f, Metal, solid: false);
				}
			}
		}
	}

	private static void Beam(string name, Vector3 a, Vector3 b, float thickness, Color colour, bool solid = true)
	{
		Part(name, (a + b) * 0.5f, new Vector3(thickness, thickness, Vector3.Distance(a, b)), colour, PrimitiveType.Cube, solid).transform.rotation = Quaternion.LookRotation(b - a);
	}

	private static void Road(Vector2 a, Vector2 b, float width, Color colour)
	{
		if (!FieldLandscapeMacro.ValidRoad(a, b))
		{
			return;
		}
		int num = Mathf.CeilToInt(Vector2.Distance(a, b) / 3f);
		Vector3[] array = new Vector3[(num + 1) * 2];
		int[] array2 = new int[num * 6];
		Vector2 vector = new Vector2(0f - (b - a).y, (b - a).x).normalized * width * 0.5f;
		for (int i = 0; i <= num; i++)
		{
			Vector2 vector2 = Vector2.Lerp(a, b, (float)i / (float)num);
			Vector2 vector3 = vector2 + vector;
			Vector2 vector4 = vector2 - vector;
			array[i * 2] = Ground(vector3.x, vector3.y, 0.14f);
			array[i * 2 + 1] = Ground(vector4.x, vector4.y, 0.14f);
			if (i != num)
			{
				int num2 = i * 6;
				int num3 = (array2[num2] = i * 2);
				array2[num2 + 1] = num3 + 2;
				array2[num2 + 2] = num3 + 1;
				array2[num2 + 3] = num3 + 1;
				array2[num2 + 4] = num3 + 2;
				array2[num2 + 5] = num3 + 3;
			}
		}
		GameObject gameObject = new GameObject("MapRoad");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		Mesh mesh = new Mesh
		{
			name = "MapRoadMesh",
			vertices = array,
			triangles = array2
		};
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		FieldScene.Changed(meshRenderer);
		if (roadMaterial == null)
		{
			roadMaterial = new Material(GameBootstrap.StdShader());
		}
		meshRenderer.sharedMaterial = roadMaterial;
		gameObject.AddComponent<MapGeneratedMesh>();
		GameBootstrap.SetColor(gameObject, colour);
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		FieldMapCulling.Surface(gameObject);
		FieldForest.Road(gameObject);
	}

	private static void BuildRoutes()
	{
		GameBootstrap.MapDef cur = GameBootstrap.Cur;
		Color colour = ((GameBootstrap.MapVariant == 4) ? new Color(0.67f, 0.73f, 0.78f) : new Color(0.4f, 0.34f, 0.24f));
		if (cur.waterPlane == 2)
		{
			float[] crossings = Crossings;
			foreach (float num in crossings)
			{
				Road(new Vector2(-235f, num), new Vector2(235f, num), 7f, Concrete);
				Road(new Vector2(num, -235f), new Vector2(num, 235f), 7f, Concrete);
			}
		}
		else
		{
			Road(new Vector2(-225f, 0f), new Vector2(225f, 0f), 7f, colour);
			Road(new Vector2(-90f, -225f), new Vector2(-90f, 225f), 6f, colour);
			if (cur.channel)
			{
				float[] crossings = Crossings;
				foreach (float num2 in crossings)
				{
					if (num2 != 0f)
					{
						Road(new Vector2(-90f, num2), new Vector2(210f, num2), 6f, colour);
					}
					float[] array = new float[2] { -7f, 7f };
					foreach (float num3 in array)
					{
						Vector3 a = Ground(24f, num2 + num3, 1f);
						Vector3 b = Ground(56f, num2 + num3, 1f);
						Beam("CrossingRail", a, b, 0.25f, Metal);
						float[] array2 = new float[3] { 24f, 40f, 56f };
						foreach (float x in array2)
						{
							Part("CrossingPost", Ground(x, num2 + num3, 0.6f), new Vector3(0.45f, 1.2f, 0.45f), Metal);
						}
					}
				}
			}
		}
		Vector2 a2 = Centre(GameBootstrap.MapVariant);
		Road(a2, new Vector2((cur.waterPlane == 2) ? a2.x : (-90f), 0f), 5f, colour);
	}

	private static Vector3 At(Vector2 centre, float x, float y, float z)
	{
		return Ground(centre.x + x, centre.y + z, y);
	}

	private static void Cabin(Vector2 centre, Color walls, Color roof)
	{
		float y = GameBootstrap.Hill(centre.x, centre.y);
		Vector3 vector = new Vector3(centre.x, y, centre.y);
		Part("StationFloor", vector + new Vector3(0f, 0.14f, 0f), new Vector3(13f, 0.28f, 11f), Concrete);
		Part("StationBack", vector + new Vector3(0f, 2.2f, 5f), new Vector3(12f, 4.4f, 0.4f), walls);
		float[] array = new float[2] { -6f, 6f };
		foreach (float x in array)
		{
			Part("StationSide", vector + new Vector3(x, 2.2f, 0f), new Vector3(0.4f, 4.4f, 10f), walls);
		}
		array = new float[2] { -4.1f, 4.1f };
		foreach (float x2 in array)
		{
			Part("StationFront", vector + new Vector3(x2, 2.2f, -5f), new Vector3(3.8f, 4.4f, 0.4f), walls);
		}
		Part("DoorLintel", vector + new Vector3(0f, 4f, -5f), new Vector3(4.4f, 0.8f, 0.4f), walls);
		Part("StationRoof", vector + new Vector3(0f, 4.6f, 0f), new Vector3(14f, 0.4f, 12f), roof);
		Part("StationStep", vector + new Vector3(0f, 0.1f, -5.8f), new Vector3(4f, 0.2f, 1.5f), Concrete);
		array = new float[2] { -4f, 4f };
		foreach (float x3 in array)
		{
			Part("StationWindow", vector + new Vector3(x3, 2.6f, -5.25f), new Vector3(1.5f, 1.2f, 0.08f), new Color(0.18f, 0.46f, 0.6f), PrimitiveType.Cube, solid: false);
		}
	}

	private static void Mast(Vector2 centre, float x, float z, float height)
	{
		Vector3 vector = At(centre, x, 0f, z);
		Part("RadioMast", vector + Vector3.up * height * 0.5f, new Vector3(0.4f, height, 0.4f), Metal);
		for (int i = 0; i < 3; i++)
		{
			Part("Antenna", vector + Vector3.up * (height - 1f - (float)i * 1.6f), new Vector3(5 - i, 0.15f, 0.15f), Concrete, PrimitiveType.Cube, solid: false);
		}
	}

	private static void BuildLandmark()
	{
		int mapVariant = GameBootstrap.MapVariant;
		Vector2 vector = Centre(mapVariant);
		Color color;
		switch (mapVariant)
		{
		case 2:
		{
			for (int i = -1; i <= 1; i += 2)
			{
				for (int j = 0; j < 3; j++)
				{
					Part("ArenaCover", Ground(i * (9 + j * 8), (j % 2 == 0) ? 13 : (-13), 1.1f), new Vector3(5f, 2.2f, 2f), Concrete);
				}
			}
			Part("ArenaCentre", Ground(0f, 0f, 0.3f), new Vector3(9f, 0.6f, 9f), Metal);
			return;
		}
		default:
			color = Wood;
			break;
		case 6:
			color = new Color(0.26f, 0.44f, 0.47f);
			break;
		case 3:
			color = new Color(0.72f, 0.57f, 0.36f);
			break;
		case 4:
			color = new Color(0.4f, 0.51f, 0.59f);
			break;
		}
		Color walls = color;
		Cabin(vector, walls, (mapVariant == 4) ? new Color(0.86f, 0.9f, 0.93f) : Metal);
		Mast(vector, 10f, 5f, mapVariant switch
		{
			4 => 19, 
			7 => 24, 
			_ => 12, 
		});
		for (int k = 0; k < 4; k++)
		{
			Part("SupplyCrate", At(vector, -11f + (float)(k % 2) * 2.2f, 1f, -6 + k / 2 * 3), new Vector3(1.8f, 2f, 2f), (k % 2 == 0) ? Wood : Metal);
		}
		if (mapVariant == 1)
		{
			for (int l = 0; l < 3; l++)
			{
				Vector3 vector2 = At(vector, -11 + l * 10, 0f, 13f);
				Part("WindTower", vector2 + Vector3.up * 7f, new Vector3(0.5f, 14f, 0.5f), Concrete);
				Part("WindRotor", vector2 + Vector3.up * 13f, new Vector3(9f, 0.35f, 0.35f), Metal, PrimitiveType.Cube, solid: false);
				Part("WindRotorVertical", vector2 + Vector3.up * 13f, new Vector3(0.35f, 9f, 0.35f), Metal, PrimitiveType.Cube, solid: false);
			}
		}
		if (mapVariant == 3 || mapVariant == 5)
		{
			Vector3 vector3 = At(vector, 10f, 0f, -8f);
			for (int m = 0; m < 4; m++)
			{
				Part("TankLeg", vector3 + new Vector3((m % 2 == 0) ? (-2) : 2, 3f, (m < 2) ? (-2) : 2), new Vector3(0.4f, 6f, 0.4f), Metal);
			}
			Part("WaterTank", vector3 + Vector3.up * 7f, new Vector3(6f, 2f, 6f), (mapVariant == 3) ? new Color(0.67f, 0.43f, 0.22f) : Metal, PrimitiveType.Cylinder);
		}
		if (mapVariant == 4 || mapVariant == 7)
		{
			Part("RadioDish", At(vector, -10f, 6f, 9f), new Vector3(5f, 0.5f, 5f), Concrete, PrimitiveType.Sphere).transform.rotation = Quaternion.Euler(25f, 0f, 20f);
			Part("DishSupport", At(vector, -10f, 3f, 9f), new Vector3(0.6f, 6f, 0.6f), Metal);
		}
		if (mapVariant == 6)
		{
			Road(vector + new Vector2(5f, 0f), vector + new Vector2(35f, 0f), 5f, Wood);
			for (int n = 0; n < 3; n++)
			{
				Part("PortContainer", At(vector, -8 + n * 7, 0.9f, 12f), new Vector3(5f, 1.8f, 4f), (n % 2 == 0) ? Metal : new Color(0.58f, 0.27f, 0.17f));
			}
		}
	}
}
