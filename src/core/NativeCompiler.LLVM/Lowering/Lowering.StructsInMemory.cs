// The lowering's structs in memory (Lowering.cs): counting and assigning their parts in place, and large values passed
// and returned through addresses and temporaries.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// __nc_retain.S(p) or __nc_release.S(p): retains or releases the counted parts of the struct S at p (TO-DO "Platform:
    /// Large Records Copied"), what retaining or releasing a large struct's value does without loading it whole.
    /// </summary>
    (IntPtr Function, IntPtr Type) StructCounter(StructType type, bool release)
    {
        if (_structCounters.TryGetValue((type.Name, release), out var known)) return known;
        EnsureRuntime();
        var counter = RuntimeFunction((release ? "__nc_release." : "__nc_retain.") + type.Name, _void, [_ptr]);
        _structCounters[(type.Name, release)] = counter;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(counter.Function, "entry"));
            CountInMemory(b, counter.Function, LLVMGetParam(counter.Function, 0), type, retain: !release);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return counter;
    }

    /// <summary>
    /// __nc_end.S(p): releases the counted parts of the struct S at p and leaves each null, as __nc_release.S releases them, what
    /// ending a large struct's field of a class's object does (EndField), so that EndInstance leaves them null (the object model
    /// draft, section 6.5). The other releases in memory keep __nc_release.S, their memory going away or being written next.
    /// </summary>
    (IntPtr Function, IntPtr Type) StructEnder(StructType type)
    {
        if (_structEnders.TryGetValue(type.Name, out var known)) return known;
        EnsureRuntime();
        var ender = RuntimeFunction("__nc_end." + type.Name, _void, [_ptr]);
        _structEnders[type.Name] = ender;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(ender.Function, "entry"));
            CountInMemory(b, ender.Function, LLVMGetParam(ender.Function, 0), type, retain: false, clear: true);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return ender;
    }

    /// <summary>
    /// Calls retain or release on each counted part of a value of a type at an address, each part loaded from memory: a
    /// group of a struct's fields whose types repeat, such as a Pascal static array's elements or a C# struct whose strings,
    /// numbers and objects interleave, by a loop over the groups, since the groups lie a stride apart as an array's elements
    /// do (RepeatedFields; TO-DO "Backend: Large Structs of Mixed Fields Retained and Released by Loops": a struct of 30,000
    /// such fields took 66 s of -O2 optimization and code generation when only runs of one type were looped, now 5 s); so
    /// neither the code nor its optimization grows with the fields. A counted interface's part is counted as Counting counts
    /// it: through __nc_iretain or __nc_irelease of its object and its table (TO-DO-PAS "Native Pascal: Interfaces"). With
    /// <paramref name="clear"/>, each part released is then stored null (StructEnder).
    /// </summary>
    void CountInMemory(IntPtr b, IntPtr fn, IntPtr address, HType type, bool retain, bool clear = false)
    {
        switch (type)
        {
            case StructType s:
            {
                var (structType, definition) = _structs[s.Name];
                var fields = definition.Fields;
                var layout = LLVMGetModuleDataLayout(llvmModule);
                for (int i = 0; i < fields.Length;)
                {
                    if (CountedParts(fields[i].Type).Length == 0)
                    {
                        i++;
                        continue;
                    }
                    var (period, times) = RepeatedFields(structType, fields, i);
                    if (times < FieldsLooped)
                    {
                        CountInMemory(b, fn, LLVMBuildStructGEP2(b, structType, address, (uint)i, ""), fields[i].Type, retain, clear);
                        i++;
                        continue;
                    }
                    // Group t's fields are the first group's, t strides further on.
                    var start = LLVMOffsetOfElement(layout, structType, (uint)i);
                    var stride = LLVMOffsetOfElement(layout, structType, (uint)(i + period)) - start;
                    var first = LLVMBuildStructGEP2(b, structType, address, (uint)i, "");
                    var before = LLVMGetInsertBlock(b);
                    var loop = BlockOf(fn, "fields");
                    var done = BlockOf(fn, "fields.done");
                    LLVMBuildBr(b, loop);
                    LLVMPositionBuilderAtEnd(b, loop);
                    var index = LLVMBuildPhi(b, _i64, "");
                    var group = LLVMBuildGEP2(b, _i8, first, [LLVMBuildMul(b, index, LLVMConstInt(_i64, stride, 0), "")], 1, "");
                    for (int k = i; k < i + period; k++)
                        if (CountedParts(fields[k].Type).Length != 0)
                        {
                            var offset = LLVMConstInt(_i64, LLVMOffsetOfElement(layout, structType, (uint)k) - start, 0);
                            CountInMemory(b, fn, LLVMBuildGEP2(b, _i8, group, [offset], 1, ""), fields[k].Type, retain, clear);
                        }
                    var next = LLVMBuildAdd(b, index, LLVMConstInt(_i64, 1, 0), "");
                    // A field's own loops leave the builder in their last block, which is the loop's back edge.
                    var last = LLVMGetInsertBlock(b);
                    LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, next, LLVMConstInt(_i64, (ulong)times, 0), ""), loop, done);
                    LLVMAddIncoming(index, [LLVMConstInt(_i64, 0, 0), next], [before, last], 2);
                    LLVMPositionBuilderAtEnd(b, done);
                    i += period * times;
                }
                break;
            }
            case NullableType n:
                CountInMemory(b, fn, LLVMBuildStructGEP2(b, LlvmType(n)!.Value, address, 0, ""), n.Value, retain, clear);
                break;
            default:
                if (CountedParts(type).Length != 0)
                {
                    foreach (var (runtime, arguments) in Counting(b, LLVMBuildLoad2(b, LlvmType(type)!.Value, address, ""), type, retain)) CallIn(b, runtime, arguments);
                    if (clear) LLVMBuildStore(b, LLVMConstNull(LlvmType(type)!.Value), address);
                }
                break;
        }
    }

    /// <summary>
    /// The group of a struct's fields from the i-th on that <see cref="CountInMemory"/> walks by a loop: the shortest, of at
    /// most GroupFields fields, whose types repeat at least FieldsLooped times in a row, each group a stride after the one
    /// before it in the data layout, and how many times; (1, 1) for none. A run of fields of one type is a group of one, as
    /// the frontend's equality groups them too (its Repeated); the layout is checked here, where it is known.
    /// </summary>
    (int Period, int Times) RepeatedFields(IntPtr structType, ImmutableArray<Field> fields, int i)
    {
        var layout = LLVMGetModuleDataLayout(llvmModule);
        ulong Offset(int k) => LLVMOffsetOfElement(layout, structType, (uint)k);
        for (int period = 1; period <= GroupFields && i + period * FieldsLooped <= fields.Length; period++)
        {
            var stride = Offset(i + period) - Offset(i);
            bool Repeats(int group, int k) => fields[i + group * period + k].Type == fields[i + k].Type
                && Offset(i + group * period + k) == Offset(i + k) + (ulong)group * stride;
            int times = 1;
            while (i + (times + 1) * period <= fields.Length && Enumerable.Range(0, period).All(k => Repeats(times, k))) times++;
            if (times >= FieldsLooped) return (period, times);
        }
        return (1, 1);
    }

    /// <summary>
    /// An assignment of a large struct (TO-DO "Platform: Large Records Copied"): a place's value copied by llvm.memcpy
    /// (llvm.memmove through a pointer, which may overlap), and its counted parts retained in the target when it is a
    /// retained value; a box's value likewise, once the box is checked (TO-DO "Native C#: The Equality of Structs of Thousands
    /// of Fields": a large struct's Equals unboxes the other); a default value by llvm.memset; a call's result and a ?:'s
    /// written at a temporary first (<see cref="Into"/>; TO-DO "Platform: Large Structs by Value"), so that a call that throws
    /// leaves the target as it was. The target's place and the value are evaluated in the order the assignment's other forms
    /// evaluate them. Other values are stored whole.
    /// </summary>
    bool AssignedInMemory(Assign a) =>
        IsLarge(TypeOf(a.Target)) && (a.Value is Retain r ? r.Value : a.Value) is var copied
        && (copied is Default or Deref or Conditional or Unbox or Sequence || IsPlace(copied) || CallsByAddress(copied));

    /// <summary>A large struct's assignment that <see cref="AssignedInMemory"/> takes.</summary>
    void AssignInMemory(Assign a)
    {
        var type = TypeOf(a.Target);
        var copied = a.Value is Retain r ? r.Value : a.Value;
        IntPtr? Source() => InMemorySource(copied, type);
        IntPtr target;
        IntPtr? source;
        switch (a.Target)
        {
            case LocalRef or ParamRef or GlobalRef:
                source = Source();
                target = PlaceAddress(a.Target);
                break;
            case ArrayElement element:
            {
                // C# evaluates the array, the index and the value, then checks the element.
                var array = Expression(element.Array);
                var index = Expression(element.Index);
                source = Source();
                target = ElementAddress(array, index, TypeOf(element.Index), type);
                break;
            }
            default:
                // A field, a pointer's target and a call's reference: the target's place before the value.
                target = PlaceAddress(a.Target);
                source = Source();
                break;
        }
        var size = LLVMConstInt(_i64, LayoutSize(LlvmType(type)!.Value), 0);
        var targetAlignment = PlaceCopyAlignment(a.Target, type);
        if (source is not { } from) LLVMBuildMemSet(_builder, target, LLVMConstInt(_i8, 0, 0), size, targetAlignment);
        else if (InPointersTarget(a.Target) || InPointersTarget(copied)) LLVMBuildMemMove(_builder, target, targetAlignment, from, PlaceCopyAlignment(copied, type), size);
        else LLVMBuildMemCpy(_builder, target, targetAlignment, from, PlaceCopyAlignment(copied, type), size);
        if (a.Value is Retain && CountedParts(type).Length != 0)
        {
            var retain = StructCounter((StructType)type, release: false);
            EmitCall(retain.Type, retain.Function, [target], mayThrow: false);
        }
        // What an initializer gives a static, freeing a region gives back to it (Regions.cs), as the stored form keeps it.
        if (a.Target is GlobalRef global && _initializers.Contains(_f.Hnir.Name) && InitialOf(global.Name) is { } initial)
            LLVMBuildMemCpy(_builder, initial, CopyAlignment(type), target, CopyAlignment(type), size);
    }

    /// <summary>
    /// Where a large struct's value to copy is, evaluated without loading it whole: a place's or a pointer's target's address,
    /// a box's value's once the box is checked, a sequence's value's once its statements have run (the lifetime lowering's
    /// result of a retained read: a dictionary's resize copying its large keys), or a temporary the value is written at (a
    /// call's result, a ?:'s); null for a default value, which is cleared instead.
    /// </summary>
    IntPtr? InMemorySource(Expr copied, HType type)
    {
        if (copied is Default) return null;
        if (copied is Unbox unbox) return UnboxedAddress(unbox);
        if (copied is Sequence sequence)
        {
            foreach (var statement in sequence.Statements) Statement(statement);
            return InMemorySource(sequence.Value, type);
        }
        if (copied is Deref || IsPlace(copied)) return PlaceAddress(copied);
        var temporary = LargeTemporary(type);
        Into(temporary, copied, type);
        return temporary;
    }

    /// <summary>
    /// Whether an expression is a call whose result is a large struct, which the callee writes at an address its caller
    /// gives (<see cref="ResultByAddress"/>; TO-DO "Platform: Large Structs by Value"). COM methods return no struct.
    /// </summary>
    bool CallsByAddress(Expr e) => e switch
    {
        Call c => HnirOf(c.Function) is var f && ResultByAddress(f.Return, f.ReturnsByRef),
        VirtualCall vc => HnirOf(vc.Function) is var f && ResultByAddress(f.Return, f.ReturnsByRef),
        Invoke iv => ResultByAddress(((DelegateType)TypeOf(iv.Delegate)).Return, false),
        _ => false,
    };

    /// <summary>A called function's HNIR: one declared (the backend's own wrappers among them), else one without code, such as an interface's method.</summary>
    Function HnirOf(string name) => _functions.TryGetValue(name, out var declared) ? declared.Hnir : _all[name];

    /// <summary>A call that <see cref="CallsByAddress"/> takes, its result written at an address.</summary>
    void CallInto(Expr call, IntPtr into)
    {
        switch (call)
        {
            case Call c: CallPlace(c, into); break;
            case VirtualCall vc when _all[vc.Function].Owner is { } owner && _interfaceDefs.TryGetValue(owner, out var definition): InterfaceCall(vc, definition, into); break;
            case VirtualCall vc: ClassCall(vc, into); break;
            case Invoke iv: DelegateCall(iv, into); break;
            default: throw new InvalidOperationException("a call by address that is not a call");
        }
    }

    /// <summary>A call's large result read whole from the temporary it was written at, where its value is needed as a value.</summary>
    IntPtr LoadedResult(Expr call)
    {
        var type = TypeOf(call);
        var at = LargeTemporary(type);
        CallInto(call, at);
        return Whole(Aligned(LLVMBuildLoad2(_builder, LlvmType(type)!.Value, at, ""), type), type);
    }

    /// <summary>
    /// Boxes a large struct in memory (Box and Convert to an interface), copying its bytes via llvm.memcpy/llvm.memset rather
    /// than loading it whole: LLVM's code generation expands whole-struct loads and stores field by field.
    /// </summary>
    IntPtr BoxLarge(Expr valueExpr, HType boxed)
    {
        EnsureRuntime();
        var copied = valueExpr is Retain retained ? retained.Value : valueExpr;
        var source = InMemorySource(copied, boxed);
        var box = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMSizeOf(LlvmType(boxed)!.Value), BoxDescriptor(boxed)], mayThrow: false);
        var size = LLVMConstInt(_i64, LayoutSize(LlvmType(boxed)!.Value), 0);
        var boxAlign = _isX86 ? 8u : 16u;
        if (source is { } from) LLVMBuildMemCpy(_builder, At(box, PayloadOffset), boxAlign, from, PlaceCopyAlignment(copied, boxed), size);
        else LLVMBuildMemSet(_builder, At(box, PayloadOffset), LLVMConstInt(_i8, 0, 0), size, boxAlign);
        if (valueExpr is Retain && CountedParts(boxed).Length != 0)
        {
            var retain = StructCounter((StructType)boxed, release: false);
            EmitCall(retain.Type, retain.Function, [At(box, 16)], mayThrow: false);
        }
        return box;
    }

    /// <summary>
    /// A large struct's temporary in the entry block of the function being emitted, where LLVM keeps its frame's slots: the
    /// smallest free one that holds it, else a new one. Allocated as [size x i8] rather than the struct type so LLVM's SROA
    /// does not promote a homogeneous large struct's alloca across llvm.memcpy into an N-element vector load/store. What a
    /// temporary holds is dead once the statement that made it ends (Statement), so the statements after it share the slots
    /// (TO-DO "Backend: -O0's Large Temporaries Sharing Their Stack Space": at -O0, where LLVM colors no stack slots, a
    /// function of many such temporaries overflowed its stack). A filter and an outlined finally have frames of their own; a
    /// catch or finally funclet runs once the frames it unwinds have run their finally blocks, so what it writes in a shared
    /// slot is read by nothing that a statement interrupted.
    /// </summary>
    IntPtr LargeTemporary(HType type)
    {
        var llvmType = LlvmType(type)!.Value;
        var size = LayoutSize(llvmType);
        var alignment = CopyAlignment(type);
        var free = _f.FreeTemporaries;
        int best = -1;
        for (int i = 0; i < free.Count; i++)
            if (free[i].Size >= size && free[i].Alignment >= alignment && (best < 0 || free[i].Size < free[best].Size)) best = i;
        (IntPtr Slot, ulong Size, uint Alignment) temporary;
        if (best >= 0)
        {
            temporary = free[best];
            free.RemoveAt(best);
        }
        else temporary = (EntryAlloca(_f.Function, LLVMArrayType2(_i8, size), alignment), size, alignment);
        _f.TemporariesInUse.Add(temporary);
        return temporary.Slot;
    }

    /// <summary>A slot of a type at the start of a function's entry block, made while its code is being emitted elsewhere.</summary>
    IntPtr EntryAlloca(IntPtr fn, IntPtr type, uint alignment, string name = "large")
    {
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = LLVMGetEntryBasicBlock(fn);
            var first = LLVMGetFirstInstruction(entry);
            if (first == IntPtr.Zero) LLVMPositionBuilderAtEnd(b, entry);
            else LLVMPositionBuilderBefore(b, first);
            var slot = LLVMBuildAlloca(b, type, name);
            LLVMSetAlignment(slot, alignment);
            return slot;
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// A stackalloc of a constant count of elements, 256 bytes at most, with no loop around it and no label in its function
    /// (TO-DO "Native C#: The Core's Math at Speed"): it runs at most once a call, so its block can be a slot of the entry block,
    /// zeroed where the stackalloc is. LLVM keeps such a slot in the frame, or its elements in registers, where a block made
    /// where it is moves the stack pointer and probes the stack (__chkstk). Null for any other stackalloc.
    /// </summary>
    IntPtr? FixedStackAlloc(StackAlloc sa, IntPtr element)
    {
        if (_f.LoopDepth > 0 || _f.LabelDepths.Count > 0 || FixedBlock(sa, element) is not { } block) return null;
        var layout = LLVMGetModuleDataLayout(llvmModule);
        var slot = EntryAlloca(_f.Function, block, Math.Min(LLVMABIAlignmentOfType(layout, element), _isX86 ? 4u : 16u));
        LLVMBuildMemSet(_builder, slot, LLVMConstInt(_i8, 0, 0), LLVMConstInt(_i64, LLVMABISizeOfType(layout, block), 0), 1);
        return slot;
    }

    /// <summary>A stackalloc's block as an array type, where its count is constant and its size 256 bytes at most (FixedStackAlloc); else null.</summary>
    IntPtr? FixedBlock(StackAlloc sa, IntPtr element)
    {
        long count = sa.Count switch { Const { Value: int n } => n, Const { Value: long n } => n, _ => 0 };
        if (count <= 0) return null;
        var block = LLVMArrayType2(element, (ulong)count);
        return LLVMABISizeOfType(LLVMGetModuleDataLayout(llvmModule), block) > 256 ? null : block;
    }

    /// <summary>
    /// Whether the code of <paramref name="body"/>, lowered into one function, may make a stackalloc's block where the stackalloc
    /// is, a dynamic alloca: a stackalloc that FixedStackAlloc may not make a slot of the entry block, taken so in a loop, in a
    /// finally block (which an exit inside a loop may run), and in a function with a label (<paramref name="labels"/>). LLVM 23.1.4
    /// reserves no frame for the calls of a function with one, so its finally blocks that may raise run outlined (TryFinally).
    /// </summary>
    bool MayAllocateDynamically(Stmt body, bool labels)
    {
        var pending = new List<(object Node, bool MayBeFixed)> { (body, !labels) };
        var children = new List<object>();
        while (pending.Count > 0)
        {
            var (node, mayBeFixed) = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is StackAlloc sa && (!mayBeFixed || (sa.Element is VoidType ? _i8 : LlvmType(sa.Element)) is not { } element || FixedBlock(sa, element) is null))
                return true;
            children.Clear();
            Nodes.AddChildren(node, children);
            foreach (var child in children)
                pending.Add((child, mayBeFixed && node is not While && !(node is Try t && ReferenceEquals(child, t.Finally))));
        }
        return false;
    }

    /// <summary>A large struct argument's copy (<see cref="ByCopy"/>): a temporary of the caller's, which the callee uses as its parameter's place.</summary>
    IntPtr CopyArgument(Expr argument, HType type)
    {
        var copy = LargeTemporary(type);
        Into(copy, argument, type);
        return copy;
    }

    /// <summary>
    /// Writes a large struct's value at an address that no place of the program shares, a caller's copy or a result's place
    /// (TO-DO "Platform: Large Structs by Value"), without loading it whole: a place's by llvm.memcpy (llvm.memmove through a
    /// pointer, which may not be aligned), a default by llvm.memset, a call's result by the callee itself, each arm of a ?: in
    /// its own branch, and a retained value with its counted parts retained there. Another value is stored whole.
    /// </summary>
    void Into(IntPtr target, Expr value, HType type)
    {
        var size = LLVMConstInt(_i64, LayoutSize(LlvmType(type)!.Value), 0);
        var alignment = CopyAlignment(type);
        switch (value)
        {
            case Retain r:
                Into(target, r.Value, type);
                if (CountedParts(type).Length != 0)
                {
                    var retain = StructCounter((StructType)type, release: false);
                    EmitCall(retain.Type, retain.Function, [target], mayThrow: false);
                }
                break;
            case Default:
                LLVMBuildMemSet(_builder, target, LLVMConstInt(_i8, 0, 0), size, alignment);
                break;
            case Sequence sq:
                foreach (var statement in sq.Statements) Statement(statement);
                Into(target, sq.Value, type);
                break;
            case var pointerTarget when InPointersTarget(pointerTarget):
                LLVMBuildMemMove(_builder, target, alignment, PlaceAddress(pointerTarget), 1, size);
                break;
            case Conditional c:
            {
                var then = NewBlock("large.then");
                var otherwise = NewBlock("large.else");
                var join = NewBlock("large.end");
                LLVMBuildCondBr(_builder, Expression(c.Condition), then, otherwise);
                MoveTo(then);
                Into(target, c.Then, type);
                if (!Terminated()) LLVMBuildBr(_builder, join);
                MoveTo(otherwise);
                Into(target, c.Else, type);
                if (!Terminated()) LLVMBuildBr(_builder, join);
                MoveTo(join);
                break;
            }
            case var call when CallsByAddress(call):
                CallInto(call, target);
                break;
            case var place when IsPlace(place):
                LLVMBuildMemCpy(_builder, target, alignment, PlaceAddress(place), PlaceCopyAlignment(place, type), size);
                break;
            default:
                Aligned(LLVMBuildStore(_builder, Expression(value), target), type);
                break;
        }
    }

    /// <summary>
    /// A counted interface's reference: its object when its table's header says the objects are counted (an array's
    /// table), else null, which retain and release leave alone. The object itself is not read, since a class object
    /// may already be freed (Documents/architecture/enumerables-v1-draft.md, section 3); a null reference has no table
    /// and reads the empty table's header.
    /// </summary>
    IntPtr CountedObject(IntPtr builder, IntPtr reference)
    {
        var table = LLVMBuildExtractValue(builder, reference, 1, "");
        var safe = LLVMBuildSelect(builder, LLVMBuildIsNull(builder, table, ""), EmptyTable(), table, "");
        var header = LLVMBuildLoad2(builder, _ptr, LLVMBuildGEP2(builder, _ptr, safe, [PtrInt(-1)], 1, ""), "");
        return LLVMBuildSelect(builder, LLVMBuildIsNull(builder, header, ""), LLVMConstNull(_ptr), LLVMBuildExtractValue(builder, reference, 0, ""), "");
    }
}
