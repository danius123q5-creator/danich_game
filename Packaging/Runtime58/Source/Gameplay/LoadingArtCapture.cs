using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class GameRoot
{
    IEnumerator CaptureLoadingSubjects(string folder)
    {
        Sandbox=true;
        Infinite=true;
        GameBootstrap.MapVariant=4;
        StartGame(false);
        yield return new WaitForSecondsRealtime(1.5f);
        var cam=Camera.main;
        var player=PlayerController.Me;
        player.enabled=false;
        if(GameManager.Instance) GameManager.Instance.enabled=false;
        CullingSettings.Enabled=false;
        var weapon=cam.transform.Find("Viewmodel");
        if(weapon) weapon.gameObject.SetActive(false);
        var center=MapLandscape.Centre(4);
        var origin=new Vector3(center.x+26,0,center.y+22);
        var actors=new List<Buildable>();
        Buildable Place(int type,float x,float z,int level=1,float turn=0) {
            var pos=origin+new Vector3(x,0,z);
            pos.y=GameBootstrap.Hill(pos.x,pos.z);
            var building=CaptureBuilding(type,pos,level);
            building.transform.rotation=Quaternion.Euler(0,turn,0);
            if(building.visualLevel!=building.Level) building.RebuildVisual();
            actors.Add(building);
            return building;
        }
        foreach(string name in new[]{"windfarm","refineryworks","fortwall","sentryline","oilchain"}) {
            Buildable hero;
            Vector3 view;
            float span;
            switch(name) {
            case "windfarm":
                hero=Place(FieldGameplay.WindTurbineId,0,0);
                Place(FieldGameplay.WindTurbineId,-27,34); Place(Petroleum.Generator,-8,12);
                view=new Vector3(-.25f,.02f,-1); span=62; break;
            case "refineryworks":
                hero=Place(Petroleum.Processor,0,0);
                Place(27,0,3); Place(29,0,6); Place(Petroleum.Pipe,0,-3); Place(Petroleum.Tank,0,-6);
                view=new Vector3(1,.38f,-.5f); span=5.8f; break;
            case "fortwall":
                hero=Place(16,0,0,3);
                Place(16,-4.4f,0,2); Place(16,-8.8f,0,2); Place(0,-5,4,3);
                view=new Vector3(.65f,.24f,-1); span=4.4f; break;
            case "sentryline":
                hero=Place(0,0,0,3,155);
                Place(0,-6,4,2,145); Place(16,-8,10,2); Place(16,-3.6f,10,2);
                view=new Vector3(.65f,.2f,-1); span=2.65f; break;
            default:
                hero=Place(29,0,0,3);
                Place(27,0,3); Place(Petroleum.Processor,0,6);
                Place(Petroleum.Pipe,0,9); Place(Petroleum.Tank,0,12);
                Place(Petroleum.Pipe,0,15); Place(Petroleum.Generator,0,18);
                view=new Vector3(.84f,.47f,-.8f); span=6.7f; break;
            }
            yield return null;
            yield return new WaitForEndOfFrame();
            var renderers=hero.GetComponentsInChildren<Renderer>();
            var bounds=new Bounds(hero.transform.position,Vector3.zero);
            foreach(var r in renderers) if(r.enabled && !(r is ParticleSystemRenderer) && !r.GetComponent<TextMesh>()) bounds.Encapsulate(r.bounds);
            cam.fieldOfView=43;
            cam.transform.position=bounds.center+view.normalized*(span*1.52f);
            cam.transform.position=new Vector3(cam.transform.position.x,Mathf.Max(cam.transform.position.y,GameBootstrap.Hill(cam.transform.position.x,cam.transform.position.z)+1.4f),cam.transform.position.z);
            cam.transform.LookAt(bounds.center);
            cam.transform.position-=cam.transform.right*(span*.24f);
            yield return new WaitForEndOfFrame();
            var oldMask=cam.cullingMask;var clear=cam.clearFlags;var sky=cam.backgroundColor;
            var layers=new Dictionary<GameObject,int>();
            var visibility=new Dictionary<Renderer,bool>();
            bool bypass=PosterCameraPass.ReviewBypass;
            try {
                PosterCameraPass.ReviewBypass=true;
                foreach(var r in renderers) if(r.GetComponent<TextMesh>())r.enabled=false;
                CapturePosterFrame(cam,Path.Combine(folder,name+"-scene.png"));
                foreach(var r in renderers) {visibility[r]=r.forceRenderingOff; r.forceRenderingOff=true;}
                CapturePosterFrame(cam,Path.Combine(folder,name+"-back.png"));
                foreach(var r in renderers) {
                    r.forceRenderingOff=visibility[r];
                    if(!layers.ContainsKey(r.gameObject)) layers.Add(r.gameObject,r.gameObject.layer);
                    r.gameObject.layer=30;
                }
                cam.cullingMask=1<<30; cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Color.black;CapturePosterFrame(cam,Path.Combine(folder,name+"-black.png"));
                cam.backgroundColor=Color.white;CapturePosterFrame(cam,Path.Combine(folder,name+"-white.png"));
            } finally {
                foreach(var item in layers)item.Key.layer=item.Value;
                foreach(var item in visibility)item.Key.forceRenderingOff=item.Value;
                cam.cullingMask=oldMask;cam.clearFlags=clear;cam.backgroundColor=sky;
                PosterCameraPass.ReviewBypass=bypass;
            }
            foreach(var actor in actors) Destroy(actor.gameObject);
            actors.Clear();
            yield return null;
        }
    }
}
