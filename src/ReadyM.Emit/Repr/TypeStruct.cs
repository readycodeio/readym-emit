using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Mono.Cecil;
using ParameterAttributes = System.Reflection.ParameterAttributes;
using PointerType = Mono.Cecil.PointerType;
using Debug = System.Diagnostics.Debug;

namespace ReadyM.Emit
{
    public struct TypeStruct
    {
        public Type type;
        public List<TypeModStruct> mods;

        public TypeStruct(Type type)
        {
            this.type = type;
            mods = null;
        }

        public bool HasMods()
            => mods is { Count: > 0 };

        public void AddMod(TypeModStruct mod)
        {
            if (mods == null)
                mods = new List<TypeModStruct>();
            mods.Add(mod);
        }

        public void AddByRefMod()
            => AddMod(TypeModStruct.ByRef());

        public void AddPtrMod()
            => AddMod(TypeModStruct.Ptr());

        public void AddArrayMod()
            => AddMod(TypeModStruct.Array());

        public void AddArrayMod(int rank)
            => AddMod(TypeModStruct.RankedArray(rank));

        public void AddOptMod(Type modType)
            => AddMod(TypeModStruct.OptMod(modType));

        public void AddReqMod(Type modType)
            => AddMod(TypeModStruct.ReqMod(modType));

        public Type ToType(out ParameterAttributes attrs)
        {
            var result = type;
            attrs = ParameterAttributes.None;
            if (mods != null)
            {
                for (var i = 0; i < mods.Count; i++)
                {
                    var mod = mods[i];
                    switch (mod.kind)
                    {
                        case TypeModKind.ByRef:
                            result = result.MakeByRefType();
                            break;
                        case TypeModKind.Ptr:
                            result = result.MakePointerType();
                            break;
                        case TypeModKind.Array:
                            result = result.MakeArrayType();
                            break;
                        case TypeModKind.RankedArray:
                            result = result.MakeArrayType(mod.arrayRank);
                            break;
                        case TypeModKind.FuncPtr:
                            // NOTE: result already an IntPtr type
                            Debug.Assert(result == typeof(IntPtr));
                            break;
                        case TypeModKind.OptMod:
                        case TypeModKind.ReqMod:
                            if (mod.modType == typeof(OutAttribute))
                            {
                                attrs |= ParameterAttributes.Out;
                            }
                            if (mod.modType == typeof(InAttribute))
                            {
                                attrs |= ParameterAttributes.In;
                            }
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
            }
            return result;
        }

        public TypeReference ToCilTypeRef(out Mono.Cecil.ParameterAttributes attrs, ModuleDefinition moduleDef)
        {
            var result = moduleDef.ImportReference(type);
            attrs = Mono.Cecil.ParameterAttributes.None;
            if (mods != null)
            {
                for (var i = 0; i < mods.Count; i++)
                {
                    var mod = mods[i];
                    switch (mod.kind)
                    {
                        case TypeModKind.ByRef:
                            result = new ByReferenceType(result);
                            break;
                        case TypeModKind.Ptr:
                            result = new PointerType(result);
                            break;
                        case TypeModKind.Array:
                            result = new ArrayType(result);
                            break;
                        case TypeModKind.RankedArray:
                            result = new ArrayType(result, mod.arrayRank);
                            break;
                        case TypeModKind.FuncPtr:
                            // NOTE: result already an IntPtr type
                            Debug.Assert(result.MetadataType == MetadataType.IntPtr);
                            break;
                        case TypeModKind.OptMod:
                        case TypeModKind.ReqMod:
                            if (mod.modType == typeof(OutAttribute))
                            {
                                attrs |= Mono.Cecil.ParameterAttributes.Out;
                            }
                            else if (mod.modType == typeof(InAttribute))
                            {
                                attrs |= Mono.Cecil.ParameterAttributes.In;
                            }
                            else
                            {
                                var modifier = moduleDef.ImportReference(mod.modType);
                                result = mod.kind == TypeModKind.ReqMod
                                    ? new RequiredModifierType(modifier, result)
                                    : new OptionalModifierType(modifier, result);
                            }
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
            }
            return result;
        }
    }
}
