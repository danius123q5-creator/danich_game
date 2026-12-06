using UnityEngine;

public static class UI
{
	public const float RefHeight = 1080f;

	private static Font _font;

	private static bool _fontTried;

	public static float Scale { get; private set; } = 1f;

	public static float W { get; private set; } = 1920f;

	public static float H { get; private set; } = 1080f;

	public static void Begin()
	{
		UISettings.EnsureLoaded();
		EngineerUI.Apply();
		if (!_fontTried)
		{
			_fontTried = true;
			_font = Resources.Load<Font>("gamefont");
		}
		if (_font != null)
		{
			GUI.skin.font = _font;
		}
		float a = Mathf.Clamp(UISettings.Scale, 0.6f, 1.6f);
		float b = (GameRoot.IsPlaying ? 1.6f : 1.15f);
		float num = (float)Screen.height / 1080f * Mathf.Min(a, b);
		if (num <= 0f)
		{
			num = 1f;
		}
		Scale = num;
		W = (float)Screen.width / num;
		H = (float)Screen.height / num;
		GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(num, num, 1f));
	}
}
