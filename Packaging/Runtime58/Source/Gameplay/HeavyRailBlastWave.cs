using System;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class HeavyRailBlastWave : MonoBehaviour
{
	private LineRenderer ring;

	private Material material;

	private float age;

	private const int Points = 40;

	private void Awake()
	{
		ring = base.gameObject.AddComponent<LineRenderer>();
		material = new Material(GameBootstrap.LineShader());
		ring.sharedMaterial = material;
		ring.useWorldSpace = false;
		ring.loop = true;
		ring.positionCount = 40;
		ring.shadowCastingMode = ShadowCastingMode.Off;
	}

	private void Update()
	{
		age += Time.deltaTime;
		float num = Mathf.Clamp01(age / 0.85f);
		if (num >= 1f)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		float num2 = Mathf.Lerp(0.4f, 12f, Mathf.Sqrt(num));
		LineRenderer lineRenderer = ring;
		float startWidth = (ring.endWidth = Mathf.Lerp(0.55f, 0.08f, num));
		lineRenderer.startWidth = startWidth;
		LineRenderer lineRenderer2 = ring;
		Color startColor = (ring.endColor = new Color(1f, 0.56f, 0.19f, (1f - num) * 0.8f));
		lineRenderer2.startColor = startColor;
		for (int i = 0; i < 40; i++)
		{
			float f = (float)i * MathF.PI * 2f / 40f;
			ring.SetPosition(i, new Vector3(Mathf.Cos(f) * num2, 0f, Mathf.Sin(f) * num2));
		}
	}

	private void OnDestroy()
	{
		if (material != null)
		{
			UnityEngine.Object.Destroy(material);
		}
	}
}
