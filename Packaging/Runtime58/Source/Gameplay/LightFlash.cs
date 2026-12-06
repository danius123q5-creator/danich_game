using UnityEngine;

public class LightFlash : MonoBehaviour
{
	private Light l;

	private float t;

	private float i0;

	private void Start()
	{
		l = GetComponent<Light>();
		i0 = ((l != null) ? l.intensity : 0f);
	}

	private void Update()
	{
		t += Time.deltaTime;
		float b = 1f - t / 0.35f;
		if (l != null)
		{
			l.intensity = i0 * Mathf.Max(0f, b);
		}
		if (t >= 0.35f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
