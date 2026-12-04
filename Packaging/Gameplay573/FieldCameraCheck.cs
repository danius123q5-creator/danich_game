using System.IO;
using UnityEngine;

public static class FieldCameraCheck
{
    public static void Photo(string name,Vector3 eye,Vector3 interest)
    {
        var cam=Camera.main;
        var t=cam.transform;
        var position=t.position;var rotation=t.rotation;
        var output=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32);
        var active=RenderTexture.active;var destination=cam.targetTexture;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);
        float aspect=cam.aspect;
        var held=new System.Collections.Generic.List<Renderer>();
        try {
            foreach(var r in cam.GetComponentsInChildren<Renderer>())
                if(r.enabled){held.Add(r);r.enabled=false;}
            t.SetPositionAndRotation(eye,Quaternion.LookRotation(interest-eye));
            cam.aspect=16f/9f;
            var director=GameRoot.Instance.GetComponent("FieldCinematography");
            if(director) director.SendMessage("Align",cam);
            var effects=cam.GetComponent<BuiltinUltraCamera>();
            if(effects && effects.IsRendering) {
                cam.Render();effects.Present(cam.targetTexture,output);
            } else {cam.targetTexture=output;cam.Render();}
            RenderTexture.active=output;
            image.ReadPixels(new Rect(0,0,1600,900),0,0,false);
            File.WriteAllBytes(Path.Combine(PlayerPrefs.IsolatedDirectory(),name+".jpg"),image.EncodeToJPG(93));
            Debug.Log("FIELD PHOTO "+name+" world="+(bool)GameBootstrap.World+" biome="+(DeathTrain.Active?TrainCanyon.RegionAt(DeathTrain.Active.Consist.position.z):-1)+" camera="+cam.clearFlags+" night="+(DeathTrain.Active?DeathTrain.Active.NightFactor:DayNight.Night01));
        } finally {
            t.SetPositionAndRotation(position,rotation);cam.aspect=aspect;cam.targetTexture=destination;
            foreach(var r in held)if(r)r.enabled=true;
            RenderTexture.active=active;RenderTexture.ReleaseTemporary(output);Object.Destroy(image);
        }
    }
}
