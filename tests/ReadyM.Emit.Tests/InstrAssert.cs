using System;
using System.Linq;
using System.Reflection.Emit;
using Xunit;

namespace ReadyM.Emit.Tests
{
    internal static class InstrAssert
    {
        public static void Equal(ILBody body, InstructionStruct[] expected)
        {
            for (var i = 0; i < Math.Min(expected.Length, body.GetInstrCount()); i++)
            {
                var actual = body.GetInstr(i);
                if (expected[i].opcode != actual.opcode)
                    Assert.Fail($"Instruction {i} expected {expected[i].opcode} but got {actual.opcode}.");
                Assert.Equal(Operand(body, expected[i]), Operand(body, actual));
            }
            Assert.Equal(expected.Length, body.GetInstrCount());
        }

        private static object Operand(ILBody body, InstructionStruct instruction) => instruction.operandType switch
        {
            OperandType.InlineNone => null,
            OperandType.InlineBrTarget or OperandType.ShortInlineBrTarget => body.GetLabelOffset(instruction.labelValue),
            OperandType.InlineSwitch => instruction.labelArrayValue.Select(body.GetLabelOffset).ToArray(),
            OperandType.InlineField => instruction.fieldValue,
            OperandType.InlineI => instruction.intValue,
            OperandType.InlineI8 => instruction.longValue,
            OperandType.InlineMethod => instruction.methodValue,
            OperandType.InlineR => instruction.doubleValue,
            OperandType.InlineSig => instruction.callSiteValue,
            OperandType.InlineString => instruction.strValue,
            OperandType.InlineTok => instruction.memberValue,
            OperandType.InlineType => instruction.typeValue,
            OperandType.InlineVar or OperandType.ShortInlineVar =>
                instruction.hasLocalVarValue ? instruction.localVarValue : instruction.paramValue,
            OperandType.ShortInlineI => instruction.sbyteValue,
            OperandType.ShortInlineR => instruction.floatValue,
            _ => throw new ArgumentOutOfRangeException(nameof(instruction))
        };
    }
}
