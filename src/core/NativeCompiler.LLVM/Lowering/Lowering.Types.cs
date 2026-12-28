// The lowering's structs and signatures (Lowering.cs): struct types, their counted parts, values passed by copy or by
// address, and the type-based alias analysis's metadata.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// Structs: named LLVM struct types with their fields inline, a struct field's struct first, since a type must be
    /// sized to be a field (C# rules out a struct that contains itself). A struct aligned beyond its fields
    /// (StructDef.Alignment) appends a zero-length array of an element of that ABI alignment so that the LLVM type
    /// itself carries the alignment and rounded-up size for globals, allocas, class fields, struct fields, arrays,
    /// boxes and debug info without shifting any field index.
    /// </summary>
    void DeclareStructs()
    {
        foreach (var s in module.Structs) _structs[s.Name] = (LLVMStructCreateNamed(context, "struct." + s.Name), s);
        var layout = LLVMGetModuleDataLayout(llvmModule);
        var done = new HashSet<string>(StringComparer.Ordinal);
        void DefineNested(HType t)
        {
            switch (t)
            {
                case StructType inner: Define(inner.Name); break;
                case FixedBufferType buffer: DefineNested(buffer.Element); break;
                case NullableType nullable: DefineNested(nullable.Value); break;
            }
        }
        void Define(string name)
        {
            if (!done.Add(name)) return;
            var (type, definition) = _structs[name];
            foreach (var f in definition.Fields) DefineNested(f.Type);
            var fields = new List<IntPtr>(definition.Fields.Length + 1);
            uint naturalAlign = 1;
            foreach (var f in definition.Fields)
            {
                var fieldType = LlvmType(f.Type) ?? _i8;
                fields.Add(fieldType);
                naturalAlign = Math.Max(naturalAlign, LLVMABIAlignmentOfType(layout, fieldType));
            }
            if ((uint)definition.Alignment > naturalAlign && AlignmentMarker(definition.Alignment) is { } marker)
            {
                fields.Add(marker);
                _alignedStructMarkers.Add(name);
            }
            LLVMStructSetBody(type, [.. fields], (uint)fields.Count, 0);
        }
        foreach (var s in module.Structs) Define(s.Name);
    }

    /// <summary>A zero-sized LLVM array type whose ABI alignment on x86-64 Windows is <paramref name="alignment"/> bytes.</summary>
    IntPtr? AlignmentMarker(int alignment) => alignment switch
    {
        2 => LLVMArrayType2(_i16, 0),
        4 => LLVMArrayType2(_i32, 0),
        8 => LLVMArrayType2(_i64, 0),
        16 => LLVMArrayType2(LLVMVectorType(_i8, 16), 0),
        _ => null,
    };

    /// <summary>
    /// The counted values inside a value of a type, as paths of field indexes: the value itself for a string or an
    /// array, a struct's counted fields, recursively, for a struct (NC-004's field-wise copy and finalize), and a
    /// nullable's value's, which are null when it has none (TO-DO "M6: Binder: ImmutableArray"). A struct's and a
    /// nullable's are kept by their type (<see cref="_countedParts"/>), since each copy, retain and release of one asks
    /// again (TO-DO "Self-Hosting: The Backend's IR Natively at Speed"); nothing asks before the classes are declared.
    /// The arrays are shared: callers only read them.
    /// </summary>
    (uint[] Path, CountKind Kind)[] CountedParts(HType type)
    {
        switch (type)
        {
            case StringType or ArrayType or ObjectType or DelegateType: return ObjectPart;
            case ClassType c: return _classes.TryGetValue(c.Name, out var counted) && counted.Def.Counted ? ObjectPart : NotCounted;
            case InterfaceType i when IsComInterface(i.Name): return ComPart;
            case InterfaceType i: return _interfaceDefs.TryGetValue(i.Name, out var definition) && definition.Counted ? InterfacePart : NotCounted;
            case StructType or NullableType:
                if (_countedParts.TryGetValue(type, out var known)) return known;
                var parts = new List<(uint[] Path, CountKind Kind)>();
                if (type is StructType s)
                {
                    var fields = _structs[s.Name].Def.Fields;
                    for (int i = 0; i < fields.Length; i++)
                        foreach (var (path, kind) in CountedParts(fields[i].Type)) parts.Add(((uint[])[(uint)i, .. path], kind));
                }
                else foreach (var (path, kind) in CountedParts(((NullableType)type).Value)) parts.Add(((uint[])[0u, .. path], kind));
                return _countedParts[type] = parts.Count == 0 ? NotCounted : parts.ToArray();
            default: return NotCounted;
        }
    }

    /// <summary>How a counted part is counted: an object by the runtime's count, a counted interface's reference through __nc_iretain and __nc_irelease, a COM reference by AddRef and Release.</summary>
    enum CountKind { Object, Interface, Com }

    /// <summary>
    /// The calls that retain or release the counted values inside a value: the runtime's retain or release of each, a
    /// counted interface's __nc_iretain or __nc_irelease of its object and its table, whose header decides
    /// (Documents/architecture/enumerables-v1-draft.md, section 3; TO-DO-PAS "Native Pascal: Interfaces"), and a COM
    /// reference's AddRef or Release (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal").
    /// </summary>
    List<((IntPtr Function, IntPtr Type) Runtime, IntPtr[] Arguments)> Counting(IntPtr builder, IntPtr value, HType type, bool retain)
    {
        var parts = CountedParts(type);
        var calls = new List<((IntPtr Function, IntPtr Type) Runtime, IntPtr[] Arguments)>(parts.Length);
        foreach (var (path, kind) in parts)
        {
            var found = value;
            foreach (var index in path) found = LLVMBuildExtractValue(builder, found, index, "");
            calls.Add(kind == CountKind.Interface
                ? (retain ? _iretain : _irelease, new[] { LLVMBuildExtractValue(builder, found, 0, ""), LLVMBuildExtractValue(builder, found, 1, "") })
                : kind == CountKind.Com ? (retain ? ComAddRef : ComRelease, new[] { found })
                : (retain ? _retain : _release, new[] { found }));
        }
        return calls;
    }

    /// <summary>
    /// The size beyond which a struct is copied by llvm.memcpy, cleared by llvm.memset, and its counted fields retained and
    /// released in memory by a function of its type (TO-DO "Platform: Large Records Copied"): LLVM's optimizer splits an
    /// aggregate's load and store into one per field, and took minutes over a routine that copies a struct of thousands of
    /// fields, such as a Pascal static array; its retains and releases, one call each, grew the code by the field.
    /// </summary>
    const ulong LargeStructBytes = 256;

    /// <summary>Whether a type is a struct beyond <see cref="LargeStructBytes"/>.</summary>
    bool IsLarge(HType type) => type is StructType && LayoutSize(LlvmType(type)!.Value) > LargeStructBytes;

    /// <summary>
    /// Whether a parameter of the program's own functions is a large struct by value, passed as the address of a copy the caller
    /// makes (TO-DO "Platform: Large Structs by Value"): LLVM's code generation split such an aggregate into each of its fields,
    /// about a second per thousand at -O0 and minutes at -O2. Imports, exports, COM methods and function addresses take no struct
    /// by value (the verifier's NCP0015, NCP0030, NCP0032 and NCP0027), so the convention is the program's own, and its images'
    /// (Nlib.AbiVersion). The callee uses the copy as its parameter's place, as its own slot before.
    /// </summary>
    bool ByCopy(HType type, bool byRef) => !byRef && IsLarge(type);

    /// <summary>
    /// Whether a function's result is returned through the address of a place the caller makes: its last parameter, after the
    /// receiver and the others, so that each keeps its index; the function returns void. A large struct's (the caller's place a
    /// temporary of its own, copied where the result goes once the call returns, so a call that throws changes nothing), and a
    /// given result's of any size but 0 (the lifetime draft's section 9.4; <see cref="Given"/>), whose place is the storage the
    /// lowering of given results chose (GivenCall), begun before the call and ended by the caller, the callee writing into it.
    /// </summary>
    bool ResultByAddress(HType result, bool byRef) => !byRef && (IsLarge(result) || Given(result) && LayoutSize(LlvmType(result)!.Value) > 0);

    /// <summary>Whether a result of a type is given (GivenResults; the lifetime draft's section 9.1): a struct with value hooks.</summary>
    bool Given(HType result) => result is StructType && (_givenResults ??= new GivenResults(module)).IsGiven(result);

    /// <summary>
    /// The LLVM type of a function of the program's own convention: the receiver's type when given apart, then the parameters,
    /// one by reference or a large struct by value as a pointer (<see cref="ByCopy"/>), then a large or given result's address
    /// (<see cref="ResultByAddress"/>). Null where a type has no LLVM type.
    /// </summary>
    IntPtr? Signature(IEnumerable<(HType Type, bool ByRef)> parameters, HType result, bool resultByRef, IntPtr? receiver = null)
    {
        var types = new List<IntPtr>();
        if (receiver is { } given) types.Add(given);
        foreach (var (type, byRef) in parameters)
        {
            if ((byRef || ByCopy(type, false) ? _ptr : LlvmType(type)) is not { } parameterType) return null;
            types.Add(parameterType);
        }
        var byAddress = ResultByAddress(result, resultByRef);
        if (byAddress) types.Add(_ptr);
        if ((resultByRef ? _ptr : byAddress ? _void : LlvmType(result)) is not { } resultType) return null;
        return LLVMFunctionType(resultType, [.. types], (uint)types.Count, 0);
    }

    /// <summary>
    /// A place's value loaded whole, a large struct's load volatile: a by-value argument's or a result's, which the ABI passes
    /// whole. LLVM's SROA and InstCombine leave a volatile load whole, where they split another into a load and an
    /// insertvalue per field, over whose chain IPSCCP takes time quadratic in the fields (TO-DO "Platform: Large Records Copied").
    /// </summary>
    IntPtr Whole(IntPtr load, HType type)
    {
        if (IsLarge(type)) LLVMSetVolatile(load, 1);
        return load;
    }

    /// <summary>
    /// The kinds of memory for LLVM's type-based alias analysis (TO-DO "Native C#: Stores Through a Field's Array as Fast as
    /// Through a Parameter at -O2"): a class's field, an array's or a string's length, a global, and the elements of the
    /// arrays of each LLVM type (<see cref="ElementKind"/>), each with the fields of the structs in it, types under one root
    /// none of which aliases another. No memory is of two kinds, and LLVM cannot tell them apart by their addresses: a store
    /// into an element of the array that a field, a global or a closure (an element of a struct) holds may write that field or
    /// the array's length, for all it knows, so it loaded both again after each store, which kept such a loop from being
    /// vectorized. The access tags: the kind's type as base and access type, at offset 0.
    /// </summary>
    static (uint Kind, IntPtr Root, IntPtr Field, IntPtr Length, IntPtr Global) Tbaa(IntPtr context)
    {
        var root = LLVMMDNodeInContext2(context, [MetadataText(context, "Native Compiler Platform's kinds of memory")], 1);
        return (LLVMGetMDKindIDInContext(context, "tbaa", 4), root, TbaaTag(context, root, "field"), TbaaTag(context, root, "length"), TbaaTag(context, root, "global"));
    }

    static IntPtr MetadataText(IntPtr context, string text) => LLVMMDStringInContext2(context, text, (nuint)text.Length);

    /// <summary>The access tag of a kind of memory: a type of its name under the root, as base and access type, at offset 0.</summary>
    static IntPtr TbaaTag(IntPtr context, IntPtr root, string kind)
    {
        var zero = LLVMValueAsMetadata(LLVMConstInt(LLVMInt64TypeInContext(context), 0, 0));
        var type = LLVMMDNodeInContext2(context, [MetadataText(context, kind), root, zero], 3);
        return LLVMMetadataAsValue(context, LLVMMDNodeInContext2(context, [type, type, zero], 3));
    }

    /// <summary>
    /// The kind of the elements of the arrays of an element type: one per LLVM type, so that the arrays that may be one another
    /// share it: of references (covariance), of the integers of one size and the enums over them (IntegerKind), of an
    /// interface's constructions; and an array of structs (a closure) is not one of doubles. A named struct is named by its
    /// name alone, which LLVM keeps unique, since its printed type spells out every field.
    /// </summary>
    IntPtr ElementKind(HType element)
    {
        var type = LlvmType(element)!.Value;
        if (!_elementKinds.TryGetValue(type, out var kind))
        {
            var name = LLVMGetTypeKind(type) == StructKind && LLVMIsLiteralStruct(type) == 0
                ? "%" + StructName(type) : TakeMessage(LLVMPrintTypeToString(type));
            _elementKinds[type] = kind = TbaaTag(context, _tbaa.Root, "element " + name);
        }
        return kind;
    }

    /// <summary>
    /// An access tagged with the kind of memory it reaches (<see cref="Tbaa"/>); none for zero. Only the accesses of places
    /// whose kind is known carry one: a variable's, a reference's, a pointer's target, the runtime's own words and a copy by
    /// llvm.memcpy may reach anything, and so carry none.
    /// </summary>
    IntPtr Tagged(IntPtr access, IntPtr kind)
    {
        if (kind != IntPtr.Zero) LLVMSetMetadata(access, _tbaa.Kind, kind);
        return access;
    }

    /// <summary>
    /// The kind of memory a place is in (<see cref="Tbaa"/>): a class's field, an array's element or a global, and a struct's
    /// field in a place the kind of that place; zero for any other place (a variable or a reference, which may be bound to
    /// any of them, a pointer's target, a call's reference).
    /// </summary>
    IntPtr MemoryKind(Expr place) => place switch
    {
        GlobalRef => _tbaa.Global,
        ArrayElement ae => ElementKind(TypeOf(ae)),
        FieldRef f when _structs.ContainsKey(f.Class) => IsPlace(f.Instance) ? MemoryKind(f.Instance) : IntPtr.Zero,
        FieldRef => _tbaa.Field,
        _ => IntPtr.Zero,
    };

    /// <summary>The alignment a copy of a large struct may assume of a place: its type's, at most the 16 bytes of the stack and the heap.</summary>
    uint CopyAlignment(HType type) => Math.Min(LLVMABIAlignmentOfType(LLVMGetModuleDataLayout(llvmModule), LlvmType(type)!.Value), _isX86 ? 4u : 16u);
}
