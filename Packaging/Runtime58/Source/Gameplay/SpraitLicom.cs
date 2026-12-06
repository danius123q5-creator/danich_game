using UnityEngine;

public class SpraitLicom : MonoBehaviour
{
	private static Transform _glaz;

	private static int _kadr = -1;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Sbros()
	{
		_glaz = null;
		_kadr = -1;
	}

	private void LateUpdate()
	{
		if (_kadr != Time.frameCount)
		{
			_kadr = Time.frameCount;
			Camera main = Camera.main;
			_glaz = ((main != null) ? main.transform : null);
		}
		if (!(_glaz == null))
		{
			base.transform.rotation = _glaz.rotation;
		}
	}
}
