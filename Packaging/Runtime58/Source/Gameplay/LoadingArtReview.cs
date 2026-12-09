using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EngineerDefense.CivilUtilities;

public partial class GameRoot
{
    bool StartLoadingArtReview()
    {
        string folder=OnlineProtocol.Argument("-check-loading-art");
        if(folder==null || PlayerPrefs.IsolatedDirectory()==null)return false;
        Directory.CreateDirectory(folder);
        StartCoroutine(LoadingArtReview(folder,OnlineProtocol.Argument("-art-mode")??"gallery"));
        return true;
    }

    IEnumerator LoadingArtReview(string folder,string mode)
    {
        splashActive=false;
        if(mode=="gallery") {
            var seen=new HashSet<string>();
            loadingArt.Begin();
            for(int i=0;i<GouacheLoading.Count;i++) {
                float until=Time.realtimeSinceStartup+8;
                while((!loadingArt.ArtReady || seen.Contains(loadingArt.Theme)) && Time.realtimeSinceStartup<until)yield return null;
                if(!loadingArt.ArtReady || !seen.Add(loadingArt.Theme)) {
                    Debug.LogError("Missing or repeated plate "+loadingArt.Theme);Application.Quit(1);yield break;
                }
                yield return new WaitForSecondsRealtime(.55f);
                yield return new WaitForEndOfFrame();
                string path=Path.Combine(folder,loadingArt.Theme+".png");
                ScreenCapture.CaptureScreenshot(path);
                float deadline=Time.realtimeSinceStartup+4;
                while(!File.Exists(path) && Time.realtimeSinceStartup<deadline)yield return null;
                if(!File.Exists(path)){Debug.LogError("No screen capture: "+path);Application.Quit(4);yield break;}
            }
            loadingArt.Finish();
            while(loadingArt.Visible)yield return null;
        } else {
            float startTime=Time.realtimeSinceStartup;
            var slides=new HashSet<string>();
            var order=new List<string>();
            switch(mode) {
            case "defense": StartDefenseWithLoading(false);break;
            case "saved": LoadSlot(0);break;
            case "visuals":
            case "sandbox": modePending=2;ExecuteModeSelection();break;
            case "mods": modePending=3;ExecuteModeSelection();break;
            case "editor":
                UserMapFiles.TestDirectory=Path.Combine(folder,"test-maps");
                OpenMapEditor();RuntimeMapEditor.Active.Play();break;
            case "utilities": modePending=4;ExecuteModeSelection();break;
            case "tutorial": StartTutorial();break;
            case "arena": ShowModeLoad(()=>StartZvZ(0));break;
            case "endless": Infinite=true;StartDefenseWithLoading(false);break;
            case "hardcore": Hardcore=true;StartDefenseWithLoading(false);break;
            case "restart": StartGame(false);RestartRun();break;
            default: throw new ArgumentException(mode);
            }
            if(!loadingArt.Visible){Debug.LogError("Overlay missing: "+mode);Application.Quit(2);yield break;}
            while(loadingArt.Visible || loadingWorld) {
                if(loadingArt.ArtReady && slides.Add(loadingArt.Theme)) order.Add(loadingArt.Theme);
                yield return null;
            }
            float elapsed=Time.realtimeSinceStartup-startTime;
            if(elapsed+.05f<GouacheLoading.MinimumSeconds || slides.Count<3) {
                Debug.LogError("Carousel timing: "+elapsed+"s, "+slides.Count+" slides");Application.Quit(5);yield break;
            }
            Debug.Log("Loading carousel: "+elapsed+"s, "+string.Join(" -> ",order));
            if(mode=="visuals") {
                var cam=Camera.main;
                Debug.Log("Visual check camera="+cam+" enabled="+cam.enabled+" renderer="+UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline+" pass="+cam.GetComponent<PosterCameraPass>()+" thermal="+DayNight.Thermal+" world="+(bool)GameBootstrap.World+" menu="+GameRoot.InMenu);
                PlayerController.Me.enabled=false;
                if(GameManager.Instance) GameManager.Instance.enabled=false;
                var center=MapLandscape.Centre(0);
                var site=new Vector3(center.x,GameBootstrap.Hill(center.x,center.y-25f),center.y-25f);
                CaptureBuilding(29,site+new Vector3(0,0,4),3);
                CaptureBuilding(29,site+new Vector3(-9,0,13),2);
                CaptureBuilding(40,site+new Vector3(6,0,11),3);
                CaptureBuilding(FieldGameplay.WindTurbineId,site+new Vector3(-19,0,92));
                CullingSettings.Enabled=false;
                var weapon=cam.transform.Find("Viewmodel");
                if(weapon) weapon.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(1.0f);
                Time.timeScale=0f;
                PosterCameraPass.ReviewBypass=true;
                CaptureCamera(site+new Vector3(4,2.4f,-4),site+new Vector3(-1,4,9));
                CapturePosterFrame(cam,Path.Combine(folder,"before.png"));
                PosterCameraPass.ReviewBypass=false;
                int previous=PosterCameraPass.PaintedFrames;
                CapturePosterFrame(cam,Path.Combine(folder,"after.png"));
                if(PosterCameraPass.PaintedFrames==previous) {
                    Debug.LogError("Poster grade did not render");Application.Quit(8);yield break;
                }
            }
            if(mode=="sandbox") {
                var price=PlayerController.BuildPrice(FieldGameplay.WindTurbineId);
                if(price.x!=300 || price.y!=150 || FieldGameplay.PlacementOil(price.x,FieldGameplay.WindTurbineId)!=150) {
                    Debug.LogError("Wind construction price mismatch");Application.Quit(6);yield break;
                }
                PowerGrid.InvalidateNetwork();
                PowerGrid.Totals(out _,out _,out _,out int before,out _,out _);
                var player=PlayerController.Me;
                var pos=player.transform.position+Vector3.right*12f;
                var turbine=Buildable.Create(FieldGameplay.WindTurbineId,pos,Quaternion.identity,player).GetComponent<WindTurbine>();
                turbine.Building=false;
                PowerGrid.InvalidateNetwork();
                PowerGrid.Totals(out _,out _,out _,out int after,out _,out _);
                if(after-before!=30 || turbine.BuildCost!=300) {
                    Debug.LogError("Wind grid or cost mismatch");Application.Quit(7);yield break;
                }
            }
            bool opened=mode=="utilities" ? CivilUtilitySandbox.Active :
                mode=="tutorial" ? EngineerDefense.CivilTutorial.TrainingWorld.Active :
                State==GState.Playing && GameBootstrap.World;
            if(!opened || (mode=="mods" && !ModTest) || (mode=="sandbox" && !Sandbox) ||
                (mode=="arena" && !IsZvZ) || (mode=="editor" && CustomMapRuntime.Document==null)) {
                Debug.LogError("World did not open: "+mode);Application.Quit(3);yield break;
            }
        }
        File.WriteAllText(Path.Combine(folder,mode+".ok"),"PASS");Application.Quit();
    }

    static void CapturePosterFrame(Camera camera,string path)
    {
        var oldTarget=camera.targetTexture;
        var active=RenderTexture.active;
        var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
        var pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        try {
            camera.targetTexture=target;
            camera.Render();
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
            File.WriteAllBytes(path,pixels.EncodeToPNG());
        } finally {
            camera.targetTexture=oldTarget;
            RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(target);
            Destroy(pixels);
        }
    }
}
