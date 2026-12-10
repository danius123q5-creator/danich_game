using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    static readonly Color MachineryYellow = new Color(.90f,.54f,.085f);
    static readonly Color MachineryEdge = new Color(.61f,.32f,.048f);
    static readonly Color Iron = new Color(.16f,.18f,.19f);
    static readonly Color DarkIron = new Color(.085f,.092f,.10f);
    static readonly Color BareSteel = new Color(.43f,.43f,.41f);

    static Transform Pivot(Transform parent,string name,Vector3 position) {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=position;return t;
    }

    // Extrude a convex side silhouette. Independent face vertices keep the edges
    // of the casting sharp and provide UVs for the game's painted-metal material.
    static GameObject CastProfile(Transform parent,string name,Vector2[] zy,float width,Color color) {
        var verts=new List<Vector3>(); var uv=new List<Vector2>(); var tris=new List<int>();
        void Face(Vector3 a,Vector3 b,Vector3 c) {
            int i=verts.Count;
            verts.Add(a);verts.Add(b);verts.Add(c);
            tris.Add(i);tris.Add(i+1);tris.Add(i+2);
            foreach(var p in new[]{a,b,c})uv.Add(new Vector2(p.z+p.x,p.y));
        }
        Vector3 V(int i,float side)=>new Vector3(side*width*.5f,zy[i].y,zy[i].x);
        for(int i=1;i<zy.Length-1;i++){Face(V(0,1),V(i,1),V(i+1,1));Face(V(0,-1),V(i+1,-1),V(i,-1));}
        for(int i=0;i<zy.Length;i++){int j=(i+1)%zy.Length;Face(V(i,1),V(i,-1),V(j,-1));Face(V(i,1),V(j,-1),V(j,1));}
        var mesh=new Mesh{name=name};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        var go=Prim(PrimitiveType.Cube,parent,Vector3.zero,Vector3.one,color);
        go.name=name;go.GetComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MapGeneratedMesh>();
        return go;
    }

    public static GameObject BuildOilDerrick(int level)
    {
        var model=new GameObject("OilDerrickModel");var t=model.transform;
        var drive=model.AddComponent<PumpjackDrive>();
        void Box(Transform p,Vector3 pos,Vector3 size,Color c)=>Prim(PrimitiveType.Cube,p,pos,size,c);
        void Axle(Transform p,Vector3 pos,float diameter,float width,Color c)
            =>Prim(PrimitiveType.Cylinder,p,pos,new Vector3(diameter,width*.5f,diameter),c,new Vector3(0,0,90));
        Box(t,new Vector3(0,.15f,0),new Vector3(2.5f,.3f,5.25f),new Color(.44f,.42f,.38f));
        foreach(float side in new[]{-.87f,.87f}) {
            Box(t,new Vector3(side,.36f,0),new Vector3(.16f,.16f,4.95f),Iron);
            var peak=new Vector3(side*.43f,2.95f,.05f);
            var front=new Vector3(side,.44f,1.05f);var back=new Vector3(side,.44f,-.89f);
            Beam(t,front,peak,.19f,MachineryYellow); Beam(t,back,peak,.19f,MachineryYellow);
            Beam(t,Vector3.Lerp(front,peak,.43f),Vector3.Lerp(back,peak,.43f),.10f,MachineryEdge);
        }
        Box(t,new Vector3(0,.72f,-1.62f),new Vector3(1.34f,.78f,1.42f),Iron);
        Box(t,new Vector3(0,1.09f,-1.62f),new Vector3(1.42f,.12f,1.50f),MachineryEdge);
        drive.beam=Pivot(t,"Beam",new Vector3(0,2.95f,.05f));
        foreach(float y in new[]{-.115f,.115f})
            Box(drive.beam,new Vector3(0,y,.10f),new Vector3(.43f,.085f,4.03f),MachineryYellow);
        Box(drive.beam,new Vector3(0,0,.10f),new Vector3(.22f,.24f,4.02f),MachineryYellow);
        Axle(t,drive.beam.localPosition,.36f,1.0f,Iron);
        CastProfile(drive.beam,"Curved horsehead",new[]{new Vector2(1.84f,.30f),new Vector2(1.99f,.49f),
            new Vector2(2.19f,.42f),new Vector2(2.35f,.17f),new Vector2(2.44f,-.16f),
            new Vector2(2.43f,-.50f),new Vector2(2.31f,-.87f),new Vector2(2.08f,-.73f),new Vector2(1.84f,-.13f)},.48f,MachineryYellow);
        foreach(float x in new[]{-.27f,.27f}) {
            Axle(drive.beam,new Vector3(x,.08f,2.0f),.12f,.045f,DarkIron);
            Axle(drive.beam,new Vector3(x,-.48f,2.23f),.10f,.045f,DarkIron);
        }
        drive.crank=Pivot(t,"Counterweight shaft",new Vector3(0,1.22f,-1.61f));
        Axle(t,drive.crank.localPosition,.24f,1.8f,Iron);
        for(int i=0;i<2;i++) {
            float x=i==0?-.79f:.79f;
            Axle(drive.crank,new Vector3(x,-.22f,0),.74f,.20f,MachineryEdge);
            Box(drive.crank,new Vector3(x,.08f,0),new Vector3(.20f,.75f,.19f),MachineryYellow);
            drive.pins[i]=Pivot(drive.crank,"Crank pin",new Vector3(x,.40f,0));
            Axle(drive.pins[i],Vector3.zero,.17f,.25f,BareSteel);
            drive.eyes[i]=Pivot(drive.beam,"Tail bearing",new Vector3(x,0,-1.65f));
            Axle(drive.eyes[i],Vector3.zero,.20f,.21f,Iron);
            drive.links[i]=Prim(PrimitiveType.Cube,t,Vector3.zero,Vector3.one,MachineryEdge).transform;
        }
        drive.rod=Pivot(t,"Polished rod",Vector3.zero);
        Prim(PrimitiveType.Cylinder,drive.rod,new Vector3(0,-.55f,0),new Vector3(.053f,.64f,.053f),BareSteel);
        Box(drive.rod,Vector3.zero,new Vector3(.40f,.095f,.13f),Iron);
        for(int i=0;i<2;i++)drive.cables[i]=Prim(PrimitiveType.Cube,t,Vector3.zero,Vector3.one,DarkIron).transform;
        Prim(PrimitiveType.Cylinder,t,new Vector3(0,.57f,2.34f),new Vector3(.36f,.33f,.36f),DarkIron);
        Prim(PrimitiveType.Cylinder,t,new Vector3(0,.87f,2.34f),new Vector3(.47f,.055f,.47f),MachineryEdge);
        for(int i=0;i<4;i++) {
            float z=-2.3f+i*1.35f;
            Beam(t,new Vector3(1.13f,.32f,z),new Vector3(1.13f,.92f,z),.055f,MachineryEdge);
        }
        for(int i=0;i<2;i++)Beam(t,new Vector3(1.13f,.65f+i*.27f,-2.3f),new Vector3(1.13f,.65f+i*.27f,1.75f),.045f,MachineryYellow);
        drive.Pose(.4f);
        return model;
    }

    public static GameObject BuildGenerator(int level)
    {
        var model=new GameObject("GeneratorModel"); var t=model.transform;
        void Box(string name,Vector3 pos,Vector3 size,Color c,float pitch=0) {
            Prim(PrimitiveType.Cube,t,pos,size,c,new Vector3(pitch,0,0)).name=name;
        }
        void Drum(Vector3 p,float diameter,float length,Color color,bool alongX=false) {
            Prim(PrimitiveType.Cylinder,t,p,new Vector3(diameter,length*.5f,diameter),color,
                alongX?new Vector3(0,0,90):Vector3.zero);
        }
        Box("Skid",new Vector3(0,.14f,0),new Vector3(2.54f,.23f,1.62f),DarkIron);
        foreach(float x in new[]{-1f,1f})foreach(float z in new[]{-.58f,.58f})
            Box("Mount",new Vector3(x,.26f,z),new Vector3(.26f,.19f,.23f),BareSteel);
        Box("Enclosure",new Vector3(0,.78f,0),new Vector3(2.35f,.94f,1.38f),MachineryYellow);
        Box("Service roof",new Vector3(0,1.28f,0),new Vector3(2.22f,.10f,1.31f),MachineryEdge);
        foreach(float side in new[]{-1f,1f}) {
            float z=side*.71f;
            Box("Access door",new Vector3(0,.82f,z),new Vector3(1.06f,.76f,.038f),MachineryYellow);
            Box("Latch",new Vector3(-.44f,.81f,z+side*.032f),new Vector3(.045f,.17f,.065f),DarkIron);
            for(int end=-1;end<=1;end+=2){
                float x=end*.86f;
                Box("Air intake",new Vector3(x,.82f,z),new Vector3(.55f,.81f,.065f),DarkIron);
                for(int j=0;j<6;j++)Box("Intake louvre",new Vector3(x,.52f+j*.11f,z+side*.058f),new Vector3(.46f,.052f,.10f),Iron,-side*18f);
            }
            // Two overlapping tapered castings form the sharp lightning mark on both doors.
            var badge=Pivot(t,"Power emblem",new Vector3(.06f,.84f,z+side*.026f));
            badge.localRotation=Quaternion.Euler(0,side*90f,0);
            CastProfile(badge,"Bolt upper",new[]{new Vector2(-.008f,.25f),new Vector2(.12f,.25f),new Vector2(.008f,-.025f),new Vector2(-.12f,-.025f)},.015f,DarkIron);
            CastProfile(badge,"Bolt lower",new[]{new Vector2(-.012f,.026f),new Vector2(.115f,.026f),new Vector2(-.12f,-.25f)},.02f,DarkIron);
        }
        Box("Electrical junction box",new Vector3(-1.22f,.63f,-.27f),new Vector3(.19f,.51f,.42f),BareSteel);
        for(int i=0;i<2;i++) {
            float z=-.40f+i*.2f;
            Beam(t,new Vector3(-1.24f,.39f,z),new Vector3(-1.24f,.19f,z),.058f,DarkIron);
        }
        for(int i=0;i<2;i++)Box("Silencer support",new Vector3(-.36f+i*.65f,1.39f,.04f),new Vector3(.11f,.22f,.19f),Iron);
        Drum(new Vector3(0,1.56f,.04f),.35f,1.2f,Iron,true);
        foreach(float x in new[]{-.50f,.49f})Drum(new Vector3(x,1.56f,.04f),.38f,.06f,BareSteel,true);
        var exhaust=PowerGenerator.Exhaust;
        Drum(new Vector3(exhaust.x,1.88f,exhaust.z),.22f,.60f,Iron);
        Drum(new Vector3(exhaust.x,2.16f,exhaust.z),.27f,.065f,BareSteel);
        Drum(new Vector3(exhaust.x,2.194f,exhaust.z),.17f,.012f,DarkIron);
        return model;
    }
}
