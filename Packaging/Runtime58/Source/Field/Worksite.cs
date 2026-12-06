using UnityEngine;

public sealed class Worksite : MonoBehaviour
{
	private Buildable building;

	private GameObject tools;

	private Transform hammer;

	public void Init(Buildable b, Transform visual)
	{
		building = b;
		Bounds bounds = new Bounds(base.transform.position, Vector3.one);
		MeshRenderer[] componentsInChildren = visual.GetComponentsInChildren<MeshRenderer>();
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			bounds.Encapsulate(meshRenderer.bounds);
		}
		tools = new GameObject("Construction supplies");
		tools.transform.SetParent(base.transform, worldPositionStays: false);
		tools.transform.localPosition = Vector3.right * (Mathf.Clamp(bounds.extents.x / 0.3f, 0.85f, 5f) + 0.85f);
		Transform parent = tools.transform;
		Color color = new Color(0.56f, 0.38f, 0.2f);
		Color color2 = new Color(0.36f, 0.39f, 0.4f);
		for (int j = 0; j < 2; j++)
		{
			Vector3 vector = new Vector3(0f, 0.28f, (float)j * 0.84f);
			FieldGameplay.Part(parent, "Timber crate", PrimitiveType.Cube, vector, new Vector3(0.94f, 0.55f, 0.66f), color);
			for (int k = -1; k <= 1; k += 2)
			{
				FieldGameplay.Part(parent, "Steel strap", PrimitiveType.Cube, vector + Vector3.right * ((float)k * 0.29f), new Vector3(0.05f, 0.57f, 0.68f), color2);
			}
		}
		hammer = new GameObject("Hammer").transform;
		hammer.SetParent(parent, worldPositionStays: false);
		hammer.localPosition = new Vector3(-0.22f, 0.64f, 0.1f);
		FieldGameplay.Part(hammer, "Wood handle", PrimitiveType.Cube, Vector3.up * 0.24f, new Vector3(0.065f, 0.5f, 0.065f), color);
		FieldGameplay.Part(hammer, "Steel hammer head", PrimitiveType.Cube, Vector3.up * 0.5f, new Vector3(0.3f, 0.13f, 0.13f), color2);
		FieldGameplay.Part(parent, "Steel wrench", PrimitiveType.Cube, new Vector3(0.18f, 0.6f, 0.88f), new Vector3(0.08f, 0.06f, 0.4f), color2);
	}

	private void Update()
	{
		if (!building || !building.Building)
		{
			if ((bool)tools)
			{
				Object.Destroy(tools);
			}
			Object.Destroy(this);
		}
		else
		{
			hammer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-75f, 25f, 0.5f + 0.5f * Mathf.Cos(Time.time * 10f)));
		}
	}
}
