using System;
using System.IO;
using System.Collections.Generic;

namespace EngineerDefense.Coop
{
    public struct BuildingState
    {
        public long Id;
        public int Kind;
        public int Team;
        public int Level;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public long LinkA;
        public long LinkB;
    }

    public struct ResourceState
    {
        public long Id;
        public long From;
        public long To;
        public int Kind;
        public int Amount;
        public float Progress;
    }

    public struct ZombieState
    {
        public long Id;
        public int Kind;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public float Health;
        public int Action;
        public long Target;
        public float ActionTime;
    }

    public struct MachineState
    {
        public long Id;
        public int State;
        public int Input;
        public int Output;
        public int Fuel;
        public float Progress;
    }

    public struct GridState
    {
        public long Id;
        public long NodeA;
        public long NodeB;
        public float Watts;
        public float MaxWatts;
        public float CableLoss;
    }

    public struct PlayerState
    {
        public ulong SteamId;
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public float Pitch;
        public float Vx;
        public float Vy;
        public float Vz;
        public int Motion;
        public float Health;
        public int Metal;
        public int Oil;
        public int Petrol;
        public int Ammo;
    }

    public struct DamageState
    {
        public long Id;
        public float Health;
        public bool Destroyed;
    }

    // A checkpoint replaces the previous world, so omission removes an entity or connection.
    public sealed class WorldCheckpoint
    {
        public long Tick, NextEntityId, RandomState;
        public int Wave;
        public float WaveTime;
        public BuildingState[] BuildingRows = new BuildingState[0];
        public ResourceState[] ResourceRows = new ResourceState[0];
        public ZombieState[] ZombieRows = new ZombieState[0];
        public MachineState[] MachineRows = new MachineState[0];
        public GridState[] GridRows = new GridState[0];
        public PlayerState[] PlayerRows = new PlayerState[0];
        public DamageState[] DamageRows = new DamageState[0];
        // Additional deterministic simulation state supplied by the game adapter.
        public SortedDictionary<string,SystemState> Systems = new SortedDictionary<string,SystemState>(StringComparer.Ordinal);
    }

    internal static class WorldCodec
    {
        internal const int MaxBytes = 64 * 1024 * 1024;
        const int MaxRows = 65536;
        static void CheckCount(int count) { if (count < 0 || count > MaxRows) throw new InvalidDataException("Invalid entity count"); }
        static float Finite(BinaryReader r) { float f = r.ReadSingle(); if(float.IsInfinity(f) || float.IsNaN(f)) throw new InvalidDataException("Invalid coordinate"); return f; }
        internal static byte[] Encode(WorldCheckpoint s)
        {
            using (var stream = new MemoryStream()) using (var w = new BinaryWriter(stream))
            {
                w.Write(s.Tick); w.Write(s.NextEntityId); w.Write(s.RandomState); w.Write(s.Wave); w.Write(s.WaveTime);
                CheckCount(s.BuildingRows.Length);
                w.Write(s.BuildingRows.Length);
                foreach (var row in s.BuildingRows)
                {
                    w.Write(row.Id);
                    w.Write(row.Kind);
                    w.Write(row.Team);
                    w.Write(row.Level);
                    w.Write(row.X);
                    w.Write(row.Y);
                    w.Write(row.Z);
                    w.Write(row.Yaw);
                    w.Write(row.LinkA);
                    w.Write(row.LinkB);
                }
                CheckCount(s.ResourceRows.Length);
                w.Write(s.ResourceRows.Length);
                foreach (var row in s.ResourceRows)
                {
                    w.Write(row.Id);
                    w.Write(row.From);
                    w.Write(row.To);
                    w.Write(row.Kind);
                    w.Write(row.Amount);
                    w.Write(row.Progress);
                }
                CheckCount(s.ZombieRows.Length);
                w.Write(s.ZombieRows.Length);
                foreach (var row in s.ZombieRows)
                {
                    w.Write(row.Id);
                    w.Write(row.Kind);
                    w.Write(row.X);
                    w.Write(row.Y);
                    w.Write(row.Z);
                    w.Write(row.Yaw);
                    w.Write(row.Health);
                    w.Write(row.Action);
                    w.Write(row.Target);
                    w.Write(row.ActionTime);
                }
                CheckCount(s.MachineRows.Length);
                w.Write(s.MachineRows.Length);
                foreach (var row in s.MachineRows)
                {
                    w.Write(row.Id);
                    w.Write(row.State);
                    w.Write(row.Input);
                    w.Write(row.Output);
                    w.Write(row.Fuel);
                    w.Write(row.Progress);
                }
                CheckCount(s.GridRows.Length);
                w.Write(s.GridRows.Length);
                foreach (var row in s.GridRows)
                {
                    w.Write(row.Id);
                    w.Write(row.NodeA);
                    w.Write(row.NodeB);
                    w.Write(row.Watts);
                    w.Write(row.MaxWatts);
                    w.Write(row.CableLoss);
                }
                CheckCount(s.PlayerRows.Length);
                w.Write(s.PlayerRows.Length);
                foreach (var row in s.PlayerRows)
                {
                    w.Write(row.SteamId);
                    w.Write(row.X);
                    w.Write(row.Y);
                    w.Write(row.Z);
                    w.Write(row.Yaw);
                    w.Write(row.Pitch);
                    w.Write(row.Vx);
                    w.Write(row.Vy);
                    w.Write(row.Vz);
                    w.Write(row.Motion);
                    w.Write(row.Health);
                    w.Write(row.Metal);
                    w.Write(row.Oil);
                    w.Write(row.Petrol);
                    w.Write(row.Ammo);
                }
                CheckCount(s.DamageRows.Length);
                w.Write(s.DamageRows.Length);
                foreach (var row in s.DamageRows)
                {
                    w.Write(row.Id);
                    w.Write(row.Health);
                    w.Write(row.Destroyed);
                }
                WorldSystems.Write(w,s);
                if (stream.Length>MaxBytes) throw new InvalidDataException("Checkpoint too large");
                return stream.ToArray();
            }
        }
        internal static WorldCheckpoint Decode(byte[] data)
        {
            using (var stream = new MemoryStream(data)) using (var r = new BinaryReader(stream))
            {
                var s = new WorldCheckpoint { Tick=r.ReadInt64(), NextEntityId=r.ReadInt64(), RandomState=r.ReadInt64(), Wave=r.ReadInt32(), WaveTime=Finite(r) };
                int count;
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 52 > stream.Length-stream.Position) throw new InvalidDataException();
                s.BuildingRows = new BuildingState[count];
                for (int i=0; i<count; i++) s.BuildingRows[i] = new BuildingState
                {
                    Id = r.ReadInt64(),
                    Kind = r.ReadInt32(),
                    Team = r.ReadInt32(),
                    Level = r.ReadInt32(),
                    X = Finite(r),
                    Y = Finite(r),
                    Z = Finite(r),
                    Yaw = Finite(r),
                    LinkA = r.ReadInt64(),
                    LinkB = r.ReadInt64()
                };
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 36 > stream.Length-stream.Position) throw new InvalidDataException();
                s.ResourceRows = new ResourceState[count];
                for (int i=0; i<count; i++) s.ResourceRows[i] = new ResourceState
                {
                    Id = r.ReadInt64(),
                    From = r.ReadInt64(),
                    To = r.ReadInt64(),
                    Kind = r.ReadInt32(),
                    Amount = r.ReadInt32(),
                    Progress = Finite(r)
                };
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 48 > stream.Length-stream.Position) throw new InvalidDataException();
                s.ZombieRows = new ZombieState[count];
                for (int i=0; i<count; i++) s.ZombieRows[i] = new ZombieState
                {
                    Id = r.ReadInt64(),
                    Kind = r.ReadInt32(),
                    X = Finite(r),
                    Y = Finite(r),
                    Z = Finite(r),
                    Yaw = Finite(r),
                    Health = Finite(r),
                    Action = r.ReadInt32(),
                    Target = r.ReadInt64(),
                    ActionTime = Finite(r)
                };
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 28 > stream.Length-stream.Position) throw new InvalidDataException();
                s.MachineRows = new MachineState[count];
                for (int i=0; i<count; i++) s.MachineRows[i] = new MachineState
                {
                    Id = r.ReadInt64(),
                    State = r.ReadInt32(),
                    Input = r.ReadInt32(),
                    Output = r.ReadInt32(),
                    Fuel = r.ReadInt32(),
                    Progress = Finite(r)
                };
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 36 > stream.Length-stream.Position) throw new InvalidDataException();
                s.GridRows = new GridState[count];
                for (int i=0; i<count; i++) s.GridRows[i] = new GridState
                {
                    Id = r.ReadInt64(),
                    NodeA = r.ReadInt64(),
                    NodeB = r.ReadInt64(),
                    Watts = Finite(r),
                    MaxWatts = Finite(r),
                    CableLoss = Finite(r)
                };
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 64 > stream.Length-stream.Position) throw new InvalidDataException();
                s.PlayerRows = new PlayerState[count];
                for (int i=0; i<count; i++) s.PlayerRows[i] = new PlayerState
                {
                    SteamId = r.ReadUInt64(),
                    X = Finite(r),
                    Y = Finite(r),
                    Z = Finite(r),
                    Yaw = Finite(r),
                    Pitch = Finite(r),
                    Vx = Finite(r),
                    Vy = Finite(r),
                    Vz = Finite(r),
                    Motion = r.ReadInt32(),
                    Health = Finite(r),
                    Metal = r.ReadInt32(),
                    Oil = r.ReadInt32(),
                    Petrol = r.ReadInt32(),
                    Ammo = r.ReadInt32()
                };
                count=r.ReadInt32(); CheckCount(count);
                if ((long)count * 13 > stream.Length-stream.Position) throw new InvalidDataException();
                s.DamageRows = new DamageState[count];
                for (int i=0; i<count; i++) s.DamageRows[i] = new DamageState
                {
                    Id = r.ReadInt64(),
                    Health = Finite(r),
                    Destroyed = r.ReadBoolean()
                };
                WorldSystems.Read(r,s);
                if(stream.Position!=stream.Length) throw new InvalidDataException();
                return s;
            }
        }
    }
}
