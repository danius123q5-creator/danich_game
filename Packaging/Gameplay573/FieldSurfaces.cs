using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Every pixel is generated locally. Texture data is shared across the material palette.
public static class FieldSurfaces
{
    enum Surface { Steel, Wood, Concrete, Soil, Foliage, Fabric, Rubber, Stone, Skin, Glass }
    static readonly Dictionary<Surface,Texture2D> tiles=new Dictionary<Surface,Texture2D>();
    static readonly Dictionary<long,Material> materials=new Dictionary<long,Material>();
    const string Prefix="Field572/";

    static float Noise(int x,int y,int seed)
    {
        unchecked {
            uint n=(uint)(x*374761393+y*668265263+seed*69069);
            n=(n^(n>>13))*1274126177u;
            return ((n^(n>>16))&65535)/65535f;
        }
    }

    static Texture2D Tile(Surface s)
    {
        Texture2D tile;
        if(tiles.TryGetValue(s,out tile)) return tile;
        const int size=64;
        var pixels=new Color32[size*size];
        float tau=2*Mathf.PI/size;
        for(int y=0;y<size;y++) for(int x=0;x<size;x++) {
            float n=Noise(x,y,(int)s), k=.79f+.17f*n;
            switch(s) {
                case Surface.Steel: k=.84f+.1f*Noise(0,y,2)+.04f*n-(x%32==0?.12f:0); break;
                case Surface.Wood: k=.77f+.14f*Mathf.Sin(8*x*tau+1.8f*Mathf.Sin(y*tau))+.08f*n; break;
                case Surface.Concrete: k=.77f+.2f*n-(n<.035f?.26f:0); break;
                case Surface.Soil: k=.71f+.2f*n+.08f*Mathf.Cos(3*y*tau+Mathf.Sin(2*x*tau)); break;
                case Surface.Foliage: k=.72f+.14f*Mathf.Cos(4*(x+y)*tau)+.12f*n; break;
                case Surface.Fabric: k=.78f+.075f*Mathf.Cos(x*Mathf.PI)+.075f*Mathf.Cos(y*Mathf.PI)+.05f*n; break;
                case Surface.Rubber: k=.81f+.07f*n-((x+y)%16<2?.2f:0); break;
                case Surface.Stone: k=.78f+.16f*n+.055f*Mathf.Sin(3*x*tau+Mathf.Sin(y*tau)); break;
                case Surface.Skin: k=.87f+.085f*n+.025f*Mathf.Sin(4*y*tau); break;
                case Surface.Glass: k=.94f+.035f*Mathf.Cos((x+y)*tau); break;
            }
            byte grey=(byte)(Mathf.Clamp01(k)*255);
            pixels[y*size+x]=new Color32(grey,grey,grey,255);
        }
        tile=new Texture2D(size,size,TextureFormat.RGB24,true){name=Prefix+s,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        tile.SetPixels32(pixels); tile.Apply(true,true);
        tiles.Add(s,tile);
        return tile;
    }

    static Surface Kind(string n,Color c)
    {
        if(n.Contains("glass")||n.Contains("window")) return Surface.Glass;
        if(n.Contains("ground")||n.Contains("terrain")||n.Contains("sand")||n.Contains("road")) return Surface.Soil;
        if(n.Contains("leaf")||n.Contains("foliage")||n.Contains("grass")||n.Contains("crown")) return Surface.Foliage;
        if(n.Contains("trunk")||n.Contains("timber")||n.Contains("wood")||n.Contains("crate")||n.Contains("watchtower")||n.Contains("plank")) return Surface.Wood;
        if(n.Contains("tree")||n.Contains("pine")) return c.g>c.r ? Surface.Foliage:Surface.Wood;
        if(n.Contains("concrete")||n.Contains("wall")||n.Contains("foundation")) return Surface.Concrete;
        if(n.Contains("stone")||n.Contains("rock")||n.Contains("rubble")) return Surface.Stone;
        if(n.Contains("rubber")||n.Contains("tyre")||n.Contains("wheel")) return Surface.Rubber;
        if(n.Contains("head")||n.Contains("skin")||n.Contains("arm")) return Surface.Skin;
        if(n.Contains("zombie")||n.Contains("cloth")||n.Contains("torso")||n.Contains("leg")) return Surface.Fabric;
        return Surface.Steel;
    }

    public static void Apply(Renderer r)
    {
        if(!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.GetComponent<TextMesh>()) return;
        var slots=r.sharedMaterials;
        bool change=false;
        for(int i=0;i<slots.Length;i++) {
            var m=slots[i];
            if(!m || !m.shader || m.name.StartsWith(Prefix,StringComparison.Ordinal) ||
                (!m.HasProperty("_MainTex") && !m.HasProperty("_BaseMap"))) continue;
            // Sprite masks, bitmap fonts, particles, HUD and holograms carry data in their alpha.
            if(m.renderQueue>=2450 || m.shader.name.Contains("Unlit") || m.shader.name.Contains("Text")) continue;
            Color c=m.HasProperty("_Color") ? m.color : Color.white;
            string name=m.name+" "+r.name;
            Transform ancestor=r.transform.parent;
            for(int depth=0;ancestor && depth<3;depth++,ancestor=ancestor.parent) name+=" "+ancestor.name;
            var kind=Kind(name.ToLowerInvariant(),c);
            long key=((long)m.GetInstanceID()<<8)|(byte)kind;
            Material finish;
            if(!materials.TryGetValue(key,out finish) || !finish) {
                finish=new Material(m){name=Prefix+kind+" "+m.name,enableInstancing=true};
                var tile=Tile(kind);
                if(finish.HasProperty("_MainTex")) finish.SetTexture("_MainTex",tile);
                if(finish.HasProperty("_BaseMap")) finish.SetTexture("_BaseMap",tile);
                float gloss=kind==Surface.Glass?.88f:kind==Surface.Steel?.52f:kind==Surface.Rubber?.27f:.18f;
                if(finish.HasProperty("_Metallic")) finish.SetFloat("_Metallic",kind==Surface.Steel?.44f:0);
                if(finish.HasProperty("_Glossiness")) finish.SetFloat("_Glossiness",gloss);
                if(finish.HasProperty("_Smoothness")) finish.SetFloat("_Smoothness",gloss);
                materials[key]=finish;
            }
            slots[i]=finish;
            change=true;
        }
        if(change) r.sharedMaterials=slots;
    }

    public static void SurfaceRoot(GameObject root)
    {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)) Apply(r);
    }

    public static void Ground(GameObject root,bool desert) { SurfaceRoot(root); }

    public static void Attach(GameRoot root)
    {
        if(!root.GetComponent<FieldScene>()) root.gameObject.AddComponent<FieldScene>();
        if(!root.GetComponent<FieldCinematography>()) root.gameObject.AddComponent<FieldCinematography>();
    }
}

public sealed class FieldScene : MonoBehaviour
{
    static FieldScene instance;
    bool menuRateActive;
    int previousRate, previousVSync, menuLimit;

    void UpdateMenuRate()
    {
        if(!GameRoot.InMenu) { RestoreFrameRate(); return; }
        int limit=GameRoot.Instance.LoadingWorld?60:30;
        if(menuRateActive && menuLimit==limit) return;
        if(!menuRateActive) {
            previousRate=Application.targetFrameRate;
            previousVSync=QualitySettings.vSyncCount;
        }
        menuLimit=limit;
        if(previousVSync>0) {
            double refresh=Screen.currentResolution.refreshRateRatio.value;
            if(refresh>0) limit=Mathf.Clamp((int)(refresh/previousVSync+0.01),1,limit);
        } else if(previousRate>0) limit=Math.Min(limit,previousRate);
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=limit;
        menuRateActive=true;
    }

    void RestoreFrameRate()
    {
        if(!menuRateActive) return;
        Application.targetFrameRate=previousRate;
        QualitySettings.vSyncCount=previousVSync;
        menuRateActive=false;
    }

    void OnDisable() { RestoreFrameRate(); }
    readonly Queue<GameObject> dirty=new Queue<GameObject>();
    readonly HashSet<GameObject> queued=new HashSet<GameObject>();
    readonly Stack<Transform> newlyLoaded=new Stack<Transform>();
    public int Inspected { get; private set; }
    public static void Changed(UnityEngine.Object obj)
    {
        if(!instance || !obj) return;
        var go=obj as GameObject;
        if(!go && obj is Component component) go=component.gameObject;
        if(go && instance.queued.Add(go)) instance.dirty.Enqueue(go);
    }
    public static void Cloned(UnityEngine.Object obj)
    {
        if(!instance || !obj) return;
        if(obj is GameObject go) instance.newlyLoaded.Push(go.transform);
        else if(obj is Component component) instance.newlyLoaded.Push(component.transform);
    }
    void LoadScene(Scene scene,LoadSceneMode mode)
    {
        foreach(var root in scene.GetRootGameObjects()) newlyLoaded.Push(root.transform);
    }
    void Awake()
    {
        instance=this;
        SceneManager.sceneLoaded+=LoadScene;
        if(gameObject.scene.isLoaded) LoadScene(gameObject.scene,LoadSceneMode.Single);
    }
    void Start()
    {
        FieldPrinter.CommandLine(GetComponent<GameRoot>());
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-idle-save-check")>=0)
            gameObject.AddComponent<FieldIdleCheck>();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-field572-check")>=0)
            gameObject.AddComponent<FieldCheck>();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-forest-benchmark")>=0)
            gameObject.AddComponent<FieldBenchmark>();
    }
    void LateUpdate()
    {
        UpdateMenuRate();
        FieldGeometry.FlushBlasts();
        if(dirty.Count==0 && newlyLoaded.Count==0) return;
        var deadline=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/1200;
        for(int i=0;i<128 && System.Diagnostics.Stopwatch.GetTimestamp()<deadline;i++) {
            GameObject go;
            if(newlyLoaded.Count>0) {
                var t=newlyLoaded.Pop();
                if(!t) continue;
                for(int j=t.childCount-1;j>=0;j--) newlyLoaded.Push(t.GetChild(j));
                go=t.gameObject;
                if(queued.Contains(go)) continue;
            } else if(dirty.Count>0) {
                go=dirty.Dequeue(); queued.Remove(go);
            } else break;
            if(go && go.TryGetComponent<Renderer>(out var r)) {
                Inspected++;
                FieldSurfaces.Apply(r);
                if(r is MeshRenderer meshRenderer) FieldGeometry.ExistingSurface(meshRenderer);
            }
        }
    }
    void OnDestroy()
    {
        FieldLoad.Cancel(GetComponent<GameRoot>());
        SceneManager.sceneLoaded-=LoadScene;
        if(instance==this) {instance=null; FieldGeometry.ClearBlasts();}
    }
}
