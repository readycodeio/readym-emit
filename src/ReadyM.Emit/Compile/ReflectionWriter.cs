using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace ReadyM.Emit.Compile
{
    public static class ReflectionWriter
    {
        public static DynamicMethod WriteDynamicMethod(
            string name, Type retType, Type[] parameterTypes, ILMethod ilMethod, Module module)
        {
            var method = new DynamicMethod(name, retType, parameterTypes, module, true);
            WriteMethod(method, ilMethod);
            return method;
        }

        public static TDelegate WriteMethod<TDelegate>(string name, ILMethod ilMethod, Module module)
            where TDelegate : Delegate
        {
            var invoke = typeof(TDelegate).GetMethod("Invoke");
            var parameters = Array.ConvertAll(invoke.GetParameters(), p => p.ParameterType);
            return WriteDynamicMethod(name, invoke.ReturnType, parameters, ilMethod, module)
                .CreateDelegate<TDelegate>();
        }

        public static void WriteMethod(MethodBuilder methodBuilder, ILMethod ilMethod)
        {
            var body = ilMethod.body;
            if (!methodBuilder.IsStatic && !body.HasThis)
                throw new ArgumentException("An instance method requires a receiver.", nameof(ilMethod));
            var skipThis = methodBuilder.IsStatic ? 0 : 1;
            for (var i = skipThis; i < body.GetParamCount(); i++)
            {
                body.GetParamType(body.GetParam(i)).ToType(out var attrs);
                methodBuilder.DefineParameter(i + 1 - skipThis, attrs, $"param{i}");
            }
            WriteMethodBody(methodBuilder, body, null);
        }

        public static void WriteMethod(DynamicMethod dynamicMethod, ILMethod ilMethod)
        {
            var body = ilMethod.body;
            if (ilMethod.ReturnType != null)
            {
                var parameters = dynamicMethod.GetParameters();
                if (dynamicMethod.ReturnType != ilMethod.ReturnType || parameters.Length != body.GetParamCount())
                    throw new ArgumentException("The destination signature does not match the source.", nameof(dynamicMethod));
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i].ParameterType != body.GetParamType(body.GetParam(i)).ToType(out _))
                        throw new ArgumentException($"Parameter {i} does not match the source.", nameof(dynamicMethod));
                }
            }
            dynamicMethod.InitLocals = body.InitLocals;
            for (var i = 0; i < body.GetParamCount(); i++)
            {
                body.GetParamType(body.GetParam(i)).ToType(out var attrs);
                // DynamicMethod records metadata but returns a null ParameterBuilder.
                dynamicMethod.DefineParameter(i + 1, attrs, $"param{i}");
            }
            WriteMethodBody(dynamicMethod.GetILGenerator(), body, null);
        }

        public static void WriteMethodBody(MethodBuilder methodBuilder, ILBody ilBody, ParameterBuilder[] parameters)
        {
            methodBuilder.InitLocals = ilBody.InitLocals;
            var debugInfo = methodBuilder.Module.Assembly is PersistedAssemblyBuilder
                ? DebugInfoBuilder.Create((ModuleBuilder)methodBuilder.Module)
                : default;
            WriteBody(methodBuilder.GetILGenerator(), ilBody, parameters, debugInfo);
        }

        public static void WriteMethodBody(ILGenerator generator, ILBody ilBody, ParameterBuilder[] parameters)
            => WriteBody(generator, ilBody, parameters, default);

        private static void WriteBody(
            ILGenerator generator, ILBody body, ParameterBuilder[] parameters, DebugInfoBuilder debugInfo)
        {
            var locals = new LocalBuilder[body.GetLocalVarCount()];
            for (var i = 0; i < locals.Length; i++)
            {
                var handle = body.GetLocalVar(i);
                locals[i] = generator.DeclareLocal(body.GetLocalVarType(handle).ToType(out _), body.IsPinned(handle));
            }

            // Several handles can point to one instruction. Only branch targets need CLR labels.
            var labels = new Dictionary<int, Label>();
            Label Resolve(LabelHandle handle)
            {
                var offset = body.GetLabelOffset(handle);
                if (offset >= body.GetInstrCount())
                    throw new InvalidOperationException("A branch must target an instruction.");
                if (!labels.TryGetValue(offset, out var label))
                    labels.Add(offset, label = generator.DefineLabel());
                return label;
            }

            for (var offset = 0; offset < body.GetInstrCount(); offset++)
            {
                var instruction = body.GetInstr(offset);
                if (instruction.hasLabelValue)
                    Resolve(instruction.labelValue);
                if (instruction.hasLabelArrayValue)
                    foreach (var target in instruction.labelArrayValue)
                        Resolve(target);
            }

            var regions = GetExceptionRegions(body, out var implicitTerminators);
            Converter<LabelHandle, Label> resolve = Resolve;
            var pointIndex = 0;
            for (var offset = 0; offset <= body.GetInstrCount(); offset++)
            {
                if (regions != null && regions.TryGetValue(offset, out var actions))
                    foreach (var action in actions)
                        action(generator);
                if (offset == body.GetInstrCount())
                    break;

                if (labels.TryGetValue(offset, out var label))
                    generator.MarkLabel(label);

                if (debugInfo.IsValid() && pointIndex < body.GetSequencePointCount())
                {
                    var point = body.GetSequencePoint(pointIndex);
                    if (point.offset == offset)
                    {
                        var doc = debugInfo.GetOrCreateDoc(point.docPath);
                        generator.MarkSequencePoint(debugInfo.GetSymbolWriter(doc),
                            point.startLine, point.startColumn, point.endLine, point.endColumn);
                        pointIndex++;
                    }
                }

                var instr = body.GetInstr(offset);
                // ILGenerator supplies these terminators when it closes a handler or a filter.
                if (implicitTerminators?.Contains(offset) == true)
                    continue;

                WriteInstruction(generator, instr, resolve, locals, parameters);
            }
        }

        // ILGenerator requires a nested sequence of contiguous try/handler blocks.
        // Schedule outer regions first so same-offset inner endings precede outer transitions.
        private static Dictionary<int, List<Action<ILGenerator>>> GetExceptionRegions(
            ILBody body, out HashSet<int> implicitTerminators)
        {
            implicitTerminators = null;
            if (body.GetExcClauseCount() == 0)
                return null;
            implicitTerminators = new();

            var actions = new Dictionary<int, List<Action<ILGenerator>>>();
            void Schedule(int offset, Action<ILGenerator> action, bool before = false)
            {
                if (!actions.TryGetValue(offset, out var list))
                    actions.Add(offset, list = new());
                if (before)
                    list.Insert(0, action);
                else
                    list.Add(action);
            }

            var groups = Enumerable.Range(0, body.GetExcClauseCount())
                .Select(body.GetExcClause)
                .GroupBy(c => (Start: body.GetLabelOffset(c.tryLabel), End: body.GetLabelOffset(c.tryEndLabel)))
                .OrderBy(g => g.Key.Start).ThenByDescending(g => g.Key.End);
            var enclosingEnds = new Stack<int>();
            foreach (var group in groups)
            {
                var (start, end) = group.Key;
                while (enclosingEnds.TryPeek(out var boundary) && boundary <= start)
                    enclosingEnds.Pop();

                if (start >= end)
                    throw new NotSupportedException("Empty or reversed try region.");
                Schedule(start, il => il.BeginExceptionBlock());
                var boundaries = new List<int> { end };
                // Catch precedence follows the clause table. Reordering it to make
                // discontiguous IL fit ILGenerator can change which handler runs.
                foreach (var clause in group)
                {
                    var handler = body.GetLabelOffset(clause.handlerLabel);
                    var handlerEnd = body.GetLabelOffset(clause.handlerEndLabel);
                    if (clause.flags == ExceptionHandlingClauseOptions.Filter)
                    {
                        if (body.GetLabelOffset(clause.filterLabel) != end || handler <= end)
                            throw new NotSupportedException("Non-contiguous exception filter.");
                        Schedule(end, il => il.BeginExceptFilterBlock());
                        boundaries.Add(handler);
                        if (body.GetInstr(handler - 1).opcode == OpCodes.Endfilter)
                            implicitTerminators.Add(handler - 1);
                        end = handler;
                    }
                    if (handler != end || handlerEnd <= handler)
                        throw new NotSupportedException("Only contiguous exception handlers are supported.");

                    Schedule(handler, clause.flags switch
                    {
                        ExceptionHandlingClauseOptions.Clause => il => il.BeginCatchBlock(clause.catchType.ToType(out _)),
                        ExceptionHandlingClauseOptions.Filter => il => il.BeginCatchBlock(null),
                        ExceptionHandlingClauseOptions.Finally => il => il.BeginFinallyBlock(),
                        ExceptionHandlingClauseOptions.Fault => il => il.BeginFaultBlock(),
                        _ => throw new NotSupportedException($"Unsupported exception clause {clause.flags}.")
                    });
                    if (clause.flags is ExceptionHandlingClauseOptions.Finally or ExceptionHandlingClauseOptions.Fault
                        && body.GetInstr(handlerEnd - 1).opcode == OpCodes.Endfinally)
                        implicitTerminators.Add(handlerEnd - 1);

                    end = handlerEnd;
                    boundaries.Add(end);
                }

                if (enclosingEnds.TryPeek(out var outerEnd) && end > outerEnd)
                    throw new NotSupportedException("Overlapping exception blocks must be nested.");
                // A nested block must fit wholly inside one try, filter or handler.
                for (int i = boundaries.Count - 1; i >= 0; i--)
                    enclosingEnds.Push(boundaries[i]);
                Schedule(end, il => il.EndExceptionBlock(), before: true);
            }
            return actions;
        }

        private static void WriteInstruction(ILGenerator il, InstructionStruct instr,
            Converter<LabelHandle, Label> resolve, LocalBuilder[] locals, ParameterBuilder[] parameters)
        {
            var opcode = instr.opcode;
            switch (opcode.OperandType)
            {
                case OperandType.InlineBrTarget:
                case OperandType.ShortInlineBrTarget:
                    il.Emit(InstrUtils.LongBranch(opcode), resolve(instr.labelValue));
                    break;
                case OperandType.InlineSwitch:
                    il.Emit(opcode, Array.ConvertAll(instr.labelArrayValue, resolve));
                    break;
                case OperandType.InlineTok:
                case OperandType.InlineField:
                case OperandType.InlineMethod:
                case OperandType.InlineType:
                    switch (instr.memberValue)
                    {
                        case ConstructorInfo constructor:
                            il.Emit(opcode, constructor);
                            break;
                        case MethodInfo method:
                            il.Emit(opcode, method);
                            break;
                        case FieldInfo field:
                            il.Emit(opcode, field);
                            break;
                        case Type type:
                            il.Emit(opcode, type);
                            break;
                        default:
                            throw new InvalidOperationException($"Invalid member for {opcode}.");
                    }
                    break;
                case OperandType.InlineI:
                    il.Emit(opcode, instr.intValue);
                    break;
                case OperandType.InlineI8:
                    il.Emit(opcode, instr.longValue);
                    break;
                case OperandType.InlineNone:
                    il.Emit(opcode);
                    break;
                case OperandType.InlineR:
                    il.Emit(opcode, instr.doubleValue);
                    break;
                case OperandType.InlineSig:
                    var site = instr.callSiteValue;
                    var returnType = site.returnType.ToType(out _);
                    var types = site.parameters.Select(p => p.ToType(out _)).ToArray();
                    if (site.managed)
                    {
                        var convention = CallingConventions.Standard;
                        if (site.hasThis)
                            convention |= CallingConventions.HasThis;
                        if (site.explicitThis)
                            convention |= CallingConventions.ExplicitThis;
                        il.EmitCalli(opcode, convention, returnType, types, null);
                    }
                    else
                    {
                        if (site.hasThis || site.explicitThis)
                            throw new NotSupportedException("Cannot emit unmanaged calli with instance flags.");
                        il.EmitCalli(opcode, site.callingConv, returnType, types);
                    }
                    break;
                case OperandType.InlineString:
                    il.Emit(opcode, instr.strValue);
                    break;
                case OperandType.InlineVar:
                case OperandType.ShortInlineVar:
                    if (instr.hasLocalVarValue)
                    {
                        il.Emit(opcode, locals[instr.localIndexValue]);
                    }
                    else
                    {
                        var index = instr.paramIndexValue;
                        index = parameters?[index]?.Position - 1 ?? index;
                        if (opcode.OperandType == OperandType.ShortInlineVar)
                            il.Emit(opcode, checked((byte)index));
                        else
                            il.Emit(opcode, unchecked((short)checked((ushort)index)));
                    }
                    break;
                case OperandType.ShortInlineI:
                    il.Emit(opcode, instr.sbyteValue);
                    break;
                case OperandType.ShortInlineR:
                    il.Emit(opcode, instr.floatValue);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported operand type {opcode.OperandType}.");
            }
        }
    }
}
