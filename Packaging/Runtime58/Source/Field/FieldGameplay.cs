using System;
using UnityEngine;

public static class FieldGameplay
{
	public const int WindTurbineId = 64;
    public const int WindOil = 150;

    public const int BatteryId = 58;

	public const float ImpactRadius = 35f;

	private static Vector2? cataloguePress;

	public static int PlacementOil(int metal, int type)
	{
		if (type == WindTurbineId) return WindOil;
        if (type != 58)
		{
			if (metal > 0)
			{
				return Mathf.Max(1, Mathf.RoundToInt((float)metal * 0.3f));
			}
			return 0;
		}
		return 210;
	}

	public static Vector3 Steer(Vector3 desired, EnemyDrone drone)
	{
		return Vector3.RotateTowards(drone.transform.forward, desired, 3.5f * Time.deltaTime, 0f).normalized;
	}

	public static void Catalogue(ref string[] ru, ref string[] en, ref int[] costs, ref string[] desc, ref string[] descEn, int[][] groups)
	{
		if (ru.Length != 58 || desc.Length != 57)
		{
			throw new InvalidOperationException("Unexpected 5.7.1.1 building catalogue");
		}
		Append(ref desc, "РСЗО выпускает залп из десяти ракет по скоплению зомби. Требуется питание.");
		Append(ref descEn, "Grid-powered launcher. Fires ten rockets at a group of zombies.");
		Append(ref ru, "БАЛЛИСТИЧЕСКАЯ РАКЕТА");
		Append(ref en, "BALLISTIC MISSILE");
		Append(ref desc, "Вертикальный старт. Через 20 секунд пять ракет снижаются над целью. Каждый взрыв поражает всех в радиусе 35 м, включая своих.");
		Append(ref descEn, "Vertical launch. After 20 seconds five missiles descend. Each blast damages everyone within 35 m, including allies.");
		Append(ref costs, 900);
		Append(ref groups[6], 58);
	}

	private static void Append<T>(ref T[] array, T value)
	{
		Array.Resize(ref array, array.Length + 1);
		array[array.Length - 1] = value;
	}

	public static Vector2? ContentPoint(Rect view, Vector2 mouse, Vector2 scroll)
	{
		if (!view.Contains(mouse))
		{
			return null;
		}
		return mouse - view.position + scroll;
	}

	public static void CatalogueInput(Vector2 scroll)
	{
		Event current = Event.current;
		Rect view = new Rect(UI.W * 0.46f, UI.H * 0.105f, UI.W * 0.5f - 24f, UI.H * 0.78f);
		cataloguePress = ((GUI.enabled && current.type == EventType.MouseDown && current.button == 0) ? ContentPoint(view, current.mousePosition, scroll) : ((Vector2?)null));
	}

	public static bool Choose(Rect rect, string text, GUIStyle style)
	{
		bool flag = GUI.enabled && cataloguePress.HasValue && rect.Contains(cataloguePress.Value);
		if (flag)
		{
			cataloguePress = null;
			Event.current.Use();
		}
		return EngineerUI.Button(rect, text, style) || flag;
	}

	public static float ConstructionScale(float end, float buildTime)
	{
		return Mathf.SmoothStep(0.3f, 1f, 1f - (end - Time.time) / Mathf.Max(0.01f, buildTime));
	}

	public static Vector3 Flight(Vector3 start, Vector3 end, float t)
	{
		t = Mathf.Clamp01(t);
		float t2 = t * t * (3f - 2f * t);
		Vector3 result = Vector3.Lerp(start, end + Vector3.up * 0.4f, t2);
		float num = GameBootstrap.Hill(result.x, result.z) + 11f;
		float num2 = Mathf.SmoothStep(0f, 1f, t / 0.26f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.29f);
		result.y += Mathf.Max(0f, num - result.y) * num2;
		return result;
	}

	public static GameObject Part(Transform parent, string name, PrimitiveType shape, Vector3 pos, Vector3 size, Color color)
	{
		GameObject gameObject = GameObject.CreatePrimitive(shape);
		gameObject.name = name;
		Collider component = gameObject.GetComponent<Collider>();
		component.enabled = false;
		UnityEngine.Object.Destroy(component);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = pos;
		gameObject.transform.localScale = size;
		GameBootstrap.SetColor(gameObject, color);
		FieldSurfaces.Apply(gameObject.GetComponent<Renderer>());
		return gameObject;
	}

	public static Buildable Battery(GameObject root)
	{
		return root.AddComponent<ClusterBattery>();
	}

	public static GameObject BatteryModel(int level)
	{
		GameObject gameObject = new GameObject("ClusterBatteryModel");
		Transform transform = gameObject.transform;
		Part(transform, "Concrete footing", PrimitiveType.Cube, Vector3.up * 0.23f, new Vector3(4f, 0.46f, 4f), new Color(0.48f, 0.49f, 0.46f));
		for (int i = 0; i < 4; i++)
		{
			Vector3 pos = Quaternion.Euler(0f, i * 90, 0f) * new Vector3(1.4f, 1.25f, 0f);
			Part(transform, "Steel launch guide", PrimitiveType.Cube, pos, new Vector3(0.3f, 2f, 0.3f), new Color(0.32f, 0.36f, 0.29f));
		}
		Body(transform, Vector3.up * 3.3f, 1f);
		return gameObject;
	}

	public static Transform Body(Transform parent, Vector3 localPosition, float scale)
	{
		Transform transform = new GameObject("Flight body").transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = localPosition;
		Part(transform, "Painted steel", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.9f, 2.1f, 0.9f), new Color(0.55f, 0.58f, 0.44f));
		Part(transform, "Nose cap", PrimitiveType.Sphere, Vector3.up * 2.05f, new Vector3(0.9f, 1.2f, 0.9f), new Color(0.72f, 0.32f, 0.18f));
		for (int i = 0; i < 4; i++)
		{
			Quaternion quaternion = Quaternion.Euler(0f, i * 90, 0f);
			Part(transform, "Steel fin", PrimitiveType.Cube, quaternion * new Vector3(0.5f, -1.65f, 0f), new Vector3(0.55f, 0.85f, 0.12f), Color.gray).transform.localRotation = quaternion;
		}
		transform.localScale = Vector3.one * scale;
		return transform;
	}

	public static void AirPop(Component target)
	{
		Vector3 position = target.transform.position;
		Effects.Fireball(position, 2.6f);
		Effects.Shockwave(position, 5f);
		Effects.SmokePlume(position, 1.6f);
	}

	public static void Shock(Vector3 point)
	{
		Effects.Shockwave(point, 6f);
		FieldGeometry.Blast(point, 3.2f);
	}

	public static void Strike(Vector3 point)
	{
		WeaponFireVisuals.Impact(point, 12f);
		Effects.Explosion(point);
		if (NearEffects.Visible(point, 10f)) {
			Effects.Fireball(point, 10f);
			Effects.Shockwave(point, 35f);
			Effects.SmokePlume(point, 6f);
		}
		FieldGeometry.Blast(point, 35f);
		Zombie[] array = Zombie.All.ToArray();
		foreach (Zombie zombie in array)
		{
			if (InRange(zombie, point))
			{
				zombie.TakeDamage(1200f, Lang.T("баллистическая ракета", "ballistic missile"));
			}
		}
		Buildable[] array2 = Buildable.All.ToArray();
		foreach (Buildable buildable in array2)
		{
			if (InRange(buildable, point))
			{
				buildable.TakeDamage(1200f);
			}
		}
		PlayerController[] array3 = PlayerController.All.ToArray();
		foreach (PlayerController playerController in array3)
		{
			if (InRange(playerController, point))
			{
				playerController.TakeDamage(1200f);
			}
		}
		AllyPawn[] array4 = AllyPawn.All.ToArray();
		foreach (AllyPawn allyPawn in array4)
		{
			if (InRange(allyPawn, point))
			{
				UnityEngine.Object.Destroy(allyPawn.gameObject);
			}
		}
		Core[] array5 = UnityEngine.Object.FindObjectsByType<Core>(FindObjectsSortMode.None);
		foreach (Core core in array5)
		{
			if (InRange(core, point))
			{
				core.TakeDamage(1200f);
			}
		}
		EnemyDrone[] array6 = UnityEngine.Object.FindObjectsByType<EnemyDrone>(FindObjectsSortMode.None);
		foreach (EnemyDrone enemyDrone in array6)
		{
			if (InRange(enemyDrone, point))
			{
				enemyDrone.ShootDown();
			}
		}
		Bird[] array7 = UnityEngine.Object.FindObjectsByType<Bird>(FindObjectsSortMode.None);
		foreach (Bird bird in array7)
		{
			if (InRange(bird, point))
			{
				bird.ShootDown(bySam: true);
			}
		}
		Bomber[] array8 = UnityEngine.Object.FindObjectsByType<Bomber>(FindObjectsSortMode.None);
		foreach (Bomber bomber in array8)
		{
			if (InRange(bomber, point))
			{
				bomber.CrashDown();
			}
		}
		
		
		if (DeathTrain.Active)
		{
			TrainRaiderVehicle[] array9 = UnityEngine.Object.FindObjectsByType<TrainRaiderVehicle>();
			foreach (TrainRaiderVehicle trainRaiderVehicle in array9)
			{
				if (InRange(trainRaiderVehicle, point))
				{
					trainRaiderVehicle.TakeDamage(1200f);
				}
			}
		}
	}

	private static bool InRange(Component actor, Vector3 point)
	{
		if ((bool)actor)
		{
			return (actor.transform.position - point).sqrMagnitude <= 1225f;
		}
		return false;
	}

	public static void Built(Buildable b, Transform visual)
	{
		FieldGeometry.Building(b, visual);
		if (b.Building && !b.GetComponent<Worksite>())
		{
			b.gameObject.AddComponent<Worksite>().Init(b, visual);
		}
	}

	public static void Death(Zombie z)
	{
		if (!z.GetComponent<TrainSandSnake>())
		{
			Transform transform = z.transform;
			float scale = Mathf.Clamp(transform.lossyScale.y, 0.65f, 2.5f);
			Color color = new Color(0.29f, 0.34f, 0.25f);
			Color color2 = new Color(0.49f, 0.52f, 0.36f);
			MeshRenderer componentInChildren = z.GetComponentInChildren<MeshRenderer>();
			if ((bool)componentInChildren && (bool)componentInChildren.sharedMaterial && componentInChildren.sharedMaterial.HasProperty("_Color"))
			{
				color = componentInChildren.sharedMaterial.color;
			}
			Limb(transform, scale, "Head", new Vector3(0f, 1.7f, 0f), new Vector3(0.36f, 0.42f, 0.35f), color2);
			Limb(transform, scale, "Torso", new Vector3(0f, 1.16f, 0f), new Vector3(0.52f, 0.65f, 0.32f), color);
			for (int i = -1; i <= 1; i += 2)
			{
				Limb(transform, scale, "Arm", new Vector3((float)i * 0.37f, 1.14f, 0f), new Vector3(0.17f, 0.58f, 0.19f), color2);
				Limb(transform, scale, "Leg", new Vector3((float)i * 0.16f, 0.48f, 0f), new Vector3(0.21f, 0.68f, 0.24f), color * 0.78f);
			}
		}
	}

	private static void Limb(Transform t, float scale, string name, Vector3 offset, Vector3 size, Color color)
	{
		color.a = 1f;
		FieldFragments.Spawn(name, t.position + t.rotation * (offset * scale), t.rotation, size * scale, color, t.rotation * (new Vector3(offset.x * 5f, 2.3f, 0f) + UnityEngine.Random.insideUnitSphere * 1.7f));
	}
}
