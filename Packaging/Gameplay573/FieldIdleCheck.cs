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
    static string Ms(double ms) { return ms.ToString("F2",CultureInfo.InvariantCulture); }
    IEnumerator Start()
    {
        if(PlayerPrefs.IsolatedDirectory()==null) {Debug.LogError("IDLE needs -ze-profile");Application.Quit(2);yield break;}
        yield return null;
        UnityEngine.Random.InitState(5731);
        Application.runInBackground=true;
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
        var anchor=player.transform.position;
        var view=new GameObject("ArtCapture idle benchmark").AddComponent<Camera>();
        view.CopyFrom(cam); view.enabled=false; view.aspect=16f/9;
        view.transform.SetPositionAndRotation(cam.transform.position,cam.transform.rotation);
        bool extended=Array.IndexOf(Environment.GetCommandLineArgs(),"-idle-long")>=0;
        var target=RenderTexture.GetTemporary(extended?1920:1280,extended?1080:720,24);
        view.targetTexture=target;
        var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);
        var frames=new List<double>(3000);
        var last=typeof(HitchProbe).GetField("last",BindingFlags.Static|BindingFlags.NonPublic);
        var peaks=new Dictionary<string,double>();
        Application.runInBackground=true;
        Application.targetFrameRate=-1; QualitySettings.vSyncCount=0;
        Debug.Log("IDLE start buildings="+Buildable.All.Count+" gpu="+SystemInfo.graphicsDeviceType+" scale="+Time.timeScale);
        double start=Time.realtimeSinceStartupAsDouble, previous=start;
        int presented=0;
        double warmupMax=0;
        bool quick=Array.IndexOf(Environment.GetCommandLineArgs(),"-load-quick")>=0;
        while(previous-start<(quick?14:(extended?115:32))) {
            var presenter=cam.GetComponent<BuiltinUltraCamera>();
            if(extended && presenter) {
                cam.Render();
                if(presenter.IsRendering){presenter.Present(cam.targetTexture,target);presented++;}
                else view.Render();
            } else view.Render();
            var old=RenderTexture.active;RenderTexture.active=target;
            pixel.ReadPixels(new Rect(600,320,1,1),0,0,false);RenderTexture.active=old;
            double gpuDone=Time.realtimeSinceStartupAsDouble;
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;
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
        var order=new List<KeyValuePair<string,double>>(peaks);order.Sort((a,b)=>b.Value.CompareTo(a.Value));
        for(int i=0;i<Math.Min(10,order.Count);i++) Debug.Log("IDLE peak "+order[i].Key+" "+Ms(order[i].Value));
        Debug.Log("IDLE PASS presented="+presented+" frames="+frames.Count+" warmupMax="+Ms(warmupMax)+" median="+Ms(frames[frames.Count/2])+" p95="+Ms(frames[(frames.Count-1)*95/100])+
            " p99="+Ms(frames[(frames.Count-1)*99/100])+" max="+Ms(frames[frames.Count-1])+" over45="+frames.FindAll(f=>f>45).Count+" moved="+Ms((player.transform.position-anchor).magnitude));
        view.targetTexture=null;if(RenderTexture.active==target)RenderTexture.active=null;
        RenderTexture.ReleaseTemporary(target);Destroy(pixel);Destroy(view.gameObject);
        Application.Quit(0);
    }
}
