// The lowering's exceptions (Lowering.cs): leaving through finally, try, catch, filters, outlined finally and raising.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// Goes to <paramref name="destination"/>, leaving the try blocks open down to <paramref name="depth"/>: their finally
    /// blocks run first, innermost first. The blocks that run a finally block on the way to a destination are made once,
    /// where the first exit takes them (Through), and every other exit to it branches there: a function's exits do not
    /// each copy the finally blocks they leave, which made an async method's MoveNext, whose every suspension returns
    /// through the finally that releases its slots, grow as its awaits times its slots, and LLVM's block placement and
    /// tail merging slower still (TO-DO "Backend: A Large Async Method's Code Generation Time"). In a cleanup funclet, which
    /// a branch cannot leave, they are copied. The asynchronous regions it leaves end on the way, each before the finally of
    /// the try it is in runs, and those inside the destination's <paramref name="regions"/> last (EndRegions).
    /// </summary>
    void Leave(int depth, int regions, IntPtr destination)
    {
        if (_f.Finallies.Count > depth && _f.Funclet == IntPtr.Zero)
        {
            EndRegions(_f.OpenRegions.Count, _f.Finallies.Count - 1);
            destination = Through(_f.Finallies.Count - 1, depth, regions, destination);
        }
        else
        {
            if (_f.Funclet == IntPtr.Zero) EndRegions(regions, int.MaxValue);
            RunFinallies(depth);
        }
        LLVMBuildBr(_builder, destination);
    }

    /// <summary>
    /// The block that runs the finally block open at <paramref name="k"/>, then those outside it down to depth, then goes to the
    /// destination (Leave), which <paramref name="regions"/> asynchronous regions are open at. Every exit that goes to it has ended
    /// the regions begun inside the finally's try; it ends those begun inside the next finally's before going on.
    /// </summary>
    IntPtr Through(int k, int depth, int regions, IntPtr destination)
    {
        var (body, unwind, funclet, exits) = _f.Finallies[k];
        if (exits.TryGetValue(destination, out var through)) return through;
        var next = k > depth ? Through(k - 1, depth, regions, destination) : destination;
        through = exits[destination] = NewBlock("finally.exit");
        var saved = (Block: LLVMGetInsertBlock(_builder), _f.Unwind, _f.Funclet, Finallies: _f.Finallies.ToList(), Regions: _f.OpenRegions.ToList());
        // The finally runs in the context of its try, as RunFinallies runs it, in the regions around the try.
        MoveTo(through);
        _f.Unwind = unwind;
        _f.Funclet = funclet;
        _f.Finallies.RemoveRange(k, _f.Finallies.Count - k);
        _f.OpenRegions.RemoveAll(region => region.Finallies > k);
        Statement(body);
        if (!Terminated())
        {
            if (k > depth) EndRegions(_f.OpenRegions.Count, k - 1);
            else EndRegions(regions, int.MaxValue);
            LLVMBuildBr(_builder, next);
        }
        _f.Unwind = saved.Unwind;
        _f.Funclet = saved.Funclet;
        _f.Finallies.Clear();
        _f.Finallies.AddRange(saved.Finallies);
        _f.OpenRegions.Clear();
        _f.OpenRegions.AddRange(saved.Regions);
        MoveTo(saved.Block);
        return through;
    }

    // ----- Asynchronous regions (Documents/architecture/access-violation-v1-draft.md, section 5.4) -----

    /// <summary>
    /// Whether the image converts a fault into its module's failures: its module declares exceptions.faults and names a class for
    /// NullReference or AccessViolation (the draft's 5.2). Only then are a function's try statements asynchronous regions.
    /// </summary>
    bool FaultsConvert => _faultsConvert ??= module.Capabilities.Contains(Capabilities.ExceptionFaults)
        && (module.Failures.ContainsKey(Failure.NullReference) || module.Failures.ContainsKey(Failure.AccessViolation));

    bool? _faultsConvert;

    /// <summary>
    /// The try statements of a function's body that are asynchronous regions (FunctionState.Regions; the draft's 5.4), where faults
    /// convert: a try whose body may fault (MayFault) and that a clause of which may take a converted fault (CatchesFault), or that
    /// has a finally other than the lifetime lowering's releases (OnlyReleases), or that is inside a region, its clauses and finally
    /// block included. The statements of sequence expressions are walked as AllStatements walks them.
    /// </summary>
    void MarkRegions(Stmt s, bool inside, HashSet<Try> into)
    {
        var waiting = new Stack<(Stmt, bool)>();
        var inner = new List<Stmt>();
        var pending = new List<object>();
        waiting.Push((s, inside));
        while (waiting.Count > 0)
        {
            var (statement, within) = waiting.Pop();
            inner.Clear();
            switch (statement)
            {
                case Block b: inner.AddRange(b.Statements); break;
                case If i: inner.Add(i.Then); if (i.Else is not null) inner.Add(i.Else); break;
                case While w: inner.Add(w.Body); if (w.Step is not null) inner.Add(w.Step); break;
                case BreakableBlock bb: inner.Add(bb.Body); break;
                case Try t:
                    if (MayFault(t.Body) && (within || CatchesFault(t.Catches) || t.Finally is { } fin && !OnlyReleases(fin)))
                    {
                        into.Add(t);
                        within = true;
                    }
                    inner.Add(t.Body);
                    foreach (var c in t.Catches) inner.Add(c.Body);
                    if (t.Finally is not null) inner.Add(t.Finally);
                    break;
            }
            if (statement is not (Block or BreakableBlock)) SequencedStatements(statement, inner, pending);
            foreach (var nested in inner) waiting.Push((nested, within));
        }
    }

    /// <summary>
    /// Whether a try's body may fault: whether it holds anything but control, assignments and arithmetic of the function's own
    /// variables (a call, a memory access, a by-reference variable's place). A body that cannot is no region, at no cost.
    /// </summary>
    static bool MayFault(Block body)
    {
        var pending = new List<object> { body };
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            switch (node)
            {
                case Block or ExprStmt or If or While or BreakableBlock or Label or Goto or Break or Continue or Return:
                case Const or Default or Binary or Unary or HConvert or Conditional or SizeOf or FieldOffset or BitCast:
                case SquareRoot or FusedMultiplyAdd or MultiplyHigh or LeadingZeroCount or MakeVector or VectorElement:
                    break;
                case Assign { Target: LocalRef or ParamRef }:
                case LocalRef or ParamRef:
                    break;
                default:
                    if (node is Stmt or Expr) return true;
                    break;
            }
            Nodes.AddChildren(node, pending);
        }
        return false;
    }

    /// <summary>
    /// Whether one of a try's clauses may take a converted fault (the draft's 5.4, first rule): it catches any object, or the module's
    /// class for NullReference or AccessViolation, or an ancestor of either.
    /// </summary>
    bool CatchesFault(ImmutableArray<Catch> catches)
    {
        foreach (var c in catches)
        {
            if (c.AnyObject) return true;
            foreach (var failure in (ReadOnlySpan<Failure>)[Failure.NullReference, Failure.AccessViolation])
                if (module.Failures.TryGetValue(failure, out var thrown) && _classes.ContainsKey(thrown.Class) && _classes.ContainsKey(c.ExceptionClass)
                    && IsSubclass(thrown.Class, c.ExceptionClass)) return true;
        }
        return false;
    }

    /// <summary>
    /// Begins an asynchronous region at the current point: llvm.seh.try.begin, invoked with its first pad as the unwind destination,
    /// from which LLVM numbers every block the region reaches with that pad's EH state (eh-asynch, ExactExceptionTables). A region
    /// inside one whose clause takes a converted fault takes it too.
    /// </summary>
    void BeginRegion(IntPtr[] pads, bool takesFault)
    {
        var inherited = _f.OpenRegions.Count > 0 && _f.OpenRegions[^1].Made.TakesFault;
        var first = NewBlock("region");
        LLVMBuildInvoke2(_builder, LLVMFunctionType(_void, [], 0, 0), Intrinsic("llvm.seh.try.begin", []), [], 0, first, pads[0], "");
        _f.StatePads.UnionWith(pads);
        MoveTo(first);
        var made = new RegionMade(first, pads, takesFault || inherited);
        _f.RegionsMade.Add(made);
        _f.OpenRegions.Add(new OpenRegion(_f.Finallies.Count, made));
    }

    /// <summary>Ends the innermost asynchronous region where its body ends: closed, and its try.end invoked where the body falls through.</summary>
    void EndRegion()
    {
        var open = _f.OpenRegions[^1];
        _f.OpenRegions.RemoveAt(_f.OpenRegions.Count - 1);
        if (!Terminated()) EndRegionHere(open.Made, _f.OpenRegions.Count);
    }

    /// <summary>
    /// The open asynchronous regions an exit leaves, ended where it is, innermost first: those after the first <paramref name="keep"/>,
    /// and those begun with more than <paramref name="finallies"/> finally blocks open. They stay open for the code after the exit.
    /// </summary>
    void EndRegions(int keep, int finallies)
    {
        for (int j = _f.OpenRegions.Count - 1; j >= 0 && (j >= keep || _f.OpenRegions[j].Finallies > finallies); j--)
            EndRegionHere(_f.OpenRegions[j].Made, j);
    }

    /// <summary>
    /// llvm.seh.try.end for each of a region's pads, innermost first, then for the pads around it out to the first of the region that
    /// encloses it (the <paramref name="enclosing"/>th open region's, the one before it), or to none. LLVM takes a try.end to the parent
    /// of the state its block is in, and the clauses of a catch are a chain of catchswitches, each a state whose parent is the next
    /// clause's: a region of n clauses ends after n of them. The parent of the last is the try around the region's, which, where it
    /// is no region, is a state that only invokes are in: LLVM would put the code after the region in it, and an invoke there of another
    /// state, a call inside a try that follows, in a range of that state's that encloses the call's and comes before it in the scope
    /// table, so that its handlers ran first (NativeExecution's `array-resize-in-place` at `-O0`: a collection initializer's region,
    /// then a catch's call, whose exception ran the function's releases before the catch took it). The code after the region is in
    /// the enclosing region's state, or in none, as EndStates leaves a catch's body.
    /// </summary>
    void EndRegionHere(RegionMade made, int enclosing)
    {
        foreach (var pad in made.Pads) made.Ends.Add(TryEnd(pad));
        var target = enclosing > 0 ? _f.OpenRegions[enclosing - 1].Made.Pads[0] : IntPtr.Zero;
        for (var pad = _f.PadParents.GetValueOrDefault(made.Pads[^1]); pad != target && pad != IntPtr.Zero; pad = _f.PadParents.GetValueOrDefault(pad)) TryEnd(pad);
    }

    /// <summary>
    /// llvm.seh.try.end, invoked with <paramref name="pad"/>, whose state it ends, as the unwind destination; the builder after it.
    /// The pad's cleanup, if it is one, is kept (StatePads, TryFinally): LLVM takes a try.end to the parent of the state its block is
    /// in, whatever pad it names, and its SimplifyCFG removes a cleanup it finds empty, its invokes then unwinding to the cleanup's own
    /// destination. The try.end of that state then ended its parent's instead, and the last of a chain the state before none: LLVM
    /// 23.1.4 read the parent of state -1 outside its unwind map and crashed in the X86 Assembly Printer (FrontendContract's Pascal
    /// `DerivedDestructors` at `-O2`, joined with a C# library: a try with an empty finally inside another try's region).
    /// </summary>
    IntPtr TryEnd(IntPtr pad)
    {
        var next = NewBlock("region.end");
        var end = LLVMBuildInvoke2(_builder, LLVMFunctionType(_void, [], 0, 0), Intrinsic("llvm.seh.try.end", []), [], 0, next, pad, "");
        _f.StatePads.Add(pad);
        MoveTo(next);
        return end;
    }

    /// <summary>
    /// At the start of a catch's body: the EH states that LLVM gives it, from <paramref name="from"/> (the pad its catchswitch unwinds to)
    /// out, ended down to the innermost open region's, or to none. With exact tables (ExactExceptionTables) LLVM puts a catch's body in
    /// the state its catchswitch unwinds to, so the body of a clause but the last was in the next clause's state: what it raised by a
    /// call that is no invoke (one with no handler around the try), or a fault in it, went to its sibling clauses; and outside every
    /// region, a fault in a catch's body would run the cleanups around the try with their slots as the last call left them.
    /// </summary>
    void EndStates(IntPtr from)
    {
        var target = _f.OpenRegions.Count > 0 ? _f.OpenRegions[^1].Made.Pads[0] : IntPtr.Zero;
        for (var pad = from; pad != target && pad != IntPtr.Zero; pad = _f.PadParents.GetValueOrDefault(pad)) TryEnd(pad);
    }

    /// <summary>
    /// The loads and stores of each asynchronous region of the current function made volatile (the draft's 5.4, items 2 and 3), and
    /// the function given null_pointer_is_valid (item 6): in a region whose clause takes a converted fault, or that is inside one,
    /// every load and store; in one that a finally makes, those of the slots that the function's finally blocks read. A region's
    /// blocks are those its first block reaches, its own exits and pads excluded: its nested regions', the clauses' and finally
    /// blocks' of its tries, and those of the finally blocks an exit runs through. Each call there is marked a region's
    /// (RegionCallKind), for KeepStatesApart.
    /// </summary>
    void MakeRegionsVolatile()
    {
        if (_f.RegionsMade.Count == 0) return;
        LLVMAddAttributeAtIndex(_f.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("null_pointer_is_valid"), 0));
        HashSet<IntPtr>? read = null;
        var visited = new HashSet<IntPtr>();
        var pending = new Stack<IntPtr>();
        var regionCall = LLVMMetadataAsValue(context, LLVMMDNodeInContext2(context, [], 0));
        foreach (var made in _f.RegionsMade)
        {
            if (!made.TakesFault) read ??= SlotsFinallyBlocksRead();
            visited.Clear();
            pending.Push(made.First);
            while (pending.Count > 0)
            {
                var block = pending.Pop();
                if (!visited.Add(block)) continue;
                for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                {
                    var opcode = LLVMGetInstructionOpcode(instruction);
                    if (opcode is CallOpcode or InvokeOpcode) LLVMSetMetadata(instruction, RegionCallKind, regionCall);
                    if (opcode != LoadOpcode && opcode != StoreOpcode) continue;
                    if (made.TakesFault || read!.Contains(BaseOf(LLVMGetOperand(instruction, opcode == LoadOpcode ? 0u : 1u)))) LLVMSetVolatile(instruction, 1);
                }
                var terminator = LLVMGetBasicBlockTerminator(block);
                if (terminator == IntPtr.Zero || made.Ends.Contains(terminator)) continue;
                for (uint s = 0, n = LLVMGetNumSuccessors(terminator); s < n; s++)
                    if (LLVMGetSuccessor(terminator, s) is var successor && Array.IndexOf(made.Pads, successor) < 0) pending.Push(successor);
            }
        }
    }

    /// <summary>The slots of the variables that the current function's finally blocks read (MakeRegionsVolatile).</summary>
    HashSet<IntPtr> SlotsFinallyBlocksRead()
    {
        var read = new HashSet<IntPtr>();
        foreach (var statement in AllStatements(_f.Hnir.Body))
        {
            if (statement is not Try { Finally: { } fin }) continue;
            var pending = new List<object> { fin };
            while (pending.Count > 0)
            {
                var node = pending[^1];
                pending.RemoveAt(pending.Count - 1);
                var name = node switch { LocalRef local => local.Name, ParamRef parameter => parameter.Name, _ => null };
                if (name is not null && _f.Variables.TryGetValue(name, out var variable)) read.Add(variable.Slot);
                Nodes.AddChildren(node, pending);
            }
        }
        return read;
    }

    /// <summary>The address an address is an element or field of, through getelementptr instructions.</summary>
    static IntPtr BaseOf(IntPtr address)
    {
        while (LLVMGetInstructionOpcode(address) == GetElementPtrOpcode) address = LLVMGetOperand(address, 0);
        return address;
    }

    /// <summary>LLVMOpcode: Load 27, Store 28 (LLVM 23.1.4's llvm-c/Core.h; GetElementPtrOpcode, 29, in Images.cs).</summary>
    const int LoadOpcode = 27, StoreOpcode = 28;

    /// <summary>LLVMOpcode: Alloca 26, PHI 44, VAArg 49, AtomicCmpXchg 56, AtomicRMW 57, CatchSwitch 65 (LLVM 23.1.4's llvm-c/Core.h).</summary>
    const int AllocaOpcode = 26, PhiOpcode = 44, VaArgOpcode = 49, AtomicCompareExchangeOpcode = 56, AtomicReadModifyWriteOpcode = 57, CatchSwitchOpcode = 65;

    /// <summary>The kind of the metadata that marks a call inside an asynchronous region (MakeRegionsVolatile, KeepStatesApart).</summary>
    uint RegionCallKind => _regionCallKind ??= LLVMGetMDKindIDInContext(context, "nc.region.call", 14);

    uint? _regionCallKind;

    /// <summary>
    /// Keeps the EH states that LLVM gives each block, under exact tables (ExactExceptionTables), those of the invokes in it, across
    /// inlining. Where a block's state is another than the state of an invoke in it, LLVM 23.1.4's scope table has the block's range,
    /// which encloses the invoke's, before the invoke's, so that the handlers of the block's state run first for what the call raises:
    /// a catch around it takes an exception that a try inside it would have, and a finally around it runs before the catch inside it
    /// takes the exception, then again as the function ends (NativeExecution's `exception-replacing` at `-O2`, a filter's call of a
    /// routine with a cleanup of its own inlined into the filter's region: the routine's releases did not run). The lowering keeps
    /// the two together in a function's own code: every try inside an asynchronous region is one, and a catch's body and the code
    /// after a region are in the state of the enclosing region or in none (EndStates, EndRegionHere). The optimizer's inlining would
    /// not keep them, so it is kept from what would not:
    /// 1. A function that changes the state of the code after it (a catch, whose body LLVM puts in the state its catchswitch unwinds to,
    ///    or a try.begin or try.end) is not inlined: inlined at an invoke, the states it ends out to none end at the invoke's instead,
    ///    in which LLVM would then put the caller's code after the call.
    /// 2. A call inside an asynchronous region (marked by MakeRegionsVolatile) of a function with handlers of its own, or that calls
    ///    one, or that calls through a pointer, or a call through a pointer itself, is not inlined there: the callee's invokes would
    ///    be in blocks of the region's state. Other calls are, and the region covers their code (the draft's 5.4).
    /// </summary>
    void KeepStatesApart()
    {
        var noinline = LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0);
        var handles = new HashSet<IntPtr>();
        var callers = new Dictionary<IntPtr, List<IntPtr>>();
        var regionCalls = new List<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
        {
            if (LLVMIsDeclaration(f) != 0) continue;
            bool changesStates = false, ownHandlers = LLVMHasPersonalityFn(f) != 0;
            for (var block = LLVMGetFirstBasicBlock(f); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
                for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
                {
                    var opcode = LLVMGetInstructionOpcode(instruction);
                    if (opcode == CatchSwitchOpcode) changesStates = true;
                    if (opcode is not (CallOpcode or InvokeOpcode)) continue;
                    if (LLVMGetMetadata(instruction, RegionCallKind) != IntPtr.Zero) regionCalls.Add(instruction);
                    var callee = LLVMGetOperand(instruction, (uint)LLVMGetNumOperands(instruction) - 1);
                    if (LLVMIsAFunction(callee) == IntPtr.Zero) ownHandlers = true;
                    else if (NameOf(callee) is "llvm.seh.try.begin" or "llvm.seh.try.end") changesStates = true;
                    else if (LLVMIsDeclaration(callee) == 0)
                    {
                        if (!callers.TryGetValue(callee, out var list)) callers[callee] = list = [];
                        list.Add(f);
                    }
                }
            if (changesStates) LLVMAddAttributeAtIndex(f, unchecked((uint)-1), noinline);
            if (ownHandlers) handles.Add(f);
        }
        // A function handles exceptions where it has handlers of its own, calls through a pointer, or calls one that does.
        var pending = new Stack<IntPtr>(handles);
        while (pending.Count > 0)
            if (callers.TryGetValue(pending.Pop(), out var list))
                foreach (var caller in list)
                    if (handles.Add(caller)) pending.Push(caller);
        foreach (var call in regionCalls)
        {
            var callee = LLVMGetOperand(call, (uint)LLVMGetNumOperands(call) - 1);
            if (LLVMIsAFunction(callee) == IntPtr.Zero || handles.Contains(callee)) LLVMAddCallSiteAttribute(call, unchecked((uint)-1), noinline);
        }
    }

    /// <summary>
    /// After optimization (Backend.Run): the asynchronous regions of each function whose own code, its handlers' left out, holds
    /// nothing that may fault any more, dropped, each try.begin and try.end a branch to where it went on, so that the handlers only
    /// they reached go too, and with them what only those handlers call. That code may fault where it loads or stores other than
    /// at a slot of its frame or a global variable (OwnPlace), or calls anything but an intrinsic that touches no memory
    /// (FaultlessIntrinsic); where it may, its regions stay, all of them. LLVM keeps a region's handler, since under the asynchronous
    /// personality it makes no invoke a call, of a function that cannot raise or of try.begin: the guard around a program's start
    /// ($start, Lowering.Entry.cs' Guard), its entry point and initializers inlined into it, would otherwise keep the module's
    /// unhandled-exception handler, and with it the console and the conversion of faults, in a program that returns 42.
    /// </summary>
    /// <returns>Whether a region was dropped, and so the module wants its unreachable blocks and unused functions removed.</returns>
    public static bool DropFaultlessRegions(IntPtr llvmModule)
    {
        var builder = IntPtr.Zero;
        var dropped = false;
        var marks = new List<IntPtr>();
        var invokes = new List<IntPtr>();
        var faultlessCallees = new Dictionary<IntPtr, bool>();
        var visiting = new HashSet<IntPtr>();
        try
        {
            for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            {
                if (LLVMIsDeclaration(f) != 0 || LLVMHasPersonalityFn(f) == 0) continue;
                marks.Clear();
                invokes.Clear();
                if (!FaultlessOutsideHandlers(f, marks, invokes, faultlessCallees, visiting)) continue;
                foreach (var mark in marks)
                {
                    if (builder == IntPtr.Zero) builder = LLVMCreateBuilderInContext(LLVMGetModuleContext(llvmModule));
                    LLVMPositionBuilderBefore(builder, mark);
                    LLVMBuildBr(builder, LLVMGetNormalDest(mark));
                    LLVMInstructionEraseFromParent(mark);
                    dropped = true;
                }
                foreach (var invoke in invokes)
                {
                    if (builder == IntPtr.Zero) builder = LLVMCreateBuilderInContext(LLVMGetModuleContext(llvmModule));
                    var callee = LLVMGetOperand(invoke, (uint)LLVMGetNumOperands(invoke) - 1);
                    var fnType = LLVMGlobalGetValueType(callee);
                    var argCount = LLVMCountParams(callee);
                    var args = new IntPtr[argCount];
                    for (uint i = 0; i < argCount; i++) args[i] = LLVMGetOperand(invoke, i);
                    LLVMPositionBuilderBefore(builder, invoke);
                    var call = LLVMBuildCall2(builder, fnType, callee, args, argCount, "");
                    LLVMSetInstructionCallConv(call, LLVMGetFunctionCallConv(callee));
                    if (LLVMGetTypeKind(LLVMGetReturnType(fnType)) != VoidKind) LLVMReplaceAllUsesWith(invoke, call);
                    LLVMBuildBr(builder, LLVMGetNormalDest(invoke));
                    LLVMInstructionEraseFromParent(invoke);
                    dropped = true;
                }
            }
        }
        finally
        {
            if (builder != IntPtr.Zero) LLVMDisposeBuilder(builder);
        }
        return dropped;
    }

    /// <summary>
    /// Whether nothing of a function's code outside its handlers may fault (DropFaultlessRegions): the blocks its entry reaches but
    /// by an unwind edge. Its regions' try.begin and try.end invokes go into <paramref name="marks"/>, and invokes of defined
    /// faultless functions (such as an initializer kept noinline by KeepStatesApart whose body optimized to constant stores) go into
    /// <paramref name="invokes"/>; if an unwind destination begins with a phi, which a branch in its place would leave naming a
    /// block that no longer goes there, the function is no such function.
    /// </summary>
    static bool FaultlessOutsideHandlers(IntPtr function, List<IntPtr> marks, List<IntPtr> invokes,
        Dictionary<IntPtr, bool> faultlessCallees, HashSet<IntPtr> visiting)
    {
        var visited = new HashSet<IntPtr>();
        var pending = new Stack<IntPtr>();
        pending.Push(LLVMGetEntryBasicBlock(function));
        while (pending.Count > 0)
        {
            var block = pending.Pop();
            if (!visited.Add(block)) continue;
            for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
            {
                var opcode = LLVMGetInstructionOpcode(instruction);
                switch (opcode)
                {
                    case LoadOpcode when !OwnPlace(LLVMGetOperand(instruction, 0)):
                    case StoreOpcode when !OwnPlace(LLVMGetOperand(instruction, 1)):
                    case VaArgOpcode or AtomicCompareExchangeOpcode or AtomicReadModifyWriteOpcode:
                        return false;
                    case CallOpcode or InvokeOpcode:
                        var callee = LLVMGetOperand(instruction, (uint)LLVMGetNumOperands(instruction) - 1);
                        var name = NameOf(callee);
                        if (opcode == InvokeOpcode && name is "llvm.seh.try.begin" or "llvm.seh.try.end")
                        {
                            if (LLVMGetInstructionOpcode(LLVMGetFirstInstruction(LLVMGetUnwindDest(instruction))) == PhiOpcode) return false;
                            marks.Add(instruction);
                        }
                        else if (FaultlessIntrinsic(callee, name))
                        {
                            if (opcode == InvokeOpcode) return false;
                        }
                        else if (FaultlessCallee(callee, faultlessCallees, visiting))
                        {
                            if (opcode == InvokeOpcode)
                            {
                                var argCount = LLVMCountParams(callee);
                                if (LLVMGetInstructionOpcode(LLVMGetFirstInstruction(LLVMGetUnwindDest(instruction))) == PhiOpcode
                                    || (uint)LLVMGetNumOperands(instruction) != argCount + 3) return false;
                                for (uint p = 1; p <= argCount; p++)
                                    if (LLVMGetAttributeCountAtIndex(callee, p) != 0) return false;
                                invokes.Add(instruction);
                            }
                        }
                        else return false;
                        break;
                }
            }
            var terminator = LLVMGetBasicBlockTerminator(block);
            if (terminator == IntPtr.Zero) continue;
            if (LLVMGetInstructionOpcode(terminator) == InvokeOpcode) pending.Push(LLVMGetNormalDest(terminator));
            else for (uint s = 0, n = LLVMGetNumSuccessors(terminator); s < n; s++) pending.Push(LLVMGetSuccessor(terminator, s));
        }
        return true;
    }

    /// <summary>
    /// Whether a defined function without a personality can neither fault nor raise after optimization (FaultlessOutsideHandlers):
    /// only accesses to its own frame or globals and calls to faultless intrinsics or non-recursive faultless defined functions.
    /// </summary>
    static bool FaultlessCallee(IntPtr callee, Dictionary<IntPtr, bool> cache, HashSet<IntPtr> visiting)
    {
        if (cache.TryGetValue(callee, out var cached)) return cached;
        if (LLVMIsAFunction(callee) == IntPtr.Zero || LLVMIsDeclaration(callee) != 0 || LLVMHasPersonalityFn(callee) != 0) return false;
        if (!visiting.Add(callee)) return false;
        var ok = true;
        for (var block = LLVMGetFirstBasicBlock(callee); block != IntPtr.Zero && ok; block = LLVMGetNextBasicBlock(block))
            for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero && ok; instruction = LLVMGetNextInstruction(instruction))
            {
                var opcode = LLVMGetInstructionOpcode(instruction);
                switch (opcode)
                {
                    case LoadOpcode when !OwnPlace(LLVMGetOperand(instruction, 0)):
                    case StoreOpcode when !OwnPlace(LLVMGetOperand(instruction, 1)):
                    case VaArgOpcode or AtomicCompareExchangeOpcode or AtomicReadModifyWriteOpcode or InvokeOpcode:
                        ok = false;
                        break;
                    case CallOpcode:
                        var sub = LLVMGetOperand(instruction, (uint)LLVMGetNumOperands(instruction) - 1);
                        if (!FaultlessIntrinsic(sub, NameOf(sub)) && !FaultlessCallee(sub, cache, visiting)) ok = false;
                        break;
                }
            }
        visiting.Remove(callee);
        return cache[callee] = ok;
    }

    /// <summary>
    /// Whether an address is a slot of the function's frame or a global variable, or a field or element of one at constant indices:
    /// a place no load or store faults at (FaultlessOutsideHandlers).
    /// </summary>
    static bool OwnPlace(IntPtr address)
    {
        while (LLVMGetInstructionOpcode(address) == GetElementPtrOpcode || LLVMIsAConstantExpr(address) != IntPtr.Zero && LLVMGetConstOpcode(address) == GetElementPtrOpcode)
        {
            for (uint i = 1, n = (uint)LLVMGetNumOperands(address); i < n; i++)
                if (LLVMIsAConstantInt(LLVMGetOperand(address, i)) == IntPtr.Zero) return false;
            address = LLVMGetOperand(address, 0);
        }
        return LLVMGetInstructionOpcode(address) == AllocaOpcode || LLVMIsAGlobalVariable(address) != IntPtr.Zero;
    }

    /// <summary>
    /// Whether a call of <paramref name="callee"/> cannot fault (FaultlessOutsideHandlers): an intrinsic whose declaration says it
    /// touches no memory (memory(none)), or one that touches the frame only, or nothing a program addresses (FaultlessIntrinsics).
    /// </summary>
    static bool FaultlessIntrinsic(IntPtr callee, string name)
    {
        if (!name.StartsWith("llvm.", StringComparison.Ordinal)) return false;
        if (LLVMGetEnumAttributeAtIndex(callee, unchecked((uint)-1), EnumKind("memory")) is var memory && memory != IntPtr.Zero && LLVMGetEnumAttributeValue(memory) == 0)
            return true;
        foreach (var prefix in FaultlessIntrinsics)
            if (name.StartsWith(prefix, StringComparison.Ordinal)) return true;
        return false;
    }

    /// <summary>The intrinsics, by their names' prefixes, that touch no memory a program addresses, whatever their declarations say.</summary>
    static readonly string[] FaultlessIntrinsics = ["llvm.seh.", "llvm.lifetime.", "llvm.localescape", "llvm.assume", "llvm.experimental.noalias.scope.decl",
        "llvm.stacksave", "llvm.stackrestore", "llvm.donothing", "llvm.sideeffect", "llvm.pseudoprobe", "llvm.fake.use", "llvm.invariant.", "llvm.prefetch"];

    /// <summary>Runs the finally blocks enclosing the current point, innermost first, down to <paramref name="depth"/>.</summary>
    void RunFinallies(int depth)
    {
        var saved = (_f.Unwind, _f.Funclet, Finallies: _f.Finallies.ToList());
        for (int k = saved.Finallies.Count - 1; k >= depth; k--)
        {
            // Each finally runs in the context of its try: an exception from it unwinds to the handlers outside.
            var (body, unwind, funclet, _) = saved.Finallies[k];
            _f.Unwind = unwind;
            _f.Funclet = funclet;
            _f.Finallies.RemoveRange(k, _f.Finallies.Count - k);
            Statement(body);
        }
        _f.Unwind = saved.Unwind;
        _f.Funclet = saved.Funclet;
        _f.Finallies.Clear();
        _f.Finallies.AddRange(saved.Finallies);
    }

    void LowerTry(Try t)
    {
        _hasTry = true;
        if (_isPosix)
        {
            if (t.Finally is { } macFin) TryFinallyItanium(t, macFin);
            else TryCatchItanium(t.Body, t.Catches);
            return;
        }
        if (_f.Funclet != IntPtr.Zero) { Refuse("a try inside a finally block", t.Span); return; }
        if (t.Finally is { } fin) TryFinally(t, fin);
        else TryCatch(t.Body, t.Catches, _f.Regions.Contains(t));
    }

    // ----- Itanium / DWARF exception lowering (macOS arm64 & x86_64) -----

    void PushItaniumFrameNode()
    {
        var head = ThreadLocalAddress(_builder, EhFrameHead);
        var prev = LLVMBuildLoad2(_builder, _ptr, head, "");
        var at = EmitCall(StackAvailable().Type, StackAvailable().Function, [], mayThrow: false);
        LLVMBuildStore(_builder, prev, _f.ItaniumFrameNode);
        LLVMBuildStore(_builder, _f.Function, At(_builder, _f.ItaniumFrameNode, 8));
        LLVMBuildStore(_builder, _f.ItaniumFrameEnv, At(_builder, _f.ItaniumFrameNode, 16));
        LLVMBuildStore(_builder, at, At(_builder, _f.ItaniumFrameNode, 24));
        LLVMBuildStore(_builder, _f.ItaniumFrameNode, head);
    }

    void PopItaniumFrameNode()
    {
        var head = ThreadLocalAddress(_builder, EhFrameHead);
        var prev = LLVMBuildLoad2(_builder, _ptr, _f.ItaniumFrameNode, "");
        LLVMBuildStore(_builder, prev, head);
    }

    void EmitItaniumResumeOrBranch(IntPtr outerDispatch)
    {
        if (outerDispatch != IntPtr.Zero)
        {
            LLVMBuildBr(_builder, outerDispatch);
            return;
        }
        if (_f.ItaniumFrameNode != IntPtr.Zero) PopItaniumFrameNode();
        var exn = LLVMBuildLoad2(_builder, _ptr, _f.ItaniumExnSlot, "");
        var sel = LLVMBuildLoad2(_builder, _i32, _f.ItaniumSelSlot, "");
        var agg = LLVMBuildInsertValue(_builder, LLVMBuildInsertValue(_builder, LLVMGetPoison(LandingPadType), exn, 0, ""), sel, 1, "");
        LLVMBuildResume(_builder, agg);
    }

    void TryFinallyItanium(Try t, Block fin)
    {
        var outerUnwind = _f.Unwind;
        var outerDispatch = _f.ItaniumOuterDispatch;
        var lpadBlock = NewBlock("finally.lpad");
        var dispatchBlock = NewBlock("finally.unwind");
        _f.Finallies.Add((fin, outerUnwind, IntPtr.Zero, []));
        _f.Unwind = lpadBlock;
        _f.ItaniumOuterDispatch = dispatchBlock;
        if (t.Catches.IsEmpty) Statement(t.Body);
        else TryCatchItanium(t.Body, t.Catches);
        _f.Unwind = outerUnwind;
        _f.ItaniumOuterDispatch = outerDispatch;
        _f.Finallies.RemoveAt(_f.Finallies.Count - 1);
        if (!Terminated()) Statement(fin);
        var continuation = LLVMGetInsertBlock(_builder);

        var lpadUsed = LLVMGetFirstUse(LLVMBasicBlockAsValue(lpadBlock)) != IntPtr.Zero;
        var dispatchUsed = LLVMGetFirstUse(LLVMBasicBlockAsValue(dispatchBlock)) != IntPtr.Zero;
        if (!lpadUsed && !dispatchUsed)
        {
            LLVMDeleteBasicBlock(lpadBlock);
            LLVMDeleteBasicBlock(dispatchBlock);
            MoveTo(continuation);
            return;
        }
        if (lpadUsed)
        {
            MoveTo(lpadBlock);
            var lp = LLVMBuildLandingPad(_builder, LandingPadType, IntPtr.Zero, (uint)_f.ItaniumClauses.Count, "lpad");
            LLVMSetCleanup(lp, 1);
            for (int i = _f.ItaniumClauses.Count - 1; i >= 0; i--) LLVMAddClause(lp, _f.ItaniumClauses[i]);
            LLVMBuildStore(_builder, LLVMBuildExtractValue(_builder, lp, 0, ""), _f.ItaniumExnSlot);
            LLVMBuildStore(_builder, LLVMBuildExtractValue(_builder, lp, 1, ""), _f.ItaniumSelSlot);
            LLVMBuildBr(_builder, dispatchBlock);
        }
        else LLVMDeleteBasicBlock(lpadBlock);

        MoveTo(dispatchBlock);
        // Save the outer unwinding exception/selector across `fin`: a `try` inside `fin` overwrites the
        // function's shared ItaniumExnSlot/ItaniumSelSlot when it catches its own exception.
        var savedExn = LLVMBuildLoad2(_builder, _ptr, _f.ItaniumExnSlot, "fin.exn");
        var savedSel = LLVMBuildLoad2(_builder, _i32, _f.ItaniumSelSlot, "fin.sel");
        if (OutlinedItanium(fin))
        {
            var outlined = OutlineFinallyItanium(fin);
            EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), outlined, [_f.ItaniumFrameEnv], mayThrow: true);
        }
        else Statement(fin);
        if (!Terminated())
        {
            LLVMBuildStore(_builder, savedExn, _f.ItaniumExnSlot);
            LLVMBuildStore(_builder, savedSel, _f.ItaniumSelSlot);
            EmitItaniumResumeOrBranch(outerDispatch);
        }
        MoveTo(continuation);
    }

    /// <summary>
    /// Whether an unwinding `finally` on Mach-O runs in a `noinline` outlined frame below the parent's SP so that
    /// any catch inside the `finally` (or inside a callee it calls, even at -O2) has a strictly smaller StackAvailable
    /// than the parent frame whose outer catch accepted the unwinding exception (ExceptionLifetime.Caught).
    /// </summary>
    static bool OutlinedItanium(Block fin) => ContainsTry(fin) || !OnlyReleases(fin);

    IntPtr OutlineFinallyItanium(Block fin)
    {
        var parent = _f;
        var parentBuilder = _builder;
        var root = parent.Root ?? parent;
        var name = $"{root.Name}$finally{root.OutlinedCount++}";
        var fn = LLVMAddFunction(llvmModule, name, LLVMFunctionType(_void, [_ptr], 1, 0));
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        LLVMAddAttributeAtIndex(fn, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var finStatements = AllStatements(fin);
        var finCatches = finStatements.OfType<Try>().SelectMany(t => t.Catches).ToList();
        var hasTry = finStatements.Any(s => s is Try);
        if (hasTry) LLVMSetPersonalityFn(fn, ItaniumPersonality().Function);
        _f = new FunctionState(fn, parent.Hnir) { Name = name, Root = root };
        _builder = LLVMCreateBuilderInContext(context);
        if (parent.Debug is { } parentDebug) OwnDebug(parentDebug, fn);
        try
        {
            MoveTo(NewBlock("entry"));
            var env = LLVMGetParam(fn, 0);
            _f.ItaniumFrameEnv = env;
            _f.ThrowArgument = LLVMBuildAlloca(_builder, _iptr, "raise.argument");
            if (hasTry)
            {
                _f.ItaniumExnSlot = LLVMBuildAlloca(_builder, _ptr, "eh.exn");
                _f.ItaniumSelSlot = LLVMBuildAlloca(_builder, _i32, "eh.sel");
            }
            IntPtr Recover(IntPtr slot) => LLVMBuildLoad2(_builder, _ptr,
                LLVMBuildGEP2(_builder, _ptr, env, [Bytes((ulong)root.EscapeIndex[slot])], 1, ""), "");
            foreach (var (variable, (slot, type)) in root.Variables) _f.Variables[variable] = (Recover(slot), type);
            foreach (var (c, slot) in root.CatchObjects) _f.CatchObjects[c] = Recover(slot);
            _f.ByRef.UnionWith(root.ByRef);
            if (parent.CatchObjectSlots.Count > 0)
            {
                var slots = parent.CatchObjectSlots.ToArray();
                for (int i = slots.Length - 1; i >= 0; i--)
                {
                    var match = parent.CatchObjects.FirstOrDefault(kv => kv.Value == slots[i]);
                    _f.CatchObjectSlots.Push(match.Key is not null ? _f.CatchObjects[match.Key] : slots[i]);
                }
            }
            if (finCatches.Any(c => c.Filter is not null))
            {
                _f.ItaniumFrameNode = LLVMBuildAlloca(_builder, LLVMArrayType2(_ptr, 4), "eh.frame");
                PushItaniumFrameNode();
            }
            LabelDepths(fin, 0, _f.LabelDepths);
            Statement(fin);
            if (!Terminated())
            {
                if (_f.ItaniumFrameNode != IntPtr.Zero) PopItaniumFrameNode();
                LLVMBuildRetVoid(_builder);
            }
            return fn;
        }
        finally
        {
            if (_f.Debug is { } debug) LLVMDIBuilderFinalizeSubprogram(debug.Builder, debug.Subprogram);
            LLVMDisposeBuilder(_builder);
            _builder = parentBuilder;
            _f = parent;
        }
    }

    void TryCatchItanium(Block body, ImmutableArray<Catch> catches)
    {
        var outerUnwind = _f.Unwind;
        var outerDispatch = _f.ItaniumOuterDispatch;
        var lpadBlock = NewBlock("catch.lpad");
        var dispatchBlock = NewBlock("catch.dispatch");
        var clauseInfos = new IntPtr[catches.Length];
        for (int i = 0; i < catches.Length; i++)
        {
            var c = catches[i];
            var descOrNull = c.AnyObject ? LLVMConstNull(_ptr) : _classes[c.ExceptionClass].Descriptor;
            var filterOrNull = c.Filter is not null ? EmitItaniumFilter(c) : LLVMConstNull(_ptr);
            clauseInfos[i] = EmitItaniumClause(descOrNull, filterOrNull);
        }

        // Push our clauses in reverse so iterating from top down preserves source order inside inner landingpads.
        var savedClauses = _f.ItaniumClauses.Count;
        for (int i = clauseInfos.Length - 1; i >= 0; i--) _f.ItaniumClauses.Add(clauseInfos[i]);
        _f.Unwind = lpadBlock;
        _f.ItaniumOuterDispatch = dispatchBlock;
        Statement(body);
        _f.Unwind = outerUnwind;
        _f.ItaniumOuterDispatch = outerDispatch;
        _f.ItaniumClauses.RemoveRange(savedClauses, _f.ItaniumClauses.Count - savedClauses);

        var end = NewBlock("try.end");
        if (!Terminated()) LLVMBuildBr(_builder, end);

        var lpadUsed = LLVMGetFirstUse(LLVMBasicBlockAsValue(lpadBlock)) != IntPtr.Zero;
        var dispatchUsed = LLVMGetFirstUse(LLVMBasicBlockAsValue(dispatchBlock)) != IntPtr.Zero;
        if (!lpadUsed && !dispatchUsed)
        {
            LLVMDeleteBasicBlock(lpadBlock);
            LLVMDeleteBasicBlock(dispatchBlock);
            MoveTo(end);
            return;
        }
        if (lpadUsed)
        {
            MoveTo(lpadBlock);
            var totalClauses = (uint)(clauseInfos.Length + _f.ItaniumClauses.Count);
            var lp = LLVMBuildLandingPad(_builder, LandingPadType, IntPtr.Zero, totalClauses, "lpad");
            if (outerDispatch != IntPtr.Zero) LLVMSetCleanup(lp, 1);
            foreach (var ci in clauseInfos) LLVMAddClause(lp, ci);
            for (int i = _f.ItaniumClauses.Count - 1; i >= 0; i--) LLVMAddClause(lp, _f.ItaniumClauses[i]);
            LLVMBuildStore(_builder, LLVMBuildExtractValue(_builder, lp, 0, ""), _f.ItaniumExnSlot);
            LLVMBuildStore(_builder, LLVMBuildExtractValue(_builder, lp, 1, ""), _f.ItaniumSelSlot);
            LLVMBuildBr(_builder, dispatchBlock);
        }
        else LLVMDeleteBasicBlock(lpadBlock);

        MoveTo(dispatchBlock);
        var exnRec = LLVMBuildLoad2(_builder, _ptr, _f.ItaniumExnSlot, "exn.rec");
        var exnSel = LLVMBuildLoad2(_builder, _i32, _f.ItaniumSelSlot, "exn.sel");
        var oursBlock = NewBlock("catch.ours");
        var foreignBlock = NewBlock("catch.foreign");
        var exnClass = Word(_builder, exnRec, 0, _i64);
        // sel == 0 means the personality installed this landingpad only for cleanup (e.g., an inner recursive
        // activation whose `when` filter declined while an outer activation of the same function accepted the
        // same clause descriptor): skip catch dispatch and continue unwinding to outerDispatch / resume.
        var isCatching = LLVMBuildAnd(_builder,
            Compare(_builder, LlvmIntPredicate.NE, exnSel, LLVMConstInt(_i32, 0, 0)),
            Compare(_builder, LlvmIntPredicate.EQ, exnClass, Bytes(ItaniumExceptionClass)), "");
        LLVMBuildCondBr(_builder, isCatching, oursBlock, foreignBlock);
        MoveTo(foreignBlock);
        EmitItaniumResumeOrBranch(outerDispatch);
        MoveTo(oursBlock);
        var exnObj = LLVMBuildLoad2(_builder, _ptr, At(_builder, exnRec, 32), "exn.obj");
        var matchedClause = LLVMBuildLoad2(_builder, _ptr, At(_builder, exnRec, 40), "exn.matched");

        for (int i = 0; i < catches.Length; i++)
        {
            var c = catches[i];
            var handler = NewBlock("catch.body");
            var nextCheck = NewBlock("catch.next");
            IntPtr takes;
            if (c.Filter is not null)
                takes = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ,
                    LLVMBuildPtrToInt(_builder, matchedClause, _i64, ""),
                    LLVMBuildPtrToInt(_builder, clauseInfos[i], _i64, ""), "");
            else if (c.AnyObject)
                takes = LLVMConstInt(_i1, 1, 0);
            else
                takes = IsInstanceOf(exnObj, c.ExceptionClass);
            LLVMBuildCondBr(_builder, takes, handler, nextCheck);

            MoveTo(handler);
            var beginCatch = ItaniumBeginCatch();
            var caughtObj = EmitCall(beginCatch.Type, beginCatch.Function, [exnRec], mayThrow: false);
            LLVMBuildStore(_builder, caughtObj, _f.CatchObjects[c]);
            if (c.Local is { } local) LLVMBuildStore(_builder, caughtObj, _f.Variables[local].Slot);
            _f.CatchObjectSlots.Push(_f.CatchObjects[c]);
            if (c.AnyObject && module.RootClass is { } root && RoleOf(root, RootRoles.Caught) is { } caughtRole)
            {
                var target = _functions[caughtRole];
                EmitCall(target.Type, target.Value, [caughtObj]);
            }
            Statement(c.Body);
            _f.CatchObjectSlots.Pop();
            if (!Terminated()) LLVMBuildBr(_builder, end);
            MoveTo(nextCheck);
        }
        EmitItaniumResumeOrBranch(outerDispatch);
        MoveTo(end);
    }

    /// <summary>
    /// Emits a Phase-1 C# `when` filter thunk for Itanium EH: i32 @func$filterN(ptr exception, ptr env, i64 frameAt).
    /// Binds the exception into the parent's catch/local slots via env, evaluates the `when` expression under a
    /// catch-all guard (returning 0 if `when` throws), and returns 1 to accept or 0 to decline.
    /// </summary>
    IntPtr EmitItaniumFilter(Catch c)
    {
        var parent = _f;
        var parentBuilder = _builder;
        var root = parent.Root ?? parent;
        var fnType = LLVMFunctionType(_i32, [_ptr, _ptr, _i64], 3, 0);
        var name = $"{root.Name}$filter{root.FilterCount++}";
        var fn = LLVMAddFunction(llvmModule, name, fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        LLVMSetPersonalityFn(fn, ItaniumPersonality().Function);
        _f = new FunctionState(fn, parent.Hnir) { Name = name, Root = root };
        _builder = LLVMCreateBuilderInContext(context);
        if (parent.Debug is { } parentDebug) OwnDebug(parentDebug, fn);
        try
        {
            MoveTo(NewBlock("entry"));
            _f.ThrowArgument = LLVMBuildAlloca(_builder, _iptr, "raise.argument");
            _f.ItaniumExnSlot = LLVMBuildAlloca(_builder, _ptr, "eh.exn");
            _f.ItaniumSelSlot = LLVMBuildAlloca(_builder, _i32, "eh.sel");
            var exception = LLVMGetParam(fn, 0);
            var env = LLVMGetParam(fn, 1);
            _f.ItaniumFilterAt = LLVMGetParam(fn, 2);
            IntPtr Recover(IntPtr slot) => LLVMBuildLoad2(_builder, _ptr,
                LLVMBuildGEP2(_builder, _ptr, env, [Bytes((ulong)root.EscapeIndex[slot])], 1, ""), "");
            foreach (var (variable, (slot, type)) in root.Variables) _f.Variables[variable] = (Recover(slot), type);
            _f.ByRef.UnionWith(root.ByRef);
            var objectSlot = Recover(root.CatchObjects[c]);
            LLVMBuildStore(_builder, exception, objectSlot);
            if (c.Local is { } local) LLVMBuildStore(_builder, exception, _f.Variables[local].Slot);

            var guardPad = NewBlock("filter.guard");
            _f.Unwind = guardPad;
            if (_f.Debug is not null) DebugAt(c.Filter!.Span);
            var cond = Expression(c.Filter!);
            _f.Unwind = IntPtr.Zero;
            LLVMBuildRet(_builder, LLVMBuildZExt(_builder, cond, _i32, ""));

            if (LLVMGetFirstUse(LLVMBasicBlockAsValue(guardPad)) != IntPtr.Zero)
            {
                MoveTo(guardPad);
                var lp = LLVMBuildLandingPad(_builder, LandingPadType, IntPtr.Zero, 1, "lpad");
                LLVMAddClause(lp, LLVMConstNull(_ptr));
                var thrownRec = LLVMBuildExtractValue(_builder, lp, 0, "");
                var beginCatch = ItaniumBeginCatch();
                EmitCall(beginCatch.Type, beginCatch.Function, [thrownRec], mayThrow: false);
                LLVMBuildRet(_builder, LLVMConstInt(_i32, 0, 0));
            }
            else LLVMDeleteBasicBlock(guardPad);
            return fn;
        }
        finally
        {
            if (_f.Debug is { } debug) LLVMDIBuilderFinalizeSubprogram(debug.Builder, debug.Subprogram);
            LLVMDisposeBuilder(_builder);
            _builder = parentBuilder;
            _f = parent;
        }
    }

    void TryFinally(Try t, Block fin)
    {
        var outerUnwind = _f.Unwind;
        var pad = NewBlock("finally.pad");
        _f.PadParents[pad] = outerUnwind;
        _f.Finallies.Add((fin, outerUnwind, IntPtr.Zero, []));
        _f.Unwind = pad;
        // An asynchronous region around the body and the catch clauses, whose finally then runs for a fault in them (the draft's 5.4).
        var region = _f.Regions.Contains(t);
        if (region) BeginRegion([pad], false);
        if (t.Catches.IsEmpty) Statement(t.Body);
        else TryCatch(t.Body, t.Catches, region);     // catch clauses run before the finally, inside its protection
        if (region) EndRegion();
        _f.Unwind = outerUnwind;
        _f.Finallies.RemoveAt(_f.Finallies.Count - 1);
        if (!Terminated()) Statement(fin);    // normal exit
        var continuation = LLVMGetInsertBlock(_builder);

        // Unwinding: the same finally in a cleanup funclet, which then continues the unwind. In LLVM a cleanup funclet
        // cannot handle exceptions, so a finally with a try in it runs as a function of its own (OutlineFinally), as
        // Clang runs __finally, called with the frame whose slots it reaches; so does one that may raise in a function with
        // a dynamic alloca, called through __nc_finally_call (Outlined).
        MoveTo(pad);
        var cleanup = LLVMBuildCleanupPad(_builder, _none, [], 0, "");
        _f.Funclet = cleanup;
        // The finally's code begins in a block of its own, laid out after the pad, so that KeepCleanupRet can branch around it,
        // and every path of it that ends goes to the funclet's one cleanupret (AfterRaise): two cleanuprets are two epilogues,
        // and LLVM 23.1.4's tail merging joined one whose stack adjustment differs into the middle of the other's, leaving a
        // .seh_startepilogue without its end ("Missing .seh_endepilogue"), and the assembler wrote an empty object.
        var last = LLVMGetLastBasicBlock(_f.Function);
        var body = NewBlock("finally.body");
        LLVMMoveBasicBlockAfter(body, pad);
        var start = LLVMBuildBr(_builder, body);
        var exit = NewBlock("finally.ret");
        MoveTo(exit);
        LLVMBuildCleanupRet(_builder, cleanup, outerUnwind);
        _f.CleanupExit = exit;
        MoveTo(body);
        if (Outlined(fin))
        {
            var frame = _f.Root is null
                ? LLVMBuildCall2(_builder, LLVMFunctionType(_ptr, [], 0, 0), Intrinsic("llvm.localaddress", []), [], 0, "")
                : LLVMBuildLoad2(_builder, _ptr, _f.RootFrameSlot, "");
            var outlined = OutlineFinally(fin);
            if (_f.DynamicAlloca && !_isX86)
            {
                var call = FinallyCall();
                LLVMSetInstructionCallConv(EmitCall(call.Type, call.Function, [outlined, frame]), PreserveMost);
            }
            else EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), outlined, [frame]);
        }
        else
        {
            // In a function with asynchronous regions every cleanup reads its slots so, which a region's code keeps current (the draft's 5.4, item 5).
            _f.ReadsSlots = _f.Regions.Count > 0 || CleanupReadsSlots(pad, fin);
            Statement(fin);
            _f.ReadsSlots = false;
        }
        if (!Terminated()) LLVMBuildBr(_builder, exit);
        // The cleanupret laid out after the end, where the end branches to it. A finally that nothing leaves (a loop without end)
        // keeps it too, and so does one whose state a region's try.begin or try.end names (TryEnd).
        LLVMMoveBasicBlockAfter(exit, LLVMGetInsertBlock(_builder));
        if (LLVMGetFirstUse(LLVMBasicBlockAsValue(exit)) == IntPtr.Zero || _f.StatePads.Contains(pad) || MayEndUnreturned([pad, body], last))
            KeepCleanupRet(pad, start, body, exit);
        _f.CleanupExit = IntPtr.Zero;
        _f.Funclet = IntPtr.Zero;
        MoveTo(continuation);
    }

    /// <summary>
    /// Whether a finally runs outlined while unwinding (OutlineFinally): one with a try in it, and in a function that may have a
    /// dynamic alloca (FunctionState.DynamicAlloca), one that may raise, any but the releases of the lifetime lowering's finally
    /// around a function (OnlyReleases). LLVM 23.1.4 reserves no frame for the calls of a function with a dynamic alloca, so a
    /// cleanup funclet moves the stack pointer around each call, and its unwind data, which has no frame register, describes the
    /// stack pointer as its prologue leaves it: an exception raised in such a call, a finally that throws while another exception
    /// unwinds, was unwound from the wrong place, 0xC0000005 or one that no handler took (0xE04E4321). The funclet calls such an
    /// outlined finally through __nc_finally_call (FinallyCall), whose call takes no stack of the funclet's.
    /// </summary>
    bool Outlined(Block fin) => ContainsTry(fin) || _f.DynamicAlloca && !OnlyReleases(fin);

    /// <summary>
    /// Whether a statement only releases variables, as the lifetime lowering's finally around a function does (each owned
    /// variable, the one the final return hands over where that return has not run): a release raises nothing, as an exception
    /// leaving a destructor ends the process (NC-003), so its cleanup funclet stays as it is (Outlined).
    /// </summary>
    static bool OnlyReleases(Stmt s) => s switch
    {
        Block b => b.Statements.All(OnlyReleases),
        Release { Value: LocalRef or ParamRef } => true,
        If { Condition: Unary { Op: UnaryOp.Not, Operand: LocalRef }, Else: null } i => OnlyReleases(i.Then),
        _ => false,
    };

    (IntPtr Function, IntPtr Type) _finallyCall;

    /// <summary>
    /// __nc_finally_call(finally, frame): calls an outlined finally with the frame it is given, for a cleanup funclet of a function
    /// that may have a dynamic alloca (Outlined). It has LLVM's preserve_most convention, which takes its arguments in registers and
    /// none of its caller's stack, so the funclet calls it where its prologue left the stack pointer, as its unwind data describes,
    /// and keeps its registers as it is; its own frame holds the finally's call. Not inlined.
    /// </summary>
    (IntPtr Function, IntPtr Type) FinallyCall()
    {
        if (_finallyCall.Function != IntPtr.Zero) return _finallyCall;
        var call = RuntimeFunction("__nc_finally_call", _void, [_ptr, _ptr]);
        LLVMSetFunctionCallConv(call.Function, PreserveMost);
        LLVMAddAttributeAtIndex(call.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(call.Function, "entry"));
            LLVMBuildCall2(b, LLVMFunctionType(_void, [_ptr], 1, 0), LLVMGetParam(call.Function, 0), [LLVMGetParam(call.Function, 1)], 1, "");
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _finallyCall = call;
    }

    /// <summary>LLVM's calling convention PreserveMost (llvm/IR/CallingConv.h, 14).</summary>
    const uint PreserveMost = 14;

    /// <summary>
    /// Whether a path of a cleanup funclet may end where LLVM takes it as never returning, and so lose the funclet's cleanupret
    /// (KeepCleanupRet): where it calls a function of the module that LLVM may inline or infer `noreturn` for, a function through
    /// a pointer, or ends in unreachable (a trap, a fail fast). The funclet's blocks are <paramref name="blocks"/> and those made
    /// after <paramref name="last"/>, which its lowering appended. The calls that cannot are the kernel's retain and release, whose
    /// return the count's atomic subtraction keeps (a destructor's call is on one of its paths), the slot readers, the failures'
    /// helpers (which return; their raise goes on to the cleanupret, AfterRaise), Windows' functions, declared only, and the
    /// intrinsics; every other call is taken as one that may never return.
    /// </summary>
    bool MayEndUnreturned(IntPtr[] blocks, IntPtr last)
    {
        foreach (var block in blocks)
            if (EndsUnreturned(block)) return true;
        for (var block = LLVMGetNextBasicBlock(last); block != IntPtr.Zero; block = LLVMGetNextBasicBlock(block))
            if (EndsUnreturned(block)) return true;
        return false;
    }

    /// <summary>Whether a block of a cleanup funclet ends in unreachable or calls what may never return (MayEndUnreturned).</summary>
    bool EndsUnreturned(IntPtr block)
    {
        for (var instruction = LLVMGetFirstInstruction(block); instruction != IntPtr.Zero; instruction = LLVMGetNextInstruction(instruction))
        {
            var opcode = LLVMGetInstructionOpcode(instruction);
            if (opcode == UnreachableOpcode) return true;
            // The callee is a call's or an invoke's last operand.
            if ((opcode == CallOpcode || opcode == InvokeOpcode) && !Returns(LLVMGetOperand(instruction, (uint)LLVMGetNumOperands(instruction) - 1))) return true;
        }
        return false;
    }

    /// <summary>Whether a cleanup funclet's call of <paramref name="callee"/> always has a path that returns (MayEndUnreturned).</summary>
    bool Returns(IntPtr callee)
    {
        if (callee == _release.Function || callee == _retain.Function) return true;
        foreach (var reader in _slotReaders.Values) if (reader.Function == callee) return true;
        foreach (var helper in _failureHelpers.Values) if (helper.Function == callee) return true;
        foreach (var import in _imports.Values) if (import.Function == callee) return true;
        return NameOf(callee).StartsWith("llvm.", StringComparison.Ordinal);
    }

    /// <summary>LLVMOpcode: Unreachable 7, Call 45 (LLVM 23.1.4's llvm-c/Core.h; InvokeOpcode, 5, in Windows.cs).</summary>
    const int UnreachableOpcode = 7, CallOpcode = 45;

    /// <summary>
    /// Keeps a cleanup funclet's cleanupret at <paramref name="exit"/> where a path of its finally may end unreturned
    /// (MayEndUnreturned): the funclet's start (<paramref name="start"/>, its branch to the finally's code at <paramref name="body"/>)
    /// branches to the cleanupret on CleanupKept's byte, which is always 0 but which LLVM must read. LLVM takes a cleanup's unwind
    /// destination from its cleanupret alone (WinEHPrepare's state numbers), and its SEH tables then put the handlers outside the try
    /// after the finally, for the first pass's search as for an exception the finally raises; a cleanup without one counts as unwinding
    /// to the caller. A call that LLVM inlines or infers never returns makes the paths after it unreachable, which it then drops, so a
    /// finally ending in a call of a method that always throws lost its cleanupret at -O2, and the catch around its try was skipped
    /// (TO-DO "Native C#: A finally Ending in a Call That Always Throws Loses Its Way Out at -O2"), as was its caller's catch once LLVM
    /// inlined its function into the caller's try. The branch costs such a cleanup the byte's test and no epilogue of its own; the
    /// others are left as they were, so that LLVM still removes a cleanup it empties, but those whose states a region's try.begin
    /// or try.end names, which the test keeps (TryEnd).
    /// </summary>
    void KeepCleanupRet(IntPtr pad, IntPtr start, IntPtr body, IntPtr exit)
    {
        var end = LLVMGetInsertBlock(_builder);
        LLVMInstructionEraseFromParent(start);
        MoveTo(pad);
        var kept = LLVMBuildLoad2(_builder, _i8, CleanupKept(), "");
        LLVMSetVolatile(kept, 1);
        LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.NE, kept, LLVMConstInt(_i8, 0, 0), ""), exit, body);
        MoveTo(end);
    }

    IntPtr _cleanupKept;

    /// <summary>
    /// cleanup.kept: the byte that a cleanup funclet's start tests (KeepCleanupRet), 0 for good. One for the module, its own (no name
    /// images export: ExportImage), and writable, so that LLVM takes nothing about its value; the test is a volatile load, which LLVM keeps.
    /// </summary>
    IntPtr CleanupKept()
    {
        if (_cleanupKept != IntPtr.Zero) return _cleanupKept;
        _cleanupKept = LLVMAddGlobal(llvmModule, _i8, "cleanup.kept");
        LLVMSetLinkage(_cleanupKept, LlvmLinkage.Internal);
        LLVMSetInitializer(_cleanupKept, LLVMConstInt(_i8, 0, 0));
        return _cleanupKept;
    }

    /// <summary>
    /// The variables a cleanup reads times the edges that reach it, above which it reads them through SlotReader
    /// (CleanupReadsSlots): about where their merges take a tenth of a second of code generation or more (TO-DO "Backend: Five
    /// Functions' Code Generation of 24 to 52 Seconds Each").
    /// </summary>
    const long CleanupMerges = 4096;

    /// <summary>
    /// Whether the cleanup funclet at <paramref name="pad"/> reads the variables of its finally block through SlotReader, not by
    /// loads: where those variables times the edges that reach it, the invokes that unwind to it and the checks that branch to a
    /// failure block whose raise does, are CleanupMerges or more. A load of a slot in the cleanup lets LLVM promote the slot to
    /// values, which must then be merged where the cleanup begins, and in each failure block, from every edge: the lifetime
    /// lowering's finally around a whole function releases each owned variable and temporary, so a function of hundreds of
    /// calls and checks over hundreds of them had as many phis of as many entries, and LLVM's register coalescer took time
    /// quadratic in them: `AttributeDescription..cctor` 63 s, `RegexCharClass.get_PropTable` 59 s, `Lowering.Unconverted` 40 s,
    /// `BinopEasyOut..cctor` 29 s (six phis over 5,154 checks of its tables' elements), `NativeCore.For` 21 s. A call that
    /// reads the slot, and captures nothing, leaves it in memory, stored where it is assigned and read in the cleanup, and the
    /// rest of the function as optimized as before. Below the threshold the merges cost less than the stores would.
    /// </summary>
    bool CleanupReadsSlots(IntPtr pad, Block fin)
    {
        var edges = Uses(LLVMBasicBlockAsValue(pad));
        foreach (var ((_, unwind, funclet), block) in _f.FailureBlocks)
            if (unwind == pad && funclet == IntPtr.Zero) edges += Uses(LLVMBasicBlockAsValue(block));
        var read = new HashSet<string>(StringComparer.Ordinal);
        var pending = new List<object> { fin };
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is LocalRef local) read.Add(local.Name);
            else if (node is ParamRef parameter) read.Add(parameter.Name);
            Nodes.AddChildren(node, pending);
        }
        return read.Count * edges >= CleanupMerges;
    }

    /// <summary>The uses of an LLVM value: of a block, the branches, invokes and unwinds that reach it.</summary>
    static long Uses(IntPtr value)
    {
        long count = 0;
        for (var use = LLVMGetFirstUse(value); use != IntPtr.Zero; use = LLVMGetNextUse(use)) count++;
        return count;
    }

    /// <summary>
    /// __nc_slot.n: a slot's value of one LLVM type, read where it is (CleanupReadsSlots). Not inlined, its load volatile and its
    /// argument not captured, so that a slot it reads is not promoted, nor taken for one whose address escapes: LLVM forwards its
    /// stores to its loads elsewhere in the function as before. A volatile load in the cleanup itself would make the slot's
    /// address escape, and every store through a pointer reload it.
    /// </summary>
    (IntPtr Function, IntPtr Type) SlotReader(IntPtr type)
    {
        if (_slotReaders.TryGetValue(type, out var known)) return known;
        var reader = RuntimeFunction($"__nc_slot.{_slotReaders.Count}", type, [_ptr]);
        LLVMAddAttributeAtIndex(reader.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
        LLVMAddAttributeAtIndex(reader.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("nounwind"), 0));
        // captures(none): LLVM 21 and later know nocapture so.
        LLVMAddAttributeAtIndex(reader.Function, 1, LLVMCreateEnumAttribute(context, EnumKind("captures"), 0));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(reader.Function, "entry"));
            var value = LLVMBuildLoad2(b, type, LLVMGetParam(reader.Function, 0), "");
            LLVMSetVolatile(value, 1);
            LLVMBuildRet(b, value);
        }
        finally { LLVMDisposeBuilder(b); }
        _slotReaders[type] = reader;
        return reader;
    }

    void TryCatch(Block body, ImmutableArray<Catch> catches, bool region)
    {
        var outerUnwind = _f.Unwind;
        // Each clause's dispatch, made at once: each unwinds to the next, the last to the handlers outside, and a catch's body ends
        // the states of those after its own (EndStates).
        var dispatches = new IntPtr[catches.Length];
        for (int i = 0; i < dispatches.Length; i++) dispatches[i] = NewBlock("catch.dispatch");
        for (int i = 0; i < dispatches.Length; i++) _f.PadParents[dispatches[i]] = i + 1 < dispatches.Length ? dispatches[i + 1] : outerUnwind;
        _f.Unwind = dispatches[0];
        // An asynchronous region around the body, whose clauses then see a fault in it (the draft's 5.4).
        if (region) BeginRegion(dispatches, CatchesFault(catches));
        Statement(body);
        if (region) EndRegion();
        _f.Unwind = outerUnwind;
        var end = NewBlock("try.end");
        if (!Terminated()) LLVMBuildBr(_builder, end);
        // A body from which nothing can unwind (empty, or without calls and checks) leaves the clauses unreachable.
        // They are left out: LLVM drops an unreachable catchswitch but still emits its filters, which would then
        // refer to a frame offset that the parent, with no funclets, never defines.
        if (LLVMGetFirstUse(LLVMBasicBlockAsValue(dispatches[0])) == IntPtr.Zero)
        {
            foreach (var unused in dispatches) LLVMDeleteBasicBlock(unused);
            MoveTo(end);
            return;
        }

        // One catchswitch per clause, chained in source order: LLVM's SEH lowering takes one handler per catchswitch,
        // and __C_specific_handler then calls the filters in that order during the first pass. The handlers' own
        // code unwinds to the handlers outside the try, so a sibling clause never catches what a handler throws.
        for (int i = 0; i < catches.Length; i++)
        {
            var c = catches[i];
            MoveTo(dispatches[i]);
            var next = i + 1 < catches.Length ? dispatches[i + 1] : outerUnwind;
            var catchSwitch = LLVMBuildCatchSwitch(_builder, _none, next, 1, "");
            var padBlock = NewBlock("catch.pad");
            LLVMAddHandler(catchSwitch, padBlock);
            var filter = EmitFilter(c);
            MoveTo(padBlock);
            var pad = LLVMBuildCatchPad(_builder, catchSwitch, [filter], 1, "");
            var handler = NewBlock("catch.body");
            LLVMBuildCatchRet(_builder, pad, handler);
            // An SEH handler runs in the parent after unwinding; its exceptions go to the handlers outside the try, in their state.
            MoveTo(handler);
            EndStates(next);
            _f.CatchObjectSlots.Push(_f.CatchObjects[c]);
            // A catch of any object hands what it took to the module's root's Caught role first, where the root names one: the
            // language that raised it lets go of it (C#'s runtime ends its flight; the across draft's 8.8).
            if (c.AnyObject && module.RootClass is { } root && RoleOf(root, RootRoles.Caught) is { } caughtRole)
            {
                var target = _functions[caughtRole];
                EmitCall(target.Type, target.Value, [LLVMBuildLoad2(_builder, _ptr, _f.CatchObjects[c], "")]);
            }
            Statement(c.Body);
            _f.CatchObjectSlots.Pop();
            if (!Terminated()) LLVMBuildBr(_builder, end);
        }
        MoveTo(end);
    }

    /// <summary>
    /// The SEH filter of one catch clause: 1 to take the exception, 0 to decline. It declines other exception codes,
    /// then tests the class, binds the exception (to the clause's local and the slot a rethrow uses), and evaluates
    /// the `when` condition, all in the first pass, before any finally block runs (C#'s order). An exception inside
    /// `when` makes it decline, as in C#: the filter has a handler of its own for Native C# exceptions (NativeGuard).
    /// </summary>
    IntPtr EmitFilter(Catch c)
    {
        var parent = _f;
        var parentBuilder = _builder;
        var fnType = LLVMFunctionType(_i32, [_ptr, _ptr], 2, 0);
        var name = $"{parent.Name}$filter{parent.FilterCount++}";
        var fn = LLVMAddFunction(llvmModule, name, fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _f = new FunctionState(fn, parent.Hnir) { Name = name };
        _builder = LLVMCreateBuilderInContext(context);
        // A subprogram of its own in the parent's file (Debug.cs).
        if (parent.Debug is { } parentDebug) OwnDebug(parentDebug, fn);
        try
        {
            MoveTo(NewBlock("entry"));
            _f.ThrowArgument = LLVMBuildAlloca(_builder, _iptr, "raise.argument");
            var exceptionPointers = LLVMGetParam(fn, 0);
            var frame = LLVMGetParam(fn, 1);
            // The parent's frame, and through it every slot it escaped. The slots of an outlined finally block are its
            // root function's, whose frame the outlined function keeps in a slot of its own.
            var recoverFp = Intrinsic("llvm.eh.recoverfp", []);
            var framePointer = LLVMBuildCall2(_builder, LLVMFunctionType(_ptr, [_ptr, _ptr], 2, 0), recoverFp, [parent.Function, frame], 2, "");
            var root = parent.Root ?? parent;
            var rootFrame = parent.Root is null ? framePointer
                : LLVMBuildLoad2(_builder, _ptr, LocalRecover(parent.Function, framePointer, parent.EscapeIndex[parent.RootFrameSlot]), "");
            IntPtr Recover(IntPtr slot) => LocalRecover(root.Function, rootFrame, root.EscapeIndex[slot]);
            foreach (var (variable, (slot, type)) in root.Variables) _f.Variables[variable] = (Recover(slot), type);
            _f.ByRef.UnionWith(root.ByRef);
            var objectSlot = Recover(root.CatchObjects[c]);

            var check = NewBlock("check");
            var bind = NewBlock("bind");
            var accept = NewBlock("accept");
            var decline = NewBlock("decline");
            var record = LLVMBuildLoad2(_builder, _ptr, exceptionPointers, "");          // EXCEPTION_POINTERS.ExceptionRecord
            var code = LLVMBuildLoad2(_builder, _i32, record, "");                       // ExceptionRecord.ExceptionCode
            var ours = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, code, LLVMConstInt(_i32, Backend.ExceptionCode, 0), "");
            LLVMBuildCondBr(_builder, ours, check, decline);
            MoveTo(check);
            var informationAddress = LLVMBuildGEP2(_builder, _i8, record, [LLVMConstInt(_i64, _isX86 ? 20UL : 32UL, 0)], 1, "");   // ExceptionInformation[0]
            var exception = LLVMBuildLoad2(_builder, _ptr, informationAddress, "");
            // A catch of any object takes every exception of the platform's code without a class test: each is an object under the
            // module's root, of whichever language raised it (Catch.AnyObject).
            if (c.AnyObject) LLVMBuildBr(_builder, bind);
            else LLVMBuildCondBr(_builder, IsInstanceOf(exception, c.ExceptionClass), bind, decline);
            MoveTo(bind);
            LLVMBuildStore(_builder, exception, objectSlot);
            if (c.Local is { } local) LLVMBuildStore(_builder, exception, _f.Variables[local].Slot);
            if (c.Filter is { } when)
            {
                LLVMSetPersonalityFn(fn, WindowsPersonality());
                _f.Unwind = NativeGuard(decline);
                // Where faults convert, the condition is an asynchronous region of the guard, which takes every exception of the
                // platform's: a fault in it declines, as an exception does (the draft's 5.4, first rule).
                if (FaultsConvert) BeginRegion([_f.Unwind], true);
                if (_f.Debug is not null) DebugAt(when.Span);
                var condition = Expression(when);
                if (FaultsConvert) EndRegion();
                LLVMBuildCondBr(_builder, condition, accept, decline);
            }
            else LLVMBuildBr(_builder, accept);
            MoveTo(accept);
            LLVMBuildRet(_builder, LLVMConstInt(_i32, 1, 0));   // EXCEPTION_EXECUTE_HANDLER
            MoveTo(decline);
            LLVMBuildRet(_builder, LLVMConstInt(_i32, 0, 0));   // EXCEPTION_CONTINUE_SEARCH
            MakeRegionsVolatile();
            return fn;
        }
        finally
        {
            if (_f.Debug is { } debug) LLVMDIBuilderFinalizeSubprogram(debug.Builder, debug.Subprogram);
            LLVMDisposeBuilder(_builder);
            _builder = parentBuilder;
            _f = parent;
        }
    }

    /// <summary>
    /// A finally block with a try in it, as a function of its own that its cleanup funclet calls while unwinding: in
    /// LLVM a cleanup funclet cannot handle exceptions, and Clang outlines __finally the same way. It takes the frame
    /// of the function whose slots it reaches (its root), recovers them as a filter does, and keeps the frame in an
    /// escaped slot, which its own filters recover and a finally outlined from it is given.
    /// </summary>
    IntPtr OutlineFinally(Block fin)
    {
        var parent = _f;
        var parentBuilder = _builder;
        var root = parent.Root ?? parent;
        var name = $"{root.Name}$finally{root.OutlinedCount++}";
        var fn = LLVMAddFunction(llvmModule, name, LLVMFunctionType(_void, [_ptr], 1, 0));
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        LLVMSetPersonalityFn(fn, WindowsPersonality());
        _f = new FunctionState(fn, parent.Hnir) { Name = name, Root = root };
        _builder = LLVMCreateBuilderInContext(context);
        // A subprogram of its own in the parent's file, in which its statements have their lines (Debug.cs).
        if (parent.Debug is { } parentDebug) OwnDebug(parentDebug, fn);
        try
        {
            MoveTo(NewBlock("entry"));
            var rootFrame = LLVMGetParam(fn, 0);
            _f.RootFrameSlot = LLVMBuildAlloca(_builder, _ptr, "root.frame");
            LLVMBuildStore(_builder, rootFrame, _f.RootFrameSlot);
            _f.EscapeIndex[_f.RootFrameSlot] = 0;
            LLVMBuildCall2(_builder, LLVMFunctionType(_void, [], 0, 1), Intrinsic("llvm.localescape", []), [_f.RootFrameSlot], 1, "");
            _f.ThrowArgument = LLVMBuildAlloca(_builder, _iptr, "raise.argument");
            foreach (var (variable, (slot, type)) in root.Variables)
                _f.Variables[variable] = (LocalRecover(root.Function, rootFrame, root.EscapeIndex[slot]), type);
            foreach (var (c, slot) in root.CatchObjects) _f.CatchObjects[c] = LocalRecover(root.Function, rootFrame, root.EscapeIndex[slot]);
            _f.ByRef.UnionWith(root.ByRef);
            LabelDepths(fin, 0, _f.LabelDepths);
            // Its tries are its root's regions or not, as in the root's own copy of the finally.
            _f.Regions.UnionWith(root.Regions);
            LabelRegions(fin, 0, _f.Regions, _f.LabelRegions);
            // Only a finally of a function that may have a dynamic alloca may have one: that function's walk took its finally blocks'.
            _f.DynamicAlloca = parent.DynamicAlloca && MayAllocateDynamically(fin, _f.LabelDepths.Count > 0);
            Statement(fin);
            if (!Terminated()) LLVMBuildRetVoid(_builder);
            MakeRegionsVolatile();
            return fn;
        }
        finally
        {
            if (_f.Debug is { } debug) LLVMDIBuilderFinalizeSubprogram(debug.Builder, debug.Subprogram);
            LLVMDisposeBuilder(_builder);
            _builder = parentBuilder;
            _f = parent;
        }
    }

    /// <summary>llvm.localrecover: a slot that <paramref name="function"/> escaped, through its frame.</summary>
    IntPtr LocalRecover(IntPtr function, IntPtr frame, int index)
    {
        Recovering.Add((_f.Function, function));
        return LLVMBuildCall2(_builder, LLVMFunctionType(_ptr, [_ptr, _ptr, _i32], 3, 0), Intrinsic("llvm.localrecover", []),
            [function, frame, LLVMConstInt(_i32, (ulong)index, 0)], 3, "");
    }

    /// <summary>
    /// Each function whose frame others reach, with them and with those that reach theirs (a filter of an outlined finally
    /// reaches both), in a comdat named after one of them, which the split keeps in one part (Backend.Assign):
    /// llvm.localrecover needs its function in its module.
    /// </summary>
    public void GroupRecovering()
    {
        var joined = new Dictionary<IntPtr, IntPtr>();
        IntPtr Group(IntPtr function)
        {
            while (joined.TryGetValue(function, out var next)) function = next;
            return function;
        }
        foreach (var (helper, parent) in Recovering)
            if (Group(helper) is var a && Group(parent) is var b && a != b) joined[a] = b;
        foreach (var (helper, parent) in Recovering)
        {
            var comdat = LLVMGetOrInsertComdat(llvmModule, NameOf(Group(parent)));
            LLVMSetComdat(parent, comdat);
            LLVMSetComdat(helper, comdat);
        }
    }

    /// <summary>
    /// A dispatch block whose one clause takes every Native C# exception (NativeExceptionFilter) and continues at
    /// <paramref name="target"/>; other codes unwind to the caller. The current function needs the SEH personality.
    /// </summary>
    IntPtr NativeGuard(IntPtr target)
    {
        var current = LLVMGetInsertBlock(_builder);
        var dispatch = NewBlock("guard.dispatch");
        var padBlock = NewBlock("guard.pad");
        MoveTo(dispatch);
        var catchSwitch = LLVMBuildCatchSwitch(_builder, _none, IntPtr.Zero, 1, "");
        _f.PadParents[dispatch] = IntPtr.Zero;
        LLVMAddHandler(catchSwitch, padBlock);
        MoveTo(padBlock);
        LLVMBuildCatchRet(_builder, LLVMBuildCatchPad(_builder, catchSwitch, [NativeExceptionFilter()], 1, ""), target);
        MoveTo(current);
        return dispatch;
    }

    /// <summary>throw: RaiseException(0xE04E4321, EXCEPTION_NONCONTINUABLE, 1, {object address}).</summary>
    void Raise(IntPtr exception)
    {
        NullChecked(exception);   // throw null throws NullReferenceException in C#
        RaiseObject(exception);
    }

    void RaiseObject(IntPtr exception)
    {
        LLVMBuildStore(_builder, LLVMBuildPtrToInt(_builder, exception, _iptr, ""), _f.ThrowArgument);
        RaiseStored();
    }

    /// <summary>RaiseException of the object whose address the function's RaiseException argument holds, then AfterRaise: RaiseObject's, and a failure's (FailureBlock), whose helper stored it.</summary>
    void RaiseStored()
    {
        _raises = true;
        if (_isPosix)
        {
            var thrown = LLVMBuildIntToPtr(_builder, LLVMBuildLoad2(_builder, _iptr, _f.ThrowArgument, ""), _ptr, "");
            var throwFn = ItaniumThrow();
            EmitCall(throwFn.Type, throwFn.Function, [thrown], mayThrow: true);
        }
        else CallImport("RaiseException", LLVMConstInt(_i32, Backend.ExceptionCode, 0), LLVMConstInt(_i32, 1, 0), LLVMConstInt(_i32, 1, 0), _f.ThrowArgument);
        AfterRaise();
    }

    /// <summary>
    /// After RaiseException, which does not return: unreachable, except in a cleanup funclet, whose path still goes to its
    /// cleanupret, the funclet's one (TryFinally). LLVM takes a cleanup's unwind destination from its cleanupret, and treats one
    /// without any as unwinding to the caller, so a finally that ends in a throw would otherwise put the handlers around its try
    /// out of reach.
    /// </summary>
    void AfterRaise()
    {
        if (_f.Funclet == IntPtr.Zero) LLVMBuildUnreachable(_builder);
        else if (_f.CleanupExit != IntPtr.Zero) LLVMBuildBr(_builder, _f.CleanupExit);
        else LLVMBuildCleanupRet(_builder, _f.Funclet, _f.Unwind);
    }
}
