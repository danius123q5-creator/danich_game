using System;
using System.Collections;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed class EngineerTitle : MonoBehaviour
{
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool SetWindowText(IntPtr window, string title);

	private IEnumerator Start()
	{
		yield return new WaitForSecondsRealtime(1f);
		using Process process = Process.GetCurrentProcess();
		IntPtr mainWindowHandle = process.MainWindowHandle;
		if (mainWindowHandle != IntPtr.Zero)
		{
			SetWindowText(mainWindowHandle, (OnlineProtocol.Argument("-ui-live") != null) ? "Engineer Defense — локальная проверка" : "Engineer Defense");
		}
	}
}
