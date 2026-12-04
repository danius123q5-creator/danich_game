using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

// The same runner can be compiled against 5.7.2 for a like-for-like comparison.
public sealed class FieldBenchmark : MonoBehaviour
{
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    IEnumerator Start()
    {
        var run=Run();
        while(true) {
            object wait;
            try { if(!run.MoveNext()) break; wait=run.Current; }
            catch(Exception ex) { Debug.LogError("FOREST FAIL "+ex); Application.Quit(3); yield break; }
            yield return wait;
        }
        Debug.Log("FOREST PASS");
        Application.Quit(0);
    }
    static string Ms(double value) {return value.ToString("F2",CultureInfo.InvariantCulture);}
    static void SaveView(RenderTexture target,string path)
    {
        var before=RenderTexture.active;
        RenderTexture.active=target;
        var picture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try {
            picture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            File.WriteAllBytes(path,picture.EncodeToJPG(89));
        } finally {Destroy(picture); RenderTexture.active=before;}
    }
    IEnumerator Run()
    {
        yield return null;
        UnityEngine.Random.InitState(573);
        GameRoot.Sandbox=true;
        GameBootstrap.MapVariant=0;
        typeof(GameRoot).GetMethod("StartGame",Flags).Invoke(GetComponent<GameRoot>(),new object[]{false});
        double limit=Time.realtimeSinceStartupAsDouble+90;
        while((!GameRoot.IsPlaying || PlayerController.All.Count==0 || !Camera.main) && Time.realtimeSinceStartupAsDouble<limit)
            yield return null;
        if(!GameRoot.IsPlaying || !Camera.main || GameBootstrap.Maps[0].trees!=950) throw new Exception("Forest did not load");
        var player=PlayerController.All[0];
        var camera=Camera.main;
        var ground=player.transform.position+player.transform.forward*23;
        ground.y=GameBootstrap.Hill(ground.x,ground.z);
        var tower=Buildable.Create(23,ground,Quaternion.identity,player).GetComponent<Buildable>();
        tower.LoadState(1,600,0);
        var turret=Buildable.Create(57,ground+Vector3.right*8,Quaternion.identity,player).GetComponent<Buildable>();
        turret.LoadState(1,600,0);
        yield return new WaitForSecondsRealtime(4);
        // Keep world, viewpoint and render settings stable across both measurements.
        Time.timeScale=0;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        camera.transform.LookAt(ground+Vector3.up*4);
        var view=new GameObject("Forest benchmark camera").AddComponent<Camera>();
        view.CopyFrom(camera); view.enabled=false; view.aspect=16f/9;
        view.transform.SetPositionAndRotation(camera.transform.position,camera.transform.rotation);
        var target=RenderTexture.GetTemporary(1280,720,24);
        view.targetTexture=target;
        var probe=new Texture2D(1,1,TextureFormat.RGB24,false);
        var frames=new List<double>();
        var scene=GetComponent<FieldScene>();
        var counter=typeof(FieldScene).GetProperty("Inspected");
        int initial=counter==null?0:(int)counter.GetValue(scene,null);
        double previous=Time.realtimeSinceStartupAsDouble;
        double start=previous;
        while(previous-start<10 || frames.Count<60) {
            // Also render when the desktop window is hidden. Read one pixel as a GPU fence.
            view.Render();
            var restore=RenderTexture.active;
            RenderTexture.active=target;
            probe.ReadPixels(new Rect(640,360,1,1),0,0,false);
            RenderTexture.active=restore;
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;
            frames.Add((now-previous)*1000);
            previous=now;
        }
        frames.Sort();
        if(counter!=null) Debug.Log("FOREST inspected_renderers="+((int)counter.GetValue(scene,null)-initial));
        Debug.Log("FOREST frames="+frames.Count+" median_ms="+Ms(frames[frames.Count/2])+
            " p95_ms="+Ms(frames[(frames.Count-1)*95/100])+" max_ms="+Ms(frames[frames.Count-1]));
        var args=Environment.GetCommandLineArgs();
        int gallery=Array.IndexOf(args,"-gallery");
        if(gallery>=0 && gallery+1<args.Length) {
            Directory.CreateDirectory(args[gallery+1]);
            SaveView(target,Path.Combine(args[gallery+1],"forest-defense.jpg"));
            var bounds=tower.GetComponent<FieldBounds>().local;
            var eye=tower.transform.TransformPoint(bounds.center+Vector3.up*(bounds.extents.y*.86f));
            view.transform.position=eye+Vector3.forward*3;
            view.transform.LookAt(player.transform.position+Vector3.up*2);
            view.Render(); SaveView(target,Path.Combine(args[gallery+1],"watchtower-view.jpg"));
        }
        view.targetTexture=null; RenderTexture.ReleaseTemporary(target);
        Destroy(probe); Destroy(view.gameObject);
        // Use identical geometry and an isolated position well outside the terrain.
        var cluster=new GameObject("Blast benchmark");
        cluster.transform.position=new Vector3(2000,100,2000);
        for(int i=0;i<96;i++) {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(cluster.transform,false);
            box.transform.localPosition=Quaternion.Euler(0,i*360f/96,0)*Vector3.forward*12;
            box.transform.localScale=new Vector3(1.5f,3,1.5f);
        }
        FieldGeometry.Scenery(cluster);
        yield return null;
        Physics.SyncTransforms();
        var clock=System.Diagnostics.Stopwatch.StartNew();
        FieldGeometry.Blast(cluster.transform.position,12);
        clock.Stop();
        Debug.Log("FOREST blast_dispatch_ms="+Ms(clock.Elapsed.TotalMilliseconds));
        var filters=cluster.GetComponentsInChildren<MeshFilter>();
        int altered=0;
        int drainFrames=0;
        do {
            yield return null; drainFrames++; altered=0;
            foreach(var f in filters) if(!f.sharedMesh || f.sharedMesh.name=="Damaged surface") altered++;
        } while(altered<96 && drainFrames<600);
        if(altered!=96) throw new Exception("Missing blast damage: "+altered+"/96");
        Debug.Log("FOREST damaged="+altered+" drain_frames="+drainFrames);
        Time.timeScale=1;
        Destroy(cluster);
    }
}
