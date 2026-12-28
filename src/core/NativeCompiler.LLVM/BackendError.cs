// An error the backend reports (Backend.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

public sealed record BackendError(string Code, string Message, string Where, SourceSpan? Span);
