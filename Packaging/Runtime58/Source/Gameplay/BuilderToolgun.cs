using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class BuilderToolgun : MonoBehaviour
{
	private readonly List<Mesh> ownedMeshes = new List<Mesh>();

	private TextMesh display;

	private int lastBuild = -1;

	private Vector2Int lastPrice;

	private bool lastAffordable;

	private bool lastEnglish;

	private static readonly Color Steel = new Color(0.12f, 0.15f, 0.17f);

	private static readonly Color Alloy = new Color(0.43f, 0.49f, 0.52f);

	private static readonly Color Board = new Color(0.035f, 0.3f, 0.18f);

	private static readonly Color Gold = new Color(0.82f, 0.57f, 0.18f);

	private static readonly Color Rubber = new Color(0.035f, 0.04f, 0.045f);

	private static readonly Color Cyan = new Color(0.1f, 0.85f, 0.92f);

	public static BuilderToolgun Create(Transform parent)
	{
		GameObject obj = new GameObject("BuilderToolgun");
		obj.transform.SetParent(parent, worldPositionStays: false);
		obj.transform.localScale = Vector3.one * 0.75f;
		obj.transform.localRotation = Quaternion.Euler(0f, -22f, 0f);
		BuilderToolgun builderToolgun = obj.AddComponent<BuilderToolgun>();
		builderToolgun.Build();
		return builderToolgun;
	}

	private GameObject Part(string name, PrimitiveType type, Vector3 pos, Vector3 size, Color color, Vector3 angles = default(Vector3))
	{
		GameObject obj = GameObject.CreatePrimitive(type);
		FieldScene.Changed(obj);
		obj.name = name;
		Collider component = obj.GetComponent<Collider>();
		component.enabled = false;
		Object.Destroy(component);
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localPosition = pos;
		obj.transform.localScale = size;
		obj.transform.localEulerAngles = angles;
		GameBootstrap.SetColor(obj, color);
		Renderer component2 = obj.GetComponent<Renderer>();
		component2.shadowCastingMode = ShadowCastingMode.Off;
		component2.receiveShadows = false;
		return obj;
	}

	private void Box(string name, Vector3 pos, Vector3 size, Color c, Vector3 angles = default(Vector3))
	{
		Part(name, PrimitiveType.Cube, pos, size, c, angles);
	}

	private void Tube(string name, Vector3 a, Vector3 b, float radius, Color c)
	{
		Part(name, PrimitiveType.Cylinder, (a + b) * 0.5f, new Vector3(radius * 2f, (b - a).magnitude * 0.5f, radius * 2f), c).transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
	}

	private void Wire(Color color, params Vector3[] points)
	{
		for (int i = 1; i < points.Length; i++)
		{
			Tube("Insulated cable", points[i - 1], points[i], 0.005f, color);
		}
		for (int j = 1; j < points.Length - 1; j++)
		{
			Part("Cable bend", PrimitiveType.Sphere, points[j], Vector3.one * 0.01f, color);
		}
	}

	private void Build()
	{
		Box("Pistol receiver", new Vector3(0f, 0f, 0.07f), new Vector3(0.14f, 0.12f, 0.34f), Steel);
		Box("Upper rail", new Vector3(0f, 0.07f, 0.06f), new Vector3(0.16f, 0.025f, 0.35f), Alloy);
		Box("Grip", new Vector3(0f, -0.15f, -0.09f), new Vector3(0.11f, 0.24f, 0.1f), Rubber, new Vector3(-18f, 0f, 0f));
		Box("Grip base", new Vector3(0f, -0.27f, -0.13f), new Vector3(0.13f, 0.035f, 0.13f), Alloy);
		for (int i = 0; i < 5; i++)
		{
			Box("Grip rib", new Vector3(-0.057f, -0.07f - (float)i * 0.034f, -0.09f - (float)i * 0.01f), new Vector3(0.008f, 0.008f, 0.09f), Alloy);
		}
		Tube("Emitter barrel", new Vector3(0f, 0.01f, 0.19f), new Vector3(0f, 0.01f, 0.43f), 0.037f, Steel);
		for (int j = 0; j < 4; j++)
		{
			Tube("Emitter collar", new Vector3(0f, 0.01f, 0.27f + (float)j * 0.045f), new Vector3(0f, 0.01f, 0.282f + (float)j * 0.045f), 0.048f, Alloy);
		}
		Tube("Emitter lens", new Vector3(0f, 0.01f, 0.43f), new Vector3(0f, 0.01f, 0.445f), 0.026f, Cyan);
		Box("Trigger guard front", new Vector3(0f, -0.12f, 0.07f), new Vector3(0.025f, 0.13f, 0.025f), Alloy);
		Box("Trigger guard base", new Vector3(0f, -0.18f, 0.005f), new Vector3(0.025f, 0.025f, 0.15f), Alloy);
		Box("Trigger", new Vector3(0f, -0.085f, -0.005f), new Vector3(0.02f, 0.07f, 0.024f), Gold, new Vector3(-20f, 0f, 0f));
		Box("Top circuit board", new Vector3(0f, 0.105f, 0.075f), new Vector3(0.205f, 0.018f, 0.27f), Board);
		Box("Side circuit board", new Vector3(-0.088f, 0.005f, 0.055f), new Vector3(0.012f, 0.12f, 0.255f), Board);
		for (int k = 0; k < 8; k++)
		{
			Box("PCB copper track", new Vector3(-0.084f + (float)k * 0.024f, 0.116f, 0.075f), new Vector3(0.003f, 0.002f, 0.23f), Gold);
			Box("Side copper track", new Vector3(-0.095f, -0.042f + (float)k * 0.013f, 0.06f), new Vector3(0.002f, 0.003f, 0.225f), Gold);
		}
		Box("Processor", new Vector3(0f, 0.129f, 0.075f), new Vector3(0.07f, 0.025f, 0.075f), Rubber);
		Box("Side controller", new Vector3(-0.102f, 0.005f, 0.055f), new Vector3(0.025f, 0.055f, 0.065f), Rubber);
		for (int l = 0; l < 6; l++)
		{
			for (int m = -1; m <= 1; m += 2)
			{
				Box("Processor pin", new Vector3((float)m * 0.043f, 0.128f, 0.047f + (float)l * 0.011f), new Vector3(0.016f, 0.006f, 0.004f), Alloy);
			}
		}
		for (int n = 0; n < 4; n++)
		{
			Part("Capacitor", PrimitiveType.Cylinder, new Vector3(0.065f, 0.142f, -0.025f + (float)n * 0.052f), new Vector3(0.023f, 0.025f, 0.023f), Alloy);
			Box("Connector", new Vector3(-0.068f, 0.128f, -0.025f + (float)n * 0.052f), new Vector3(0.032f, 0.022f, 0.022f), Rubber);
		}
		for (int num = 0; num < 5; num++)
		{
			Box("Heat sink fin", new Vector3(0.005f, 0.14f, 0.17f + (float)num * 0.009f), new Vector3(0.075f, 0.035f, 0.004f), Alloy);
		}
		GameObject gameObject = new GameObject("Screen mount");
		gameObject.transform.SetParent(base.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.16f, -0.12f);
		gameObject.transform.localEulerAngles = new Vector3(18f, 0f, 0f);
		Part("Screen bezel", PrimitiveType.Cube, Vector3.zero, new Vector3(0.245f, 0.155f, 0.034f), Alloy).transform.SetParent(gameObject.transform, worldPositionStays: false);
		GameObject obj = Part("Screen glass", PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), new Vector3(0.218f, 0.126f, 0.009f), new Color(0.015f, 0.055f, 0.065f));
		obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 0f, -0.02f);
		GameObject gameObject2 = new GameObject("Live builder display");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(-0.099f, 0.051f, -0.027f);
		display = gameObject2.AddComponent<TextMesh>();
		display.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		display.fontSize = 40;
		display.characterSize = 0.0045f;
		display.anchor = TextAnchor.UpperLeft;
		display.color = Cyan;
		display.GetComponent<MeshRenderer>().sharedMaterial = display.font.material;
		for (int num2 = 0; num2 < 3; num2++)
		{
			Part("Status LED", PrimitiveType.Sphere, new Vector3(0.08f - (float)num2 * 0.035f, 0.25f, -0.1f), Vector3.one * 0.016f, (num2 == 0) ? Cyan : Gold);
		}
		Color[] array = new Color[5]
		{
			new Color(0.9f, 0.16f, 0.08f),
			new Color(1f, 0.55f, 0.07f),
			new Color(0.1f, 0.4f, 0.95f),
			Rubber,
			new Color(0.7f, 0.2f, 0.8f)
		};
		for (int num3 = 0; num3 < 5; num3++)
		{
			float num4 = -0.1f - (float)num3 * 0.014f;
			Wire(array[num3], new Vector3(-0.07f, 0.13f, -0.02f + (float)num3 * 0.03f), new Vector3(num4, 0.2f, 0.02f + (float)num3 * 0.025f), new Vector3(num4 - 0.025f, 0.22f, 0.19f + (float)num3 * 0.015f), new Vector3(num4 - 0.015f, 0.09f, 0.29f), new Vector3(-0.03f, 0.035f, 0.34f));
		}
		Wire(Gold, new Vector3(0.09f, 0.12f, -0.035f), new Vector3(0.14f, 0.17f, 0.04f), new Vector3(0.145f, 0.12f, 0.21f), new Vector3(0.035f, 0.02f, 0.32f));
		Wire(Rubber, new Vector3(-0.1f, -0.015f, -0.04f), new Vector3(-0.17f, -0.09f, -0.06f), new Vector3(-0.14f, -0.22f, -0.14f), new Vector3(-0.055f, -0.23f, -0.15f));
		Box("Firing hand", new Vector3(0.025f, -0.18f, -0.1f), new Vector3(0.13f, 0.1f, 0.13f), new Color(0.62f, 0.4f, 0.27f), new Vector3(-18f, 0f, 0f));
		Box("Sleeve", new Vector3(0.075f, -0.3f, -0.18f), new Vector3(0.15f, 0.17f, 0.25f), new Color(0.15f, 0.2f, 0.16f), new Vector3(-25f, 0f, -8f));
		CombineParts();
		RefreshDisplay();
	}

	private void CombineParts()
	{
		Dictionary<Material, List<CombineInstance>> dictionary = new Dictionary<Material, List<CombineInstance>>();
		List<GameObject> list = new List<GameObject>();
		MeshFilter[] componentsInChildren = GetComponentsInChildren<MeshFilter>();
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
			if (!(component == null) && !(meshFilter.sharedMesh == null))
			{
				Material sharedMaterial = component.sharedMaterial;
				if (!dictionary.TryGetValue(sharedMaterial, out var value))
				{
					value = new List<CombineInstance>();
					dictionary.Add(sharedMaterial, value);
				}
				value.Add(new CombineInstance
				{
					mesh = meshFilter.sharedMesh,
					transform = base.transform.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix
				});
				component.enabled = false;
				list.Add(meshFilter.gameObject);
			}
		}
		foreach (KeyValuePair<Material, List<CombineInstance>> item in dictionary)
		{
			Mesh mesh = new Mesh
			{
				name = "Toolgun details"
			};
			mesh.CombineMeshes(item.Value.ToArray());
			ownedMeshes.Add(mesh);
			GameObject obj = new GameObject("Toolgun surface");
			obj.transform.SetParent(base.transform, worldPositionStays: false);
			obj.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
			FieldScene.Changed(meshRenderer);
			meshRenderer.sharedMaterial = item.Key;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
		}
		foreach (GameObject item2 in list)
		{
			Object.Destroy(item2);
		}
	}

	private void Update()
	{
		RefreshDisplay();
	}

	private void RefreshDisplay()
	{
		PlayerController me = PlayerController.Me;
		if (me == null || display == null)
		{
			return;
		}
		if (DeathTrain.Active != null && DeathTrain.Active.ConstructionPending)
		{
			TrainItem trainItem = DeathTrainCatalogue.Items[DeathTrain.Active.SelectedConstruction];
			display.text = "TRAIN BUILD // " + (trainItem.Id + 1) + "\n" + trainItem.Name + "\nМЕТАЛЛ " + trainItem.MetalCost + "\nПРОВОДА " + trainItem.WireCost;
			display.color = (DeathTrain.Active.CanInstall(trainItem.Id) ? Cyan : new Color(1f, 0.45f, 0.2f));
			return;
		}
		int selectedBuild = me.SelectedBuild;
		Vector2Int vector2Int = PlayerController.BuildPrice(selectedBuild);
		bool flag = me.Metal >= vector2Int.x && me.Oil >= vector2Int.y;
		if (lastBuild != selectedBuild || lastEnglish != Lang.EN || !(lastPrice == vector2Int) || lastAffordable != flag)
		{
			lastPrice = vector2Int;
			lastAffordable = flag;
			lastBuild = selectedBuild;
			lastEnglish = Lang.EN;
			string text = PlayerController.BuildName(selectedBuild);
			if (text.Length > 17)
			{
				text = text.Substring(0, 17);
			}
			display.text = "BUILD // " + (selectedBuild + 1).ToString("00") + "\n" + text + "\n" + (Lang.EN ? "METAL: " : "МЕТАЛЛ: ") + vector2Int.x + "\n" + (Lang.EN ? "OIL: " : "НЕФТЬ: ") + vector2Int.y + "\n" + ((!flag) ? (Lang.EN ? "NOT ENOUGH" : "НЕ ХВАТАЕТ") : (Lang.EN ? "PER ITEM" : "ЗА 1 ПОСТРОЙКУ"));
			display.color = (flag ? Cyan : new Color(1f, 0.55f, 0.16f));
		}
	}

	private void OnDestroy()
	{
		foreach (Mesh ownedMesh in ownedMeshes)
		{
			if (ownedMesh != null)
			{
				Object.Destroy(ownedMesh);
			}
		}
	}
}
