using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(1200)]
public sealed class FieldCinematography : MonoBehaviour
{
    MeshRenderer dome;
    Mesh mesh;
    Material clouds;
    Texture2D panorama;
    bool unavailable;

    // Grade the original illumination sample once. Thermal imaging keeps its own palette.
    public static Color Sun(Color color)
    {
        if(DayNight.Thermal) return color;
        var train=DeathTrain.Active;
        if(train && train.Consist && train.NightFactor<.6f && FieldWinterRoute.Region(train.Consist.position.z)>=5) {
            float energy=color.maxColorComponent;
            color=Color.Lerp(color,new Color(energy,.98f*energy,.95f*energy),.66f);
        }
        return new Color(color.r*1.025f,color.g*.987f,color.b*.94f,color.a);
    }
    public static Color Shadows(Color color)
    {
        if(DayNight.Thermal) return color;
        return new Color(color.r*.92f,color.g*1.02f,color.b*1.13f,color.a);
    }
    public static Color Haze(Color color)
    {
        if(DayNight.Thermal) return color;
        float lum=color.grayscale;
        return Color.Lerp(color,new Color(lum*.96f,lum*1.03f,lum*1.11f,color.a),.34f);
    }

    void Build()
    {
        var shader=Shader.Find("Sprites/Default");
        if(!shader){unavailable=true;return;}
        using(var input=typeof(FieldCinematography).Assembly.GetManifestResourceStream("FieldSky.jpg")) {
            byte[] bytes;
            using(var reader=new BinaryReader(input)) bytes=reader.ReadBytes((int)input.Length);
            panorama=new Texture2D(2,2,TextureFormat.RGB24,true);
            if(!panorama.LoadImage(bytes,true)){unavailable=true;return;}
        }
        panorama.wrapModeU=TextureWrapMode.Repeat;panorama.wrapModeV=TextureWrapMode.Clamp;
        clouds=new Material(shader){name="Original daylight cloud layer",mainTexture=panorama,renderQueue=2501};
        const int rings=16,steps=64;
        var vertices=new Vector3[(rings+1)*(steps+1)];
        var uv=new Vector2[vertices.Length];
        var triangles=new int[rings*steps*6];int tri=0;
        var colors=new Color32[vertices.Length];
        for(int r=0;r<=rings;r++) for(int s=0;s<=steps;s++){
            float v=r/(float)rings,u=s/(float)steps;
            float el=Mathf.Lerp(-.055f,Mathf.PI/2,v),az=2*Mathf.PI*u;
            int a=r*(steps+1)+s;
            vertices[a]=new Vector3(Mathf.Cos(az)*Mathf.Cos(el),Mathf.Sin(el),Mathf.Sin(az)*Mathf.Cos(el));
            uv[a]=new Vector2(u,Mathf.Clamp01(el/(Mathf.PI/2)));
            colors[a]=new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.055f,.09f,el)));
            if(r==rings || s==steps)continue;
            triangles[tri++]=a;triangles[tri++]=a+1;triangles[tri++]=a+steps+1;
            triangles[tri++]=a+1;triangles[tri++]=a+steps+2;triangles[tri++]=a+steps+1;
        }
        mesh=new Mesh{name="Cloud hemisphere",vertices=vertices,uv=uv,colors32=colors,triangles=triangles};mesh.RecalculateBounds();
        var go=new GameObject("Photographic cloud layer");go.layer=2;go.transform.SetParent(transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        dome=go.AddComponent<MeshRenderer>();dome.sharedMaterial=clouds;
        dome.shadowCastingMode=ShadowCastingMode.Off;dome.receiveShadows=false;
        dome.lightProbeUsage=LightProbeUsage.Off;dome.reflectionProbeUsage=ReflectionProbeUsage.Off;
        dome.allowOcclusionWhenDynamic=false;
    }
    public void Align(Camera camera)
    {
        if(!camera || unavailable)return;
        bool visible=GameBootstrap.World && !GameRoot.InMenu && !DayNight.Thermal;
        if(!dome && visible)Build();
        if(!dome)return;
        float night=DeathTrain.Active?DeathTrain.Active.NightFactor:DayNight.Night01;
        if(!DeathTrain.Active)FieldForest.LightFoliage(night);
        float light=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.89f,night));
        dome.enabled=visible && light>.002f;
        if(!dome.enabled)return;
        var tr=dome.transform;
        tr.position=camera.transform.position;
        tr.localScale=Vector3.one*(camera.farClipPlane*.95f);
        var sun=GameBootstrap.SunLight;
        if(sun){var dir=-sun.transform.forward;tr.rotation=Quaternion.Euler(0,-Mathf.Atan2(dir.z,dir.x)*Mathf.Rad2Deg,0);}
        float dusk=1-light;
        clouds.color=new Color(1,1-.19f*dusk,1-.32f*dusk,light*.96f);
    }
    void LateUpdate(){Align(Camera.main);}
    void OnDestroy(){if(mesh)Destroy(mesh);if(clouds)Destroy(clouds);if(panorama)Destroy(panorama);}
}
