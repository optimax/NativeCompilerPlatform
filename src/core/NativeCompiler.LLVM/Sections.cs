using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

// Functions in sections of their own (TO-DO "Backend: Identical Code Folded by the Linker"): lld-link folds identical code
// (/opt:icf) and drops what nothing references (/opt:ref) only section by section, and only COMDAT sections. Each function whose
// address no code of the program may compare is given a COMDAT of its own name (no deduplication), so that LLVM writes it in a
// section of its own, which the linker may then fold with another of the same bytes and relocations (two instantiations of a
// generic for two reference types, say) or drop; its unwind data and funclets go with it. A function whose address code may
// compare keeps the shared .text, which the linker neither folds nor drops: so two delegates of two methods stay unequal, as on
// the CLR, whatever their code. Such a function is
// - one a delegate holds itself: an instance method bound to its target, a closure's function, a virtual function bound through
//   base (MakeDelegate with a target), and, for a virtual function bound through the VMT, the function in that slot of its class
//   and of every class derived from it (DelegateSlots); a static function's delegate holds the thunk made for it (StaticThunk),
//   which is the backend's and keeps .text, so the function itself may fold; for a delegate of an interface's method, every
//   class's and array's implementation of it, and every virtual one's slot (CompleteInterfaceDelegates);
// - one whose code address the program reads (FunctionCode, Delphi's @TFoo.Method) or gives the system (FunctionAddress);
// - one the image exports (the core's or a library's image, ExportImage), whose address another image may compare;
// - any function the backend makes itself (thunks, a delegate type's invoke-all, which marks a combined delegate, destroy
//   functions, filters, outlined finally blocks, the entry, an export's function): only the module's own functions fold.
// LLVM-C sets no TargetOptions.FunctionSections and no address-significance tables (EmitAddrsig), so neither -ffunction-sections
// nor lld-link's /opt:safeicf is reachable; without such tables /opt:safeicf folds nothing. The comdats are given after LLVM's
// optimizer and the split into parts, right before the object is written (Backend.Run, CompilePart), so neither sees another module.
sealed partial class Lowering
{
    /// <summary>The module's functions whose address code may compare: a delegate holds them, or the program reads or gives their address (Foldable).</summary>
    readonly HashSet<string> _addressTaken = new(StringComparer.Ordinal);

    /// <summary>The virtual functions a delegate binds through the VMT: what their slot holds in each class derived from theirs is what the delegate holds (Foldable).</summary>
    readonly HashSet<string> _delegateSlots = new(StringComparer.Ordinal);

    /// <summary>The class-side virtual functions a delegate binds through a handle's class side (ClassSide.cs), as _delegateSlots the VMT's.</summary>
    readonly HashSet<string> _delegateClassSlots = new(StringComparer.Ordinal);

    /// <summary>
    /// The names of the module's functions that may go in sections of their own and be folded or dropped by the linker: those it
    /// defines internally, not exported, and whose address no code may compare (_addressTaken, the slots of _delegateSlots).
    /// After LowerModule, whose ExportImage renames and exports the core's and a library's functions, and whose ImportFromImages
    /// deletes a client's and a library's that another image defines: only the functions still in the module are read.
    /// </summary>
    public HashSet<string> Foldable()
    {
        var live = new HashSet<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f)) live.Add(f);
        var taken = new HashSet<string>(_addressTaken, StringComparer.Ordinal);
        if (_delegateSlots.Count > 0)
        {
            var slotsByOwner = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            foreach (var function in _delegateSlots)
            {
                var owner = _functions[function].Hnir.Owner!;
                if (!slotsByOwner.TryGetValue(owner, out var slots))
                {
                    slots = new List<int>();
                    slotsByOwner[owner] = slots;
                }
                slots.Add(_slots[function]);
            }
            foreach (var info in _classes.Values)
            {
                ClassDef? c = info.Def;
                while (c is not null)
                {
                    if (slotsByOwner.TryGetValue(c.Name, out var slots))
                        foreach (var slot in slots) taken.Add(info.Vmt[slot]);
                    c = c.Base is null ? null : _classes[c.Base].Def;
                }
            }
        }
        // The class side's slots a delegate binds through a handle, as the VMT's (ClassSide.cs).
        if (_delegateClassSlots.Count > 0)
        {
            var bound = new HashSet<(string Owner, int Slot)>();
            foreach (var function in _delegateClassSlots) bound.Add((_functions[function].Hnir.Owner!, _classSlots[function]));
            foreach (var info in _classes.Values)
                for (ClassDef? c = info.Def; c is not null; c = c.Base is null ? null : _classes[c.Base].Def)
                    foreach (var (owner, slot) in bound)
                        if (owner == c.Name) taken.Add(info.ClassSide[slot]);
        }
        var foldable = new HashSet<string>(StringComparer.Ordinal);
        foreach (var f in module.Functions)
            if (!taken.Contains(f.Name) && _functions.TryGetValue(f.Name, out var fn) && live.Contains(fn.Value) && LLVMIsDeclaration(fn.Value) == 0
                && LLVMGetLinkage(fn.Value) == LlvmLinkage.Internal && LLVMGetDLLStorageClass(fn.Value) != DllExport)
                foldable.Add(NameOf(fn.Value));
        return foldable;
    }
}

static class Sections
{
    /// <summary>LLVMNoDeduplicateComdatSelectionKind: a COMDAT that is one function's own section, never one of several definitions.</summary>
    const int NoDeduplicate = 3;

    /// <summary>
    /// Each function of the module named in foldable that is defined there and has no comdat yet gets one of its own name, so that
    /// LLVM writes it in a COMDAT section of its own (IMAGE_COMDAT_SELECT_NODUPLICATES), its unwind data associated with it. A
    /// part's copy of another part's function, available externally for inlining (Backend.LinkInlinable), is not written at all.
    /// </summary>
    public static void Apply(IntPtr llvmModule, IReadOnlySet<string> foldable)
    {
        foreach (var name in foldable)
        {
            var function = LLVMGetNamedFunction(llvmModule, name);
            if (function == IntPtr.Zero || LLVMIsDeclaration(function) != 0 || LLVMGetComdat(function) != IntPtr.Zero
                || LLVMGetLinkage(function) is LlvmLinkage.Private or LlvmLinkage.AvailableExternally) continue;
            var comdat = LLVMGetOrInsertComdat(llvmModule, name);
            LLVMSetComdatSelectionKind(comdat, NoDeduplicate);
            LLVMSetComdat(function, comdat);
        }
    }

    /// <summary>
    /// On ELF, places each defined function and non-special global into its own section (equivalent to
    /// <c>-ffunction-sections -fdata-sections</c>) so <c>ld.lld --gc-sections</c> discards unreferenced functions and
    /// class descriptors at -O0 and -O2 alike. Constant globals use <c>.data.rel.ro.g&lt;n&gt;</c> so relocatable VMTs
    /// remain PIE-safe under <c>-z relro -z now</c>.
    /// </summary>
    public static void ApplyElf(IntPtr llvmModule)
    {
        static void SanitizeName(IntPtr value)
        {
            var name = NameOf(value);
            if (name.IndexOf('@') < 0) return;
            var safe = Backend.SanitizeElfSymbol(name);
            LLVMSetValueName2(value, safe, (nuint)System.Text.Encoding.UTF8.GetByteCount(safe));
        }

        int fnIndex = 0;
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
        {
            SanitizeName(f);
            if (LLVMIsDeclaration(f) != 0 || LLVMGetLinkage(f) == LlvmLinkage.AvailableExternally) continue;
            var existing = LLVMGetSection(f);
            if (existing != IntPtr.Zero && System.Runtime.InteropServices.Marshal.PtrToStringUTF8(existing) is { Length: > 0 }) continue;
            LLVMSetSection(f, ".text.fn" + (++fnIndex).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        int gIndex = 0;
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
        {
            SanitizeName(g);
            if (LLVMIsDeclaration(g) != 0 || LLVMIsThreadLocal(g) != 0) continue;
            if (LLVMGetLinkage(g) is LlvmLinkage.Appending or LlvmLinkage.AvailableExternally) continue;
            var name = NameOf(g);
            if (name.StartsWith("llvm.", StringComparison.Ordinal)) continue;
            var existing = LLVMGetSection(g);
            if (existing != IntPtr.Zero && System.Runtime.InteropServices.Marshal.PtrToStringUTF8(existing) is { Length: > 0 }) continue;
            var prefix = LLVMIsGlobalConstant(g) != 0 ? ".data.rel.ro.g" : ".data.g";
            LLVMSetSection(g, prefix + (++gIndex).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
