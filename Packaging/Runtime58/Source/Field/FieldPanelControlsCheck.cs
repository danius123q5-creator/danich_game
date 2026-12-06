using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

public static class FieldPanelControlsCheck
{
	private static void Check(bool ok, string msg)
	{
		if (!ok)
		{
			throw new InvalidOperationException(msg);
		}
		Debug.Log("PANEL QA " + msg);
	}

	public static IEnumerator Run(GameRoot root)
	{
		Check(FieldGridPowerAlert.Severity(45, 255, 120, over: false) == 1, "forecast shortage 45/27/255/120: yellow");
		Check(FieldGridPowerAlert.Severity(121, 255, 120, over: false) == 2, "actual shortage: red");
		Check(FieldGridPowerAlert.Severity(45, 100, 120, over: true) == 2, "existing segment overload: red");
		Check(FieldGridPowerAlert.Severity(45, 100, 120, over: false) == 0, "sufficient generation: original status");
		GameBootstrap.MapVariant = 0;
		GameRoot.Sandbox = true;
		typeof(GameRoot).GetMethod("StartGame", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(root, new object[1] { false });
		float until = Time.realtimeSinceStartup + 25f;
		while ((!GameBootstrap.World || !Camera.main || PlayerController.All.Count == 0 || root.LoadingWorld) && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check((bool)GameBootstrap.World && GameRoot.IsPlaying && !root.LoadingWorld, "world fully loaded");
		PlayerController player = (PlayerController.Me ? PlayerController.Me : PlayerController.All[0]);
		Check(player.gameObject.activeInHierarchy, "local player object active");
		player.enabled = true;
		CharacterController component = player.GetComponent<CharacterController>();
		if ((bool)component)
		{
			component.enabled = true;
		}
		Check(Buildable.Create(47, player.transform.position + Vector3.right * 8f, Quaternion.identity, player), "civil generator fixture");
		until = Time.realtimeSinceStartup + 20f;
		while (!GridHud.Visible && Time.realtimeSinceStartup < until)
		{
			yield return null;
		}
		Check(GridHud.Visible, "visible panel");
		player.enabled = true;
		yield return new WaitForSecondsRealtime(1.5f);
		Vector2[] array = new Vector2[3]
		{
			new Vector2(1920f, 1080f),
			new Vector2(1440f, 1080f),
			new Vector2(1200f, 675f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector2 vector = array[i];
			for (int j = 0; j < 4; j++)
			{
				Rect rect = FieldPanelControls.Footer(vector.x, vector.y, j);
				Check(rect.width > 0f && rect.height > 0f && rect.xMin >= 0f && rect.xMax <= vector.x && rect.yMax <= vector.y, "pure layout " + vector.ToString() + " corner " + j);
			}
		}
		PropertyInfo corner = typeof(GridHud).GetProperty("Corner", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		Vector2Int[] array2 = new Vector2Int[3]
		{
			new Vector2Int(1600, 900),
			new Vector2Int(1280, 720),
			new Vector2Int(1024, 768)
		};
		for (int k = 0; k < array2.Length; k++)
		{
			Vector2Int vector2Int = array2[k];
			Screen.SetResolution(vector2Int.x, vector2Int.y, fullscreen: false);
			yield return new WaitForSecondsRealtime(0.6f);
			for (int c = 0; c < 4; c++)
			{
				player.enabled = true;
				corner.SetValue(null, c, null);
				int before = FieldPanelControls.DrawCount;
				yield return new WaitForSecondsRealtime(0.5f);
				Rect lastFooter = FieldPanelControls.LastFooter;
				Check(FieldPanelControls.DrawCount > before && FieldPanelControls.LastFits && lastFooter.xMin >= 0f && lastFooter.yMin >= 0f && lastFooter.xMax <= UI.W + 0.1f && lastFooter.yMax <= UI.H + 0.1f, "player events=" + FieldPanelControls.PlayerEvents + " panel events=" + FieldPanelControls.PanelEvents + " active=" + player.isActiveAndEnabled + " loading=" + root.LoadingWorld + " calls=" + FieldPanelControls.Invoked + " event=" + FieldPanelControls.LastEvent.ToString() + " footer " + Screen.width + "x" + Screen.height + " corner " + c + " bounds " + lastFooter);
			}
		}
		ScreenCapture.CaptureScreenshot(Path.Combine(PlayerPrefs.IsolatedDirectory(), "panel-footer.png"));
		yield return new WaitForSecondsRealtime(0.8f);
		Screen.SetResolution(1600, 900, fullscreen: false);
		corner.SetValue(null, 0, null);
		yield return new WaitForSecondsRealtime(0.6f);
		GridHud grid = UnityEngine.Object.FindFirstObjectByType<GridHud>();
		BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		Check(grid, "grid HUD component available for readout fixture");
		typeof(GridHud).GetField("next", flags).SetValue(grid, Time.time + 20f);
		typeof(GridHud).GetField("combat", flags).SetValue(grid, 255);
		typeof(GridHud).GetField("max", flags).SetValue(grid, 120);
		typeof(GridHud).GetField("over", flags).SetValue(grid, false);
		int[] array3 = new int[2] { 45, 145 };
		for (int k = 0; k < array3.Length; k++)
		{
			int c = array3[k];
			typeof(GridHud).GetField("now", flags).SetValue(grid, c);
			yield return new WaitForSecondsRealtime(0.25f);
			int num = ((c <= 120) ? 1 : 2);
			Check(FieldGridPowerAlert.LastSeverity == num, "actual alert label drawn severity " + num + " draw=" + c);
			ScreenCapture.CaptureScreenshot(Path.Combine(PlayerPrefs.IsolatedDirectory(), (num == 1) ? "power-warning-forecast.png" : "power-warning-actual.png"));
			yield return new WaitForSecondsRealtime(0.4f);
		}
	}
}
