using UnityEngine;

public class PowerGridTicker : MonoBehaviour
{
	private float next;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Spawn()
	{
		GameObject obj = new GameObject("PowerGridTicker");
		obj.AddComponent<PowerGridTicker>();
		Object.DontDestroyOnLoad(obj);
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.5f;
		try
		{
			PowerGrid.AttachNew();
		}
		catch
		{
		}
	}
}
