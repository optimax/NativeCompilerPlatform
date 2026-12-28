// Target C-ABI struct-by-value lowering (System V AMD64, AAPCS64, Windows x64, Windows x86) for native imports,
// exports, unmanaged callbacks (FunctionAddress) and unmanaged function pointers / delegates (NativeThunk).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    enum CAbiKind
    {
        Direct,
        Coerce,
        IndirectCopy,
        ByVal,
        Sret,
    }

    sealed record CAbiParam(
        HType Type,
        bool ByRef,
        CAbiKind Kind,
        IntPtr[] LlvmTypes,
        IntPtr StructLlvmType,
        ulong StructSize,
        uint StructAlign,
        uint AttrAlign,
        bool BoolAsByte);

    sealed record CAbiReturn(
        HType Type,
        bool ByRef,
        CAbiKind Kind,
        IntPtr LlvmReturnType,
        IntPtr[] CoercedParts,
        IntPtr StructLlvmType,
        ulong StructSize,
        uint StructAlign,
        bool BoolAsByte);

    sealed record CAbiSignature(
        IntPtr FunctionType,
        CAbiReturn Return,
        CAbiParam[] Parameters,
        bool HasStructAdaptation);

    readonly Dictionary<string, CAbiSignature> _cAbiImports = new(StringComparer.Ordinal);
    readonly Dictionary<string, IntPtr> _callbackThunks = new(StringComparer.Ordinal);

    /// <summary>Whether an HNIR function signature passes or returns any struct by value.</summary>
    static bool HasStructByValue(IEnumerable<(HType Type, bool ByRef)> parameters, HType returnType, bool returnsByRef) =>
        (!returnsByRef && returnType is StructType) || parameters.Any(p => !p.ByRef && p.Type is StructType);

    static bool HasStructByValue(Function f) =>
        HasStructByValue(f.Parameters.Select(p => (p.Type, p.ByRef)), f.Return, f.ReturnsByRef);

    /// <summary>Computes the target C-ABI LLVM signature and per-parameter / return adaptation plan.</summary>
    CAbiSignature ComputeCAbiSignature(IEnumerable<(HType Type, bool ByRef)> parameters, HType returnType, bool returnsByRef, bool boolAsByte)
    {
        var paramList = parameters.ToArray();
        var llvmParams = new List<IntPtr>();
        var layout = LLVMGetModuleDataLayout(llvmModule);
        bool hasStruct = false;
        int gprLeft = 6, sseLeft = 8;

        IntPtr DirectType(HType t, bool byRef) => byRef ? _ptr : t is VoidType ? _void : boolAsByte && t == HType.Bool ? _i8 : LlvmType(t)!.Value;

        // 1. Classify return type first (SysV sret consumes one GPR, rdi).
        CAbiReturn ret;
        if (!returnsByRef && returnType is StructType)
        {
            hasStruct = true;
            var structLlvm = LlvmType(returnType)!.Value;
            var size = LLVMABISizeOfType(layout, structLlvm);
            var align = Math.Max(1u, LLVMABIAlignmentOfType(layout, structLlvm));
            if (StructHasFloatingPoint(returnType)) _usesFloat = true;
            if (size == 0)
            {
                ret = new(returnType, false, CAbiKind.Direct, structLlvm, [], structLlvm, 0, align, false);
            }
            else if (_isPosix && !_isArm64)
            {
                // System V AMD64 (macos-x64, linux-x64).
                if (SysVClassify(returnType, structLlvm, size, layout) is { } eb)
                {
                    var parts = eb.Select(e => e.LlvmType).ToArray();
                    var retLlvm = parts.Length == 1 ? parts[0] : LLVMStructTypeInContext(context, parts, 2, 0);
                    ret = new(returnType, false, CAbiKind.Coerce, retLlvm, parts, structLlvm, size, align, false);
                }
                else
                {
                    gprLeft--;
                    llvmParams.Add(_ptr);
                    ret = new(returnType, false, CAbiKind.Sret, _void, [], structLlvm, size, align, false);
                }
            }
            else if (_isArm64)
            {
                // AAPCS64 (macos-arm64, linux-arm64, win-arm64).
                if (TryGetHfa(returnType, size, layout) is { } hfa)
                {
                    ret = new(returnType, false, CAbiKind.Coerce, hfa, [hfa], structLlvm, size, align, false);
                }
                else if (size <= 16)
                {
                    var coerced = Aapcs64IntAggregate(size, align);
                    ret = new(returnType, false, CAbiKind.Coerce, coerced, [coerced], structLlvm, size, align, false);
                }
                else
                {
                    llvmParams.Add(_ptr);
                    ret = new(returnType, false, CAbiKind.Sret, _void, [], structLlvm, size, align, false);
                }
            }
            else
            {
                // Windows x64 and Windows x86: power-of-2 sizes {1,2,4,8} return in integer registers; others via sret.
                if (size is 1 or 2 or 4 or 8)
                {
                    var coerced = LLVMIntTypeInContext(context, (uint)(size * 8));
                    ret = new(returnType, false, CAbiKind.Coerce, coerced, [coerced], structLlvm, size, align, false);
                }
                else
                {
                    llvmParams.Add(_ptr);
                    ret = new(returnType, false, CAbiKind.Sret, _void, [], structLlvm, size, align, false);
                }
            }
        }
        else
        {
            var isBool = !returnsByRef && boolAsByte && returnType == HType.Bool;
            ret = new(returnType, returnsByRef, CAbiKind.Direct, DirectType(returnType, returnsByRef), [], IntPtr.Zero, 0, 1, isBool);
        }

        // 2. Classify parameters left to right.
        var adapted = new CAbiParam[paramList.Length];
        for (int i = 0; i < paramList.Length; i++)
        {
            var (pType, byRef) = paramList[i];
            if (!byRef && pType is StructType)
            {
                hasStruct = true;
                var structLlvm = LlvmType(pType)!.Value;
                var size = LLVMABISizeOfType(layout, structLlvm);
                var align = Math.Max(1u, LLVMABIAlignmentOfType(layout, structLlvm));
                if (StructHasFloatingPoint(pType)) _usesFloat = true;
                if (size == 0)
                {
                    llvmParams.Add(structLlvm);
                    adapted[i] = new(pType, false, CAbiKind.Direct, [structLlvm], structLlvm, 0, align, align, false);
                }
                else if (_isPosix && !_isArm64)
                {
                    // System V AMD64: <= 16 B classified into eightbytes if enough GPR/SSE registers remain, else byval.
                    if (SysVClassify(pType, structLlvm, size, layout) is { } eb)
                    {
                        int needGpr = 0, needSse = 0;
                        foreach (var e in eb)
                        {
                            if (e.IsSse) needSse++;
                            else needGpr++;
                        }
                        if (needGpr <= gprLeft && needSse <= sseLeft)
                        {
                            gprLeft -= needGpr;
                            sseLeft -= needSse;
                            var parts = eb.Select(e => e.LlvmType).ToArray();
                            llvmParams.AddRange(parts);
                            adapted[i] = new(pType, false, CAbiKind.Coerce, parts, structLlvm, size, align, align, false);
                            continue;
                        }
                    }
                    llvmParams.Add(_ptr);
                    adapted[i] = new(pType, false, CAbiKind.ByVal, [_ptr], structLlvm, size, align, align, false);
                }
                else if (_isArm64)
                {
                    // AAPCS64: HFA as [N x float/double], non-HFA <= 16 B as integer aggregate, > 16 B as indirect copy ptr.
                    if (TryGetHfa(pType, size, layout) is { } hfa)
                    {
                        llvmParams.Add(hfa);
                        adapted[i] = new(pType, false, CAbiKind.Coerce, [hfa], structLlvm, size, align, align, false);
                    }
                    else if (size <= 16)
                    {
                        var coerced = Aapcs64IntAggregate(size, align);
                        llvmParams.Add(coerced);
                        adapted[i] = new(pType, false, CAbiKind.Coerce, [coerced], structLlvm, size, align, align, false);
                    }
                    else
                    {
                        llvmParams.Add(_ptr);
                        adapted[i] = new(pType, false, CAbiKind.IndirectCopy, [_ptr], structLlvm, size, align, align, false);
                    }
                }
                else if (_isX86)
                {
                    // Windows x86: all structs by value pass on stack via byval(%T) align 4.
                    llvmParams.Add(_ptr);
                    adapted[i] = new(pType, false, CAbiKind.ByVal, [_ptr], structLlvm, size, align, 4u, false);
                }
                else
                {
                    // Windows x64: power-of-2 sizes {1,2,4,8} coerced to i8/i16/i32/i64; others passed by indirect copy ptr.
                    if (size is 1 or 2 or 4 or 8)
                    {
                        var coerced = LLVMIntTypeInContext(context, (uint)(size * 8));
                        llvmParams.Add(coerced);
                        adapted[i] = new(pType, false, CAbiKind.Coerce, [coerced], structLlvm, size, align, align, false);
                    }
                    else
                    {
                        llvmParams.Add(_ptr);
                        adapted[i] = new(pType, false, CAbiKind.IndirectCopy, [_ptr], structLlvm, size, align, align, false);
                    }
                }
            }
            else
            {
                if (_isPosix && !_isArm64)
                {
                    if (!byRef && pType is PrimitiveType { Kind: PrimitiveKind.F32 or PrimitiveKind.F64 }) sseLeft = Math.Max(0, sseLeft - 1);
                    else gprLeft = Math.Max(0, gprLeft - 1);
                }
                var isBool = !byRef && boolAsByte && pType == HType.Bool;
                var direct = DirectType(pType, byRef);
                llvmParams.Add(direct);
                adapted[i] = new(pType, byRef, CAbiKind.Direct, [direct], IntPtr.Zero, 0, 1, 1, isBool);
            }
        }

        var fnType = LLVMFunctionType(ret.LlvmReturnType, [.. llvmParams], (uint)llvmParams.Count, 0);
        return new(fnType, ret, adapted, hasStruct);
    }

    /// <summary>Whether a struct contains any floating-point field at any depth (for Windows COFF _fltused).</summary>
    bool StructHasFloatingPoint(HType type) => type switch
    {
        PrimitiveType { Kind: PrimitiveKind.F32 or PrimitiveKind.F64 } => true,
        FixedBufferType fb => StructHasFloatingPoint(fb.Element),
        StructType s when _structs.TryGetValue(s.Name, out var info) => info.Def.Fields.Any(f => StructHasFloatingPoint(f.Type)),
        _ => false,
    };

    /// <summary>AAPCS64 integer coercion type for non-HFA structs of size 1..16 bytes.</summary>
    IntPtr Aapcs64IntAggregate(ulong size, uint align) => size <= 8
        ? LLVMIntTypeInContext(context, (uint)(size * 8))
        : align >= 16 ? LLVMIntTypeInContext(context, 128) : LLVMArrayType2(_i64, 2);

    /// <summary>
    /// AAPCS64 Homogeneous Floating-Point Aggregate (HFA): 1..4 leaf fields all of identical float or double type
    /// with zero padding bytes. Returns [N x float] or [N x double], or null if not an HFA.
    /// </summary>
    IntPtr? TryGetHfa(HType type, ulong totalSize, IntPtr layout)
    {
        PrimitiveKind? elemKind = null;
        int count = 0;
        bool Walk(HType t)
        {
            switch (t)
            {
                case PrimitiveType { Kind: PrimitiveKind.F32 or PrimitiveKind.F64 } p:
                    if (elemKind is not null && elemKind != p.Kind) return false;
                    elemKind = p.Kind;
                    count++;
                    return count <= 4;
                case FixedBufferType fb:
                    for (int k = 0; k < fb.Length; k++)
                        if (!Walk(fb.Element)) return false;
                    return true;
                case StructType s when _structs.TryGetValue(s.Name, out var info):
                    foreach (var f in info.Def.Fields)
                        if (!Walk(f.Type)) return false;
                    return true;
                default:
                    return false;
            }
        }
        if (!Walk(type) || elemKind is null || count is < 1 or > 4) return null;
        ulong elemBytes = elemKind == PrimitiveKind.F64 ? 8ul : 4ul;
        if (totalSize != (ulong)count * elemBytes) return null;
        return LLVMArrayType2(elemKind == PrimitiveKind.F64 ? _f64 : _f32, (ulong)count);
    }

    enum SysVEightbyteClass { NoClass, Sse, Integer }

    readonly record struct SysVEightbyte(IntPtr LlvmType, bool IsSse);

    /// <summary>
    /// System V AMD64 ABI §3.2.3 eightbyte classification for structs up to 16 bytes.
    /// Returns 1 or 2 coerced eightbyte LLVM types, or null if the struct must be passed/returned in MEMORY.
    /// </summary>
    SysVEightbyte[]? SysVClassify(HType type, IntPtr structLlvm, ulong totalSize, IntPtr layout)
    {
        if (totalSize == 0 || totalSize > 16) return null;
        int count = totalSize <= 8 ? 1 : 2;
        var classes = new SysVEightbyteClass[count];
        var hasLowFloat = new bool[count];
        var hasHighFloat = new bool[count];
        var hasDouble = new bool[count];

        bool Merge(int eb, SysVEightbyteClass cls)
        {
            if (eb < 0 || eb >= count) return false;
            if (classes[eb] == cls) return true;
            if (classes[eb] == SysVEightbyteClass.NoClass) { classes[eb] = cls; return true; }
            if (cls == SysVEightbyteClass.NoClass) return true;
            classes[eb] = SysVEightbyteClass.Integer;
            return true;
        }

        bool Walk(HType t, ulong offset)
        {
            switch (t)
            {
                case PrimitiveType p:
                {
                    var llvm = LlvmType(p)!.Value;
                    var fSize = LLVMABISizeOfType(layout, llvm);
                    var fAlign = Math.Max(1u, LLVMABIAlignmentOfType(layout, llvm));
                    if (offset % fAlign != 0) return false;
                    int eb = (int)(offset / 8);
                    if (p.Kind == PrimitiveKind.F64)
                    {
                        hasDouble[eb] = true;
                        return Merge(eb, SysVEightbyteClass.Sse);
                    }
                    if (p.Kind == PrimitiveKind.F32)
                    {
                        if ((offset % 8) == 0) hasLowFloat[eb] = true;
                        else hasHighFloat[eb] = true;
                        return Merge(eb, SysVEightbyteClass.Sse);
                    }
                    int endEb = (int)((offset + fSize - 1) / 8);
                    for (int k = eb; k <= endEb; k++)
                        if (!Merge(k, SysVEightbyteClass.Integer)) return false;
                    return true;
                }
                case EnumType et:
                    return Walk(et.Underlying, offset);
                case PointerType:
                {
                    if (offset % 8 != 0) return false;
                    return Merge((int)(offset / 8), SysVEightbyteClass.Integer);
                }
                case FixedBufferType fb:
                {
                    var elemLlvm = LlvmType(fb.Element)!.Value;
                    var elemSize = LLVMABISizeOfType(layout, elemLlvm);
                    for (int k = 0; k < fb.Length; k++)
                        if (!Walk(fb.Element, offset + (ulong)k * elemSize)) return false;
                    return true;
                }
                case StructType s when _structs.TryGetValue(s.Name, out var info):
                {
                    for (int i = 0; i < info.Def.Fields.Length; i++)
                    {
                        var fieldOffset = LLVMOffsetOfElement(layout, info.Type, (uint)i);
                        if (!Walk(info.Def.Fields[i].Type, offset + fieldOffset)) return false;
                    }
                    return true;
                }
                default:
                    return false;
            }
        }

        if (!Walk(type, 0)) return null;
        var result = new SysVEightbyte[count];
        for (int eb = 0; eb < count; eb++)
        {
            if (classes[eb] == SysVEightbyteClass.Sse)
            {
                IntPtr ebType = hasDouble[eb] ? _f64
                    : hasHighFloat[eb] ? LLVMVectorType(_f32, 2)
                    : _f32;
                result[eb] = new(ebType, IsSse: true);
            }
            else
            {
                var ebBytes = (uint)Math.Min(8ul, totalSize - (ulong)(eb * 8));
                result[eb] = new(LLVMIntTypeInContext(context, ebBytes * 8), IsSse: false);
            }
        }
        return result;
    }

    /// <summary>Attaches LLVM sret, byval and align attributes to a C-ABI function declaration or definition.</summary>
    void ApplyCAbiFunctionAttributes(IntPtr fn, CAbiSignature sig)
    {
        uint attrIndex = 1;
        if (sig.Return.Kind == CAbiKind.Sret)
        {
            LLVMAddAttributeAtIndex(fn, attrIndex, LLVMCreateTypeAttribute(context, EnumKind("sret"), sig.Return.StructLlvmType));
            LLVMAddAttributeAtIndex(fn, attrIndex, LLVMCreateEnumAttribute(context, EnumKind("align"), sig.Return.StructAlign));
            attrIndex++;
        }
        foreach (var p in sig.Parameters)
        {
            if (p.Kind == CAbiKind.ByVal)
            {
                LLVMAddAttributeAtIndex(fn, attrIndex, LLVMCreateTypeAttribute(context, EnumKind("byval"), p.StructLlvmType));
                LLVMAddAttributeAtIndex(fn, attrIndex, LLVMCreateEnumAttribute(context, EnumKind("align"), p.AttrAlign));
            }
            attrIndex += (uint)p.LlvmTypes.Length;
        }
    }

    /// <summary>Attaches LLVM sret, byval and align attributes to a C-ABI call or invoke instruction.</summary>
    void ApplyCAbiCallSiteAttributes(IntPtr callInst, CAbiSignature sig)
    {
        uint attrIndex = 1;
        if (sig.Return.Kind == CAbiKind.Sret)
        {
            LLVMAddCallSiteAttribute(callInst, attrIndex, LLVMCreateTypeAttribute(context, EnumKind("sret"), sig.Return.StructLlvmType));
            LLVMAddCallSiteAttribute(callInst, attrIndex, LLVMCreateEnumAttribute(context, EnumKind("align"), sig.Return.StructAlign));
            attrIndex++;
        }
        foreach (var p in sig.Parameters)
        {
            if (p.Kind == CAbiKind.ByVal)
            {
                LLVMAddCallSiteAttribute(callInst, attrIndex, LLVMCreateTypeAttribute(context, EnumKind("byval"), p.StructLlvmType));
                LLVMAddCallSiteAttribute(callInst, attrIndex, LLVMCreateEnumAttribute(context, EnumKind("align"), p.AttrAlign));
            }
            attrIndex += (uint)p.LlvmTypes.Length;
        }
    }

    /// <summary>Allocates a temporary stack slot in the entry block of the given function (or current builder block for thunks).</summary>
    IntPtr TempSlot(IntPtr b, IntPtr fn, IntPtr elementType, uint align, bool inEntryBlock)
    {
        if (inEntryBlock)
        {
            var entry = LLVMCreateBuilderInContext(context);
            try
            {
                var entryBlock = LLVMGetEntryBasicBlock(fn);
                var first = LLVMGetFirstInstruction(entryBlock);
                if (first == IntPtr.Zero) LLVMPositionBuilderAtEnd(entry, entryBlock);
                else LLVMPositionBuilderBefore(entry, first);
                var alloca = LLVMBuildAlloca(entry, elementType, "cabi.tmp");
                LLVMSetAlignment(alloca, align);
                return alloca;
            }
            finally { LLVMDisposeBuilder(entry); }
        }
        var slot = LLVMBuildAlloca(b, elementType, "cabi.tmp");
        LLVMSetAlignment(slot, align);
        return slot;
    }

    /// <summary>Allocates a byte-buffer slot large and aligned enough for both the struct and its coerced parts.</summary>
    (IntPtr Buffer, ulong BufferSize, uint BufferAlign) CoerceBuffer(IntPtr b, IntPtr fn, ulong structSize, uint structAlign, IntPtr[] parts, bool inEntryBlock)
    {
        var layout = LLVMGetModuleDataLayout(llvmModule);
        ulong needed = structSize;
        uint align = Math.Max(1u, structAlign);
        for (int k = 0; k < parts.Length; k++)
        {
            ulong end = (ulong)(k * 8) + LLVMABISizeOfType(layout, parts[k]);
            if (end > needed) needed = end;
            align = Math.Max(align, LLVMABIAlignmentOfType(layout, parts[k]));
        }
        if (needed == 0) needed = 1;
        var buf = TempSlot(b, fn, LLVMArrayType2(_i8, needed), align, inEntryBlock);
        return (buf, needed, align);
    }

    /// <summary>Packs a struct (either by address when <paramref name="fromPtr"/> is true, or by LLVM value) into coerced part values.</summary>
    IntPtr[] PackCoerced(IntPtr b, IntPtr fn, IntPtr valueOrPtr, bool fromPtr, IntPtr structLlvm, ulong structSize, uint structAlign, IntPtr[] parts, bool inEntryBlock)
    {
        var (buf, bufSize, bufAlign) = CoerceBuffer(b, fn, structSize, structAlign, parts, inEntryBlock);
        if (bufSize > structSize)
            LLVMBuildMemSet(b, buf, LLVMConstInt(_i8, 0, 0), LLVMConstInt(_i64, bufSize, 0), bufAlign);
        if (fromPtr)
            LLVMBuildMemCpy(b, buf, bufAlign, valueOrPtr, structAlign, LLVMConstInt(_i64, structSize, 0));
        else
        {
            var st = LLVMBuildStore(b, valueOrPtr, buf);
            LLVMSetAlignment(st, structAlign);
        }
        var loaded = new IntPtr[parts.Length];
        for (int k = 0; k < parts.Length; k++)
        {
            var ptr = k == 0 ? buf : LLVMBuildGEP2(b, _i8, buf, [LLVMConstInt(_i64, (ulong)(k * 8), 0)], 1, "");
            var ld = LLVMBuildLoad2(b, parts[k], ptr, "");
            LLVMSetAlignment(ld, Math.Min(bufAlign, Math.Max(1u, LLVMABIAlignmentOfType(LLVMGetModuleDataLayout(llvmModule), parts[k]))));
            loaded[k] = ld;
        }
        return loaded;
    }

    /// <summary>Packs a struct into a single C-ABI coerced return value (scalar, vector, array, or 2-field {T0, T1}).</summary>
    IntPtr PackCoercedReturn(IntPtr b, IntPtr fn, IntPtr valueOrPtr, bool fromPtr, CAbiReturn ret, bool inEntryBlock)
    {
        var parts = PackCoerced(b, fn, valueOrPtr, fromPtr, ret.StructLlvmType, ret.StructSize, ret.StructAlign, ret.CoercedParts, inEntryBlock);
        if (parts.Length == 1) return parts[0];
        var agg = LLVMConstNull(ret.LlvmReturnType);
        agg = LLVMBuildInsertValue(b, agg, parts[0], 0, "");
        agg = LLVMBuildInsertValue(b, agg, parts[1], 1, "");
        return agg;
    }

    /// <summary>Unpacks 1 or 2 coerced values into a struct value (when <paramref name="destPtr"/> is zero) or copies into <paramref name="destPtr"/>.</summary>
    IntPtr UnpackCoerced(IntPtr b, IntPtr fn, IntPtr[] partValues, IntPtr[] partTypes, IntPtr structLlvm, ulong structSize, uint structAlign, IntPtr destPtr, bool inEntryBlock)
    {
        var (buf, _, bufAlign) = CoerceBuffer(b, fn, structSize, structAlign, partTypes, inEntryBlock);
        for (int k = 0; k < partValues.Length; k++)
        {
            var ptr = k == 0 ? buf : LLVMBuildGEP2(b, _i8, buf, [LLVMConstInt(_i64, (ulong)(k * 8), 0)], 1, "");
            var st = LLVMBuildStore(b, partValues[k], ptr);
            LLVMSetAlignment(st, Math.Min(bufAlign, Math.Max(1u, LLVMABIAlignmentOfType(LLVMGetModuleDataLayout(llvmModule), partTypes[k]))));
        }
        if (destPtr != IntPtr.Zero)
        {
            LLVMBuildMemCpy(b, destPtr, structAlign, buf, bufAlign, LLVMConstInt(_i64, structSize, 0));
            return IntPtr.Zero;
        }
        var loaded = LLVMBuildLoad2(b, structLlvm, buf, "");
        LLVMSetAlignment(loaded, structAlign);
        return loaded;
    }

    /// <summary>Unpacks a C-ABI coerced return value into a struct value (or copies into <paramref name="destPtr"/>).</summary>
    IntPtr UnpackCoercedReturn(IntPtr b, IntPtr fn, IntPtr rawReturn, CAbiReturn ret, IntPtr destPtr, bool inEntryBlock)
    {
        IntPtr[] partValues = ret.CoercedParts.Length == 1
            ? [rawReturn]
            : [LLVMBuildExtractValue(b, rawReturn, 0, ""), LLVMBuildExtractValue(b, rawReturn, 1, "")];
        return UnpackCoerced(b, fn, partValues, ret.CoercedParts, ret.StructLlvmType, ret.StructSize, ret.StructAlign, destPtr, inEntryBlock);
    }

    /// <summary>
    /// Emits a call to a C-ABI function (imported symbol or direct unmanaged pointer) from inside a lowered HNIR function,
    /// adapting struct-by-value arguments and return value according to <paramref name="sig"/>.
    /// </summary>
    IntPtr EmitCAbiCall(IntPtr callee, CAbiSignature sig, ImmutableArray<Expr> args, CallConvention callConv, IntPtr? into)
    {
        var llvmArgs = new List<IntPtr>();
        IntPtr sretSlot = IntPtr.Zero;
        if (sig.Return.Kind == CAbiKind.Sret)
        {
            sretSlot = into ?? TempSlot(_builder, _f.Function, sig.Return.StructLlvmType, sig.Return.StructAlign, inEntryBlock: true);
            llvmArgs.Add(sretSlot);
        }

        for (int i = 0; i < args.Length; i++)
        {
            var p = sig.Parameters[i];
            if (p.ByRef)
            {
                llvmArgs.Add(PlaceAddress(args[i]));
                continue;
            }
            switch (p.Kind)
            {
                case CAbiKind.Direct:
                {
                    var v = Expression(args[i]);
                    llvmArgs.Add(p.BoolAsByte ? LLVMBuildZExt(_builder, v, _i8, "") : v);
                    break;
                }
                case CAbiKind.Coerce:
                {
                    if (ByCopy(p.Type, false))
                    {
                        var srcPtr = CopyArgument(args[i], p.Type);
                        llvmArgs.AddRange(PackCoerced(_builder, _f.Function, srcPtr, fromPtr: true, p.StructLlvmType, p.StructSize, p.StructAlign, p.LlvmTypes, inEntryBlock: true));
                    }
                    else
                    {
                        var v = Expression(args[i]);
                        llvmArgs.AddRange(PackCoerced(_builder, _f.Function, v, fromPtr: false, p.StructLlvmType, p.StructSize, p.StructAlign, p.LlvmTypes, inEntryBlock: true));
                    }
                    break;
                }
                case CAbiKind.IndirectCopy:
                case CAbiKind.ByVal:
                {
                    if (ByCopy(p.Type, false))
                    {
                        llvmArgs.Add(CopyArgument(args[i], p.Type));
                    }
                    else
                    {
                        var v = Expression(args[i]);
                        var copyAlign = Math.Max(p.StructAlign, p.AttrAlign);
                        var slot = TempSlot(_builder, _f.Function, p.StructLlvmType, copyAlign, inEntryBlock: true);
                        var st = LLVMBuildStore(_builder, v, slot);
                        LLVMSetAlignment(st, copyAlign);
                        llvmArgs.Add(slot);
                    }
                    break;
                }
            }
        }

        var callInst = EmitCall(sig.FunctionType, callee, [.. llvmArgs], callConv: LlvmCallConv(callConv));
        ApplyCAbiCallSiteAttributes(callInst, sig);

        switch (sig.Return.Kind)
        {
            case CAbiKind.Sret:
                if (into is not null) return IntPtr.Zero;
                var loaded = LLVMBuildLoad2(_builder, sig.Return.StructLlvmType, sretSlot, "");
                LLVMSetAlignment(loaded, sig.Return.StructAlign);
                return loaded;
            case CAbiKind.Coerce:
                return UnpackCoercedReturn(_builder, _f.Function, callInst, sig.Return, into ?? IntPtr.Zero, inEntryBlock: true);
            default:
                if (sig.Return.Type is VoidType) return callInst;
                var val = sig.Return.BoolAsByte ? LLVMBuildICmp(_builder, LlvmIntPredicate.NE, callInst, LLVMConstInt(_i8, 0, 0), "") : callInst;
                if (into is { } dest)
                {
                    LLVMBuildStore(_builder, val, dest);
                    return IntPtr.Zero;
                }
                return val;
        }
    }

    /// <summary>
    /// Emits the body of a C-ABI entry wrapper (used for both DLL exports and unmanaged callback thunks for FunctionAddress):
    /// unpacks C-ABI parameters into internal NCP parameters, calls <paramref name="target"/>, and packs the C-ABI return.
    /// </summary>
    void EmitCAbiWrapperBody(IntPtr b, IntPtr outerFn, (IntPtr Value, IntPtr Type, Function Hnir) target, CAbiSignature sig, IntPtr libraryStart = default)
    {
        LLVMPositionBuilderAtEnd(b, BlockOf(outerFn, "entry"));
        if (libraryStart != IntPtr.Zero)
            LLVMBuildCall2(b, LLVMFunctionType(_void, [], 0, 0), libraryStart, [], 0, "");

        var f = target.Hnir;
        uint outerIdx = sig.Return.Kind == CAbiKind.Sret ? 1u : 0u;
        var internalArgs = new List<IntPtr>(f.Parameters.Length + 1);

        for (int i = 0; i < f.Parameters.Length; i++)
        {
            var p = sig.Parameters[i];
            if (p.ByRef)
            {
                internalArgs.Add(LLVMGetParam(outerFn, outerIdx++));
                continue;
            }
            switch (p.Kind)
            {
                case CAbiKind.Direct:
                {
                    var raw = LLVMGetParam(outerFn, outerIdx++);
                    internalArgs.Add(p.BoolAsByte ? LLVMBuildICmp(b, LlvmIntPredicate.NE, raw, LLVMConstInt(_i8, 0, 0), "") : raw);
                    break;
                }
                case CAbiKind.Coerce:
                {
                    var partVals = new IntPtr[p.LlvmTypes.Length];
                    for (int k = 0; k < partVals.Length; k++) partVals[k] = LLVMGetParam(outerFn, outerIdx++);
                    if (ByCopy(p.Type, false))
                    {
                        var copySlot = TempSlot(b, outerFn, p.StructLlvmType, p.StructAlign, inEntryBlock: false);
                        UnpackCoerced(b, outerFn, partVals, p.LlvmTypes, p.StructLlvmType, p.StructSize, p.StructAlign, copySlot, inEntryBlock: false);
                        internalArgs.Add(copySlot);
                    }
                    else
                    {
                        internalArgs.Add(UnpackCoerced(b, outerFn, partVals, p.LlvmTypes, p.StructLlvmType, p.StructSize, p.StructAlign, IntPtr.Zero, inEntryBlock: false));
                    }
                    break;
                }
                case CAbiKind.IndirectCopy:
                case CAbiKind.ByVal:
                {
                    var ptr = LLVMGetParam(outerFn, outerIdx++);
                    if (ByCopy(p.Type, false))
                    {
                        internalArgs.Add(ptr);
                    }
                    else
                    {
                        var ld = LLVMBuildLoad2(b, p.StructLlvmType, ptr, "");
                        LLVMSetAlignment(ld, Math.Min(p.StructAlign, p.AttrAlign));
                        internalArgs.Add(ld);
                    }
                    break;
                }
            }
        }

        bool internalByAddress = ResultByAddress(f.Return, f.ReturnsByRef);
        IntPtr internalRetBuf = IntPtr.Zero;
        if (internalByAddress)
        {
            internalRetBuf = sig.Return.Kind == CAbiKind.Sret
                ? LLVMGetParam(outerFn, 0)
                : TempSlot(b, outerFn, sig.Return.StructLlvmType, sig.Return.StructAlign, inEntryBlock: false);
            internalArgs.Add(internalRetBuf);
        }

        var result = LLVMBuildCall2(b, target.Type, target.Value, [.. internalArgs], (uint)internalArgs.Count, "");
        if (LLVMGetFunctionCallConv(target.Value) is var targetCc && targetCc != 0)
            LLVMSetInstructionCallConv(result, targetCc);

        if (f.Return is VoidType)
        {
            LLVMBuildRetVoid(b);
            return;
        }
        switch (sig.Return.Kind)
        {
            case CAbiKind.Sret:
                if (!internalByAddress)
                {
                    var st = LLVMBuildStore(b, result, LLVMGetParam(outerFn, 0));
                    LLVMSetAlignment(st, sig.Return.StructAlign);
                }
                LLVMBuildRetVoid(b);
                break;
            case CAbiKind.Coerce:
            {
                var packed = internalByAddress
                    ? PackCoercedReturn(b, outerFn, internalRetBuf, fromPtr: true, sig.Return, inEntryBlock: false)
                    : PackCoercedReturn(b, outerFn, result, fromPtr: false, sig.Return, inEntryBlock: false);
                LLVMBuildRet(b, packed);
                break;
            }
            default:
                LLVMBuildRet(b, sig.Return.BoolAsByte ? LLVMBuildZExt(b, result, _i8, "") : result);
                break;
        }
    }

    /// <summary>
    /// Emits the body of a <see cref="NativeThunk"/> (for unmanaged function pointers and Marshal.GetDelegateForFunctionPointer):
    /// converts internal delegate parameters to C-ABI arguments, calls the native code pointer with C-ABI attributes, and converts the return.
    /// </summary>
    void EmitCAbiNativeThunkBody(IntPtr b, IntPtr thunk, DelegateType type, CAbiSignature sig)
    {
        LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
        bool internalByAddress = ResultByAddress(type.Return, false);
        var nativeArgs = new List<IntPtr>();
        IntPtr sretSlot = IntPtr.Zero;
        if (sig.Return.Kind == CAbiKind.Sret)
        {
            sretSlot = internalByAddress
                ? LLVMGetParam(thunk, (uint)(type.Parameters.Length + 1))
                : TempSlot(b, thunk, sig.Return.StructLlvmType, sig.Return.StructAlign, inEntryBlock: false);
            nativeArgs.Add(sretSlot);
        }

        for (int i = 0; i < type.Parameters.Length; i++)
        {
            var p = sig.Parameters[i];
            var inParam = LLVMGetParam(thunk, (uint)(i + 1));
            if (p.ByRef)
            {
                nativeArgs.Add(inParam);
                continue;
            }
            switch (p.Kind)
            {
                case CAbiKind.Direct:
                    nativeArgs.Add(p.BoolAsByte ? LLVMBuildZExt(b, inParam, _i8, "") : inParam);
                    break;
                case CAbiKind.Coerce:
                    nativeArgs.AddRange(PackCoerced(b, thunk, inParam, fromPtr: ByCopy(p.Type, false), p.StructLlvmType, p.StructSize, p.StructAlign, p.LlvmTypes, inEntryBlock: false));
                    break;
                case CAbiKind.IndirectCopy:
                case CAbiKind.ByVal:
                    if (ByCopy(p.Type, false))
                    {
                        nativeArgs.Add(inParam);
                    }
                    else
                    {
                        var copyAlign = Math.Max(p.StructAlign, p.AttrAlign);
                        var slot = TempSlot(b, thunk, p.StructLlvmType, copyAlign, inEntryBlock: false);
                        var st = LLVMBuildStore(b, inParam, slot);
                        LLVMSetAlignment(st, copyAlign);
                        nativeArgs.Add(slot);
                    }
                    break;
            }
        }

        var call = LLVMBuildCall2(b, sig.FunctionType, LLVMGetParam(thunk, 0), [.. nativeArgs], (uint)nativeArgs.Count, "");
        var effectiveCc = type.CallingConvention == CallConvention.Default && _isX86 && module.SourceLanguage == "native-csharp"
            ? CallConvention.StdCall
            : type.CallingConvention;
        if (LlvmCallConv(effectiveCc) is var nativeCc && nativeCc != 0)
            LLVMSetInstructionCallConv(call, nativeCc);
        ApplyCAbiCallSiteAttributes(call, sig);

        if (type.Return is VoidType)
        {
            LLVMBuildRetVoid(b);
            return;
        }
        switch (sig.Return.Kind)
        {
            case CAbiKind.Sret:
                if (internalByAddress) LLVMBuildRetVoid(b);
                else
                {
                    var ld = LLVMBuildLoad2(b, sig.Return.StructLlvmType, sretSlot, "");
                    LLVMSetAlignment(ld, sig.Return.StructAlign);
                    LLVMBuildRet(b, ld);
                }
                break;
            case CAbiKind.Coerce:
                if (internalByAddress)
                {
                    var dest = LLVMGetParam(thunk, (uint)(type.Parameters.Length + 1));
                    UnpackCoercedReturn(b, thunk, call, sig.Return, dest, inEntryBlock: false);
                    LLVMBuildRetVoid(b);
                }
                else
                {
                    LLVMBuildRet(b, UnpackCoercedReturn(b, thunk, call, sig.Return, IntPtr.Zero, inEntryBlock: false));
                }
                break;
            default:
                LLVMBuildRet(b, sig.Return.BoolAsByte ? LLVMBuildICmp(b, LlvmIntPredicate.NE, call, LLVMConstInt(_i8, 0, 0), "") : call);
                break;
        }
    }

    /// <summary>Cached C-ABI callback wrapper thunk for a <see cref="FunctionAddress"/> whose target passes or returns a struct by value.</summary>
    IntPtr CallbackThunk(string functionName)
    {
        if (_callbackThunks.TryGetValue(functionName, out var known)) return known;
        var target = _functions[functionName];
        var sig = ComputeCAbiSignature(target.Hnir.Parameters.Select(p => (p.Type, p.ByRef)), target.Hnir.Return, target.Hnir.ReturnsByRef, boolAsByte: true);
        var name = $"__nc_cabi_cb.{_callbackThunks.Count}";
        var thunk = LLVMAddFunction(llvmModule, name, sig.FunctionType);
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        if (LlvmCallConv(target.Hnir.CallingConvention) is var cc && cc != 0) LLVMSetFunctionCallConv(thunk, cc);
        ApplyCAbiFunctionAttributes(thunk, sig);
        var b = LLVMCreateBuilderInContext(context);
        try { EmitCAbiWrapperBody(b, thunk, target, sig); }
        finally { LLVMDisposeBuilder(b); }
        _addressTaken.Add(name);
        _callbackThunks[functionName] = thunk;
        return thunk;
    }
}
