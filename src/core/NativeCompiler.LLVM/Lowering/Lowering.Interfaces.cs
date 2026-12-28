// The lowering's interfaces (Lowering.cs): what a class implements, through what, and conversions by variance.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>The LLVM type of the functions that implement an interface method: the object, then its parameters (<see cref="Signature"/>).</summary>
    IntPtr ImplementationType(Function method) => Signature(method.Parameters.Skip(1).Select(p => (p.Type, p.ByRef)), method.Return, false, _ptr)!.Value;

    /// <summary>
    /// The dispatch table of a class for an interface: per interface method, in the interface's order, the class's
    /// implementation, or for a virtual one a thunk that dispatches on the object's runtime class; the class's slot for the
    /// interface (SlotOf).
    /// </summary>
    IntPtr TableFor(string className, string interfaceName) => TableFor(className, interfaceName, interfaceName, SlotOf(className, interfaceName));

    /// <summary>
    /// The dispatch table of a class for an interface within its table for an interface via, the interface itself or one
    /// derived from it, which a reference to the interface via converts to: per method, the class's implementation via that
    /// interface where it has one (Implementation.Via; TO-DO-PAS "Platform: An Interface's Base Methods Implemented per
    /// Derived Interface"), else the method's own; its bases' tables within the same. Where no implementation via the
    /// interface is of a method of the table's interface or of its bases (via null), each takes the method's own, as every
    /// table of a class without them. Each holds the slot of the table it is within, the via interface's (ClassDef.Slots;
    /// TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"), so that a reference converted to a base
    /// keeps it: a table of the class's own slot for the interface is named and kept as before, one per class and interface
    /// where nothing via another interface differs, shared; one of another slot is a table of its own, named by its slot.
    /// </summary>
    IntPtr TableFor(string className, string interfaceName, string? via, long slot)
    {
        var info = _classes[className];
        if (via is not null && !ImplementsVia(className, info.Def, interfaceName, via)) via = null;
        var ownSlot = slot == SlotOf(className, interfaceName);
        var key = (via is null ? className + "|" + interfaceName : className + "|" + interfaceName + "|" + via) + (ownSlot ? "" : "#" + slot);
        if (_tables.TryGetValue(key, out var known)) return known;
        var entries = _interfaceDefs[interfaceName].Methods.Select(m =>
        {
            var implementation = ((via is null ? null : info.Def.Implementations.FirstOrDefault(x => x.InterfaceMethod == m && x.Via == via))
                ?? info.Def.Implementations.First(x => x.InterfaceMethod == m && x.Via is null)).Function;
            return _functions[implementation].Hnir.Kind == FunctionKind.Virtual ? Thunk(implementation) : _functions[implementation].Value;
        }).ToArray();
        var bases = BasesOf(interfaceName).Select(b => TableFor(className, b.Name, via, slot)).ToArray();
        // A counted class's references in the interface are retained and released (TO-DO "Async and Await", the user's answer (b) to question 1);
        // an uncounted class's in an interface whose objects count themselves, by the class's own retain and release (TO-DO-PAS "Native Pascal: Interfaces"),
        // those via the interface where it has them (TO-DO "Platform: Retain, Release and Query Taken per Table via Its Listed Interface").
        var definition = _interfaceDefs[interfaceName];
        var selfCounting = !info.Def.Counted && definition.Counted && definition.Retain is { } retain && definition.Release is { } release
            ? SelfCounting(className, retain, release, via) : default;
        var name = (via is null ? $"table.{className}.{interfaceName}" : $"table.{className}.{interfaceName}.via.{via}") + (ownSlot ? "" : ".slot." + slot);
        return _tables[key] = Table(name, counted: info.Def.Counted, entries, bases, selfCounting, slot);
    }

    /// <summary>
    /// A class's slot for an interface (ClassDef.Slots; TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"):
    /// the one the class names for it, else its nearest base's; for one that none names but that one named derives from (a
    /// frontend's hidden interface over it), the slot of the first such, the class's before its bases', so that the table its
    /// interface map gives is the one within that table; 0 where none names one.
    /// </summary>
    long SlotOf(string className, string interfaceName)
    {
        for (string? c = className; c is not null && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            foreach (var s in info.Def.Slots)
                if (s.Interface == interfaceName) return s.Slot;
        for (string? c = className; c is not null && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            foreach (var s in info.Def.Slots)
                if (BasesOf(s.Interface).Any(b => b.Name == interfaceName)) return s.Slot;
        return 0;
    }

    /// <summary>Whether a class implements a method of an interface, or of one of its bases, via an interface.</summary>
    bool ImplementsVia(string className, ClassDef def, string interfaceName, string via)
    {
        _classesVia ??= [.. _classes.Where(c => c.Value.Def.Implementations.Any(x => x.Via is not null)).Select(c => c.Key)];
        return _classesVia.Contains(className) && def.Implementations.Any(x => x.Via == via && (_interfaceDefs[interfaceName].Methods.Contains(x.InterfaceMethod)
            || BasesOf(interfaceName).Any(b => _interfaceDefs[b.Name].Methods.Contains(x.InterfaceMethod))));
    }

    /// <summary>
    /// The header of a class's tables for interfaces whose objects count themselves (TO-DO-PAS "Native Pascal: Interfaces"):
    /// the address of two words, the class's implementations of the interface's retain and release methods (a thunk
    /// for a virtual one), plus one, an odd word that __nc_iretain and __nc_irelease tell from a counted table's. Each is
    /// the implementation via the interface of the table's family (TableFor's via) where the class has one, else the
    /// method's own (TO-DO "Platform: Retain, Release and Query Taken per Table via Its Listed Interface"): a pair of the
    /// methods' own implementations is the class's one constant, shared by every table that takes it, as before.
    /// </summary>
    IntPtr SelfCounting(string className, string retain, string release, string? via)
    {
        var info = _classes[className];
        string Own(string method) => info.Def.Implementations.First(x => x.InterfaceMethod == method && x.Via is null).Function;
        string Taken(string method) => (via is null ? null : info.Def.Implementations.FirstOrDefault(x => x.InterfaceMethod == method && x.Via == via)?.Function) ?? Own(method);
        var (retainedBy, releasedBy) = (Taken(retain), Taken(release));
        var own = retainedBy == Own(retain) && releasedBy == Own(release);
        var key = own ? className + "|" + retain + "|" + release : className + "|" + retain + "|" + release + "|" + via;
        if (_selfCounting.TryGetValue(key, out var known)) return known;
        IntPtr Implementing(string implementation) =>
            _functions[implementation].Hnir.Kind == FunctionKind.Virtual ? Thunk(implementation) : _functions[implementation].Value;
        var type = LLVMArrayType2(_ptr, 2);
        var global = LLVMAddGlobal(llvmModule, type, own ? $"count.{className}.{retain}" : $"count.{className}.{retain}.via.{via}");
        LLVMSetInitializer(global, LLVMConstArray2(_ptr, [Implementing(retainedBy), Implementing(releasedBy)], 2));
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, 1);
        return _selfCounting[key] = LLVMConstInBoundsGEP2(_i8, global, [PtrInt(1)], 1);
    }

    /// <summary>Whether a class implements an interface: one it or a base class lists, or a base of one.</summary>
    /// <summary>An interface reference converted to its k-th base: the object with its table's table for the base; null stays null.</summary>
    IntPtr ToBase(IntPtr value, int k)
    {
        var table = LLVMBuildExtractValue(_builder, value, 1, "");
        var start = LLVMGetInsertBlock(_builder);
        var load = NewBlock("base.table");
        var done = NewBlock("base.done");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, table, ""), done, load);
        MoveTo(load);
        var baseTable = LLVMBuildLoad2(_builder, _ptr, LLVMBuildGEP2(_builder, _ptr, table, [PtrInt(-2L - k)], 1, ""), "");
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var chosen = LLVMBuildPhi(_builder, _ptr, "");
        LLVMAddIncoming(chosen, [LLVMConstNull(_ptr), baseTable], [start, load], 2);
        return LLVMBuildInsertValue(_builder, value, chosen, 1, "");
    }

    /// <summary>
    /// The module's other specializations of an interface's definition whose references convert to it by its type
    /// parameters' variance (TO-DO "M6: Interface Variance"): each type argument the same, or for an out parameter one
    /// that converts to the interface's by reference, for an in parameter one that the interface's converts to. Only the
    /// specializations of its own definition are looked at (ConstructionsOf, in _interfaceDefs' order), not every interface.
    /// </summary>
    List<InterfaceDef> VariantSources(string interfaceName, int depth = 0)
    {
        if (depth > 3) return [];
        if (_variantSources[depth].TryGetValue(interfaceName, out var known)) return known;
        var sources = new List<InterfaceDef>();
        if (_interfaceDefs.TryGetValue(interfaceName, out var target) && target.Origin is { } origin
            && target.Variances.Any(v => v != TypeParameterVariance.None))
            foreach (var d in ConstructionsOf(origin))
                if (!ReferenceEquals(d, target) && d.OriginArguments.Length == target.OriginArguments.Length && ConvertsByVariance(d, target, depth))
                    sources.Add(d);
        _variantSources[depth][interfaceName] = sources;
        return sources;
    }

    /// <summary>Whether each type argument of a specialization is the target's, or converts to or from it by its parameter's variance (VariantSources).</summary>
    bool ConvertsByVariance(InterfaceDef d, InterfaceDef target, int depth)
    {
        for (int a = 0; a < d.OriginArguments.Length; a++)
            if (!(d.OriginArguments[a] == target.OriginArguments[a]
                || target.Variances[a] == TypeParameterVariance.Out && ConvertsByReference(d.OriginArguments[a], target.OriginArguments[a], depth + 1)
                || target.Variances[a] == TypeParameterVariance.In && ConvertsByReference(target.OriginArguments[a], d.OriginArguments[a], depth + 1)))
                return false;
        return true;
    }

    /// <summary>
    /// Whether a delegate of one type is one of another as it is: each parameter of the other's passes as its own, by value without a
    /// change of representation (ConvertsByReference), by reference as the same type, and its result as the other's; and by value or
    /// by reference, the parameters and the result whose LLVM types are one, nint and long, nuint and ulong, their arrays in turn
    /// (DelegateType.PassesAlike, as the verifier's MakeDelegate takes them; TO-DO "Platform: A Delegate Over nint Taken as One Over
    /// long on the 64-bit Target"). ConvertsByReference does not take those, since interface variance follows it too, where C#'s
    /// IEnumerable&lt;nint&gt; is no IEnumerable&lt;long&gt;.
    /// </summary>
    bool DelegateKeepsRepresentation(DelegateType from, DelegateType to) =>
        from.CallingConvention == to.CallingConvention
        && from.Parameters.Length == to.Parameters.Length
        && Enumerable.Range(0, from.Parameters.Length).All(i => from.IsByRef(i) == to.IsByRef(i)
            && (DelegateType.PassesAlike(from.Parameters[i], to.Parameters[i], _ptrSize) || !from.IsByRef(i) && ConvertsByReference(to.Parameters[i], from.Parameters[i], 0)))
        && (DelegateType.PassesAlike(from.Return, to.Return, _ptrSize) || ConvertsByReference(from.Return, to.Return, 0));

    /// <summary>
    /// Whether a reference of one closed type converts to another without a change of representation, as a variant
    /// type argument must: an object's alone (a class, a string, an array) to object or a base class, an array to an
    /// array of such a base of its elements, or an interface reference, the object with its table, to another
    /// construction of its definition that keeps the table by variance. A class to an interface, or an interface to
    /// object or to its base, changes it, and the frontend refuses those (TO-DO "M6: Interface Variance").
    /// </summary>
    bool ConvertsByReference(HType from, HType to, int depth)
    {
        if (from == to) return true;
        if (depth > 3) return false;
        return (from, to) switch
        {
            (ClassType or StringType or ArrayType or DelegateType, ObjectType) => true,
            (ClassType c, ClassType b) => IsSubclass(c.Name, b.Name),
            (ArrayType a, ArrayType b) => a.Element is ClassType or StringType or ArrayType or ObjectType && ConvertsByReference(a.Element, b.Element, depth + 1),
            (InterfaceType d, InterfaceType b) => VariantSources(b.Name, depth).Any(j => j.Name == d.Name),
            _ => false,
        };
    }

    /// <summary>Whether a struct lists an interface, its interfaces' bases among them.</summary>
    bool StructLists(StructType s, string interfaceName) => Listed(s).Contains(interfaceName);

    /// <summary>The interfaces a struct lists, their bases among them.</summary>
    HashSet<string> Listed(StructType s)
    {
        if (!_structListed.TryGetValue(s.Name, out var listed))
        {
            var d = _structs[s.Name].Def;
            _structListed[s.Name] = listed = new HashSet<string>(StringComparer.Ordinal);
            AddListed(listed, d.Interfaces, d.ConstructedInterfaces);
        }
        return listed;
    }

    /// <summary>Whether a class, or a base of it, lists an interface, its interfaces' bases among them.</summary>
    bool ClassImplements(string className, string interfaceName) => Implemented(className).Contains(interfaceName);

    HashSet<string> Implemented(string className)
    {
        if (_implemented.TryGetValue(className, out var known)) return known;
        var d = _classes[className].Def;
        var implemented = d.Base is { } b ? new HashSet<string>(Implemented(b), StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal);
        AddListed(implemented, d.Interfaces, d.ConstructedInterfaces);
        return _implemented[className] = implemented;
    }

    /// <summary>The interfaces a type lists, and their bases.</summary>
    void AddListed(HashSet<string> listed, ImmutableArray<string> interfaces, ImmutableArray<InterfaceType> constructed)
    {
        foreach (var i in interfaces)
        {
            listed.Add(i);
            foreach (var b in BasesOf(i)) listed.Add(b.Name);
        }
        foreach (var i in constructed)
        {
            listed.Add(i.Name);
            foreach (var b in BasesOf(i.Name)) listed.Add(b.Name);
        }
    }

    /// <summary>The first of the variant sources (VariantSources) a class implements, or null.</summary>
    string? ImplementedVariant(string className, List<InterfaceDef> variants)
    {
        foreach (var j in variants)
            if (ClassImplements(className, j.Name)) return j.Name;
        return null;
    }

    /// <summary>The first of the variant sources (VariantSources) a struct lists, or null.</summary>
    string? ListedVariant(StructType s, List<InterfaceDef> variants)
    {
        foreach (var j in variants)
            if (StructLists(s, j.Name)) return j.Name;
        return null;
    }

    /// <summary>Whether an interface reference refers to an array of the type: its object, tested as an object is (IsArrayOf); a null reference refers to none.</summary>
    IntPtr IsArrayIn(IntPtr reference, HType arrayType) => IsArrayOf(LLVMBuildExtractValue(_builder, reference, 0, ""), ((ArrayType)arrayType).Element);
}
