using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Mono.Cecil;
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
            if (localSig != 0x07)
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
                if (reader.bytes[reader.offset] == 0x45) // ELEMENT_TYPE_PINNED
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

            var rid = tokenData >> 2;
            uint token;
            switch (tokenData & 3)
            {
                case 0:
                    token = (uint)TokenType.TypeDef | rid;
                    break;

                case 1:
                    token = (uint)TokenType.TypeRef | rid;
                    break;

                case 2:
                    token = (uint)TokenType.TypeSpec | rid;
                    break;

                default:
                    token = 0;
                    break;
            }

            return new TypeStruct()
            {
                type = resolver.ResolveType((int) token),
            };
        }

        public static TypeStruct ReadTypeSignature(ref ByteReader reader, IMetadataResolver resolver)
        {
            var eType = (MetadataType) reader.ReadByte();
            switch (eType)
            {
                case MetadataType.ValueType:
                case MetadataType.Class:
                {
                    return GetTypeDefOrRef(ref reader, resolver);
                }
                case MetadataType.Pointer:
                {
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddPtrMod();
                    return result;
                }
                case MetadataType.FunctionPointer:
                {
                    var callsite = ReadMethodSignature(ref reader, resolver);
                    /* NOTE: Inline function pointer signatures cannot be made pointer / byref / array / ...
                     types themselves.
                     * That's because InlineSignature does not extend Type, unlike Cecil, where function pointers
                     are literal types.
                     * Unfortunately System.Reflection does not allow for creating function pointer types on demand.
                     * Maybe System.Reflection.Emit / Mono.Cecil can be used to emit those types instead?
                     * In the worst case, void* might be used instead of (fnptrtype)*
                     * -ade
                     */
                    return new TypeStruct()
                    {
                        type = typeof(IntPtr),
                        mods = new List<TypeModStruct>()
                        {
                            TypeModStruct.FuncPtr(callsite)
                        }
                    };
                }
                case MetadataType.ByReference:
                {
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddByRefMod();
                    return result;
                }
                case (MetadataType)0x21 when resolver is IRuntimeSignatureResolver runtime:
                    return new TypeStruct(runtime.ResolveInternalType(ref reader));
                case MetadataType.GenericInstance:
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
                case (MetadataType) 0x1d: // SzArray
                {
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddArrayMod();
                    return result;
                }
                case MetadataType.Array:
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
                case MetadataType.OptionalModifier:
                {
                    var modType = GetTypeDefOrRef(ref reader, resolver);
                    Debug.Assert(!modType.HasMods());
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddOptMod(modType.type);
                    return result;
                }
                case MetadataType.RequiredModifier:
                {
                    var modType = GetTypeDefOrRef(ref reader, resolver);
                    Debug.Assert(!modType.HasMods());
                    var result = ReadTypeSignature(ref reader, resolver);
                    result.AddReqMod(modType.type);
                    return result;
                }
                // System.Reflection lacks SentinelType.
                /*
                case MetadataType.Sentinel:
                    throw new NotSupportedException();
                */
                case MetadataType.Var:
                case MetadataType.MVar:
                    throw new NotSupportedException($"Unsupported generic callsite element: {eType}");
                case MetadataType.Object:
                    return new TypeStruct(typeof(object));
                case MetadataType.Void:
                    return new TypeStruct(typeof(void));
                case MetadataType.TypedByReference:
                    return new TypeStruct(typeof(TypedReference));
                case MetadataType.IntPtr:
                    return new TypeStruct(typeof(IntPtr));
                case MetadataType.UIntPtr:
                    return new TypeStruct(typeof(UIntPtr));
                case MetadataType.Boolean:
                    return new TypeStruct(typeof(bool));
                case MetadataType.Char:
                    return new TypeStruct(typeof(char));
                case MetadataType.SByte:
                    return new TypeStruct(typeof(sbyte));
                case MetadataType.Byte:
                    return new TypeStruct(typeof(byte));
                case MetadataType.Int16:
                    return new TypeStruct(typeof(short));
                case MetadataType.UInt16:
                    return new TypeStruct(typeof(ushort));
                case MetadataType.Int32:
                    return new TypeStruct(typeof(int));
                case MetadataType.UInt32:
                    return new TypeStruct(typeof(uint));
                case MetadataType.Int64:
                    return new TypeStruct(typeof(long));
                case MetadataType.UInt64:
                    return new TypeStruct(typeof(ulong));
                case MetadataType.Single:
                    return new TypeStruct(typeof(float));
                case MetadataType.Double:
                    return new TypeStruct(typeof(double));
                case MetadataType.String:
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
