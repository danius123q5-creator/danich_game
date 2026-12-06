using System;
using System.IO;
using System.IO.Compression;

namespace EngineerDefense.Coop
{
    // Independent compressed frames allow a standby peer to restore the last complete tick after an abrupt exit.
    internal static class CheckpointPacket
    {
        internal const int HeaderBytes=9;
        internal const int MaxBytes=WorldCodec.MaxBytes+HeaderBytes;
        static readonly uint[] table=BuildTable();
        static uint[] BuildTable()
        {
            var result=new uint[256];for(uint i=0;i<256;i++){uint v=i;for(int j=0;j<8;j++)v=(v&1)==0?v>>1:0xedb88320u^(v>>1);result[i]=v;}
            return result;
        }
        static uint Checksum(byte[] data)
        {
            uint c=0xffffffffu;foreach(byte b in data)c=table[(c^b)&255]^(c>>8);return ~c;
        }
        internal static byte[] Pack(WorldCheckpoint state,out int plainBytes)
        {
            byte[] raw=WorldCodec.Encode(state);plainBytes=raw.Length;
            using(var buffer=new MemoryStream())
            using(var writer=new BinaryWriter(buffer))
            {
                writer.Write((byte)0);writer.Write(raw.Length);writer.Write(Checksum(raw));writer.Flush();
                if(raw.Length>=4096)
                {
                    using(var zip=new DeflateStream(buffer,CompressionLevel.Fastest,true))zip.Write(raw,0,raw.Length);
                    if(buffer.Length<raw.Length+HeaderBytes)
                    {
                        buffer.Position=0;buffer.WriteByte(1);return buffer.ToArray();
                    }
                    buffer.SetLength(HeaderBytes);buffer.Position=HeaderBytes;
                }
                buffer.Write(raw,0,raw.Length);return buffer.ToArray();
            }
        }
        internal static WorldCheckpoint Unpack(byte[] frame)
        {
            if(frame==null || frame.Length<HeaderBytes || frame.Length>MaxBytes)throw new InvalidDataException("Invalid checkpoint frame.");
            using(var source=new MemoryStream(frame))using(var r=new BinaryReader(source))
            {
                byte format=r.ReadByte();int size=r.ReadInt32();uint sum=r.ReadUInt32();
                if(size<=0 || size>WorldCodec.MaxBytes || format>1 || (format==0 && source.Length-source.Position!=size))throw new InvalidDataException("Invalid checkpoint size.");
                byte[] raw=new byte[size];
                if(format==0)Buffer.BlockCopy(frame,HeaderBytes,raw,0,size);
                else using(var zip=new DeflateStream(source,CompressionMode.Decompress))
                {
                    int offset=0;while(offset<size){int read=zip.Read(raw,offset,size-offset);if(read==0)throw new InvalidDataException("Truncated checkpoint.");offset+=read;}
                    if(zip.ReadByte()!=-1)throw new InvalidDataException("Excess checkpoint data.");
                }
                if(Checksum(raw)!=sum)throw new InvalidDataException("Damaged checkpoint.");
                return WorldCodec.Decode(raw);
            }
        }
    }
}
