using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace EngineerDefense.Coop
{
    // Single authoritative store for dynamically created entity, global and event records.
    // A record type does not require a protocol change or registration on either peer.
    // Use entity ID 0 for a singleton; all other IDs must be persistent across host migration.
    public sealed class WorldRecords : IWorldSystem
    {
        public string Key { get { return "game.records"; } }
        public ushort Schema { get { return 1; } }

        struct Address : IComparable<Address>
        {
            internal string Kind;
            internal ulong Id;
            public int CompareTo(Address other)
            {
                int c=StringComparer.Ordinal.Compare(Kind,other.Kind);
                return c!=0?c:Id.CompareTo(other.Id);
            }
        }

        SortedDictionary<Address,SystemState> values=new SortedDictionary<Address,SystemState>();
        public void Put(string kind, ulong entity, ushort schema, byte[] completeState)
        {
            if(!WorldSystems.ValidKey(kind) || completeState==null || completeState.Length>WorldCodec.MaxBytes)
                throw new ArgumentException("Invalid shared record.");
            values[new Address{Kind=kind,Id=entity}]=new SystemState(schema,(byte[])completeState.Clone());
        }
        public bool Remove(string kind, ulong entity){return values.Remove(new Address{Kind=kind,Id=entity});}
        public bool TryRead(string kind, ulong entity, out SystemState value)
        {
            SystemState stored;
            if(values.TryGetValue(new Address{Kind=kind,Id=entity},out stored))
            {
                value=new SystemState(stored.Schema,(byte[])stored.Bytes.Clone());
                return true;
            }
            value=null; return false;
        }

        public void Visit(Action<string,ulong,ushort,byte[]> read)
        {
            foreach(var item in values) read(item.Key.Kind,item.Key.Id,item.Value.Schema,(byte[])item.Value.Bytes.Clone());
        }

        public byte[] Capture()
        {
            using(var stream=new MemoryStream()) using(var w=new BinaryWriter(stream))
            {
                w.Write(values.Count);
                foreach(var entry in values)
                {
                    var key=Encoding.ASCII.GetBytes(entry.Key.Kind);
                    if(stream.Length+15+key.Length+entry.Value.Bytes.Length>WorldCodec.MaxBytes) throw new InvalidDataException("World records too large.");
                    w.Write((byte)key.Length);w.Write(key);w.Write(entry.Key.Id);w.Write(entry.Value.Schema);
                    w.Write(entry.Value.Bytes.Length);w.Write(entry.Value.Bytes);
                }
                return stream.ToArray();
            }
        }

        public Action PrepareRestore(byte[] bytes)
        {
            var next=new SortedDictionary<Address,SystemState>();
            using(var stream=new MemoryStream(bytes)) using(var r=new BinaryReader(stream))
            {
                int count=r.ReadInt32();
                if(count<0 || (long)count*16>stream.Length-stream.Position) throw new InvalidDataException();
                for(int i=0;i<count;i++)
                {
                    int length=r.ReadByte();
                    if(length<1 || length>128)throw new InvalidDataException();
                    string kind=Encoding.ASCII.GetString(r.ReadBytes(length));
                    var address=new Address{Kind=kind,Id=r.ReadUInt64()};
                    ushort schema=r.ReadUInt16();int size=r.ReadInt32();
                    if(!WorldSystems.ValidKey(kind) || schema==0 || size<0 || size>stream.Length-stream.Position || next.ContainsKey(address))
                        throw new InvalidDataException("Invalid shared record.");
                    next.Add(address,new SystemState(schema,r.ReadBytes(size)));
                }
                if(stream.Position!=stream.Length)throw new InvalidDataException();
            }
            return ()=>values=next;
        }
    }
}
