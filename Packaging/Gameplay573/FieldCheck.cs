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
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-winter-check")>=0) {
            ExportCatalogue();
            root.StartDeathTrain();
            yield return null;
            var train=DeathTrain.Active;
            var canyon=UnityEngine.Object.FindFirstObjectByType<TrainCanyon>();
            Check(train && canyon,"active railway terrain");
            var hp=train.TrainHealth;
            var cars=train.Wagons.ToArray();
            Check(cars.Length>0,"train has wagons to protect");
            typeof(DeathTrain).GetMethod("DamageTrain",Flags).Invoke(train,new object[]{1000000f});
            typeof(DeathTrain).GetMethod("DamageTrainAt",Flags).Invoke(train,new object[]{cars[cars.Length-1].position,1000000f});
            Check(train.TrainHealth==hp && train.Wagons.Count==cars.Length && cars[cars.Length-1] && cars[cars.Length-1].IsChildOf(train.Consist),"locomotive and tail survive destructive hits");
            var trainType=typeof(DeathTrain);
            Physics.SyncTransforms();
            trainType.GetMethod("BeginSupplyFlight",Flags).Invoke(train,new object[]{train.Consist.position+Vector3.forward*20});
            Check((bool)trainType.GetProperty("SupplyFlightActive",Flags).GetValue(train,null),"rail supply flight started");
            var landing=(Vector3)trainType.GetField("supplyLanding",Flags).GetValue(train);
            Check(Mathf.Abs(landing.x-train.CenterOfTrackAt(landing.z))<.05f,"supplies land on selected rails");
            var flightStart=trainType.GetField("supplyFlightStart",Flags);
            flightStart.SetValue(train,train.Elapsed-7);
            trainType.GetMethod("UpdateSupplyFlight",Flags).Invoke(train,null);
            var plane=(Transform)trainType.GetField("supplyPlane",Flags).GetValue(train);
            Check(plane && Mathf.Abs(plane.position.z-landing.z)<.05f && Mathf.Abs(plane.position.x-landing.x)<.05f,"aircraft over drop at release");
            flightStart.SetValue(train,train.Elapsed-18);
            trainType.GetMethod("UpdateSupplyFlight",Flags).Invoke(train,null);
            var oldPlayer=train.Player.transform.position;
            train.Player.transform.position=landing+Vector3.up;
            Check((bool)trainType.GetMethod("TryCollectAirdrop",Flags).Invoke(train,null),"player collects crate on rails");
            train.Player.transform.position=oldPlayer;
            var stream=typeof(TrainCanyon).GetMethod("LateUpdate",Flags);
            foreach(int boundary in new[]{5000,20200,33000,48000,55500}) {
                var delta=Vector3.forward*(boundary-2-train.Consist.position.z);
                train.Consist.position+=delta;
                if(!train.Player.transform.IsChildOf(train.Consist)) train.Player.transform.position+=delta;
                train.SetTractionNotch(3);
                train.Speed=12;
                stream.Invoke(canyon,null);
                float stop=Time.realtimeSinceStartup+8;
                while(train.Consist.position.z<boundary && Time.realtimeSinceStartup<stop) yield return null;
                Check(train.Consist.position.z>=boundary,"train crosses "+boundary);
                if(boundary==20200){
                    Physics.SyncTransforms();
                    var sentry=FieldCliffAmbush.Spawn(train,1) ?? FieldCliffAmbush.Spawn(train,-1);
                    Check(sentry && sentry.transform.position.y>3,"partisan occupies elevated rock");
                    var original=sentry.transform.position;
                    var deadline=Time.realtimeSinceStartup+12;
                    while(sentry && sentry.Shots==0 && Time.realtimeSinceStartup<deadline)yield return null;
                    Debug.Log("Ambush check: alive="+(bool)sentry+" shots="+(sentry?sentry.Shots:-1)+" displacement="+(sentry?(sentry.transform.position-original).magnitude:-1));
                    Check(sentry && sentry.Shots>0 && (sentry.transform.position-original).sqrMagnitude<.1f,"partisan fired rocket from fixed position");
                }
                var region=TrainCanyon.RegionAt(train.Consist.position.z);
                Check(region==TrainCanyon.RegionAt(boundary) && region!=TrainCanyon.RegionAt(boundary-1),TrainCanyon.RegionName(region));
                int chunk=Mathf.FloorToInt(boundary/320f)+1;
                var active=(System.Collections.IDictionary)typeof(TrainCanyon).GetField("active",Flags).GetValue(canyon);
                var pair=active[chunk];
                var ground=(Transform)pair.GetType().GetField("Surface",Flags).GetValue(pair);
                var block=new MaterialPropertyBlock();
                ground.GetComponent<Renderer>().GetPropertyBlock(block);
                var tile=block.GetTexture("_MainTex");
                Check(region==4?!tile:tile && tile.name==(region==8?"Route ice fissures":"Route wind-packed snow"),"streamed surface "+region);
                var ridge=pair.GetType().GetField("Left",Flags).GetValue(pair);
                var collider=(MeshCollider)ridge.GetType().GetField("Collider",Flags).GetValue(ridge);
                Check(collider && collider.sharedMesh && collider.sharedMesh.vertexCount>0,"streamed collision "+region);
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-photos")>=0) {
                    // Move to the middle of the biome, past its transition zone.
                    var advance=Vector3.forward*1250;
                    train.Consist.position+=advance;
                    if(!train.Player.transform.IsChildOf(train.Consist))train.Player.transform.position+=advance;
                    stream.Invoke(canyon,null);
                    yield return null;
                    var p0=train.Consist.position;
                    var offset=region==7?new Vector3(-20,5,17):region==8?new Vector3(28,4,13):new Vector3(16,7,-26);
                    FieldCameraCheck.Photo("rail-"+region,p0+offset,p0+new Vector3(0,3,-6));
                }
            }
            var gate=trainType.GetProperty("AtResistanceGate",Flags);
            var safe=trainType.GetMethod("SafeResistanceTravel",Flags);
            train.Consist.position=Vector3.forward*64944;
            Check((float)safe.Invoke(train,new object[]{65020f})==65020f,"train can drive through the old 65 km finish");
            train.Consist.position=Vector3.forward*65000;
            Check(!(bool)gate.GetValue(train,null),"no finale at 65 km");
            train.Consist.position=Vector3.forward*84945;
            trainType.GetMethod("UpdateResistanceApproach",Flags).Invoke(train,null);
            Check((bool)gate.GetValue(train,null),"bastion approach at 85 km");
            var finaleEnd=(float)trainType.GetProperty("FinaleTravelEnd",Flags).GetValue(train,null);
            Check(finaleEnd>=85000 && finaleEnd<85200,"final train movement clears the 85 km gate");
            yield break;
        }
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
        var mainCamera=Camera.main;
        var effect=mainCamera.GetComponent<BuiltinUltraCamera>();
        EngineerGraphics.Preset(false);mainCamera.Render();
        Check(effect && !effect.IsRendering,"standard renders directly");
        EngineerGraphics.RenderScale=.8f;EngineerGraphics.Apply();mainCamera.Render();
        Check(effect.IsRendering,"custom resolution renders at requested scale");
        EngineerGraphics.Preset(false);mainCamera.Render();
        Check(!effect.IsRendering && mainCamera.targetTexture==null,"camera releases intermediate surface");
        var save=(IEnumerator)typeof(GameRoot).GetMethod("CaptureAndAutosave",Flags).Invoke(root,new object[]{false});
        Check(save.MoveNext() && save.Current is WaitForEndOfFrame,"pause schedules autosave");
        yield return null;
        Check(!save.MoveNext() && System.IO.File.Exists(SaveSystem.GdfPath(SaveSystem.CurrentSlot)),"pause saves slot");
        var thumbnail=new Texture2D(1,1);
        Check(thumbnail.LoadImage(System.IO.File.ReadAllBytes(SaveSystem.PngPath(SaveSystem.CurrentSlot))) && thumbnail.width==320 && thumbnail.height==180,"pause thumbnail round trip");
        Destroy(thumbnail);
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
        var liveTree=GameBootstrap.World.Find("Tree").GetComponent<FieldTree>();
        var wood=liveTree.stem;
        var trunkPos=liveTree.transform.position+Vector3.up*.55f;
        RaycastHit trunkHit;
        var ray=new Ray(trunkPos-Vector3.forward*2,Vector3.forward);
        Check(FieldGeometry.Surface(wood).Raycast(ray,out trunkHit,4),"tree trunk blocks real ray");
        for(int strikes=0;strikes<5 && !liveTree.GetComponent<Rigidbody>();strikes++)FieldGeometry.Hit(trunkHit);
        var body=liveTree.GetComponent<Rigidbody>();
        Check(body && body.useGravity && liveTree.GetComponent<CapsuleCollider>().enabled,"severed tree has gravity and contact collider");
        var beforeFall=body.rotation;yield return new WaitForSeconds(.5f);
        Check(Quaternion.Angle(beforeFall,body.rotation)>2,"fallen tree rotates with canopy");
        var second=Array.Find(GameBootstrap.World.GetComponentsInChildren<FieldTree>(),candidate=>candidate!=liveTree);
        var blastOrigin=second.transform.position;
        FieldGeometry.Blast(blastOrigin,20);
        while(FieldGeometry.PendingBlasts>0){FieldGeometry.FlushBlasts();yield return null;}
        yield return null;Check(!second || !second.gameObject.activeInHierarchy,"destroyed tree removes entire canopy");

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

    static void ExportCatalogue()
    {
        var rows=new System.Collections.Generic.List<string>();
        for(int i=0;i<GameBootstrap.Maps.Length;i++) rows.Add("MAP\t"+GameBootstrap.Maps[i].name+"\t"+MapLandscape.Description(i));
        var groups=(int[][])typeof(PlayerController).GetField("BuildCategoryItems",Flags).GetValue(null);
        var desc=typeof(PlayerController).GetMethod("BDesc",Flags);
        var name=typeof(PlayerController).GetMethod("BName",Flags);
        var listed=new System.Collections.Generic.HashSet<int>();
        for(int group=0;group<groups.Length;group++) foreach(int id in groups[group]) {
            listed.Add(id);
            var text=(string)desc.Invoke(null,new object[]{id});
            rows.Add("BUILD\t"+group+"\t"+id+"\t"+name.Invoke(null,new object[]{id})+"\t"+(text??"").Replace('\n',' ').Replace('\r',' '));
        }
        var all=(string[])typeof(PlayerController).GetField("BuildNames",Flags).GetValue(null);
        for(int id=0;id<all.Length;id++) if(!listed.Contains(id) && !String.IsNullOrEmpty(all[id]))
            rows.Add("OTHER\t"+all[id]+"\t"+((string)desc.Invoke(null,new object[]{id})??"").Replace('\n',' '));
        foreach(var item in DeathTrainCatalogue.Items) rows.Add("TRAIN\t"+DeathTrainCatalogue.Families[item.Family]+"\t"+item.Name+"\t"+item.MetalCost+"\t"+item.WireCost);
        var guns=(System.Array)typeof(PlayerController).GetField("Guns",Flags).GetValue(null);
        foreach(var gun in guns) rows.Add("GUN\t"+gun.GetType().GetField("name",Flags).GetValue(gun));
        System.IO.File.WriteAllLines(System.IO.Path.Combine(PlayerPrefs.IsolatedDirectory(),"catalogue.tsv"),rows);
    }

}
