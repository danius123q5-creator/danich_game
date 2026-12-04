using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

public sealed class FieldCheck : MonoBehaviour
{
    const BindingFlags Flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static void Check(bool pass,string label)
    {
        if(!pass) throw new InvalidOperationException(label);
        Debug.Log("FIELD572 OK "+label);
    }
    IEnumerator Start()
    {
        // The command-line runner uses an isolated profile and returns a nonzero exit code on failure.
        var steps=Run();
        for(;;) {
            object wait;
            try { if(!steps.MoveNext()) break; wait=steps.Current; }
            catch(Exception e) { Debug.LogError("FIELD572 FAIL "+e); Application.Quit(2); yield break; }
            yield return wait;
        }
        Debug.Log("FIELD572 PASS");
        Application.Quit(0);
    }
    IEnumerator Run()
    {
        yield return null;
        var root=GetComponent<GameRoot>();
        Application.runInBackground=true;
        var scene=GetComponent<FieldScene>();
        scene.enabled=false;
        int originalRate=Application.targetFrameRate, originalSync=QualitySettings.vSyncCount;
        Application.targetFrameRate=90;
        QualitySettings.vSyncCount=0;
        scene.enabled=true;
        yield return new WaitForSecondsRealtime(1);
        Check(GameRoot.InMenu && Application.targetFrameRate==30,"menu frame limit active");
        double startTime=Time.realtimeSinceStartupAsDouble;
        int frames=0;
        do { yield return null; frames++; } while(Time.realtimeSinceStartupAsDouble-startTime<4);
        double fps=frames/(Time.realtimeSinceStartupAsDouble-startTime);
        Check(frames>=2 && fps<=33,"menu measured FPS "+fps.ToString("F1",System.Globalization.CultureInfo.InvariantCulture));
        GameRoot.Sandbox=true;
        GameBootstrap.MapVariant=0;
        typeof(GameRoot).GetMethod("StartGame",Flags).Invoke(root,new object[]{false});
        float timeout=Time.realtimeSinceStartup+90;
        while((PlayerController.All.Count==0 || !GameRoot.IsPlaying) && Time.realtimeSinceStartup<timeout) yield return null;
        Check(PlayerController.All.Count>0 && GameRoot.IsPlaying,"defense gameplay started");
        var music=UnityEngine.Object.FindFirstObjectByType<GameMusic>();
        var menuMusic=UnityEngine.Object.FindFirstObjectByType<EngineerMenuMusic>();
        double musicDeadline=Time.realtimeSinceStartupAsDouble+8;
        while(music && music.GetComponents<AudioSource>().Length<2 && Time.realtimeSinceStartupAsDouble<musicDeadline) yield return null;
        var tracks=music.GetComponents<AudioSource>();
        Check(tracks.Length==2 && Array.TrueForAll(tracks,s=>s.clip && s.clip.samples>0),"calm and combat scores initialized");
        Check(menuMusic && menuMusic.GetComponent<AudioSource>().clip.samples>0,"menu score initialized");
        yield return null;
        Check(Application.targetFrameRate==90 && QualitySettings.vSyncCount==0,"game restores previous frame limit");
        Application.targetFrameRate=originalRate;
        QualitySettings.vSyncCount=originalSync;
        var pc=PlayerController.All[0];
        var groups=(int[][])typeof(PlayerController).GetField("BuildCategoryItems",Flags).GetValue(null);
        int index=Array.IndexOf(groups[6],57);
        Check(index>=0,"MLRS present in heavy catalogue");
        float y=0;
        for(int cat=0;cat<6;cat++) y+=38+90*Mathf.CeilToInt(groups[cat].Length/3f);
        var viewport=new Rect(460,105,476,780);
        var button=new Rect((index%3)*((500-42)/3f+4),y+34+(index/3)*90,(500-42)/3f,84);
        var scroll=new Vector2(0,button.y-120);
        var mouse=viewport.position+button.center-scroll;
        var point=FieldGameplay.ContentPoint(viewport,mouse,scroll);
        Check(point.HasValue && button.Contains(point.Value),"scrolled pointer maps to MLRS button");
        Check(!FieldGameplay.ContentPoint(viewport,viewport.position-Vector2.one,scroll).HasValue,"click outside catalogue ignored");
        Check(GameBootstrap.Maps[0].trees==950,"forest density");
        var later=GameObject.CreatePrimitive(PrimitiveType.Cube);
        later.transform.SetParent(GameBootstrap.World,false);
        GameBootstrap.SetColor(later,Color.gray);
        FieldScene.Changed(later); // Equivalent to the factory hook on a late-created primitive.
        var materialDeadline=Time.realtimeSinceStartup+12;
        while(!FieldGeometry.Surface(later.GetComponent<MeshFilter>()) && Time.realtimeSinceStartup<materialDeadline) yield return null;
        Check(FieldGeometry.Surface(later.GetComponent<MeshFilter>()) && later.GetComponent<Renderer>().sharedMaterial.name.StartsWith("Field572/"),
            "new scenery receives collision and texture after initial scene load");
        Destroy(later);
        Check(!TravelerMode.HasSavedRun && !(bool)typeof(GameRoot).GetMethod("StartTraveler",Flags).Invoke(root,new object[]{false}),"Traveler routes removed");
        Check(PlayerController.BuildPrice(58)==new Vector2Int(900,210),"fixed price");
        var desc=typeof(PlayerController).GetMethod("BDesc",Flags);
        Check(!string.IsNullOrEmpty((string)desc.Invoke(null,new object[]{57})),"MLRS hover description");
        var method=typeof(PlayerController).GetMethod("PlaceOne",Flags,null,new[]{typeof(int),typeof(Vector3),typeof(float),typeof(int)},null);
        pc.Metal=900; pc.Oil=210;
        Vector3 p=pc.transform.position+Vector3.right*12;
        p.y=GameBootstrap.Hill(p.x,p.z);
        Check((bool)method.Invoke(pc,new object[]{58,p,0f,900}) && pc.Metal==0 && pc.Oil==0,"ballistic placement consumes exact price");
        pc.Metal=900;pc.Oil=210;
        Check((bool)method.Invoke(pc,new object[]{57,p+Vector3.right*8,0f,PlayerController.BuildPrice(57).x}),"MLRS placement");
        var tower=Buildable.Create(23,p+Vector3.forward*15,Quaternion.identity,pc).GetComponent<Buildable>();
        yield return null;
        yield return null;
        Check(tower.GetComponentInChildren<Worksite>()!=null,"construction tools");
        Check(Array.Exists(tower.GetComponentsInChildren<MeshFilter>(),m=>FieldGeometry.Surface(m)),"tower mesh physics");
        tower.LoadState(1,600,0);
        Time.timeScale=3;
        yield return new WaitForSeconds(2);
        Check(!tower.GetComponent<Worksite>(),"completed construction removes tools");
        var b=tower.GetComponent<FieldBounds>();
        Check(b && b.local.size.y>18,"full tower bounds");
        var camera=Camera.main;
        var observer=new GameObject("ArtCapture scenery test").AddComponent<Camera>();
        observer.CopyFrom(camera);
        observer.depth=-200;observer.cullingMask=0;
        camera.tag="Untagged";observer.tag="MainCamera";
        var map=GameBootstrap.World.GetComponent<FieldMapCulling>();
        var scenery=(IDictionary)typeof(FieldMapCulling).GetField("roots",Flags).GetValue(map);
        foreach(string path in new[]{"Tree","Wreckage/CarWreck"}) {
            var prop=GameBootstrap.World.Find(path);
            Check(prop && scenery.Contains(prop.gameObject),"map culling registered "+path);
            var entry=scenery[prop.gameObject];
            var cardField=entry.GetType().GetField("card",Flags);
            var meshRenderer=prop.GetComponentInChildren<MeshRenderer>();
            var collider=FieldGeometry.Surface(meshRenderer.GetComponent<MeshFilter>());
            Bounds bounds=FieldMapCulling.WorldBounds(meshRenderer);
            foreach(var mr in prop.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(FieldMapCulling.WorldBounds(mr));
            foreach(float distance in new[]{64f,66f,-40f,CullingSettings.Radius+30f,60f}) {
                observer.transform.SetPositionAndRotation(bounds.center-Vector3.forward*distance,Quaternion.identity);
                bool wantMesh=distance>0 && distance<65;
                bool wantSprite=distance==66;
                double endTime=Time.realtimeSinceStartupAsDouble+8;
                Transform card;
                do {
                    yield return null;
                    card=(Transform)cardField.GetValue(entry);
                } while((meshRenderer.forceRenderingOff==wantMesh || (card && card.gameObject.activeSelf)!=wantSprite) && Time.realtimeSinceStartupAsDouble<endTime);
                if(meshRenderer.forceRenderingOff==wantMesh || (card && card.gameObject.activeSelf)!=wantSprite) {
                    var actual=(Bounds)entry.GetType().GetField("bounds",Flags).GetValue(entry);
                    Debug.Log("SCENERY distance="+Vector3.Distance(actual.center,observer.transform.position)+" size="+actual.size+
                        " culling="+CullingSettings.Enabled+" radius="+CullingSettings.Radius+" hidden="+meshRenderer.forceRenderingOff+
                        " card="+(card && card.gameObject.activeSelf)+" shader="+Shader.Find("Sprites/Default")+
                        " viewport="+observer.WorldToViewportPoint(actual.center)+" observer="+(Camera.main==observer)+
                        " detailedOnly="+entry.GetType().GetField("detailedOnly",Flags).GetValue(entry));
                }
                Check(meshRenderer.forceRenderingOff!=wantMesh && (card && card.gameObject.activeSelf)==wantSprite && collider && collider.enabled,
                    path+" mesh/sprite/collision at "+distance+" m");
                if(wantSprite) {
                    var snapshot=(RenderTexture)card.GetComponent<Renderer>().sharedMaterial.mainTexture;
                    var old=RenderTexture.active;RenderTexture.active=snapshot;
                    var pixels=new Texture2D(snapshot.width,snapshot.height,TextureFormat.RGBA32,false);
                    pixels.ReadPixels(new Rect(0,0,snapshot.width,snapshot.height),0,0);
                    RenderTexture.active=old;
                    var colors=pixels.GetPixels32();
                    Check(Array.Exists(colors,c=>c.a>128) && Array.Exists(colors,c=>c.a==0),path+" sprite has visible shape and transparent background");
                    Destroy(pixels);
                }
            }
        }
        observer.tag="Untagged";observer.enabled=false;camera.tag="MainCamera";Destroy(observer.gameObject);
        yield return null;
        var position=tower.transform.position;
        var culler=UnityEngine.Object.FindFirstObjectByType<WorldCuller>();
        var tick=typeof(WorldCuller).GetMethod("Tick",Flags);
        var middle=(System.Collections.Generic.List<Buildable>)typeof(WorldCuller).GetField("lodMiddle",Flags).GetValue(culler);
        var lod=EngineerGraphics.Lod;
        foreach(float setting in new[]{0.5f,4f}) {
            EngineerGraphics.Lod=setting;
            Check(WorldCuller.FullModelDistance==65f,"65 m sprite threshold at LOD "+setting);
        }
        EngineerGraphics.Lod=lod;
        var surface=Array.Find(tower.GetComponentsInChildren<MeshFilter>(),m=>FieldGeometry.Surface(m));
        var renderer=surface.GetComponent<MeshRenderer>();
        foreach(float distance in new[]{64.5f,65.5f,64.5f}) {
            tower.transform.position=camera.transform.position+camera.transform.forward*distance;
            tick.Invoke(culler,null);
            Check(renderer.enabled==(distance<65) && middle.Contains(tower)==(distance>=65),"tower mesh and sprite selection at "+distance+" m");
        }
        tower.transform.position=camera.transform.position+camera.transform.forward*30;
        Check(FieldGeometry.Visible(Vector3.forward,Vector3.forward,tower)>0,"tower enters view");
        tower.transform.position=camera.transform.position-camera.transform.forward*100;
        Check(FieldGeometry.Visible(Vector3.forward,Vector3.forward,tower)<0,"moved tower invalidates cached bounds");
        tower.transform.position=position;
        var testCamera=new GameObject("Camera refresh test").AddComponent<Camera>();
        FieldFrameTiming.RefreshCameras();
        Check(Mathf.Approximately(testCamera.farClipPlane,EngineerGraphics.ViewDistance),"new camera inherits graphics settings");
        var ultra=PlayerPrefs.GetInt(Krasota.UltraKlyuch,0);
        PlayerPrefs.SetInt(Krasota.UltraKlyuch,0);
        testCamera.depthTextureMode=DepthTextureMode.None;
        FieldFrameTiming.RequestDepth(testCamera);
        Check(testCamera.depthTextureMode==DepthTextureMode.None,"standard shading skips depth prepass");
        testCamera.depthTextureMode=DepthTextureMode.DepthNormals;
        PlayerPrefs.SetInt(Krasota.UltraKlyuch,1);
        FieldFrameTiming.RequestDepth(testCamera);
        Check(testCamera.depthTextureMode==(DepthTextureMode.DepthNormals|DepthTextureMode.Depth),"ultra depth preserves existing camera flags");
        PlayerPrefs.SetInt(Krasota.UltraKlyuch,ultra);
        Destroy(testCamera.gameObject);
        Physics.SyncTransforms();
        var rayOrigin=tower.transform.position+Vector3.up*2+Vector3.back*5;
        var hits=Physics.RaycastAll(rayOrigin,Vector3.forward,10,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        Check(!Array.Exists(hits,h=>h.collider.GetComponentInParent<WatchTower>()==tower),"open sightline between tower supports");
        var supportRay=Physics.RaycastAll(tower.transform.position+new Vector3(2.1f,2,-6),Vector3.forward,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        Check(Array.Exists(supportRay,h=>h.collider.GetComponentInParent<WatchTower>()==tower),"tower post remains solid");
        var hit=Array.Find(supportRay,h=>h.collider.GetComponentInParent<WatchTower>()==tower);
        FieldGeometry.Hit(hit);
        var mesh=hit.collider.GetComponent<MeshFilter>();
        var part=mesh.GetComponent<BreakablePart>();
        Check(part,"first impact activates voxel damage on the hit mesh");
        part.Carve(mesh.transform.TransformPoint(mesh.sharedMesh.bounds.center),.9f);
        Check(!mesh.sharedMesh || mesh.sharedMesh.name=="Damaged surface","voxel mesh carved");
        var battery=UnityEngine.Object.FindFirstObjectByType<ClusterBattery>();
        Check(battery && battery.GetComponentInChildren<MeshRenderer>(),"ballistic visual");
        var texture=battery.GetComponentInChildren<MeshRenderer>().sharedMaterial.mainTexture;
        Check(texture && texture.name.StartsWith("Field572/"),"original material tile");
        var start=new Vector3(0,2,0); var end=new Vector3(15,3,20);
        Check(FieldGameplay.Flight(start,end,0)==start && FieldGameplay.Flight(start,end,1)==end+Vector3.up*.4f,"drone path endpoints");
        Vector3 target=p+Vector3.right*80;
        ClusterFlight.Launch(p,target);
        var flight=UnityEngine.Object.FindFirstObjectByType<ClusterFlight>();
        var age=typeof(ClusterFlight).GetField("age",Flags);
        var update=typeof(ClusterFlight).GetMethod("Update",Flags);
        age.SetValue(flight,3.2f); update.Invoke(flight,null);
        age.SetValue(flight,19.9f); update.Invoke(flight,null);
        var impacts=(Vector3[])typeof(ClusterFlight).GetField("impacts",Flags).GetValue(flight);
        Check(impacts.Length==5 && !float.IsInfinity(impacts[0].y),"five pending impacts before descent");
        age.SetValue(flight,21.99f); update.Invoke(flight,null);
        Check(Array.TrueForAll(impacts,v=>float.IsPositiveInfinity(v.y)),"five separate explosions");
        Vector3 origin=p+Vector3.left*120;
        var near=Buildable.Create(23,origin+Vector3.right*34,Quaternion.identity,pc).GetComponent<Buildable>();
        var far=Buildable.Create(23,origin+Vector3.right*36,Quaternion.identity,pc).GetComponent<Buildable>();
        near.LoadState(1,600,0); far.LoadState(1,600,0);
        var enemy=Zombie.Create(origin+Vector3.forward*30,(Zombie.Kind)0);
        FieldGameplay.Strike(origin);
        Check(enemy.Defeated && near.Health<=0 && far.Health>0,"friendly and enemy damage across the 35 m boundary");
        Check(GameObject.Find("Torso") && GameObject.Find("Head"),"zombie separates into physical limbs");
        yield return null;
    }
}
