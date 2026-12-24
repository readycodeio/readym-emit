using System;
using System.Collections.Generic;
using System.Diagnostics.SymbolStore;
using System.Linq.Expressions;
using System.Reflection.Emit;

namespace ReadyM.Emit
{
    public struct DebugInfoBuilder
    {
        private struct DebugInfoEntry
        {
            public LabelTarget labelTarget;
            public DocHandle docHandle;
            public int startLine;
            public int startColumn;
            public int endLine;
            public int endColumn;
        }

        private struct DocEntry
        {
            public ISymbolDocumentWriter symbolWriter;
            public List<DebugInfoHandle> debugInfos;
        }

        private ModuleBuilder _moduleBuilder;
        private List<DocEntry> _docEntries;
        private Dictionary<string, DocHandle> _docByFilePath;
        private List<DebugInfoEntry> _debugInfos;

        public DocHandle GetOrCreateDoc(string filePath)
        {
            if (!_docByFilePath.TryGetValue(filePath, out var docHandle))
            {
                docHandle = CreateDoc(filePath);
            }
            return docHandle;
        }

        public DocHandle CreateDoc(string filePath)
        {
            var docIndex = _docEntries.Count;
            var docHandle = new DocHandle(docIndex);

            var docEntry = new DocEntry()
            {
                symbolWriter = _moduleBuilder.DefineDocument(
                    filePath,
                    Guid.Empty
                ),
                debugInfos = new List<DebugInfoHandle>()
            };
            _docEntries.Add(docEntry);
            _docByFilePath.Add(filePath, docHandle);

            return docHandle;
        }

        public DebugInfoHandle CreateDebugInfo(DocHandle docHandle)
        {
            var debugIndex = _debugInfos.Count;
            var debugHandle = new DebugInfoHandle(debugIndex);

            var entry = new DebugInfoEntry()
            {
                labelTarget = null,
                docHandle = docHandle,
                startLine = -1,
                startColumn = -1,
                endLine = -1,
                endColumn = -1,
            };
            _debugInfos.Add(entry);

            var docEntry = _docEntries[docHandle.docIndex];
            docEntry.debugInfos.Add(debugHandle);

            return debugHandle;
        }

        public void SetLine(DebugInfoHandle docHandle, int line)
            => SetLine(docHandle, line, 1, line, 80);

        public void SetLine(DebugInfoHandle docHandle, int startLine, int startColumn, int endLine, int endColumn)
        {
            var entry = _debugInfos[docHandle.debugIndex];
            entry.startLine = startLine;
            entry.startColumn = startColumn;
            entry.endLine = endLine;
            entry.endColumn = endColumn;
            _debugInfos[docHandle.debugIndex] = entry;
        }

        public void SetLabelTarget(DebugInfoHandle debugInfoHandle, LabelTarget target)
        {
            var entry = _debugInfos[debugInfoHandle.debugIndex];
            entry.labelTarget = target;
            _debugInfos[debugInfoHandle.debugIndex] = entry;
        }

        public DebugInfoStruct GetDebugInfo(DebugInfoHandle debugInfoHandle)
        {
            var debugEntry = _debugInfos[debugInfoHandle.debugIndex];
            if (debugEntry.docHandle == DocHandle.Invalid)
                throw new InvalidOperationException();
            return new DebugInfoStruct(
                debugEntry.docHandle,
                debugEntry.startLine,
                debugEntry.startColumn,
                debugEntry.endLine,
                debugEntry.endColumn
            );
        }

        public int GetDebugInfoCount(DocHandle docHandle)
            => _docEntries[docHandle.docIndex].debugInfos.Count;

        public DebugInfoHandle GetDebugHandle(DocHandle docHandle, int index)
            => _docEntries[docHandle.docIndex].debugInfos[index];

        public static DebugInfoBuilder Create(ModuleBuilder moduleBuilder)
            => new DebugInfoBuilder()
            {
                _docEntries = new List<DocEntry>(),
                _docByFilePath = new Dictionary<string, DocHandle>(),
                _debugInfos = new List<DebugInfoEntry>(),
                _moduleBuilder = moduleBuilder,
            };

        public LabelTarget GetLabelTarget(DebugInfoHandle handle)
        {
            var labelTarget = _debugInfos[handle.debugIndex].labelTarget;
            if (labelTarget == null)
                throw new InvalidOperationException();
            return labelTarget;
        }

        public int GetDocCount()
            => _docEntries.Count;

        public DocHandle GetDoc(int index)
            => new DocHandle(index);

        public DocHandle GetDoc(DebugInfoHandle debugInfoHandle)
            => _debugInfos[debugInfoHandle.debugIndex].docHandle;

        public ISymbolDocumentWriter GetSymbolWriter(DocHandle docHandle)
            => _docEntries[docHandle.docIndex].symbolWriter;

        public bool IsValid()
            => _docEntries != null;
    }
}
