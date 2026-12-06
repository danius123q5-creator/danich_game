using UnityEngine;

public class TracerFx : MonoBehaviour
{
	private float life;

	public void Restart()
	{
		life = 0f;
	}

	private void Update()
	{
		life += Time.unscaledDeltaTime;
		if (life >= 0.05f)
		{
			Effects.ReturnTracer(base.gameObject);
		}
	}
}
