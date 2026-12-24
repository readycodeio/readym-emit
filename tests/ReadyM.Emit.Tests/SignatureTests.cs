using System;
using System.Collections.Generic;
using System.Reflection;
using ReadyM.Emit.Decompile;
using Xunit;

namespace ReadyM.Emit.Tests
{
    public class SignatureTests
    {
        private sealed class Resolver : IMetadataResolver
        {
            public Type ResolveType(int token) => token switch
            {
                0x01000001 => typeof(List<>),
                0x02000002 => typeof(DateTime),
                0x1b000020 => typeof(List<int>),
                _ => throw new InvalidOperationException($"Unexpected token 0x{token:x8}.")
            };

            public MemberInfo ResolveMember(int token) => throw new NotSupportedException();
            public MethodBase ResolveMethod(int token) => throw new NotSupportedException();
            public FieldInfo ResolveField(int token) => throw new NotSupportedException();
        }

        [Fact]
        public void ReadsClassAndValueTypeMarkersWithAllThreeTypeTokenTags()
        {
            var reader = new ByteReader([
                0x00, 0x01,                         // Managed call with one parameter
                0x15, 0x12, 0x05, 0x01, 0x11, 0x08, // List<DateTime> via TypeRef 1 and TypeDef 2
                0x10, 0x1d, 0x12, 0x80, 0x82        // ref List<int>[] via TypeSpec 32
            ]);

            var signature = SignatureUtils.ReadCallSite(ref reader, new Resolver());
            Assert.Equal(typeof(List<DateTime>), signature.returnType.ToType(out _));
            Assert.Equal(typeof(List<int>[]).MakeByRefType(), Assert.Single(signature.parameters).ToType(out _));
            Assert.True(reader.EndOfStream());
        }

        [Theory]
        [InlineData(0x21)] // CoreCLR internal handles require a trusted local signature.
        [InlineData(0x40)] // SignatureTypeCode.TypeHandle is a normalized code, never a raw marker.
        public void MetadataCannotSupplyRuntimeHandles(byte marker)
        {
            var reader = new ByteReader([marker]);
            Assert.Throws<NotSupportedException>(() => SignatureUtils.ReadTypeSignature(ref reader, new Resolver()));
        }

        [Fact]
        public void RejectsReservedTypeTokenTagBeforeResolution()
        {
            var reader = new ByteReader([0x12, 0x07]);
            Assert.Throws<BadImageFormatException>(() => SignatureUtils.ReadTypeSignature(ref reader, new Resolver()));
        }
    }
}
