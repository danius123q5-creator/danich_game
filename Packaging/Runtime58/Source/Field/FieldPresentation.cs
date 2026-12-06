using UnityEngine;

public static class FieldPresentation
{
	public static Texture2D Surface(int width, int height, int state, bool panel)
	{
		Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false);
		Color32[] array = new Color32[width * height];
		Color color = (panel ? new Color(0.105f, 0.14f, 0.17f) : (state switch
		{
			2 => new Color(0.085f, 0.19f, 0.21f), 
			1 => new Color(0.19f, 0.35f, 0.38f), 
			_ => new Color(0.15f, 0.2f, 0.24f), 
		}));
		Color a = color * 0.74f;
		a.a = 1f;
		for (int i = 0; i < height; i++)
		{
			Color color2 = Color.Lerp(a, color, (float)i / (float)Mathf.Max(1, height - 1));
			for (int j = 0; j < width; j++)
			{
				Color color3 = color2;
				if (j == 0 || j == width - 1 || i == 0 || i == height - 1)
				{
					color3 = Color.Lerp(color2, Color.white, (state == 1) ? 0.28f : 0.12f);
				}
				if (!panel && state != 0 && j < 3)
				{
					color3 = new Color(0.37f, 0.83f, 0.7f);
				}
				array[i * width + j] = color3;
			}
		}
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}
}
