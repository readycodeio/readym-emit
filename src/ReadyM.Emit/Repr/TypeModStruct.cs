using System;
using System.Runtime.InteropServices;

namespace ReadyM.Emit
{
    public struct TypeModStruct
    {
        public TypeModKind kind;
        public int arrayRank;
        public Type modType;
        public CallSiteStruct callsite;

        public static TypeModStruct ByRef()
            => new TypeModStruct()
            {
                kind = TypeModKind.ByRef,
            };

        public static TypeModStruct Ptr()
            => new TypeModStruct()
            {
                kind = TypeModKind.Ptr,
            };

        public static TypeModStruct Array()
            => new TypeModStruct()
            {
                kind = TypeModKind.Array,
            };

        public static TypeModStruct RankedArray(int rank)
            => new TypeModStruct()
            {
                kind = TypeModKind.RankedArray,
                arrayRank = rank,
            };

        public static TypeModStruct OptMod(Type modType)
            => new TypeModStruct()
            {
                kind = TypeModKind.OptMod,
                modType = modType,
            };

        public static TypeModStruct ReqMod(Type modType)
            => new TypeModStruct()
            {
                kind = TypeModKind.ReqMod,
                modType = modType,
            };

        public static TypeModStruct FuncPtr(CallSiteStruct callsite)
            => new TypeModStruct()
            {
                kind = TypeModKind.FuncPtr,
                callsite = callsite,
            };

        public static TypeModStruct InParam()
            => OptMod(typeof(InAttribute));

        public static TypeModStruct OutParam()
            => OptMod(typeof(OutAttribute));
    }
}
