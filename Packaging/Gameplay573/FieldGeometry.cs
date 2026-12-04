using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class FieldBounds : MonoBehaviour
{
    public Bounds local;
    public Buildable owner;
    public Matrix4x4 lastTransform;
    public Bounds world;
    public int testedView=-1;
    public bool visible;
    void OnDestroy() { if(!object.ReferenceEquals(owner,null)) FieldGeometry.Unregister(owner); }
}

public static class FieldGeometry
{
    static readonly Plane[] planes=new Plane[6];
    static readonly Dictionary<Buildable,FieldBounds> buildings=new Dictionary<Buildable,FieldBounds>();
    static readonly Dictionary<MeshFilter,Collider> surfaces=new Dictionary<MeshFilter,Collider>();
    static readonly List<MeshFilter> registered=new List<MeshFilter>();
    static int sweep;
    internal static Collider Surface(MeshFilter mesh)
    {
        Collider c;
        return mesh && surfaces.TryGetValue(mesh,out c)?c:null;
    }
    static void Register(MeshFilter mesh,Collider collider)
    {
        if(!surfaces.ContainsKey(mesh)) registered.Add(mesh);
        surfaces[mesh]=collider;
    }
    static BreakablePart Damageable(MeshFilter mesh)
    {
        var collider=Surface(mesh);
        if(!collider) return null;
        if(mesh.TryGetComponent<BreakablePart>(out var existing)) return existing;
        var part=mesh.gameObject.AddComponent<BreakablePart>();
        part.Init(mesh,collider);
        return part;
    }
    static Matrix4x4 viewProjection;
    static Camera currentCamera;
    static int viewRevision;
    static int frame=-1;
    public static void Unregister(Buildable b) { buildings.Remove(b); }
    public static float Visible(Vector3 facing,Vector3 towards,Buildable b)
    {
        if(WorldCuller.ZamorozhenVzglyad) return Vector3.Dot(facing,towards);
        if(frame!=Time.frameCount) {
            var camera=Camera.main;
            if(camera) {
                var matrix=camera.cullingMatrix;
                if(camera!=currentCamera || !matrix.Equals(viewProjection)) {
                    GeometryUtility.CalculateFrustumPlanes(matrix,planes);
                    viewProjection=matrix; viewRevision++;
                }
            }
            currentCamera=camera; frame=Time.frameCount;
        }
        if(!currentCamera || !b || !buildings.TryGetValue(b,out var bounds)) return 1;
        var model=b.transform.localToWorldMatrix;
        if(bounds.testedView<0 || !model.Equals(bounds.lastTransform)) {
            var local=bounds.local;
            var e=local.extents;
            var extents=Abs(model.MultiplyVector(Vector3.right*e.x))+
                Abs(model.MultiplyVector(Vector3.up*e.y))+Abs(model.MultiplyVector(Vector3.forward*e.z));
            bounds.world=new Bounds(model.MultiplyPoint3x4(local.center),2*extents+Vector3.one*2);
            bounds.lastTransform=model; bounds.testedView=-1;
        }
        if(bounds.testedView!=viewRevision) {
            bounds.visible=GeometryUtility.TestPlanesAABB(planes,bounds.world);
            bounds.testedView=viewRevision;
        }
        return bounds.visible?1:-1;
    }
    static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z)); }

    public static void Building(Buildable b,Transform visual)
    {
        var scale=visual.localScale;
        if(b.Building) visual.localScale=scale/.3f;
        var bounds=b.GetComponent<FieldBounds>() ?? b.gameObject.AddComponent<FieldBounds>();
        var all=new Bounds(Vector3.zero,Vector3.one*.1f);
        var inverse=b.transform.worldToLocalMatrix;
        var meshes=visual.GetComponentsInChildren<MeshFilter>(true);
        foreach(var f in meshes) {
            if(!f.sharedMesh) continue;
            var mb=f.sharedMesh.bounds;
            var toBuilding=inverse*f.transform.localToWorldMatrix;
            var e=mb.extents;
            var extent=Abs(toBuilding.MultiplyVector(Vector3.right*e.x))+Abs(toBuilding.MultiplyVector(Vector3.up*e.y))+Abs(toBuilding.MultiplyVector(Vector3.forward*e.z));
            all.Encapsulate(new Bounds(toBuilding.MultiplyPoint3x4(mb.center),2*extent));
        }
        bounds.local=all;
        bounds.owner=b; bounds.testedView=-1; buildings[b]=bounds;
        visual.localScale=scale;
        // Slab walls already own a persistent voxel mesh and collider. Door interaction has a separate trigger.
        if(meshes.Length==0 || VoxelWallDamage.Supports(b)) return;
        foreach(var col in b.GetComponents<Collider>()) {
            if(col.isTrigger || col is CharacterController) continue;
            col.enabled=false;
            Object.Destroy(col);
        }
        foreach(var f in meshes) AddHull(f);
    }

    public static void Scenery(GameObject root)
    {
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true)) AddHull(f);
        FieldSurfaces.SurfaceRoot(root);
    }

    public static void SceneryTransform(Transform root) { if(root) Scenery(root.gameObject); }

    // Map-editor objects, train fixtures and mod props are created outside Buildable.Create.
    // Adopt an existing physical surface without replacing its scripted interaction trigger.
    public static void ExistingSurface(MeshRenderer renderer)
    {
        if(!GameBootstrap.World || !renderer.transform.IsChildOf(GameBootstrap.World)) return;
        var f=renderer.GetComponent<MeshFilter>();
        var c=renderer.GetComponent<Collider>();
        if(!f || !f.sharedMesh || !c || !c.enabled || c.isTrigger || Surface(f)) return;
        if(c is CharacterController || f.GetComponentInParent<Buildable>() || f.GetComponentInParent<PlayerController>()
            || f.GetComponentInParent<Zombie>() || f.GetComponentInParent<Rigidbody>()) return;
        // Terrain has its own continuous heightfield, digging and navigation.
        if(renderer.bounds.size.sqrMagnitude>180*180 || renderer.gameObject.layer==2) return;
        if(c is MeshCollider || (c is BoxCollider && f.sharedMesh.name=="Cube")) {
            Register(f,c);
        } else AddHull(f);
    }

    public static void Prop(Component prop)
    {
        if(!prop) return;
        foreach(var c in prop.GetComponents<Collider>()) {
            if(c.isTrigger || c is CharacterController) continue;
            c.enabled=false;
            Object.Destroy(c);
        }
        Scenery(prop.gameObject);
        FieldMapCulling.InteractiveProp(prop.gameObject);
    }

    static void AddHull(MeshFilter f)
    {
        var mesh=f.sharedMesh;
        if(!mesh || mesh.name=="Field canopy" || !f.GetComponent<MeshRenderer>() || f.GetComponent<TextMesh>() || Surface(f)) return;
        foreach(var old in f.GetComponents<Collider>()) {
            if(old.isTrigger) continue;
            old.enabled=false;
            Object.Destroy(old);
        }
        // Destroy targets the old component, so the new collider can share the mesh transform.
        // This avoids inserting a child into the entire world hierarchy for every model part.
        var hull=f.gameObject;
        Collider c;
        if(mesh.name=="Cube") {
            var box=hull.AddComponent<BoxCollider>(); box.center=mesh.bounds.center; box.size=mesh.bounds.size; c=box;
        } else {
            var mc=hull.AddComponent<MeshCollider>();
            if(mc.sharedMesh!=mesh) mc.sharedMesh=mesh;
            if(hull.GetComponentInParent<Rigidbody>()) mc.convex=true;
            c=mc;
        }
        Register(f,c);
    }

    public static void Hit(RaycastHit hit)
    {
        if(!hit.collider) return;
        var p=Damageable(hit.collider.GetComponent<MeshFilter>());
        if(p) p.Carve(hit.point,.42f);
    }

    struct BlastJob { public MeshFilter mesh; public Vector3 point; public float radius; }
    static readonly Queue<BlastJob> pending=new Queue<BlastJob>();
    static readonly HashSet<MeshFilter> unique=new HashSet<MeshFilter>();
    static Collider[] nearby=new Collider[128];
    public static int PendingBlasts { get { return pending.Count; } }
    public static void ClearBlasts() { pending.Clear(); unique.Clear(); surfaces.Clear();registered.Clear();sweep=0; }
    public static void Blast(Vector3 point,float radius)
    {
        int count;
        // NonAlloc returns the buffer size on truncation. Never lose objects in a crowded blast.
        while((count=Physics.OverlapSphereNonAlloc(point,radius,nearby,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))==nearby.Length)
            System.Array.Resize(ref nearby,nearby.Length*2);
        for(int i=0;i<count;i++) {
            var p=nearby[i].GetComponent<MeshFilter>();
            nearby[i]=null;
            if(Surface(p) && unique.Add(p)) pending.Enqueue(new BlastJob{mesh=p,point=point,radius=radius});
        }
        unique.Clear();
    }
    public static void FlushBlasts()
    {
        for(int i=0;i<8 && registered.Count>0;i++) {
            if(sweep>=registered.Count) sweep=0;
            var mesh=registered[sweep];
            if(mesh){sweep++;continue;}
            surfaces.Remove(mesh);
            registered[sweep]=registered[registered.Count-1];
            registered.RemoveAt(registered.Count-1);
        }
        if(pending.Count==0) return;
        long until=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/1000;
        do {
            var job=pending.Dequeue();
            var part=Damageable(job.mesh);
            if(part) part.Carve(job.point,job.radius);
        } while(pending.Count>0 && System.Diagnostics.Stopwatch.GetTimestamp()<until);
    }
}

public sealed class BreakablePart : MonoBehaviour
{
    MeshFilter filter;
    Collider intact;
    Mesh original, damaged;
    MeshCollider collision;
    Vector3 cell,min;
    int nx,ny,nz,remaining;
    bool[] cells;
    static readonly Vector3Int[] directions={Vector3Int.right,Vector3Int.left,Vector3Int.up,Vector3Int.down,Vector3Int.forward,Vector3Int.back};
    static readonly int[,] corners={{1,3,7,5},{4,6,2,0},{2,6,7,3},{4,0,1,5},{5,7,6,4},{0,2,3,1}};

    public void Init(MeshFilter f,Collider col) { filter=f; original=f.sharedMesh; intact=col; }
    int Index(int x,int y,int z) { return x+nx*(y+ny*z); }
    bool Inside(int x,int y,int z)
    {
        return x>=0 && y>=0 && z>=0 && x<nx && y<ny && z<nz && cells[Index(x,y,z)];
    }

    void Rasterize()
    {
        var b=original.bounds;
        var s=Vector3.Scale(b.size,transform.lossyScale);
        nx=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(s.x)/.24f),1,16);
        ny=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(s.y)/.24f),1,16);
        nz=Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(s.z)/.24f),1,16);
        cell=new Vector3(b.size.x/nx,b.size.y/ny,b.size.z/nz); min=b.min;
        cells=new bool[nx*ny*nz];
        // For a closed mesh, intersections in each yz scanline alternate between entry and exit.
        // Use the mesh's own shape so gaps between branches and tower beams stay empty.
        bool box=original.name=="Cube";
        var verts=!box && original.isReadable ? original.vertices : null;
        var tris=verts!=null ? original.triangles:null;
        var crossings=new List<float>();
        for(int z=0;z<nz;z++) for(int y=0;y<ny;y++) {
            crossings.Clear();
            float py=min.y+(y+.501f)*cell.y, pz=min.z+(z+.503f)*cell.z;
            if(tris!=null) for(int j=0;j<tris.Length;j+=3) {
                var a=verts[tris[j]];var u=verts[tris[j+1]]-a;var v=verts[tris[j+2]]-a;
                float det=u.y*v.z-u.z*v.y;
                if(Mathf.Abs(det)<.0000001f) continue;
                float du=((py-a.y)*v.z-(pz-a.z)*v.y)/det;
                float dv=(u.y*(pz-a.z)-u.z*(py-a.y))/det;
                if(du>=0 && dv>=0 && du+dv<=1) crossings.Add(a.x+du*u.x+dv*v.x);
            }
            crossings.Sort();
            for(int x=0;x<nx;x++) {
                float px=min.x+(x+.5f)*cell.x;
                int n=0;
                foreach(float at in crossings) { if(at>px) break; n++; }
                bool occupied=box || (n%2==1);
                if(tris==null && !box) {
                    var start=transform.TransformPoint(new Vector3(b.min.x-b.size.x-1,py,pz));
                    var finish=transform.TransformPoint(new Vector3(px,py,pz));
                    var far=transform.TransformPoint(new Vector3(b.max.x+b.size.x+1,py,pz));
                    RaycastHit h;
                    occupied=intact.Raycast(new Ray(start,finish-start),out h,(finish-start).magnitude)
                        && intact.Raycast(new Ray(far,finish-far),out h,(finish-far).magnitude);
                }
                if(occupied) {cells[Index(x,y,z)]=true; remaining++;}
            }
        }
    }

    public void Carve(Vector3 point,float radius)
    {
        if(!intact || !filter) return;
        if(!filter.sharedMesh) return;
        var tree=GetComponentInParent<FieldTree>();
        if(tree && tree.Damage(filter,point,radius))return;
        var bounds=GetComponent<Renderer>().bounds;
        // Whole pieces inside a blast do not need a voxel lattice or a new collider mesh.
        if((bounds.center-point).magnitude+bounds.extents.magnitude<=radius) {
            intact.enabled=false;
            if(collision) collision.enabled=false;
            filter.sharedMesh=null;
            if(tree && tree.stem==filter){tree.RemoveTree();return;}
            FieldMapCulling.Damaged(transform);
            var m=GetComponent<Renderer>().sharedMaterial;
            var tint=m && m.HasProperty("_Color")?m.color:Color.gray;
            BuildingVoxelDebris.Burst(bounds.center,.5f,tint,3);
            return;
        }
        if(cells==null) Rasterize();
        int lost=0;
        Vector3 debris=Vector3.zero;
        float reach=radius+Vector3.Scale(cell,transform.lossyScale).magnitude*.25f;
        var toWorld=transform.localToWorldMatrix;
        float reachSquared=reach*reach;
        for(int z=0;z<nz;z++) for(int y=0;y<ny;y++) for(int x=0;x<nx;x++) {
            int i=Index(x,y,z); if(!cells[i]) continue;
            var world=toWorld.MultiplyPoint3x4(min+Vector3.Scale(new Vector3(x+.5f,y+.5f,z+.5f),cell));
            if((world-point).sqrMagnitude>reachSquared) continue;
            cells[i]=false; lost++; debris+=world;
        }
        if(lost==0) return;
        FieldMapCulling.Damaged(transform);
        remaining-=lost;
        var render=GetComponent<Renderer>();
        var mat=render.sharedMaterial;
        Color color=mat && mat.HasProperty("_Color")?mat.color:Color.gray;
        var pos=debris/lost;
        BuildingVoxelDebris.Burst(pos,.6f,color,Mathf.Clamp(lost,2,20));
        FieldFragments.Spawn("Voxel",pos,transform.rotation,Vector3.one*.18f,color,(pos-point).normalized*3+Vector3.up*2);
        intact.enabled=false;
        if(remaining==0) {
            if(collision) collision.enabled=false;
            // A culled renderer may later be re-enabled by the world manager. Empty the mesh too.
            filter.sharedMesh=null;
            if(tree && tree.stem==filter){tree.RemoveTree();return;}
            return;
        }
        Rebuild();
    }

    void Rebuild()
    {
        var verts=new List<Vector3>(); var indices=new List<int>(); var uv=new List<Vector2>();
        for(int z=0;z<nz;z++) for(int y=0;y<ny;y++) for(int x=0;x<nx;x++) {
            if(!Inside(x,y,z)) continue;
            for(int face=0;face<6;face++) {
                var d=directions[face];
                if(Inside(x+d.x,y+d.y,z+d.z)) continue;
                int first=verts.Count;
                for(int k=0;k<4;k++) {
                    int c=corners[face,k];
                    verts.Add(min+Vector3.Scale(new Vector3(x+(c&1),y+((c>>1)&1),z+((c>>2)&1)),cell));
                    uv.Add(new Vector2(k>=2?1:0,k==1||k==2?1:0));
                }
                indices.Add(first); indices.Add(first+1); indices.Add(first+2);
                indices.Add(first); indices.Add(first+2); indices.Add(first+3);
            }
        }
        if(!damaged) damaged=new Mesh{name="Damaged surface"};
        damaged.Clear(); damaged.SetVertices(verts); damaged.SetUVs(0,uv); damaged.SetTriangles(indices,0);
        damaged.RecalculateNormals(); damaged.RecalculateBounds();
        filter.sharedMesh=damaged;
        if(!collision) {
            collision=intact.gameObject.AddComponent<MeshCollider>();
            if(GetComponentInParent<Rigidbody>()) collision.convex=true;
        }
        collision.sharedMesh=null; collision.sharedMesh=damaged;
    }
    void OnDestroy() { if(damaged) Destroy(damaged); }
}

public static class FieldFragments
{
    static readonly Queue<GameObject> active=new Queue<GameObject>();
    public static void Spawn(string name,Vector3 p,Quaternion rotation,Vector3 size,Color color,Vector3 velocity)
    {
        while(active.Count>0 && !active.Peek()) active.Dequeue();
        if(active.Count>=160) Object.Destroy(active.Dequeue());
        var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name=name;
        piece.transform.SetParent(GameBootstrap.World,true);
        piece.transform.SetPositionAndRotation(p,rotation);
        piece.transform.localScale=size;
        piece.layer=2;
        GameBootstrap.SetColor(piece,color);
        FieldSurfaces.Apply(piece.GetComponent<Renderer>());
        var rb=piece.AddComponent<Rigidbody>();
        rb.mass=.25f; rb.linearVelocity=velocity; rb.angularVelocity=Random.insideUnitSphere*7;
        active.Enqueue(piece);
        Object.Destroy(piece,4.5f);
    }
}
