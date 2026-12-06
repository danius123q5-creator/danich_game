using UnityEngine;

internal sealed class TravelerSettlementSign : MonoBehaviour
{
	internal Renderer Front;

	internal Renderer Back;

	private float refreshAt;

	private void LateUpdate()
	{
		if (!(Time.unscaledTime < refreshAt))
		{
			refreshAt = Time.unscaledTime + 0.16f;
			Camera main = Camera.main;
			if (!(main == null))
			{
				Vector3 position = main.transform.position;
				Vector3 vector = position - (base.transform.position + Vector3.up * 1.76f);
				float num = Vector3.Dot(vector.normalized, base.transform.forward);
				Renderer renderer = ((num < 0f) ? Front : Back);
				bool flag = vector.sqrMagnitude < 6400f && Mathf.Abs(num) > 0.12f && !Physics.Linecast(position, renderer.transform.position, -5, QueryTriggerInteraction.Ignore);
				Front.enabled = flag && renderer == Front;
				Back.enabled = flag && renderer == Back;
			}
		}
	}
}
