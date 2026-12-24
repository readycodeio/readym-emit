using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.InteropServices;
using Debug = System.Diagnostics.Debug;

namespace ReadyM.Emit.Decompile
{
    internal interface IRuntimeSignatureResolver
    {
        Type ResolveInternalType(ref ByteReader reader);
    }

    internal static class SignatureUtils
    {
        public static LocalSignatureStruct ReadLocalSignature(ref ByteReader reader, IMetadataResolver resolver)
        {
            var localSig = reader.ReadByte();
            if (localSig != (byte)SignatureKind.LocalVariables)
                throw new BadImageFormatException("Invalid local signature.");

            var count = ReadCompressedUInt32(ref reader);
            if (count > reader.bytes.Length - reader.offset)
                throw new BadImageFormatException("Invalid local count.");
            var result = new LocalSignatureStruct()
            {
                locals = new TypeStruct[count],
                pinned = new bool[count],
            };

            for (var i = 0; i < count; i++)
            {
                if (reader.bytes[reader.offset] == (byte)SignatureTypeCode.Pinned)
                {
                    reader.ReadByte();
                    result.pinned[i] = true;
                }
                var localType = ReadTypeSignature(ref reader, resolver);
                result.locals[i] = localType;
            }

            return result;
        }

        // Based on https://github.com/MonoMod/MonoMod.Common/blob/fb7fed148af165905ee0f2db1bb4c78a0137fb89/...
        // .../Utils/ReflectionHelper.ParseCallSite.cs
        // which is based on https://github.com/jbevain/cecil/blob/96026325ee1cb6627a3e4a32b924ab2905f02553/...
        // .../Mono.Cecil/AssemblyReader.cs#L3448
        public static CallSiteStruct ReadCallSite(ref ByteReader reader, IMetadataResolver resolver)
        {
            // Based on https://github.com/jbevain/cecil/blob/96026325ee1cb6627a3e4a32b924ab2905f02553/...
            // .../Mono.Cecil/AssemblyReader.cs#L3448

            return ReadMethodSignature(ref reader, resolver);
        }

        public static CallSiteStruct ReadMethodSignature(ref ByteReader reader, IMetadataResolver resolver)
        {
            var callsite = new CallSiteStruct(parameters: new List<TypeStruct>());
            var callConv = reader.ReadByte();

            if ((callConv & 0x20) != 0)
            {
                callsite.hasThis = true;
                callConv = (byte)(callConv & ~0x20);
            }

            if ((callConv & 0x40) != 0)
            {
                callsite.explicitThis = true;
                callConv = (byte)(callConv & ~0x40);
            }

            if (callConv > 4)
                throw new NotSupportedException($"Unsupported call-site calling convention 0x{callConv:x2}.");
            callsite.managed = callConv == 0;
            callsite.callingConv = (CallingConvention)(callConv + 1);

            var paramCount = ReadCompressedUInt32(ref reader);

            callsite.returnType = ReadTypeSignature(ref reader, resolver);

            for (var i = 0; i < paramCount; i++)
            {
                callsite.parameters.Add(ReadTypeSignature(ref reader, resolver));
            }

            return callsite;
        }

        public static TypeStruct GetTypeDefOrRef(ref ByteReader reader, IMetadataResolver resolver)
        {
            var tokenData = ReadCompressedUInt32(ref reader);

            var row = (int)(tokenData >> 2);
            if (row is 0 or > 0x00ffffff)
                throw new BadImageFormatException("Invalid type token row.");
            var table = (tokenData & 3) switch
            {
                0 => TableIndex.TypeDef,
                1 => TableIndex.TypeRef,
                2 => TableIndex.TypeSpec,
                _ => throw new BadImageFormatException("Invalid type token tag.")
            };

            var token = MetadataTokens.GetToken(MetadataTokens.EntityHandle(table, row));
            return new TypeStruct(resolver.ResolveType(token));
        }

        public static TypeStruct ReadTypeSignature(ref ByteReader reader, IMetadataResolver resolver)
        {
            var marker = reader.ReadByte();
            // The raw signature distinguishes class and value type before normalization to TypeHandle.
            if (marker is (byte)SignatureTypeKind.Class or (byte)SignatureTypeKind.ValueType)
                return GetTypeDefOrRef(ref reader, resolver);

            var eType = (SignatureTypeCode)marker;
            switch (eType)
            {
                case SignatureTypeCode.Pointer:
                {
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddPtrMod();
                    return result;
                }
                case SignatureTypeCode.FunctionPointer:
                {
                    var callsite = ReadMethodSignature(ref reader, resolver);
                    // Reflection cannot construct function pointer types from a signature. Keep the call site as a modifier.
                    return new TypeStruct()
                    {
                        type = typeof(IntPtr),
                        mods = new List<TypeModStruct>()
                        {
                            TypeModStruct.FuncPtr(callsite)
                        }
                    };
                }
                case SignatureTypeCode.ByReference:
                {
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddByRefMod();
                    return result;
                }
                case (SignatureTypeCode)0x21 when resolver is IRuntimeSignatureResolver runtime:
                    return new TypeStruct(runtime.ResolveInternalType(ref reader));
                case SignatureTypeCode.GenericTypeInstance:
                {
                    var definition = ReadTypeSignature(ref reader, resolver).ToType(out _);
                    var arity = ReadCompressedUInt32(ref reader);
                    if (!definition.IsGenericTypeDefinition || arity != definition.GetGenericArguments().Length)
                        throw new BadImageFormatException($"Invalid generic type signature for {definition}.");
                    var arguments = new Type[arity];
                    for (int i = 0; i < arguments.Length; i++)
                        arguments[i] = ReadTypeSignature(ref reader, resolver).ToType(out _);
                    return new TypeStruct(definition.MakeGenericType(arguments));
                }
                case SignatureTypeCode.SZArray:
                {
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddArrayMod();
                    return result;
                }
                case SignatureTypeCode.Array:
                {
                    var result = ReadTypeSignature(ref reader, resolver);

                    var rank = ReadCompressedUInt32(ref reader);

                    // The following information cannot be used with System.Reflection,
                    // but it still needs to be skipped over.
                    var sizes = ReadCompressedUInt32(ref reader);
                    for (var i = 0; i < sizes; i++)
                    {
                        _ = ReadCompressedUInt32(ref reader);
                    }

                    var lowBounds = ReadCompressedUInt32(ref reader);
                    for (var i = 0; i < lowBounds; i++)
                    {
                        _ = ReadCompressedInt32(ref reader);
                    }

                    result.AddArrayMod((int) rank);
                    return result;
                }
                case SignatureTypeCode.OptionalModifier:
                {
                    var modType = GetTypeDefOrRef(ref reader, resolver);
                    Debug.Assert(!modType.HasMods());
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddOptMod(modType.type);
                    return result;
                }
                case SignatureTypeCode.RequiredModifier:
                {
                    var modType = GetTypeDefOrRef(ref reader, resolver);
                    Debug.Assert(!modType.HasMods());
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddReqMod(modType.type);
                    return result;
                }
                case SignatureTypeCode.GenericTypeParameter:
                case SignatureTypeCode.GenericMethodParameter:
                    throw new NotSupportedException($"Unsupported generic callsite element: {eType}");
                case SignatureTypeCode.Object:
                    return new TypeStruct(typeof(object));
                case SignatureTypeCode.Void:
                    return new TypeStruct(typeof(void));
                case SignatureTypeCode.TypedReference:
                    return new TypeStruct(typeof(TypedReference));
                case SignatureTypeCode.IntPtr:
                    return new TypeStruct(typeof(IntPtr));
                case SignatureTypeCode.UIntPtr:
                    return new TypeStruct(typeof(UIntPtr));
                case SignatureTypeCode.Boolean:
                    return new TypeStruct(typeof(bool));
                case SignatureTypeCode.Char:
                    return new TypeStruct(typeof(char));
                case SignatureTypeCode.SByte:
                    return new TypeStruct(typeof(sbyte));
                case SignatureTypeCode.Byte:
                    return new TypeStruct(typeof(byte));
                case SignatureTypeCode.Int16:
                    return new TypeStruct(typeof(short));
                case SignatureTypeCode.UInt16:
                    return new TypeStruct(typeof(ushort));
                case SignatureTypeCode.Int32:
                    return new TypeStruct(typeof(int));
                case SignatureTypeCode.UInt32:
                    return new TypeStruct(typeof(uint));
                case SignatureTypeCode.Int64:
                    return new TypeStruct(typeof(long));
                case SignatureTypeCode.UInt64:
                    return new TypeStruct(typeof(ulong));
                case SignatureTypeCode.Single:
                    return new TypeStruct(typeof(float));
                case SignatureTypeCode.Double:
                    return new TypeStruct(typeof(double));
                case SignatureTypeCode.String:
                    return new TypeStruct(typeof(string));
                default:
                    throw new NotSupportedException($"Unsupported callsite element: {eType}");
            }
        }

        public static uint ReadCompressedUInt32(ref ByteReader r)
        {
            var first = r.ReadByte();
            if ((first & 0x80) == 0)
                return first;

            if ((first & 0x40) == 0)
                return ((uint)(first & ~0x80) << 8)
                       | r.ReadByte();

            if ((first & 0x20) != 0)
                throw new BadImageFormatException("Invalid compressed unsigned integer.");
            return ((uint)(first & ~0xc0) << 24)
                   | (uint)r.ReadByte() << 16
                   | (uint)r.ReadByte() << 8
                   | r.ReadByte();
        }

        public static int ReadCompressedInt32(ref ByteReader r)
        {
            var b = r.ReadByte();
            _ = r.Seek(-1, SeekOrigin.Current);
            var u = (int) ReadCompressedUInt32(ref r);
            var v = u >> 1;
            if ((u & 1) == 0)
                return v;

            switch (b & 0xc0)
            {
                case 0:
                case 0x40:
                    return v - 0x40;

                case 0x80:
                    return v - 0x2000;

                default:
                    return v - 0x10000000;
            }
        }
    }
}
