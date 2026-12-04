using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Run on a private copy of slot 0. Keep the real clock, waves, electrical grid and AI running.
public sealed class FieldIdleCheck : MonoBehaviour
{
    Camera panCamera;
    Quaternion heading;
    float panStart;
    int cameraFrames,guiFrames;
    void CountCamera(Camera camera){if(camera==panCamera)cameraFrames++;}
    void OnGUI(){if(Event.current.type==EventType.Repaint)guiFrames++;}
    void LateUpdate()
    {
        if(panCamera) panCamera.transform.rotation=heading * Quaternion.Euler(0,45*Mathf.Sin((Time.unscaledTime-panStart)*.7f),0);
    }
    void AimAtBase(Camera cam)
    {
        int best=-1;
        for(int yaw=0;yaw<360;yaw+=10) {
            var rotation=Quaternion.Euler(0,yaw,0);
            int count=0;
            foreach(var b in Buildable.All) {
                var offset=b.transform.position-cam.transform.position;
                if(offset.sqrMagnitude<65*65 && Vector3.Dot(rotation*Vector3.forward,offset.normalized)>.82f) count++;
            }
            if(count>best){best=count;heading=rotation;}
        }
        panCamera=cam;panStart=Time.unscaledTime;LateUpdate();
        Debug.Log("IDLE sweep nearby buildings in center sector="+best+" eye="+cam.transform.position);
    }
    static string Ms(double ms) { return ms.ToString("F2",CultureInfo.InvariantCulture); }
    IEnumerator Start()
    {
        if(PlayerPrefs.IsolatedDirectory()==null) {Debug.LogError("IDLE needs -ze-profile");Application.Quit(2);yield break;}
        yield return null;
        UnityEngine.Random.InitState(5731);
        Application.runInBackground=true;
        var args=Environment.GetCommandLineArgs();
        bool trace=Array.IndexOf(args,"-trace-frames")>=0;
        if(trace)FieldPlayerLoopCheck.Start();
        if(Array.IndexOf(args,"-qa-standard")>=0) EngineerGraphics.Preset(false);
        if(Array.IndexOf(args,"-qa-ultra")>=0) EngineerGraphics.Preset(true);
        if(Array.IndexOf(args,"-qa-reflections")>=0) {EngineerGraphics.Reflections=true;EngineerGraphics.Apply();}
        double loadingStart=Time.realtimeSinceStartupAsDouble,lastLoad=loadingStart,maxLoadFrame=0;
        int loadingFrames=0;
        GetComponent<GameRoot>().LoadSlot(0);
        double selectMs=(Time.realtimeSinceStartupAsDouble-loadingStart)*1000;
        double deadline=Time.realtimeSinceStartupAsDouble+60;
        while((!GameRoot.IsPlaying || GameRoot.Instance.LoadingWorld || !Camera.main || Buildable.All.Count==0) && Time.realtimeSinceStartupAsDouble<deadline) {
            yield return null;
            double sample=Time.realtimeSinceStartupAsDouble;
            double ms=(sample-lastLoad)*1000;
            if(ms>45) Debug.Log("LOAD slow frameMs="+Ms(ms)+" progress="+GameRoot.Instance.loadProgress+" stage="+GameRoot.Instance.loadStage);
            maxLoadFrame=Math.Max(maxLoadFrame,ms);lastLoad=sample;loadingFrames++;
        }
        if(!GameRoot.IsPlaying || Buildable.All.Count==0) {Debug.LogError("IDLE save load failed");Application.Quit(2);yield break;}
        var player=PlayerController.All[0];
        var rows=PlayerPrefs.GetString("save_builds","").Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries);
        if(GameRoot.Instance.LoadingWorld || FieldLoad.Active || Buildable.All.Count!=rows.Length || Buildable.All.Exists(b=>!b || b.visualLevel!=b.Level)) {
            Debug.LogError("IDLE incomplete saved world");Application.Quit(2);yield break;
        }
        int trees=0;
        foreach(Transform child in GameBootstrap.World) if(child.name=="Tree") trees++;
        Debug.Log("LOAD complete selectMs="+Ms(selectMs)+" elapsedMs="+Ms((Time.realtimeSinceStartupAsDouble-loadingStart)*1000)+
            " maxFrameMs="+Ms(maxLoadFrame)+" frames="+loadingFrames+" trees="+trees);
        var cam=Camera.main;
        if(Array.IndexOf(args,"-base-center")>=0) {
            var center=Buildable.All[0].transform.position;
            player.transform.position=center+new Vector3(0,2,-22);
            yield return null;
        }
        if(Array.IndexOf(args,"-base-pan")>=0) AimAtBase(cam);
        var anchor=player.transform.position;
        cam.Render();
        var effects=cam.GetComponent<BuiltinUltraCamera>();
        Debug.Log("IDLE camera effects="+(effects && effects.IsRendering)+" target="+(effects?effects.RenderSize:Vector2Int.zero));
        bool extended=Array.IndexOf(Environment.GetCommandLineArgs(),"-idle-long")>=0;
        bool screenOnly=Array.IndexOf(args,"-screen-frames")>=0;
        var target=RenderTexture.GetTemporary(extended?1920:1280,extended?1080:720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,effects && effects.IsRendering?1:Mathf.Max(1,QualitySettings.antiAliasing));
        var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
        var frames=new List<double>(3000);
        var last=typeof(HitchProbe).GetField("last",BindingFlags.Static|BindingFlags.NonPublic);
        var peaks=new Dictionary<string,double>();
        Application.runInBackground=true;
        if(Array.IndexOf(args,"-keep-pacing")<0){Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;}
        if(Array.IndexOf(args,"-qa-limit60")>=0){Application.targetFrameRate=60;QualitySettings.vSyncCount=0;}
        Debug.Log("IDLE start buildings="+Buildable.All.Count+" gpu="+SystemInfo.graphicsDeviceName+" clock="+Time.timeScale+" screen="+Screen.width+"x"+Screen.height+" renderScale="+EngineerGraphics.RenderScale+" AA="+EngineerGraphics.AA);
        double start=Time.realtimeSinceStartupAsDouble, previous=start;
        int presented=0;
        double warmupMax=0;
        bool quick=Array.IndexOf(Environment.GetCommandLineArgs(),"-load-quick")>=0;
        bool takePhoto=Array.IndexOf(args,"-photos")>=0;
        Camera.onPostRender+=CountCamera;
        guiFrames=0;
        while(previous-start<(quick?14:(extended?115:32))) {
            var presenter=cam.GetComponent<BuiltinUltraCamera>();
            if(takePhoto && previous-start>3) {
                var center=Buildable.All[0].transform.position;
                FieldCameraCheck.Photo("forest-base",center+new Vector3(-17,10,-25),center+new Vector3(4,2,6));
                if(screenOnly)ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(PlayerPrefs.IsolatedDirectory(),"gameplay-full.png"));
                takePhoto=false;
            }
            if(panCamera) LateUpdate();
            if(!screenOnly) {
                if(extended && presenter && presenter.IsRendering) {
                    cam.Render();
                    presenter.Present(cam.targetTexture,target);presented++;
                } else {
                    var previousTarget=cam.targetTexture;
                    try {cam.targetTexture=target;cam.Render();}
                    finally {cam.targetTexture=previousTarget;}
                }
                var old=RenderTexture.active;RenderTexture.active=target;
                pixel.ReadPixels(new Rect(600,320,1,1),0,0,false);RenderTexture.active=old;
            }
            double gpuDone=Time.realtimeSinceStartupAsDouble;
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;
            if(trace)FieldPlayerLoopCheck.Sample(now-previous>.045);
            if(now-previous>.045) Debug.Log("IDLE long frame renderMs="+Ms((gpuDone-previous)*1000)+" nextUpdateMs="+Ms((now-gpuDone)*1000)+" at="+Ms(now-start));
            if(previous-start<7) {
                warmupMax=Math.Max(warmupMax,(now-previous)*1000);
            } else {
                frames.Add((now-previous)*1000);
                if(last!=null && last.GetValue(null) is Dictionary<string,long> timings)
                    foreach(var item in timings) {
                        double ms=item.Value*1000d/Stopwatch.Frequency, peak;
                        if(!peaks.TryGetValue(item.Key,out peak) || ms>peak) peaks[item.Key]=ms;
                    }
            }
            previous=now;
        }
        frames.Sort();
        Camera.onPostRender-=CountCamera;
        if(Time.timeScale<=0 || frames.Count==0){Debug.LogError("IDLE simulation did not advance");Application.Quit(2);yield break;}
        var probe=UnityEngine.Object.FindFirstObjectByType<EngineerReflections>();
        Debug.Log("IDLE screenPass="+screenOnly+" cameraFrames="+cameraFrames+" GUI="+guiFrames+" reflection="+(probe?probe.MeanBrightness:0));
        if((screenOnly && (cameraFrames<2 || guiFrames<2)) || (EngineerGraphics.Reflections && (!probe || probe.MeanBrightness<=0))) {
            Debug.LogError("IDLE render validation failed");Application.Quit(2);yield break;
        }
        var order=new List<KeyValuePair<string,double>>(peaks);order.Sort((a,b)=>b.Value.CompareTo(a.Value));
        for(int i=0;i<Math.Min(10,order.Count);i++) Debug.Log("IDLE peak "+order[i].Key+" "+Ms(order[i].Value));
        Debug.Log("IDLE PASS presented="+presented+" frames="+frames.Count+" warmupMax="+Ms(warmupMax)+" median="+Ms(frames[frames.Count/2])+" p95="+Ms(frames[(frames.Count-1)*95/100])+
            " p99="+Ms(frames[(frames.Count-1)*99/100])+" max="+Ms(frames[frames.Count-1])+" over45="+frames.FindAll(f=>f>45).Count+" moved="+Ms((player.transform.position-anchor).magnitude));
        if(RenderTexture.active==target)RenderTexture.active=null;
        RenderTexture.ReleaseTemporary(target);Destroy(pixel);
        Application.Quit(0);
    }
}
