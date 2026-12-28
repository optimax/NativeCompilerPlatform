// The lowering's statements (Lowering.cs): intrinsics, statements, labels and returns.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    IntPtr Intrinsic(string name, IntPtr[] overloadTypes)
    {
        var id = LLVMLookupIntrinsicID(name, (nuint)name.Length);
        return LLVMGetIntrinsicDeclaration(llvmModule, id, overloadTypes, (nuint)overloadTypes.Length);
    }

    /// <summary>
    /// Whether a type's ABI alignment is above 8 bytes (an over-aligned struct, excluding SIMD vectors): a load or store
    /// of it through a by-reference parameter or a dereferenced pointer (which may point into a packed or {$A8} record)
    /// must assume byte alignment so LLVM does not emit an aligned 16-byte SSE move that faults on misalignment.
    /// </summary>
    bool MayBeUnaligned(HType type) => type is not VectorType && LlvmType(type) is { } llvm
        && LLVMABIAlignmentOfType(LLVMGetModuleDataLayout(llvmModule), llvm) > (uint)_ptrSize;

    /// <summary>Whether a place lives inside a by-reference parameter/local or a by-reference call result.</summary>
    bool InByRefPlace(Expr e) => e switch
    {
        LocalRef l => _f.ByRef.Contains(l.Name),
        ParamRef p => _f.ByRef.Contains(p.Name),
        ResultPlace => _f.ByRef.Contains(ResultPlaceVariable),
        Call c => _functions[c.Function].Hnir.ReturnsByRef,
        FieldRef f when _structs.ContainsKey(f.Class) => InByRefPlace(f.Instance),
        _ => false,
    };

    /// <summary>The alignment a copy of a large struct may assume of a specific place.</summary>
    uint PlaceCopyAlignment(Expr place, HType type) =>
        InPointersTarget(place) || (InByRefPlace(place) && MayBeUnaligned(type)) ? 1u : CopyAlignment(type);

    /// <summary>
    /// A stack slot of a 256-bit vector, or an access to one, at 16 bytes: Windows x64 keeps the stack 16-byte
    /// aligned, and a slot of 32 would make LLVM realign the frame, which functions with EH funclets do not survive.
    /// </summary>
    IntPtr Aligned(IntPtr instruction, HType type)
    {
        if (type is VectorType { Bits: > 128 }) LLVMSetAlignment(instruction, _isX86 ? 4u : 16u);
        else if (_isX86 && type is VectorType) LLVMSetAlignment(instruction, 4u);
        return instruction;
    }

    /// <summary>C#'s % of doubles or floats: __nc_fmod, a float's through double, where its result is exact too.</summary>
    IntPtr FloatingRemainder(IntPtr left, IntPtr right, HType type)
    {
        var remainder = Remainder();
        if (type == HType.F64) return EmitCall(remainder.Type, remainder.Function, [left, right], mayThrow: false);
        var wide = EmitCall(remainder.Type, remainder.Function, [LLVMBuildFPExt(_builder, left, _f64, ""), LLVMBuildFPExt(_builder, right, _f64, "")], mayThrow: false);
        return LLVMBuildFPTrunc(_builder, wide, _f32, "");
    }

    /// <summary>Whether a closed type is a reference, or a struct (or nullable) with one in it at any depth.</summary>
    bool HasReferences(HType type, int depth) => type switch
    {
        _ when type.IsReference => true,
        NullableType n => HasReferences(n.Value, depth + 1),
        StructType s when depth < 64 && _structs.TryGetValue(s.Name, out var known) => known.Def.Fields.Any(f => HasReferences(f.Type, depth + 1)),
        _ => false,
    };

    // ----- Statements -----

    /// <summary>A statement, after which the large temporaries it made are free for the statements after it (LargeTemporary).</summary>
    void Statement(Stmt s)
    {
        var state = _f;
        var first = state.TemporariesInUse.Count;
        // With debug information (Debug.cs): a spanned statement's line; a finally that ends the function at its last line, after which
        // the location before it again; an unspanned statement keeps the location before it.
        var ending = state.Debug is { } debug && debug.EndBlocks.Contains(s);
        var before = ending ? DebugAtEnd() : IntPtr.Zero;
        if (!ending && state.Debug is not null) DebugAt(s.Span);
        EmitStatement(s);
        if (ending) LLVMSetCurrentDebugLocation2(_builder, before);
        state.FreeTemporaries.AddRange(state.TemporariesInUse.Skip(first));
        state.TemporariesInUse.RemoveRange(first, state.TemporariesInUse.Count - first);
    }

    void EmitStatement(Stmt s)
    {
        // Code after a return, throw or trap is unreachable; it still gets a block of its own, so the IR stays valid.
        if (Terminated()) MoveTo(NewBlock("dead"));
        switch (s)
        {
            case Block b:
                foreach (var inner in b.Statements) Statement(inner);
                break;
            case ExprStmt { Expression: GivenCall given }:
            {
                // A call whose result is given, written into the storage the lowering of given results chose for it (the lifetime
                // draft's section 9.3), a local, a parameter by value (the slot of its own value, or the copy its caller made of a
                // large struct, ByCopy) or the function's own given storage, begun already: its address the call's last argument
                // (ResultByAddress), or a result of size 0 stored there.
                var storage = PlaceAddress(given.Storage);
                if (CallsByAddress(given.Call)) CallInto(given.Call, storage);
                else LLVMBuildStore(_builder, Expression(given.Call), storage);
                break;
            }
            case ExprStmt e when CallsByAddress(e.Expression):
                // A large result left unused, written at a temporary of its own (ResultByAddress).
                CallInto(e.Expression, LargeTemporary(TypeOf(e.Expression)));
                break;
            case ExprStmt e:
                Expression(e.Expression);
                break;
            case EnsureInitialized ei when _firstUse.Contains(ei.Initializer):
            {
                // The initializer's flag, then its call while it is not set (TO-DO "M5: The Parser Natively").
                var run = NewBlock("initialize");
                var done = NewBlock("initialized");
                LLVMBuildCondBr(_builder, IsInitialized(ei.Initializer), done, run);
                MoveTo(run);
                var initializer = _functions[ei.Initializer];
                EmitCall(initializer.Type, initializer.Value, []);
                LLVMBuildBr(_builder, done);
                MoveTo(done);
                break;
            }
            case EnsureInitialized:
                // At start, or an initializer that runs at start: it has run.
                break;
            case RunFinalizers:
                // The program's finalizers not begun yet, by the function that counts them (RunFinalizersFunction); none, nothing.
                if (_runFinalizers is { } runFinalizers) EmitCall(runFinalizers.Type, runFinalizers.Value, []);
                break;
            case Release r when IsLarge(TypeOf(r.Value)) && IsPlace(r.Value):
            {
                // A large struct's counted parts released in its place (TO-DO "Platform: Large Records Copied").
                var place = PlaceAddress(r.Value);
                if (CountedParts(TypeOf(r.Value)).Length == 0) break;
                var release = StructCounter((StructType)TypeOf(r.Value), release: true);
                EmitCall(release.Type, release.Function, [place], mayThrow: false);
                break;
            }
            case Release r when CallsByAddress(r.Value):
            {
                // A large result written at a temporary, then its counted parts released there (ResultByAddress).
                var type = TypeOf(r.Value);
                var at = LargeTemporary(type);
                CallInto(r.Value, at);
                if (CountedParts(type).Length == 0) break;
                var release = StructCounter((StructType)type, release: true);
                EmitCall(release.Type, release.Function, [at], mayThrow: false);
                break;
            }
            case Release r:
                EnsureRuntime();
                var releasedValue = Expression(r.Value);
                foreach (var (runtime, arguments) in Counting(_builder, releasedValue, TypeOf(r.Value), retain: false)) EmitCall(runtime.Type, runtime.Function, arguments, mayThrow: false);
                break;
            case Assign a when AssignedInMemory(a):
                AssignInMemory(a);
                break;
            case Assign { Target: LocalRef or ParamRef } a:
            {
                var name = a.Target is LocalRef l ? l.Name : ((ParamRef)a.Target).Name;
                var targetType = _f.Variables[name].Type;
                var store = Aligned(LLVMBuildStore(_builder, Expression(a.Value), VariableAddress(name)), targetType);
                if (_f.ByRef.Contains(name) && MayBeUnaligned(targetType)) LLVMSetAlignment(store, 1);
                break;
            }
            case Assign { Target: ResultPlace } a:
            {
                // A given result's storage written as its variable is (ResultPlaceVariable).
                var targetType = _f.Variables[ResultPlaceVariable].Type;
                var store = Aligned(LLVMBuildStore(_builder, Expression(a.Value), VariableAddress(ResultPlaceVariable)), targetType);
                if (_f.ByRef.Contains(ResultPlaceVariable) && MayBeUnaligned(targetType)) LLVMSetAlignment(store, 1);
                break;
            }
            case Assign { Target: GlobalRef global } a:
            {
                var value = Expression(a.Value);
                Tagged(LLVMBuildStore(_builder, value, GlobalAddress(global.Name)), _tbaa.Global);
                // What an initializer gives a static of a class's type, freeing a region gives back to it (Regions.cs).
                if (_initializers.Contains(_f.Hnir.Name) && InitialOf(global.Name) is { } initial) LLVMBuildStore(_builder, value, initial);
                break;
            }
            case Assign { Target: ArrayElement element } a:
            {
                // C# evaluates the array, the index and the value, then checks the element and stores.
                var array = Expression(element.Array);
                var index = Expression(element.Index);
                var value = Expression(a.Value);
                var address = ElementAddress(array, index, TypeOf(element.Index), TypeOf(element));
                // An array of references may be one of a derived type's (covariance): what is stored must be of its elements' type. An
                // array of arrays of integers holds only arrays alike to what is stored, so it needs no check (StoresAlike).
                if (TypeOf(element) is ObjectType or ClassType or ArrayType && TypeOf(a.Value) is not NullType && !StoresAlike(TypeOf(element)))
                {
                    var stored = NewBlock("store.ok");
                    LLVMBuildCondBr(_builder, StoreAllowed(array, value, TypeOf(element)), stored, FailureBlock(Failure.ArrayTypeMismatch));
                    MoveTo(stored);
                }
                Tagged(LLVMBuildStore(_builder, value, address), ElementKind(TypeOf(element)));
                break;
            }
            case Assign { Target: Deref target } a:
            {
                // C# evaluates the pointer before the value; the store assumes no alignment, as the load does.
                var address = Expression(target.Pointer);
                var store = LLVMBuildStore(_builder, Expression(a.Value), address);
                LLVMSetAlignment(store, 1);
                break;
            }
            case Assign { Target: Call reference } a:
            {
                // A store through the reference a call returns: the call is made before the value is evaluated.
                var address = CallPlace(reference);
                var store = LLVMBuildStore(_builder, Expression(a.Value), address);
                if (MayBeUnaligned(TypeOf(reference))) LLVMSetAlignment(store, 1);
                break;
            }
            case Assign { Target: FieldRef field } a:
            {
                // C# evaluates the target's instance before the value.
                var address = FieldAddress(field);
                var store = Tagged(LLVMBuildStore(_builder, Expression(a.Value), address), MemoryKind(field));
                if (_structs.ContainsKey(field.Class) && (InPointersTarget(field.Instance) || InByRefPlace(field.Instance) && MayBeUnaligned(TypeOf(field))))
                    LLVMSetAlignment(store, 1);
                break;
            }
            case If i:
            {
                var then = NewBlock("then");
                var join = NewBlock("endif");
                var otherwise = i.Else is null ? join : NewBlock("else");
                // The condition's own line where it has a span (Debug.cs).
                if (_f.Debug is not null) DebugAt(i.Condition.Span);
                LLVMBuildCondBr(_builder, Expression(i.Condition), then, otherwise);
                MoveTo(then);
                Statement(i.Then);
                if (!Terminated()) LLVMBuildBr(_builder, join);
                if (i.Else is { } elseBlock)
                {
                    MoveTo(otherwise);
                    Statement(elseBlock);
                    if (!Terminated()) LLVMBuildBr(_builder, join);
                }
                MoveTo(join);
                break;
            }
            case While w:
            {
                var test = NewBlock("while.test");
                var body = NewBlock("while.body");
                var step = w.Step is null ? test : NewBlock("while.step");
                var exit = NewBlock("while.end");
                LLVMBuildBr(_builder, test);
                MoveTo(test);
                _f.LoopDepth++;
                // The test, which the body and the step go back to, at the condition's line, else the loop's (Debug.cs).
                if (_f.Debug is not null) DebugAt(w.Condition.Span ?? w.Span);
                LLVMBuildCondBr(_builder, Expression(w.Condition), body, exit);
                _f.Loops.Push((exit, step, _f.Finallies.Count, _f.OpenRegions.Count));
                MoveTo(body);
                Statement(w.Body);
                if (!Terminated()) LLVMBuildBr(_builder, step);
                if (w.Step is { } stepBody)
                {
                    MoveTo(step);
                    Statement(stepBody);
                    if (!Terminated()) LLVMBuildBr(_builder, test);
                }
                _f.Loops.Pop();
                _f.LoopDepth--;
                MoveTo(exit);
                break;
            }
            case BreakableBlock bb:
            {
                var end = NewBlock("breakable.end");
                _f.Loops.Push((end, IntPtr.Zero, _f.Finallies.Count, _f.OpenRegions.Count));
                Statement(bb.Body);
                if (!Terminated()) LLVMBuildBr(_builder, end);
                _f.Loops.Pop();
                MoveTo(end);
                break;
            }
            case Break:
            {
                // Leaving try blocks inside the loop runs their finally blocks first, as return does.
                var target = _f.Loops.Peek();
                Leave(target.Finallies, target.Regions, target.Break);
                break;
            }
            case Continue:
            {
                var target = _f.Loops.First(l => l.Continue != IntPtr.Zero);
                Leave(target.Finallies, target.Regions, target.Continue);
                break;
            }
            case Label label:
            {
                var block = LabelBlock(label.Name);
                if (!Terminated()) LLVMBuildBr(_builder, block);
                MoveTo(block);
                break;
            }
            case Goto g:
                // Leaving try blocks runs their finally blocks first, as break does, and ends the asynchronous regions left.
                Leave(_f.LabelDepths[g.Label], _f.LabelRegions.GetValueOrDefault(g.Label), LabelBlock(g.Label));
                break;
            case BindRef br:
                LLVMBuildStore(_builder, PlaceAddress(br.Place), _f.Variables[br.Local].Slot);
                break;
            case Return r when r.Value is not null && _f.ResultAddress != IntPtr.Zero:
                // A large struct's result written at its caller's place, before the finally blocks run, as C# evaluates it (ResultByAddress).
                Into(_f.ResultAddress, r.Value, _f.Hnir.Return);
                ReturnThrough(IntPtr.Zero);
                break;
            case Return { Value: null } when _f.ResultAddress == IntPtr.Zero && _f.Variables.ContainsKey(ResultPlaceVariable):
                // A given result of size 0, which has no address: its slot's value returned (ResultPlaceVariable).
                ReturnThrough(Expression(new LocalRef(ResultPlaceVariable)));
                break;
            case Return r when _f.Hnir.PreserveNone && !_isX86 && _f.Finallies.Count == 0 && _f.Funclet == IntPtr.Zero
                && _f.ResultAddress == IntPtr.Zero && !_f.Hnir.ReturnsByRef && TryEmitMustTailReturn(r.Value):
                break;
            case Return r:
                // A return leaves every enclosing try: their finally blocks run first.
                ReturnThrough(r.Value is null ? IntPtr.Zero : _f.Hnir.ReturnsByRef ? PlaceAddress(r.Value) : Expression(r.Value));
                break;
            case Free free when TypeOf(free.Instance) is InterfaceType i && _interfaceDefs.TryGetValue(i.Name, out var counted) && counted.Counted:
            {
                // A counted interface may refer to an array, which its count frees: Free destroys class objects only (NC-002).
                var reference = Expression(free.Instance);
                FreeByRole(free, LLVMBuildSelect(_builder, LLVMBuildIsNull(_builder, CountedObject(_builder, reference), ""),
                    LLVMBuildExtractValue(_builder, reference, 0, ""), LLVMConstNull(_ptr), ""));
                break;
            }
            case Free free when TypeOf(free.Instance) is ObjectType:
            {
                // An object slot's value, which the lifetime lowering hands over owned (TO-DO "Native C#: Object.Free of a Pascal Object Held
                // as object or a Type Parameter"): a counted one (a string, an array, a box, a delegate, a counted class's object) released,
                // as its count frees it (CountedTarget's rule); a class object freed by its root's Free role, tested against each root that
                // names one, or by HNIR's own Free (FreeByRole); null nothing.
                EnsureRuntime();
                var value = Expression(free.Instance);
                var release = NewBlock("free.object.counted");
                var destroy = NewBlock("free.object.class");
                var done = NewBlock("free.object.done");
                LLVMBuildCondBr(_builder, CountedTarget(value), release, destroy);
                MoveTo(release);
                foreach (var (runtime, arguments) in Counting(_builder, value, HType.Object, retain: false)) EmitCall(runtime.Type, runtime.Function, arguments, mayThrow: false);
                LLVMBuildBr(_builder, done);
                MoveTo(destroy);
                FreeByRole(free, value);
                LLVMBuildBr(_builder, done);
                MoveTo(done);
                break;
            }
            case Free free:
                FreeByRole(free, ObjectOf(free.Instance));
                break;
            case EndInstance ended:
                EndObject(Expression(ended.Instance));
                break;
            case Throw t:
            {
                var thrown = Expression(t.Exception);
                // With BackendOptions.Trace, where each exception is thrown: native exceptions carry no stack trace (TO-DO "M6: The Binder Natively").
                if (_trace) TraceWrite($"throw in {_where}");
                Raise(thrown);
                break;
            }
            case FailFast ff:
            {
                // The process ends where it stands (FailFastArguments): no filter, catch or finally runs, and the process ends
                // with .NET's fail-fast code. What follows is unreachable.
                // A constant message is written to the standard error first, as .NET's Environment.FailFast writes it (a pruned
                // function's stub names itself so; TO-DO "M6: The Binder Natively").
                if (ff.Message is Const { Value: string constantMessage }) TraceWrite("Process terminated. " + constantMessage);
                else if (ff.Message is not null) Expression(ff.Message);
                EmitFailFastTermination();
                AfterRaise();
                MoveTo(NewBlock("after.failfast"));
                break;
            }
            case Rethrow:
                // Raise again with the same object: identity is kept, the original throw site is not (spike finding).
                Raise(LLVMBuildLoad2(_builder, _ptr, _f.CatchObjectSlots.Peek(), ""));
                break;
            case Try t:
                LowerTry(t);
                break;
            case StoreUncounted su:
                Refuse("an uncounted store reaches the backend only after the lifetime lowering", su.Span);
                break;
            default:
                Refuse($"the statement {s.GetType().Name}", s.Span);
                break;
        }
    }

    IntPtr LabelBlock(string name) =>
        _f.LabelBlocks.TryGetValue((name, _f.Funclet), out var block) ? block : _f.LabelBlocks[(name, _f.Funclet)] = NewBlock("label." + name);

    /// <summary>
    /// How many asynchronous regions are open at each label (FunctionState.Regions): a region's body is inside its region, and
    /// inside its catch's too where it has a finally and catches (TryFinally), its catches inside the finally's region only.
    /// </summary>
    static void LabelRegions(Stmt s, int depth, HashSet<Try> regions, Dictionary<string, int> into)
    {
        switch (s)
        {
            case Label l: into[l.Name] = depth; break;
            case Block b: foreach (var inner in b.Statements) LabelRegions(inner, depth, regions, into); break;
            case If i: LabelRegions(i.Then, depth, regions, into); if (i.Else is not null) LabelRegions(i.Else, depth, regions, into); break;
            case While w: LabelRegions(w.Body, depth, regions, into); if (w.Step is not null) LabelRegions(w.Step, depth, regions, into); break;
            case BreakableBlock bb: LabelRegions(bb.Body, depth, regions, into); break;
            case Try t:
                var region = regions.Contains(t) ? 1 : 0;
                var body = depth + region * (t.Finally is not null && !t.Catches.IsEmpty ? 2 : 1);
                LabelRegions(t.Body, body, regions, into);
                foreach (var c in t.Catches) LabelRegions(c.Body, depth + (t.Finally is not null ? region : 0), regions, into);
                if (t.Finally is not null) LabelRegions(t.Finally, depth, regions, into);
                break;
        }
    }

    /// <summary>How many finally blocks are open at each label: a try's body and catches are inside its finally's protection.</summary>
    static void LabelDepths(Stmt s, int depth, Dictionary<string, int> into)
    {
        switch (s)
        {
            case Label l: into[l.Name] = depth; break;
            case Block b: foreach (var inner in b.Statements) LabelDepths(inner, depth, into); break;
            case If i: LabelDepths(i.Then, depth, into); if (i.Else is not null) LabelDepths(i.Else, depth, into); break;
            case While w: LabelDepths(w.Body, depth, into); if (w.Step is not null) LabelDepths(w.Step, depth, into); break;
            case BreakableBlock bb: LabelDepths(bb.Body, depth, into); break;
            case Try t:
                var inside = t.Finally is null ? depth : depth + 1;
                LabelDepths(t.Body, inside, into);
                foreach (var c in t.Catches) LabelDepths(c.Body, inside, into);
                if (t.Finally is not null) LabelDepths(t.Finally, depth, into);
                break;
        }
    }

    /// <summary>
    /// Returns the value (zero: none) through the finally blocks enclosing the current point (Leave), to the function's
    /// return block, the value waiting in its slot; or, where none is open or in a cleanup funclet, at once after them.
    /// </summary>
    void ReturnThrough(IntPtr value)
    {
        if (_f.Finallies.Count == 0 || _f.Funclet != IntPtr.Zero)
        {
            // The asynchronous regions it leaves end first (EndRegions), but in a cleanup funclet, which none is in.
            if (_f.Funclet == IntPtr.Zero) EndRegions(0, 0);
            RunFinallies(0);
            if (_f.ItaniumFrameNode != IntPtr.Zero) PopItaniumFrameNode();
            if (value == IntPtr.Zero) LLVMBuildRetVoid(_builder);
            else LLVMBuildRet(_builder, value);
            return;
        }
        if (_f.ReturnBlock == IntPtr.Zero)
        {
            if (value != IntPtr.Zero)
            {
                // The slot at the start of the entry block, which may have no instruction yet (EntryAlloca).
                var entry = LLVMCreateBuilderInContext(context);
                var first = LLVMGetFirstInstruction(LLVMGetEntryBasicBlock(_f.Function));
                if (first == IntPtr.Zero) LLVMPositionBuilderAtEnd(entry, LLVMGetEntryBasicBlock(_f.Function));
                else LLVMPositionBuilderBefore(entry, first);
                _f.ReturnSlot = LLVMBuildAlloca(entry, LLVMGetReturnType(LLVMGlobalGetValueType(_f.Function)), "result");
                LLVMDisposeBuilder(entry);
            }
            var at = LLVMGetInsertBlock(_builder);
            _f.ReturnBlock = NewBlock("return");
            MoveTo(_f.ReturnBlock);
            // After the finally blocks, at the function's last line (Debug.cs).
            var before = _f.Debug is not null ? DebugAtEnd() : IntPtr.Zero;
            if (_f.ItaniumFrameNode != IntPtr.Zero) PopItaniumFrameNode();
            if (value == IntPtr.Zero) LLVMBuildRetVoid(_builder);
            else LLVMBuildRet(_builder, LLVMBuildLoad2(_builder, LLVMGetReturnType(LLVMGlobalGetValueType(_f.Function)), _f.ReturnSlot, ""));
            if (_f.Debug is not null) LLVMSetCurrentDebugLocation2(_builder, before);
            MoveTo(at);
        }
        if (value != IntPtr.Zero) LLVMBuildStore(_builder, value, _f.ReturnSlot);
        Leave(0, 0, _f.ReturnBlock);
    }
}
