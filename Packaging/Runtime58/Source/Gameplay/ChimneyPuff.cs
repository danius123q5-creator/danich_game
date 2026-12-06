using UnityEngine;

public class ChimneyPuff : MonoBehaviour
{
	public Vector3 vel;

	public float start = 0.2f;

	private const float Life = 2.6f;

	private float t;

	public static int Alive;

	private void OnEnable()
	{
		Alive++;
	}

	private void OnDisable()
	{
		Alive--;
	}

	private void Update()
	{
		t += Time.deltaTime;
		base.transform.position += vel * Time.deltaTime;
		vel.y *= 1f - 0.35f * Time.deltaTime;
		float num = t / 2.6f;
		float num2 = ((num < 0.7f) ? Mathf.Lerp(start, start * 3.5f, num / 0.7f) : Mathf.Lerp(start * 3.5f, 0f, (num - 0.7f) / 0.3f));
		base.transform.localScale = Vector3.one * num2;
		if (t >= 2.6f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
