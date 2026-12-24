using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace ReadyM.Emit.Decompile
{
    internal static partial class ILDecompiler
    {
        private static readonly OpCode[] _oneByteOpcodes;
        private static readonly OpCode[] _twoByteOpcodes;

        static ILDecompiler()
        {
            _oneByteOpcodes = new OpCode[256];
            _twoByteOpcodes = new OpCode[256];

            var fields = typeof(OpCodes).GetFields(
                BindingFlags.Public | BindingFlags.Static
            );

            foreach (var field in fields)
            {
                var opcode = (OpCode) field.GetValue(null);
                if (opcode.OpCodeType == OpCodeType.Nternal)
                    continue;
                if (opcode.Size == 1)
                    _oneByteOpcodes[opcode.Value] = opcode;
                else
                    _twoByteOpcodes[opcode.Value & 0xff] = opcode;
            }
        }

        private interface ICodeResolver : IMetadataResolver
        {
            string ResolveString(int token);
            byte[] ResolveSignature(int token);
        }

        private sealed class MetadataResolver(ILMethod method, Module module) : ICodeResolver
        {
            public MemberInfo ResolveMember(int token) => method.ResolveMember(token, module);
            public Type ResolveType(int token) => method.ResolveType(token, module);
            public MethodBase ResolveMethod(int token) => method.ResolveMethod(token, module);
            public FieldInfo ResolveField(int token) => method.ResolveField(token, module);
            public string ResolveString(int token) => module.ResolveString(token);
            public byte[] ResolveSignature(int token) => module.ResolveSignature(token);
        }

        private struct Context
        {
            public ILMethod ilMethod;
            public ICodeResolver resolver;
            public ByteReader reader;
            public Dictionary<int, LabelHandle> byRawOffset;

            public LabelHandle GetLabelByRawOffset(int rawOffset)
            {
                if (!byRawOffset.TryGetValue(rawOffset, out var result))
                {
                    result = ilMethod.body.AddLabel();
                    byRawOffset.Add(rawOffset, result);
                }
                return result;
            }

            // Region ends are exclusive. A handler can end one past the last instruction.
            public LabelHandle Boundary(int offset)
            {
                if (offset == reader.bytes.Length && !byRawOffset.ContainsKey(offset))
                {
                    var end = GetLabelByRawOffset(offset);
                    ilMethod.body.SetOffset(end, ilMethod.body.NextInstrHandle());
                }
                if (!byRawOffset.TryGetValue(offset, out var label))
                    throw new BadImageFormatException($"Expected an instruction boundary at IL_{offset:x4}.");
                return label;
            }

            public void AddRegion(ExceptionHandlingClauseOptions flags, int start, int end,
                int handler, int handlerEnd, Type catchType, int filter)
            {
                ilMethod.body.AddExcClause(new ExcClauseStruct
                {
                    flags = flags,
                    tryLabel = Boundary(start),
                    tryEndLabel = Boundary(end),
                    handlerLabel = Boundary(handler),
                    handlerEndLabel = Boundary(handlerEnd),
                    catchType = new TypeStruct(catchType),
                    filterLabel = flags == ExceptionHandlingClauseOptions.Filter ? Boundary(filter) : default
                });
            }
        }

        public static void ReadMethod(ILMethod ilMethod, MethodInfo methodInfo)
        {
            ArgumentNullException.ThrowIfNull(ilMethod);
            ArgumentNullException.ThrowIfNull(methodInfo);
            if (methodInfo is DynamicMethod dynamicMethod)
            {
                ReadDynamicMethod(ilMethod, dynamicMethod);
                return;
            }

            var body = methodInfo.GetMethodBody()
                ?? throw new InvalidOperationException($"Method '{methodInfo}' has no IL body.");
            ReadParameters(ilMethod.body, methodInfo);
            ilMethod.body.InitLocals = body.InitLocals;
            foreach (var local in body.LocalVariables)
                ilMethod.body.AddLocalVar(new TypeStruct(local.LocalType), local.IsPinned);

            var resolver = new MetadataResolver(ilMethod, methodInfo.Module);
            var context = ReadCode(ilMethod, body.GetILAsByteArray(), resolver);
            foreach (var clause in body.ExceptionHandlingClauses)
            {
                context.AddRegion(clause.Flags, clause.TryOffset, clause.TryOffset + clause.TryLength,
                    clause.HandlerOffset, clause.HandlerOffset + clause.HandlerLength,
                    clause.Flags == ExceptionHandlingClauseOptions.Clause ? clause.CatchType : null,
                    clause.Flags == ExceptionHandlingClauseOptions.Filter ? clause.FilterOffset : 0);
            }
            PortableSymbols.Read(methodInfo, ilMethod.body, context.byRawOffset);
        }

        private static void ReadParameters(ILBody body, MethodInfo method)
        {
            body.HasThis = !method.IsStatic;
            if (body.HasThis)
            {
                var type = method.DeclaringType;
                body.AddParam(new TypeStruct(type.IsValueType ? type.MakeByRefType() : type));
            }
            foreach (var parameter in method.GetParameters())
            {
                var type = new TypeStruct(parameter.ParameterType);
                if (parameter.IsIn)
                    type.AddMod(TypeModStruct.InParam());
                if (parameter.IsOut)
                    type.AddMod(TypeModStruct.OutParam());
                body.AddParam(type);
            }
        }

        private static Context ReadCode(ILMethod method, byte[] bytes, ICodeResolver resolver)
        {
            if (bytes == null || bytes.Length == 0)
                throw new BadImageFormatException("Empty IL body.");
            int start = method.body.GetInstrCount();
            var ctx = new Context
            {
                ilMethod = method,
                resolver = resolver,
                reader = new ByteReader(bytes),
                byRawOffset = new Dictionary<int, LabelHandle>()
            };
            while (!ctx.reader.EndOfStream())
            {
                var offset = ctx.reader.offset;
                var op = ReadOpCode(ref ctx);
                var instr = ReadOperand(op, ref ctx);
                var label = method.body.AddInstr(instr);
                if (!ctx.byRawOffset.TryAdd(offset, label))
                    method.body.SetOffset(ctx.byRawOffset[offset], label);
            }
            if (ctx.byRawOffset.Count != method.body.GetInstrCount() - start)
                throw new BadImageFormatException("A branch targets an invalid instruction offset.");
            return ctx;
        }

        private static OpCode ReadOpCode(ref Context ctx)
        {
            var op = ctx.reader.ReadByte();
            var opcode = op != 0xfe
                ? _oneByteOpcodes[op]
                : _twoByteOpcodes[ctx.reader.ReadByte()];
            if (opcode.Size == 0)
                throw new BadImageFormatException($"Unknown opcode at IL_{ctx.reader.offset - 1:x4}.");
            return opcode;
        }

        private static InstructionStruct ReadOperand(OpCode op, ref Context ctx)
        {
            switch (op.OperandType)
            {
                case OperandType.InlineNone:
                {
                    return new InstructionStruct(op);
                }
                case OperandType.InlineSwitch:
                {
                    var length = ctx.reader.ReadInt32();
                    if (length < 0 || length > (ctx.reader.bytes.Length - ctx.reader.offset) / 4)
                        throw new BadImageFormatException("Invalid switch table.");
                    var baseOffset = ctx.reader.offset + 4 * length;
                    var branches = new LabelHandle[length];
                    for (var i = 0; i < length; i++)
                    {
                        var offset = baseOffset + ctx.reader.ReadInt32();
                        var label = ctx.GetLabelByRawOffset(offset);
                        branches[i] = label;
                    }

                    return new InstructionStruct(op, branches);
                }
                case OperandType.ShortInlineBrTarget:
                {
                    var val = (sbyte) ctx.reader.ReadByte();
                    var offset = ctx.reader.offset + val;
                    var label = ctx.GetLabelByRawOffset(offset);
                    return new InstructionStruct(op, label);
                }
                case OperandType.InlineBrTarget:
                {
                    var val = ctx.reader.ReadInt32();
                    var offset = ctx.reader.offset + val;
                    var label = ctx.GetLabelByRawOffset(offset);
                    return new InstructionStruct(op, label);
                }
                case OperandType.ShortInlineI:
                {
                    if (op == OpCodes.Ldc_I4_S)
                    {
                        var sb = (sbyte) ctx.reader.ReadByte();
                        return new InstructionStruct(op, sb);
                    }
                    else
                    {
                        var b = ctx.reader.ReadByte();
                        return new InstructionStruct(op, b);
                    }
                }
                case OperandType.InlineI:
                {
                    var val = ctx.reader.ReadInt32();
                    return new InstructionStruct(op, val);
                }
                case OperandType.ShortInlineR:
                {
                    var val = ctx.reader.ReadFloat();
                    return new InstructionStruct(op, val);
                }
                case OperandType.InlineR:
                {
                    var val = ctx.reader.ReadDouble();
                    return new InstructionStruct(op, val);
                }
                case OperandType.InlineI8:
                {
                    var val = ctx.reader.ReadInt64();
                    return new InstructionStruct(op, val);
                }
                case OperandType.InlineSig:
                {
                    var val = ctx.reader.ReadInt32();
                    var sigBytes = ctx.resolver.ResolveSignature(val);
                    var sigReader = new ByteReader(sigBytes);
                    var signature = SignatureUtils.ReadCallSite(ref sigReader, ctx.resolver);
                    return new InstructionStruct(op, signature);
                }
                case OperandType.InlineString:
                {
                    var val = ctx.reader.ReadInt32();
                    var strVal = ctx.resolver.ResolveString(val);
                    return new InstructionStruct(op, strVal);
                }
                case OperandType.InlineTok:
                {
                    var val = ctx.reader.ReadInt32();
                    var memberVal = ctx.resolver.ResolveMember(val);
                    switch (memberVal.MemberType)
                    {
                        case MemberTypes.Constructor:
                            return new InstructionStruct(op, (ConstructorInfo) memberVal);
                        case MemberTypes.Field:
                            return new InstructionStruct(op, (FieldInfo) memberVal);
                        case MemberTypes.Method:
                            return new InstructionStruct(op, (MethodInfo) memberVal);
                        case MemberTypes.TypeInfo:
                        case MemberTypes.NestedType:
                            return new InstructionStruct(op, (Type) memberVal);
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
                case OperandType.InlineType:
                {
                    var val = ctx.reader.ReadInt32();
                    var typeVal = ctx.resolver.ResolveType(val);
                    return new InstructionStruct(op, typeVal);
                }
                case OperandType.InlineMethod:
                {
                    var val = ctx.reader.ReadInt32();
                    var methodVal = ctx.resolver.ResolveMethod(val);
                    if (methodVal is ConstructorInfo consInfo)
                        return new InstructionStruct(op, consInfo);
                    else
                        return new InstructionStruct(op, (MethodInfo) methodVal);
                }
                case OperandType.InlineField:
                {
                    var val = ctx.reader.ReadInt32();
                    var fieldVal = ctx.resolver.ResolveField(val);
                    return new InstructionStruct(op, fieldVal);
                }
                case OperandType.ShortInlineVar:
                {
                    var idx = ctx.reader.ReadByte();
                    if (InstrUtils.TargetsLocalVar(op))
                    {
                        var localVar = ctx.ilMethod.body.GetLocalVar(idx);
                        return new InstructionStruct(op, localVar);
                    }
                    else
                    {
                        var param = ctx.ilMethod.body.GetParam(idx);
                        return new InstructionStruct(op, param);
                    }
                }
                case OperandType.InlineVar:
                {
                    var idx = ctx.reader.ReadUInt16();
                    if (InstrUtils.TargetsLocalVar(op))
                    {
                        var localVar = ctx.ilMethod.body.GetLocalVar(idx);
                        return new InstructionStruct(op, localVar);
                    }
                    else
                    {
                        var param = ctx.ilMethod.body.GetParam(idx);
                        return new InstructionStruct(op, param);
                    }
                }
                default:
                    throw new NotSupportedException();
            }
        }
    }
}
