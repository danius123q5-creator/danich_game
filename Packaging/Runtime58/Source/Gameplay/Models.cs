extern alias ZombieVisuals;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

public static class Models
{
	public const float ZipMastH = 6f;

	public const float ZipCableAnchorY = 5.9f;

	public const float LampH = 4.2f;

	public const float PoleH = 7f;

	public const float PoleWireY = 6.65f;

	private static readonly Material[] _zMats = new Material[11];

	private static readonly Material[] trainBuiltInZombieMaterials = new Material[11];

	private static Bounds? trainZombieImportedBounds;

	private static Texture2D railZombiePalette;

	private static bool checkedRailPalette;

	private static bool _zModelFailed;

	private static Material _eyeRed;

	private static Material _eyeTeal;

	private static readonly Dictionary<string, Mesh> _bakedZ = new Dictionary<string, Mesh>();

	private static Mesh[][] trainWalkPoses;

	private static Mesh[][] trainRunPoses;

	private static bool checkedTrainWalk;

	private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c, Vector3 euler = default(Vector3))
	{
		GameObject gameObject = GameObject.CreatePrimitive(type);
		FieldScene.Changed(gameObject);
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localEulerAngles = euler;
		gameObject.transform.localScale = scale;
		if (c.a >= 1f) PaintedSurface.Apply(gameObject);
		GameBootstrap.SetColor(gameObject, c);
		return gameObject;
	}

	private static void Beam(Transform parent, Vector3 a, Vector3 b, float thick, Color c)
	{
		Vector3 pos = (a + b) * 0.5f;
		Vector3 vector = b - a;
		float magnitude = vector.magnitude;
		GameObject gameObject = Prim(PrimitiveType.Cube, parent, pos, new Vector3(thick, magnitude, thick), c);
		if (magnitude > 0.001f)
		{
			gameObject.transform.localRotation = Quaternion.FromToRotation(Vector3.up, vector.normalized);
		}
	}

	private static GameObject BuildWindTurbine()
    {
        var root = new GameObject("Wind turbine");
        float hub = WindTurbine.HubHeight, radius = WindTurbine.BladeRadius;
        Color steel = new Color(.82f, .86f, .87f), dark = new Color(.33f, .38f, .42f);
        Prim(PrimitiveType.Cylinder, root.transform, Vector3.up * .35f, new Vector3(5f, .35f, 5f), dark);
        const float plinthTop = .7f;
        Prim(PrimitiveType.Cylinder, root.transform, Vector3.up * ((hub + plinthTop) / 2f),
            new Vector3(1.6f, (hub - plinthTop) / 2f, 1.6f), steel).name = "Mast";
        Prim(PrimitiveType.Cube, root.transform, Vector3.up * hub, new Vector3(2.5f, 2.4f, 5f), steel).name = "Nacelle";
        var rotor = new GameObject("Rotor").transform;
        rotor.SetParent(root.transform, false);
        rotor.localPosition = new Vector3(0, hub, 2.8f);
        Prim(PrimitiveType.Sphere, rotor, Vector3.zero, new Vector3(2.4f, 2.4f, 2f), dark);
        for (int i = 0; i < 3; i++)
        {
            var blade = new GameObject("Blade").transform;
            blade.SetParent(rotor, false);
            blade.localRotation = Quaternion.Euler(0, 0, i * 120f);
            Prim(PrimitiveType.Sphere, blade, Vector3.up * (radius * .5f),
                new Vector3(1.55f, radius, .38f), steel);
        }
        return root;
    }

    public static GameObject BuildVisual(int type, int level)
	{
		return type switch
		{
			FieldGameplay.WindTurbineId => BuildWindTurbine(),
            OilDispenser.BuildType => BuildOilDispenser(level),
            59 or 60 or 61 or 28 => Petroleum.Model(type),
			62 => BuildFpvPad(level),
			58 => FieldGameplay.BatteryModel(level), 
			0 => BuildSentry(level), 
			1 => BuildDispenser(level), 
			2 => BuildMine(level), 
			3 => BuildWall(level), 
			16 => BuildWallLong(level), 
			17 => BuildWallTall(level), 
			4 => BuildDoor(level), 
			5 => BuildBridge(level), 
			6 => BuildStairs(level), 
			20 => BuildLadder(level), 
			12 => BuildBridgeCorner(level), 
			13 => BuildBridgeT(level), 
			14 => BuildBridgeCross(level), 
			8 => BuildBarbedWire(level), 
			9 => BuildAirStrike(level), 
			10 => BuildTeslaCoil(level), 
			11 => BuildArtillery(level), 
			15 => BuildAntiAir(level), 
			21 => BuildFreezeGun(level), 
			22 => BuildOrbitalControl(level), 
			23 => BuildWatchTower(level), 
			24 => BuildBladeTrap(level), 
			25 => BuildMissileSilo(level), 
			26 => BuildBigPlatform(level), 
			27 => BuildOilPipe(level), 
			 
			29 => BuildOilDerrick(level), 
			30 => BuildConveyor(level), 
			31 => BuildMetalVat(level), 
			32 => BuildMetalDrill(level), 
			33 => BuildOilPocket(level), 
			34 => BuildFlamethrower(level), 
			35 => BuildOilHub(level), 
			36 => BuildSam(level), 
			37 => BuildFpvPad(level), 
			38 => BuildShahedPad(level), 
			39 => BuildVOnePad(level), 
			18 => BuildCar(level), 
			19 => BuildRpg(level), 
			40 => BuildQuadTurret(level), 
			41 => BuildPlasmaTurret(level), 
			42 => BuildLatticeFence(level), 
			43 => BuildWallBarbed(level), 
			44 => BuildWallTurret(level), 
			45 => BuildOreHub(level), 
			46 => BuildZipLine(level), 
			47 => BuildGenerator(level), 
			48 => BuildPowerPole(level), 
			49 => BuildPowerHub(level), 
			52 => BuildStreetLamp(level), 
			53 => BuildSearchlight(level), 
			54 => LaserCannon.BuildModel(level), 
			57 => RocketArtillery.BuildModel(level), 
			55 => MetalStorage.BuildOilModel(level), 
			56 => MetalStorage.BuildMetalModel(level), 
			_ => BuildProxyMine(level), 
		};
	}

	public static GameObject BuildWatchTower(int level)
	{
		GameObject gameObject = new GameObject("WatchTowerModel");
		Transform transform = gameObject.transform;
		float num = 20f;
		float num2 = 2.6f;
		float num3 = num2 - 0.5f;
		float z = num2 + 0.3f;
		Color c = new Color(0.42f, 0.3f, 0.18f);
		Color c2 = new Color(0.34f, 0.24f, 0.15f);
		Color c3 = new Color(0.5f, 0.36f, 0.2f);
		float num4 = 0.55f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num3, num * 0.5f, 0f - num3), new Vector3(num4, num, num4), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(num3, num * 0.5f, 0f - num3), new Vector3(num4, num, num4), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num3, num * 0.5f, num3), new Vector3(num4, num, num4), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(num3, num * 0.5f, num3), new Vector3(num4, num, num4), c);
		for (float num5 = 4f; num5 < num; num5 += 4f)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num5, 0f - num3), new Vector3(num3 * 2f, 0.14f, 0.14f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num5, num3), new Vector3(num3 * 2f, 0.14f, 0.14f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(0f - num3, num5, 0f), new Vector3(0.14f, 0.14f, num3 * 2f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(num3, num5, 0f), new Vector3(0.14f, 0.14f, num3 * 2f), c2);
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 19.7f, 0f), new Vector3(num2 * 2f, 0.3f, num2 * 2f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 20.5f, 0f - num2), new Vector3(num2 * 2f, 0.8f, 0.12f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num2, 20.5f, 0f), new Vector3(0.12f, 0.8f, num2 * 2f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(num2, 20.5f, 0f), new Vector3(0.12f, 0.8f, num2 * 2f), c3);
		float num6 = num2 - 0.6f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - (0.6f + num6 * 0.5f), 20.5f, num2), new Vector3(num6, 0.8f, 0.12f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.6f + num6 * 0.5f, 20.5f, num2), new Vector3(num6, 0.8f, 0.12f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.35f, 10f, z), new Vector3(0.08f, 20.4f, 0.08f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.35f, 10f, z), new Vector3(0.08f, 20.4f, 0.08f), c3);
		for (float num7 = 0.4f; num7 < 20.2f; num7 += 0.5f)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num7, z), new Vector3(0.78f, 0.07f, 0.1f), c3);
		}
		return gameObject;
	}

	public static GameObject BuildBigPlatform(int level)
	{
		GameObject gameObject = new GameObject("BigPlatformModel");
		Transform transform = gameObject.transform;
		float num = 10f;
		float num2 = 6f;
		float num3 = num2 - 0.7f;
		float z = 6.3f;
		Color c = new Color(0.4f, 0.42f, 0.46f);
		Color c2 = new Color(0.28f, 0.3f, 0.34f);
		Color c3 = new Color(0.34f, 0.35f, 0.38f);
		Color c4 = new Color(0.52f, 0.54f, 0.58f);
		float num4 = 0.8f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num3, num * 0.5f, 0f - num3), new Vector3(num4, num, num4), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(num3, num * 0.5f, 0f - num3), new Vector3(num4, num, num4), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num3, num * 0.5f, num3), new Vector3(num4, num, num4), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(num3, num * 0.5f, num3), new Vector3(num4, num, num4), c);
		for (float num5 = 3f; num5 < num; num5 += 3f)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num5, 0f - num3), new Vector3(num3 * 2f, 0.16f, 0.16f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num5, num3), new Vector3(num3 * 2f, 0.16f, 0.16f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(0f - num3, num5, 0f), new Vector3(0.16f, 0.16f, num3 * 2f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(num3, num5, 0f), new Vector3(0.16f, 0.16f, num3 * 2f), c2);
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num - 0.3f, 0f), new Vector3(num2 * 2f, 0.35f, num2 * 2f), c3);
		float y = num + 0.5f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, y, 0f - num2), new Vector3(num2 * 2f, 0.9f, 0.14f), c4);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num2, y, 0f), new Vector3(0.14f, 0.9f, num2 * 2f), c4);
		Prim(PrimitiveType.Cube, transform, new Vector3(num2, y, 0f), new Vector3(0.14f, 0.9f, num2 * 2f), c4);
		float num6 = num2 - 0.7f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - (0.7f + num6 * 0.5f), y, num2), new Vector3(num6, 0.9f, 0.14f), c4);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.7f + num6 * 0.5f, y, num2), new Vector3(num6, 0.9f, 0.14f), c4);
		float num7 = num + 0.4f;
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.35f, num7 * 0.5f, z), new Vector3(0.09f, num7, 0.09f), c4);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.35f, num7 * 0.5f, z), new Vector3(0.09f, num7, 0.09f), c4);
		for (float num8 = 0.4f; num8 < num + 0.2f; num8 += 0.5f)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num8, z), new Vector3(0.78f, 0.08f, 0.1f), c4);
		}
		return gameObject;
	}

	public static GameObject BuildOilDerrick(int level)
	{
		GameObject gameObject = new GameObject("OilDerrickModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.34f, 0.35f, 0.38f);
		Color c2 = new Color(0.18f, 0.19f, 0.21f);
		Color c3 = new Color(0.55f, 0.42f, 0.15f);
		Color c4 = new Color(0.16f, 0.15f, 0.14f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(2.4f, 0.5f, 5.2f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.9f, -1.9f), new Vector3(1.2f, 0.9f, 1.2f), c);
		float num = 0.2f;
		float y = 3.15f;
		Vector3 a = new Vector3(-0.8f, 0.45f, num + 0.55f);
		Vector3 a2 = new Vector3(0.8f, 0.45f, num + 0.55f);
		Vector3 vector = new Vector3(-0.8f, 0.45f, num - 0.55f);
		Vector3 vector2 = new Vector3(0.8f, 0.45f, num - 0.55f);
		Vector3 b = new Vector3(0f, y, num + 0.32f);
		Vector3 b2 = new Vector3(0f, y, num - 0.32f);
		Beam(transform, a, b, 0.2f, c);
		Beam(transform, a2, b, 0.2f, c);
		Beam(transform, vector, b2, 0.2f, c);
		Beam(transform, vector2, b2, 0.2f, c);
		Vector3 b3 = new Vector3(-0.28f, 2.55f, num + 0.42f);
		Vector3 b4 = new Vector3(0.28f, 2.55f, num + 0.42f);
		Vector3 b5 = new Vector3(-0.28f, 2.55f, num - 0.42f);
		Vector3 b6 = new Vector3(0.28f, 2.55f, num - 0.42f);
		Beam(transform, a, b4, 0.09f, c2);
		Beam(transform, a2, b3, 0.09f, c2);
		Beam(transform, vector, b6, 0.09f, c2);
		Beam(transform, vector2, b5, 0.09f, c2);
		Beam(transform, a, vector, 0.09f, c2);
		Beam(transform, a2, vector2, 0.09f, c2);
		Beam(transform, new Vector3(-0.42f, 1.9f, num + 0.48f), new Vector3(0.42f, 1.9f, num + 0.48f), 0.09f, c2);
		Beam(transform, new Vector3(-0.42f, 1.9f, num - 0.48f), new Vector3(0.42f, 1.9f, num - 0.48f), 0.09f, c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 3.15f, 0.2f), new Vector3(0.5f, 0.34f, 0.9f), c);
		float z = num - 0.62f;
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.3f, 1.55f, z), new Vector3(0.07f, 3f, 0.07f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.3f, 1.55f, z), new Vector3(0.07f, 3f, 0.07f), c3);
		for (float num2 = 0.5f; num2 < 3f; num2 += 0.45f)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2, z), new Vector3(0.66f, 0.06f, 0.08f), c3);
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2.72f, num - 0.55f), new Vector3(1.7f, 0.08f, 0.9f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 3.05f, num - 0.95f), new Vector3(1.7f, 0.55f, 0.06f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.82f, 3.05f, num - 0.55f), new Vector3(0.06f, 0.55f, 0.85f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.82f, 3.05f, num - 0.55f), new Vector3(0.06f, 0.55f, 0.85f), c3);
		GameObject gameObject2 = new GameObject("Beam");
		gameObject2.transform.SetParent(transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 3.15f, 0.2f);
		Transform transform2 = gameObject2.transform;
		Prim(PrimitiveType.Cube, transform2, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.32f, 4.6f), c3);
		Prim(PrimitiveType.Cylinder, transform2, new Vector3(0f, -0.1f, -2.1f), new Vector3(1.1f, 0.35f, 1.1f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cube, transform2, new Vector3(0f, -0.35f, 2.2f), new Vector3(0.5f, 1f, 0.7f), c3).transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.9f, 2.4f), new Vector3(0.4f, 1.4f, 0.4f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(-1.9f, 0.85f, 1.4f), new Vector3(1.5f, 0.85f, 1.5f), c4);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1.9f, 1.4f, 1.4f), new Vector3(1.55f, 0.12f, 1.55f), c);
		return gameObject;
	}

	public static GameObject BuildMetalDrill(int level)
	{
		GameObject gameObject = new GameObject("MetalDrillModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.33f, 0.34f, 0.37f);
		Color c2 = new Color(0.18f, 0.19f, 0.21f);
		Color c3 = new Color(0.5f, 0.55f, 0.6f);
		Color c4 = new Color(0.5f, 0.42f, 0.3f);
		float num = 6.5f;
		float num2 = 1.1f;
		float num3 = 0.38f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(2.6f, 0.5f, 2.6f), c2);
		Vector3[] array = new Vector3[4]
		{
			new Vector3(0f - num2, 0.4f, 0f - num2),
			new Vector3(num2, 0.4f, 0f - num2),
			new Vector3(num2, 0.4f, num2),
			new Vector3(0f - num2, 0.4f, num2)
		};
		Vector3[] array2 = new Vector3[4]
		{
			new Vector3(0f - num3, num, 0f - num3),
			new Vector3(num3, num, 0f - num3),
			new Vector3(num3, num, num3),
			new Vector3(0f - num3, num, num3)
		};
		for (int i = 0; i < 4; i++)
		{
			Beam(transform, array[i], array2[i], 0.16f, c);
		}
		int num4 = 4;
		for (int j = 1; j <= num4; j++)
		{
			float t = (float)(j - 1) / (float)num4;
			float t2 = (float)j / (float)num4;
			for (int k = 0; k < 4; k++)
			{
				int num5 = (k + 1) % 4;
				Vector3 vector = Vector3.Lerp(array[k], array2[k], t2);
				Vector3 b = Vector3.Lerp(array[num5], array2[num5], t2);
				Vector3 a = Vector3.Lerp(array[k], array2[k], t);
				Vector3 a2 = Vector3.Lerp(array[num5], array2[num5], t);
				Beam(transform, vector, b, 0.09f, c2);
				Beam(transform, a, b, 0.07f, c2);
				Beam(transform, a2, vector, 0.07f, c2);
			}
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num + 0.18f, 0f), new Vector3(1f, 0.36f, 1f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.75f, 0f), new Vector3(2f, 0.22f, 2f), c2);
		GameObject gameObject2 = new GameObject("Bit");
		gameObject2.transform.SetParent(transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 0.85f, 0f);
		Prim(PrimitiveType.Cylinder, gameObject2.transform, new Vector3(0f, 2f, 0f), new Vector3(0.16f, 2.2f, 0.16f), c3);
		Prim(PrimitiveType.Cylinder, gameObject2.transform, new Vector3(0f, -0.1f, 0f), new Vector3(0.5f, 0.4f, 0.5f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1.55f, 0.85f, 0f), new Vector3(0.9f, 0.9f, 1f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1.55f, 0.75f, 0f), new Vector3(1f, 0.8f, 1.3f), c4);
		return gameObject;
	}





	public static GameObject BuildWagon()
	{
		GameObject gameObject = new GameObject("WagonModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.45f, 0.33f, 0.16f);
		Color c2 = new Color(0.3f, 0.31f, 0.34f);
		Color c3 = new Color(0.18f, 0.18f, 0.2f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.3f, 0f), new Vector3(1.5f, 0.2f, 3f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.6f, 1f, 2.8f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.34f, 0f), new Vector3(1.7f, 0.1f, 2.9f), c2);
		float[] array = new float[2] { -1f, 1f };
		foreach (float z in array)
		{
			float[] array2 = new float[2] { -0.75f, 0.75f };
			foreach (float x in array2)
			{
				Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 0.22f, z), new Vector3(0.44f, 0.08f, 0.44f), c3, new Vector3(0f, 0f, 90f));
			}
		}
		return gameObject;
	}

	public static GameObject BuildConveyor(int level)
	{
		GameObject gameObject = new GameObject("ConveyorModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.3f, 0.31f, 0.34f);
		Prim(c: new Color(0.14f, 0.14f, 0.15f), type: PrimitiveType.Cube, parent: transform, pos: new Vector3(0f, 0.5f, 0f), scale: new Vector3(1f, 0.12f, 3f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.5f, -1.4f), new Vector3(0.55f, 0.5f, 0.55f), c, new Vector3(0f, 0f, 90f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.5f, 1.4f), new Vector3(0.55f, 0.5f, 0.55f), c, new Vector3(0f, 0f, 90f));
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.22f, -1.1f), new Vector3(0.6f, 0.45f, 0.18f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.22f, 1.1f), new Vector3(0.6f, 0.45f, 0.18f), c);
		return gameObject;
	}

	public static GameObject BuildMetalVat(int level)
	{
		GameObject gameObject = new GameObject("MetalVatModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.34f, 0.36f, 0.4f);
		Color c2 = new Color(0.55f, 0.6f, 0.7f);
		Color c3 = new Color(0.28f, 0.29f, 0.32f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.8f, 0.24f, 1.8f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 1.3f, 1.5f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.5f, 0f), new Vector3(1.6f, 0.18f, 1.6f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.7f, 0f), new Vector3(1.55f, 0.12f, 1.55f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.45f, 0.85f), new Vector3(0.5f, 0.3f, 0.3f), c3);
		return gameObject;
	}

	public static GameObject BuildOilPipe(int level)
	{
		GameObject gameObject = new GameObject("OilPipeModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.26f, 0.27f, 0.3f);
		Color c2 = new Color(0.55f, 0.4f, 0.15f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 1.5f, 0.45f), c, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, -0.9f), new Vector3(0.5f, 0.1f, 0.5f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 0.9f), new Vector3(0.5f, 0.1f, 0.5f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.35f, -1.1f), new Vector3(0.5f, 0.7f, 0.2f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.35f, 1.1f), new Vector3(0.5f, 0.7f, 0.2f), c);
		return gameObject;
	}

	public static GameObject BuildOilDispenser(int level)
	{
		GameObject gameObject = new GameObject("OilDispenserModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.16f, 0.15f, 0.14f);
		Color c2 = new Color(0.85f, 0.55f, 0.15f);
		Color c3 = new Color(0.3f, 0.31f, 0.34f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.7f, 0.24f, 1.7f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.3f, 0.7f, 1.3f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.35f, 0f), new Vector3(1.35f, 0.18f, 1.35f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.75f, 0.9f, 0f), new Vector3(0.1f, 0.5f, 0.18f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.55f, 0.85f), new Vector3(0.18f, 0.3f, 0.18f), c3, new Vector3(90f, 0f, 0f));
		return gameObject;
	}

	public static GameObject BuildOilPocket(int level)
	{
		GameObject gameObject = new GameObject("OilPocketModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.14f, 0.13f, 0.12f);
		Color c2 = new Color(0.9f, 0.55f, 0.12f);
		Color c3 = new Color(0.3f, 0.31f, 0.34f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0f), new Vector3(2f, 0.24f, 2f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.8f, 0f), new Vector3(1.7f, 0.62f, 1.7f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.8f, 0f), new Vector3(1.75f, 0.2f, 1.75f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.5f, 0.18f, 0.5f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0.9f, 0.5f, 0.6f), new Vector3(0.18f, 0.4f, 0.18f), c3, new Vector3(30f, 0f, 0f));
		return gameObject;
	}

	public static GameObject BuildVOnePad(int level)
	{
		GameObject gameObject = new GameObject("VOnePadModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.12f, 0.13f, 0.15f);
		Color c2 = new Color(0.3f, 0.31f, 0.34f);
		Color c3 = new Color(0.85f, 0.35f, 0.1f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.28f, 0f), new Vector3(5f, 0.56f, 7.4f), c);
		for (int i = 0; i < 4; i++)
		{
			float x = (((i & 1) == 0) ? (-2.2f) : 2.2f);
			float z = (((i & 2) == 0) ? (-3.3f) : 3.3f);
			Prim(PrimitiveType.Cube, transform, new Vector3(x, 0.55f, z), new Vector3(0.22f, 0.7f, 0.22f), c3);
		}
		Transform transform2 = new GameObject("ramp").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 1.7f, 0f);
		transform2.localEulerAngles = new Vector3(-30f, 0f, 0f);
		Prim(PrimitiveType.Cube, transform2, new Vector3(-0.9f, -0.35f, 0f), new Vector3(0.4f, 0.32f, 7f), c2);
		Prim(PrimitiveType.Cube, transform2, new Vector3(0.9f, -0.35f, 0f), new Vector3(0.4f, 0.32f, 7f), c2);
		Prim(PrimitiveType.Cube, transform2, new Vector3(0f, -0.7f, -2.2f), new Vector3(2.2f, 1.1f, 0.45f), c2);
		Transform transform3 = new GameObject("v1").transform;
		transform3.SetParent(transform2, worldPositionStays: false);
		transform3.localPosition = new Vector3(0f, 0.9f, 0.4f);
		transform3.localScale = Vector3.one * 1.7f;
		BuildVOneBody(transform3);
		return gameObject;
	}

	public static void BuildVOne(Transform t)
	{
		BuildVOneBody(t);
	}

	private static void BuildVOneBody(Transform t)
	{
		Color c = new Color(0.46f, 0.48f, 0.5f);
		Color c2 = new Color(0.18f, 0.18f, 0.2f);
		Color c3 = new Color(0.85f, 0.25f, 0.2f);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0f, 0.1f), new Vector3(0.55f, 1.9f, 0.55f), c, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Sphere, t, new Vector3(0f, 0f, 2f), new Vector3(0.55f, 0.55f, 0.7f), c3);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0f, 0f), new Vector3(3.6f, 0.14f, 0.8f), c);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.55f, -1.7f), new Vector3(0.14f, 1.1f, 0.7f), c);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0f, -1.7f), new Vector3(1.6f, 0.14f, 0.7f), c);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.55f, -1.5f), new Vector3(0.16f, 0.55f, 0.5f), c2);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.9f, -1.3f), new Vector3(0.38f, 1.2f, 0.38f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.9f, -2.5f), new Vector3(0.46f, 0.16f, 0.46f), c2, new Vector3(90f, 0f, 0f));
	}

	public static GameObject BuildShahedPad(int level)
	{
		GameObject gameObject = new GameObject("ShahedPadModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.13f, 0.14f, 0.16f);
		Color c2 = new Color(0.85f, 0.35f, 0.1f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.4f, 0.24f, 2.4f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.04f, 0.18f), c2);
		for (int i = 0; i < 4; i++)
		{
			float x = (((i & 1) == 0) ? (-1.02f) : 1.02f);
			float z = (((i & 2) == 0) ? (-1.02f) : 1.02f);
			Prim(PrimitiveType.Cube, transform, new Vector3(x, 0.34f, z), new Vector3(0.12f, 0.42f, 0.12f), c2);
		}
		Transform transform2 = new GameObject("rest").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 0.55f, -0.1f);
		transform2.localEulerAngles = new Vector3(-12f, 0f, 0f);
		BuildShahedBody(transform2);
		return gameObject;
	}

	public static void BuildShahed(Transform t)
	{
		BuildShahedBody(t);
	}

	private static void BuildShahedBody(Transform t)
	{
		Color c = new Color(0.74f, 0.71f, 0.6f);
		Color c2 = new Color(0.2f, 0.2f, 0.2f);
		Color c3 = new Color(0.9f, 0.2f, 0.15f);
		Color c4 = new Color(0.42f, 0.42f, 0.45f);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0f, 0.1f), new Vector3(0.24f, 0.22f, 1.5f), c);
		Prim(PrimitiveType.Sphere, t, new Vector3(0f, 0f, 0.86f), new Vector3(0.24f, 0.22f, 0.34f), c3);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0f, -0.12f), new Vector3(2.5f, 0.05f, 0.55f), c);
		Prim(PrimitiveType.Cube, t, new Vector3(0.92f, 0f, -0.34f), new Vector3(0.95f, 0.05f, 0.42f), c, new Vector3(0f, -26f, 0f));
		Prim(PrimitiveType.Cube, t, new Vector3(-0.92f, 0f, -0.34f), new Vector3(0.95f, 0.05f, 0.42f), c, new Vector3(0f, 26f, 0f));
		Prim(PrimitiveType.Cube, t, new Vector3(0.16f, 0.14f, -0.66f), new Vector3(0.05f, 0.42f, 0.3f), c, new Vector3(0f, 0f, 34f));
		Prim(PrimitiveType.Cube, t, new Vector3(-0.16f, 0.14f, -0.66f), new Vector3(0.05f, 0.42f, 0.3f), c, new Vector3(0f, 0f, -34f));
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.02f, -0.78f), new Vector3(0.1f, 0.1f, 0.16f), c2);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.02f, -0.9f), new Vector3(0.6f, 0.02f, 0.6f), c4, new Vector3(90f, 0f, 0f));
	}

	public static void BuildInterceptor(Transform root)
    {
        var enamel=new Color(.18f,.29f,.36f);
        var tip=new Color(.97f,.72f,.20f);
        Prim(PrimitiveType.Capsule,root,Vector3.zero,new Vector3(.35f,.8f,.35f),enamel,new Vector3(90,0,0));
        for(int side=-1;side<=1;side+=2) {
            Prim(PrimitiveType.Cube,root,new Vector3(side*.42f,0,-.18f),new Vector3(.85f,.07f,.27f),enamel,new Vector3(0,side*25,0));
            Prim(PrimitiveType.Cube,root,new Vector3(side*.77f,0,-.34f),new Vector3(.16f,.08f,.28f),tip,new Vector3(0,side*25,0));
        }
        Prim(PrimitiveType.Cube,root,new Vector3(0,.18f,-.53f),new Vector3(.08f,.35f,.3f),tip);
    }
    public static GameObject BuildFpvPad(int level)
	{
		GameObject gameObject = new GameObject("FpvPadModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.14f, 0.15f, 0.17f);
		Color c2 = new Color(0.9f, 0.7f, 0.1f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0f), new Vector3(2f, 0.24f, 2f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(1.3f, 0.04f, 0.16f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.16f, 0.04f, 1.3f), c2);
		for (int i = 0; i < 4; i++)
		{
			float x = (((i & 1) == 0) ? (-0.85f) : 0.85f);
			float z = (((i & 2) == 0) ? (-0.85f) : 0.85f);
			Prim(PrimitiveType.Cube, transform, new Vector3(x, 0.34f, z), new Vector3(0.12f, 0.42f, 0.12f), c2);
		}
		Transform transform2 = new GameObject("rest").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 0.42f, 0f);
		BuildFpvDroneBody(transform2);
		return gameObject;
	}

	public static void BuildFpvDrone(Transform t)
	{
		BuildFpvDroneBody(t);
	}

	private static void BuildFpvDroneBody(Transform t)
	{
		Color c = new Color(0.1f, 0.1f, 0.12f);
		Color c2 = new Color(0.2f, 0.2f, 0.22f);
		Color c3 = new Color(0.62f, 0.62f, 0.66f);
		Color c4 = new Color(1f, 0.2f, 0.15f);
		Prim(PrimitiveType.Cube, t, new Vector3(0f, 0f, 0.04f), new Vector3(0.28f, 0.14f, 0.44f), c);
		Prim(PrimitiveType.Sphere, t, new Vector3(0f, 0.02f, 0.3f), new Vector3(0.17f, 0.13f, 0.2f), c4);
		float[] array = new float[4] { -0.34f, 0.34f, -0.34f, 0.34f };
		float[] array2 = new float[4] { 0.28f, 0.28f, -0.28f, -0.28f };
		for (int i = 0; i < 4; i++)
		{
			Beam(t, Vector3.zero, new Vector3(array[i], 0f, array2[i]), 0.035f, c2);
			Prim(PrimitiveType.Cube, t, new Vector3(array[i], 0.02f, array2[i]), new Vector3(0.06f, 0.06f, 0.06f), c2);
			Prim(PrimitiveType.Cylinder, t, new Vector3(array[i], 0.07f, array2[i]), new Vector3(0.36f, 0.01f, 0.36f), c3);
		}
	}

	public static GameObject BuildSam(int level)
	{
		GameObject gameObject = new GameObject("SamModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.3f, 0.33f, 0.3f);
		Color c2 = new Color(0.16f, 0.17f, 0.16f);
		Color c3 = new Color(0.22f, 0.24f, 0.22f);
		Color c4 = new Color(0.8f, 0.8f, 0.76f);
		Color c5 = new Color(0.85f, 0.3f, 0.25f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.24f, 0f), new Vector3(1.7f, 0.44f, 2.3f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.82f, 0.2f, 0f), new Vector3(0.28f, 0.5f, 2.4f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.82f, 0.2f, 0f), new Vector3(0.28f, 0.5f, 2.4f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.25f, 0.12f, 1.25f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.78f, -0.15f), new Vector3(1f, 0.55f, 1f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.25f, -0.62f), new Vector3(0.75f, 0.55f, 0.08f), c2, new Vector3(-22f, 0f, 0f));
		Transform transform2 = new GameObject("SamRail").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 1.02f, 0.18f);
		transform2.localRotation = Quaternion.Euler(-42f, 0f, 0f);
		Prim(PrimitiveType.Cube, transform2, new Vector3(0f, -0.26f, 0f), new Vector3(1.55f, 0.16f, 2f), c3);
		Prim(PrimitiveType.Cube, transform2, new Vector3(0f, -0.09f, -0.8f), new Vector3(1.55f, 0.34f, 0.42f), c);
		float[] array = new float[4] { -0.51f, -0.17f, 0.17f, 0.51f };
		for (int i = 0; i < 4; i++)
		{
			float x = array[i];
			Prim(PrimitiveType.Cylinder, transform2, new Vector3(x, 0.05f, 0.1f), new Vector3(0.26f, 0.85f, 0.26f), c4, new Vector3(90f, 0f, 0f));
			Prim(PrimitiveType.Cylinder, transform2, new Vector3(x, 0.05f, 0.98f), new Vector3(0.16f, 0.16f, 0.16f), c5, new Vector3(90f, 0f, 0f));
			Prim(PrimitiveType.Cube, transform2, new Vector3(x, 0.05f, -0.72f), new Vector3(0.3f, 0.04f, 0.3f), c3);
			Prim(PrimitiveType.Cube, transform2, new Vector3(x, 0.05f, -0.72f), new Vector3(0.04f, 0.3f, 0.3f), c3);
		}
		return gameObject;
	}

	public static GameObject BuildOilHub(int level)
	{
		GameObject gameObject = new GameObject("OilHubModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.16f, 0.16f, 0.18f);
		Color c2 = new Color(0.9f, 0.55f, 0.12f);
		Color c3 = new Color(0.32f, 0.33f, 0.36f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.14f, 0f), new Vector3(2.2f, 0.28f, 2.2f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1f, 0f), new Vector3(1.5f, 0.8f, 1.5f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1f, 0f), new Vector3(1.55f, 0.18f, 1.55f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.85f, 0f), new Vector3(0.5f, 0.2f, 0.5f), c3);
		for (int i = 0; i < 4; i++)
		{
			float num = (float)i * 90f;
			float f = num * (MathF.PI / 180f);
			Prim(PrimitiveType.Cylinder, transform, new Vector3(Mathf.Cos(f) * 1.15f, 0.7f, Mathf.Sin(f) * 1.15f), new Vector3(0.28f, 0.45f, 0.28f), c3, new Vector3(90f, num, 0f));
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0.85f, 1.2f, 0f), new Vector3(0.1f, 0.4f, 0.2f), c2);
		return gameObject;
	}

	public static GameObject BuildOreHub(int level)
	{
		GameObject gameObject = new GameObject("OreHubModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.2f, 0.21f, 0.24f);
		Color c2 = new Color(0.45f, 0.62f, 0.85f);
		Color c3 = new Color(0.34f, 0.35f, 0.38f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.14f, 0f), new Vector3(2.3f, 0.28f, 2.3f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.7f, 1.35f, 1.7f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1f, 0f), new Vector3(1.78f, 0.22f, 1.78f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.85f, 0f), new Vector3(1f, 0.5f, 1f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2.18f, 0f), new Vector3(0.6f, 0.2f, 0.6f), c2);
		for (int i = 0; i < 4; i++)
		{
			float num = (float)i * 90f;
			float f = num * (MathF.PI / 180f);
			Prim(PrimitiveType.Cube, transform, new Vector3(Mathf.Cos(f) * 1.1f, 0.55f, Mathf.Sin(f) * 1.1f), new Vector3(0.5f, 0.28f, 0.5f), c3, new Vector3(0f, num, 0f));
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0.9f, 1.25f, 0f), new Vector3(0.1f, 0.4f, 0.2f), c2);
		return gameObject;
	}

	public static GameObject BuildStreetLamp(int level)
	{
		GameObject gameObject = new GameObject("StreetLampModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.2f, 0.21f, 0.23f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.5f, 0.1f, 0.5f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 2.1f, 0f), new Vector3(0.14f, 2.1f, 0.14f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 4.1499996f, 0.45f), new Vector3(0.1f, 0.1f, 1f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 4.08f, 0.9f), new Vector3(0.42f, 0.14f, 0.42f), c);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 3.9599998f, 0.9f), new Vector3(0.3f, 0.16f, 0.3f), new Color(0.35f, 0.34f, 0.3f)).name = "Bulb";
		return gameObject;
	}

	public static GameObject BuildSearchlight(int level)
	{
		GameObject gameObject = new GameObject("SearchlightModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.3f, 0.34f, 0.24f);
		Color c2 = new Color(0.16f, 0.17f, 0.18f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.25f, 0f), new Vector3(1.8f, 0.5f, 1.8f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.12f, 1.2f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.62f, 1.15f, 0f), new Vector3(0.14f, 1f, 0.3f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.62f, 1.15f, 0f), new Vector3(0.14f, 1f, 0.3f), c);
		Transform transform2 = new GameObject("Head").transform;
		transform2.SetParent(transform, worldPositionStays: false);
		transform2.localPosition = new Vector3(0f, 1.45f, 0f);
		Prim(PrimitiveType.Cylinder, transform2, Vector3.zero, new Vector3(1f, 0.45f, 1f), c, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform2, new Vector3(0f, 0f, -0.5f), new Vector3(0.8f, 0.08f, 0.8f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform2, new Vector3(0f, 0f, 0.46f), new Vector3(0.86f, 0.03f, 0.86f), new Color(0.3f, 0.32f, 0.35f), new Vector3(90f, 0f, 0f)).name = "Lens";
		return gameObject;
	}

	public static GameObject BuildGenerator(int level)
	{
		GameObject gameObject = new GameObject("GeneratorModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.24f, 0.25f, 0.27f);
		Color c2 = new Color(0.8f, 0.66f, 0.16f);
		Color c3 = new Color(0.38f, 0.39f, 0.42f);
		Color c4 = new Color(0.55f, 0.2f, 0.12f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.13f, 0f), new Vector3(2.5f, 0.26f, 1.7f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.75f, 0f), new Vector3(2.2f, 1f, 1.4f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.3f, 0f), new Vector3(2.3f, 0.12f, 1.5f), c);
		for (int i = -1; i <= 1; i++)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(1.12f, 0.75f + (float)i * 0.28f, 0f), new Vector3(0.1f, 0.16f, 1.2f), c3);
		}
		Prim(PrimitiveType.Cylinder, transform, new Vector3(-0.85f, 1.62f, -0.45f), new Vector3(0.22f, 0.42f, 0.22f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(-0.85f, 2.02f, -0.45f), new Vector3(0.28f, 0.06f, 0.28f), c4);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.62f, -0.95f), new Vector3(0.55f, 0.95f, 0.55f), c3, new Vector3(90f, 0f, 0f));
		return gameObject;
	}

	public static GameObject BuildPowerHub(int level)
	{
		GameObject gameObject = new GameObject("PowerHubModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.42f, 0.44f, 0.47f);
		Color c2 = new Color(0.22f, 0.23f, 0.25f);
		Color c3 = new Color(0.55f, 0.34f, 0.16f);
		Color c4 = new Color(0.25f, 0.55f, 0.6f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.3f, 0.24f, 1.7f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.05f, 0f), new Vector3(2f, 1.8f, 1.3f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.33f, 1.05f, 0.66f), new Vector3(0.06f, 1.7f, 0.05f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.33f, 1.05f, 0.66f), new Vector3(0.06f, 1.7f, 0.05f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2.02f, 0f), new Vector3(2.2f, 0.14f, 1.5f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2.22f, -0.35f), new Vector3(1.9f, 0.08f, 0.08f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2.22f, 0.35f), new Vector3(1.9f, 0.08f, 0.08f), c3);
		float[] array = new float[3] { -0.7f, 0f, 0.7f };
		foreach (float x in array)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 2.34f, 0f), new Vector3(0.18f, 0.16f, 0.18f), c4);
		}
		return gameObject;
	}

	public static GameObject BuildPowerPole(int level)
	{
		GameObject gameObject = new GameObject("PowerPoleModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.34f, 0.26f, 0.18f);
		Color c2 = new Color(0.36f, 0.37f, 0.4f);
		Color c3 = new Color(0.25f, 0.55f, 0.6f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.18f, 0f), new Vector3(1.4f, 0.36f, 1.4f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 3.5f, 0f), new Vector3(0.38f, 7f, 0.38f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 5.5f, 0f), new Vector3(1.7f, 0.18f, 0.22f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 6.65f, 0f), new Vector3(2.6f, 0.2f, 0.24f), c);
		float[] array = new float[3] { -1.15f, 0f, 1.15f };
		foreach (float x in array)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 6.87f, 0f), new Vector3(0.2f, 0.18f, 0.2f), c3);
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0.42f, 4.9f, 0f), new Vector3(0.14f, 1.2f, 0.14f), c).transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
		return gameObject;
	}

	public static GameObject BuildZipLine(int level)
	{
		GameObject gameObject = new GameObject("ZipLineModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.36f, 0.37f, 0.4f);
		Color c2 = new Color(0.2f, 0.21f, 0.23f);
		Color c3 = new Color(0.85f, 0.75f, 0.25f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.8f, 0.4f, 1.8f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 3f, 0f), new Vector3(0.45f, 6f, 0.45f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 6f, 0f), new Vector3(2.4f, 0.24f, 0.28f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1.15f, 6f, 0f), new Vector3(0.18f, 0.4f, 0.4f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1.15f, 6f, 0f), new Vector3(0.18f, 0.4f, 0.4f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.48f, 5.5f, 0f), new Vector3(0.16f, 1.05f, 0.16f), c2).transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.48f, 5.5f, 0f), new Vector3(0.16f, 1.05f, 0.16f), c2).transform.localRotation = Quaternion.Euler(0f, 0f, -38f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 5.9f, 0f), new Vector3(0.62f, 0.24f, 0.62f), c3, new Vector3(0f, 0f, 90f));
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 5.9f, 0f), new Vector3(0.22f, 0.22f, 0.7f), c);
		return gameObject;
	}

	public static GameObject BuildFlamethrower(int level)
	{
		GameObject gameObject = new GameObject("FlamethrowerModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.28f, 0.22f, 0.18f);
		Color c2 = new Color(0.32f, 0.33f, 0.36f);
		Color c3 = new Color(1f, 0.5f, 0.15f);
		Color c4 = new Color(0.5f, 0.15f, 0.12f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.14f, 0f), new Vector3(1.3f, 0.14f, 1.3f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.45f, 0.5f), c);
		Prim(PrimitiveType.Capsule, transform, new Vector3(-0.35f, 0.9f, -0.1f), new Vector3(0.5f, 0.7f, 0.5f), c4, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.05f, 0.7f), new Vector3(0.22f, 0.7f, 0.22f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.05f, 1.15f), new Vector3(0.32f, 0.12f, 0.32f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 1.05f, 1.35f), new Vector3(0.28f, 0.28f, 0.28f), c3);
		return gameObject;
	}

	public static GameObject BuildFreezeGun(int level)
	{
		GameObject gameObject = new GameObject("FreezeGunModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.45f, 0.5f, 0.58f);
		Color c2 = new Color(0.5f, 0.85f, 1f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1f, 0.12f, 1f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.7f, 0f), new Vector3(0.4f, 0.6f, 0.4f), c);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.85f, 0.85f, 0.85f), c2);
		for (int i = 0; i < 4; i++)
		{
			float num = (float)i * 90f;
			float f = num * (MathF.PI / 180f);
			Prim(PrimitiveType.Cube, transform, new Vector3(Mathf.Cos(f) * 0.5f, 1.45f, Mathf.Sin(f) * 0.5f), new Vector3(0.12f, 0.5f, 0.12f), c2, new Vector3(0f, num, 35f));
		}
		return gameObject;
	}

	public static GameObject BuildOrbitalControl(int level)
	{
		GameObject gameObject = new GameObject("OrbitalControlModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.32f, 0.34f, 0.38f);
		Color c2 = new Color(0.2f, 0.7f, 0.9f);
		Color c3 = new Color(0.7f, 0.72f, 0.74f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.7f, 0.7f, 1.7f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.85f, -0.5f), new Vector3(1.5f, 0.7f, 0.15f), c2, new Vector3(-25f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0.55f, 1f, 0.3f), new Vector3(0.1f, 0.5f, 0.1f), c);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0.55f, 1.55f, 0.3f), new Vector3(0.5f, 0.2f, 0.5f), c3);
		return gameObject;
	}

	public static GameObject BuildRpg(int level)
	{
		GameObject gameObject = new GameObject("RpgModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.3f, 0.32f, 0.34f);
		Color c2 = ((level >= 3) ? new Color(0.5f, 0.42f, 0.2f) : new Color(0.36f, 0.42f, 0.3f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.9f, 0.1f, 0.9f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.22f, 0.3f, 0.22f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.4f, 0.5f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 0.5f), new Vector3(0.22f, 0.55f, 0.22f), new Color(0.16f, 0.16f, 0.18f), new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 1f), new Vector3(0.3f, 0.1f, 0.3f), new Color(0.22f, 0.22f, 0.2f), new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 0.95f, 1.05f), new Vector3(0.18f, 0.18f, 0.18f), new Color(0.7f, 0.25f, 0.2f));
		return gameObject;
	}

	public static GameObject BuildCar(int level)
	{
		GameObject gameObject = new GameObject("CarModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.7f, 0.18f, 0.15f);
		Color c2 = new Color(0.18f, 0.28f, 0.4f);
		Color c3 = new Color(0.08f, 0.08f, 0.09f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.55f, 0f), new Vector3(2f, 0.7f, 4f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.05f, -0.2f), new Vector3(1.7f, 0.7f, 2f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.7f, 2.05f), new Vector3(1.9f, 0.35f, 0.15f), new Color(0.95f, 0.9f, 0.6f));
		float num = 1f;
		float num2 = 1.35f;
		float y = 0.4f;
		Vector3 scale = new Vector3(0.8f, 0.25f, 0.8f);
		Vector3 euler = new Vector3(0f, 0f, 90f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f - num, y, num2), scale, c3, euler);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(num, y, num2), scale, c3, euler);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f - num, y, 0f - num2), scale, c3, euler);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(num, y, 0f - num2), scale, c3, euler);
		return gameObject;
	}

	public static GameObject BuildSentry(int level)
	{
		GameObject gameObject = new GameObject("SentryModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 3) ? new Color(0.52f, 0.45f, 0.22f) : ((level == 2) ? new Color(0.45f, 0.5f, 0.36f) : new Color(0.42f, 0.47f, 0.36f)));
		Color c2 = new Color(0.3f, 0.32f, 0.34f);
		float num = 0.66f + 0.08f * (float)level;
		float num2 = 0.42f + 0.09f * (float)level;
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.95f, 0.1f, 0.95f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.22f, 0.35f, 0.22f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.9f, 0f), new Vector3(num, num2, 0.7f), c);
		if (level == 1)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 0.5f), new Vector3(0.13f, 0.45f, 0.13f), c2, new Vector3(90f, 0f, 0f));
		}
		else
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(-0.16f, 0.95f, 0.52f), new Vector3(0.12f, 0.5f, 0.12f), c2, new Vector3(90f, 0f, 0f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0.16f, 0.95f, 0.52f), new Vector3(0.12f, 0.5f, 0.12f), c2, new Vector3(90f, 0f, 0f));
		}
		if (level >= 3)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.28f, 0f), new Vector3(0.5f, 0.26f, 0.42f), new Color(0.5f, 0.2f, 0.2f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.32f, 0.32f), new Vector3(0.1f, 0.22f, 0.1f), Color.gray, new Vector3(90f, 0f, 0f));
		}
		for (int i = 0; i < 3; i++)
		{
			float f = (float)(i * 120) * (MathF.PI / 180f);
			Prim(PrimitiveType.Cube, transform, new Vector3(Mathf.Sin(f) * 0.34f, 0.21f, Mathf.Cos(f) * 0.34f), new Vector3(0.12f, 0.12f, 0.8f), c2, new Vector3(18f, i * 120, 0f));
		}
		for (int j = 0; j < 5; j++)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3((0f - num) * 0.51f, 0.9f, -0.24f + (float)j * 0.105f), new Vector3(0.035f, num2 * 0.58f, 0.035f), new Color(0.12f, 0.14f, 0.15f));
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(num * 0.3f, 1.08f, 0.16f), new Vector3(0.16f, 0.12f, 0.2f), c2);
		Prim(PrimitiveType.Sphere, transform, new Vector3(num * 0.3f, 1.08f, 0.275f), new Vector3(0.07f, 0.07f, 0.025f), new Color(0.12f, 0.65f, 0.84f));
		for (int k = 0; k < 4; k++)
		{
			Prim(PrimitiveType.Sphere, transform, new Vector3((float)((k % 2 != 0) ? 1 : (-1)) * num * 0.39f, 0.9f + ((k < 2) ? (-0.12f) : 0.12f), 0.357f), new Vector3(0.04f, 0.04f, 0.02f), c2);
		}
		for (int l = 0; l < ((level == 1) ? 1 : 2); l++)
		{
			float x = ((level == 1) ? 0f : ((l == 0) ? (-0.16f) : 0.16f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 0.95f, 0.96f), new Vector3(0.155f, 0.05f, 0.155f), c2, new Vector3(90f, 0f, 0f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 0.95f, 0.63f), new Vector3(0.16f, 0.035f, 0.16f), c2, new Vector3(90f, 0f, 0f));
		}
		EngineerMaterials.Apply(gameObject);
		return gameObject;
	}

	public static GameObject BuildQuadTurret(int level)
	{
		GameObject gameObject = new GameObject("QuadTurretModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 3) ? new Color(0.34f, 0.3f, 0.16f) : ((level == 2) ? new Color(0.28f, 0.34f, 0.24f) : new Color(0.26f, 0.3f, 0.24f)));
		Color c2 = new Color(0.24f, 0.26f, 0.28f);
		Color c3 = new Color(0.14f, 0.14f, 0.16f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.25f, 0.12f, 1.25f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.4f, 0.45f, 0.4f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.1f, 0f), new Vector3(1.15f, 0.7f, 0.95f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.5f, -0.1f), new Vector3(0.7f, 0.28f, 0.7f), c2);
		float y = 0.62f;
		float num = 0.11f;
		Vector3 euler = new Vector3(90f, 0f, 0f);
		float[] array = new float[4] { -0.28f, 0.28f, -0.28f, 0.28f };
		float[] array2 = new float[4] { 1.25f, 1.25f, 0.95f, 0.95f };
		for (int i = 0; i < 4; i++)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(array[i], array2[i], 0.55f), new Vector3(num, y, num), c3, euler);
			Prim(PrimitiveType.Cylinder, transform, new Vector3(array[i], array2[i], 1.12f), new Vector3(num + 0.03f, 0.06f, num + 0.03f), c2, euler);
		}
		if (level >= 2)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(-0.72f, 1.35f, 0f), new Vector3(0.28f, 0.3f, 0.5f), new Color(0.5f, 0.22f, 0.2f));
			Prim(PrimitiveType.Cube, transform, new Vector3(0.72f, 1.35f, 0f), new Vector3(0.28f, 0.3f, 0.5f), new Color(0.5f, 0.22f, 0.2f));
		}
		if (level >= 3)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(-0.72f, 1.4f, 0.28f), new Vector3(0.08f, 0.18f, 0.08f), Color.gray, euler);
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0.72f, 1.4f, 0.28f), new Vector3(0.08f, 0.18f, 0.08f), Color.gray, euler);
		}
		return gameObject;
	}

	public static GameObject BuildPlasmaTurret(int level)
	{
		GameObject gameObject = new GameObject("PlasmaTurretModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.2f, 0.22f, 0.26f);
		Color c2 = new Color(0.12f, 0.12f, 0.15f);
		Color c3 = ((level >= 3) ? new Color(0.5f, 1f, 0.9f) : ((level == 2) ? new Color(0.4f, 0.9f, 1f) : new Color(0.45f, 0.8f, 1f)));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.2f, 0.12f, 1.2f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.42f, 0.4f, 0.42f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1f, 0f), new Vector3(0.95f, 0.6f, 0.85f), c);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 1.15f, 0.1f), new Vector3(0.42f, 0.42f, 0.42f), c3);
		Vector3 euler = new Vector3(90f, 0f, 0f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.15f, 0.75f), new Vector3(0.13f, 0.5f, 0.13f), c2, euler);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.15f, 0.55f), new Vector3(0.2f, 0.05f, 0.2f), c3, euler);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.15f, 0.9f), new Vector3(0.17f, 0.05f, 0.17f), c3, euler);
		if (level >= 2)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(-0.62f, 1.15f, 0f), new Vector3(0.2f, 0.4f, 0.5f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(0.62f, 1.15f, 0f), new Vector3(0.2f, 0.4f, 0.5f), c2);
			Prim(PrimitiveType.Sphere, transform, new Vector3(-0.62f, 1.4f, 0f), new Vector3(0.14f, 0.14f, 0.14f), c3);
			Prim(PrimitiveType.Sphere, transform, new Vector3(0.62f, 1.4f, 0f), new Vector3(0.14f, 0.14f, 0.14f), c3);
		}
		if (level >= 3)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.55f, 0.1f), new Vector3(0.06f, 0.22f, 0.06f), c3);
		}
		return gameObject;
	}

	public static GameObject BuildDispenser(int level)
	{
		GameObject gameObject = new GameObject("DispenserModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.2f, 0.58f, 0.58f);
		Color c2 = new Color(0.5f, 1f, 0.85f);
		float num = 1f + 0.22f * (float)level;
		float x = 0.78f + 0.1f * (float)level;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num * 0.5f, 0f), new Vector3(x, num, 0.7f), c);
		for (int i = 0; i < level; i++)
		{
			float x2 = ((float)i - (float)(level - 1) * 0.5f) * 0.34f;
			Prim(PrimitiveType.Sphere, transform, new Vector3(x2, num + 0.1f, 0f), new Vector3(0.24f, 0.24f, 0.24f), c2);
		}
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, num * 0.5f, 0.37f), new Vector3(0.28f, 0.02f, 0.28f), Color.white, new Vector3(90f, 0f, 0f));
		return gameObject;
	}

	public static GameObject BuildMine(int level)
	{
		GameObject gameObject = new GameObject("MineModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 2) ? new Color(0.85f, 0.2f, 0.1f) : new Color(0.75f, 0.25f, 0.15f));
		Color c2 = new Color(0.95f, 0.8f, 0.1f);
		float num = 0.5f + 0.12f * (float)(level - 1);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.4f, 0f), new Vector3(num, 0.4f, num), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.55f, 0f), new Vector3(num + 0.03f, 0.08f, num + 0.03f), c2);
		if (level >= 2)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.25f, 0f), new Vector3(num + 0.03f, 0.08f, num + 0.03f), c2);
		}
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.05f, 0.2f, 0.05f), Color.gray);
		return gameObject;
	}

	public static GameObject BuildWall(int level)
	{
		GameObject gameObject = new GameObject("WallModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 3) ? new Color(0.45f, 0.46f, 0.5f) : new Color(0.5f, 0.5f, 0.52f));
		Color c2 = new Color(0.4f, 0.4f, 0.42f);
		float num = 0.3f + 0.12f * (float)level;
		float num2 = 1.4f + 0.12f * (float)level;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 * 0.5f, 0f), new Vector3(2.2f, num2, num), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1f, num2 * 0.55f, 0f), new Vector3(0.3f, num2 + 0.2f, num + 0.1f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1f, num2 * 0.55f, 0f), new Vector3(0.3f, num2 + 0.2f, num + 0.1f), c2);
		if (level >= 3)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 + 0.15f, 0f), new Vector3(2.4f, 0.2f, num + 0.1f), c2);
		}
		return gameObject;
	}

	public static GameObject BuildWallLong(int level)
	{
		GameObject gameObject = new GameObject("WallLongModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 3) ? new Color(0.45f, 0.46f, 0.5f) : new Color(0.5f, 0.5f, 0.52f));
		Color c2 = new Color(0.4f, 0.4f, 0.42f);
		float num = 0.3f + 0.12f * (float)level;
		float num2 = 1.4f + 0.12f * (float)level;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 * 0.5f, 0f), new Vector3(4.4f, num2, num), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-2.1f, num2 * 0.55f, 0f), new Vector3(0.3f, num2 + 0.2f, num + 0.1f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 * 0.55f, 0f), new Vector3(0.3f, num2 + 0.2f, num + 0.1f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(2.1f, num2 * 0.55f, 0f), new Vector3(0.3f, num2 + 0.2f, num + 0.1f), c2);
		if (level >= 3)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 + 0.15f, 0f), new Vector3(4.6f, 0.2f, num + 0.1f), c2);
		}
		return gameObject;
	}

	public static GameObject BuildWallTall(int level)
	{
		GameObject gameObject = new GameObject("WallTallModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 3) ? new Color(0.45f, 0.46f, 0.5f) : new Color(0.5f, 0.5f, 0.52f));
		Color c2 = new Color(0.4f, 0.4f, 0.42f);
		float num = 0.32f + 0.12f * (float)level;
		float num2 = 4.2f + 0.3f * (float)level;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 * 0.5f, 0f), new Vector3(2.2f, num2, num), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1f, num2 * 0.5f, 0f), new Vector3(0.32f, num2 + 0.2f, num + 0.1f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1f, num2 * 0.5f, 0f), new Vector3(0.32f, num2 + 0.2f, num + 0.1f), c2);
		if (level >= 3)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 + 0.15f, 0f), new Vector3(2.4f, 0.2f, num + 0.1f), c2);
		}
		return gameObject;
	}

	public static GameObject BuildDoor(int level)
	{
		GameObject gameObject = new GameObject("DoorModel");
		Transform transform = gameObject.transform;
		Color c = ((level >= 3) ? new Color(0.55f, 0.55f, 0.6f) : new Color(0.5f, 0.38f, 0.22f));
		Color c2 = new Color(0.3f, 0.3f, 0.32f);
		float num = 0.3f + 0.08f * (float)level;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.9f, 0f), new Vector3(2.1f, 1.8f, num), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.9f, 0f), new Vector3(2.2f, 0.18f, num + 0.05f), c2);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0.75f, 0.9f, num * 0.55f), new Vector3(0.13f, 0.13f, 0.13f), new Color(0.85f, 0.7f, 0.2f));
		return gameObject;
	}

	public static GameObject BuildBridge(int level)
	{
		GameObject gameObject = new GameObject("BridgeModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.45f, 0.32f, 0.18f);
		Color c2 = new Color(0.35f, 0.25f, 0.14f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2f, 0f), new Vector3(2.6f, 0.3f, 3.4f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1.1f, 1f, -1.5f), new Vector3(0.25f, 2f, 0.25f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1.1f, 1f, -1.5f), new Vector3(0.25f, 2f, 0.25f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1.1f, 1f, 1.5f), new Vector3(0.25f, 2f, 0.25f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1.1f, 1f, 1.5f), new Vector3(0.25f, 2f, 0.25f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(-1.25f, 2.4f, 0f), new Vector3(0.12f, 0.5f, 3.4f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(1.25f, 2.4f, 0f), new Vector3(0.12f, 0.5f, 3.4f), c2);
		return gameObject;
	}

	private static void BridgeLeg(Transform t, float x, float z, Color c)
	{
		Prim(PrimitiveType.Cube, t, new Vector3(x, 1f, z), new Vector3(0.25f, 2f, 0.25f), c);
	}

	public static GameObject BuildBridgeCorner(int level)
	{
		GameObject gameObject = new GameObject("BridgeCornerModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.45f, 0.32f, 0.18f);
		Color c2 = new Color(0.35f, 0.25f, 0.14f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2f, 1f), new Vector3(2.6f, 0.3f, 2f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(1f, 2f, 0f), new Vector3(2f, 0.3f, 2.6f), c);
		BridgeLeg(transform, -1.1f, -1.1f, c2);
		BridgeLeg(transform, -1.1f, 1.9f, c2);
		BridgeLeg(transform, 1.9f, -1.1f, c2);
		BridgeLeg(transform, 1.9f, 1.9f, c2);
		return gameObject;
	}

	public static GameObject BuildBridgeT(int level)
	{
		GameObject gameObject = new GameObject("BridgeTModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.45f, 0.32f, 0.18f);
		Color c2 = new Color(0.35f, 0.25f, 0.14f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2f, 0f), new Vector3(3.4f, 0.3f, 2.6f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2f, 1f), new Vector3(2.6f, 0.3f, 1.4f), c);
		BridgeLeg(transform, -1.6f, -1.1f, c2);
		BridgeLeg(transform, 1.6f, -1.1f, c2);
		BridgeLeg(transform, -1.6f, 1.1f, c2);
		BridgeLeg(transform, 1.6f, 1.1f, c2);
		BridgeLeg(transform, 0f, 1.6f, c2);
		return gameObject;
	}

	public static GameObject BuildBridgeCross(int level)
	{
		GameObject gameObject = new GameObject("BridgeCrossModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.45f, 0.32f, 0.18f);
		Color c2 = new Color(0.35f, 0.25f, 0.14f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2f, 0f), new Vector3(2.6f, 0.3f, 3.4f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 2f, 0f), new Vector3(3.4f, 0.3f, 2.6f), c);
		BridgeLeg(transform, -1.1f, -1.1f, c2);
		BridgeLeg(transform, 1.1f, -1.1f, c2);
		BridgeLeg(transform, -1.1f, 1.1f, c2);
		BridgeLeg(transform, 1.1f, 1.1f, c2);
		return gameObject;
	}

	public static GameObject BuildStairs(int level)
	{
		GameObject gameObject = new GameObject("StairsModel");
		GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
		FieldScene.Changed(gameObject2);
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 1f, 0f);
		gameObject2.transform.localEulerAngles = new Vector3(-30f, 0f, 0f);
		gameObject2.transform.localScale = new Vector3(2.4f, 0.3f, 4f);
		GameBootstrap.SetColor(gameObject2, new Color(0.5f, 0.36f, 0.2f));
		return gameObject;
	}

	public static GameObject BuildLadder(int level)
	{
		GameObject gameObject = new GameObject("LadderModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.42f, 0.3f, 0.18f);
		Color c2 = new Color(0.55f, 0.4f, 0.24f);
		float num = 4f;
		float num2 = 0.55f;
		Prim(PrimitiveType.Cube, transform, new Vector3(0f - num2, num * 0.5f, 0f), new Vector3(0.12f, num, 0.12f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(num2, num * 0.5f, 0f), new Vector3(0.12f, num, 0.12f), c);
		for (float num3 = 0.35f; num3 < num; num3 += 0.45f)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num3, 0f), new Vector3(num2 * 2f, 0.08f, 0.1f), c2);
		}
		return gameObject;
	}

	public static GameObject BuildProxyMine(int level)
	{
		GameObject gameObject = new GameObject("ProxyMineModel");
		Transform transform = gameObject.transform;
		Prim(c: new Color(0.3f, 0.35f, 0.28f), type: PrimitiveType.Cylinder, parent: transform, pos: new Vector3(0f, 0.06f, 0f), scale: new Vector3(0.8f, 0.06f, 0.8f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.32f, 0.04f, 0.32f), new Color(0.2f, 0.22f, 0.2f));
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.1f, 0.1f, 0.1f), Color.red);
		return gameObject;
	}

	public static GameObject BuildBarbedWire(int level, float span = 2f)
	{
		GameObject gameObject = new GameObject("BarbedWireModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.32f, 0.26f, 0.18f);
		Color c2 = new Color(0.58f, 0.58f, 0.62f);
		Color c3 = new Color(0.72f, 0.7f, 0.64f);
		int num = 1 + level;
		float num2 = 0.55f + 0.16f * (float)level;
		for (int i = -1; i <= 1; i += 2)
		{
			float x = (float)i * span * 0.5f;
			Prim(PrimitiveType.Cylinder, transform, new Vector3(x, num2 * 0.5f, 0f), new Vector3(0.06f, num2 * 0.6f, 0.06f), c, new Vector3(0f, 0f, 30f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(x, num2 * 0.5f, 0f), new Vector3(0.06f, num2 * 0.6f, 0.06f), c, new Vector3(0f, 0f, -30f));
		}
		int num3 = Mathf.Max(5, Mathf.RoundToInt(span * 2.5f));
		for (int j = 0; j < num; j++)
		{
			float y = ((num > 1) ? (0.25f + (float)j * (num2 - 0.25f) / (float)(num - 1)) : (num2 * 0.6f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, y, 0f), new Vector3(0.025f, span * 0.5f, 0.025f), c2, new Vector3(0f, 0f, 90f));
			for (int k = 0; k < num3; k++)
			{
				float x2 = (0f - span) * 0.4f + (float)k * (span * 0.8f) / (float)(num3 - 1);
				Prim(PrimitiveType.Cube, transform, new Vector3(x2, y, 0f), new Vector3(0.13f, 0.035f, 0.035f), c3, new Vector3(45f, 0f, 0f));
				Prim(PrimitiveType.Cube, transform, new Vector3(x2, y, 0f), new Vector3(0.035f, 0.035f, 0.13f), c3, new Vector3(0f, 45f, 0f));
			}
		}
		return gameObject;
	}

	public static GameObject BuildWallBarbed(int level)
	{
		GameObject gameObject = new GameObject("WallBarbedModel");
		BuildWallLong(level).transform.SetParent(gameObject.transform, worldPositionStays: false);
		GameObject gameObject2 = BuildBarbedWire(level, 4.4f);
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 0f, 2f);
		return gameObject;
	}

	public static GameObject BuildWallTurret(int level)
	{
		GameObject gameObject = new GameObject("WallTurretModel");
		BuildWall(level).transform.SetParent(gameObject.transform, worldPositionStays: false);
		GameObject gameObject2 = BuildSentry(level);
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 0f, 0f);
		return gameObject;
	}

	public static GameObject BuildLatticeFence(int level)
	{
		GameObject gameObject = new GameObject("TallFenceModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.26f, 0.27f, 0.3f);
		Color color = new Color(0.42f, 0.4f, 0.36f);
		Color color2 = new Color(0.37f, 0.35f, 0.32f);
		Color c2 = new Color(0.35f, 0.75f, 1f);
		float num = 2.6f;
		float num2 = 2.8f;
		float num3 = num * 0.5f;
		for (int i = -1; i <= 1; i += 2)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3((float)i * num3, num2 * 0.5f, 0f), new Vector3(0.2f, num2, 0.2f), c);
		}
		if (level >= 2)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 * 0.5f, 0f), new Vector3(0.16f, num2, 0.16f), c);
		}
		int num4 = 10;
		float num5 = num / (float)num4;
		for (int j = 0; j < num4; j++)
		{
			float x = 0f - num3 + num5 * ((float)j + 0.5f);
			bool flag = j % 2 == 1;
			Prim(PrimitiveType.Cube, transform, new Vector3(x, num2 * 0.5f, flag ? 0.02f : (-0.02f)), new Vector3(num5 * 1.02f, num2 - 0.06f, 0.07f), flag ? color2 : color);
		}
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.12f, 0.07f), new Vector3(num, 0.12f, 0.09f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 * 0.5f, 0.07f), new Vector3(num, 0.1f, 0.09f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 - 0.16f, 0.07f), new Vector3(num, 0.12f, 0.09f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 + 0.1f, -0.1f), new Vector3(num, 0.06f, 0.3f), c, new Vector3(-35f, 0f, 0f));
		int num6 = 1 + level;
		for (int k = 0; k < num6; k++)
		{
			Prim(PrimitiveType.Cube, transform, new Vector3(0f, num2 + 0.16f + (float)k * 0.1f, -0.16f - (float)k * 0.06f), new Vector3(num - 0.1f, 0.03f, 0.03f), color2);
		}
		int num7 = level + 1;
		for (int l = 0; l < num7; l++)
		{
			float x2 = ((num7 > 1) ? ((0f - num3) * 0.7f + (float)l * (num3 * 1.4f) / (float)(num7 - 1)) : 0f);
			Prim(PrimitiveType.Sphere, transform, new Vector3(x2, num2 - 0.34f, 0.12f), new Vector3(0.12f, 0.12f, 0.12f), c2);
		}
		return gameObject;
	}

	public static GameObject BuildAirStrike(int level)
	{
		GameObject gameObject = new GameObject("AirStrikeModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.32f, 0.34f, 0.37f);
		Color c2 = new Color(0.16f, 0.17f, 0.2f);
		Color c3 = new Color(0.95f, 0.55f, 0.15f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.6f, 0.12f, 1.6f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.5f, 1.6f, 0.5f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.56f, 0.12f, 0.56f), c3);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.56f, 0.12f, 0.56f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.9f, 0.25f), new Vector3(0.9f, 0.08f, 0.9f), c, new Vector3(60f, 0f, 0f));
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 2.05f, 0f), new Vector3(0.22f, 0.22f, 0.22f), c3);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 2.45f, 0f), new Vector3(0.05f, 0.4f, 0.05f), c);
		return gameObject;
	}

	public static GameObject BuildTeslaCoil(int level)
	{
		GameObject gameObject = new GameObject("TeslaCoilModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.25f, 0.26f, 0.3f);
		Color c2 = new Color(0.62f, 0.42f, 0.22f);
		Color c3 = new Color(0.45f, 0.8f, 1f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.3f, 0.4f, 1.3f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.3f, 0.18f, 0.3f), c);
		for (int i = 0; i < 4; i++)
		{
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.85f + (float)i * 0.28f, 0f), new Vector3(0.4f - (float)i * 0.05f, 0.12f, 0.4f - (float)i * 0.05f), c2);
		}
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 2f, 0f), new Vector3(0.12f, 0.18f, 0.12f), c);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 2.35f, 0f), new Vector3(0.75f, 0.45f, 0.75f), c3);
		return gameObject;
	}

	public static GameObject BuildBladeTrap(int level)
	{
		GameObject gameObject = new GameObject("BladeTrapModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.22f, 0.23f, 0.26f);
		Color c2 = new Color(0.72f, 0.74f, 0.78f);
		Color c3 = new Color(0.85f, 0.2f, 0.15f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.3f, 0.12f, 1.3f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.5f, 0.2f, 0.5f), c);
		GameObject gameObject2 = new GameObject("Rotor");
		gameObject2.transform.SetParent(transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 0.62f, 0f);
		Transform transform2 = gameObject2.transform;
		Prim(PrimitiveType.Cylinder, transform2, new Vector3(0f, 0f, 0f), new Vector3(0.3f, 0.06f, 0.3f), c2);
		int num = 3 + Mathf.Clamp(level - 1, 0, 1);
		float num2 = 2.6f + (float)(level - 1) * 0.5f;
		for (int i = 0; i < num; i++)
		{
			float y = (float)i * (360f / (float)num);
			GameObject gameObject3 = new GameObject("Blade");
			gameObject3.transform.SetParent(transform2, worldPositionStays: false);
			gameObject3.transform.localRotation = Quaternion.Euler(0f, y, 0f);
			Transform transform3 = gameObject3.transform;
			Prim(PrimitiveType.Cube, transform3, new Vector3(0f, 0f, num2 * 0.5f), new Vector3(0.12f, 0.05f, num2), c2);
			Prim(PrimitiveType.Cube, transform3, new Vector3(0f, 0f, num2 - 0.15f), new Vector3(0.28f, 0.08f, 0.45f), c3, new Vector3(0f, 45f, 0f));
		}
		return gameObject;
	}

	public static void BuildVTwoRocket(Transform t)
	{
		Color color = new Color(0.86f, 0.86f, 0.88f);
		Color color2 = new Color(0.1f, 0.1f, 0.12f);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0f, 0f), new Vector3(0.42f, 1.1f, 0.42f), color);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, -0.5f, 0f), new Vector3(0.44f, 0.18f, 0.44f), color2);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 0.9f, 0f), new Vector3(0.34f, 0.32f, 0.34f), color);
		Prim(PrimitiveType.Cylinder, t, new Vector3(0f, 1.2f, 0f), new Vector3(0.22f, 0.3f, 0.22f), color2);
		Prim(PrimitiveType.Sphere, t, new Vector3(0f, 1.55f, 0f), new Vector3(0.2f, 0.5f, 0.2f), color2);
		for (int i = 0; i < 4; i++)
		{
			float num = (float)i * 90f;
			float f = num * (MathF.PI / 180f);
			Prim(PrimitiveType.Cube, t, new Vector3(Mathf.Sin(f) * 0.42f, -0.85f, Mathf.Cos(f) * 0.42f), new Vector3(0.07f, 0.7f, 0.55f), (i % 2 == 0) ? color2 : color, new Vector3(0f, num, 0f));
		}
		Prim(PrimitiveType.Sphere, t, new Vector3(0f, -1.2f, 0f), new Vector3(0.34f, 0.34f, 0.34f), new Color(1f, 0.7f, 0.2f));
	}

	public static GameObject BuildMissileSilo(int level)
	{
		GameObject gameObject = new GameObject("VTwoModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.24f, 0.25f, 0.27f);
		Color c2 = new Color(0.18f, 0.19f, 0.22f);
		Color color = new Color(0.86f, 0.86f, 0.88f);
		Color color2 = new Color(0.1f, 0.1f, 0.12f);
		Color c3 = new Color(0.55f, 0.5f, 0.12f);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.16f, 0f), new Vector3(3f, 0.32f, 3f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.7f, 0f), new Vector3(1.9f, 0.35f, 1.9f), c2);
		for (int i = 0; i < 4; i++)
		{
			float x = (((i & 1) == 0) ? (-1.15f) : 1.15f);
			float z = (((i & 2) == 0) ? (-1.15f) : 1.15f);
			Prim(PrimitiveType.Cube, transform, new Vector3(x, 0.55f, z), new Vector3(0.22f, 0.9f, 0.22f), c2);
			Prim(PrimitiveType.Cube, transform, new Vector3(x, 0.34f, z), new Vector3(0.34f, 0.06f, 0.34f), c3);
		}
		float num = 1f;
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, num + 2.6f, 0f), new Vector3(1.25f, 2.6f, 1.25f), color);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, num + 1.4f, 0f), new Vector3(1.27f, 0.35f, 1.27f), color2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, num + 5f, 0f), new Vector3(1.05f, 0.55f, 1.05f), color);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, num + 5.9f, 0f), new Vector3(0.78f, 0.5f, 0.78f), color2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, num + 6.6f, 0f), new Vector3(0.5f, 0.45f, 0.5f), color);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, num + 7.3f, 0f), new Vector3(0.42f, 0.9f, 0.42f), color2);
		for (int j = 0; j < 4; j++)
		{
			float num2 = (float)j * 90f;
			float f = num2 * (MathF.PI / 180f);
			float x2 = Mathf.Sin(f) * 1.15f;
			float z2 = Mathf.Cos(f) * 1.15f;
			Prim(PrimitiveType.Cube, transform, new Vector3(x2, num + 0.9f, z2), new Vector3(0.16f, 1.9f, 1.5f), (j % 2 == 0) ? color2 : color, new Vector3(0f, num2, 0f));
		}
		return gameObject;
	}

	public static GameObject BuildArtillery(int level)
	{
		GameObject gameObject = new GameObject("ArtilleryModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.3f, 0.33f, 0.28f);
		Color c2 = new Color(0.16f, 0.18f, 0.16f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.15f, 0f), new Vector3(2f, 0.15f, 2f), c2);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 0.7f, 1.7f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.95f, 1f), new Vector3(0.22f, 1.1f, 0.22f), c2, new Vector3(70f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.4f, 1.5f), new Vector3(0.26f, 0.2f, 0.26f), c, new Vector3(70f, 0f, 0f));
		Prim(PrimitiveType.Cube, transform, new Vector3(-0.8f, 0.6f, 0f), new Vector3(0.15f, 0.6f, 1.4f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0.8f, 0.6f, 0f), new Vector3(0.15f, 0.6f, 1.4f), c);
		return gameObject;
	}

	public static GameObject BuildAntiAir(int level)
	{
		GameObject gameObject = new GameObject("AntiAirModel");
		Transform transform = gameObject.transform;
		Color c = new Color(0.3f, 0.33f, 0.36f);
		Color c2 = new Color(0.18f, 0.2f, 0.22f);
		Color c3 = new Color(0.22f, 0.24f, 0.26f);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.1f, 0.12f, 1.1f), c2);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.4f, 0f), new Vector3(0.3f, 0.2f, 0.3f), c);
		Prim(PrimitiveType.Cube, transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.4f, 0.8f), c);
		Prim(PrimitiveType.Cylinder, transform, new Vector3(-0.18f, 1.15f, 0.28f), new Vector3(0.09f, 0.7f, 0.09f), c3, new Vector3(40f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0.18f, 1.15f, 0.28f), new Vector3(0.09f, 0.7f, 0.09f), c3, new Vector3(40f, 0f, 0f));
		Prim(PrimitiveType.Cylinder, transform, new Vector3(0.5f, 1f, -0.2f), new Vector3(0.5f, 0.05f, 0.5f), new Color(0.5f, 0.55f, 0.5f), new Vector3(60f, 30f, 0f));
		return gameObject;
	}

	public static GameObject BuildZombieVisual(int kind = 0)
	{
		GameObject gameObject = TryBuildZombieModel(kind) ?? BuildZombie(kind);
		if (kind >= 8)
		{
			AddNightEyes(gameObject, kind);
		}
		return gameObject;
	}

	private static void AddNightEyes(GameObject model, int kind)
	{
		float y = 1.93f * kind switch
		{
			10 => 1.12f, 
			9 => 0.55f, 
			_ => 1f, 
		};
		bool flag = kind == 10;
		Material material = (flag ? _eyeTeal : _eyeRed);
		if (material == null)
		{
			material = new Material(GameBootstrap.LineShader());
			Color color = (flag ? new Color(0.4f, 1f, 0.9f) : new Color(1f, 0.15f, 0.1f));
			if (material.HasProperty("_BaseColor"))
			{
				material.SetColor("_BaseColor", color);
			}
			if (material.HasProperty("_Color"))
			{
				material.SetColor("_Color", color);
			}
			material.color = color;
			if (flag)
			{
				_eyeTeal = material;
			}
			else
			{
				_eyeRed = material;
			}
		}
		for (int i = -1; i <= 1; i += 2)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			FieldScene.Changed(gameObject);
			UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
			gameObject.name = "NightEye";
			gameObject.transform.SetParent(model.transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0.085f * (float)i, y, 0.2f);
			gameObject.transform.localScale = Vector3.one * 0.075f;
			Renderer component = gameObject.GetComponent<Renderer>();
			component.sharedMaterial = material;
			component.shadowCastingMode = ShadowCastingMode.Off;
		}
	}

	private static Material ZombieMat(int kind)
	{
		kind = Mathf.Clamp(kind, 0, 10);
		bool flag = GraphicsSettings.currentRenderPipeline == null;
		Material[] array = (flag ? trainBuiltInZombieMaterials : _zMats);
		if (array[kind] != null)
		{
			return array[kind];
		}
		Shader shader = Shader.Find(flag ? "Standard" : "Universal Render Pipeline/Lit");
		Texture2D texture2D = ZombieVisuals::ZombieArtRuntime.Palette(Resources.Load<Texture2D>("Zombies/ZombieTexture"), kind);
		if (shader == null || texture2D == null)
		{
			return null;
		}
		if (flag)
		{
			texture2D = ZombieVisuals::ZombieArtRuntime.Palette(TrainZombiePalette(texture2D), kind);
		}
		else
		{
			texture2D.filterMode = FilterMode.Point;
		}
		Material material = new Material(shader)
		{
			name = "Zombie clothing and skin " + kind,
			enableInstancing = true
		};
		if (material.HasProperty("_BaseMap"))
		{
			material.SetTexture("_BaseMap", texture2D);
		}
		if (material.HasProperty("_BaseColor"))
		{
			material.SetColor("_BaseColor", ZombieTint(kind));
		}
		if (material.HasProperty("_Smoothness"))
		{
			material.SetFloat("_Smoothness", 0.1f);
		}
		if (material.HasProperty("_MainTex"))
		{
			material.SetTexture("_MainTex", texture2D);
		}
		if (material.HasProperty("_Color"))
		{
			material.SetColor("_Color", ZombieTint(kind));
		}
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.1f);
		}
		array[kind] = material;
		return material;
	}

	private static Texture2D TrainZombiePalette(Texture2D original)
	{
		if (checkedRailPalette)
		{
			if (!(railZombiePalette != null))
			{
				return original;
			}
			return railZombiePalette;
		}
		checkedRailPalette = true;
		string path = Path.Combine(Application.streamingAssetsPath, "EngineerSurfaceAssets", "worn-zombie-palette.png");
		if (!File.Exists(path))
		{
			return original;
		}
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
		{
			name = "Rail zombie worn cloth and skin",
			wrapMode = original.wrapMode,
			filterMode = FilterMode.Trilinear
		};
		if (!texture2D.LoadImage(File.ReadAllBytes(path), markNonReadable: true))
		{
			UnityEngine.Object.Destroy(texture2D);
			return original;
		}
		railZombiePalette = texture2D;
		return railZombiePalette;
	}

	private static Color ZombieTint(int kind)
	{
		return kind switch
		{
			2 => new Color(1f, 0.8f, 0.78f), 
			3 => new Color(1f, 0.95f, 0.82f), 
			4 => new Color(1f, 0.55f, 0.4f), 
			5 => new Color(0.55f, 0.95f, 0.5f), 
			6 => new Color(0.8f, 0.55f, 1f), 
			7 => new Color(0.95f, 0.5f, 0.45f), 
			8 => new Color(0.16f, 0.16f, 0.24f), 
			9 => new Color(0.72f, 0.76f, 0.9f), 
			10 => new Color(0.35f, 0.75f, 0.72f), 
			_ => Color.white, 
		};
	}

	private static float ZombieScaleMul(int kind)
	{
		return kind switch
		{
			10 => 1.12f, 
			9 => 0.55f, 
			4 => 0.82f, 
			5 => 1.35f, 
			2 => 1.5f, 
			7 => 2.3f, 
			_ => 1f, 
		};
	}

	private static void BakeStatic(GameObject go, bool trainBuiltIn)
	{
		Animator animator = go.GetComponentInChildren<Animator>();
		SkinnedMeshRenderer[] componentsInChildren = go.GetComponentsInChildren<SkinnedMeshRenderer>();
		if (trainBuiltIn && !checkedTrainWalk)
		{
			checkedTrainWalk = true;
			Avatar avatar = null;
			if (animator == null)
			{
				animator = go.AddComponent<Animator>();
				avatar = AvatarBuilder.BuildGenericAvatar(go, "Hips");
				if (avatar != null && avatar.isValid)
				{
					animator.avatar = avatar;
				}
			}
			AnimationClip[] array = Resources.LoadAll<AnimationClip>("Zombies/Zombie");
			if (array.Length == 0)
			{
				array = Resources.LoadAll<AnimationClip>("Zombies");
			}
			trainWalkPoses = BakeTrainClip(go, animator, componentsInChildren, array, "walk");
			trainRunPoses = BakeTrainClip(go, animator, componentsInChildren, array, "run");
			if (avatar != null)
			{
				UnityEngine.Object.Destroy(avatar);
			}
		}
		if (animator != null)
		{
			UnityEngine.Object.Destroy(animator);
		}
		bool flag = trainBuiltIn && trainWalkPoses != null && trainWalkPoses.Length == componentsInChildren.Length;
		MeshFilter[] array2 = (flag ? new MeshFilter[componentsInChildren.Length] : null);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = componentsInChildren[i];
			if (!(skinnedMeshRenderer == null) && !(skinnedMeshRenderer.sharedMesh == null))
			{
				string text = skinnedMeshRenderer.sharedMesh.name + "#" + i;
				if (!_bakedZ.TryGetValue(text, out var value) || value == null)
				{
					value = new Mesh
					{
						name = "ZombieBaked_" + text
					};
					skinnedMeshRenderer.BakeMesh(value, useScale: false);
					value.RecalculateBounds();
					_bakedZ[text] = value;
				}
				Material[] sharedMaterials = skinnedMeshRenderer.sharedMaterials;
				GameObject gameObject = skinnedMeshRenderer.gameObject;
				UnityEngine.Object.DestroyImmediate(skinnedMeshRenderer);
				MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
				meshFilter.sharedMesh = value;
				if (flag)
				{
					array2[i] = meshFilter;
				}
				MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
				FieldScene.Changed(meshRenderer);
				meshRenderer.sharedMaterials = sharedMaterials;
			}
		}
		if (flag)
		{
			go.AddComponent<BakedZombieWalk>().Initialize(array2, trainWalkPoses, trainRunPoses);
		}
	}

	private static Mesh[][] BakeTrainClip(GameObject model, Animator animator, SkinnedMeshRenderer[] renderers, AnimationClip[] clips, string action)
	{
		AnimationClip animationClip = null;
		foreach (AnimationClip animationClip2 in clips)
		{
			if (!(animationClip2.length <= 0.1f) && animationClip2.name.EndsWith(action, StringComparison.OrdinalIgnoreCase))
			{
				animationClip = animationClip2;
				break;
			}
		}
		if (animationClip == null || animator == null || renderers.Length == 0 || Array.Exists(renderers, (SkinnedMeshRenderer r) => r.sharedMesh == null))
		{
			Debug.Log($"Train {action} unavailable: {clips.Length} clips, {renderers.Length} skinned renderers, animator={animator != null}.");
			return null;
		}
		Transform[] componentsInChildren = model.GetComponentsInChildren<Transform>();
		(Vector3, Quaternion, Vector3)[] array = new(Vector3, Quaternion, Vector3)[componentsInChildren.Length];
		for (int num = 0; num < componentsInChildren.Length; num++)
		{
			array[num] = (componentsInChildren[num].localPosition, componentsInChildren[num].localRotation, componentsInChildren[num].localScale);
		}
		Mesh[][] array2 = new Mesh[renderers.Length][];
		for (int num2 = 0; num2 < array2.Length; num2++)
		{
			array2[num2] = new Mesh[8];
		}
		PlayableGraph graph = PlayableGraph.Create("Bake train zombie " + action);
		try
		{
			animator.applyRootMotion = false;
			animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
			AnimationClipPlayable animationClipPlayable = AnimationClipPlayable.Create(graph, animationClip);
			animationClipPlayable.SetApplyFootIK(value: false);
			AnimationPlayableOutput.Create(graph, action, animator).SetSourcePlayable(animationClipPlayable);
			graph.Play();
			for (int num3 = 0; num3 < 8; num3++)
			{
				animationClipPlayable.SetTime((float)num3 * animationClip.length / 8f);
				graph.Evaluate();
				model.transform.localPosition = array[0].Item1;
				model.transform.localRotation = array[0].Item2;
				model.transform.localScale = array[0].Item3;
				for (int num4 = 0; num4 < renderers.Length; num4++)
				{
					Mesh mesh = new Mesh
					{
						name = $"Zombie {action} {num4}/{num3}"
					};
					renderers[num4].BakeMesh(mesh, useScale: false);
					mesh.RecalculateBounds();
					array2[num4][num3] = mesh;
				}
			}
		}
		finally
		{
			graph.Destroy();
		}
		for (int num5 = 0; num5 < componentsInChildren.Length; num5++)
		{
			componentsInChildren[num5].localPosition = array[num5].Item1;
			componentsInChildren[num5].localRotation = array[num5].Item2;
			componentsInChildren[num5].localScale = array[num5].Item3;
		}
		Vector3[] vertices = array2[0][0].vertices;
		bool flag = false;
		for (int num6 = 1; num6 < 8; num6++)
		{
			if (flag)
			{
				break;
			}
			Vector3[] vertices2 = array2[0][num6].vertices;
			for (int num7 = 0; num7 < vertices2.Length; num7++)
			{
				if (!((vertices2[num7] - vertices[num7]).sqrMagnitude < 0.0001f))
				{
					flag = true;
					break;
				}
			}
		}
		if (!flag)
		{
			Debug.Log("Train " + action + " unavailable: " + animationClip.name + " samples produce identical baked vertices.");
			Mesh[][] array3 = array2;
			foreach (Mesh[] array4 in array3)
			{
				for (int num8 = 0; num8 < array4.Length; num8++)
				{
					UnityEngine.Object.Destroy(array4[num8]);
				}
			}
			return null;
		}
		Debug.Log($"Train zombie visual prepared {animationClip.name}: {8} batched {action} poses.");
		return array2;
	}

    private static Quaternion? importedZombieFacing;

    private static Quaternion ImportedZombieFacing(Transform model)
    {
        if (importedZombieFacing.HasValue) return importedZombieFacing.Value;
        Transform leftFoot = null, rightFoot = null, leftToe = null, rightToe = null;
        foreach (var bone in model.GetComponentsInChildren<Transform>(true)) {
            if (bone.name.EndsWith("LeftFoot", StringComparison.OrdinalIgnoreCase)) leftFoot = bone;
            else if (bone.name.EndsWith("RightFoot", StringComparison.OrdinalIgnoreCase)) rightFoot = bone;
            else if (bone.name.EndsWith("LeftToeBase", StringComparison.OrdinalIgnoreCase)) leftToe = bone;
            else if (bone.name.EndsWith("RightToeBase", StringComparison.OrdinalIgnoreCase)) rightToe = bone;
        }
        Vector3 forward = Vector3.zero;
        if (leftFoot && leftToe) forward += leftToe.position - leftFoot.position;
        if (rightFoot && rightToe) forward += rightToe.position - rightFoot.position;
        forward = Vector3.ProjectOnPlane(model.InverseTransformDirection(forward), Vector3.up);
        importedZombieFacing = forward.sqrMagnitude > .000001f
            ? Quaternion.Inverse(Quaternion.LookRotation(forward))
            : Quaternion.Euler(0, 180f, 0);
        return importedZombieFacing.Value;
    }

	private static GameObject TryBuildZombieModel(int kind)
	{
		if (_zModelFailed)
		{
			return null;
		}
		Material material = ZombieMat(kind);
		GameObject gameObject = ((material != null) ? Resources.Load<GameObject>("Zombies/Zombie") : null);
		if (gameObject == null)
		{
			if (material != null)
			{
				_zModelFailed = true;
			}
			return null;
		}
		GameObject gameObject2 = new GameObject("ZombieModel");
		GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject, gameObject2.transform, worldPositionStays: false);
		FieldScene.Cloned(gameObject3);
		GameObject gameObject4 = gameObject3;
		bool flag = material == trainBuiltInZombieMaterials[Mathf.Clamp(kind, 0, 10)];
		gameObject4.transform.localScale = (flag ? Vector3.one : (Vector3.one * (0.29999998f * ZombieScaleMul(kind))));
		gameObject4.transform.localPosition = Vector3.zero;
		gameObject4.transform.localRotation = ImportedZombieFacing(gameObject4.transform);
		Renderer[] componentsInChildren = gameObject4.GetComponentsInChildren<Renderer>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].sharedMaterial = material;
		}
		Collider[] componentsInChildren2 = gameObject4.GetComponentsInChildren<Collider>();
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.Destroy(componentsInChildren2[i]);
		}
		BakeStatic(gameObject4, flag);
		if (flag)
		{
			if (!trainZombieImportedBounds.HasValue)
			{
				MeshRenderer[] componentsInChildren3 = gameObject4.GetComponentsInChildren<MeshRenderer>();
				if (componentsInChildren3.Length != 0)
				{
					Bounds bounds = componentsInChildren3[0].bounds;
					for (int j = 1; j < componentsInChildren3.Length; j++)
					{
						bounds.Encapsulate(componentsInChildren3[j].bounds);
					}
					if (bounds.size.y > 0.01f)
					{
						trainZombieImportedBounds = bounds;
					}
				}
			}
			if (!trainZombieImportedBounds.HasValue)
			{
				UnityEngine.Object.Destroy(gameObject2);
				return null;
			}
			Bounds value = trainZombieImportedBounds.Value;
			float num = 2.06f * ZombieScaleMul(kind) / value.size.y;
			gameObject4.transform.localScale = Vector3.one * num;
			gameObject4.transform.localPosition = -new Vector3(value.center.x, value.min.y, value.center.z) * num;
		}
		return gameObject2;
	}

	public static GameObject BuildZombie(int kind = 0)
	{
		GameObject gameObject = new GameObject("ZombieModel");
		Transform transform = gameObject.transform;
		Color c;
		Color c2;
		switch (kind)
		{
		case 1:
			c = new Color(0.38f, 0.5f, 0.3f);
			c2 = new Color(0.22f, 0.28f, 0.16f);
			break;
		case 2:
			c = new Color(0.46f, 0.42f, 0.22f);
			c2 = new Color(0.28f, 0.26f, 0.14f);
			break;
		case 3:
			c = new Color(0.5f, 0.45f, 0.24f);
			c2 = new Color(0.3f, 0.26f, 0.15f);
			break;
		case 4:
			c = new Color(0.7f, 0.35f, 0.18f);
			c2 = new Color(0.4f, 0.2f, 0.12f);
			break;
		case 5:
			c = new Color(0.35f, 0.55f, 0.22f);
			c2 = new Color(0.2f, 0.32f, 0.13f);
			break;
		case 6:
			c = new Color(0.48f, 0.36f, 0.6f);
			c2 = new Color(0.28f, 0.22f, 0.38f);
			break;
		case 7:
			c = new Color(0.52f, 0.3f, 0.24f);
			c2 = new Color(0.32f, 0.18f, 0.15f);
			break;
		case 8:
			c = new Color(0.12f, 0.12f, 0.17f);
			c2 = new Color(0.06f, 0.06f, 0.09f);
			break;
		case 9:
			c = new Color(0.62f, 0.66f, 0.78f);
			c2 = new Color(0.4f, 0.43f, 0.52f);
			break;
		case 10:
			c = new Color(0.25f, 0.55f, 0.52f);
			c2 = new Color(0.14f, 0.32f, 0.3f);
			break;
		default:
			c = new Color(0.4f, 0.55f, 0.25f);
			c2 = new Color(0.24f, 0.3f, 0.16f);
			break;
		}
		Prim(PrimitiveType.Capsule, transform, new Vector3(-0.2f, 0.5f, 0f), new Vector3(0.22f, 0.5f, 0.22f), c2);
		Prim(PrimitiveType.Capsule, transform, new Vector3(0.2f, 0.5f, 0f), new Vector3(0.22f, 0.5f, 0.22f), c2);
		Prim(PrimitiveType.Capsule, transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.6f, 0.45f, 0.4f), c);
		Prim(PrimitiveType.Sphere, transform, new Vector3(0f, 1.95f, 0f), new Vector3(0.45f, 0.45f, 0.45f), c);
		Prim(PrimitiveType.Capsule, transform, new Vector3(-0.35f, 1.45f, 0.3f), new Vector3(0.16f, 0.32f, 0.16f), c2, new Vector3(90f, 0f, 0f));
		Prim(PrimitiveType.Capsule, transform, new Vector3(0.35f, 1.45f, 0.3f), new Vector3(0.16f, 0.32f, 0.16f), c2, new Vector3(90f, 0f, 0f));
		switch (kind)
		{
		case 1:
		{
			Color c3 = new Color(0.12f, 0.12f, 0.14f);
			Prim(PrimitiveType.Cube, transform, new Vector3(0.4f, 1.45f, 0.6f), new Vector3(0.09f, 0.09f, 0.26f), c3);
			Prim(PrimitiveType.Cube, transform, new Vector3(0.4f, 1.36f, 0.52f), new Vector3(0.08f, 0.12f, 0.09f), c3);
			break;
		}
		case 3:
			Prim(c: new Color(0.15f, 0.16f, 0.13f), type: PrimitiveType.Cylinder, parent: transform, pos: new Vector3(0.32f, 1.6f, 0.45f), scale: new Vector3(0.13f, 0.4f, 0.13f), euler: new Vector3(75f, 0f, 0f));
			Prim(PrimitiveType.Cylinder, transform, new Vector3(0.32f, 1.72f, 0.75f), new Vector3(0.17f, 0.1f, 0.17f), new Color(0.22f, 0.22f, 0.2f), new Vector3(75f, 0f, 0f));
			break;
		}
		switch (kind)
		{
		case 7:
			gameObject.transform.localScale = Vector3.one * 2f;
			break;
		case 2:
			gameObject.transform.localScale = Vector3.one * 1.35f;
			break;
		case 5:
			gameObject.transform.localScale = Vector3.one * 1.3f;
			break;
		case 4:
			gameObject.transform.localScale = Vector3.one * 0.82f;
			break;
		case 9:
			gameObject.transform.localScale = Vector3.one * 0.55f;
			break;
		case 10:
			gameObject.transform.localScale = Vector3.one * 1.12f;
			break;
		}
		return gameObject;
	}
}
