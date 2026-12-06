using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EngineerDefense.Coop
{
    // Each module owns its binary format and stable identifier, including runtime-loaded mods.
    // Snapshot the simulation at an end-of-tick boundary, including queued events and pending timers.
    public interface IWorldSystem
    {
        string Key { get; }
        ushort Schema { get; }
        byte[] Capture();
        // Decode and validate without mutating the world. Return a nonthrowing commit for the staged state.
        Action PrepareRestore(byte[] bytes);
    }

    public sealed class SystemState
    {
        public readonly ushort Schema;
        public readonly byte[] Bytes;
        public SystemState(ushort schema, byte[] bytes)
        {
            if (schema==0 || bytes==null) throw new ArgumentException("Invalid system state.");
            Schema=schema; Bytes=bytes;
        }
    }

    public sealed class WorldSystems
    {
        readonly SortedDictionary<string,IWorldSystem> systems=new SortedDictionary<string,IWorldSystem>(StringComparer.Ordinal);

        public void Register(IWorldSystem system)
        {
            if (system==null || !ValidKey(system.Key) || system.Schema==0) throw new ArgumentException("Invalid world system.");
            systems.Add(system.Key,system);
        }

        public void Capture(WorldCheckpoint tick)
        {
            var state=new SortedDictionary<string,SystemState>(StringComparer.Ordinal);
            foreach(var item in systems) state.Add(item.Key,new SystemState(item.Value.Schema,item.Value.Capture()));
            tick.Systems=state;
        }

        public Action Prepare(WorldCheckpoint tick)
        {
            if (tick.Systems.Count!=systems.Count) throw new InvalidDataException("Different world system manifests.");
            var staged=new List<Action>();
            foreach(var item in systems)
            {
                SystemState payload;
                if (!tick.Systems.TryGetValue(item.Key,out payload) || payload.Schema!=item.Value.Schema)
                    throw new InvalidDataException("Incompatible world system: "+item.Key);
                Action install=item.Value.PrepareRestore(payload.Bytes);
                if (install==null) throw new InvalidDataException("World system rejected restore: "+item.Key);
                staged.Add(install);
            }
            return () => { foreach(var install in staged) install(); };
        }

        internal static bool ValidKey(string name)
        {
            if (String.IsNullOrEmpty(name) || name.Length>128) return false;
            foreach(char c in name)
                if (!(c>='a' && c<='z') && !(c>='0' && c<='9') && c!='.' && c!='-' && c!='_') return false;
            return true;
        }

        internal static void Write(BinaryWriter w, WorldCheckpoint world)
        {
            if (world.Systems.Count>65535) throw new InvalidDataException("Too many world systems.");
            w.Write(world.Systems.Count);
            foreach(var item in world.Systems)
            {
                if (!ValidKey(item.Key) || item.Value==null || item.Value.Bytes.Length>WorldCodec.MaxBytes-w.BaseStream.Position-140)
                    throw new InvalidDataException("Invalid world section.");
                var key=Encoding.ASCII.GetBytes(item.Key);
                w.Write((byte)key.Length); w.Write(key); w.Write(item.Value.Schema);
                w.Write(item.Value.Bytes.Length); w.Write(item.Value.Bytes);
            }
        }

        internal static void Read(BinaryReader r, WorldCheckpoint world)
        {
            var stream=r.BaseStream;
            int count=r.ReadInt32();
            if (count<0 || count>65535 || (long)count*8>stream.Length-stream.Position) throw new InvalidDataException();
            for(int i=0;i<count;i++)
            {
                int length=r.ReadByte();
                if(length<1 || length>128) throw new InvalidDataException();
                string key=Encoding.ASCII.GetString(r.ReadBytes(length));
                ushort schema=r.ReadUInt16();
                int size=r.ReadInt32();
                if (!ValidKey(key) || schema==0 || size<0 || size>stream.Length-stream.Position || world.Systems.ContainsKey(key))
                    throw new InvalidDataException("Invalid world section.");
                world.Systems.Add(key,new SystemState(schema,r.ReadBytes(size)));
            }
        }
    }

    // A concrete, mutable world for the code-only simulation. Removing an entry before Capture
    // removes it on the next installed tick. Modules register once during world construction.
    public sealed class SharedSimulation : ICoopWorld
    {
        public readonly WorldSystems Systems = new WorldSystems();
        public readonly WorldRecords Records = new WorldRecords();
        public WorldCheckpoint Current { get; private set; }
        public bool Authoritative { get; private set; }
        readonly Action<ulong,PlayerCommand> command;
        readonly Action<bool> roleChanged;

        public SharedSimulation(WorldCheckpoint initial, Action<ulong,PlayerCommand> apply, Action<bool> changeRole)
        {
            Systems.Register(Records);
            Current=initial ?? throw new ArgumentNullException("initial");
            command=apply ?? throw new ArgumentNullException("apply");
            roleChanged=changeRole ?? throw new ArgumentNullException("changeRole");
        }
        public WorldCheckpoint Capture(){Systems.Capture(Current);return Current;}
        public void Install(WorldCheckpoint next)
        {
            var commit=Systems.Prepare(next);
            commit();
            Current=next;
        }
        public void SetAuthority(bool value){Authoritative=value;roleChanged(value);}
        public void ApplyCommand(ulong player,PlayerCommand input){if(Authoritative)command(player,input);}
    }
}
