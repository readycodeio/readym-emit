using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace ReadyM.Emit.Decompile
{
    internal static class PortableSymbols
    {
        public static void Read(MethodInfo method, ILBody body, Dictionary<int, LabelHandle> offsets)
        {
            if (method.Module.Assembly.IsDynamic || string.IsNullOrEmpty(method.Module.Assembly.Location))
                return;

            var path = method.Module.FullyQualifiedName;
            try
            {
                using var pe = new PEReader(File.OpenRead(path));
                var metadata = pe.GetMetadataReader();
                if (metadata.GetGuid(metadata.GetModuleDefinition().Mvid) != method.Module.ModuleVersionId ||
                    !pe.TryOpenAssociatedPortablePdb(path, OpenSymbols, out var provider, out _))
                    return;

                using (provider)
                {
                    var reader = provider.GetMetadataReader();
                    var handle = (MethodDefinitionHandle)MetadataTokens.Handle(method.MetadataToken);
                    var info = reader.GetMethodDebugInformation(handle);
                    foreach (var point in info.GetSequencePoints())
                    {
                        if (point.IsHidden || !offsets.TryGetValue(point.Offset, out var label))
                            continue;
                        var doc = reader.GetDocument(point.Document);
                        body.AddSequencePoint(body.GetLabelOffset(label), reader.GetString(doc.Name),
                            point.StartLine, point.StartColumn, point.EndLine, point.EndColumn);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException)
            {
                // IL is still usable when the backing file or matching symbols are unavailable.
            }
        }

        private static Stream OpenSymbols(string path)
            => File.Exists(path) ? File.OpenRead(path) : null;
    }
}
