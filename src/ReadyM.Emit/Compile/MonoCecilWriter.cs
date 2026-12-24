using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MethodBody = Mono.Cecil.Cil.MethodBody;
using OperandType = System.Reflection.Emit.OperandType;

namespace ReadyM.Emit.Compile
{
    public static class MonoCecilWriter
    {
        /// <summary>
        /// Writes parameters and code to a new method already attached to the destination module.
        /// The caller sets its name, attributes and return type. Static copies of instance methods
        /// keep the receiver as their first parameter.
        /// </summary>
        public static void WriteMethod(MethodDefinition cilMethodDef, ILMethod ilMethod)
        {
            ArgumentNullException.ThrowIfNull(cilMethodDef);
            ArgumentNullException.ThrowIfNull(ilMethod);
            var module = cilMethodDef.Module ?? throw new ArgumentException(
                "Attach the method to a module before writing it.", nameof(cilMethodDef));
            if (cilMethodDef.HasParameters || cilMethodDef.Body?.Instructions.Count > 0)
                throw new ArgumentException("Expected an empty method.", nameof(cilMethodDef));

            var source = ilMethod.body;
            if (cilMethodDef.HasThis && !source.HasThis)
                throw new ArgumentException("An instance method requires a receiver.", nameof(ilMethod));

            var body = new MethodBody(cilMethodDef) { InitLocals = source.InitLocals };
            cilMethodDef.Body = body;
            for (var i = cilMethodDef.HasThis ? 1 : 0; i < source.GetParamCount(); i++)
            {
                var type = source.GetParamType(source.GetParam(i));
                cilMethodDef.Parameters.Add(Parameter(module, type, i));
            }

            for (var i = 0; i < source.GetLocalVarCount(); i++)
            {
                var handle = source.GetLocalVar(i);
                var type = source.GetLocalVarType(handle).ToCilTypeRef(out _, module);
                body.Variables.Add(new VariableDefinition(source.IsPinned(handle) ? new PinnedType(type) : type));
            }

            // Allocate each instruction once so forward and backward branches share the same targets.
            for (var i = 0; i < source.GetInstrCount(); i++)
                body.Instructions.Add(Instruction.Create(OpCodes.Nop));
            for (var i = 0; i < source.GetInstrCount(); i++)
            {
                var instruction = source.GetInstr(i);
                body.Instructions[i].OpCode = MonoCecilUtils.ConvertOpCode(InstrUtils.LongBranch(instruction.opcode));
                body.Instructions[i].Operand = Operand(instruction, source, body);
            }

            for (var i = 0; i < source.GetExcClauseCount(); i++)
            {
                var clause = source.GetExcClause(i);
                var handler = new ExceptionHandler((ExceptionHandlerType)clause.flags)
                {
                    TryStart = body.Instructions[source.GetLabelOffset(clause.tryLabel)],
                    TryEnd = End(clause.tryEndLabel),
                    HandlerStart = body.Instructions[source.GetLabelOffset(clause.handlerLabel)],
                    HandlerEnd = End(clause.handlerEndLabel)
                };
                if (handler.HandlerType == ExceptionHandlerType.Catch)
                    handler.CatchType = clause.catchType.ToCilTypeRef(out _, module);
                if (handler.HandlerType == ExceptionHandlerType.Filter)
                    handler.FilterStart = body.Instructions[source.GetLabelOffset(clause.filterLabel)];
                body.ExceptionHandlers.Add(handler);
            }

            Instruction End(LabelHandle label)
            {
                var offset = source.GetLabelOffset(label);
                return offset == body.Instructions.Count ? null : body.Instructions[offset];
            }
        }

        private static object Operand(InstructionStruct instruction, ILBody source, MethodBody body)
        {
            var method = body.Method;
            var module = method.Module;
            Instruction Target(LabelHandle label) => body.Instructions[source.GetLabelOffset(label)];

            switch (instruction.operandType)
            {
                case OperandType.InlineNone:
                    return null;
                case OperandType.InlineBrTarget:
                case OperandType.ShortInlineBrTarget:
                    return Target(instruction.labelValue);
                case OperandType.InlineSwitch:
                    return Array.ConvertAll(instruction.labelArrayValue, Target);
                case OperandType.InlineField:
                case OperandType.InlineMethod:
                case OperandType.InlineType:
                case OperandType.InlineTok:
                    return instruction.memberValue switch
                    {
                        FieldInfo field => module.ImportReference(field),
                        MethodBase member => module.ImportReference(member),
                        Type type => module.ImportReference(type),
                        _ => throw new NotSupportedException($"Unsupported member for {instruction.opcode}.")
                    };
                case OperandType.InlineI:
                    return instruction.intValue;
                case OperandType.InlineI8:
                    return instruction.longValue;
                case OperandType.InlineR:
                    return instruction.doubleValue;
                case OperandType.InlineSig:
                    return ImportCallSite(module, instruction.callSiteValue);
                case OperandType.InlineString:
                    return instruction.strValue;
                case OperandType.InlineVar:
                case OperandType.ShortInlineVar:
                    if (instruction.hasLocalVarValue)
                        return body.Variables[instruction.localIndexValue];
                    var index = instruction.paramIndexValue;
                    if (method.HasThis)
                        return index == 0 ? body.ThisParameter : method.Parameters[index - 1];
                    return method.Parameters[index];
                case OperandType.ShortInlineI:
                    if (instruction.opcode == System.Reflection.Emit.OpCodes.Unaligned)
                        return (byte)instruction.sbyteValue;
                    return instruction.sbyteValue;
                case OperandType.ShortInlineR:
                    return instruction.floatValue;
                default:
                    throw new NotSupportedException($"Unsupported operand for {instruction.opcode}.");
            }
        }

        private static ParameterDefinition Parameter(ModuleDefinition module, TypeStruct type, int index)
        {
            var reference = type.ToCilTypeRef(out var attributes, module);
            return new ParameterDefinition($"param{index}", attributes, reference);
        }

        private static CallSite ImportCallSite(ModuleDefinition module, CallSiteStruct source)
        {
            var site = new CallSite(source.returnType.ToCilTypeRef(out _, module))
            {
                HasThis = source.hasThis,
                ExplicitThis = source.explicitThis,
                CallingConvention = source.managed ? MethodCallingConvention.Default : source.callingConv switch
                {
                    CallingConvention.Winapi => MethodCallingConvention.Unmanaged,
                    CallingConvention.Cdecl => MethodCallingConvention.C,
                    CallingConvention.StdCall => MethodCallingConvention.StdCall,
                    CallingConvention.ThisCall => MethodCallingConvention.ThisCall,
                    CallingConvention.FastCall => MethodCallingConvention.FastCall,
                    _ => throw new NotSupportedException($"Unsupported calling convention {source.callingConv}.")
                }
            };
            for (var i = 0; i < source.parameters.Count; i++)
                site.Parameters.Add(Parameter(module, source.parameters[i], i));
            return site;
        }
    }
}
