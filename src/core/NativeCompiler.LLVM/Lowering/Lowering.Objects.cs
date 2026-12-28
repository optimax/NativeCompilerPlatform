// The lowering's objects (Lowering.cs): freeing by role, null and freed checks, and class tests.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// "Across" slice 5 (Documents/architecture/pascal-csharp-across-draft.md, section 7.5): a Free of an object whose class's root
    /// names a Free role (Module.RootMethods) calls the role's function on it, which destroys it by its language's protocol (Native
    /// Pascal's TObject.Free); where the static type does not say (an interface, an object slot's class object, a class some root derives from), the object is
    /// tested against each such root, the derived first, and freed by HNIR's own Free where it is of none; with InstanceOnly, and in
    /// a module whose roots name no Free role, by HNIR's own Free alone. Free of null does nothing. Under BackendOptions.Trace, an
    /// object freed already is reported here, before a role reads its descriptor (NotFreed).
    /// </summary>
    void FreeByRole(Free free, IntPtr instance)
    {
        if (free.InstanceOnly || FreeRoots().Count == 0)
        {
            FreeObject(instance);
            return;
        }
        var type = TypeOf(free.Instance);
        if (type is ClassType { Name: var known } && RoleOf(known, RootRoles.Free) is { } role)
        {
            var call = NewBlock("free.role");
            var done = NewBlock("free.role.done");
            LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, instance, ""), done, call);
            MoveTo(call);
            if (_trace) NotFreed(instance, FreedUse.Free);
            var target = _functions[role];
            EmitCall(target.Type, target.Value, [instance]);
            LLVMBuildBr(_builder, done);
            MoveTo(done);
            return;
        }
        // The roots an object of the static type may be of: every one for an interface, those derived from the class for a class.
        var candidates = type is ClassType { Name: var declared } ? FreeRoots().Where(r => DerivesFrom(r, declared)).ToList() : FreeRoots();
        if (candidates.Count == 0)
        {
            FreeObject(instance);
            return;
        }
        if (_trace) NotFreed(instance, FreedUse.Free, mayBeNull: true);
        var end = NewBlock("free.roles.done");
        foreach (var root in candidates)
        {
            var isOf = NewBlock("free.role");
            var next = NewBlock("free.role.next");
            LLVMBuildCondBr(_builder, IsInstanceOf(instance, root), isOf, next);
            MoveTo(isOf);
            var target = _functions[RoleOf(root, RootRoles.Free)!];
            EmitCall(target.Type, target.Value, [instance]);
            LLVMBuildBr(_builder, end);
            MoveTo(next);
        }
        FreeObject(instance);
        LLVMBuildBr(_builder, end);
        MoveTo(end);
    }

    /// <summary>The classes that name a Free role (Module.RootMethods), the derived before their bases, so that the tests find the nearest.</summary>
    List<string> FreeRoots()
    {
        if (_freeRoots is null)
        {
            var named = module.RootMethods.Where(r => r.Role == RootRoles.Free && _classes.ContainsKey(r.Class)).Select(r => r.Class).Distinct().ToList();
            _freeRoots = [.. named.OrderByDescending(c => named.Count(other => other != c && DerivesFrom(c, other)))];
        }
        return _freeRoots;
    }

    /// <summary>Whether a class is another or derives from it.</summary>
    bool DerivesFrom(string className, string from)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (string? c = className; c is not null && seen.Add(c) && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            if (c == from) return true;
        return false;
    }

    /// <summary>A root method's function for a class (Module.RootMethods): the nearest of the class and its bases that names one for the role, or null.</summary>
    string? RoleOf(string className, string role)
    {
        if (module.RootMethods.IsEmpty) return null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (string? c = className; c is not null && seen.Add(c) && _classes.TryGetValue(c, out var info); c = info.Def.Base)
            foreach (var r in module.RootMethods)
                if (r.Class == c && r.Role == role) return r.Function;
        return null;
    }

    /// <summary>Whether values of a type are counted: strings, arrays, object references and delegates, and counted classes' references.</summary>
    bool IsCountedType(HType type) => type.IsCounted || type is ClassType c && _classes.TryGetValue(c.Name, out var info) && info.Def.Counted;

    IntPtr NullChecked(IntPtr instance)
    {
        var ok = NewBlock("not.null");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, instance, ""), FailureBlock(Failure.NullReference), ok);
        MoveTo(ok);
        return instance;
    }

    /// <summary>
    /// What a BackendOptions.Trace build reports was done to a class object freed already (NotFreed, FreedBlock); Class, its
    /// class read (ClassOf), as a class method called on it, ClassType and ClassName read it (TO-DO "Platform: --trace Checks a
    /// Freed Object's Class and Its Own Interface Counting"); End, its fields ended (EndInstance, EndObject).
    /// </summary>
    enum FreedUse { Free, Field, Call, InterfaceCall, Class, End }

    /// <summary>
    /// Under BackendOptions.Trace (NC-003.1 as amended, Documents\decisions\NC-003.1-amendment-trace.md), before a use of a class
    /// object: one comparison of its descriptor word with desc.Freed (FreedDescriptor), which Free stores in the objects it frees,
    /// and where they are the same, the use reported where it is (FreedBlock), the program ending. An object that is not null
    /// is checked; with <paramref name="mayBeNull"/>, null passes. A counted object, which its count marks freed, and any other
    /// object with the common header pass.
    /// </summary>
    void NotFreed(IntPtr instance, FreedUse use, bool mayBeNull = false)
    {
        var live = NewBlock("not.freed");
        if (mayBeNull)
        {
            var check = NewBlock("freed.check");
            LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, instance, ""), live, check);
            MoveTo(check);
        }
        var descriptor = LLVMBuildLoad2(_builder, _ptr, instance, "");
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, descriptor, FreedDescriptor(), ""), FreedBlock(use), live);
        MoveTo(live);
    }

    /// <summary>
    /// Where a BackendOptions.Trace check finds a class object freed already: a block that writes what was done to it and the
    /// function it was done in to the standard error (`Field access on an object freed already in Program.Main()`) and ends the
    /// program with FreedExit. One block per report and funclet in a function, since a call in a funclet names it; the block
    /// raises nothing, so the unwind destination does not matter.
    /// </summary>
    IntPtr FreedBlock(FreedUse use)
    {
        var what = use switch
        {
            FreedUse.Free => "Free of",
            FreedUse.Field => "Field access on",
            FreedUse.Call => "Method call on",
            FreedUse.Class => "Class read on",
            FreedUse.End => "End of",
            _ => "Interface call on",
        };
        if (_f.FreedBlocks.TryGetValue((what, _f.Funclet), out var known)) return known;
        var current = LLVMGetInsertBlock(_builder);
        var block = NewBlock("freed");
        _f.FreedBlocks[(what, _f.Funclet)] = block;
        MoveTo(block);
        TraceWrite($"{what} an object freed already in {_where}");
        OsExitProcess(_builder, LLVMConstInt(_i32, FreedExit, 0));
        LLVMBuildUnreachable(_builder);
        MoveTo(current);
        return block;
    }

    /// <summary>
    /// Whether a method's receiver is a class object, which BackendOptions.Trace checks before the call (NotFreed): its first
    /// parameter by value, of a class that is not counted or of object; not a struct's receiver, by reference, nor a class-side
    /// function's handle.
    /// </summary>
    bool ObjectReceiver(Function method) => method.Parameters is [{ ByRef: false, Type: var receiver }, ..]
        && (receiver is ObjectType || receiver is ClassType { Name: var name } && _classes.TryGetValue(name, out var info) && !info.Def.Counted);

    /// <summary>Whether a function is a class's Free role (Module.RootMethods: Native Pascal's TObject.Free).</summary>
    bool IsFreeRole(string function) =>
        (_freeRoles ??= [.. module.RootMethods.Where(r => r.Role == RootRoles.Free).Select(r => r.Function)]).Contains(function);

    /// <summary>
    /// Whether an object's class is <paramref name="className"/> or derives from it; false for null. An object is an instance
    /// of a class no class derives from exactly where its descriptor is that class's: a load and a compare inline, where
    /// __nc_is_instance, a call, walks the object's chain to its root when the test fails. Roslyn's syntax and bound nodes are
    /// such classes, tested by switches of patterns, which made the call about 4% of the C# frontend's lowering natively (TO-DO
    /// "Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed"). A sealed class (ClassDef.Sealed) is one in
    /// every image, since the verifier holds that nothing derives from it (TO-DO "Native C#: A Sealed Class's Type Test as One
    /// Comparison"); in an executable every class is the module's, so any class that is no class's base is one too. Another
    /// image's classes may be derived from where this module does not see it, so in the core's, a client's and a library's
    /// images a class that is not sealed is tested by the call.
    /// </summary>
    IntPtr IsInstanceOf(IntPtr instance, string className)
    {
        var tested = _classes[className];
        if (tested.Def.Sealed || _image == BackendImage.Executable && !DerivedFrom().Contains(className)) return IsExactly(instance, tested.Descriptor);
        if (_isInstance.Function == IntPtr.Zero) _isInstance = EmitIsInstance();
        return EmitCall(_isInstance.Type, _isInstance.Function, [instance, tested.Descriptor], mayThrow: false);
    }

    /// <summary>The classes some class of the module derives from directly.</summary>
    HashSet<string> DerivedFrom()
    {
        if (_derivedFrom is null)
        {
            _derivedFrom = new HashSet<string>(StringComparer.Ordinal);
            foreach (var c in _classes.Values)
                if (c.Def.Base is { } baseName) _derivedFrom.Add(baseName);
        }
        return _derivedFrom;
    }

    /// <summary>Whether an object's descriptor is <paramref name="descriptor"/>; false for null.</summary>
    IntPtr IsExactly(IntPtr instance, IntPtr descriptor)
    {
        var from = LLVMGetInsertBlock(_builder);
        var load = NewBlock("is.load");
        var done = NewBlock("is.done");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, instance, ""), done, load);
        MoveTo(load);
        var same = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, LLVMBuildLoad2(_builder, _ptr, instance, ""), descriptor, "");
        LLVMBuildBr(_builder, done);
        MoveTo(done);
        var result = LLVMBuildPhi(_builder, _i1, "");
        LLVMAddIncoming(result, [LLVMConstInt(_i1, 0, 0), same], [from, load], 2);
        return result;
    }

    // ----- Expressions -----

    /// <summary>The type of an expression the verifier accepted.</summary>
    /// <summary>The type of the first of two operands, or of the second where the first is null: the first typed once, since
    /// typing it twice made a chain of n operands cost 2^n (TO-DO "M6: Binder: DateTime Members").</summary>
    HType TypeOfEither(Expr first, Expr second)
    {
        var type = TypeOf(first);
        return type is NullType ? TypeOf(second) : type;
    }
}
