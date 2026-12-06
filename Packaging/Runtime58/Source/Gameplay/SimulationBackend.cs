using UnityEngine;

public static class SimulationBackend
{
	public enum Mode
	{
		Auto,
		GPU,
		CPU
	}

	private const string Pref = "simulation_backend";

	private static GpuSimulationManager manager;

	private static int available = -1;

	public static Mode Selected => (Mode)Mathf.Clamp(PlayerPrefs.GetInt("simulation_backend"), 0, 2);

	public static bool GpuAvailable
	{
		get
		{
			if (available < 0)
			{
				available = ((SystemInfo.supportsComputeShaders && SystemInfo.graphicsShaderLevel >= 50 && Resources.Load<ComputeShader>("GpuSimulation") != null) ? 1 : 0);
			}
			return available == 1;
		}
	}

	public static bool UsingGpu
	{
		get
		{
			if (Selected != Mode.CPU)
			{
				return GpuAvailable;
			}
			return false;
		}
	}

	public static string Name
	{
		get
		{
			if (Selected != Mode.Auto)
			{
				return Selected.ToString();
			}
			if (!UsingGpu)
			{
				return "AUTO → CPU";
			}
			return "AUTO → GPU";
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Boot()
	{
		Ensure();
	}

	public static void Cycle()
	{
		Set((Mode)((int)(Selected + 1) % 3));
	}

	public static void Set(Mode mode)
	{
		PlayerPrefs.SetInt("simulation_backend", (int)mode);
		PlayerPrefs.Save();
		Ensure();
		if (manager != null)
		{
			manager.enabled = UsingGpu;
		}
		GpuDestructionWorld.SetEnabled(UsingGpu);
	}

	private static void Ensure()
	{
		if (!(manager != null))
		{
			GameObject gameObject = new GameObject("GPU Simulation Backend");
			Object.DontDestroyOnLoad(gameObject);
			manager = gameObject.AddComponent<GpuSimulationManager>();
			manager.enabled = UsingGpu;
		}
	}

	public static Vector3 Steer(Zombie zombie, Vector3 target, float speed)
	{
		Ensure();
		if (!UsingGpu || manager == null || !SystemInfo.supportsAsyncGPUReadback)
		{
			return CpuSteer(zombie.transform.position, target, speed);
		}
		return manager.Enqueue(zombie, target, speed);
	}

	public static Vector3 CpuSteer(Vector3 position, Vector3 target, float speed)
	{
		Vector3 vector = target - position;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (!(magnitude > 0.01f))
		{
			return Vector3.zero;
		}
		return vector / magnitude * speed;
	}

	public static void Forget(Zombie zombie)
	{
		if (manager != null)
		{
			manager.Forget(zombie.GetInstanceID());
		}
	}
}
