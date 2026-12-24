using System.Reflection.Emit;

namespace ReadyM.Emit
{
    internal static class InstrUtils
    {
        // Edits and implicit exception instructions can move a target out of short-branch range.
        internal static OpCode LongBranch(OpCode opcode) => opcode.Name switch
        {
            "br.s" => OpCodes.Br,
            "brfalse.s" => OpCodes.Brfalse,
            "brtrue.s" => OpCodes.Brtrue,
            "beq.s" => OpCodes.Beq,
            "bge.s" => OpCodes.Bge,
            "bgt.s" => OpCodes.Bgt,
            "ble.s" => OpCodes.Ble,
            "blt.s" => OpCodes.Blt,
            "bne.un.s" => OpCodes.Bne_Un,
            "bge.un.s" => OpCodes.Bge_Un,
            "bgt.un.s" => OpCodes.Bgt_Un,
            "ble.un.s" => OpCodes.Ble_Un,
            "blt.un.s" => OpCodes.Blt_Un,
            "leave.s" => OpCodes.Leave,
            _ => opcode
        };

        public static bool TargetsLocalVar(OpCode opcode)
            => (
                opcode == OpCodes.Ldloc ||
                opcode == OpCodes.Ldloca ||
                opcode == OpCodes.Ldloc_0 ||
                opcode == OpCodes.Ldloc_1 ||
                opcode == OpCodes.Ldloc_2 ||
                opcode == OpCodes.Ldloc_3 ||
                opcode == OpCodes.Ldloca_S ||
                opcode == OpCodes.Ldloc_S ||
                opcode == OpCodes.Stloc ||
                opcode == OpCodes.Stloc_0 ||
                opcode == OpCodes.Stloc_1 ||
                opcode == OpCodes.Stloc_2 ||
                opcode == OpCodes.Stloc_3 ||
                opcode == OpCodes.Stloc_S
            );
    }
}
