# ReadyM.Emit

Read, inspect, edit and re-emit .NET 10 method bodies. ReadyM.Emit keeps
instructions, branch targets, locals, exception clauses and resolved runtime
members in a single method model. It has no dependency on a scripting engine.

## Build and test

Use the .NET 10 SDK and run `dotnet test ReadyM.Emit.slnx -c Release`.
The xUnit tests run on Windows and Linux. You can test the core independently.

| Project | Tests | Dependencies |
| --- | --- | --- |
| [ReadyM.Emit](src/ReadyM.Emit) | [Core tests](tests/ReadyM.Emit.Tests) | .NET 10 only |
| [ReadyM.Emit.Cecil](src/ReadyM.Emit.Cecil) | [Adapter tests](tests/ReadyM.Emit.Cecil.Tests) | ReadyM.Emit and Mono.Cecil |

Reference only `ReadyM.Emit` for reflection, expression trees and dynamic
methods. Run `dotnet test tests/ReadyM.Emit.Tests -c Release` to test the core
without restoring the optional adapter.

## Copy a compiled expression

```csharp
using System;
using System.Linq.Expressions;
using ReadyM.Emit;

Expression<Func<int, int>> expression = x => x + 2;
var original = expression.Compile();
var method = original.Method;
var code = ILMethod.Read(method);

Console.WriteLine(code.body);
var emitted = code.Emit("AddTwo", method.Module);
var copy = emitted.CreateDelegate<Func<int, int>>(original.Target);
Console.WriteLine(copy(40)); // 42
```

The example explicitly reuses the original delegate's closure. A caller can
supply a different target with a compatible layout. The method model refers to
live CLR members and does not serialize the delegate's state.

## Working with methods

- `ILMethod.GetCodeSize(method)` returns the IL length in bytes, or -1 if
  unavailable. It skips instruction decoding.
- `ILMethod.Read(method)` accepts closed methods with a fixed argument list.
  Instance methods have an explicit first parameter for the receiver. A value
  type receiver is passed by reference.
- `body.GetInstr(i)` and `body.SetInstr(i, instruction)` operate on instruction
  indexes. `AddBefore` and `AddAfter` update label offsets. Branches reference
  labels. Exception region ends are exclusive.
- `ILMethod.Emit` creates a dynamic method. For hand-built bodies use the
  lower-level `ReadyM.Emit.Compile.ReflectionWriter`. It also supports
  `MethodBuilder` and records sequence points for persisted assemblies.
- `ReadyM.Emit.Compile.MonoCecilWriter.WriteMethod` fills an empty Cecil
  method attached to a module. Supply the name, attributes and return type.
  See [the executable examples](tests/ReadyM.Emit.Cecil.Tests/MonoCecilWriterTests.cs).

## Boundaries

Use trusted methods and trusted edits only. The reflection writer can access
non-public members. This library does not verify IL or sandbox execution.

Reading a dynamic method uses private .NET 10 CoreCLR fields isolated in
[the dynamic reader](src/ReadyM.Emit/Decompile/ILDecompiler.Dynamic.cs).
Finalize it with `CreateDelegate` first. The reader accepts `ILGenerator`
bodies and rejects raw `DynamicILInfo`. Other runtimes and changes to private
field layouts may prevent reading.

The reflection writer requires nested, contiguous exception regions in
handler dispatch order. Some indirect calls, including unmanaged convention
`0x09` and signatures carrying runtime handles outside the local signature,
are unsupported. Portable PDBs are optional.

## License

[Apache License 2.0](LICENSE.md). See the [third-party notices](THIRD-PARTY-NOTICES.txt)
for portions of the signature reader.
