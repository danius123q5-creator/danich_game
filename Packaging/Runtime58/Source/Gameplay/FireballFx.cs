using UnityEngine;

public class FireballFx : MonoBehaviour
{
	public float maxScale = 6f;

	private float life;

	private float start;

	private void Start()
	{
		start = base.transform.localScale.x;
	}

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		float t = life / 0.5f;
		base.transform.localScale = Vector3.one * Mathf.Lerp(start, maxScale, Mathf.SmoothStep(0f, 1f, t));
		GameBootstrap.SetColor(base.gameObject, Color.Lerp(new Color(1f, 0.7f, 0.22f), new Color(0.25f, 0.1f, 0.05f), t));
		if (life >= 0.5f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
