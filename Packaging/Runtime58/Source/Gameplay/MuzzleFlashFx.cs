using UnityEngine;

public class MuzzleFlashFx : MonoBehaviour
{
	private float life;

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		base.transform.localScale = Vector3.one * Mathf.Lerp(0.28f, 0f, life / 0.06f);
		if (life >= 0.06f)
		{
			Object.Destroy(base.gameObject);
		}
	}
}
