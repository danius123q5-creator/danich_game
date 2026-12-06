using UnityEngine;

public class SmokeFx : MonoBehaviour
{
	public Vector3 vel;

	private float life;

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		base.transform.position += vel * Time.deltaTime;
		vel *= 1f - 0.6f * Time.deltaTime;
		base.transform.localScale += Vector3.one * (0.9f * Time.deltaTime);
		if (life >= 1.7f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
