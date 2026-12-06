using UnityEngine;

public class StreetLamp : Buildable
{
	private Light lamp;

	private Renderer bulb;

	private static Material bulbOn;

	private static Material bulbOff;

	protected override void Awake()
	{
		BuildCost = 30;
		MaxLevel = 1;
		BuildTime = 1.5f;
		base.Awake();
	}

	protected override void ApplyLevel()
	{
		MaxHealth = 120f;
		Health = MaxHealth;
	}

	protected override void Update()
	{
		if (FieldLoad.Active)
		{
			return;
		}
		base.Update();
		if (bulb == null)
		{
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (renderer.name == "Bulb")
				{
					bulb = renderer;
					break;
				}
			}
		}
		bool flag = !Building && !BeingMoved && DayNight.Night01 > 0.25f && !base.NoGridPower;
		if (lamp == null)
		{
			GameObject gameObject = new GameObject("LampLight");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject.transform.localPosition = new Vector3(0f, 3.85f, 0.9f);
			lamp = gameObject.AddComponent<Light>();
			lamp.type = LightType.Point;
			lamp.color = new Color(1f, 0.84f, 0.58f);
			lamp.range = 17f;
			lamp.shadows = LightShadows.None;
		}
		lamp.enabled = flag;
		if (flag)
		{
			lamp.intensity = 2.6f * Mathf.Clamp01((DayNight.Night01 - 0.25f) / 0.4f);
		}
		if (bulb != null)
		{
			if (bulbOn == null)
			{
				bulbOn = Unlit(new Color(1f, 0.9f, 0.6f));
				bulbOff = Unlit(new Color(0.35f, 0.34f, 0.3f));
			}
			Material material = (flag ? bulbOn : bulbOff);
			if (bulb.sharedMaterial != material)
			{
				bulb.sharedMaterial = material;
			}
		}
	}

	internal static Material Unlit(Color c)
	{
		Material material = new Material(GameBootstrap.LineShader());
		if (material.HasProperty("_BaseColor"))
		{
			material.SetColor("_BaseColor", c);
		}
		if (material.HasProperty("_Color"))
		{
			material.SetColor("_Color", c);
		}
		material.color = c;
		return material;
	}
}
