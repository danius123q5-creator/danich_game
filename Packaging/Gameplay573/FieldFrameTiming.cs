using System;
using System.IO;
using UnityEngine;

public static class FieldFrameTiming
{
    static Transform world;
    static Light sun;
    static Camera[] current=new Camera[8], previous=new Camera[8];
    static int previousCount=-1;
    static float nextLog;

    public static bool IsIsolatedCheck()
    {
        var args=Environment.GetCommandLineArgs();
        return (Array.IndexOf(args,"-field572-check")>=0 || Array.IndexOf(args,"-idle-save-check")>=0)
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
