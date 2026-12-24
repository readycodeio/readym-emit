using System;
using System.Reflection;
using System.Reflection.Emit;

namespace ReadyM.Emit
{
    public readonly struct InstructionStruct
    {
        public readonly OpCode opcode;
        private readonly long _longValue;
        private readonly double _doubleValue;
        private readonly object _objectValue;
        private readonly float _floatValue;

        public OperandType operandType => opcode.OperandType;

        public bool hasLongValue
            => operandType == OperandType.InlineI8;

        public long longValue
        {
            get
            {
                if (operandType != OperandType.InlineI8)
                    throw new InvalidOperationException();
                return _longValue;
            }
        }

        public bool hasIntValue
            => operandType == OperandType.InlineI;

        public int intValue
        {
            get
            {
                if (operandType != OperandType.InlineI)
                    throw new InvalidOperationException();
                checked
                {
                    return (int) _longValue;
                }
            }
        }

        public bool hasSbyteValue
            => operandType == OperandType.ShortInlineI;

        public sbyte sbyteValue
        {
            get
            {
                if (operandType != OperandType.ShortInlineI)
                    throw new InvalidOperationException();
                checked
                {
                    return (sbyte) _longValue;
                }
            }
        }

        public bool hasDoubleValue
            => operandType == OperandType.InlineR;

        public double doubleValue
        {
            get
            {
                if (operandType != OperandType.InlineR)
                    throw new InvalidOperationException();
                return _doubleValue;
            }
        }

        public bool hasFloatValue
            => operandType == OperandType.ShortInlineR;

        public float floatValue
        {
            get
            {
                if (operandType != OperandType.ShortInlineR)
                    throw new InvalidOperationException();
                return _floatValue;
            }
        }

        public bool hasCallSiteValue
            => operandType == OperandType.InlineSig;

        public CallSiteStruct callSiteValue
        {
            get
            {
                if (operandType != OperandType.InlineSig)
                    throw new InvalidOperationException();
                return (CallSiteStruct) _objectValue;
            }
        }

        public bool hasMemberValue
            => operandType == OperandType.InlineField ||
               operandType == OperandType.InlineMethod ||
               operandType == OperandType.InlineType ||
               operandType == OperandType.InlineTok;

        public MemberInfo memberValue
        {
            get
            {
                if (!hasMemberValue)
                    throw new InvalidOperationException();
                return (MemberInfo) _objectValue;
            }
        }

        public bool hasFieldValue
            => operandType == OperandType.InlineField ||
               (operandType == OperandType.InlineTok && _objectValue is FieldInfo);

        public FieldInfo fieldValue
        {
            get
            {
                if (!hasFieldValue)
                    throw new InvalidOperationException();
                if (_objectValue == null)
                    throw new InvalidOperationException();
                return (FieldInfo) _objectValue;
            }
        }

        public bool hasMethodValue
            => operandType == OperandType.InlineMethod ||
               (operandType == OperandType.InlineTok && _objectValue is MethodBase);

        public MethodBase methodValue
        {
            get
            {
                if (!hasMethodValue)
                    throw new InvalidOperationException();
                if (_objectValue == null)
                    throw new InvalidOperationException();
                return (MethodBase) _objectValue;
            }
        }

        public bool hasConsValue
            => hasMethodValue &&
               _objectValue is ConstructorInfo;

        public ConstructorInfo consValue
        {
            get
            {
                if (!hasMethodValue)
                    throw new InvalidOperationException();
                if (_objectValue == null)
                    throw new InvalidOperationException();
                return (ConstructorInfo) _objectValue;
            }
        }

        public bool hasTypeValue
            => operandType == OperandType.InlineType ||
               (operandType == OperandType.InlineTok && _objectValue is Type);

        public Type typeValue
        {
            get
            {
                if (!hasTypeValue)
                    throw new InvalidOperationException();
                if (_objectValue == null)
                    throw new InvalidOperationException();
                return (Type) _objectValue;
            }
        }

        public bool hasStrValue
            => operandType == OperandType.InlineString;

        public string strValue
        {
            get
            {
                if (operandType != OperandType.InlineString)
                    throw new InvalidOperationException();
                if (_objectValue == null)
                    throw new InvalidOperationException();
                return (string) _objectValue;
            }
        }

        public bool hasLabelValue
            => operandType == OperandType.InlineBrTarget ||
               operandType == OperandType.ShortInlineBrTarget;

        public int labelIndexValue
        {
            get
            {
                if (operandType != OperandType.InlineBrTarget &&
                    operandType != OperandType.ShortInlineBrTarget)
                    throw new InvalidOperationException();
                checked
                {
                    return (int) _longValue;
                }
            }
        }

        public LabelHandle labelValue
        {
            get
            {
                if (operandType != OperandType.InlineBrTarget &&
                    operandType != OperandType.ShortInlineBrTarget)
                    throw new InvalidOperationException();
                checked
                {
                    return new LabelHandle((int) _longValue);
                }
            }
        }

        public bool hasLabelArrayValue
            => operandType == OperandType.InlineSwitch;

        public LabelHandle[] labelArrayValue
        {
            get
            {
                if (operandType != OperandType.InlineSwitch)
                    throw new InvalidOperationException();
                if (_objectValue == null)
                    throw new InvalidOperationException();
                return (LabelHandle[]) _objectValue;
            }
        }

        public bool hasLocalVarValue
            => (operandType == OperandType.InlineVar ||
                operandType == OperandType.ShortInlineVar) &&
               InstrUtils.TargetsLocalVar(opcode);

        public LocalVarHandle localVarValue
        {
            get
            {
                if (operandType != OperandType.InlineVar &&
                    operandType != OperandType.ShortInlineVar)
                    throw new InvalidOperationException();
                if (!InstrUtils.TargetsLocalVar(opcode))
                    throw new InvalidOperationException();
                checked
                {
                    return new LocalVarHandle((int) _longValue);
                }
            }
        }

        public int localIndexValue
        {
            get
            {
                if (operandType != OperandType.InlineVar &&
                    operandType != OperandType.ShortInlineVar)
                    throw new InvalidOperationException();
                if (!InstrUtils.TargetsLocalVar(opcode))
                    throw new InvalidOperationException();
                checked
                {
                    return (int) _longValue;
                }
            }
        }

        public bool hasParamValue
            => (operandType == OperandType.InlineVar ||
                operandType == OperandType.ShortInlineVar) &&
               !InstrUtils.TargetsLocalVar(opcode);

        public ParamHandle paramValue
        {
            get
            {
                if (operandType != OperandType.InlineVar &&
                    operandType != OperandType.ShortInlineVar)
                    throw new InvalidOperationException();
                if (InstrUtils.TargetsLocalVar(opcode))
                    throw new InvalidOperationException();
                checked
                {
                    return new ParamHandle((int) _longValue);
                }
            }
        }

        public int paramIndexValue
        {
            get
            {
                if (operandType != OperandType.InlineVar &&
                    operandType != OperandType.ShortInlineVar)
                    throw new InvalidOperationException();
                if (InstrUtils.TargetsLocalVar(opcode))
                    throw new InvalidOperationException();
                checked
                {
                    return (int) _longValue;
                }
            }
        }

        public InstructionStruct(OpCode opcode)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = default;
            _floatValue = default;
        }

        private InstructionStruct(OpCode opcode, long value, byte _)
        {
            this.opcode = opcode;
            _longValue = value;
            _doubleValue = default;
            _objectValue = default;
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, long value)
            : this(opcode, value, default) {}

        public InstructionStruct(OpCode opcode, int value)
            : this(opcode, value, default) {}

        public InstructionStruct(OpCode opcode, sbyte value)
            : this(opcode, value, default) {}

        public InstructionStruct(OpCode opcode, float value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = default;
            _floatValue = value;
        }

        public InstructionStruct(OpCode opcode, double value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = value;
            _objectValue = default;
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, LabelHandle value)
        {
            this.opcode = opcode;
            _longValue = value.labelIndex;
            _doubleValue = default;
            _objectValue = default;
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, FieldInfo value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value ?? throw new ArgumentException();
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, MethodInfo value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value ?? throw new ArgumentException();
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, ConstructorInfo value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value ?? throw new ArgumentException();
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, CallSiteStruct value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value;
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, LabelHandle[] value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value ?? throw new ArgumentException();
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, string value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value ?? throw new ArgumentException();
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, Type value)
        {
            this.opcode = opcode;
            _longValue = default;
            _doubleValue = default;
            _objectValue = value ?? throw new ArgumentException();
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, LocalVarHandle value)
        {
            this.opcode = opcode;
            _longValue = value.localVarIndex;
            _doubleValue = default;
            _objectValue = default;
            _floatValue = default;
        }

        public InstructionStruct(OpCode opcode, ParamHandle value)
        {
            this.opcode = opcode;
            _longValue = value.paramIndex;
            _doubleValue = default;
            _objectValue = default;
            _floatValue = default;
        }

        /// <summary>
        /// Add two values, returning a new value.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Add()
            => new InstructionStruct(OpCodes.Add);

        /// <summary>
        /// Add signed integer values with overflow check.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Add_Ovf()
            => new InstructionStruct(OpCodes.Add_Ovf);

        /// <summary>
        /// Add unsigned integer values with overflow check.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Add_Ovf_Un()
            => new InstructionStruct(OpCodes.Add_Ovf_Un);

        /// <summary>
        /// Bitwise AND of two integral values, returns an integral value.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct And()
            => new InstructionStruct(OpCodes.And);

        /// <summary>
        /// Return argument list handle for the current method.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Arglist()
            => new InstructionStruct(OpCodes.Arglist);

        /// <summary>
        /// Branch to target if equal.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Beq(LabelHandle target)
            => new InstructionStruct(OpCodes.Beq, target);

        /// <summary>
        /// Branch to target if equal, short form.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Beq_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Beq_S, target);

        /// <summary>
        /// Branch to target if greater than or equal to.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bge(LabelHandle target)
            => new InstructionStruct(OpCodes.Bge, target);

        /// <summary>
        /// Branch to target if greater than or equal to, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bge_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Bge_S, target);

        /// <summary>
        /// Branch to target if greater than or equal to (unsigned or unordered).
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bge_Un(LabelHandle target)
            => new InstructionStruct(OpCodes.Bge_Un, target);

        /// <summary>
        /// Branch to target if greater than or equal to (unsigned or unordered), short form
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bge_Un_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Bge_Un_S, target);

        /// <summary>
        /// Branch to target if greater than.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bgt(LabelHandle target)
            => new InstructionStruct(OpCodes.Bgt, target);

        /// <summary>
        /// Branch to target if greater than, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bgt_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Bgt_S, target);

        /// <summary>
        /// Branch to target if greater than (unsigned or unordered).
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bgt_Un(LabelHandle target)
            => new InstructionStruct(OpCodes.Bgt_Un, target);

        /// <summary>
        /// Branch to target if greater than (unsigned or unordered), short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bgt_Un_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Bgt_Un_S, target);

        /// <summary>
        /// Branch to target if less than or equal to.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Ble(LabelHandle target)
            => new InstructionStruct(OpCodes.Ble, target);

        /// <summary>
        /// Branch to target if less than or equal to, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Ble_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Ble_S, target);

        /// <summary>
        /// Branch to target if less than or equal to (unsigned or unordered).
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Ble_Un(LabelHandle target)
            => new InstructionStruct(OpCodes.Ble_Un, target);

        /// <summary>
        /// Branch to target if less than or equal to (unsigned or unordered), short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Ble_Un_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Ble_Un_S, target);

        /// <summary>
        /// Branch to target if less than.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Blt(LabelHandle target)
            => new InstructionStruct(OpCodes.Blt, target);

        /// <summary>
        /// Branch to target if less than, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Blt_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Blt_S, target);

        /// <summary>
        /// Branch to target if less than (unsigned or unordered).
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Blt_Un(LabelHandle target)
            => new InstructionStruct(OpCodes.Blt_Un, target);

        /// <summary>
        /// Branch to target if less than (unsigned or unordered), short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Blt_Un_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Blt_Un_S, target);

        /// <summary>
        /// Branch to target if unequal or unordered.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bne_Un(LabelHandle target)
            => new InstructionStruct(OpCodes.Bne_Un, target);

        /// <summary>
        /// Branch to target if unequal or unordered, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Bne_Un_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Bne_Un_S, target);

        /// <summary>
        /// Convert a boxable value to its boxed form
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Box(System.Type type)
            => new InstructionStruct(OpCodes.Box, type);

        /// <summary>
        /// Unconditionally transfers control to a target instruction.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Br(LabelHandle target)
            => new InstructionStruct(OpCodes.Br, target);

        /// <summary>
        /// Unconditionally transfers control to a target instruction, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Br_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Br_S, target);

        /// <summary>
        /// Inform a debugger that a breakpoint has been reached.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Break()
            => new InstructionStruct(OpCodes.Break);

        /// <summary>
        /// Branch to target if value is zero (false).
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Brfalse(LabelHandle target)
            => new InstructionStruct(OpCodes.Brfalse, target);

        /// <summary>
        /// Branch to target if value is zero (false), short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Brfalse_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Brfalse_S, target);

        /// <summary>
        /// Branch to target if value is non-zero (true).
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Brtrue(LabelHandle target)
            => new InstructionStruct(OpCodes.Brtrue, target);

        /// <summary>
        /// Branch to target if value is non-zero (true), short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Brtrue_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Brtrue_S, target);

        /// <summary>
        /// Call method described by method.
        /// </summary>
        /// <param name="method"></param>
        /// <returns></returns>
        public static InstructionStruct Call(MethodInfo method)
            => new InstructionStruct(OpCodes.Call, method);

        /// <summary>
        /// Call method described by method.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="methodName"></param>
        /// <param name="flags"></param>
        /// <returns></returns>
        public static InstructionStruct Call(
            Type type,
            string methodName,
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
        )
            => Call(type.GetMethod(methodName, flags));

        /// <summary>
        /// Call method described by method.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="methodName"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        public static InstructionStruct Call(
            Type type,
            string methodName,
            Type[] args
        )
            => Call(type.GetMethod(methodName, args));

        /// <summary>
        /// Call method indicated on the stack with arguments described by callsitedescr.
        /// </summary>
        /// <param name="site"></param>
        /// <returns></returns>
        public static InstructionStruct Calli(CallSiteStruct site)
            => new InstructionStruct(OpCodes.Calli, site);

        /// <summary>
        /// Call a method associated with an object.
        /// </summary>
        /// <param name="method"></param>
        /// <returns></returns>
        public static InstructionStruct Callvirt(MethodInfo method)
            => new InstructionStruct(OpCodes.Callvirt, method);

        /// <summary>
        /// Call a method associated with an object.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="methodName"></param>
        /// <param name="flags"></param>
        /// <returns></returns>
        public static InstructionStruct Callvirt(
            Type type,
            string methodName,
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
        )
            => Callvirt(type.GetMethod(methodName, flags));

        /// <summary>
        /// Call method described by method.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="methodName"></param>
        /// <param name="args"></param>
        /// <returns></returns>
        public static InstructionStruct Callvirt(
            Type type,
            string methodName,
            Type[] args
        )
            => Callvirt(type.GetMethod(methodName, args));

        /// <summary>
        /// Cast obj to class.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Castclass(System.Type type)
            => new InstructionStruct(OpCodes.Castclass, type);

        /// <summary>
        /// Push 1 (of type int32) if value1 equals value2, else push 0.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ceq()
            => new InstructionStruct(OpCodes.Ceq);

        /// <summary>
        /// Push 1 (of type int32) if value1 greater that value2, else push 0.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Cgt()
            => new InstructionStruct(OpCodes.Cgt);

        /// <summary>
        /// Push 1 (of type int32) if value1 greater that value2, unsigned or unordered, else push 0.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Cgt_Un()
            => new InstructionStruct(OpCodes.Cgt_Un);

        /// <summary>
        /// Throw ArithmeticException if value is not a finite number.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ckfinite()
            => new InstructionStruct(OpCodes.Ckfinite);

        /// <summary>
        /// Push 1 (of type int32) if value1 lower than value2, else push 0.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Clt()
            => new InstructionStruct(OpCodes.Clt);

        /// <summary>
        /// Push 1 (of type int32) if value1 lower than value2, unsigned or unordered, else push 0.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Clt_Un()
            => new InstructionStruct(OpCodes.Clt_Un);

        /// <summary>
        /// Call a virtual method on a type constrained to be type T
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Constrained(System.Type type)
            => new InstructionStruct(OpCodes.Constrained, type);

        /// <summary>
        /// Convert to native int, pushing native int on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_I()
            => new InstructionStruct(OpCodes.Conv_I);

        /// <summary>
        /// Convert to int8, pushing int32 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_I1()
            => new InstructionStruct(OpCodes.Conv_I1);

        /// <summary>
        /// Convert to int16, pushing int32 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_I2()
            => new InstructionStruct(OpCodes.Conv_I2);

        /// <summary>
        /// Convert to int32, pushing int32 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_I4()
            => new InstructionStruct(OpCodes.Conv_I4);

        /// <summary>
        /// Convert to int64, pushing int64 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_I8()
            => new InstructionStruct(OpCodes.Conv_I8);

        /// <summary>
        /// Convert to a native int (on the stack as native int) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I()
            => new InstructionStruct(OpCodes.Conv_Ovf_I);

        /// <summary>
        /// Convert unsigned to a native int (on the stack as native int) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_I_Un);

        /// <summary>
        /// Convert to an int8 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I1()
            => new InstructionStruct(OpCodes.Conv_Ovf_I1);

        /// <summary>
        /// Convert unsigned to an int8 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I1_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_I1_Un);

        /// <summary>
        /// Convert to an int16 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I2()
            => new InstructionStruct(OpCodes.Conv_Ovf_I2);

        /// <summary>
        /// Convert unsigned to an int16 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I2_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_I2_Un);

        /// <summary>
        /// Convert to an int32 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I4()
            => new InstructionStruct(OpCodes.Conv_Ovf_I4);

        /// <summary>
        /// Convert unsigned to an int32 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I4_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_I4_Un);

        /// <summary>
        /// Convert to an int64 (on the stack as int64) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I8()
            => new InstructionStruct(OpCodes.Conv_Ovf_I8);

        /// <summary>
        /// Convert unsigned to an int64 (on the stack as int64) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_I8_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_I8_Un);

        /// <summary>
        /// Convert to a native unsigned int (on the stack as native int) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U()
            => new InstructionStruct(OpCodes.Conv_Ovf_U);

        /// <summary>
        /// Convert unsigned to a native unsigned int (on the stack as native int) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_U_Un);

        /// <summary>
        /// Convert to an unsigned int8 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U1()
            => new InstructionStruct(OpCodes.Conv_Ovf_U1);

        /// <summary>
        /// Convert unsigned to an unsigned int8 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U1_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_U1_Un);

        /// <summary>
        /// Convert to an unsigned int16 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U2()
            => new InstructionStruct(OpCodes.Conv_Ovf_U2);

        /// <summary>
        /// Convert unsigned to an unsigned int16 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U2_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_U2_Un);

        /// <summary>
        /// Convert to an unsigned int32 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U4()
            => new InstructionStruct(OpCodes.Conv_Ovf_U4);

        /// <summary>
        /// Convert unsigned to an unsigned int32 (on the stack as int32) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U4_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_U4_Un);

        /// <summary>
        /// Convert to an unsigned int64 (on the stack as int64) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U8()
            => new InstructionStruct(OpCodes.Conv_Ovf_U8);

        /// <summary>
        /// Convert unsigned to an unsigned int64 (on the stack as int64) and throw an exception on overflow.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_Ovf_U8_Un()
            => new InstructionStruct(OpCodes.Conv_Ovf_U8_Un);

        /// <summary>
        /// Convert unsigned integer to floating-point, pushing F on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_R_Un()
            => new InstructionStruct(OpCodes.Conv_R_Un);

        /// <summary>
        /// Convert to float32, pushing F on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_R4()
            => new InstructionStruct(OpCodes.Conv_R4);

        /// <summary>
        /// Convert to float64, pushing F on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_R8()
            => new InstructionStruct(OpCodes.Conv_R8);

        /// <summary>
        /// Convert to native unsigned int, pushing native int on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_U()
            => new InstructionStruct(OpCodes.Conv_U);

        /// <summary>
        /// Convert to unsigned int8, pushing int32 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_U1()
            => new InstructionStruct(OpCodes.Conv_U1);

        /// <summary>
        /// Convert to unsigned int16, pushing int32 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_U2()
            => new InstructionStruct(OpCodes.Conv_U2);

        /// <summary>
        /// Convert to unsigned int32, pushing int32 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_U4()
            => new InstructionStruct(OpCodes.Conv_U4);

        /// <summary>
        /// Convert to unsigned int64, pushing int64 on stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Conv_U8()
            => new InstructionStruct(OpCodes.Conv_U8);

        /// <summary>
        /// Copy data from memory to memory.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Cpblk()
            => new InstructionStruct(OpCodes.Cpblk);

        /// <summary>
        /// Copy a value type from src to dest.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Cpobj(System.Type type)
            => new InstructionStruct(OpCodes.Cpobj, type);

        /// <summary>
        /// Divide two values to return a quotient or floating-point result.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Div()
            => new InstructionStruct(OpCodes.Div);

        /// <summary>
        /// Divide two values, unsigned, returning a quotient.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Div_Un()
            => new InstructionStruct(OpCodes.Div_Un);

        /// <summary>
        /// Duplicate the value on the top of the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Dup()
            => new InstructionStruct(OpCodes.Dup);

        /// <summary>
        /// End an exception handling filter clause.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Endfilter()
            => new InstructionStruct(OpCodes.Endfilter);

        /// <summary>
        /// End finally clause of an exception block.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Endfinally()
            => new InstructionStruct(OpCodes.Endfinally);

        /// <summary>
        /// Set all bytes in a block of memory to a given byte value.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Initblk()
            => new InstructionStruct(OpCodes.Initblk);

        /// <summary>
        /// Initialize the value at address dest.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Initobj(System.Type type)
            => new InstructionStruct(OpCodes.Initobj, type);

        /// <summary>
        /// Test if obj is an instance of class, returning null or an instance of that class or interface.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Isinst(System.Type type)
            => new InstructionStruct(OpCodes.Isinst, type);

        /// <summary>
        /// Exit current method and jump to the specified method.
        /// </summary>
        /// <param name="method"></param>
        /// <returns></returns>
        public static InstructionStruct Jmp(MethodInfo method)
            => new InstructionStruct(OpCodes.Jmp, method);

        /// <summary>
        /// Load argument numbered num onto the stack.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Ldarg(int index)
            => new InstructionStruct(OpCodes.Ldarg, index);

        /// <summary>
        /// Load argument 0 onto the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldarg_0()
            => new InstructionStruct(OpCodes.Ldarg_0);

        /// <summary>
        /// Load argument 1 onto the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldarg_1()
            => new InstructionStruct(OpCodes.Ldarg_1);

        /// <summary>
        /// Load argument 2 onto the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldarg_2()
            => new InstructionStruct(OpCodes.Ldarg_2);

        /// <summary>
        /// Load argument 3 onto the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldarg_3()
            => new InstructionStruct(OpCodes.Ldarg_3);

        /// <summary>
        /// Load argument numbered num onto the stack, short form.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Ldarg_S(int index)
            => new InstructionStruct(OpCodes.Ldarg_S, index);

        /// <summary>
        /// Fetch the address of argument argNum.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Ldarga(int index)
            => new InstructionStruct(OpCodes.Ldarga, index);

        /// <summary>
        /// Fetch the address of argument argNum, short form.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Ldarga_S(int index)
            => new InstructionStruct(OpCodes.Ldarga_S, index);

        /// <summary>
        /// Push num of type int32 onto the stack as int32.
        /// </summary>
        /// <param name="c"></param>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4(int c)
            => new InstructionStruct(OpCodes.Ldc_I4, c);

        /// <summary>
        /// Push 0 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_0()
            => new InstructionStruct(OpCodes.Ldc_I4_0);

        /// <summary>
        /// Push 1 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_1()
            => new InstructionStruct(OpCodes.Ldc_I4_1);

        /// <summary>
        /// Push 2 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_2()
            => new InstructionStruct(OpCodes.Ldc_I4_2);

        /// <summary>
        /// Push 3 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_3()
            => new InstructionStruct(OpCodes.Ldc_I4_3);

        /// <summary>
        /// Push 4 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_4()
            => new InstructionStruct(OpCodes.Ldc_I4_4);

        /// <summary>
        /// Push 5 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_5()
            => new InstructionStruct(OpCodes.Ldc_I4_5);

        /// <summary>
        /// Push 6 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_6()
            => new InstructionStruct(OpCodes.Ldc_I4_6);

        /// <summary>
        /// Push 7 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_7()
            => new InstructionStruct(OpCodes.Ldc_I4_7);

        /// <summary>
        /// Push 8 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_8()
            => new InstructionStruct(OpCodes.Ldc_I4_8);

        /// <summary>
        /// Push -1 onto the stack as int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_M1()
            => new InstructionStruct(OpCodes.Ldc_I4_M1);

        /// <summary>
        /// Push num onto the stack as int32, short form.
        /// </summary>
        /// <param name="c"></param>
        /// <returns></returns>
        public static InstructionStruct Ldc_I4_S(sbyte c)
            => new InstructionStruct(OpCodes.Ldc_I4_S, c);

        /// <summary>
        /// Push num of type int64 onto the stack as int64.
        /// </summary>
        /// <param name="c"></param>
        /// <returns></returns>
        public static InstructionStruct Ldc_I8(long c)
            => new InstructionStruct(OpCodes.Ldc_I8, c);

        /// <summary>
        /// Push num of type float32 onto the stack as F.
        /// </summary>
        /// <param name="c"></param>
        /// <returns></returns>
        public static InstructionStruct Ldc_R4(float c)
            => new InstructionStruct(OpCodes.Ldc_R4, c);

        /// <summary>
        /// Push num of type float64 onto the stack as F.
        /// </summary>
        /// <param name="c"></param>
        /// <returns></returns>
        public static InstructionStruct Ldc_R8(double c)
            => new InstructionStruct(OpCodes.Ldc_R8, c);

        /// <summary>
        /// Load the element at index onto the top of the stack.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Ldelem(System.Type type)
            => new InstructionStruct(OpCodes.Ldelem, type);

        /// <summary>
        /// Load the element with type native int at index onto the top of the stack as a native int.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_I()
            => new InstructionStruct(OpCodes.Ldelem_I);

        /// <summary>
        /// Load the element with type int8 at index onto the top of the stack as an int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_I1()
            => new InstructionStruct(OpCodes.Ldelem_I1);

        /// <summary>
        /// Load the element with type int16 at index onto the top of the stack as an int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_I2()
            => new InstructionStruct(OpCodes.Ldelem_I2);

        /// <summary>
        /// Load the element with type int32 at index onto the top of the stack as an int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_I4()
            => new InstructionStruct(OpCodes.Ldelem_I4);

        /// <summary>
        /// Load the element with type int64 at index onto the top of the stack as an int64.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_I8()
            => new InstructionStruct(OpCodes.Ldelem_I8);

        /// <summary>
        /// Load the element with type float32 at index onto the top of the stack as an F
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_R4()
            => new InstructionStruct(OpCodes.Ldelem_R4);

        /// <summary>
        /// Load the element with type float64 at index onto the top of the stack as an F.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_R8()
            => new InstructionStruct(OpCodes.Ldelem_R8);

        /// <summary>
        /// Load the element at index onto the top of the stack as an O. The type of the O is the same as the element type of the array pushed on the CIL stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_Ref()
            => new InstructionStruct(OpCodes.Ldelem_Ref);

        /// <summary>
        /// Load the element with type unsigned int8 at index onto the top of the stack as an int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_U1()
            => new InstructionStruct(OpCodes.Ldelem_U1);

        /// <summary>
        /// Load the element with type unsigned int16 at index onto the top of the stack as an int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_U2()
            => new InstructionStruct(OpCodes.Ldelem_U2);

        /// <summary>
        /// Load the element with type unsigned int32 at index onto the top of the stack as an int32.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelem_U4()
            => new InstructionStruct(OpCodes.Ldelem_U4);

        /// <summary>
        /// Load the address of element at index onto the top of the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldelema(System.Type type)
            => new InstructionStruct(OpCodes.Ldelema, type);

        /// <summary>
        /// Push the value of field of object (or value type) obj, onto the stack.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Ldfld(FieldInfo field)
            => new InstructionStruct(OpCodes.Ldfld, field);

        /// <summary>
        /// Push the address of field of object obj on the stack.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Ldflda(FieldInfo field)
            => new InstructionStruct(OpCodes.Ldflda, field);

        /// <summary>
        /// Push a pointer to a method referenced by method, on the stack.
        /// </summary>
        /// <param name="method"></param>
        /// <returns></returns>
        public static InstructionStruct Ldftn(MethodInfo method)
            => new InstructionStruct(OpCodes.Ldftn, method);

        /// <summary>
        /// Indirect load value of type native int as native int on the stack
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_I()
            => new InstructionStruct(OpCodes.Ldind_I);

        /// <summary>
        /// Indirect load value of type int8 as int32 on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_I1()
            => new InstructionStruct(OpCodes.Ldind_I1);

        /// <summary>
        /// Indirect load value of type int16 as int32 on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_I2()
            => new InstructionStruct(OpCodes.Ldind_I2);

        /// <summary>
        /// Indirect load value of type int32 as int32 on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_I4()
            => new InstructionStruct(OpCodes.Ldind_I4);

        /// <summary>
        /// Indirect load value of type int64 as int64 on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_I8()
            => new InstructionStruct(OpCodes.Ldind_I8);

        /// <summary>
        /// Indirect load value of type float32 as F on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_R4()
            => new InstructionStruct(OpCodes.Ldind_R4);

        /// <summary>
        /// Indirect load value of type float64 as F on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_R8()
            => new InstructionStruct(OpCodes.Ldind_R8);

        /// <summary>
        /// Indirect load value of type object ref as O on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_Ref()
            => new InstructionStruct(OpCodes.Ldind_Ref);

        /// <summary>
        /// Indirect load value of type unsigned int8 as int32 on the stack
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_U1()
            => new InstructionStruct(OpCodes.Ldind_U1);

        /// <summary>
        /// Indirect load value of type unsigned int16 as int32 on the stack
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_U2()
            => new InstructionStruct(OpCodes.Ldind_U2);

        /// <summary>
        /// Indirect load value of type unsigned int32 as int32 on the stack
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldind_U4()
            => new InstructionStruct(OpCodes.Ldind_U4);

        /// <summary>
        /// Push the length (of type native unsigned int) of array on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldlen()
            => new InstructionStruct(OpCodes.Ldlen);

        /// <summary>
        /// Load local variable of index indx onto stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldloc(int index)
            => new InstructionStruct(OpCodes.Ldloc, index);

        /// <summary>
        /// Load local variable of index indx onto stack.
        /// </summary>
        /// <param name="local"></param>
        /// <returns></returns>
        public static InstructionStruct Ldloc(LocalVarHandle local)
            => new InstructionStruct(OpCodes.Ldloc, local);

        /// <summary>
        /// Load local variable 0 onto stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldloc_0()
            => new InstructionStruct(OpCodes.Ldloc_0);

        /// <summary>
        /// Load local variable 1 onto stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldloc_1()
            => new InstructionStruct(OpCodes.Ldloc_1);

        /// <summary>
        /// Load local variable 2 onto stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldloc_2()
            => new InstructionStruct(OpCodes.Ldloc_2);

        /// <summary>
        /// Load local variable 3 onto stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldloc_3()
            => new InstructionStruct(OpCodes.Ldloc_3);

        /// <summary>
        /// Load local variable of index indx onto stack, short form.
        /// </summary>
        /// <param name="local"></param>
        /// <returns></returns>
        public static InstructionStruct Ldloc_S(LocalVarHandle local)
            => new InstructionStruct(OpCodes.Ldloc_S, local);

        /// <summary>
        /// Load address of local variable with index indx.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Ldloca(int index)
            => new InstructionStruct(OpCodes.Ldloca, index);

        /// <summary>
        /// Load address of local variable with index indx.
        /// </summary>
        /// <param name="local"></param>
        /// <returns></returns>
        public static InstructionStruct Ldloca(LocalVarHandle local)
            => new InstructionStruct(OpCodes.Ldloca, local);

        /// <summary>
        /// Load address of local variable with index indx, short form.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Ldloca_S(int index)
            => new InstructionStruct(OpCodes.Ldloca_S, index);

        /// <summary>
        /// Push a null reference on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ldnull()
            => new InstructionStruct(OpCodes.Ldnull);

        /// <summary>
        /// Copy the value stored at address src to the stack.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Ldobj(System.Type type)
            => new InstructionStruct(OpCodes.Ldobj, type);

        /// <summary>
        /// Push the value of the static field on the stack.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Ldsfld(FieldInfo field)
            => new InstructionStruct(OpCodes.Ldsfld, field);

        /// <summary>
        /// Push the address of the static field, field, on the stack.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Ldsflda(FieldInfo field)
            => new InstructionStruct(OpCodes.Ldsflda, field);

        /// <summary>
        /// Push a string object for the literal string.
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static InstructionStruct Ldstr(string str)
            => new InstructionStruct(OpCodes.Ldstr, str);

        /// <summary>
        /// Convert metadata token to its runtime representation.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Ldtoken(System.Type type)
            => new InstructionStruct(OpCodes.Ldtoken, type);

        /// <summary>
        /// Convert metadata token to its runtime representation.
        /// </summary>
        /// <param name="method"></param>
        /// <returns></returns>
        public static InstructionStruct Ldtoken(MethodInfo method)
            => new InstructionStruct(OpCodes.Ldtoken, method);

        /// <summary>
        /// Convert metadata token to its runtime representation.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Ldtoken(FieldInfo field)
            => new InstructionStruct(OpCodes.Ldtoken, field);

        /// <summary>
        /// Convert metadata token to its runtime representation.
        /// </summary>
        /// <param name="cons"></param>
        /// <returns></returns>
        public static InstructionStruct Ldtoken(ConstructorInfo cons)
            => new InstructionStruct(OpCodes.Ldtoken, cons);

        /// <summary>
        /// Push address of virtual method on the stack.
        /// </summary>
        /// <param name="method"></param>
        /// <returns></returns>
        public static InstructionStruct Ldvirtftn(MethodInfo method)
            => new InstructionStruct(OpCodes.Ldvirtftn, method);

        /// <summary>
        /// Exit a protected region of code.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Leave(LabelHandle target)
            => new InstructionStruct(OpCodes.Leave, target);

        /// <summary>
        /// Exit a protected region of code, short form.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Leave_S(LabelHandle target)
            => new InstructionStruct(OpCodes.Leave_S, target);

        /// <summary>
        /// Allocate space from the local memory pool.
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static InstructionStruct Localloc()
            => new InstructionStruct(OpCodes.Localloc);

        /// <summary>
        /// Push a typed reference to ptr of type class onto the stack.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Mkrefany(System.Type type)
            => new InstructionStruct(OpCodes.Mkrefany, type);

        /// <summary>
        /// Multiply values.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Mul()
            => new InstructionStruct(OpCodes.Mul);

        /// <summary>
        /// Multiply signed integer values. Signed result shall fit in same size
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Mul_Ovf()
            => new InstructionStruct(OpCodes.Mul_Ovf);

        /// <summary>
        /// Multiply unsigned integer values. Unsigned result shall fit in same size
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Mul_Ovf_Un()
            => new InstructionStruct(OpCodes.Mul_Ovf_Un);

        /// <summary>
        /// Negate value.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Neg()
            => new InstructionStruct(OpCodes.Neg);

        /// <summary>
        /// Create a new array with elements of the given type.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Newarr(System.Type type)
            => new InstructionStruct(OpCodes.Newarr, type);

        /// <summary>
        /// Allocate an uninitialized object or value type and call ctor.
        /// </summary>
        /// <param name="cons"></param>
        /// <returns></returns>
        public static InstructionStruct Newobj(ConstructorInfo cons)
            => new InstructionStruct(OpCodes.Newobj, cons);

        /// <summary>
        /// Do nothing (No operation).
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Nop()
            => new InstructionStruct(OpCodes.Nop);

        /// <summary>
        /// Bitwise complement (logical not).
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Not()
            => new InstructionStruct(OpCodes.Not);

        /// <summary>
        /// Bitwise OR of two integer values, returns an integer.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Or()
            => new InstructionStruct(OpCodes.Or);

        /// <summary>
        /// Pop value from the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Pop()
            => new InstructionStruct(OpCodes.Pop);

        /// <summary>
        /// Specify that the subsequent array address operation performs no type check at runtime, and that it returns a controlled-mutability managed pointer
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Readonly()
            => new InstructionStruct(OpCodes.Readonly);

        /// <summary>
        /// Push the type token stored in a typed reference.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Refanytype()
            => new InstructionStruct(OpCodes.Refanytype);

        /// <summary>
        /// Push the address stored in a typed reference.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Refanyval(System.Type type)
            => new InstructionStruct(OpCodes.Refanyval, type);

        /// <summary>
        /// Remainder when dividing one value by another.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Rem()
            => new InstructionStruct(OpCodes.Rem);

        /// <summary>
        /// Remainder when dividing one unsigned value by another.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Rem_Un()
            => new InstructionStruct(OpCodes.Rem_Un);

        /// <summary>
        /// Return from method, possibly with a value.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Ret()
            => new InstructionStruct(OpCodes.Ret);

        /// <summary>
        /// Rethrow the current exception.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Rethrow()
            => new InstructionStruct(OpCodes.Rethrow);

        /// <summary>
        /// Shift an integer left (shifting in zeros), return an integer.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Shl()
            => new InstructionStruct(OpCodes.Shl);

        /// <summary>
        /// Shift an integer right (shift in sign), return an integer.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Shr()
            => new InstructionStruct(OpCodes.Shr);

        /// <summary>
        /// Shift an integer right (shift in zero), return an integer.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Shr_Un()
            => new InstructionStruct(OpCodes.Shr_Un);

        /// <summary>
        /// Push the size, in bytes, of a type as an unsigned int32.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Sizeof(System.Type type)
            => new InstructionStruct(OpCodes.Sizeof, type);

        /// <summary>
        /// Store value to the argument numbered num.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Starg(int index)
            => new InstructionStruct(OpCodes.Starg, index);

        /// <summary>
        /// Store value to the argument numbered num, short form.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Starg_S(int index)
            => new InstructionStruct(OpCodes.Starg_S, index);

        /// <summary>
        /// Store value to the argument numbered num, short form.
        /// </summary>
        /// <param name="param"></param>
        /// <returns></returns>
        public static InstructionStruct Starg_S(ParamHandle param)
            => new InstructionStruct(OpCodes.Starg_S, param);

        /// <summary>
        /// Replace array element at index with the value on the stack
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Stelem(System.Type type)
            => new InstructionStruct(OpCodes.Stelem, type);

        /// <summary>
        /// Replace array element at index with the i value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_I()
            => new InstructionStruct(OpCodes.Stelem_I);

        /// <summary>
        /// Replace array element at index with the int8 value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_I1()
            => new InstructionStruct(OpCodes.Stelem_I1);

        /// <summary>
        /// Replace array element at index with the int16 value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_I2()
            => new InstructionStruct(OpCodes.Stelem_I2);

        /// <summary>
        /// Replace array element at index with the int32 value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_I4()
            => new InstructionStruct(OpCodes.Stelem_I4);

        /// <summary>
        /// Replace array element at index with the int64 value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_I8()
            => new InstructionStruct(OpCodes.Stelem_I8);

        /// <summary>
        /// Replace array element at index with the float32 value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_R4()
            => new InstructionStruct(OpCodes.Stelem_R4);

        /// <summary>
        /// Replace array element at index with the float64 value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_R8()
            => new InstructionStruct(OpCodes.Stelem_R8);

        /// <summary>
        /// Replace array element at index with the ref value on the stack.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stelem_Ref()
            => new InstructionStruct(OpCodes.Stelem_Ref);

        /// <summary>
        /// Replace the value of field of the object obj with value.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Stfld(FieldInfo field)
            => new InstructionStruct(OpCodes.Stfld, field);

        /// <summary>
        /// Store value of type native int into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_I()
            => new InstructionStruct(OpCodes.Stind_I);

        /// <summary>
        /// Store value of type int8 into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_I1()
            => new InstructionStruct(OpCodes.Stind_I1);

        /// <summary>
        /// Store value of type int16 into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_I2()
            => new InstructionStruct(OpCodes.Stind_I2);

        /// <summary>
        /// Store value of type int32 into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_I4()
            => new InstructionStruct(OpCodes.Stind_I4);

        /// <summary>
        /// Store value of type int64 into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_I8()
            => new InstructionStruct(OpCodes.Stind_I8);

        /// <summary>
        /// Store value of type float32 into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_R4()
            => new InstructionStruct(OpCodes.Stind_R4);

        /// <summary>
        /// Store value of type float64 into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_R8()
            => new InstructionStruct(OpCodes.Stind_R8);

        /// <summary>
        /// Store value of type object ref (type O) into memory at address
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stind_Ref()
            => new InstructionStruct(OpCodes.Stind_Ref);

        /// <summary>
        /// Pop a value from stack into local variable index.
        /// </summary>
        /// <param name="local"></param>
        /// <returns></returns>
        public static InstructionStruct Stloc(LocalVarHandle local)
            => new InstructionStruct(OpCodes.Stloc, local);

        /// <summary>
        /// Pop a value from stack into local variable index.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Stloc(int index)
            => new InstructionStruct(OpCodes.Stloc, index);

        /// <summary>
        /// Pop a value from stack into local variable 0.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stloc_0()
            => new InstructionStruct(OpCodes.Stloc_0);

        /// <summary>
        /// Pop a value from stack into local variable 1.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stloc_1()
            => new InstructionStruct(OpCodes.Stloc_1);

        /// <summary>
        /// Pop a value from stack into local variable 2.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stloc_2()
            => new InstructionStruct(OpCodes.Stloc_2);

        /// <summary>
        /// Pop a value from stack into local variable 3.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Stloc_3()
            => new InstructionStruct(OpCodes.Stloc_3);

        /// <summary>
        /// Pop a value from stack into local variable indx, short form.
        /// </summary>
        /// <param name="index"></param>
        /// <returns></returns>
        public static InstructionStruct Stloc_S(int index)
            => new InstructionStruct(OpCodes.Stloc_S, index);

        /// <summary>
        /// Pop a value from stack into local variable indx, short form.
        /// </summary>
        /// <param name="local"></param>
        /// <returns></returns>
        public static InstructionStruct Stloc_S(LocalVarHandle local)
            => new InstructionStruct(OpCodes.Stloc_S, local);

        /// <summary>
        /// Store a value of type typeTok at an address.
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Stobj(System.Type type)
            => new InstructionStruct(OpCodes.Stobj, type);

        /// <summary>
        /// Replace the value of the static field with val.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        public static InstructionStruct Stsfld(FieldInfo field)
            => new InstructionStruct(OpCodes.Stsfld, field);

        /// <summary>
        /// Subtract value2 from value1, returning a new value.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Sub()
            => new InstructionStruct(OpCodes.Sub);

        /// <summary>
        /// Subtract native int from a native int. Signed result shall fit in same size
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Sub_Ovf()
            => new InstructionStruct(OpCodes.Sub_Ovf);

        /// <summary>
        /// Subtract native unsigned int from a native unsigned int. Unsigned result shall fit in same size.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Sub_Ovf_Un()
            => new InstructionStruct(OpCodes.Sub_Ovf_Un);

        /// <summary>
        /// Jump to one of n values.
        /// </summary>
        /// <param name="labels"></param>
        /// <returns></returns>
        public static InstructionStruct Switch(LabelHandle[] labels)
            => new InstructionStruct(OpCodes.Switch, labels);

        /// <summary>
        /// Subsequent call terminates current method
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Tailcall()
            => new InstructionStruct(OpCodes.Tailcall);

        /// <summary>
        /// Throw an exception.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Throw()
            => new InstructionStruct(OpCodes.Throw);

        /// <summary>
        /// Subsequent pointer instruction might be unaligned.
        /// </summary>
        /// <param name="alignment"></param>
        /// <returns></returns>
        public static InstructionStruct Unaligned(int alignment)
            => new InstructionStruct(OpCodes.Unaligned, alignment);

        /// <summary>
        /// Extract a value-type from obj, its boxed representation, and push a controlled-mutability managed pointer to it to the top of the stack
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Unbox(Type type)
            => new InstructionStruct(OpCodes.Unbox, type);

        /// <summary>
        /// Extract a value-type from obj, its boxed representation, and copy to the top of the stack
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        public static InstructionStruct Unbox_Any(System.Type type)
            => new InstructionStruct(OpCodes.Unbox_Any, type);

        /// <summary>
        /// Subsequent pointer reference is volatile.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Volatile()
            => new InstructionStruct(OpCodes.Volatile);

        /// <summary>
        /// Bitwise XOR of integer values, returns an integer.
        /// </summary>
        /// <returns></returns>
        public static InstructionStruct Xor()
            => new InstructionStruct(OpCodes.Xor);

        private static string TypeStr(string typeName)
        {
            var result = typeName;
            switch (typeName)
            {
                case "System.String":
                    result = "string";
                    break;
                case "System.SByte":
                    result = "sbyte";
                    break;
                case "System.Byte":
                    result = "byte";
                    break;
                case "System.Int16":
                    result = "short";
                    break;
                case "System.UInt16":
                    result = "ushort";
                    break;
                case "System.Int32":
                    result = "int";
                    break;
                case "System.UInt32":
                    result = "uint";
                    break;
                case "System.Int64":
                    result = "long";
                    break;
                case "System.UInt64":
                    result = "ulong";
                    break;
            }
            return result;
        }

        public override string ToString()
            => ToString(null);

        public string ToString(ILBody ilBody)
        {
            var result = "";
            result += opcode;
            switch (operandType)
            {
                case OperandType.InlineField:
                {
                    var fieldVal = fieldValue;
                    result += " " +
                              $"{TypeStr(fieldVal.FieldType.ToString())} " +
                              $"{TypeStr(fieldVal.ReflectedType?.ToString())}.{fieldVal.Name}";
                    break;
                }
                case OperandType.InlineMethod:
                {
                    var methodVal = methodValue;
                    if (methodVal is MethodInfo methodInfo)
                    {
                        result += " ";
                        if (!methodInfo.IsStatic)
                            result += "instance ";
                        result += $"{TypeStr(methodInfo.ReturnType.ToString())} " +
                                  $"{TypeStr(methodInfo.ReflectedType?.ToString())}.{methodInfo.Name}()";
                    }
                    else
                    {
                        var consInfo = (ConstructorInfo) methodVal;
                        result += " ";
                        if (!consInfo.IsStatic)
                            result += "instance ";
                        result += $"void {TypeStr(consInfo.ReflectedType?.ToString())}.{consInfo.Name}()";
                    }
                    break;
                }
                case OperandType.ShortInlineBrTarget:
                case OperandType.InlineBrTarget:
                {
                    result += $" label {labelIndexValue}";
                    if (ilBody != null)
                        result += $" offset {ilBody.GetLabelOffset(labelValue)}";
                    break;
                }
                case OperandType.InlineType:
                {
                    result += $" {TypeStr(typeValue.ToString())}";
                    break;
                }
                case OperandType.InlineString:
                {
                    var str = strValue;
                    str = str.Replace("\r", "\\r");
                    str = str.Replace("\n", "\\n");
                    str = str.Replace("\"", "\\\"");
                    result += $" \"{str}\"";
                    break;
                }
                case OperandType.InlineVar:
                case OperandType.ShortInlineVar:
                {
                    if (InstrUtils.TargetsLocalVar(opcode))
                        result += $" local {localIndexValue}";
                    else
                        result += $" param {paramIndexValue}";
                    break;
                }
                case OperandType.ShortInlineI: // I1
                {
                    result += $" {sbyteValue}";
                    break;
                }
                case OperandType.InlineI: // I4
                {
                    result += $" {intValue}";
                    break;
                }
                case OperandType.InlineI8: // I8
                {
                    result += $" {longValue}";
                    break;
                }
                case OperandType.InlineR: // R8
                {
                    result += $" {doubleValue}";
                    break;
                }
                case OperandType.ShortInlineR: // R4
                {
                    result += $" {floatValue}";
                    break;
                }
                case OperandType.InlineTok:
                {
                    result += $" {memberValue}";
                    break;
                }
                case OperandType.InlineNone:
                    break;
                case OperandType.InlineSig:
                {
                    result += $" {callSiteValue}";
                    break;
                }
                case OperandType.InlineSwitch:
                {
                    var labelArrayVal = labelArrayValue;
                    result += " [\n";
                    for (var i = 0; i < labelArrayVal.Length; i++)
                    {
                        var label = labelArrayVal[i];
                        result += "label " + label.labelIndex + ",\n";
                    }
                    result += "]";
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException($"Unsupported operand type: {operandType}");
            }
            return result;
        }
    }
}
