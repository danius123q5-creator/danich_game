using System;
using System.IO;
using EngineerDefense.Coop;

public static partial class GameBootstrap
{
    // Runtime edits modify these vertices in place; the prefab or map seed alone cannot restore a dug crater.
    internal sealed class TerrainState : IWorldSystem
    {
        public string Key {get{return "defense.landscape";}}
        public ushort Schema {get{return 1;}}
        public byte[] Capture()
        {
            using(var s=new MemoryStream())using(var w=new BinaryWriter(s))
            {
                w.Write(MapVariant);
                int count=terrainMesh && terrainVerts!=null ? terrainVerts.Length : 0;
                w.Write(count);
                for(int i=0;i<count;i++)w.Write(terrainVerts[i].y);
                return s.ToArray();
            }
        }
        public Action PrepareRestore(byte[] bytes)
        {
            using(var s=new MemoryStream(bytes))using(var r=new BinaryReader(s))
            {
                int map=r.ReadInt32(),count=r.ReadInt32();
                if(map!=MapVariant || count!=(terrainMesh && terrainVerts!=null?terrainVerts.Length:0) || (long)count*4!=s.Length-s.Position)
                    throw new InvalidDataException("Different terrain topology.");
                var heights=new float[count];
                for(int i=0;i<count;i++){heights[i]=r.ReadSingle();if(!DefenseSceneState.Finite(heights[i]))throw new InvalidDataException("Invalid terrain vertex.");}
                return ()=>{
                    bool changed=false;
                    for(int i=0;i<heights.Length;i++)if(terrainVerts[i].y!=heights[i]){terrainVerts[i].y=heights[i];changed=true;}
                    if(changed)RefreshTerrainSurface();
                };
            }
        }
    }
    internal static void RefreshTerrainSurface()
    {
        terrainMesh.vertices=terrainVerts;terrainMesh.RecalculateNormals();terrainMesh.RecalculateBounds();
        terrainCol.sharedMesh=null;terrainCol.sharedMesh=terrainMesh;
    }
}
