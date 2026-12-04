using System.Collections.Generic;
using UnityEngine;

public static class FieldViewFinish
{
    static readonly Dictionary<Vector3,Mesh> shapes=new Dictionary<Vector3,Mesh>();
    static readonly Dictionary<Color32,Material> finishes=new Dictionary<Color32,Material>();
    static Texture2D grain,brushed;
    // Build bevels in physical proportions, then transform back into the unit cube's local space.
    internal static Mesh Bevel(Vector3 size)
    {
        if(shapes.TryGetValue(size,out var cached)) return cached;
        var pos=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        float r=Mathf.Min(size.x,size.y,size.z)*.13f;
        if(r<=0)return null;
        var core=size*.5f-Vector3.one*r;
        for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2){
            int start=pos.Count,u=(axis+1)%3,v=(axis+2)%3;
            for(int y=0;y<4;y++)for(int x=0;x<4;x++){
                var p=Vector3.zero;p[axis]=sign*size[axis]*.5f;
                p[u]=x==0?-size[u]/2:x==1?-core[u]:x==2?core[u]:size[u]/2;
                p[v]=y==0?-size[v]/2:y==1?-core[v]:y==2?core[v]:size[v]/2;
                var center=new Vector3(Mathf.Clamp(p.x,-core.x,core.x),Mathf.Clamp(p.y,-core.y,core.y),Mathf.Clamp(p.z,-core.z,core.z));
                var normal=(p-center).normalized;var rounded=center+normal*r;
                pos.Add(new Vector3(rounded.x/size.x,rounded.y/size.y,rounded.z/size.z));
                normals.Add(Vector3.Scale(normal,size).normalized);uv.Add(new Vector2(p[u]/.18f,p[v]/.18f));
                if(x<3 && y<3){int a=start+y*4+x;indices.AddRange(sign>0?new[]{a,a+1,a+4,a+1,a+5,a+4}:new[]{a,a+4,a+1,a+1,a+4,a+5});}
            }
        }
        var mesh=new Mesh{name="Bevelled first-person part"};mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);mesh.RecalculateBounds();shapes[size]=mesh;return mesh;
    }
    public static void Apply(GameObject part,PrimitiveType type,Color tint)
    {
        if(type==PrimitiveType.Cube) {
            var mesh=Bevel(part.transform.localScale);if(mesh)part.GetComponent<MeshFilter>().sharedMesh=mesh;
        }
        var renderer=part.GetComponent<Renderer>();
        if(!renderer || !renderer.sharedMaterial)return;
        if(!finishes.TryGetValue(tint,out var finish)){
            bool wood=tint.r>tint.g*1.6f && tint.g>tint.b*1.5f;
            if(!brushed)brushed=FieldForest.Texture("FieldSteel.jpg");
            if(wood && !grain)grain=FieldForest.Texture("FieldWood.jpg");
            finish=new Material(renderer.sharedMaterial){name="Field572/View finish",mainTexture=wood?grain:brushed,enableInstancing=true};
            finish.color=wood?Color.Lerp(tint,new Color(.38f,.24f,.13f),.55f):tint;
            if(finish.HasProperty("_Metallic"))finish.SetFloat("_Metallic",wood?.02f:.48f);
            if(finish.HasProperty("_Glossiness"))finish.SetFloat("_Glossiness",wood?.30f:.47f);
            finishes[tint]=finish;
        }
        renderer.sharedMaterial=finish;
    }
}
