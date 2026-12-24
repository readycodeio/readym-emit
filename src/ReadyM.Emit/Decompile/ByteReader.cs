using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace ReadyM.Emit.Decompile
{
    public struct ByteReader
    {
        public readonly byte[] bytes;
        public int offset;

        public ByteReader(byte[] bytes)
        {
            this.bytes = bytes;
            offset = 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short ReadInt16()
        {
            var result = BitConverter.ToInt16(bytes, offset);
            offset += 2;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ushort ReadUInt16()
        {
            var result = BitConverter.ToUInt16(bytes, offset);
            offset += 2;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ReadInt32()
        {
            var result = BitConverter.ToInt32(bytes, offset);
            offset += 4;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint ReadUInt32()
        {
            var result = BitConverter.ToUInt32(bytes, offset);
            offset += 4;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long ReadInt64()
        {
            var result = BitConverter.ToInt64(bytes, offset);
            offset += 8;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ulong ReadUInt64()
        {
            var result = BitConverter.ToUInt64(bytes, offset);
            offset += 8;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public sbyte ReadSByte()
            => (sbyte) bytes[offset++];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public byte ReadByte()
            => (byte) bytes[offset++];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float ReadFloat()
        {
            var result = BitConverter.ToSingle(bytes, offset);
            offset += 4;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double ReadDouble()
        {
            var result = BitConverter.ToDouble(bytes, offset);
            offset += 8;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool EndOfStream()
            => offset >= bytes.Length;

        public int Seek(int offset, SeekOrigin origin)
        {
            switch (origin)
            {
                case SeekOrigin.Begin:
                    this.offset = offset;
                    break;
                case SeekOrigin.Current:
                    this.offset += offset;
                    break;
                case SeekOrigin.End:
                    this.offset = bytes.Length + offset;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(origin), origin, null);
            }
            return this.offset;
        }
    }
}
