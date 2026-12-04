using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Xml;
using System.Xml.Linq;
using UnityEngine;

// CPU-only import. No package entry is extracted to disk or resolved over the network.
public sealed class Field3mf
{
    public Vector3[] vertices;
    public int[] triangles;
    public Vector3 millimeters;
    public string file;
    const int Limit=400000;
    static readonly XNamespace Core="http://schemas.microsoft.com/3dmanufacturing/core/2015/02";
    static readonly XNamespace Production="http://schemas.microsoft.com/3dmanufacturing/production/2015/06";
    sealed class Part {
        public float units;
        public Dictionary<int,XElement> objects;
        public XElement build;
    }
    sealed class Reader {
        public readonly Dictionary<string,ZipArchiveEntry> files=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,Part> parts=new Dictionary<string,Part>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<XElement> stack=new HashSet<XElement>();
        public readonly List<Vector3> points=new List<Vector3>();
        public readonly List<int> indices=new List<int>();
        readonly CancellationToken stop;
        long bytes;int instances;
        public Reader(CancellationToken stop){this.stop=stop;}
        public XDocument Xml(string name) {
            stop.ThrowIfCancellationRequested();
            if(!files.TryGetValue(name,out var item))throw new InvalidDataException("В архиве отсутствует "+name);
            bytes+=item.Length;
            if(item.Length>64L*1024*1024 || bytes>128L*1024*1024)throw new InvalidDataException("Слишком большой XML внутри 3MF.");
            using(var input=item.Open())using(var xml=XmlReader.Create(input,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=64L*1024*1024}))
                return XDocument.Load(xml);
        }
        public Part ReadPart(string name) {
            if(parts.TryGetValue(name,out var found))return found;
            var root=Xml(name).Root;
            if(root==null || root.Name!=Core+"model")throw new InvalidDataException("Ожидалась трёхмерная модель 3MF.");
            float units;
            switch((string)root.Attribute("unit")??"millimeter") {
                case "millimeter":units=1;break;case "micron":units=.001f;break;case "centimeter":units=10;break;
                case "inch":units=25.4f;break;case "foot":units=304.8f;break;case "meter":units=1000;break;
                default:throw new InvalidDataException("Неизвестная единица измерения.");
            }
            var resources=root.Element(Core+"resources");
            if(resources==null)throw new InvalidDataException("В файле нет ресурсов модели.");
            var part=new Part{units=units,objects=resources.Elements(Core+"object").ToDictionary(x=>Id(x,"id")),build=root.Element(Core+"build")};
            parts.Add(name,part);return part;
        }
        public void Instance(string parent,XElement item,Matrix4x4 world,int depth) {
            stop.ThrowIfCancellationRequested();
            if(depth>48 || ++instances>20000)throw new InvalidDataException("Слишком сложная вложенность сборки.");
            var owner=ReadPart(parent);
            var transform=Matrix4x4.identity;
            string values=(string)item.Attribute("transform");
            if(values!=null){
                var tokens=values.Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
                if(tokens.Length!=12)throw new InvalidDataException("Некорректная матрица 3MF.");
                for(int i=0;i<12;i++)transform[i%3,i/3]=Number(tokens[i])*(i>=9?owner.units:1);
            }
            world=world*transform;
            var path=(string)item.Attribute(Production+"path");
            var name=path==null?parent:Resolve(parent,path);
            var part=ReadPart(name);
            if(!part.objects.TryGetValue(Id(item,"objectid"),out var obj))throw new InvalidDataException("Не найден объект сборки.");
            if(!stack.Add(obj))throw new InvalidDataException("Циклическая ссылка компонентов.");
            var mesh=obj.Element(Core+"mesh");
            if(mesh!=null){
                int start=points.Count;
                foreach(var v in mesh.Element(Core+"vertices").Elements(Core+"vertex")){
                    if((points.Count&1023)==0)stop.ThrowIfCancellationRequested();
                    if(points.Count>=Limit*2)throw new InvalidDataException("Лимит мастерской — 800 000 вершин.");
                    var raw=new Vector3(Number((string)v.Attribute("x")),Number((string)v.Attribute("y")),Number((string)v.Attribute("z")));
                    var p=world.MultiplyPoint3x4(raw*part.units);
                    if(!Finite(p.x)||!Finite(p.y)||!Finite(p.z))throw new InvalidDataException("Координаты выходят за допустимый диапазон.");
                    points.Add(new Vector3(p.x,p.z,p.y));
                }
                int count=points.Count-start;bool reverse=world.determinant>=0;
                foreach(var t in mesh.Element(Core+"triangles").Elements(Core+"triangle")){
                    if((indices.Count&1023)==0)stop.ThrowIfCancellationRequested();
                    if(indices.Count>=Limit*3)throw new InvalidDataException("Лимит мастерской — 400 000 треугольников.");
                    int a=Id(t,"v1"),b=Id(t,"v2"),c=Id(t,"v3");
                    if(a<0||b<0||c<0||a>=count||b>=count||c>=count)throw new InvalidDataException("Индекс грани вне модели.");
                    indices.Add(start+a);indices.Add(start+(reverse?c:b));indices.Add(start+(reverse?b:c));
                }
            }else{
                var components=obj.Element(Core+"components");
                if(components==null)throw new InvalidDataException("Объект без поддерживаемой сетки.");
                foreach(var c in components.Elements(Core+"component"))Instance(name,c,world,depth+1);
            }
            stack.Remove(obj);
        }
    }
    static int Id(XElement element,string attr){return int.Parse((string)element.Attribute(attr),CultureInfo.InvariantCulture);}
    static bool Finite(float n){return !float.IsNaN(n)&&!float.IsInfinity(n);}
    static float Number(string text){float n=float.Parse(text,NumberStyles.Float,CultureInfo.InvariantCulture);if(!Finite(n))throw new InvalidDataException("Недопустимое число.");return n;}
    static string Resolve(string parent,string target) {
        if(string.IsNullOrWhiteSpace(target)||target.Contains("\\")||target.Contains(":"))throw new InvalidDataException("Некорректная ссылка внутри 3MF.");
        var items=new List<string>();
        string path=target.StartsWith("/")?target:parent.Substring(0,parent.LastIndexOf('/')+1)+target;
        foreach(var segment in Uri.UnescapeDataString(path).Split('/')){
            if(segment==""||segment==".")continue;
            if(segment==".."){if(items.Count==0)throw new InvalidDataException("Ссылка за пределы архива.");items.RemoveAt(items.Count-1);}
            else items.Add(segment);
        }
        return string.Join("/",items);
    }
    public static Field3mf Read(string path,CancellationToken stop){
        if(!string.Equals(Path.GetExtension(path),".3mf",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Выбери файл .3mf.");
        using(var input=File.OpenRead(path))using(var zip=new ZipArchive(input,ZipArchiveMode.Read)){
            if(input.Length>192L*1024*1024 || zip.Entries.Count>12000)throw new InvalidDataException("Слишком большой архив.");
            var r=new Reader(stop);foreach(var e in zip.Entries)r.files.Add(e.FullName.TrimStart('/'),e);
            var rel=r.Xml("_rels/.rels").Root.Elements().FirstOrDefault(x=>((string)x.Attribute("Type")??"").EndsWith("/3dmodel",StringComparison.Ordinal)&&!string.Equals((string)x.Attribute("TargetMode"),"External",StringComparison.OrdinalIgnoreCase));
            if(rel==null)throw new InvalidDataException("Не найдена основная модель 3MF.");
            string main=Resolve("",(string)rel.Attribute("Target"));var part=r.ReadPart(main);
            if(part.build==null)throw new InvalidDataException("В 3MF нет задания build.");
            foreach(var item in part.build.Elements(Core+"item"))if((string)item.Attribute("printable")!="0"&&(string)item.Attribute("printable")!="false")r.Instance(main,item,Matrix4x4.identity,0);
            if(r.indices.Count==0)throw new InvalidDataException("Нет треугольников для печати.");
            var min=r.points[r.indices[0]];var max=min;
            foreach(int i in r.indices){min=Vector3.Min(min,r.points[i]);max=Vector3.Max(max,r.points[i]);}
            var size=max-min;if(size.x>256.01f||size.y>256.01f||size.z>256.01f)throw new InvalidDataException("Модель не помещается в объём 256 × 256 × 256 мм. Экспортируй одну пластину или уменьши модель.");
            var center=new Vector3((min.x+max.x)/2,min.y,(min.z+max.z)/2);
            for(int i=0;i<r.points.Count;i++)r.points[i]=(r.points[i]-center)*.01f;
            return new Field3mf{vertices=r.points.ToArray(),triangles=r.indices.ToArray(),millimeters=size,file=Path.GetFileName(path)};
        }
    }
}
