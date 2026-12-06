using UnityEngine;

public class FallingStation : MonoBehaviour
{
	public float delay = 1.5f;

	public float groundY;

	private float t;

	private float vy;

	private void Start()
	{
		Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer != null)
			{
				GameBootstrap.SetColor(renderer.gameObject, new Color(1f, 0.5f, 0.2f));
			}
		}
		TrailRenderer trailRenderer = base.gameObject.AddComponent<TrailRenderer>();
		trailRenderer.time = 1.4f;
		trailRenderer.startWidth = 4.5f;
		trailRenderer.endWidth = 0.3f;
		trailRenderer.minVertexDistance = 0.2f;
		trailRenderer.sharedMaterial = new Material(GameBootstrap.LineShader())
		{
			color = new Color(1f, 0.55f, 0.2f)
		};
		trailRenderer.startColor = new Color(1f, 0.65f, 0.2f, 1f);
		trailRenderer.endColor = new Color(1f, 0.3f, 0.1f, 0f);
	}

	private void Update()
	{
		t += Time.deltaTime;
		if (!(t < delay))
		{
			vy += 42f * Time.deltaTime;
			base.transform.position += Vector3.down * vy * Time.deltaTime;
			base.transform.Rotate(60f * Time.deltaTime, 110f * Time.deltaTime, 35f * Time.deltaTime, Space.Self);
			if (base.transform.position.y <= groundY + 1.5f)
			{
				Vector3 pos = new Vector3(base.transform.position.x, groundY + 1f, base.transform.position.z);
				Effects.AirBlast(pos, 34f);
				Effects.AirBlast(pos, 18f);
				Object.Destroy(base.gameObject);
			}
		}
	}
}
