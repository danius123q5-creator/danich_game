using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class FieldForest
{
    sealed class Geometry
    {
        public readonly List<Vector3> p=new List<Vector3>();
        public readonly List<Vector2> uv=new List<Vector2>();
        public readonly List<int> triangles=new List<int>();
        public Mesh Finish(string name)
        {
            var m=new Mesh{name=name};m.SetVertices(p);m.SetUVs(0,uv);m.SetTriangles(triangles,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        public void Limb(Vector3 start,Vector3 end,float r0,float r1)
        {
            var axis=(end-start).normalized;
            var side=Vector3.Cross(axis,Mathf.Abs(axis.y)>.8f?Vector3.right:Vector3.up).normalized;
            var up=Vector3.Cross(axis,side);
            int index=p.Count;
            for(int k=0;k<=7;k++){
                float angle=k*2*Mathf.PI/7;var radial=side*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                p.Add(start+r0*radial);p.Add(end+r1*radial);
                uv.Add(new Vector2(k/7f,0));uv.Add(new Vector2(k/7f,(end-start).magnitude/3));
                if(k<7){int i=index+2*k;triangles.AddRange(new[]{i,i+2,i+1,i+1,i+2,i+3});}
            }
        }
        public void Spray(Vector3 stem,Vector3 tip,Vector3 side)
        {
            int i=p.Count;
            p.Add(stem-side);p.Add(stem+side);p.Add(tip-side);p.Add(tip+side);
            uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});
            triangles.AddRange(new[]{i,i+2,i+1,i+1,i+2,i+3});
        }
    }
    sealed class TreeForm {public Mesh wood,foliage;}
    static readonly TreeForm[] forms=new TreeForm[10];
    static Material wood,pine,leaves;
    static Texture2D ground;
    public static Texture2D Texture(string file)
    {
        using(var stream=typeof(FieldForest).Assembly.GetManifestResourceStream(file))
        using(var reader=new BinaryReader(stream)){
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true){name=file,anisoLevel=4,filterMode=FilterMode.Trilinear};
            t.LoadImage(reader.ReadBytes((int)stream.Length),true);
            return t;
        }
    }
    static Material Finish(string name,string file,bool cutout)
    {
        var shader=Shader.Find(cutout?"Sprites/Default":"Standard");
        var m=new Material(shader?shader:GameBootstrap.LineShader()){name="Field572/"+name,enableInstancing=true};
        m.mainTexture=Texture(file);
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.2f);
        if(cutout){
            m.renderQueue=2950;
        }
        return m;
    }
    public static void LightFoliage(float night)
    {
        if(!pine)return;
        var shade=DayNight.Thermal?new Color(.31f,.48f,.36f):Color.Lerp(new Color(1,.99f,.94f),new Color(.12f,.17f,.28f),night);
        pine.color=shade;leaves.color=shade;
    }
    static TreeForm Make(int variant,bool spruce)
    {
        var stem=new Geometry();var twigs=new Geometry();
        var rand=new System.Random(901+variant*17+(spruce?87:0));
        float height=(spruce?7.8f:6.5f)+variant*.27f;
        var top=new Vector3(.19f,height,-.13f);
        stem.Limb(Vector3.zero,top,.21f,.025f);
        int rings=spruce?9:6;
        for(int ring=0;ring<rings;ring++) {
            float t=ring/(float)rings;float level=spruce?.17f+.78f*t:.25f+.62f*t;
            int count=spruce?8:7;
            for(int j=0;j<count;j++){
                float angle=(j/(float)count)*2*Mathf.PI+ring*2.40f+(float)rand.NextDouble()*.35f;
                var reach=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var side=new Vector3(-reach.z,0,reach.x);
                float width=(spruce?2.1f*(1-t)+.3f:1.25f+Mathf.Sin(t*Mathf.PI)*1.25f)*(.84f+.3f*(float)rand.NextDouble());
                var basePoint=top*level;
                var end=basePoint+reach*width+Vector3.up*(spruce?-.1f:.9f);
                stem.Limb(basePoint,Vector3.Lerp(basePoint,end,.81f),.056f,.011f);
                var foliageStart=Vector3.Lerp(basePoint,end,.16f);
                var tip=end+reach*(spruce?.45f:.7f)+Vector3.up*(spruce?.24f:.95f);
                twigs.Spray(foliageStart,tip,side*(spruce?.80f:1.12f));
                twigs.Spray(foliageStart+Vector3.up*.09f,tip+Vector3.up*.30f,(side*.55f+Vector3.up*.65f)*(spruce?.92f:1.1f));
            }
        }
        return new TreeForm{wood=stem.Finish("Trunk and branches"),foliage=twigs.Finish("Field canopy")};
    }
    static void Place(Transform root,Mesh mesh,Material material,float size)
    {
        var go=new GameObject(mesh.name);go.transform.SetParent(root,false);go.transform.localScale=Vector3.one*size;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    public static void Forest(GameObject root,int seed,float scale){Build(root,seed,scale,seed%5==1 || seed%5==3);}
    public static void Conifer(GameObject root,int seed,float scale){Build(root,seed,scale,true);}
    static void Build(GameObject root,int seed,float scale,bool spruce)
    {
        if(!wood){wood=Finish("Bark","FieldBark.jpg",false);pine=Finish("Spruce","FieldSpruce.png",true);leaves=Finish("Leaves","FieldLeaves.png",true);}
        int variant=Mathf.Abs(seed%5),key=(spruce?5:0)+variant;
        var form=forms[key]??(forms[key]=Make(variant,spruce));
        Place(root.transform,form.wood,wood,scale);Place(root.transform,form.foliage,spruce?pine:leaves,scale);
    }
    public static void Ground(GameObject terrain)
    {
        var material=terrain.GetComponent<Renderer>().material;
        if(!ground)ground=Texture("FieldGround.jpg");
        material.name="Field572/Map ground";
        var tint=GameBootstrap.Cur.floor;
        int map=GameBootstrap.MapVariant;
        Color color=(map==0 || map==1)?new Color(.84f,.89f,.71f):Color.Lerp(Color.white,tint,.35f);
        // The baked soil includes colour. For snow and pale sand use its luminance as detail instead.
        if(map==4 || map==3 || map==5){
            material.mainTexture=Texture2D.whiteTexture;
            material.color=Color.Lerp(tint,Color.white,map==4?.52f:.20f);
            if(material.HasProperty("_DetailAlbedoMap")){material.SetTexture("_DetailAlbedoMap",ground);material.SetTextureScale("_DetailAlbedoMap",Vector2.one*84);material.EnableKeyword("_DETAIL_MULX2");}
        }else{
            if(!floorColor)floorColor=Texture("FieldMeadow.jpg");
            material.mainTexture=floorColor;material.mainTextureScale=Vector2.one;material.color=color;
            if(material.HasProperty("_DetailAlbedoMap")){material.SetTexture("_DetailAlbedoMap",ground);material.SetTextureScale("_DetailAlbedoMap",Vector2.one*74);material.EnableKeyword("_DETAIL_MULX2");}
        }
        if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.12f);
    }
    static Texture2D floorColor;
    static Texture2D waterTile,gravel;
    public static void Water(GameObject go)
    {
        var material=go.GetComponent<Renderer>().material;
        if(!waterTile)waterTile=Texture("FieldWater.jpg");
        material.name="Field572/Rippling water";material.mainTexture=waterTile;
        var size=go.GetComponent<Renderer>().bounds.size;
        material.mainTextureScale=new Vector2(size.x/8,size.z/8);
        material.color=new Color(.83f,.93f,.97f);
        if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",.82f);
    }
    public static void Road(GameObject go)
    {
        if(!gravel)gravel=Texture("FieldGravel.jpg");
        var mesh=go.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;
        var uv=new Vector2[v.Length];for(int i=0;i<v.Length;i++)uv[i]=new Vector2(v[i].x,v[i].z)*.38f;
        mesh.uv=uv;
        var mat=go.GetComponent<Renderer>().sharedMaterial;
        mat.name="Field572/Gravel road";mat.mainTexture=gravel;
    }
    public static void Air()
    {
        if(!RenderSettings.fog) {
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogColor=new Color(.67f,.73f,.75f);
            RenderSettings.fogDensity=.0017f;RenderSettings.fog=true;
        }
    }
}
