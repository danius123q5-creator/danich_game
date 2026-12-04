using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public static class FieldFrameTiming
{
    static Transform world;
    static Light sun;
    static Camera[] current=new Camera[8], previous=new Camera[8];
    static int previousCount=-1;
    static float nextLog;
    static bool nativeOutput;

    // Re-evaluate on settings changes, including first load, without polling preferences per camera per frame.
    public static void ReadCameraSettings()
    {
        nativeOutput=!Krasota.Vklyuchena && !Krasota.Ultra && Mathf.Approximately(EngineerGraphics.RenderScale,1f);
    }

    public static bool UseNativeOutput() { return nativeOutput; }

    public static IEnumerator ReadReflection(RenderTexture source,Texture2D pixels)
    {
        if(SystemInfo.supportsAsyncGPUReadback) {
            var request=AsyncGPUReadback.Request(source,0,TextureFormat.RGBA32);
            while(!request.done) yield return null;
            if(!request.hasError) {
                pixels.LoadRawTextureData(request.GetData<byte>());
                yield break;
            }
        }
        var previous=RenderTexture.active;
        try {
            RenderTexture.active=source;
            pixels.ReadPixels(new Rect(0,0,source.width,source.height),0,0,false);
        } finally {RenderTexture.active=previous;}
    }

    public static float CopyReflectionFace(Texture2D pixels,Cubemap cube,int face)
    {
        var colors=pixels.GetPixelData<Color32>(0);
        cube.SetPixelData(colors,0,(CubemapFace)face);
        float sum=0;
        int samples=0;
        for(int i=0;i<colors.Length;i+=127){sum+=((Color)colors[i]).grayscale;samples++;}
        return sum/samples;
    }

    public static byte[] CaptureThumbnail()
    {
        var screen=RenderTexture.GetTemporary(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);
        var previous=RenderTexture.active;
        RenderTexture small=null;
        Texture2D pixels=null;
        try {
            ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
            small=RenderTexture.GetTemporary(320,180,0,RenderTextureFormat.ARGB32);
            Graphics.Blit(screen,small);
            RenderTexture.active=small;
            pixels=new Texture2D(320,180,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,320,180),0,0,false);
            return pixels.EncodeToPNG();
        } finally {
            RenderTexture.active=previous;
            if(pixels) UnityEngine.Object.Destroy(pixels);
            if(small) RenderTexture.ReleaseTemporary(small);
            RenderTexture.ReleaseTemporary(screen);
        }
    }

    public static bool IsIsolatedCheck()
    {
        var args=Environment.GetCommandLineArgs();
        return (Array.IndexOf(args,"-field572-check")>=0 || Array.IndexOf(args,"-printer-check")>=0 || Array.IndexOf(args,"-idle-save-check")>=0)
            && PlayerPrefs.IsolatedDirectory()!=null;
    }

    public static void RequestDepth(Camera camera)
    {
        // Only Ultra's ambient occlusion uses scene depth. Leave any other camera consumer's flags intact.
        if(Krasota.Ultra && (camera.depthTextureMode & DepthTextureMode.Depth)==0)
            camera.depthTextureMode |= DepthTextureMode.Depth;
    }

    // Explicit preset/slider changes still call EngineerGraphics.Apply immediately.
    public static void RefreshCameras()
    {
        int count=Camera.allCamerasCount;
        if(current.Length<count) Array.Resize(ref current,count);
        count=Camera.GetAllCameras(current);
        bool changed=count!=previousCount || world!=GameBootstrap.World || sun!=GameBootstrap.SunLight;
        for(int i=0;!changed && i<count;i++) changed=current[i]!=previous[i];
        if(!changed) return;
        var buffer=previous; previous=current; current=buffer;
        previousCount=count; world=GameBootstrap.World; sun=GameBootstrap.SunLight;
        EngineerGraphics.Apply();
    }

    public static string LogPath(string normalPath)
    {
        var profile=PlayerPrefs.IsolatedDirectory();
        string path=profile==null?normalPath:Path.Combine(profile,"hitch_log.txt");
        try {
            var file=new FileInfo(path);
            if(file.Exists && file.Length>=2000000)
                file.MoveTo(Path.Combine(file.DirectoryName,"hitch-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".txt"));
        } catch(IOException) { } catch(UnauthorizedAccessException) { }
        return path;
    }

    public static bool RecordFrame()
    {
        float now=Time.realtimeSinceStartup;
        if(now<nextLog) return false;
        nextLog=now+0.5f;
        return true;
    }
}
