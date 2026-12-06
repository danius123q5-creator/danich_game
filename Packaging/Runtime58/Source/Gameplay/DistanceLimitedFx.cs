using UnityEngine;

public sealed class DistanceLimitedFx : MonoBehaviour
{
	private Renderer[] renderers;

	private Light[] lights;

	private float expires;

	private void Awake()
	{
		expires = Time.realtimeSinceStartup + 3f;
	}

	private void LateUpdate()
	{
		if (Time.realtimeSinceStartup >= expires)
		{
			Object.Destroy(base.gameObject);
			return;
		}
		if (renderers == null)
		{
			renderers = GetComponentsInChildren<Renderer>();
			lights = GetComponentsInChildren<Light>();
		}
		Renderer[] array = renderers;
		foreach (Renderer renderer in array)
		{
			if (renderer != null)
			{
				renderer.enabled = NearEffects.Visible(renderer.bounds.center, renderer.bounds.extents.magnitude);
			}
		}
		Light[] array2 = lights;
		foreach (Light light in array2)
		{
			if (light != null)
			{
				light.enabled = NearEffects.Visible(light.transform.position, light.range);
			}
		}
	}
}
