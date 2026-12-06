using System;
using UnityEngine;

public partial class FallingBomb : MonoBehaviour
{
	private Vector3 from;

	private Vector3 to;

	private float radius;

	private float t;

	private float dur;

	private Action<Vector3> onImpact;

	public void Init(Vector3 f, Vector3 target, float r, Action<Vector3> cb)
	{
		from = f;
		to = target + Vector3.up * 0.4f;
		radius = r;
		onImpact = cb;
		dur = Mathf.Max(0.35f, (from.y - to.y) / 60f);
		GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
		FieldScene.Changed(obj);
		UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
		obj.transform.SetParent(base.transform, worldPositionStays: false);
		obj.transform.localScale = new Vector3(0.3f, 0.55f, 0.3f);
		GameBootstrap.SetColor(obj, new Color(0.14f, 0.14f, 0.16f));
		base.transform.position = from;
		base.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
	}

	private void Update()
	{
		t += Time.deltaTime;
		float num = Mathf.Clamp01(t / dur);
		base.transform.position = Vector3.Lerp(from, to, num * num);
		if (num >= 1f)
		{
			Effects.AirBlast(to, radius);
			onImpact?.Invoke(to);
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
