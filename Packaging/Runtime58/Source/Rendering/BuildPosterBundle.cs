using System;
using System.IO;
using UnityEditor;

public static class BuildPosterBundle
{
    public static void Build()
    {
        string output = Path.GetFullPath("Build");
        Directory.CreateDirectory(output);
        var bundle = new AssetBundleBuild {
            assetBundleName = "postergrade",
            assetNames = new[] { "Assets/PosterGrade.shader" }
        };
        if (BuildPipeline.BuildAssetBundles(output, new[] { bundle },
            BuildAssetBundleOptions.UncompressedAssetBundle, BuildTarget.StandaloneWindows64) == null)
            throw new InvalidOperationException("Poster shader bundle failed to build");
        // ContentLoadInterface consumes the serialized file from the uncompressed UnityFS archive.
        // A shader-only build contains a single serialized entry and no streamed texture data.
        string archive=Path.Combine(output,"postergrade");
        byte[] bytes=File.ReadAllBytes(archive);
        for (int i=0;i+64<bytes.Length;i++) {
            if (bytes[i+8]!=0 || bytes[i+9]!=0 || bytes[i+10]!=0 || bytes[i+11]!=22) continue;
            if (bytes[i+48]!='6' || bytes[i+49]!='0' || bytes[i+50]!='0' || bytes[i+51]!='0') continue;
            long size=0;
            for(int j=24;j<32;j++) size=(size<<8)|bytes[i+j];
            if(size<=64 || size>bytes.Length-i) continue;
            using(var file=File.Create(archive+".assets")) file.Write(bytes,i,(int)size);
            return;
        }
        throw new InvalidDataException("UnityFS has no Unity 6 serialized shader file");
    }
}
