using UnityEngine;

public class NukeFx : MonoBehaviour
{
	private float t;

	private void Update()
	{
		t += Time.deltaTime;
		base.transform.localScale += Vector3.one * 26f * Time.deltaTime;
		if (t > 1.4f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
