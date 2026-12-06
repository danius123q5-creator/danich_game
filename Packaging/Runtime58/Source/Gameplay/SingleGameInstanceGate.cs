using System;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

public static class SingleGameInstanceGate
{
	private static Mutex gate;

	private static bool checkedOnce;

	public static bool Duplicate { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	public static void Check()
	{
		if (FieldFrameTiming.IsIsolatedCheck() || checkedOnce)
		{
			return;
		}
		checkedOnce = true;
		using (Process process = Process.GetCurrentProcess())
		{
			string[] array = new string[3] { "Zombie Engineer", "ZombieEngineer", "ZombieShooter" };
			for (int i = 0; i < array.Length; i++)
			{
				Process[] processesByName = Process.GetProcessesByName(array[i]);
				foreach (Process process2 in processesByName)
				{
					try
					{
						if (process2.Id != process.Id && process2.StartTime <= process.StartTime)
						{
							Duplicate = true;
						}
					}
					catch
					{
						if (process2.Id != process.Id)
						{
							Duplicate = true;
						}
					}
					finally
					{
						process2.Dispose();
					}
				}
			}
		}
		if (!Duplicate)
		{
			try
			{
				gate = new Mutex(initiallyOwned: true, "Local\\ZombieEngineer.SingleInstance", out var createdNew);
				Duplicate = !createdNew;
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogWarning("Single-instance mutex: " + ex.GetType().Name);
			}
		}
		if (Duplicate)
		{
			UnityEngine.Debug.Log("Zombie Engineer is already open; duplicate startup stopped without closing the existing game.");
			Application.Quit();
		}
	}
}
