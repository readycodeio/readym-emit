using System;
using System.Runtime.InteropServices;
using Mono.Cecil;
using Debug = System.Diagnostics.Debug;

namespace ReadyM.Emit.Compile
{
    internal static class CecilTypeExtensions
    {
        internal static TypeReference ToCilTypeRef(this TypeStruct source, out Mono.Cecil.ParameterAttributes attrs, ModuleDefinition moduleDef)
        {
            var result = moduleDef.ImportReference(source.type);
            var mods = source.mods;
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
