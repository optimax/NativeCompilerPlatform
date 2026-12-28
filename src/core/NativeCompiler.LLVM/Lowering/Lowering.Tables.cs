// The lowering's dispatch tables (Lowering.cs): interface tables of classes, arrays, structs and values.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>A table without entries, its header zero: what a null interface reference's header is read from.</summary>
    IntPtr EmptyTable()
    {
        if (_emptyTable != IntPtr.Zero) return _emptyTable;
        var global = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, 1), "table.empty");
        LLVMSetInitializer(global, LLVMConstArray2(_ptr, [LLVMConstNull(_ptr)], 1));
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, 1);
        return _emptyTable = LLVMConstInBoundsGEP2(LLVMArrayType2(_ptr, 1), global, [LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 1, 0)], 2);
    }

    /// <summary>
    /// A dispatch table: its slot (ClassDef.Slots; 0 for a table without one), the same object's tables for the interface's
    /// bases (Generic.Bases), the first nearest, then a header word, then the interface's entries, to whose first the
    /// table's address points. The header is non-null for an array's table, whose objects are counted, and null for a
    /// class's. A conversion to the k-th base loads the word k + 2 before the entries; a comparison reads the slot, the word
    /// the bases' count + 2 before them (SlotOfTable).
    /// </summary>
    IntPtr Table(string name, bool counted, IntPtr[] entries, IntPtr[] bases, IntPtr selfCounting = default, long slot = 0)
    {
        var words = LLVMArrayType2(_ptr, (ulong)(bases.Length + 1 + entries.Length));
        var type = LLVMStructTypeInContext(context, [_iptr, words], 2, 0);
        var global = LLVMAddGlobal(llvmModule, type, name);
        // The header of a counted table is any non-null even word: the table's own address. That of a table whose objects
        // count themselves is odd: the address of their retain and release functions, plus one (SelfCounting).
        IntPtr[] values = [.. bases.Reverse(), selfCounting != IntPtr.Zero ? selfCounting : counted ? global : LLVMConstNull(_ptr), .. entries];
        LLVMSetInitializer(global, LLVMConstStructInContext(context, [PtrInt(slot), LLVMConstArray2(_ptr, values, (ulong)values.Length)], 2, 0));
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, 1);
        return LLVMConstInBoundsGEP2(type, global, [LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, (ulong)(bases.Length + 1), 0)], 3);
    }

    /// <summary>The slot of a table of an interface (Table): the word its bases' count + 2 before its entries; the table not null.</summary>
    IntPtr SlotOfTable(IntPtr table, string interfaceName) =>
        LLVMBuildLoad2(_builder, _iptr, LLVMBuildGEP2(_builder, _ptr, table, [PtrInt(-2L - BasesOf(interfaceName).Count)], 1, ""), "");

    /// <summary>
    /// An interface's bases and theirs, in the order of their tables below a table's header: made once per interface,
    /// since every table, conversion and interface lookup asks again, and natively nothing made for an answer is freed
    /// (TO-DO "Self-Hosting: The Compiler's Memory"). The list is shared: no caller changes it.
    /// </summary>
    List<InterfaceType> BasesOf(string interfaceName)
    {
        if (!_bases.TryGetValue(interfaceName, out var bases)) _bases[interfaceName] = bases = Generic.Bases(new InterfaceType(interfaceName), _interfaceDefs);
        return bases;
    }

    /// <summary>The index of a base among an interface's bases (BasesOf), or -1.</summary>
    int BaseIndex(string interfaceName, string baseName)
    {
        var bases = BasesOf(interfaceName);
        for (int i = 0; i < bases.Count; i++)
            if (bases[i].Name == baseName) return i;
        return -1;
    }

    /// <summary>Whether one of the interface definitions is named so.</summary>
    static bool Named(List<InterfaceDef> interfaces, string name)
    {
        foreach (var i in interfaces)
            if (i.Name == name) return true;
        return false;
    }

    /// <summary>The table of arrays of an element type for an interface the module says they implement (Module.ArrayInterfaces).</summary>
    IntPtr? ArrayTable(ArrayType array, string interfaceName, SourceSpan? span)
    {
        var key = "array|" + array + "|" + interfaceName;
        if (_tables.TryGetValue(key, out var known)) return known;
        if (module.ArrayInterfaces.FirstOrDefault(a => a.Interface == interfaceName && a.Element == array.Element) is not { } implemented)
        {
            Refuse($"arrays of {array.Element} as '{interfaceName}' without their table", span);
            return null;
        }
        var entries = _interfaceDefs[interfaceName].Methods.Select(m => _functions[implemented.Implementations.First(x => x.InterfaceMethod == m).Function].Value).ToArray();
        var bases = new List<IntPtr>();
        foreach (var b in BasesOf(interfaceName))
            if (ArrayTable(array, b.Name, span) is { } baseTable) bases.Add(baseTable);
            else return null;
        return _tables[key] = Table($"table.array.{array}|{interfaceName}", counted: true, entries, [.. bases]);
    }

    /// <summary>
    /// The table of a struct's boxes for an interface the struct implements: counted, since the boxes are; each entry
    /// a thunk that calls the struct's implementation on the boxed value's place (StructBoxThunk), and its bases' tables.
    /// </summary>
    IntPtr? StructTable(StructType s, string interfaceName)
    {
        var key = "struct|" + s.Name + "|" + interfaceName;
        if (_tables.TryGetValue(key, out var known)) return known;
        var definition = _structs[s.Name].Def;
        var entries = new List<IntPtr>();
        foreach (var method in _interfaceDefs[interfaceName].Methods)
        {
            if (definition.Implementations.FirstOrDefault(x => x.InterfaceMethod == method) is not { } implementation)
            {
                Refuse($"struct '{s.Name}' as '{interfaceName}' without its implementation of {method}", definition.Span);
                return null;
            }
            entries.Add(StructInterfaceThunk(implementation.Function));
        }
        var bases = new List<IntPtr>();
        foreach (var b in BasesOf(interfaceName))
            if (StructTable(s, b.Name) is { } baseTable) bases.Add(baseTable);
            else return null;
        return _tables[key] = Table($"table.struct.{s.Name}|{interfaceName}", counted: true, [.. entries], [.. bases]);
    }

    /// <summary>
    /// The table of a primitive type's boxes, or C#'s decimal's, an enum's, or strings, for an interface the module says
    /// the type implements (Module.ValueInterfaces, as the specialization pass leaves them; TO-DO "Native C#: Gaps in
    /// Everyday C#", item 10; TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): counted, as the boxes and strings are; each entry a thunk that calls the
    /// type's implementation with the boxed value, or the string (ValueInterfaceThunk), and its bases' tables. Null where
    /// the module lists none.
    /// </summary>
    IntPtr? ValueTable(HType type, string interfaceName)
    {
        // The module's entry for the type and the interface, the first in its order, found among the interface's own: the type
        // of most boxes implements none, which every interface lookup asks of every box (CompleteInterfaceLookups).
        ValueInterface? implemented = null;
        if (ValueInterfacesOf(interfaceName) is { } listed)
            foreach (var v in listed)
                if (v.Type == type)
                {
                    implemented = v;
                    break;
                }
        if (implemented is null) return null;
        var key = "value|" + type + "|" + interfaceName;
        if (_tables.TryGetValue(key, out var known)) return known;
        var entries = new List<IntPtr>();
        foreach (var method in _interfaceDefs[interfaceName].Methods)
        {
            if (implemented.Implementations.FirstOrDefault(x => x.InterfaceMethod == method) is not { } implementation) return null;
            // An implementation pruned, since nothing calls its method, gets no thunk: its entry is never read.
            entries.Add(_functions.ContainsKey(implementation.Function) ? ValueInterfaceThunk(type, implementation.Function) : LLVMConstNull(_ptr));
        }
        var bases = new List<IntPtr>();
        foreach (var b in BasesOf(interfaceName))
            if (ValueTable(type, b.Name) is { } baseTable) bases.Add(baseTable);
            else return null;
        return _tables[key] = Table($"table.value.{type}|{interfaceName}", counted: true, [.. entries], [.. bases]);
    }

    /// <summary>Module.ValueInterfaces of an interface, in the module's order, gathered by the interface's name once; null for none.</summary>
    List<ValueInterface>? ValueInterfacesOf(string interfaceName)
    {
        if (_valueInterfaces is null)
        {
            _valueInterfaces = new Dictionary<string, List<ValueInterface>>(StringComparer.Ordinal);
            foreach (var v in module.ValueInterfaces)
            {
                if (!_valueInterfaces.TryGetValue(v.Interface.Name, out var own)) _valueInterfaces[v.Interface.Name] = own = [];
                own.Add(v);
            }
        }
        return _valueInterfaces.TryGetValue(interfaceName, out var listed) ? listed : null;
    }

    /// <summary>
    /// __box.value.F for a primitive's or an enum's implementation F of an interface method (Module.ValueInterfaces), of the
    /// method's type (ImplementationType): F called with the value in the box, after its header, or with the string itself,
    /// then the method's parameters.
    /// </summary>
    IntPtr ValueInterfaceThunk(HType value, string function)
    {
        var key = "value|" + function;
        if (_boxThunks.TryGetValue(key, out var known)) return known;
        var (callee, calleeType, hnir) = _functions[function];
        var thunk = LLVMAddFunction(llvmModule, "__box.value." + function, ImplementationType(hnir));
        LLVMSetLinkage(thunk, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, LLVMAppendBasicBlockInContext(context, thunk, "entry"));
            // An enum's box holds its underlying type's value.
            IntPtr[] arguments = [value is StringType ? LLVMGetParam(thunk, 0) : LLVMBuildLoad2(b, LlvmType(value is EnumType valued ? valued.Underlying : value)!.Value, At(b, LLVMGetParam(thunk, 0), 16), ""),
                .. Forwarded(thunk, 1)];
            var result = LLVMBuildCall2(b, calleeType, callee, arguments, (uint)arguments.Length, "");
            ReturnForwarded(b, result, hnir);
        }
        finally { LLVMDisposeBuilder(b); }
        return _boxThunks[key] = thunk;
    }
}
