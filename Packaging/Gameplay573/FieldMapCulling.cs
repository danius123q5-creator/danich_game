using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// One scheduler per map. Colliders, triggers and gameplay scripts never change LOD.
public sealed class FieldMapCulling : MonoBehaviour
{
    sealed class Item
    {
        public GameObject root;
        public Renderer[] parts;
        public string kind;
        public Bounds bounds;
        public Matrix4x4 matrix;
        public bool detailedOnly, dirty=true, hidden;
        public Transform card;
    }

    static FieldMapCulling current;
    readonly List<Item> items=new List<Item>();
    readonly Dictionary<GameObject,Item> roots=new Dictionary<GameObject,Item>();
    readonly Dictionary<string,Material> pictures=new Dictionary<string,Material>();
    readonly Plane[] planes=new Plane[6];
    Camera capture;
    Mesh quad;
    int cursor, lastCapture=-1;
    float nextCycle;

    static void Register(GameObject root,string kind,bool detailedOnly=false)
    {
        if(!root || !GameBootstrap.World || !root.transform.IsChildOf(GameBootstrap.World)) return;
        if(!current || current.transform!=GameBootstrap.World)
            current=GameBootstrap.World.gameObject.AddComponent<FieldMapCulling>();
        if(current.roots.ContainsKey(root)) return;
        var parts=root.GetComponentsInChildren<MeshRenderer>(true);
        if(parts.Length==0) return;
        var item=new Item {root=root,parts=parts,kind=kind,detailedOnly=detailedOnly};
        current.items.Add(item);
        current.roots.Add(root,item);
    }

    public static void Tree(GameObject root,int seed,int style) { FieldTree.Attach(root);Register(root,"tree/"+style+"/"+(seed%5)); }
    public static void Children(Transform group)
    {
        if(group) foreach(Transform child in group) Register(child.gameObject,child.name);
    }
    public static void Decoration(GameObject root)
    {
        if(!root) return;
        var mesh=root.GetComponent<MeshFilter>();
        var renderer=root.GetComponent<MeshRenderer>();
        // Repeated posts, crates and other single-mesh landmarks share their snapshot.
        string key=mesh && mesh.sharedMesh && renderer && renderer.sharedMaterial && root.GetComponentsInChildren<MeshRenderer>(true).Length==1
            ? root.name+"/"+mesh.sharedMesh.GetInstanceID()+"/"+renderer.sharedMaterial.GetInstanceID()+"/"+root.transform.lossyScale.ToString("F3")
            : root.name+"/"+root.GetInstanceID();
        Register(root,key);
    }
    public static void InteractiveProp(GameObject root)
    {
        Item existing;
        if(current && current.roots.TryGetValue(root,out existing)) {
            existing.parts=root.GetComponentsInChildren<MeshRenderer>(true);
            existing.dirty=true;
            foreach(var part in existing.parts) part.forceRenderingOff=existing.hidden;
        } else Register(root,null,true);
    }
    public static void Surface(GameObject root) { Register(root,null,true); }
    public static void Damaged(Transform part)
    {
        if(!current) return;
        for(var t=part;t && t!=current.transform;t=t.parent) {
            Item item;
            if(!current.roots.TryGetValue(t.gameObject,out item)) continue;
            item.detailedOnly=true; item.dirty=true;
            if(item.card)item.card.gameObject.SetActive(false);
            return;
        }
    }

    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam || (!GameRoot.IsPlaying && !FieldLoad.Active) || items.Count==0) return;
        if(cursor==0 && Time.unscaledTime<nextCycle) return;
        if(cursor==0) nextCycle=Time.unscaledTime+.10f;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        var eye=cam.transform.position;
        float radius=CullingSettings.Radius;
        bool enabledCulling=CullingSettings.Enabled;
        int budget=Mathf.Max(160,(items.Count+5)/6);
        while(cursor<items.Count && budget-->0) {
            var item=items[cursor];
            if(!item.root) {
                if(item.card) Destroy(item.card.gameObject);
                roots.Remove(item.root);
                items[cursor]=items[items.Count-1];items.RemoveAt(items.Count-1);
                continue;
            }
            cursor++;
            Evaluate(item,cam,eye,radius,enabledCulling);
        }
        if(cursor>=items.Count) cursor=0;
    }

    void Evaluate(Item item,Camera cam,Vector3 eye,float radius,bool enabledCulling)
    {
        var matrix=item.root.transform.localToWorldMatrix;
        if(item.dirty || !matrix.Equals(item.matrix)) {
            bool first=true;
            foreach(var r in item.parts) if(r && r.enabled && r.gameObject.activeInHierarchy) {
                var world=WorldBounds(r);
                if(first){item.bounds=world;first=false;} else item.bounds.Encapsulate(world);
            }
            item.matrix=matrix;item.dirty=false;
        }
        var bounds=item.bounds;
        bool visible=item.root.activeInHierarchy && (!enabledCulling || (bounds.SqrDistance(eye)<=radius*radius && GeometryUtility.TestPlanesAABB(planes,bounds)));
        // Ground panels and spanning architecture keep their actual footprint and openings.
        bool sprite=visible && enabledCulling && !item.detailedOnly && bounds.size.y>.08f &&
            bounds.extents.magnitude<15 && bounds.size.y>Mathf.Max(bounds.size.x,bounds.size.z)*.10f &&
            (eye-bounds.center).sqrMagnitude>=65f*65f;
        if(sprite && !item.card) {
            Material picture;
            if(!pictures.TryGetValue(item.kind,out picture) && lastCapture!=Time.frameCount) {
                lastCapture=Time.frameCount;
                picture=Capture(item);
                pictures[item.kind]=picture;
            }
            if(picture) item.card=CreateCard(item,picture);
            else sprite=false;
        }
        if(item.card) {
            if(item.card.gameObject.activeSelf!=sprite) item.card.gameObject.SetActive(sprite);
            if(sprite) {
                item.card.SetPositionAndRotation(bounds.center,cam.transform.rotation);
                float size=2.16f*bounds.extents.magnitude;
                item.card.localScale=Vector3.one*size;
            }
        }
        bool hidden=!visible || sprite;
        if(hidden==item.hidden) return;
        foreach(var part in item.parts) if(part) part.forceRenderingOff=hidden;
        item.hidden=hidden;
    }

    internal static Bounds WorldBounds(Renderer renderer)
    {
        // Hidden renderers can retain a prior frame's world bounds after their owner moves.
        var local=renderer.localBounds;
        var matrix=renderer.transform.localToWorldMatrix;
        var e=local.extents;
        var extent=new Vector3(
            Mathf.Abs(matrix.m00)*e.x+Mathf.Abs(matrix.m01)*e.y+Mathf.Abs(matrix.m02)*e.z,
            Mathf.Abs(matrix.m10)*e.x+Mathf.Abs(matrix.m11)*e.y+Mathf.Abs(matrix.m12)*e.z,
            Mathf.Abs(matrix.m20)*e.x+Mathf.Abs(matrix.m21)*e.y+Mathf.Abs(matrix.m22)*e.z);
        return new Bounds(matrix.MultiplyPoint3x4(local.center),extent*2);
    }

    Transform CreateCard(Item item,Material material)
    {
        if(!quad) {
            quad=new Mesh {name="Scenery sprite quad"};
            quad.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
            quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            quad.colors32=new[]{(Color32)Color.white,(Color32)Color.white,(Color32)Color.white,(Color32)Color.white};
            quad.triangles=new[]{0,2,1,0,3,2};quad.RecalculateBounds();
        }
        var card=new GameObject("Map sprite "+item.root.name);
        card.transform.SetParent(transform,false);
        card.AddComponent<MeshFilter>().sharedMesh=quad;
        var renderer=card.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        return card.transform;
    }

    Material Capture(Item item)
    {
        var shader=Shader.Find("Sprites/Default");
        if(!shader) return null;
        if(!capture) {
            var go=new GameObject("ArtCapture map sprites");
            go.transform.SetParent(transform,false);capture=go.AddComponent<Camera>();capture.enabled=false;
            capture.orthographic=true;capture.aspect=1;capture.useOcclusionCulling=false;capture.allowHDR=false;capture.allowMSAA=false;
            capture.clearFlags=CameraClearFlags.SolidColor;capture.backgroundColor=Color.clear;capture.cullingMask=1<<Impostors.SnapLayer;
        }
        float extent=Mathf.Max(.01f,item.bounds.extents.magnitude);
        var dir=new Vector3(.4f,.15f,1).normalized;
        capture.transform.position=item.bounds.center+dir*(extent*3+1);
        capture.transform.LookAt(item.bounds.center);capture.orthographicSize=extent*1.08f;
        capture.nearClipPlane=.01f;capture.farClipPlane=extent*5+2;
        var texture=new RenderTexture(64,64,16,RenderTextureFormat.ARGB32){name="Map sprite "+item.kind,wrapMode=TextureWrapMode.Clamp};
        var layers=new int[item.parts.Length];
        var suppressed=new bool[item.parts.Length];
        var previous=RenderTexture.active;
        try {
            for(int i=0;i<item.parts.Length;i++) {
                var part=item.parts[i];if(!part)continue;
                layers[i]=part.gameObject.layer;suppressed[i]=part.forceRenderingOff;
                part.gameObject.layer=Impostors.SnapLayer;part.forceRenderingOff=false;
            }
            capture.targetTexture=texture;capture.Render();
            return new Material(shader){name="Map sprite "+item.kind,mainTexture=texture};
        } catch(System.Exception e) {
            Destroy(texture);
            Debug.LogWarning("Map sprite unavailable: "+e.Message);
            return null;
        } finally {
            capture.targetTexture=null;RenderTexture.active=previous;
            for(int i=item.parts.Length-1;i>=0;i--) if(item.parts[i]) {
                item.parts[i].gameObject.layer=layers[i];item.parts[i].forceRenderingOff=suppressed[i];
            }
        }
    }

    void OnDestroy()
    {
        if(current==this) current=null;
        foreach(var picture in pictures.Values) if(picture) {Destroy(picture.mainTexture);Destroy(picture);}
        if(quad) Destroy(quad);
    }
}
