using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class FieldPrinterModel
{
    public sealed class Node{
        public Transform root;
        public List<Transform> pieces=new List<Transform>();
        public List<Vector3> rest=new List<Vector3>(),spread=new List<Vector3>();
        public float amount;
        public void Explode(float value){
            amount=value;for(int i=0;i<pieces.Count;i++)pieces[i].localPosition=rest[i]+spread[i]*value;
        }
    }
    public readonly Node[] nodes=new Node[5];
    public Transform body,bed,head,card,door,fan;
    public Vector3 port=new Vector3(-1.10f,3.60f,-1.57f);
    public Vector3 looseCard=new Vector3(-2.19f,.09f,-2.00f);
    public readonly List<Material> materials=new List<Material>();
    static Texture2D steelGrain,woodGrain;
    Material graphite,black,metal,teal,brass,glass,white,wood,blue;
    public const int Layer=28;
    public Material Mat(string name,Color c,float gloss=.32f,float metallic=0){
        var shader=Shader.Find("Standard")??GameBootstrap.LineShader();
        var m=new Material(shader){name=name,color=c};
        if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",gloss);
        if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);
        materials.Add(m);return m;
    }
    static Transform Group(Transform parent,string name,Vector3 pos){
        var go=new GameObject(name);go.layer=Layer;go.transform.SetParent(parent,false);go.transform.localPosition=pos;return go.transform;
    }
    Transform Part(Transform parent,string name,PrimitiveType shape,Vector3 pos,Vector3 scale,Material mat,Vector3 rotation=default(Vector3)){
        var go=GameObject.CreatePrimitive(shape);go.layer=Layer;go.name=name;var t=go.transform;
        t.SetParent(parent,false);t.localPosition=pos;t.localScale=scale;t.localRotation=Quaternion.Euler(rotation);
        // Primitive colliders let the user select the actual visible part.
        if(shape==PrimitiveType.Cube && Mathf.Min(scale.x,Mathf.Min(scale.y,scale.z))>.05f)
            go.GetComponent<MeshFilter>().sharedMesh=FieldViewFinish.Bevel(scale);
        go.GetComponent<Renderer>().sharedMaterial=mat;return t;
    }
    Transform Box(Transform p,string n,float x,float y,float z,float w,float h,float d,Material m){return Part(p,n,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),m);}
    Transform Rod(Transform p,string n,Vector3 a,Vector3 b,float radius,Material m){
        var t=Part(p,n,PrimitiveType.Cylinder,(a+b)/2,new Vector3(radius*2,(b-a).magnitude/2,radius*2),m);
        t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);return t;
    }
    void Label(Transform p,string s,Vector3 pos,float size,Color color){
        var t=Group(p,s,pos);var label=t.gameObject.AddComponent<TextMesh>();label.text=s;label.fontSize=64;label.characterSize=size;
        label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=color;
    }
    Node Module(int id,Transform p,string n,Vector3 pos){return nodes[id]=new Node{root=Group(p,n,pos)};}
    static Transform Moving(Node n,Transform t,Vector3 offset){n.pieces.Add(t);n.rest.Add(t.localPosition);n.spread.Add(offset);return t;}
    void Screw(Node n,Vector3 pos,Vector3 spread){
        var unit=Group(n.root,"Винт со шлицем",pos);Moving(n,unit,spread);
        Rod(unit,"Резьба",Vector3.zero,new Vector3(0,0,.115f),.020f,metal);
        Rod(unit,"Головка",new Vector3(0,0,-.016f),new Vector3(0,0,.014f),.043f,metal);
        Box(unit,"Шлиц",0,0,-.018f,.053f,.010f,.004f,black);
        Box(unit,"Шлиц",0,0,-.019f,.010f,.053f,.004f,black);
    }
    public FieldPrinterModel(Transform parent){
        graphite=Mat("Графитовый корпус",new Color(.19f,.21f,.22f));black=Mat("Полимер",new Color(.075f,.085f,.09f));
        metal=Mat("Сталь",new Color(.58f,.63f,.66f),.65f,.45f);teal=Mat("Маркировка",new Color(.26f,.85f,.68f));
        brass=Mat("Латунь",new Color(.72f,.53f,.23f),.54f,.52f);white=Mat("Холодный свет",new Color(.89f,.94f,.97f));
        blue=Mat("Пластик",new Color(.14f,.47f,.62f));wood=Mat("Верстак",new Color(.38f,.31f,.23f));
        if(!woodGrain)woodGrain=FieldForest.Texture("FieldWood.jpg");
        if(!steelGrain)steelGrain=FieldForest.Texture("FieldSteel.jpg");
        wood.mainTexture=woodGrain;wood.mainTextureScale=new Vector2(3,2);wood.color=new Color(.68f,.55f,.43f);
        graphite.mainTexture=steelGrain;graphite.mainTextureScale=new Vector2(2,2);
        metal.mainTexture=steelGrain;
        glass=Mat("Дымчатое стекло",new Color(.28f,.51f,.52f,.14f));
        var gs=Shader.Find("Sprites/Default");if(gs){glass.shader=gs;glass.color=new Color(.20f,.44f,.46f,.13f);glass.renderQueue=3000;}
        body=Group(parent,"Bambu Lab P1S",Vector3.zero);
        Box(body,"Верстак",0,-.18f,0,13,.33f,8,wood);
        Box(body,"Задняя стена",0,2,5,18,10,.15f,graphite);
        var mat=Mat("Антистатический коврик",new Color(.095f,.17f,.17f),.18f);
        Box(body,"Коврик",-.35f,.006f,-.25f,6.35f,.025f,4.7f,mat);
        var marks=Mat("Разметка",new Color(.27f,.38f,.36f));
        for(int i=0;i<26;i++)Box(body,"Деление",i*.22f-3.12f,.022f,-2.48f,.012f,.002f,i%5==0?.12f:.055f,marks);
        for(int i=-3;i<=3;i++)Box(body,"Шов панели",i*2.6f,2,4.90f,.021f,8,.03f,black);
        for(int side=-1;side<=1;side+=2){
            Box(body,"Корпус светильника",side*4,3.75f,4.75f,2.7f,.12f,.22f,black);
            Box(body,"Рассеиватель",side*4,3.70f,4.61f,2.52f,.045f,.05f,white);
        }
        Box(body,"Основание",0,.24f,0,3.55f,.43f,3.57f,graphite);
        Box(body,"Пол камеры",0,.51f,0,3.29f,.13f,3.28f,black);
        for(int sign=-1;sign<=1;sign+=2){
            Box(body,"Боковина",sign*1.70f,1.99f,0,.12f,3.50f,3.42f,graphite);
            for(int z=-1;z<=1;z+=2)Box(body,"Стойка",sign*1.59f,2.04f,z*1.62f,.21f,3.62f,.19f,black);
            Rod(body,"Винт Z",new Vector3(sign*1.38f,.48f,-1.23f),new Vector3(sign*1.38f,3.3f,-1.23f),.035f,metal);
        }
        Box(body,"Задняя панель",0,2.02f,1.69f,3.35f,3.50f,.12f,graphite);
        for(int z=-1;z<=1;z+=2)Box(body,"Рама крыши",0,3.79f,z*1.60f,3.54f,.20f,.26f,black);
        for(int sign=-1;sign<=1;sign+=2)Box(body,"Рама крыши",sign*1.65f,3.79f,0,.22f,.20f,3.42f,black);
        Box(body,"Стеклянная крышка",0,3.79f,0,3.17f,.035f,3.04f,glass);
        Box(body,"Световая линейка",-1.51f,3.40f,0,.055f,.09f,2.40f,white);
        door=Group(body,"Дверца",new Vector3(-1.56f,.53f,-1.71f));
        Box(door,"Стекло",1.49f,1.44f,0,2.99f,2.87f,.045f,glass);
        Box(door,"Ручка",2.95f,1.73f,-.07f,.075f,.47f,.13f,black);
        Box(body,"Передняя панель",0,3.57f,-1.63f,3.5f,.33f,.20f,graphite);
        Box(body,"Дисплей",-.90f,3.67f,-1.83f,.99f,.46f,.12f,black);
        Box(body,"ЖК-экран",-1.05f,3.70f,-1.902f,.52f,.26f,.018f,blue);
        Label(body,"P1S",new Vector3(-1.05f,3.70f,-1.924f),.033f,Color.white);
        Label(body,"Bambu Lab  P1S",new Vector3(.80f,3.58f,-1.747f),.032f,new Color(.86f,.88f,.88f));
        for(int i=0;i<3;i++)Box(body,"Клавиша",-.61f+(i%2)*.072f,3.66f+(i/2)*.083f,-1.91f,.055f,.055f,.02f,metal);
        port=new Vector3(-1.18f,3.43f,-1.77f);Box(body,"Слот носителя",port.x,port.y,port.z,.30f,.052f,.18f,black);
        card=Group(body,"Виртуальная флешка",looseCard);Box(card,"Корпус носителя",0,0,0,.23f,.065f,.35f,teal);
        Box(card,"Контакты",0,0,.21f,.18f,.045f,.16f,metal);
        var spool=Group(body,"Катушка филамента",new Vector3(2.55f,.74f,.62f));
        for(int i=-1;i<=1;i+=2)Rod(spool,"Щека катушки",new Vector3(i*.34f,0,0),new Vector3(i*.38f,0,0),.66f,black);
        Rod(spool,"Филамент",new Vector3(-.32f,0,0),new Vector3(.32f,0,0),.57f,teal);
        for(int i=0;i<19;i++)Rod(spool,"Виток",new Vector3(-.31f+i*.034f,0,0),new Vector3(-.295f+i*.034f,0,0),.582f,teal);
        head=Group(body,"Каретка",new Vector3(0,3.02f,-.13f));
        var hot=Module(0,head,"Хотэнд",new Vector3(0,-.07f,0));
        Moving(hot,Box(hot.root,"Радиатор",0,0,0,.28f,.23f,.24f,metal),new Vector3(-.45f,.10f,0));
        for(int i=0;i<5;i++)Moving(hot,Box(hot.root,"Ребро",0,-.075f+i*.034f,0,.36f,.016f,.30f,graphite),new Vector3(-.48f,.13f+i*.055f,0));
        Moving(hot,Box(hot.root,"Нагреватель",0,-.19f,0,.20f,.13f,.18f,black),new Vector3(.38f,-.14f,0));
        Moving(hot,Rod(hot.root,"Сопло",new Vector3(0,-.255f,0),new Vector3(0,-.325f,0),.045f,brass),new Vector3(0,-.31f,-.12f));
        var feed=Module(1,head,"Экструдер",new Vector3(0,.32f,0));
        Moving(feed,Box(feed.root,"Крышка экструдера",0,.02f,-.13f,.42f,.34f,.09f,graphite),new Vector3(-.38f,0,-.25f));
        for(int k=-1;k<=1;k+=2)Moving(feed,Rod(feed.root,"Подающая шестерня",new Vector3(k*.085f,.01f,-.05f),new Vector3(k*.085f,.01f,.12f),.084f,brass),new Vector3(k*.34f,.10f,0));
        Moving(feed,Box(feed.root,"Мотор",0,0,.20f,.34f,.30f,.17f,black),new Vector3(.26f,.22f,.13f));
        bed=Group(body,"Платформа Z",new Vector3(0,1.24f,0));
        var table=Module(2,bed,"Стол",Vector3.zero);
        Moving(table,Box(table.root,"Магнитная плита",0,-.08f,0,2.65f,.14f,2.65f,graphite),new Vector3(0,-.27f,0));
        var sheet=Box(table.root,"Лист PEI",0,0,0,2.56f,.035f,2.56f,brass);
        LoadPlate(sheet);Moving(table,sheet,new Vector3(0,.27f,0));
        Moving(table,Box(table.root,"Нагревательная подложка",0,-.16f,0,2.45f,.035f,2.45f,black),new Vector3(0,-.56f,0));
        var drive=Module(3,body,"Привод CoreXY",new Vector3(0,3.23f,0));
        for(int k=-1;k<=1;k+=2){
            Moving(drive,Rod(drive.root,"Направляющая",new Vector3(-1.45f,0,k*.14f),new Vector3(1.45f,0,k*.14f),.043f,metal),new Vector3(0,.18f,k*.28f));
            Moving(drive,Box(drive.root,"Ремень",k*1.43f,0,0,.055f,.075f,2.85f,black),new Vector3(k*.26f,.36f,0));
            Moving(drive,Rod(drive.root,"Шкив",new Vector3(k*1.43f,-.07f,-1.36f),new Vector3(k*1.43f,.08f,-1.36f),.094f,metal),new Vector3(k*.24f,.34f,-.12f));
        }
        var cooling=Module(4,head,"Обдув",new Vector3(.06f,.06f,-.32f));
        cooling.root.localScale=Vector3.one*.64f;
        Moving(cooling,Box(cooling.root,"Кожух вентилятора",0,0,.13f,.67f,.66f,.16f,black),new Vector3(.10f,0,.34f));
        Rod(cooling.root,"Ось",new Vector3(0,0,-.06f),new Vector3(0,0,.10f),.074f,metal);
        fan=Group(cooling.root,"Крыльчатка",Vector3.zero);Moving(cooling,fan,new Vector3(0,.07f,-.19f));
        for(int i=0;i<7;i++){var pivot=Group(fan,"Лопасть",Vector3.zero);pivot.localRotation=Quaternion.Euler(0,0,i*360f/7);var blade=Box(pivot,"Лопасть",.16f,.035f,0,.22f,.07f,.036f,graphite);blade.localRotation=Quaternion.Euler(15,0,22);}
        for(int n=0;n<nodes.Length;n++)for(int k=-1;k<=1;k+=2){
            float dx=n==2?1.14f:n==3?1.39f:n==4?.28f:.16f;float z=n==2?-1.08f:n==3?-1.34f:-.19f;
            Screw(nodes[n],new Vector3(k*dx,n==2?-.09f:.105f,z),new Vector3(k*.23f,.08f,-.46f));
        }
    }
    Mesh officialPlate;
    void LoadPlate(Transform sheet){
        var file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Bambu Studio/resources/profiles/BBL/bbl-3dp-X1.stl");
        if(!System.IO.File.Exists(file))return;
        try{using(var reader=new System.IO.BinaryReader(System.IO.File.OpenRead(file))){
            reader.BaseStream.Position=80;int count=reader.ReadInt32();if(count<1||count>20000||reader.BaseStream.Length!=84L+50L*count)return;
            var verts=new Vector3[count*3];var indices=new int[verts.Length];
            for(int i=0;i<count;i++){reader.BaseStream.Position+=12;for(int j=0;j<3;j++){
                float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle();
                verts[i*3+j]=new Vector3(x-128,z,y-128)*.01f;indices[i*3+j]=i*3+(j==0?0:3-j);
            }reader.ReadUInt16();}
            officialPlate=new Mesh();officialPlate.vertices=verts;officialPlate.triangles=indices;officialPlate.RecalculateNormals();officialPlate.RecalculateBounds();
            sheet.localScale=Vector3.one;sheet.GetComponent<MeshFilter>().sharedMesh=officialPlate;
            var collider=sheet.GetComponent<BoxCollider>();collider.center=officialPlate.bounds.center;collider.size=officialPlate.bounds.size;
            Debug.Log("PRINTER Bambu Studio P1S plate loaded");
        }}catch(System.IO.IOException e){Debug.LogWarning(e.Message);}
    }
    public void Dispose(){if(officialPlate)UnityEngine.Object.Destroy(officialPlate);foreach(var m in materials)UnityEngine.Object.Destroy(m);}
}
