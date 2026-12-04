using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed class FieldPrinter:MonoBehaviour
{
    static FieldPrinter instance;
    readonly string[] names={"Хотэнд и сопло","Экструдер","Печатный стол","Привод CoreXY","Обдув детали"};
    readonly string[] descriptions={"Радиатор, нагреватель, сопло и крепёж","Мотор, подающие шестерни и крышка","Лист PEI, магнитная плита и нагреватель","Направляющие, ремни и шкивы","Защитный кожух, крыльчатка и винты"};
    readonly string[] actions={"Проверить нагрев","Протянуть филамент","Проверить стол","Проверить ход XY","Проверить обороты"};
    readonly string[] units={"°C","%","°C","мм/с","%"};
    readonly float[] values={210,100,60,100,80},low={170,80,30,40,0},high={260,120,100,260,100};
    readonly bool[] tested=new bool[5];
    int selected=-1,testing=-1,stock,layerChoice=1,layer,layers;
    readonly float[] thickness={.12f,.2f,.28f};
    float timer,usb,elapsed,layerTime,spin,viewYaw=-12,viewPitch=3,zoom=1,temperature=22;
    bool inserted,printing,paused,done,enterPath,exiting,confirmExit,oldFog,oldCursor;
    CursorLockMode oldLock;
    bool browsing;
    string folder,folderInput,browserMessage;
    string[] folders=new string[0],files=new string[0];
    Task<string[][]> listing;
    Vector2 listScroll;
    string path="",note="Вставь виртуальную флешку в передний слот.";
    Field3mf cardFile;FieldPrinterJob job;FieldPrinterModel model;GameObject studio;Camera lens;
    Material plastic,fresh;Transform lights;readonly List<Camera> suspended=new List<Camera>();
    Task<Field3mf> load;CancellationTokenSource cancel;Vector2 panelScroll;
    GUIStyle hintStyle,heading,label,small,button;Texture2D pixel;
    static readonly Color paper=new Color(.88f,.93f,.91f),mint=new Color(.37f,.91f,.70f),panel=new Color(.065f,.087f,.10f),line=new Color(.17f,.22f,.23f);
    public static bool IsOpen(){return instance && !instance.exiting;}
    public static void Open(GameRoot root){if(!IsOpen())instance=root.gameObject.AddComponent<FieldPrinter>();}
    public static void CommandLine(GameRoot root){
        var a=Environment.GetCommandLineArgs();
        if(Array.IndexOf(a,"-printer-workshop")>=0 || Array.IndexOf(a,"-printer-check")>=0)Open(root);
    }
    void Awake(){
        instance=this;oldLock=Cursor.lockState;oldCursor=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        foreach(var c in Camera.allCameras){if(c.enabled){suspended.Add(c);c.enabled=false;}}
        oldFog=RenderSettings.fog;RenderSettings.fog=false;
        studio=new GameObject("Мастерская 3D-печати");studio.transform.position=new Vector3(6000,100,6000);
        model=new FieldPrinterModel(studio.transform);
        plastic=model.Mat("PETG • хвойный",new Color(.15f,.68f,.48f),.41f);
        fresh=model.Mat("Контур слоя",new Color(.64f,.95f,.58f));
        var cam=new GameObject("ArtCapture Workshop camera");cam.transform.SetParent(studio.transform,false);
        lens=cam.AddComponent<Camera>();lens.depth=150;lens.cullingMask=1<<FieldPrinterModel.Layer;lens.clearFlags=CameraClearFlags.SolidColor;
        lens.backgroundColor=new Color(.12f,.16f,.18f);lens.nearClipPlane=.035f;lens.farClipPlane=32;lens.fieldOfView=36;
        // One full-window camera clears the colour buffer. The panel sits above the right side.
        lens.rect=new Rect(0,0,1,1);
        lights=new GameObject("Свет студии").transform;lights.SetParent(studio.transform,false);
        Lamp(new Vector3(-3,6,-4),new Color(1,.94f,.83f),3.1f);
        Lamp(new Vector3(3,3,-2),new Color(.71f,.83f,1),2.8f);
        Lamp(new Vector3(-.9f,2.7f,-.55f),new Color(.84f,1,.94f),1.4f);
        Lamp(new Vector3(1,5,2),new Color(.79f,.91f,1),2.5f);
        Focus(0,true);Debug.Log("PRINTER workshop opened");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-printer-check")>=0 && PlayerPrefs.IsolatedDirectory()!=null && !GetComponent<FieldPrinterCheck>())
            gameObject.AddComponent<FieldPrinterCheck>().workshop=this;
    }
    void Lamp(Vector3 p,Color color,float power){
        var t=new GameObject("Софтбокс");t.transform.SetParent(lights,false);t.transform.localPosition=p;
        var l=t.AddComponent<Light>();l.type=LightType.Point;l.range=12;l.intensity=power;l.color=color;l.cullingMask=1<<FieldPrinterModel.Layer;
    }
    bool doorOpen,dragging,openFiles;
    internal Camera InspectionCamera {get{return lens;}}
    internal FieldPrinterModel Hardware {get{return model;}}
    internal int Hovered {get{return hover;}}
    internal bool DoorOpened {get{return doorOpen;}}
    float dragDepth;
    Vector3 grip;
    int hover=-1;
    public void Door(bool open){doorOpen=open;}
    internal void Pointer(Vector3 mouse,bool down,bool held){
        if(selected>=0||browsing||printing||Busy||confirmExit)return;
        if(down)Physics.SyncTransforms();
        RaycastHit hit;Transform picked=null;hover=-1;
        if(Physics.Raycast(lens.ScreenPointToRay(mouse),out hit,40,1<<FieldPrinterModel.Layer))picked=hit.transform;
        if(doorOpen && picked)for(int i=0;i<5;i++)if(picked.IsChildOf(model.nodes[i].root)){hover=i;break;}
        if(down&&picked){
            if(picked.IsChildOf(model.card)){
                dragging=true;dragDepth=lens.WorldToScreenPoint(model.card.position).z;
                grip=model.card.position-lens.ScreenToWorldPoint(new Vector3(mouse.x,mouse.y,dragDepth));
            }else if(picked.IsChildOf(model.door)){Door(!doorOpen);}
            else if(hover>=0)Select(hover);
        }
        if(!dragging)return;
        model.card.position=lens.ScreenToWorldPoint(new Vector3(mouse.x,mouse.y,dragDepth))+grip;
        if(!held){
            var slot=lens.WorldToScreenPoint(model.body.TransformPoint(model.port));
            bool inside=Vector2.Distance((Vector2)mouse,(Vector2)slot)<36*Scale();
            dragging=false;Drive(inside);usb=inside?1:0;
            if(inside && !HasFile)openFiles=true;
        }
    }
    void Focus(float dt,bool snap){
        var root=studio.transform;
        float side=selected<0?0:-Mathf.Min(.36f,360f/UIWidth());
        var target=selected<0?root.TransformPoint(new Vector3(0,1.9f,0)):model.nodes[selected].root.position;
        float dist=selected<0?8.8f*zoom:selected==2||selected==3?6.7f:3.35f;
        float aspect=Mathf.Max(.4f,(float)Screen.width/Mathf.Max(1,Screen.height));
        dist*=Mathf.Max(1,1.18f/(aspect*(1-side)));
        var direction=Quaternion.Euler(selected<0?viewPitch:13,selected<0?viewYaw:(selected==4?18:-16),0)*Vector3.back;
        var rot=Quaternion.LookRotation(-direction);
        float shift=dist*Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad/2)*aspect*side;
        var center=target+rot*Vector3.right*shift;
        var desired=center+direction*dist;float a=snap?1:1-Mathf.Exp(-dt*4.7f);
        lens.transform.position=Vector3.Lerp(lens.transform.position,desired,a);lens.transform.rotation=Quaternion.Slerp(lens.transform.rotation,rot,a);
        for(int i=0;i<5;i++){
            var node=model.nodes[i];bool close=i==selected && Vector3.Distance(lens.transform.position,desired)<dist*.30f;
            node.Explode(Mathf.MoveTowards(node.amount,close?1:0,dt*2.15f));
        }
        model.door.localRotation=Quaternion.Euler(0,Mathf.LerpAngle(model.door.localEulerAngles.y,doorOpen?98:0,a),0);
    }
    static float UIWidth(){return Screen.width/Scale();}
    static float Scale(){return Mathf.Clamp(Mathf.Min(Screen.height/720f,Screen.width/1000f),.48f,2.4f);}
    bool Busy {get{return printing||load!=null||testing>=0;}}
    public bool Ready {get{return inserted && usb>.99f && cardFile!=null && !Busy && Array.TrueForAll(tested,x=>x);}}
    public bool Passed(int i){return tested[i];}
    public bool HasFile {get{return cardFile!=null && job!=null;}}
    public bool Working {get{return printing;}}
    public bool Complete {get{return done;}}
    public float Spread(int i){return model.nodes[i].amount;}
    public void Select(int i){
        if(Busy || (i>=0 && !doorOpen))return;
        selected=i;panelScroll=Vector2.zero;
        var parts=model.body.GetComponentsInChildren<Renderer>();
        foreach(var r in parts)if(r)r.enabled=i<0||r.transform.IsChildOf(model.nodes[i].root);
    }
    public void Drive(bool insert){
        if(printing||testing>=0)return;
        if(!insert)CancelImport();inserted=insert;enterPath=false;
        if(!insert && job!=null){job.Dispose();job=null;}
        if(insert && cardFile!=null && job==null)job=new FieldPrinterJob(cardFile,model.bed,plastic,fresh);
        note=insert?"Флешка в слоте. Выбери .3mf на компьютере.":"Флешка извлечена.";
    }
    public bool LoadPath(string file){
        if(!inserted || usb<.99f || Busy)return false;
        cancel=new CancellationTokenSource();var token=cancel.Token;
        load=Task.Run(()=>Field3mf.Read(file,token),token);note="Чтение сборки 3MF…";enterPath=false;return true;
    }
    void CancelImport(){
        if(cancel!=null){cancel.Cancel();cancel.Dispose();cancel=null;}
        if(load!=null){load.ContinueWith(t=>{var ignored=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);load=null;}
    }
    void Poll(){
        if(load==null||!load.IsCompleted)return;
        var task=load;load=null;cancel.Dispose();cancel=null;
        try{
            var next=task.GetAwaiter().GetResult();
            var nextJob=new FieldPrinterJob(next,model.bed,plastic,fresh);
            if(job!=null)job.Dispose();cardFile=next;job=nextJob;done=false;
            note="Модель на столе. Настрой и проверь пять узлов.";
        }catch(Exception e){note="Не удалось загрузить файл. "+e.Message;}
    }
    public void Setting(int i,float v){
        if(Busy)return;v=Mathf.Round(Mathf.Clamp(v,low[i],high[i]));if(v==values[i])return;
        values[i]=v;tested[i]=false;
    }
    public bool Test(int i){
        if(Busy||selected!=i || i<0||i>=5)return false;
        tested[i]=false;testing=i;timer=0;note=actions[i]+"…";return true;
    }
    void FinishTest(){
        int i=testing;testing=-1;
        bool ok=i==0?values[0]>=(stock==0?195:225)&&values[0]<=(stock==0?230:255):
            i==1?values[1]>=92&&values[1]<=108:
            i==2?values[2]>=(stock==0?45:65)&&values[2]<=(stock==0?75:90):
            i==3?values[3]<=(stock==0?220:160):
            values[4]>=(stock==0?40:15)&&values[4]<=(stock==0?100:85);
        tested[i]=ok;
        note=ok?names[i]+" — тест пройден.":names[i]+" — вне рабочего диапазона выбранного профиля. Измени настройку.";
    }
    public bool BeginPrint(){
        if(!Ready)return false;Select(-1);printing=true;paused=false;done=false;selected=-1;elapsed=0;layer=0;
        layers=Mathf.Max(1,Mathf.CeilToInt(cardFile.millimeters.y/thickness[layerChoice]));
        layerTime=Mathf.Clamp(.24f*100/values[3]*100/values[1],.09f,.72f);
        job.Reset();job.Slice(0);PositionPrint(0);note="Печать на P1S";return true;
    }
    void PositionPrint(float height){
        float phase=Mathf.Repeat(elapsed/layerTime,1);
        var xy=job.Nozzle(phase);
        model.bed.localPosition=new Vector3(0,2.605f-height,0);
        model.head.localPosition=new Vector3(xy.x,3.02f,xy.z);
    }
    public void TickPrint(float dt){
        if(!printing||paused)return;elapsed+=dt;
        int next=Mathf.Min(layers,Mathf.FloorToInt(elapsed/layerTime));
        if(next!=layer){layer=next;job.Slice(layer*thickness[layerChoice]*.01f);}
        PositionPrint(Mathf.Min(cardFile.millimeters.y,layer*thickness[layerChoice])*.01f);
        if(layer>=layers){job.Complete();printing=false;done=true;note="Печать завершена. Деталь готова.";Park();}
    }
    void Park(){model.bed.localPosition=new Vector3(0,Mathf.Min(1.24f,2.605f-(cardFile==null?0:cardFile.millimeters.y*.01f)),0);model.head.localPosition=new Vector3(.75f,3.02f,.85f);}
    void CancelPrint(){printing=false;paused=false;done=false;job.Complete();Park();note="Печать отменена. На столе снова предпросмотр.";}
    void Update(){
        float dt=Time.unscaledDeltaTime;
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(browsing){browsing=false;listing=null;}else if(enterPath)enterPath=false;else if(confirmExit)confirmExit=false;else if(printing)confirmExit=true;else if(selected>=0 && testing<0)Select(-1);else Close();return;
        }
        Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButton(0));
        if(selected<0&&!browsing&&!dragging){
            if(Input.GetMouseButton(1)){viewYaw+=Input.GetAxisRaw("Mouse X")*3;viewPitch=Mathf.Clamp(viewPitch-Input.GetAxisRaw("Mouse Y")*2.5f,-4,49);}
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.075f,.70f,1.35f);
        }
        usb=Mathf.MoveTowards(usb,inserted?1:0,dt*1.8f);
        if(!dragging)model.card.localPosition=Vector3.Lerp(model.looseCard,model.port+Vector3.back*.12f,Mathf.SmoothStep(0,1,usb))+Vector3.up*(Mathf.Sin(Mathf.PI*usb)*.45f);
        Poll();PollFolder();if(openFiles){openFiles=false;Browse(folder??Path.Combine(Path.GetDirectoryName(Application.dataPath),"PrinterSamples"));}
        if(testing>=0){timer+=dt;float a=Mathf.Clamp01(timer/1.15f);
            if(testing==0||testing==2)temperature=Mathf.Lerp(22,values[testing],a);
            if(testing==3)model.head.localPosition=new Vector3(Mathf.Sin(a*Mathf.PI*2)*.70f,3.02f,-.13f);
            if(testing==1)model.nodes[1].pieces[1].localRotation=Quaternion.AngleAxis(a*360,Vector3.forward)*Quaternion.FromToRotation(Vector3.up,Vector3.forward);
            if(a>=1)FinishTest();
        }
        if(testing==4||printing){spin+=dt*(300+values[4]*12);model.fan.localRotation=Quaternion.Euler(0,0,spin);}
        TickPrint(dt);Focus(dt,false);
    }
    public void Close(){if(exiting)return;exiting=true;enabled=false;Destroy(this);}
    void OnDestroy(){
        CancelImport();if(job!=null)job.Dispose();
        if(studio)Destroy(studio);if(model!=null)model.Dispose();
        foreach(var c in suspended)if(c)c.enabled=true;
        RenderSettings.fog=oldFog;Cursor.lockState=oldLock;Cursor.visible=oldCursor;if(instance==this)instance=null;
    }
    public void Browse(string target){
        if(!inserted || usb<.99f || Busy)return;
        browsing=true;folder=target;folderInput=target??"";listScroll=Vector2.zero;
        browserMessage="Чтение папки…";folders=files=Array.Empty<string>();
        listing=Task.Run(()=>{
            try{
                var dirs=target==null?Directory.GetLogicalDrives():Directory.GetDirectories(target);
                var entries=target==null?Array.Empty<string>():Directory.GetFiles(target,"*.3mf");
                Array.Sort(dirs,StringComparer.OrdinalIgnoreCase);Array.Sort(entries,StringComparer.OrdinalIgnoreCase);
                return new[]{dirs,entries,Array.Empty<string>()};
            }catch(Exception e){return new[]{Array.Empty<string>(),Array.Empty<string>(),new[]{e.Message}};}
        });
    }
    void PollFolder(){
        if(listing==null || !listing.IsCompleted)return;
        var result=listing.Result;listing=null;folders=result[0];files=result[1];
        browserMessage=result[2].Length>0?result[2][0]:folders.Length+files.Length==0?"В этой папке нет моделей или вложенных папок.":"";
    }
    public int FileIndex(string fullPath){return Array.FindIndex(files,x=>string.Equals(x,fullPath,StringComparison.OrdinalIgnoreCase));}
    public bool PickFile(int index){
        if(!browsing || index<0 || index>=files.Length || !LoadPath(files[index]))return false;
        browsing=false;return true;
    }
    void DrawBrowser(float x,float y,float height){
        GUI.Label(new Rect(x,y,340,30),"Файлы компьютера",heading);y+=38;
        folderInput=GUI.TextField(new Rect(x,y,265,32),folderInput);
        if(Btn(new Rect(x+270,y,70,32),"Перейти")){
            try{var target=Path.GetFullPath(Environment.ExpandEnvironmentVariables(folderInput.Trim().Trim('"')));
                if(File.Exists(target)){if(LoadPath(target))browsing=false;}else Browse(target);
            }catch(Exception e){browserMessage=e.Message;}
        }
        y+=40;
        if(Btn(new Rect(x,y,100,32),"Диски"))Browse(null);
        if(Btn(new Rect(x+105,y,125,32),"Вверх",folder!=null)){var parent=Directory.GetParent(folder);Browse(parent==null?null:parent.FullName);}
        if(Btn(new Rect(x+235,y,105,32),"Закрыть")){browsing=false;listing=null;}
        y+=42;
        if(browserMessage.Length>0){GUI.Label(new Rect(x,y,340,55),browserMessage,small);y+=58;}
        float view=Mathf.Max(60,height-y-20);int total=folders.Length+files.Length;
        listScroll=GUI.BeginScrollView(new Rect(x,y,342,view),listScroll,new Rect(0,0,315,Mathf.Max(view,total*36)));
        int first=Mathf.Max(0,(int)(listScroll.y/36)),last=Mathf.Min(total,first+(int)(view/36)+3);
        for(int i=first;i<last;i++){
            bool dir=i<folders.Length;string entry=dir?folders[i]:files[i-folders.Length];
            string name=Path.GetFileName(entry);
            if(Btn(new Rect(0,i*36,315,32),dir?"[ "+(name.Length==0?entry:name)+" ]":name,true,!dir)){
                if(dir)Browse(entry);else PickFile(i-folders.Length);break;
            }
        }
        GUI.EndScrollView();
    }
    void Styles(){
        if(heading!=null)return;pixel=Texture2D.whiteTexture;
        label=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true,alignment=TextAnchor.MiddleLeft};label.normal.textColor=paper;
        hintStyle=new GUIStyle(label){alignment=TextAnchor.MiddleCenter,fontSize=15};
        small=new GUIStyle(label){fontSize=13};small.normal.textColor=new Color(.70f,.78f,.77f);
        heading=new GUIStyle(label){fontSize=23,fontStyle=FontStyle.Bold};
        button=new GUIStyle(label){fontSize=16,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
    }
    void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,pixel);GUI.color=old;}
    bool Btn(Rect r,string text,bool active=true,bool accent=false){
        var hover=r.Contains(Event.current.mousePosition);Fill(r,!active?new Color(.12f,.15f,.16f):accent?new Color(.10f,hover?.48f:.37f,.29f):hover?new Color(.22f,.29f,.30f):line);
        if(active && (hover||accent))Fill(new Rect(r.x,r.y,3,r.height),mint);
        var previous=GUI.enabled;GUI.enabled=previous&&active;bool clicked=GUI.Button(r,text,button);GUI.enabled=previous;return clicked;
    }
    void OnGUI(){
        if(exiting)return;Styles();var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
        GUI.depth=-2000;GUI.color=Color.white;float scale=Scale(),w=Screen.width/scale,h=Screen.height/scale,p=w;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        try{
            float x=22,y=72;
            if(browsing){x=(w-360)/2;Fill(new Rect(x-12,54,366,h-76),panel);DrawBrowser(x,y,h-22);return;}
            if(selected<0 && !printing){
                if(dragging){var slot=lens.WorldToScreenPoint(model.body.TransformPoint(model.port));GUI.Box(new Rect(slot.x/scale-32,h-slot.y/scale-15,64,30),"СЛОТ");}
                if(inserted && Btn(new Rect(w/2-160,h-98,154,35),"Файл .3mf",!Busy))Browse(folder??Path.Combine(Path.GetDirectoryName(Application.dataPath),"PrinterSamples"));
                if(inserted && Btn(new Rect(w/2,h-98,160,35),done?"Повторить":"Начать печать",Ready,true))BeginPrint();
                string hint=hover>=0?names[hover]:dragging?"Поднеси флешку к слоту":!inserted?"Перетащи флешку со стола в слот под дисплеем":!doorOpen?"Нажми на дверцу, чтобы открыть":"Нажми на деталь внутри принтера";
                if(load!=null)hint="Чтение модели…";
                else if(note.StartsWith("Не удалось"))hint=note;
                else if(done && HasFile && hover<0)hint="Печать завершена · "+cardFile.file;
                else if(HasFile && hover<0)hint=cardFile.file+"   ·   Проверено узлов "+Array.FindAll(tested,v=>v).Length+"/5";
                float width=Mathf.Min(620,w-60);var hintBox=new Rect((w-width)/2,h-55,width,40);
                Fill(hintBox,panel);Fill(new Rect(hintBox.x,hintBox.y,3,40),mint);GUI.Label(hintBox,hint,hintStyle);
            }else if(printing){
                Fill(new Rect(x-10,y-9,360,305),panel);GUI.Label(new Rect(x,y,340,35),paused?"Печать приостановлена":"Печать слоя",heading);y+=48;
                GUI.Label(new Rect(x,y,340,40),cardFile.file,label);y+=42;
                Fill(new Rect(x,y,340,8),line);Fill(new Rect(x,y,340*layer/layers,8),mint);y+=18;
                GUI.Label(new Rect(x,y,340,35),"Слой "+layer+" / "+layers+"   ·   "+Mathf.RoundToInt(100f*layer/layers)+" %",label);y+=42;
                if(Btn(new Rect(x,y,340,36),paused?"Продолжить":"Пауза"))paused=!paused;y+=42;
                if(Btn(new Rect(x,y,340,36),"Отменить печать"))CancelPrint();y+=42;
            }else{
                Fill(new Rect(x-10,y-9,360,440),panel);int i=selected;
                if(Btn(new Rect(x,y,340,34),"‹   К обзору принтера",testing<0))Select(-1);y+=42;
                GUI.Label(new Rect(x,y,340,36),names[i],heading);y+=42;
                GUI.Label(new Rect(x,y,340,42),descriptions[i],small);y+=55;
                string[] settings={"Температура сопла","Подача филамента","Температура стола","Скорость перемещения","Мощность вентилятора"};
                GUI.Label(new Rect(x,y,340,32),settings[i]+"   "+values[i]+" "+units[i],label);y+=35;
                GUI.enabled=testing<0;Setting(i,GUI.HorizontalSlider(new Rect(x,y,340,23),values[i],low[i],high[i]));GUI.enabled=true;y+=38;
                if(i==1 && Btn(new Rect(x,y,340,34),"Материал   ·   "+(stock==0?"PLA":"PETG"),testing<0)){stock=1-stock;Array.Clear(tested,0,5);note="Профиль изменён. Проверь узлы заново.";}if(i==1)y+=42;
                if(i==0 && Btn(new Rect(x,y,340,34),"Высота слоя   ·   "+thickness[layerChoice]+" мм",testing<0)){layerChoice=(layerChoice+1)%3;tested[i]=false;}if(i==0)y+=42;
                if(Btn(new Rect(x,y,340,40),testing==i?"Проверка…":actions[i],testing<0,true))Test(i);y+=46;
                if(testing==i){Fill(new Rect(x,y,340*Mathf.Clamp01(timer/1.15f),5),mint);y+=9;
                    if(i==0||i==2){GUI.Label(new Rect(x,y,340,28),"Датчик   "+Mathf.RoundToInt(temperature)+" °C",small);y+=29;}}
            }
            if(selected>=0||printing)GUI.Label(new Rect(x,y,340,58),note,small);
            if(selected<0&&!printing){GUI.Label(new Rect(154,16,250,38),"Bambu Lab P1S",heading);}
            if(Btn(new Rect(18,18,118,34),"‹   В меню")){if(printing)confirmExit=true;else Close();}

            if(confirmExit){float cx=(p-315)/2,cy=h/2-62;Fill(new Rect(cx,cy,315,128),panel);GUI.Label(new Rect(cx+15,cy+10,290,34),"Остановить печать и выйти?",label);if(Btn(new Rect(cx+10,cy+62,140,40),"Остаться"))confirmExit=false;if(Btn(new Rect(cx+160,cy+62,145,40),"Выйти"))Close();}
        }finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
    }
}
