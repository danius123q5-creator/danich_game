using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class FieldPrinterJob : IDisposable
{
    struct Face {public int start;public float lo,hi;}
    struct Edge {public Vector3 a,b;}
    readonly Field3mf model;
    readonly Face[] bottom,top;
    readonly HashSet<int> crossing=new HashSet<int>();
    readonly List<Vector3> cutVertices=new List<Vector3>(),lineVertices=new List<Vector3>();
    readonly List<int> cutIndices=new List<int>(),lineIndices=new List<int>();
    readonly List<Edge> edges=new List<Edge>();readonly Vector3[] polygon=new Vector3[5];
    readonly Mesh whole,partial,lines;readonly GameObject root;
    readonly Bounds bounds;
    int started,finished;
    public FieldPrinterJob(Field3mf data,Transform bed,Material plastic,Material fresh){
        model=data;int count=data.triangles.Length/3;bottom=new Face[count];
        for(int i=0;i<count;i++) {
            float a=V(i*3).y,b=V(i*3+1).y,c=V(i*3+2).y;
            bottom[i]=new Face{start=i*3,lo=Mathf.Min(a,Mathf.Min(b,c)),hi=Mathf.Max(a,Mathf.Max(b,c))};
        }
        top=(Face[])bottom.Clone();Array.Sort(bottom,(a,b)=>a.lo.CompareTo(b.lo));Array.Sort(top,(a,b)=>a.hi.CompareTo(b.hi));
        int[] sorted=new int[data.triangles.Length];
        for(int i=0;i<count;i++)Array.Copy(data.triangles,top[i].start,sorted,i*3,3);
        root=new GameObject("Модель из 3MF");root.transform.SetParent(bed,false);root.transform.localPosition=Vector3.up*.02f;
        whole=Surface("Оболочка детали",plastic);whole.vertices=data.vertices;whole.triangles=sorted;whole.RecalculateNormals();whole.RecalculateBounds();bounds=whole.bounds;
        partial=Surface("Печатаемый слой",plastic);partial.MarkDynamic();lines=Surface("Свежий контур",fresh);lines.MarkDynamic();
    }
    Mesh Surface(string name,Material m){
        var go=new GameObject(name);go.layer=FieldPrinterModel.Layer;go.transform.SetParent(root.transform,false);
        var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=m;return mesh;
    }
    Vector3 V(int corner){return model.vertices[model.triangles[corner]];}
    void Range(int count){whole.SetSubMesh(0,new SubMeshDescriptor(0,count,MeshTopology.Triangles){bounds=bounds,vertexCount=model.vertices.Length},MeshUpdateFlags.DontRecalculateBounds);}
    public void Reset(){started=finished=0;crossing.Clear();edges.Clear();Range(0);partial.Clear();lines.Clear();}
    public void Slice(float y){
        while(started<bottom.Length && bottom[started].lo<=y)crossing.Add(bottom[started++].start);
        while(finished<top.Length && top[finished].hi<=y)crossing.Remove(top[finished++].start);
        Range(finished*3);cutVertices.Clear();cutIndices.Clear();lineVertices.Clear();lineIndices.Clear();edges.Clear();
        foreach(int tri in crossing){
            int n=0,hits=0;Vector3 first=default(Vector3),second=first,prev=V(tri+2);
            for(int i=0;i<3;i++){
                var cur=V(tri+i);
                if((prev.y<=y)!=(cur.y<=y)){
                    var edge=Vector3.LerpUnclamped(prev,cur,(y-prev.y)/(cur.y-prev.y));
                    polygon[n++]=edge;if(hits++==0)first=edge;else second=edge;
                }
                if(cur.y<=y)polygon[n++]=cur;
                prev=cur;
            }
            int p=cutVertices.Count;
            for(int i=0;i<n;i++)cutVertices.Add(polygon[i]);
            for(int i=2;i<n;i++){cutIndices.Add(p);cutIndices.Add(p+i-1);cutIndices.Add(p+i);}
            if(hits==2 && (second-first).sqrMagnitude>1e-12f){edges.Add(new Edge{a=first,b=second});lineIndices.Add(lineVertices.Count);lineVertices.Add(first);lineIndices.Add(lineVertices.Count);lineVertices.Add(second);}
        }
        partial.Clear();partial.SetVertices(cutVertices);partial.SetTriangles(cutIndices,0);partial.RecalculateNormals();
        lines.Clear();lines.SetVertices(lineVertices);lines.SetIndices(lineIndices.ToArray(),MeshTopology.Lines,0);
    }
    public Vector3 Nozzle(float phase){
        if(edges.Count==0)return Vector3.zero;
        float f=Mathf.Clamp01(phase)*Mathf.Max(1,edges.Count);int index=Mathf.Min(edges.Count-1,(int)f);
        return Vector3.Lerp(edges[index].a,edges[index].b,f-index);
    }
    public void Complete(){Range(model.triangles.Length);partial.Clear();lines.Clear();}
    public void Dispose(){UnityEngine.Object.Destroy(root);UnityEngine.Object.Destroy(whole);UnityEngine.Object.Destroy(partial);UnityEngine.Object.Destroy(lines);}
}
