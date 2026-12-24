using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ReadyM.Emit
{
    public struct CallSiteStruct
    {
        public bool managed;
        public bool hasThis;
        public bool explicitThis;
        public CallingConvention callingConv;
        public TypeStruct returnType;
        public readonly List<TypeStruct> parameters;

        public CallSiteStruct() : this(hasThis: false) { }

        public CallSiteStruct(bool hasThis = false, bool explicitThis = false,
            CallingConvention callingConv = CallingConvention.Winapi, List<TypeStruct> parameters = null,
            TypeStruct returnType = default, bool managed = false)
        {
            if (returnType.type == null)
                returnType.type = typeof(void);
            this.returnType = returnType;
            this.managed = managed;
            this.hasThis = hasThis;
            this.explicitThis = explicitThis;
            this.callingConv = callingConv;
            this.parameters = parameters ?? new List<TypeStruct>();
        }
    }
}
