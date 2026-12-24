using System;
using System.Collections.Generic;
using System.Text;
using ReadyM.Emit.Decompile;

namespace ReadyM.Emit
{
    public class ILBody
    {
        private readonly List<InstructionStruct> _instrs;
        private readonly List<int> _offsetByLabel;
        private readonly List<(TypeStruct Type, bool Pinned)> _locals;
        private readonly List<ExcClauseStruct> _excClauses;
        private readonly List<TypeStruct> _params;
        private readonly List<SequencePointStruct> _sequencePoints;
        private LabelHandle _lastInstrHandle;

        public bool InitLocals { get; set; } = true;

        /// <summary>When true, parameter zero represents the instance receiver.</summary>
        public bool HasThis { get; set; }

        public int GetInstrCount()
            => _instrs.Count;

        public InstructionStruct GetInstr(int offset)
            => _instrs[offset];

        public void SetInstr(int offset, InstructionStruct instr)
            => _instrs[offset] = instr;

        public int GetParamCount()
            => _params.Count;

        public int GetLocalVarCount()
            => _locals.Count;

        public int GetLabelCount()
            => _offsetByLabel.Count;

        public int GetExcClauseCount()
            => _excClauses.Count;

        public ILBody()
        {
            _instrs = new List<InstructionStruct>();
            _offsetByLabel = new List<int>();
            _locals = new();
            _excClauses = new List<ExcClauseStruct>();
            _params = new List<TypeStruct>();
            _sequencePoints = new List<SequencePointStruct>();
        }

        public ParamHandle AddParam(TypeStruct paramType)
        {
            var paramIndex = _params.Count;
            _params.Add(paramType);
            return new ParamHandle(paramIndex);
        }

        public LocalVarHandle AddLocalVar(TypeStruct localType, bool pinned = false)
        {
            var localIndex = _locals.Count;
            _locals.Add((localType, pinned));
            return new LocalVarHandle(localIndex);
        }

        public void AddExcClause(ExcClauseStruct excClause)
        {
            _excClauses.Add(excClause);
        }

        public LabelHandle AddLabel()
        {
            var labelIndex = _offsetByLabel.Count;
            _offsetByLabel.Add(-1);
            return new LabelHandle(labelIndex);
        }

        public void SetOffset(LabelHandle label, LabelHandle other)
        {
            if (_offsetByLabel[label.labelIndex] >= 0)
                throw new InvalidOperationException("Label offset already set");
            _offsetByLabel[label.labelIndex] = other.labelIndex == _offsetByLabel.Count
                ? _instrs.Count
                : GetLabelOffset(other);
        }

        public LabelHandle AddInstr(InstructionStruct instr)
        {
            var offset = _instrs.Count;
            _instrs.Add(instr);
            var labelIndex = _offsetByLabel.Count;
            _offsetByLabel.Add(offset);
            _lastInstrHandle = new LabelHandle(labelIndex);
            return _lastInstrHandle;
        }

        public LabelHandle AddAfter(LabelHandle handle, InstructionStruct instr)
        {
            var offset = GetLabelOffset(handle);
            _instrs.Insert(offset + 1, instr);
            for (var i = 0; i < _offsetByLabel.Count; i++)
            {
                if (_offsetByLabel[i] > offset)
                    _offsetByLabel[i]++;
            }
            ShiftSequencePoints(offset + 1);

            var labelIndex = _offsetByLabel.Count;
            _offsetByLabel.Add(offset + 1);
            _lastInstrHandle = new LabelHandle(labelIndex);
            return _lastInstrHandle;
        }

        public LabelHandle AddBefore(LabelHandle handle, InstructionStruct instr)
        {
            var offset = GetLabelOffset(handle);
            _instrs.Insert(offset, instr);
            for (var i = 0; i < _offsetByLabel.Count; i++)
            {
                if (_offsetByLabel[i] >= offset)
                    _offsetByLabel[i]++;
            }
            ShiftSequencePoints(offset);

            var labelIndex = _offsetByLabel.Count;
            _offsetByLabel.Add(offset);
            _lastInstrHandle = new LabelHandle(labelIndex);
            return _lastInstrHandle;
        }

        public LocalVarHandle GetLocalVar(int idx)
        {
            if (idx < 0 || idx >= _locals.Count)
                throw new InvalidOperationException();
            return new LocalVarHandle(idx);
        }

        public ParamHandle GetParam(int idx)
        {
            if (idx < 0 || idx >= _params.Count)
                throw new InvalidOperationException();
            return new ParamHandle(idx);
        }

        public TypeStruct GetParamType(ParamHandle handle)
            => _params[handle.paramIndex];

        public TypeStruct GetLocalVarType(LocalVarHandle handle)
            => _locals[handle.localVarIndex].Type;

        public bool IsPinned(LocalVarHandle handle)
            => _locals[handle.localVarIndex].Pinned;

        public LabelHandle GetOffsetLabel(int offset)
        {
            for (var i = 0; i < _offsetByLabel.Count; i++)
            {
                if (_offsetByLabel[i] == offset)
                    return new LabelHandle(i);
            }
            throw new ArgumentException($"No label found for instruction offset: {offset}");
        }

        public int GetLabelOffset(LabelHandle label)
        {
            var offset = _offsetByLabel[label.labelIndex];
            if (offset < 0)
                throw new InvalidOperationException($"Label offset not set for label: {label}");
            return offset;
        }

        public override string ToString()
        {
            var result = new StringBuilder();
            var instrCount = GetInstrCount();
            for (var offset = 0; offset < instrCount; offset++)
            {
                var instr = GetInstr(offset);
                result.Append($"[Offset: {offset}] {instr.ToString(this)}\n");
            }
            return result.ToString();
        }

        public LabelHandle GetLabel(int idx)
        {
            if (idx < 0 || idx >= _offsetByLabel.Count)
                throw new InvalidOperationException();
            return new LabelHandle(idx);
        }

        public ExcClauseStruct GetExcClause(int idx)
        {
            if (idx < 0 || idx >= _excClauses.Count)
                throw new InvalidOperationException();
            return _excClauses[idx];
        }

        private void ShiftSequencePoints(int offset)
        {
            for (var i = 0; i < _sequencePoints.Count; i++)
            {
                var point = _sequencePoints[i];
                if (point.offset >= offset)
                {
                    point.offset++;
                    _sequencePoints[i] = point;
                }
            }
        }

        public int GetSequencePointCount()
            => _sequencePoints.Count;

        public SequencePointStruct GetSequencePoint(int idx)
            => _sequencePoints[idx];

        public void AddSequencePoint(int offset, string docPath, int line, int column, int endLine, int endColumn)
            => _sequencePoints.Add(new SequencePointStruct()
            {
                offset = offset,
                docPath = docPath,
                startLine = line,
                startColumn = column,
                endLine = endLine,
                endColumn = endColumn,
            });

        public LabelHandle LastInstrHandle()
            => _lastInstrHandle;

        public LabelHandle NextInstrHandle()
        {
            var labelIndex = _offsetByLabel.Count;
            return new LabelHandle(labelIndex);
        }
    }
}
