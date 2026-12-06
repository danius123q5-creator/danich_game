using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.LowLevel;

public static class FieldPlayerLoopCheck
{
	private sealed class Stage
	{
		public string name;

		public long start;

		public long ticks;

		public void Begin()
		{
			start = Stopwatch.GetTimestamp();
		}

		public void End()
		{
			ticks += Stopwatch.GetTimestamp() - start;
		}
	}

	private static readonly List<Stage> stages = new List<Stage>();

	public static void Start()
	{
		PlayerLoopSystem currentPlayerLoop = PlayerLoop.GetCurrentPlayerLoop();
		for (int i = 0; i < currentPlayerLoop.subSystemList.Length; i++)
		{
			PlayerLoopSystem playerLoopSystem = currentPlayerLoop.subSystemList[i];
			PlayerLoopSystem[] subSystemList = playerLoopSystem.subSystemList;
			if (subSystemList != null)
			{
				PlayerLoopSystem[] array = new PlayerLoopSystem[3 * subSystemList.Length];
				for (int j = 0; j < subSystemList.Length; j++)
				{
					Stage stage = new Stage
					{
						name = (subSystemList[j].type?.Name ?? playerLoopSystem.type.Name)
					};
					stages.Add(stage);
					array[3 * j] = new PlayerLoopSystem
					{
						type = typeof(Stage),
						updateDelegate = stage.Begin
					};
					array[3 * j + 1] = subSystemList[j];
					array[3 * j + 2] = new PlayerLoopSystem
					{
						type = typeof(Stage),
						updateDelegate = stage.End
					};
				}
				playerLoopSystem.subSystemList = array;
				currentPlayerLoop.subSystemList[i] = playerLoopSystem;
			}
		}
		PlayerLoop.SetPlayerLoop(currentPlayerLoop);
	}

	public static void Sample(bool slow)
	{
		Stage stage = null;
		Stage stage2 = null;
		foreach (Stage stage3 in stages)
		{
			if (stage == null || stage3.ticks > stage.ticks)
			{
				stage2 = stage;
				stage = stage3;
			}
			else if (stage2 == null || stage3.ticks > stage2.ticks)
			{
				stage2 = stage3;
			}
		}
		if (slow && stage2 != null)
		{
			UnityEngine.Debug.Log("FRAME stages " + stage.name + "=" + stage.ticks * 1000 / Stopwatch.Frequency + " " + stage2.name + "=" + stage2.ticks * 1000 / Stopwatch.Frequency);
		}
		foreach (Stage stage4 in stages)
		{
			stage4.ticks = 0L;
		}
	}
}
