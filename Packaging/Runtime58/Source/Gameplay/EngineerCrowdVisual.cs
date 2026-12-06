using UnityEngine;

public static class EngineerCrowdVisual
{
	private static EngineerCrowdRenderer instance;

	public static void Register(Zombie zombie)
	{
		if (instance == null)
		{
			GameObject gameObject = new GameObject("Engineer instanced crowd renderer");
			Object.DontDestroyOnLoad(gameObject);
			instance = gameObject.AddComponent<EngineerCrowdRenderer>();
		}
		instance.Register(zombie);
	}
}
