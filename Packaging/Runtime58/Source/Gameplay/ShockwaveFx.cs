using System;
using UnityEngine;

public class ShockwaveFx : MonoBehaviour
{
	public LineRenderer lr;

	public Vector3 center;

	public int seg;

	public float maxR;

	private float life;

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		float t = life / 0.45f;
		float num = Mathf.Lerp(0.5f, maxR, t);
		for (int i = 0; i < seg; i++)
		{
			float f = (float)i * (MathF.PI * 2f / (float)seg);
			lr.SetPosition(i, center + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num));
		}
		LineRenderer lineRenderer = lr;
		float startWidth = (lr.endWidth = Mathf.Lerp(0.35f, 0f, t));
		lineRenderer.startWidth = startWidth;
		if (life >= 0.45f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
