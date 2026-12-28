// The runtime kernel's class objects (Kernel.cs): a class's object allocated (Allocate) and freed (FreeObject), on the process's
// heap or in a region (Regions.cs), begun in its bytes (Begun) and its fields ended with its memory kept (EndObject).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// Free (NC-002, NC-003): the destructor chain of the object's runtime class, derived to base, through its
    /// descriptor's destroy function, then the memory goes back to the heap. Free of null does nothing. Where the module
    /// uses regions, an object in one is finalized and its memory left to the region (Regions.cs, FreeInRegion).
    /// </summary>
    void FreeObject(IntPtr instance)
    {
        var free = NewBlock("free");
        var done = NewBlock("free.done");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, instance, ""), done, free);
        MoveTo(free);
        if (UsesRegions)
        {
            var onHeap = NewBlock("free.heap");
            FreeInRegion(instance, onHeap, done);
            MoveTo(onHeap);
        }
        var descriptor = LLVMBuildLoad2(_builder, _ptr, instance, "");
        // With BackendOptions.Trace, an object freed is marked freed and kept from the heap, and a second Free of it is
        // reported where it is, ending the program: the heap would be corrupted silently (TO-DO "Self-Hosting: Stage 1").
        if (_trace)
        {
            var first = NewBlock("free.first");
            LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, descriptor, FreedDescriptor(), ""), FreedBlock(FreedUse.Free), first);
            MoveTo(first);
        }
        var destroyAddress = At(descriptor, DestroyOffset);
        EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), LLVMBuildLoad2(_builder, _ptr, destroyAddress, ""), [instance]);
        if (_trace) LLVMBuildStore(_builder, FreedDescriptor(), instance);
        else OsHeapFree(_builder, instance);
        LLVMBuildBr(_builder, done);
        MoveTo(done);
    }

    /// <summary>
    /// A zeroed object with its descriptor set, of the class's instance size (InstanceSize, its descriptor's word -16); running
    /// out of memory traps until OutOfMemoryException exists. Where the module uses regions, a class's object that is not
    /// counted is made in the thread's current region, if it has one, unless it must outlive any (inRegion false: an exception
    /// the runtime throws). Its fields of structs that name a value initializer are begun last (ClassInfo.FieldsBegun, which
    /// may raise), the mirror of their finalizers' calls when it is destroyed, but in a copy (CopyOf), whose fields are its
    /// source's.
    /// </summary>
    IntPtr Allocate(ClassInfo info, bool inRegion = true, bool copy = false)
    {
        IntPtr instance;
        if (inRegion && UsesRegions && !info.Def.Counted) instance = AllocateInRegion(info);
        else
        {
            instance = OsHeapAllocZero(_builder, LLVMConstInt(_i64, InstanceSize(info), 0));
            var ok = NewBlock("alloc.ok");
            LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, instance, ""), TrapBlock(), ok);
            MoveTo(ok);
        }
        return Begun(info, instance, copy);
    }

    /// <summary>
    /// What the platform does to an object of a class in its zeroed bytes, Allocate's and the allocator's given memory alike (the
    /// object model draft, section 6.5): its descriptor stored, a counted class's count 1, its hidden COM fields set, and but in a
    /// copy its fields of structs that name a value initializer begun (ClassInfo.FieldsBegun, which may raise).
    /// </summary>
    IntPtr Begun(ClassInfo info, IntPtr instance, bool copy = false)
    {
        LLVMBuildStore(_builder, info.Descriptor, LLVMBuildStructGEP2(_builder, info.Struct, instance, 0, ""));
        Counting(info, instance);
        InitializeComFields(info, instance);
        if (!copy && info.FieldsBegun != IntPtr.Zero) EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), info.FieldsBegun, [instance]);
        return instance;
    }

    /// <summary>
    /// EndInstance (the object model draft, section 6.5): the object's fields ended by its descriptor's destroy function (word 8),
    /// as Free ends them, each counted part left null (EndField), as dcc64 37.0's CleanupInstance leaves each managed field nil, its
    /// other fields, its memory and its descriptor kept. A null object fails as a null reference. Where the module uses regions,
    /// an object in one fails fast, since its region ends it. With BackendOptions.Trace, an object freed already is reported where it
    /// is (NotFreed), and the object is not marked freed: its memory is the program's to give back.
    /// </summary>
    void EndObject(IntPtr instance)
    {
        NullChecked(instance);
        if (UsesRegions)
        {
            var region = EmitCall(RegionOf().Type, RegionOf().Function, [instance], mayThrow: false);
            var inRegion = NewBlock("end.region");
            var onHeap = NewBlock("end.heap");
            LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, region, ""), onHeap, inRegion);
            MoveTo(inRegion);
            FailFastHere("An object in a region is ended by its region");
            MoveTo(onHeap);
        }
        if (_trace) NotFreed(instance, FreedUse.End);
        var descriptor = LLVMBuildLoad2(_builder, _ptr, instance, "");
        EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), LLVMBuildLoad2(_builder, _ptr, At(descriptor, DestroyOffset), ""), [instance]);
    }

    /// <summary>
    /// The process ended where it stands, as FailFast of a constant message ends it (Lowering.Statements.cs): the message written to
    /// the standard error after .NET's "Process terminated. ", then kernel32's RaiseFailFastException (FailFastArguments). What follows is unreachable.
    /// </summary>
    void FailFastHere(string message)
    {
        TraceWrite("Process terminated. " + message);
        EmitFailFastTermination();
        AfterRaise();
    }

    /// <summary>A counted class's new object: a count of one, the caller's, and one more live counted object (TO-DO "Async and Await", the user's answer (b) to question 1).</summary>
    void Counting(ClassInfo info, IntPtr instance)
    {
        if (!info.Def.Counted) return;
        EnsureRuntime();
        LLVMBuildStore(_builder, PtrInt(1), LLVMBuildStructGEP2(_builder, info.Struct, instance, 1, ""));
        LLVMBuildAtomicRMW(_builder, LlvmAtomicRmwOp.Add, Live, LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Monotonic, 0);
    }
}
