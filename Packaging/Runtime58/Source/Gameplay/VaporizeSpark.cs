using UnityEngine;

public class VaporizeSpark : MonoBehaviour
{
	public Vector3 vel;

	private float life;

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		vel *= 1f - 1.6f * Time.deltaTime;
		base.transform.position += vel * Time.deltaTime;
		base.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0f, life / 0.5f);
		if (life >= 0.5f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
