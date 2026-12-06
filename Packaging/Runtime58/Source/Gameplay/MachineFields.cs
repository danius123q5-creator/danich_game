using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// The catalog selects the concrete component locally. A packet carries only values for its fixed layout.
internal static class MachineFields
{
    sealed class Layout
    {
        internal FieldInfo[] fields;
        internal int size;
        internal uint signature;
    }
    static readonly Dictionary<Type,Layout> cached=new Dictionary<Type,Layout>();
    static readonly HashSet<string> deadlines=new HashSet<string>{
        "next","nextShot","nextHeal","nextScan","nextRocket","nextHit","nextTick","nextFx","nextGive","nextCheck",
        "nextPuff","nextSearch","neKopitDo","restUntil","phaseEnd","stEnd","ready"};
    static int Size(Type t)
    {
        if(t==typeof(float)||t==typeof(int)||t.IsEnum)return 4;
        if(t==typeof(bool))return 1;
        if(t==typeof(Vector3))return 12;
        return 0;
    }
    static Layout Get(Type t)
    {
        Layout result;if(cached.TryGetValue(t,out result))return result;
        var list=new List<FieldInfo>();
        for(var level=t;level!=null && level!=typeof(Buildable);level=level.BaseType)
            foreach(var f in level.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
            {
                if(f.IsInitOnly || Size(f.FieldType)==0 || f.Name=="_myId" || level==typeof(Door) || level==typeof(OilPocket))continue;
                if(level==typeof(ZipLine) && f.Name!="nextScan" && f.Name!="costSynced")continue;
                list.Add(f);
            }
        var fields=list.OrderBy(f=>f.DeclaringType.FullName+"."+f.Name,StringComparer.Ordinal).ToArray();
        uint hash=2166136261;
        foreach(var f in fields)foreach(char c in f.DeclaringType.FullName+"."+f.Name+":"+f.FieldType.FullName+";")hash=unchecked((hash^c)*16777619);
        result=new Layout{fields=fields,signature=hash,size=4+fields.Sum(f=>Size(f.FieldType))};cached.Add(t,result);return result;
    }
    internal static byte[] Write(Buildable b)
    {
        var l=Get(b.GetType());
        using(var s=new MemoryStream(l.size))using(var w=new BinaryWriter(s))
        {
            w.Write(l.signature);
            foreach(var f in l.fields)
            {
                var t=f.FieldType;object v=f.GetValue(b);
                if(t==typeof(float))w.Write((float)v-(deadlines.Contains(f.Name)?Time.time:0));
                else if(t==typeof(bool))w.Write((bool)v);
                else if(t==typeof(Vector3)){var p=(Vector3)v;w.Write(p.x);w.Write(p.y);w.Write(p.z);}
                else w.Write(Convert.ToInt32(v));
            }
            return s.ToArray();
        }
    }
    internal static void Validate(int kind,byte[] bytes)
    {
        var l=Get(Buildable.BehaviourType(kind));
        if(bytes==null || bytes.Length!=l.size || BitConverter.ToUInt32(bytes,0)!=l.signature)throw new InvalidDataException("Incompatible machine state.");
        using(var r=new BinaryReader(new MemoryStream(bytes,4,bytes.Length-4)))
        foreach(var f in l.fields)
        {
            var t=f.FieldType;
            if(t==typeof(float) || t==typeof(Vector3))
                for(int i=0;i<Size(t)/4;i++){float x=r.ReadSingle();if(float.IsNaN(x)||float.IsInfinity(x))throw new InvalidDataException("Invalid machine value.");}
            else if(t==typeof(bool)){if(r.ReadByte()>1)throw new InvalidDataException();}
            else {int v=r.ReadInt32();if(t.IsEnum && !Enum.IsDefined(t,v))throw new InvalidDataException();}
        }
    }
    internal static void Read(Buildable b,byte[] bytes)
    {
        using(var r=new BinaryReader(new MemoryStream(bytes,4,bytes.Length-4)))
        foreach(var f in Get(b.GetType()).fields)
        {
            var t=f.FieldType;object value;
            if(t==typeof(float))value=r.ReadSingle()+(deadlines.Contains(f.Name)?Time.time:0);
            else if(t==typeof(bool))value=r.ReadBoolean();
            else if(t==typeof(Vector3))value=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            else if(t.IsEnum)value=Enum.ToObject(t,r.ReadInt32());
            else value=r.ReadInt32();
            f.SetValue(b,value);
        }
    }
}
