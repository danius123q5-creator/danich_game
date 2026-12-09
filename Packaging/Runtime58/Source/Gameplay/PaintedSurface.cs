using UnityEngine;

internal static class PaintedSurface
{
    static Material coating;

    // Set the base before SetColor so the normal material cache shares every painted finish.
    internal static void Apply(GameObject part)
    {
        var renderer = part.GetComponent<Renderer>();
        var original = renderer.sharedMaterial;
        if (!original || original.mainTexture || !original.HasProperty("_MainTex")) return;
        if (!coating) {
            const int size = 128;
            var pixels = new Color32[size * size];
            var random = new System.Random(481);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(246,246,246,255);
            for (int mark = 0; mark < 1800; mark++) {
                int x = random.Next(size), y = random.Next(size);
                int length = random.Next(3,14), width = random.Next(1,4);
                byte value = (byte)random.Next(215,256);
                var tint = new Color32(value,value,value,255);
                for (int step = 0; step < length; step++)
                    for (int across = 0; across < width; across++)
                        pixels[((y + step / 3 + across) % size) * size + (x + step) % size] = tint;
            }
            var grain = new Texture2D(size,size,TextureFormat.RGB24,true) {
                name="Dry-brush surface", filterMode=FilterMode.Trilinear, anisoLevel=2
            };
            grain.SetPixels32(pixels);
            grain.Apply(true,true);
            coating = new Material(original) { name="Painted equipment", mainTexture=grain };
            if (coating.HasProperty("_Glossiness")) coating.SetFloat("_Glossiness",.27f);
        }
        renderer.sharedMaterial = coating;
    }
}
