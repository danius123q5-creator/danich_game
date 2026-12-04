using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using UnityEngine;

public sealed class FieldPrinterCheck:MonoBehaviour
{
    public FieldPrinter workshop;
    static void Check(bool pass,string name){if(!pass)throw new Exception(name);Debug.Log("PRINTER OK "+name);}
    IEnumerator Start(){
        IEnumerator run=Run();
        while(true){
            object next;try{if(!run.MoveNext())break;next=run.Current;}catch(Exception e){Debug.LogError("PRINTER FAIL "+e);Application.Quit(2);yield break;}
            yield return next;
        }
        Debug.Log("PRINTER PASS");Application.Quit(0);
    }
    static void Entry(ZipArchive z,string name,string xml){using(var writer=new StreamWriter(z.CreateEntry(name).Open()))writer.Write(xml);}
    static void Make(string path,string component){
        const string ns="http://schemas.microsoft.com/3dmanufacturing/core/2015/02";
        using(var stream=File.Create(path))using(var z=new ZipArchive(stream,ZipArchiveMode.Create)){
            Entry(z,"_rels/.rels","<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'><Relationship Id='m' Type='http://schemas.microsoft.com/3dmanufacturing/2013/01/3dmodel' Target='/3D/scene.model'/></Relationships>");
            Entry(z,"3D/scene.model","<model xmlns='"+ns+"' xmlns:p='http://schemas.microsoft.com/3dmanufacturing/production/2015/06'><resources><object id='1'><components>"+component+"</components></object></resources><build><item objectid='1'/></build></model>");
            Entry(z,"3D/Objects/one.model","<model unit='centimeter' xmlns='"+ns+"'><resources><object id='3'><mesh><vertices><vertex x='0' y='0' z='0'/><vertex x='2' y='0' z='0'/><vertex x='0' y='1' z='0'/><vertex x='0' y='0' z='1'/></vertices><triangles><triangle v1='0' v2='2' v3='1'/><triangle v1='0' v2='1' v3='3'/><triangle v1='1' v2='2' v3='3'/><triangle v1='2' v2='0' v3='3'/></triangles></mesh></object></resources></model>");
        }
    }
    IEnumerator Run(){
        yield return null;var root=GetComponent<GameRoot>();
        // Exercise the same menu action as clicking the fifth card.
        workshop.Close();yield return null;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        typeof(GameRoot).GetField("modePending",flags).SetValue(root,5);
        typeof(GameRoot).GetMethod("ExecuteModeSelection",flags).Invoke(root,null);
        workshop=root.GetComponent<FieldPrinter>();
        // Opening from this check must not recursively start another check.
        Check(workshop && FieldPrinter.IsOpen(),"mode entry");
        string dir=PlayerPrefs.IsolatedDirectory(),file=Path.Combine(dir,"Пример сборки.3mf");
        Make(file,"<component p:path='/3D/Objects/one.model' objectid='3' transform='0 1 0 -1 0 0 0 0 1 10 12 0'/><component p:path='/3D/Objects/one.model' objectid='3' transform='1 0 0 0 1 0 0 0 1 30 0 0'/>");
        var data=Field3mf.Read(file,CancellationToken.None);
        Check(data.triangles.Length==24 && (data.millimeters-new Vector3(50,10,32)).magnitude<.02f,"components, relative units, rotation and assembly layout");
        var sample=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PrinterSamples","Spiral.3mf");
        if(!File.Exists(sample))sample=Path.Combine(Path.GetDirectoryName(Application.dataPath),"PrinterSamples","Spiral.3mf");
        Check(Field3mf.Read(sample,CancellationToken.None).triangles.Length>300,"bundled printable sample");
        string bad=Path.Combine(dir,"cycle.3mf");Make(bad,"<component objectid='1'/>");
        bool rejected=false;try{Field3mf.Read(bad,CancellationToken.None);}catch(InvalidDataException){rejected=true;}Check(rejected,"cycle rejected");
        Make(bad,"<component p:path='/3D/Objects/one.model' objectid='3' transform='40 0 0 0 1 0 0 0 1 0 0 0'/>");
        rejected=false;try{Field3mf.Read(bad,CancellationToken.None);}catch(InvalidDataException){rejected=true;}Check(rejected,"oversized placement rejected");
        Check(!workshop.LoadPath(file)&&!workshop.BeginPrint(),"no drive or preflight bypass");
        var camera=workshop.InspectionCamera;var hardware=workshop.Hardware;
        var card=camera.WorldToScreenPoint(hardware.card.position);
        var slot=camera.WorldToScreenPoint(hardware.body.TransformPoint(hardware.port));
        workshop.Pointer(card,true,true);workshop.Pointer(slot,false,true);workshop.Pointer(slot,false,false);
        yield return new WaitForSecondsRealtime(.8f);
        workshop.Browse(dir);
        float deadline=Time.realtimeSinceStartup+8;
        while(workshop.FileIndex(file)<0 && Time.realtimeSinceStartup<deadline)yield return null;
        Check(workshop.FileIndex(file)>=0,"file browser lists Unicode 3MF path");
        Check(workshop.PickFile(workshop.FileIndex(file)),"select real file for virtual drive");
        float until=Time.realtimeSinceStartup+10;while(!workshop.HasFile && Time.realtimeSinceStartup<until)yield return null;
        Check(workshop.HasFile&&!workshop.Ready,"preview before setup");
        var door=camera.WorldToScreenPoint(hardware.door.TransformPoint(new Vector3(1.49f,1.44f,0)));
        workshop.Pointer(door,true,true);Check(workshop.DoorOpened,"click glass door");yield return new WaitForSecondsRealtime(1);
        for(int n=0;n<5;n++){
            bool visible=false;
            foreach(var r in hardware.nodes[n].root.GetComponentsInChildren<Renderer>()){
                workshop.Pointer(camera.WorldToScreenPoint(r.bounds.center),false,false);
                if(workshop.Hovered==n){visible=true;break;}
            }
            Check(visible,"visible mesh pick "+n);
        }
        for(int i=0;i<5;i++){
            bool clicked=false;
            foreach(var r in hardware.nodes[i].root.GetComponentsInChildren<Renderer>()){
                var point=camera.WorldToScreenPoint(r.bounds.center);
                workshop.Pointer(point,false,false);
                if(workshop.Hovered==i){workshop.Pointer(point,true,true);clicked=true;break;}
            }
            Check(clicked,"click assembly "+i);
            yield return new WaitForSecondsRealtime(1.4f);
            Check(workshop.Spread(i)>.88f,"exploded assembly "+i);
            if(i==0){workshop.Setting(0,170);workshop.Test(0);yield return new WaitForSecondsRealtime(1.3f);Check(!workshop.Passed(0),"failed hotend test");workshop.Setting(0,210);}
            Check(workshop.Test(i),"start module diagnostic "+i);yield return new WaitForSecondsRealtime(1.4f);
            Check(workshop.Passed(i),"module passed "+i);
            if(i==0){ScreenCapture.CaptureScreenshot(Path.Combine(dir,"02-hotend.png"));yield return new WaitForSecondsRealtime(.2f);}
            workshop.Select(-1);yield return new WaitForSecondsRealtime(1.35f);
        }
        Check(workshop.Ready,"five diagnostics ready");workshop.Setting(0,215);Check(!workshop.Ready,"changed setting invalidates test");
        workshop.Select(0);workshop.Test(0);yield return new WaitForSecondsRealtime(1.3f);
        workshop.Drive(false);Check(!workshop.HasFile&&!workshop.Ready,"ejection blocks printing");workshop.Drive(true);yield return new WaitForSecondsRealtime(.8f);
        Check(workshop.HasFile&&workshop.BeginPrint(),"reinsert and print");
        workshop.TickPrint(2);Check(workshop.Working&&!workshop.Complete,"intermediate layers");
        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"03-print.png"));yield return null;
        workshop.TickPrint(2000);Check(workshop.Complete&&!workshop.Working,"last layer");
        Check(workshop.LoadPath(sample),"load spiral from kit");
        while(!workshop.Ready && Time.realtimeSinceStartup<until+90)yield return null;
        Check(workshop.BeginPrint(),"print spiral");workshop.TickPrint(2000);Check(workshop.Complete,"spiral complete");
        workshop.Select(-1);yield return new WaitForSecondsRealtime(1);
        ScreenCapture.CaptureScreenshot(Path.Combine(dir,"01-workshop.png"));yield return new WaitForSecondsRealtime(.25f);
        workshop.Close();yield return null;Check(!FieldPrinter.IsOpen(),"return to game menu");yield return new WaitForSecondsRealtime(1);ScreenCapture.CaptureScreenshot(Path.Combine(dir,"04-menu.png"));yield return new WaitForSecondsRealtime(.4f);
    }
}
