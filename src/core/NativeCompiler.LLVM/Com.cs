using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeCompiler.Llvm;

// COM interfaces (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"; InterfaceDef.ComId): a reference is one pointer,
// the COM object's, whose first word is its table of QueryInterface, AddRef, Release, its base's methods and its own, each called
// with the pointer as its receiver in Windows x64's convention, which is LLVM's C convention on the target. References are counted
// by AddRef and Release; a conversion to a COM interface that is not the reference's own or a base asks QueryInterface. A class
// that implements COM interfaces has a hidden field per COM interface it lists, after its own fields, holding its table for that
// interface, whose entries find the object from the field and call the class's implementations; a COM reference to the object is
// the field's address. A class object is not counted (the language reference's 4.1), so its tables' AddRef and Release count
// nothing and give 1, but for a class that counts itself (TO-DO-PAS "Platform: COM Tables of Self-Counting Classes"): one that
// implements an interface whose objects count their references themselves (InterfaceDef.Retain and Release, Delphi's
// IInterface), whose tables' AddRef and Release call the class's implementations of them, so that Windows' references keep a
// TInterfacedObject alive, and whose QueryInterface calls AddRef on the reference it gives, as COM's does. A class that implements
// an interface whose objects answer QueryInterface themselves (InterfaceDef.Query, Delphi's IInterface.QueryInterface) has its
// tables' QueryInterface call its implementation of it, which decides what the object answers. Each table takes the class's
// implementations via its listed interface where the class has them (Implementation.Via; TO-DO "Platform: Retain, Release and
// Query Taken per Table via Its Listed Interface"), as dcc64's tables each take their own.
sealed partial class Lowering
{
    const string ComFieldPrefix = "$com.";
    const int ENoInterface = unchecked((int)0x80004002);

    bool IsComInterface(string name) => _interfaceDefs.TryGetValue(name, out var definition) && definition.ComId is not null;

    bool IsCom(HType type) => type is InterfaceType i && IsComInterface(i.Name);

    /// <summary>A COM interface and its bases, nearest first: each has at most one (the verifier's NCP0032).</summary>
    IEnumerable<string> ComChain(string name)
    {
        for (string? i = name; i is not null && _interfaceDefs.TryGetValue(i, out var definition); i = definition.Bases is [var b] ? b.Name : null)
            yield return i;
    }

    /// <summary>A COM interface's methods in its table's order after IUnknown's three: its farthest base's first, its own last.</summary>
    List<string> ComMethods(string name) => [.. ComChain(name).Reverse().SelectMany(i => _interfaceDefs[i].Methods)];

    /// <summary>The slot of a COM interface's method in the table of the interface that declares it.</summary>
    int ComSlot(string method) => 3 + ComMethods(_all[method].Owner!).IndexOf(method);

    readonly Dictionary<string, IntPtr> _comIds = new(StringComparer.Ordinal);

    /// <summary>A COM interface's ID as COM lays it out in memory (.NET's Guid.ToByteArray), a constant of 16 bytes.</summary>
    IntPtr ComId(string id)
    {
        if (_comIds.TryGetValue(id, out var known)) return known;
        var bytes = Guid.Parse(id).ToByteArray();
        var type = LLVMArrayType2(_i8, 16);
        var global = LLVMAddGlobal(llvmModule, type, "iid." + id);
        LLVMSetInitializer(global, LLVMConstArray2(_i8, [.. bytes.Select(b => LLVMConstInt(_i8, b, 0))], 16));
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, 1);
        return _comIds[id] = global;
    }

    (IntPtr Function, IntPtr Type) _comAddRef, _comRelease, _comQuery, _comUncounted;

    /// <summary>__nc_com_addref(p): p's AddRef, the second entry of its table; nothing for null.</summary>
    (IntPtr Function, IntPtr Type) ComAddRef => _comAddRef.Function != IntPtr.Zero ? _comAddRef : _comAddRef = ComCounting("__nc_com_addref", 1);

    /// <summary>__nc_com_release(p): p's Release, the third entry of its table; nothing for null.</summary>
    (IntPtr Function, IntPtr Type) ComRelease => _comRelease.Function != IntPtr.Zero ? _comRelease : _comRelease = ComCounting("__nc_com_release", 2);

    (IntPtr Function, IntPtr Type) ComCounting(string name, int slot)
    {
        var helper = RuntimeFunction(name, _void, [_ptr]);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var p = LLVMGetParam(helper.Function, 0);
            var entry = BlockOf(helper.Function, "entry");
            var count = BlockOf(helper.Function, "count");
            var done = BlockOf(helper.Function, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), done, count);
            LLVMPositionBuilderAtEnd(b, count);
            var method = ComEntry(b, p, slot);
            var type = LLVMFunctionType(_i32, [_ptr], 1, 0);
            CallStd(b, type, method, [p]);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return helper;
    }

    /// <summary>The function in a COM object's table at a slot.</summary>
    IntPtr ComEntry(IntPtr b, IntPtr p, int slot)
    {
        var table = LLVMBuildLoad2(b, _ptr, p, "");
        return LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, table, [PtrInt(slot)], 1, ""), "");
    }

    /// <summary>
    /// __nc_com_query(p, iid): p's QueryInterface for the interface ID, a new reference, the caller's; null for null and where the
    /// object does not implement it.
    /// </summary>
    (IntPtr Function, IntPtr Type) ComQuery
    {
        get
        {
            if (_comQuery.Function != IntPtr.Zero) return _comQuery;
            _comQuery = RuntimeFunction("__nc_com_query", _ptr, [_ptr, _ptr]);
            var fn = _comQuery.Function;
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                var (p, iid) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1));
                var entry = BlockOf(fn, "entry");
                var ask = BlockOf(fn, "ask");
                var none = BlockOf(fn, "none");
                var found = BlockOf(fn, "found");
                LLVMPositionBuilderAtEnd(b, entry);
                var result = LLVMBuildAlloca(b, _ptr, "");
                LLVMBuildStore(b, LLVMConstNull(_ptr), result);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), none, ask);
                LLVMPositionBuilderAtEnd(b, ask);
                var type = LLVMFunctionType(_i32, [_ptr, _ptr, _ptr], 3, 0);
                var hr = CallStd(b, type, ComEntry(b, p, 0), [p, iid, result]);
                LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.SLT, hr, LLVMConstInt(_i32, 0, 0), ""), none, found);
                LLVMPositionBuilderAtEnd(b, found);
                LLVMBuildRet(b, LLVMBuildLoad2(b, _ptr, result, ""));
                LLVMPositionBuilderAtEnd(b, none);
                LLVMBuildRet(b, LLVMConstNull(_ptr));
            }
            finally { LLVMDisposeBuilder(b); }
            return _comQuery;
        }
    }

    /// <summary>A COM reference retained or released: an AddRef or a Release call in the function being emitted.</summary>
    void EmitComCount((IntPtr Function, IntPtr Type) count, IntPtr reference) =>
        EmitCall(count.Type, count.Function, [reference], mayThrow: false);

    /// <summary>
    /// A call of a COM interface's method: the function in its slot of the receiver's table, the receiver first; a null receiver
    /// fails as a null reference. A receiver of an interface derived from the method's is the same pointer, its table beginning with
    /// its base's.
    /// </summary>
    IntPtr ComCall(VirtualCall vc)
    {
        var method = _all[vc.Function];
        var arguments = Arguments(method, vc.Arguments, 0);
        arguments[0] = NullChecked(arguments[0]);
        // A receiver of an interface that does not derive from the method's (C#'s base interface, whose methods the table lacks):
        // QueryInterface's reference for the method's, released after the call.
        var queried = TypeOf(vc.Arguments[0]) is InterfaceType receiver && !ComChain(receiver.Name).Contains(method.Owner!);
        if (queried) arguments[0] = ComConversion(TypeOf(vc.Arguments[0]), new InterfaceType(method.Owner!), arguments[0], vc.Span);
        var result = EmitCall(ImplementationType(method), ComEntry(_builder, arguments[0], ComSlot(vc.Function)), arguments, callConv: _isX86 ? X86StdCall : 0);
        if (queried) EmitComCount(ComRelease, arguments[0]);
        return result;
    }

    /// <summary>
    /// A by-reference COM argument of a system library's function or a COM method, an out parameter: the place's reference released
    /// and the place cleared before the call, since the callee stores a new reference there without releasing what it held.
    /// </summary>
    IntPtr ComOutPlace(Function callee, Parameter parameter, IntPtr address)
    {
        if (!IsCom(parameter.Type) || callee.ImportLibrary is null && !(callee.Owner is { } owner && IsComInterface(owner))) return address;
        var old = LLVMBuildLoad2(_builder, _ptr, address, "");
        LLVMBuildStore(_builder, LLVMConstNull(_ptr), address);
        EmitComCount(ComRelease, old);
        return address;
    }

    /// <summary>
    /// A conversion to or from a COM interface (the verifier allows no other): null; a class's object, as the address of its hidden
    /// field for the COM interface it lists that is or derives from the target, or for one of IUnknown's ID its first (ComField),
    /// null for null; a COM reference to its interface's base, or to a COM interface of IUnknown's ID, which every COM object is
    /// (TO-DO-PAS "Platform: A Class or a COM Reference Converted to COM's IUnknown Without a Query"), the same pointer; to another
    /// COM interface, QueryInterface's new reference, which fails as an invalid cast where the object does not implement it; to a
    /// counted interface of the platform's, the reference moved into it (ComInto).
    /// </summary>
    IntPtr ComConversion(HType from, HType to, IntPtr value, SourceSpan? span)
    {
        var target = ((InterfaceType)to).Name;
        if (from is NullType) return LLVMConstNull(_ptr);
        if (!IsComInterface(target)) return ComInto(value, target);
        if (from is ClassType source)
        {
            var (info, field) = ComField(source.Name, target);
            var address = LLVMBuildStructGEP2(_builder, info.Struct, value, info.IndexOf(field), "");
            return LLVMBuildSelect(_builder, LLVMBuildIsNull(_builder, value, ""), LLVMConstNull(_ptr), address, "");
        }
        if (ComChain(((InterfaceType)from).Name).Contains(target) || _interfaceDefs[target].IsUnknown) return value;
        var queried = EmitCall(ComQuery.Type, ComQuery.Function, [value, ComId(_interfaceDefs[target].ComId!)], mayThrow: false);
        var passes = LLVMBuildOr(_builder, LLVMBuildIsNull(_builder, value, ""), LLVMBuildIsNotNull(_builder, queried, ""), "");
        var ok = NewBlock("com.cast.ok");
        LLVMBuildCondBr(_builder, passes, ok, FailureBlock(Failure.InvalidCast));
        MoveTo(ok);
        return queried;
    }

    /// <summary>Whether a COM reference's object implements a COM interface: its QueryInterface's reference, released at once; false for null.</summary>
    IntPtr ComTest(IntPtr value, string target)
    {
        var queried = EmitCall(ComQuery.Type, ComQuery.Function, [value, ComId(_interfaceDefs[target].ComId!)], mayThrow: false);
        EmitComCount(ComRelease, queried);
        return LLVMBuildIsNotNull(_builder, queried, "");
    }

    /// <summary>The COM interfaces a class lists itself, without those its bases list: one hidden field each.</summary>
    IEnumerable<string> OwnComInterfaces(ClassDef c) => c.Interfaces.Where(i => IsComInterface(i) && !(c.Base is { } b && ListsCom(b, i))).Distinct();

    bool ListsCom(string className, string interfaceName)
    {
        for (string? c = className; c is not null && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            if (info.Def.Interfaces.Contains(interfaceName)) return true;
        return false;
    }

    /// <summary>The hidden fields of the COM interfaces a class lists itself (ComFieldPrefix and the interface's name), pointers to its tables.</summary>
    IEnumerable<Field> ComFields(ClassDef c) => OwnComInterfaces(c).Select(i => new Field(ComFieldPrefix + i, new PointerType(HType.Void)));

    /// <summary>
    /// The class, its own or a base, whose hidden field serves a COM interface: for one of IUnknown's ID the first field, the
    /// object's first COM interface, with which its tables answer QueryInterface for IUnknown (ComQueryThunk; TO-DO-PAS "Platform:
    /// A Class or a COM Reference Converted to COM's IUnknown Without a Query"); for any other the field of the first listed
    /// interface that is or derives from it.
    /// </summary>
    (ClassInfo Info, string Field) ComField(string className, string interfaceName)
    {
        var info = _classes[className];
        var all = AllComInterfaces(className);
        if (all.Count > 0 && _interfaceDefs[interfaceName].IsUnknown) return (info, ComFieldPrefix + all[0]);
        foreach (var listed in all)
            if (ComChain(listed).Contains(interfaceName)) return (info, ComFieldPrefix + listed);
        throw new InvalidOperationException($"class '{className}' does not implement the COM interface '{interfaceName}' (the module was not verified)");
    }

    // AllComInterfaces' answers by class, as each allocation (InitializeComFields) asks it of its class.
    readonly Dictionary<string, List<string>> _allComInterfaces = new(StringComparer.Ordinal);

    /// <summary>Every COM interface whose hidden field a class's objects have, its bases' first, in their order.</summary>
    List<string> AllComInterfaces(string className)
    {
        if (_allComInterfaces.TryGetValue(className, out var known)) return known;
        var def = _classes[className].Def;
        List<string> all = [.. (def.Base is { } b ? AllComInterfaces(b) : []), .. OwnComInterfaces(def)];
        return _allComInterfaces[className] = all;
    }

    /// <summary>A new object's hidden COM fields, each set to the object's class's table for its interface.</summary>
    void InitializeComFields(ClassInfo info, IntPtr instance)
    {
        foreach (var listed in AllComInterfaces(info.Def.Name))
            LLVMBuildStore(_builder, ComTable(info.Def.Name, listed), LLVMBuildStructGEP2(_builder, info.Struct, instance, info.IndexOf(ComFieldPrefix + listed), ""));
    }

    readonly Dictionary<string, IntPtr> _comTables = new(StringComparer.Ordinal);

    /// <summary>
    /// A class's table for a COM interface it lists: its QueryInterface, AddRef and Release, then per method of the interface and its
    /// bases a function of the method's type that finds the object from the hidden field the receiver points to and calls the class's
    /// implementation, or for a virtual one the receiver's override. Its QueryInterface, AddRef and Release call the class's
    /// implementations via the listed interface where it has them (TO-DO "Platform: Retain, Release and Query Taken per Table via Its
    /// Listed Interface"), else the methods' own. Three words before the entries, which Windows never reads, are its header (TO-DO-PAS
    /// "Platform: Atomic Exchange of a COM Reference and a COM Reference Moved Into a Counted Interface"; the object ABI draft's
    /// section 5): the class's slot for the interface (SlotOf; TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as
    /// Delphi's"), the table's own address, a mark no other table in the image holds, and the hidden field's offset in the object,
    /// by which a COM reference moved into an interface of the platform's, or compared, finds the object and its slot (ComInto,
    /// ComIdentity).
    /// </summary>
    IntPtr ComTable(string className, string listed)
    {
        var key = className + "|" + listed;
        if (_comTables.TryGetValue(key, out var known)) return known;
        var info = _classes[className];
        var offset = LayoutOffset(info.Struct, info.IndexOf(ComFieldPrefix + listed));
        var counts = SelfCountingOf(info, listed);
        IntPtr[] entries =
        [
            ComQueryThunk(info, listed, offset),
            counts is null ? ComUncounted.Function : ComCountThunk(info, listed, offset, counts.Retain, counts.RetainedBy, "addref"),
            counts is null ? ComUncounted.Function : ComCountThunk(info, listed, offset, counts.Release, counts.ReleasedBy, "release"),
            .. ComMethods(listed).Select(m => ComMethodThunk(info, m, offset)),
        ];
        var entriesType = LLVMArrayType2(_ptr, (ulong)entries.Length);
        var type = LLVMStructTypeInContext(context, [_iptr, _ptr, _iptr, entriesType], 4, 0);
        var global = LLVMAddGlobal(llvmModule, type, $"comtable.{className}.{listed}");
        var table = LLVMConstInBoundsGEP2(type, global, [LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 3, 0)], 2);
        var slot = PtrInt(SlotOf(className, listed));
        LLVMSetInitializer(global, LLVMConstStructInContext(context, [slot, table, PtrUInt(offset), LLVMConstArray2(_ptr, entries, (ulong)entries.Length)], 4, 0));
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, 1);
        _comTablesMade.Add((className, listed, table));
        return _comTables[key] = table;
    }

    // The COM tables made, in their order: the class, the COM interface listed and the table (ComTable).
    readonly List<(string Class, string Listed, IntPtr Table)> _comTablesMade = [];

    // The conversions of COM references moved into interfaces of the platform's (ComInto), by the interface.
    readonly Dictionary<string, (IntPtr Function, IntPtr Type)> _comIntos = new(StringComparer.Ordinal);

    /// <summary>
    /// A COM reference converted to a counted interface of the platform's (TO-DO-PAS "Platform: Atomic Exchange of a COM Reference and
    /// a COM Reference Moved Into a Counted Interface"): __nc_com_into.I(p), which takes the reference over and gives its count to the
    /// reference it makes (ComIntoBody); I's lookup (__nc_as.I) declared with it, which the interface lookups then complete.
    /// </summary>
    IntPtr ComInto(IntPtr value, string target)
    {
        if (!_comIntos.TryGetValue(target, out var helper))
        {
            _comIntos[target] = helper = RuntimeFunction("__nc_com_into." + target, FatType, [_ptr]);
            LookupOf(target);
        }
        return EmitCall(helper.Type, helper.Function, [value], mayThrow: false);
    }

    /// <summary>
    /// The bodies of the conversions into interfaces of the platform's (ComInto), once every COM table is made: every function's
    /// objects', and the class descriptors' allocators' (CompleteClassDescriptors).
    /// </summary>
    void CompleteComIntos()
    {
        foreach (var (target, helper) in _comIntos) ComIntoBody(target, helper.Function);
    }

    /// <summary>
    /// __nc_com_into.I(p): a COM reference, the caller's, moved into a reference to interface I, the caller's: null for null; for the
    /// program's object, one of a class of this image whose table the pointer's first word is (in the image, the word two before the
    /// entries holding the table's own address; ComTable), the object found by the hidden field's offset, the word before the entries,
    /// and its class's table for I, the one the class implements I's methods by via the COM interface of that table where it has
    /// such implementations (Implementation.Via; TableFor), else the one its descriptor's interface map gives (__nc_as.I), of the
    /// slot of the COM table (TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"), the reference's count now
    /// the new reference's: one the COM table counted by the class's own AddRef (a class that counts itself), or none for a class
    /// whose objects nothing counts, and for a counted class's object, which its COM tables do not count, the object retained. Null
    /// for another COM object and for an object whose class does not implement I, the reference released.
    /// </summary>
    void ComIntoBody(string target, IntPtr fn)
    {
        // The COM tables made of the classes that implement I where the class's table for I differs from the one its interface map
        // gives: it implements I's methods, or its bases', via the COM interface of the table, or names another slot for that COM
        // interface than for I; each with the class's table for I via it, of its slot.
        var via = new List<(IntPtr Com, IntPtr Table)>();
        foreach (var (className, listed, com) in _comTablesMade)
            if (ClassImplements(className, target) && (ImplementsVia(className, _classes[className].Def, target, listed)
                || SlotOf(className, listed) != SlotOf(className, target)))
                via.Add((com, TableFor(className, target, listed, SlotOf(className, listed))));
        var lookup = LookupOf(target);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var p = LLVMGetParam(fn, 0);
            var entry = BlockOf(fn, "entry");
            var image = BlockOf(fn, "image");
            var marked = BlockOf(fn, "marked");
            var found = BlockOf(fn, "found");
            var moved = BlockOf(fn, "moved");
            var counted = BlockOf(fn, "counted");
            var done = BlockOf(fn, "done");
            var other = BlockOf(fn, "other");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), none, image);
            LLVMPositionBuilderAtEnd(b, image);
            var table = LLVMBuildLoad2(b, _ptr, p, "");
            LLVMBuildCondBr(b, ComTableWithin(b, table), marked, other);
            LLVMPositionBuilderAtEnd(b, marked);
            var mark = LLVMBuildLoad2(b, _ptr, At(b, table, -2 * _ptrSize), "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, mark, table, ""), found, other);
            // The object, and its class's table for I.
            LLVMPositionBuilderAtEnd(b, found);
            var field = LLVMBuildLoad2(b, _iptr, At(b, table, -_ptrSize), "");
            var instance = LLVMBuildGEP2(b, _i8, p, [LLVMBuildNeg(b, field, "")], 1, "");
            IntPtr itsTable = LLVMBuildCall2(b, lookup.Type, lookup.Function, [instance], 1, "");
            for (var k = via.Count - 1; k >= 0; k--)
                itsTable = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, table, via[k].Com, ""), via[k].Table, itsTable, "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, itsTable, ""), other, moved);
            // A counted object's table (a header that is non-null and even): the object retained.
            LLVMPositionBuilderAtEnd(b, moved);
            var header = LLVMBuildLoad2(b, _ptr, At(b, itsTable, -_ptrSize), "");
            var tag = LLVMBuildAnd(b, LLVMBuildPtrToInt(b, header, _iptr, ""), PtrInt(1), "");
            var isCounted = LLVMBuildAnd(b, LLVMBuildIsNotNull(b, header, ""), LLVMBuildICmp(b, LlvmIntPredicate.EQ, tag, PtrInt(0), ""), "");
            LLVMBuildCondBr(b, isCounted, counted, done);
            LLVMPositionBuilderAtEnd(b, counted);
            EnsureRuntime();
            CallIn(b, _retain, instance);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, LLVMBuildInsertValue(b, LLVMBuildInsertValue(b, LLVMConstNull(FatType), instance, 0, ""), itsTable, 1, ""));
            // Another COM object, or one whose class does not implement I: the reference released.
            LLVMPositionBuilderAtEnd(b, other);
            CallIn(b, ComRelease, p);
            LLVMBuildRet(b, LLVMConstNull(FatType));
            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, LLVMConstNull(FatType));
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// Whether a COM object's table lies within this image past the three words of a COM table's header (ComTable), which may then be
    /// read: the image's size is its optional header's SizeOfImage.
    /// </summary>
    IntPtr ComTableWithin(IntPtr b, IntPtr table)
    {
        var start = ImageBase();
        var lfanew = LLVMBuildLoad2(b, _i32, At(b, start, 0x3C), "");
        var headers = LLVMBuildGEP2(b, _i8, start, [_isX86 ? lfanew : LLVMBuildSExt(b, lfanew, _i64, "")], 1, "");
        var rawSize = LLVMBuildLoad2(b, _i32, At(b, headers, 0x50), "");
        var size = _isX86 ? rawSize : LLVMBuildZExt(b, rawSize, _i64, "");
        var offset = LLVMBuildSub(b, LLVMBuildPtrToInt(b, table, _iptr, ""), LLVMBuildPtrToInt(b, start, _iptr, ""), "");
        var header = PtrInt(3 * _ptrSize);
        return LLVMBuildICmp(b, LlvmIntPredicate.ULT, LLVMBuildSub(b, offset, header, ""), LLVMBuildSub(b, size, header, ""), "");
    }

    (IntPtr Function, IntPtr Type) _comIdentity;

    /// <summary>
    /// __nc_com_identity(p): a COM reference's object and slot, as an interface comparison takes them (InterfacesCompared; TO-DO-PAS
    /// "Platform: An Interface Reference's Slot, Compared as Delphi's"): for the program's object, one of a class of this image whose
    /// marked COM table the pointer's first word is (as ComInto finds it), the object by the hidden field's offset and the table's
    /// slot; for another COM object the pointer itself and 0; null and 0 for null.
    /// </summary>
    (IntPtr Function, IntPtr Type) ComIdentity
    {
        get
        {
            if (_comIdentity.Function != IntPtr.Zero) return _comIdentity;
            var pair = LLVMStructTypeInContext(context, [_ptr, _iptr], 2, 0);
            _comIdentity = RuntimeFunction("__nc_com_identity", pair, [_ptr]);
            var fn = _comIdentity.Function;
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                var p = LLVMGetParam(fn, 0);
                var entry = BlockOf(fn, "entry");
                var image = BlockOf(fn, "image");
                var marked = BlockOf(fn, "marked");
                var found = BlockOf(fn, "found");
                var other = BlockOf(fn, "other");
                IntPtr Pair(IntPtr instance, IntPtr slot) => LLVMBuildInsertValue(b, LLVMBuildInsertValue(b, LLVMConstNull(pair), instance, 0, ""), slot, 1, "");
                LLVMPositionBuilderAtEnd(b, entry);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, p, ""), other, image);
                LLVMPositionBuilderAtEnd(b, image);
                var table = LLVMBuildLoad2(b, _ptr, p, "");
                LLVMBuildCondBr(b, ComTableWithin(b, table), marked, other);
                LLVMPositionBuilderAtEnd(b, marked);
                var mark = LLVMBuildLoad2(b, _ptr, At(b, table, -2 * _ptrSize), "");
                LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, mark, table, ""), found, other);
                LLVMPositionBuilderAtEnd(b, found);
                var fieldOffset = LLVMBuildLoad2(b, _iptr, At(b, table, -_ptrSize), "");
                var instance = LLVMBuildGEP2(b, _i8, p, [LLVMBuildNeg(b, fieldOffset, "")], 1, "");
                LLVMBuildRet(b, Pair(instance, LLVMBuildLoad2(b, _iptr, At(b, table, -3 * _ptrSize), "")));
                LLVMPositionBuilderAtEnd(b, other);
                LLVMBuildRet(b, Pair(p, PtrInt(0)));
            }
            finally { LLVMDisposeBuilder(b); }
            return _comIdentity;
        }
    }

    /// <summary>__nc_com_uncounted: a class object's AddRef and Release, which count nothing (its references do not own it) and give 1.</summary>
    (IntPtr Function, IntPtr Type) ComUncounted
    {
        get
        {
            if (_comUncounted.Function != IntPtr.Zero) return _comUncounted;
            _comUncounted = RuntimeFunction("__nc_com_uncounted", _i32, [_ptr]);
            if (_isX86) LLVMSetFunctionCallConv(_comUncounted.Function, X86StdCall);
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                LLVMPositionBuilderAtEnd(b, BlockOf(_comUncounted.Function, "entry"));
                LLVMBuildRet(b, LLVMConstInt(_i32, 1, 0));
            }
            finally { LLVMDisposeBuilder(b); }
            return _comUncounted;
        }
    }

    /// <summary>
    /// A class's own counting for its table of a listed COM interface (TO-DO-PAS "Platform: COM Tables of Self-Counting Classes"):
    /// the retain and release methods of the first interface whose objects count themselves (InterfaceDef.Retain and Release) that
    /// the class or a base implements, with the class's implementations of them via the listed interface where it has them, else
    /// their own (TO-DO "Platform: Retain, Release and Query Taken per Table via Its Listed Interface"); null for a counted class
    /// and one that implements none.
    /// </summary>
    SelfCounts? SelfCountingOf(ClassInfo info, string listed)
    {
        if (info.Def.Counted) return null;
        foreach (var definition in _interfaceDefs.Values)
            if (definition.Counted && definition.Retain is { } retain && definition.Release is { } release
                && ImplementationVia(info.Def.Name, retain, listed) is { } retainedBy && ImplementationVia(info.Def.Name, release, listed) is { } releasedBy)
                return new SelfCounts(retain, retainedBy, release, releasedBy);
        return null;
    }

    /// <summary>
    /// A self-counting class's AddRef or Release for the table of one listed interface: the object found from the receiver, and
    /// the class's implementation of the retain or release method called on it (its override, where it is virtual), whose count
    /// the entry gives.
    /// </summary>
    IntPtr ComCountThunk(ClassInfo info, string listed, ulong offset, string method, string implementation, string kind)
    {
        var callee = _functions[implementation].Hnir.Kind == FunctionKind.Virtual ? Thunk(implementation) : _functions[implementation].Value;
        var calleeType = ImplementationType(_all[method]);
        var type = LLVMFunctionType(_i32, [_ptr], 1, 0);
        var fn = LLVMAddFunction(llvmModule, $"__nc_com_{kind}.{info.Def.Name}.{listed}", type);
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var count = CallIn(b, (callee, calleeType), ComObject(b, LLVMGetParam(fn, 0), offset));
            LLVMBuildRet(b, count);
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>The object whose hidden field a COM receiver points to.</summary>
    IntPtr ComObject(IntPtr b, IntPtr receiver, ulong offset) =>
        LLVMBuildGEP2(b, _i8, receiver, [PtrInt(-(long)offset)], 1, "");

    /// <summary>
    /// The query method of the first interface whose objects answer QueryInterface themselves (InterfaceDef.Query) that the class
    /// or a base implements, with the class's implementation of it via the listed COM interface where it has one, else its own
    /// (TO-DO "Platform: Retain, Release and Query Taken per Table via Its Listed Interface"); null for none.
    /// </summary>
    SelfQuery? QueryOf(ClassInfo info, string listed)
    {
        foreach (var definition in _interfaceDefs.Values)
            if (definition.Query is { } query && ImplementationVia(info.Def.Name, query, listed) is { } queriedBy) return new SelfQuery(query, queriedBy);
        return null;
    }

    /// <summary>
    /// A class's QueryInterface for the table of one listed interface. For a class that implements an interface whose objects
    /// answer it themselves (QueryOf): the object found from the receiver, and the class's implementation of the query method
    /// for the table (its override, where it is virtual) called with it, the interface ID and the address given, whose HRESULT
    /// it gives. Otherwise: for IUnknown's ID its first hidden field, for a COM interface it implements the field of the first
    /// listed interface that is or derives from it, E_NOINTERFACE and null otherwise; a self-counting class's reference given
    /// retained by the AddRef of the table it gives (SelfCountingOf that field's interface), a new one, as COM's QueryInterface
    /// gives it.
    /// </summary>
    IntPtr ComQueryThunk(ClassInfo info, string listed, ulong offset)
    {
        if (QueryOf(info, listed) is { } answered) return ComAnsweredQuery(info, listed, offset, answered);
        var all = AllComInterfaces(info.Def.Name);
        // Each interface ID the object answers, with the field it answers with: IUnknown's by the first, then each listed
        // interface's and its bases' by the first listed field that reaches them.
        var answers = new List<(string Id, string Field)> { (InterfaceDef.UnknownId, all[0]) };
        foreach (var l in all)
            foreach (var i in ComChain(l))
                if (!answers.Exists(a => string.Equals(a.Id, _interfaceDefs[i].ComId, StringComparison.OrdinalIgnoreCase))) answers.Add((_interfaceDefs[i].ComId!, l));
        // The retain of each field's table, by field: none for a class that does not count itself.
        var retainers = new Dictionary<string, (IntPtr Function, IntPtr Type)>(StringComparer.Ordinal);
        foreach (var (_, field) in answers)
            if (!retainers.ContainsKey(field) && SelfCountingOf(info, field) is { } counts)
                retainers[field] = (_functions[counts.RetainedBy].Hnir.Kind == FunctionKind.Virtual ? Thunk(counts.RetainedBy) : _functions[counts.RetainedBy].Value,
                    ImplementationType(_all[counts.Retain]));
        var type = LLVMFunctionType(_i32, [_ptr, _ptr, _ptr], 3, 0);
        var fn = LLVMAddFunction(llvmModule, $"__nc_com_qi.{info.Def.Name}.{listed}", type);
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var (receiver, iid, result) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var instance = ComObject(b, receiver, offset);
            var wanted = (LLVMBuildLoad2(b, _i64, iid, ""), LLVMBuildLoad2(b, _i64, At(b, iid, 8), ""));
            foreach (var (id, field) in answers)
            {
                var bytes = Guid.Parse(id).ToByteArray();
                var low = LLVMConstInt(_i64, BitConverter.ToUInt64(bytes, 0), 0);
                var high = LLVMConstInt(_i64, BitConverter.ToUInt64(bytes, 8), 0);
                var same = LLVMBuildAnd(b, LLVMBuildICmp(b, LlvmIntPredicate.EQ, wanted.Item1, low, ""), LLVMBuildICmp(b, LlvmIntPredicate.EQ, wanted.Item2, high, ""), "");
                var yes = BlockOf(fn, "yes");
                var no = BlockOf(fn, "no");
                LLVMBuildCondBr(b, same, yes, no);
                LLVMPositionBuilderAtEnd(b, yes);
                LLVMBuildStore(b, LLVMBuildStructGEP2(b, info.Struct, instance, info.IndexOf(ComFieldPrefix + field), ""), result);
                if (retainers.TryGetValue(field, out var retainer)) CallIn(b, retainer, instance);
                LLVMBuildRet(b, LLVMConstInt(_i32, 0, 0));
                LLVMPositionBuilderAtEnd(b, no);
            }
            LLVMBuildStore(b, LLVMConstNull(_ptr), result);
            LLVMBuildRet(b, LLVMConstInt(_i32, unchecked((ulong)ENoInterface), 1));
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>
    /// The QueryInterface of a class whose objects answer it themselves (InterfaceDef.Query): the object found from the receiver,
    /// and the class's implementation of the query method called with it, the interface ID and the address given, whose HRESULT
    /// it gives.
    /// </summary>
    IntPtr ComAnsweredQuery(ClassInfo info, string listed, ulong offset, SelfQuery answered)
    {
        var callee = _functions[answered.QueriedBy].Hnir.Kind == FunctionKind.Virtual ? Thunk(answered.QueriedBy) : _functions[answered.QueriedBy].Value;
        var calleeType = ImplementationType(_all[answered.Query]);
        var type = LLVMFunctionType(_i32, [_ptr, _ptr, _ptr], 3, 0);
        var fn = LLVMAddFunction(llvmModule, $"__nc_com_qi.{info.Def.Name}.{listed}", type);
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var instance = ComObject(b, LLVMGetParam(fn, 0), offset);
            var hr = CallIn(b, (callee, calleeType), instance, LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
            LLVMBuildRet(b, hr);
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>
    /// A class's entry for a COM method: the object found from the receiver, each by-reference COM argument's place cleared (an out
    /// parameter's place holds anything), then the class's implementation called with the object and the arguments.
    /// </summary>
    IntPtr ComMethodThunk(ClassInfo info, string method, ulong offset)
    {
        var hnir = _all[method];
        var implementation = ComImplementation(info.Def.Name, method);
        var callee = _functions[implementation].Hnir.Kind == FunctionKind.Virtual ? Thunk(implementation) : _functions[implementation].Value;
        var type = ImplementationType(hnir);
        var fn = LLVMAddFunction(llvmModule, $"__nc_com.{info.Def.Name}.{method}", type);
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var arguments = Enumerable.Range(0, hnir.Parameters.Length).Select(i => LLVMGetParam(fn, (uint)i)).ToArray();
            arguments[0] = ComObject(b, arguments[0], offset);
            for (int i = 1; i < hnir.Parameters.Length; i++)
                if (hnir.Parameters[i] is { ByRef: true } p && IsCom(p.Type)) LLVMBuildStore(b, LLVMConstNull(_ptr), arguments[i]);
            var result = CallIn(b, (callee, type), arguments);
            if (hnir.Return is VoidType) LLVMBuildRetVoid(b);
            else LLVMBuildRet(b, result);
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>A class's implementation of an interface method: its own Implementations', else its nearest base's.</summary>
    string ComImplementation(string className, string method) =>
        ImplementationOf(className, method) ?? throw new InvalidOperationException($"class '{className}' does not implement '{method}' (the module was not verified)");

    /// <summary>A class's implementation of an interface method, its own or its nearest base's; null where neither implements it.</summary>
    string? ImplementationOf(string className, string method)
    {
        for (string? c = className; c is not null && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            if (info.Def.Implementations.FirstOrDefault(x => x.InterfaceMethod == method && x.Via is null) is { } found) return found.Function;
        return null;
    }

    /// <summary>
    /// A class's implementation of an interface method for its table of a listed COM interface: of the class, or of its nearest base
    /// that implements the method, the implementation via that interface (Implementation.Via; TO-DO "Platform: Retain, Release and
    /// Query Taken per Table via Its Listed Interface") where there is one, else the method's own; null where none implements it.
    /// </summary>
    string? ImplementationVia(string className, string method, string listed)
    {
        for (string? c = className; c is not null && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            if (info.Def.Implementations.FirstOrDefault(x => x.InterfaceMethod == method && x.Via is null) is { } own)
                return (info.Def.Implementations.FirstOrDefault(x => x.InterfaceMethod == method && x.Via == listed) ?? own).Function;
        return null;
    }
}

/// <summary>A self-counting class's retain and release methods (InterfaceDef.Retain and Release) and its implementations of them.</summary>
sealed record SelfCounts(string Retain, string RetainedBy, string Release, string ReleasedBy);

/// <summary>A class's query method (InterfaceDef.Query), whose objects answer QueryInterface themselves, and its implementation of it.</summary>
sealed record SelfQuery(string Query, string QueriedBy);
