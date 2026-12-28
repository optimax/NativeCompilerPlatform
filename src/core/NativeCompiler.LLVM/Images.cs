// Images (TO-DO "Modules: The Core as a DLL"; Documents/architecture/object-abi-v1-draft.md, section 10): a module lowered as
// one image of several.
// - The native core's image, NativeCore.dll (BackendImage.Core), exports its functions, descriptors, statics, first-use flags,
//   interface tables and the runtime's functions and state under the symbols its clients import (ImageSymbol), and lists them
//   by their names in the module (BackendOptions.Exports); its interface maps list every interface each type implements,
//   since its clients' lookups are not known when it is built; __nc_core_start runs its initializers once.
// - A client image (BackendImage.Client) is lowered as a whole program would be, and then everything the core's image exports
//   (BackendOptions.CoreExports) is the core's: its functions and its data are imported (dllimport), LLVM calling the functions
//   and reading every address of them in code from the import table, never through the import library's thunks, so that a
//   function has one address in the process, its own in the image that defines it (TO-DO "Native C#: A Function of Another
//   Image Has One Address in the Process"); and a word of the client's constants that holds the address of the core's data or
//   function (a base descriptor, a literal's desc.String, an interface descriptor in an interface map, a VMT's slot or an
//   interface table's entry of an inherited method) is null in the image and patched at start from a table of fixups
//   (__nc_fixups), before the core starts and before the client's own initializers run. Every type the core can make, an
//   array's, a box's or a generic instantiation's among them, has its descriptor in the core's image, which the client imports
//   by its name: a cell of its import table that the loader binds by that name.
// - A library's image (BackendImage.Library; TO-DO "Modules: ncs Builds a DLL") is a client of the core's image and of the
//   images of the libraries it binds that are DLLs (BackendOptions.Images), which exports what it defines itself as the core's
//   image does, under its own name (BackendOptions.ImageName). It starts once, when its first client starts
//   (__nc_library_start: its fixups, the core and the libraries it binds started, then its own initializers). A client or a
//   library imports each name from the first image that exports it, the core's first, so that a type the core or a library
//   makes has that image's descriptor; an instantiation that two images make without either binding the other is each one's
//   own, until a registry binds them (TO-DO "Modules: The DLL Gate (M11)").
// - Versions (the object ABI draft's question 5; TO-DO "Modules: The DLL Gate (M11)"): a library's DLL exports __nc_abi, the
//   ABI version and the layout hash its .nlib names, and the start of each image that imports from it compares that with
//   what the image was built against before anything else runs, failing fast where a DLL of another layout was put in its
//   place.
// - The functions whose bodies the frontend makes from the whole program (BackendOptions.ProgramFunctions: C#'s intrinsics of
//   its resources, its assembly's attributes and its types' names) answer for the executable: the core's image calls each
//   through a hook it exports (hook.F, holding its own answer, F$core, until a client starts), and a client keeps its own
//   (F$program), called through one that asks the core where the program's answer is null, and stores that in the hook.
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

/// <summary>What image a module is lowered as (BackendOptions.Image).</summary>
public enum BackendImage
{
    /// <summary>A whole program as one executable, the core joined: every symbol of the module is internal.</summary>
    Executable,
    /// <summary>The native core whole as its DLL (NativeCore.dll; TO-DO "Modules: The Core as a DLL"), exported for its clients.</summary>
    Core,
    /// <summary>A program linked against the core's DLL: what the core's image exports is imported from it, not made here.</summary>
    Client,
    /// <summary>
    /// A library built as a DLL (ncs --target library; TO-DO "Modules: ncs Builds a DLL"): a client of the core's image and of the
    /// libraries' it binds, which exports what it defines itself, as the core's image does, for its own clients.
    /// </summary>
    Library,
}

/// <summary>
/// A library's DLL that an image imports from (BackendOptions.Images): its name in symbols (ImageSymbol), the names in the module
/// of what it exports, and the ABI version and layout hash its .nlib names, which the image's start checks (__nc_abi).
/// </summary>
public sealed record BackendLibraryImage(string Module, IReadOnlySet<string> Exports, int AbiVersion, string LayoutHash);

sealed partial class Lowering
{
    /// <summary>The module name that the core's symbols are qualified with (ImageSymbol).</summary>
    public const string CoreModule = "NativeCore";

    /// <summary>LLVM's DLL storage classes of a symbol an image imports and of one it exports.</summary>
    const int DllImport = 1, DllExport = 2;

    /// <summary>LLVM's opcode of a getelementptr, and its kinds of struct and array types.</summary>
    const int GetElementPtrOpcode = 29, VoidKind = 0, StructKind = 10, ArrayKind = 11, PointerKind = 12;

    BackendImage _image;
    IReadOnlySet<string> _coreExports = new HashSet<string>();
    IReadOnlySet<string>? _publicSymbols;
    List<string>? _exports;

    /// <summary>The image's name in the symbols it exports (ImageSymbol): the core's, or a library's (BackendOptions.ImageName).</summary>
    string _imageName = CoreModule;

    /// <summary>The libraries' DLLs that a client's or a library's image imports from after the core's (BackendOptions.Images), in their order.</summary>
    IReadOnlyList<BackendLibraryImage> _images = new List<BackendLibraryImage>();

    /// <summary>The image whose exports have a name, by its name in symbols: the core's first, then each library's in their order; null where none has.</summary>
    string? ImporterOf(string name)
    {
        // An image's own start, stop and ABI word are its own, whatever the images it imports from export of the same name;
        // so are what it makes from its own types (ImageOwn).
        if (name is "__nc_library_start" or "__nc_library_stop" or "__nc_abi" || ImageOwn(name)) return null;
        if (_coreExports.Contains(name)) return CoreModule;
        foreach (var image in _images)
            if (image.Exports.Contains(name)) return image.Module;
        return null;
    }

    /// <summary>
    /// What each image makes its own, neither exported nor imported (TO-DO "Native C#: Variance in Type Tests"): the interface
    /// lookups (__nc_as.I), which ask after the maps for the types of other images that the image finds by variance only
    /// (CompleteLookup); the tests of arrays against arrays of interfaces or of object, which know the image's arrays
    /// (__nc_is_array_variant., __nc_is_array_as.); the adapted tables and their thunks, numbered as the image makes them; the
    /// thunks of classes' virtual implementations (__ithunk.; TO-DO "Native C#: An Interface Method's Delegate Equal Across Images"),
    /// so that a table the image makes holds its own thunk, which its prefix makes known to a delegate of the interface's method
    /// (DelegateFunction), with neither an export nor a fixup at start for it; and the helpers that make a failure's exception
    /// (__nc_fail.; FailureHelper), which a call within the image reaches without the import table; and a class's interface and
    /// message tables and its constructor table, which only its descriptor holds, as its interface map (ClassSide.cs;
    /// Documents/architecture/object-model-v1-draft.md, section 4.10); and the functions of delegates of native code (__nc_native_delegate.; NativeThunk), numbered as the image
    /// makes them, so that another image's of the same number, for another delegate type, is never the one a delegate calls; and
    /// the identity of a COM reference that a comparison takes (__nc_com_identity; Com.cs' ComIdentity), which knows the COM tables
    /// of the image's own classes; and the one allocator of the classes that need none of their own (__nc_alloc; ClassSide.cs'
    /// SharedAllocator), so that their descriptors' word -48 is a constant of the image, never a fixup at start; and the conversion of
    /// the image's faults (__nc_fault_; Windows.cs' InstallFaultConversion), which converts the faults of its own code alone; and
    /// the slot readers (__nc_slot.; Lowering.Exceptions.cs' SlotReader), numbered as the image makes them, so that another
    /// image's reader of the same number, for another LLVM type, is never called.
    /// </summary>
    static bool ImageOwn(string name) =>
        name.StartsWith("__nc_as.", StringComparison.Ordinal) || name.StartsWith("__nc_is_array_variant.", StringComparison.Ordinal)
        || name.StartsWith("__ithunk.", StringComparison.Ordinal) || name.StartsWith("__nc_fail.", StringComparison.Ordinal)
        || name.StartsWith("__nc_is_array_as.", StringComparison.Ordinal) || name.StartsWith("__variant.", StringComparison.Ordinal)
        || name.StartsWith("table.adapted.", StringComparison.Ordinal) || name.StartsWith("table.guid.", StringComparison.Ordinal)
        || name.StartsWith("table.messages.", StringComparison.Ordinal) || name.StartsWith("__nc_native_delegate.", StringComparison.Ordinal)
        || name.StartsWith("table.constructors.", StringComparison.Ordinal) || name == "__nc_com_identity" || name == "__nc_alloc"
        || name.StartsWith("__nc_fault_", StringComparison.Ordinal) || name.StartsWith("__nc_slot.", StringComparison.Ordinal)
        || name.StartsWith("__nc_eh_", StringComparison.Ordinal)
        || name is "__nc_posix_heap_head" or "__nc_posix_heap_lock"
            or "__nc_posix_tls_key" or "__nc_posix_tls_key_ready" or "__nc_posix_thread_detach" or "__nc_posix_thread_registered"
            or "__nc_posix_register_thread" or "__nc_posix_fault_lock" or "__nc_posix_altstack" or "__nc_posix_fault_handler"
            or "__nc_posix_fault_trampoline" or "__nc_posix_fault_kind" or "__nc_posix_converts_faults"
            or "__nc_linux_lock" or "__nc_linux_unlock"
            or "__nc_posix_argc" or "__nc_posix_argv" or "__nc_posix_envp"
            or "__nc_dylib_init" or "__nc_dylib_fini" or "__nc_init_array" or "__nc_fini_array"
        || name is "__nc_region_image" or "__nc_region_images" or "__nc_region_list" or "__nc_regions_lock" or "__nc_region_ids"
            or "__nc_region_reports" or "__nc_region_alloc" or "__nc_region_scan_object" or "__nc_region_scan_objects"
            or "__nc_region_restore" or "__nc_region_slots" or "__nc_region_slot_count" or "__nc_region_slot_table"
            or "__nc_region_statics" or "__nc_region_static_count" or "__nc_region_static_table"
            or "__nc_descriptors_begin" or "__nc_descriptors_end" or "__nc_maps_begin" or "__nc_maps_end"
            or "__nc_descriptors_anchor" or "__nc_maps_anchor"
            or "__nc_threads" or "__nc_threads_lock" or "__nc_tls_callback" or "__nc_tls_callbacks"
            or "__nc_region_scan_thread" or "__nc_region_scan_image_threads"
        || name is "$runFinalizers" or "$stopLibraries" or "global.$runFinalizersStep";

    /// <summary>
    /// A client's or a library's descriptors of the arrays another image makes, which this one's own code may never make or name
    /// (the core's CultureInfo[] of GetCultures), of each element type of references the specialization pass made arrays' tables
    /// for (Module.ArrayInterfaces): imported like the others, so that the lookups find them by variance after their maps
    /// (CompleteLookup, DefinedElsewhere) and the tests of arrays of interfaces know them (TO-DO "Native C#: Variance in Type
    /// Tests"). Made before the element types' records are (CompleteElementTypes).
    /// </summary>
    void OtherImagesArrays()
    {
        foreach (var element in module.ArrayInterfaces.Select(a => a.Element).OfType<HType>().Distinct().ToList())
            if (IsReference(element) && !_arrayDescriptors.ContainsKey(element) && ImporterOf("desc.Array." + NetName(element) + "[]") is not null)
                ArrayDescriptor(element);
    }

    /// <summary>
    /// Whether a client's or a library's descriptor is another image's, which it imports (ImportFromImages), by its global's name:
    /// a class's descriptor is the address of word 0 inside its prefixed global (ClassDescriptorGlobal), and a counted kind's
    /// descriptor where the image uses regions is inside its prefixed global (DescriptorGlobal), neither of which has a name of its own.
    /// </summary>
    bool DefinedElsewhere(IntPtr descriptor)
    {
        if (_image is not (BackendImage.Client or BackendImage.Library)) return false;
        var global = _classDescriptorGlobals.TryGetValue(descriptor, out var c) ? c
            : _prefixedDescriptors.TryGetValue(descriptor, out var p) ? p : descriptor;
        return ImporterOf(NameOf(global)) is not null;
    }

    /// <summary>A client's or a library's functions that the core's image or a library's defines, declared as its imports (LowerModule).</summary>
    readonly HashSet<string> _imported = new(StringComparer.Ordinal);

    /// <summary>LLVM globals and functions imported from another image (used on Mach-O where DLL storage class is not set).</summary>
    readonly HashSet<IntPtr> _importedValues = [];

    /// <summary>Marks an external function or global as imported from another image (sets dllimport on PE/COFF, tracks in _importedValues on Mach-O).</summary>
    void MarkImported(IntPtr value)
    {
        _importedValues.Add(value);
        if (!_isPosix) LLVMSetDLLStorageClass(value, DllImport);
    }

    /// <summary>
    /// A function that another image exports, as a client or a library imports it (ImporterOf; TO-DO "Native C#: A Function of
    /// Another Image Has One Address in the Process"): an external declaration of its symbol, dllimport, so that LLVM calls it
    /// through the cell of the import table (__imp_) and takes its address from there, the function's own address in the image
    /// that defines it, as that image's tables and delegates hold it; never the import library's thunk in this image, another
    /// address of it. A word of a constant that holds it is patched at start (ImportFromImages), as one holding imported data is.
    /// </summary>
    IntPtr ImportedFunction(string owner, string name, IntPtr type)
    {
        var function = LLVMAddFunction(llvmModule, ImageSymbol(owner, name), type);
        MarkImported(function);
        return function;
    }

    /// <summary>A client's or a library's fixups (EmitImagesStart), whose body ImportFromImages makes.</summary>
    IntPtr _fixups;

    /// <summary>The functions whose bodies the frontend made from the whole program (BackendOptions.ProgramFunctions).</summary>
    HashSet<string> _programFunctions = new(StringComparer.Ordinal);

    /// <summary>
    /// Each program function's own body (DeclareProgramFunction), which its callers reach through the function of its name:
    /// in the core's image the hook's, in a client's the one that asks the core where it does not know (CompleteProgramFunctions).
    /// </summary>
    readonly Dictionary<string, IntPtr> _programOwn = new(StringComparer.Ordinal);

    /// <summary>A program function's own body, beside the function of its name (BackendImage.Core: F$core; BackendImage.Client: F$program).</summary>
    void DeclareProgramFunction(string name, IntPtr type)
    {
        var own = LLVMAddFunction(llvmModule, name + (_image == BackendImage.Core ? "$core" : "$program"), type);
        LLVMSetLinkage(own, LlvmLinkage.Internal);
        _programOwn[name] = own;
    }

    /// <summary>
    /// The program functions' bodies: in the core's image, each calls what its hook holds (hook.F, exported, its own answer
    /// until a client stores its); in a client's, each gives the program's own answer, or the core's own where that is a null
    /// reference and the core's image has one (F$core).
    /// </summary>
    void CompleteProgramFunctions()
    {
        foreach (var (name, own) in _programOwn)
        {
            var (function, type, _) = _functions[name];
            var count = LLVMCountParams(function);
            var arguments = new IntPtr[count];
            for (uint i = 0; i < count; i++) arguments[i] = LLVMGetParam(function, i);
            var returned = LLVMGetReturnType(type);
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                LLVMPositionBuilderAtEnd(b, BlockOf(function, "entry"));
                IntPtr answer;
                if (_image == BackendImage.Core)
                {
                    var hook = LLVMAddGlobal(llvmModule, _ptr, "hook." + name);
                    LLVMSetLinkage(hook, LlvmLinkage.Internal);
                    LLVMSetInitializer(hook, own);
                    answer = LLVMBuildCall2(b, type, LLVMBuildLoad2(b, _ptr, hook, ""), arguments, count, "");
                }
                else
                {
                    answer = LLVMBuildCall2(b, type, own, arguments, count, "");
                    if (LLVMGetTypeKind(returned) == PointerKind && _coreExports.Contains(name + "$core"))
                    {
                        var core = BlockOf(function, "core");
                        var known = BlockOf(function, "known");
                        LLVMBuildCondBr(b, LLVMBuildIsNull(b, answer, ""), core, known);
                        LLVMPositionBuilderAtEnd(b, core);
                        var coreOwn = ImportedFunction(CoreModule, name + "$core", type);
                        LLVMBuildRet(b, LLVMBuildCall2(b, type, coreOwn, arguments, count, ""));
                        LLVMPositionBuilderAtEnd(b, known);
                    }
                }
                if (LLVMGetTypeKind(returned) == VoidKind) LLVMBuildRetVoid(b);
                else LLVMBuildRet(b, answer);
            }
            finally { LLVMDisposeBuilder(b); }
        }
    }

    /// <summary>
    /// A symbol as an image exports it and its clients import it (the object ABI draft, section 10): one of the runtime's own
    /// in the core's image (`__nc_` and letters, digits, `_` and `.` only; desc.Counted, desc.String) as it is; any other, the
    /// image's name (the core's, or a library's DLL's) and `!` before it, escaped: a letter, digit, `_` or `.` stays, and every
    /// other byte of its UTF-8 is `$` and two hex digits.
    /// </summary>
    public static string ImageSymbol(string module, string name)
    {
        if (module == CoreModule && (name.StartsWith("__nc_", StringComparison.Ordinal) || name is "desc.Counted" or "desc.String") && name.All(Plain)) return name;
        const string hex = "0123456789abcdef";
        var symbol = new System.Text.StringBuilder(module.Length + name.Length + 16);
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(module + "!" + name))
            if (b < 128 && Plain((char)b)) symbol.Append((char)b);
            else symbol.Append('$').Append(hex[b >> 4]).Append(hex[b & 15]);
        return symbol.ToString();
    }

    static bool Plain(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '.';

    /// <summary>
    /// An image's lookups where other images may ask its objects for interfaces (every image but an executable): one for
    /// every interface of the module, so that each type's interface map lists every interface it implements (CompleteInterfaceLookups).
    /// </summary>
    void LookUpEveryInterface()
    {
        foreach (var i in module.Interfaces.Where(i => i.TypeParameters.IsEmpty)) LookupOf(i.Name);
    }

    /// <summary>
    /// The image's start, __nc_core_start or __nc_library_start (EmitCoreStart, EmitLibraryStart), which ExportImage may name
    /// again: where the conversion of the image's faults is installed (Windows.cs' InstallFaultConversion).
    /// </summary>
    IntPtr _imageStart;

    /// <summary>
    /// __nc_core_start, which the core's image exports: the core's data initializers and initializers that run at start, in their order, once; a
    /// client's entry calls it before its own initializers. On first use the others run where they are first needed, as in a
    /// program.
    /// </summary>
    void EmitCoreStart()
    {
        var flag = LLVMAddGlobal(llvmModule, _i8, "__nc_core_started");
        LLVMSetLinkage(flag, LlvmLinkage.Internal);
        LLVMSetInitializer(flag, LLVMConstInt(_i8, 0, 0));
        var fnType = LLVMFunctionType(_void, [], 0, 0);
        var fn = _imageStart = LLVMAddFunction(llvmModule, "__nc_core_start", fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var run = BlockOf(fn, "run");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, LLVMBuildLoad2(b, _i8, flag, ""), LLVMConstInt(_i8, 0, 0), ""), done, run);
            LLVMPositionBuilderAtEnd(b, run);
            LLVMBuildStore(b, LLVMConstInt(_i8, 1, 0), flag);
            if (UsesRegions)
            {
                var register = RegionRegisterImage();
                LLVMBuildCall2(b, register.Type, register.Function, [RegionImageGlobal()], 1, "");
            }
            foreach (var name in StartFunctions())
            {
                var initializer = _functions[name];
                LLVMBuildCall2(b, initializer.Type, initializer.Value, [], 0, "");
            }
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// __nc_library_start, which a library's image exports (BackendImage.Library): once, its words that refer to other images'
    /// data patched, the core and the libraries it binds started (EmitImagesStart), then its own data initializers and initializers that run at start,
    /// in their order; each client's entry calls it after the core's start. On first use the others run where they are first
    /// needed, as in a program.
    /// </summary>
    void EmitLibraryStart()
    {
        var flag = LLVMAddGlobal(llvmModule, _i8, "__nc_library_started");
        LLVMSetLinkage(flag, LlvmLinkage.Internal);
        LLVMSetInitializer(flag, LLVMConstInt(_i8, 0, 0));
        var fnType = LLVMFunctionType(_void, [], 0, 0);
        var fn = _imageStart = LLVMAddFunction(llvmModule, "__nc_library_start", fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var run = BlockOf(fn, "run");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, LLVMBuildLoad2(b, _i8, flag, ""), LLVMConstInt(_i8, 0, 0), ""), done, run);
            LLVMPositionBuilderAtEnd(b, run);
            LLVMBuildStore(b, LLVMConstInt(_i8, 1, 0), flag);
            EmitImagesStart(b);
            foreach (var name in StartFunctions())
            {
                var initializer = _functions[name];
                LLVMBuildCall2(b, initializer.Type, initializer.Value, [], 0, "");
            }
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// Internal $stopLibraries for a client or library image: calls each imported library image's __nc_library_stop in reverse
    /// order so libraries finalize in the reverse order they started; returns true if emitted.
    /// </summary>
    bool EmitStopLibraries()
    {
        var stops = new List<BackendLibraryImage>();
        for (int i = _images.Count - 1; i >= 0; i--)
            if (_images[i].Exports.Contains("__nc_library_stop")) stops.Add(_images[i]);
        if (stops.Count == 0) return false;
        var fnType = LLVMFunctionType(_void, [], 0, 0);
        var fn = LLVMAddFunction(llvmModule, "$stopLibraries", fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            foreach (var image in stops)
                LLVMBuildCall2(b, fnType, ImportedFunction(image.Module, "__nc_library_stop", fnType), [], 0, "");
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        _functions["$stopLibraries"] = (fn, fnType, new Function("$stopLibraries", FunctionKind.Static, null, [], HType.Void, [], Block.Of()));
        return true;
    }

    /// <summary>
    /// __nc_library_stop, which a library's image exports (BackendImage.Library) when it has finalizers of its own or imports
    /// libraries that do: once, runs its $runFinalizers (which ends with $stopLibraries where present).
    /// </summary>
    void EmitLibraryStop()
    {
        if (_runFinalizers is not { } runFinalizers) return;
        var flag = LLVMAddGlobal(llvmModule, _i8, "__nc_library_stopped");
        LLVMSetLinkage(flag, LlvmLinkage.Internal);
        LLVMSetInitializer(flag, LLVMConstInt(_i8, 0, 0));
        var fnType = LLVMFunctionType(_void, [], 0, 0);
        var fn = LLVMAddFunction(llvmModule, "__nc_library_stop", fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var run = BlockOf(fn, "run");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, LLVMBuildLoad2(b, _i8, flag, ""), LLVMConstInt(_i8, 0, 0), ""), done, run);
            LLVMPositionBuilderAtEnd(b, run);
            LLVMBuildStore(b, LLVMConstInt(_i8, 1, 0), flag);
            LLVMBuildCall2(b, runFinalizers.Type, runFinalizers.Value, [], 0, "");
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// An image's exports (BackendImage.Core, BackendImage.Library): each function it defines, and its descriptors, statics,
    /// first-use flags, interface tables and the runtime's state, external and exported under its ImageSymbol, each listed by
    /// its name in the module (BackendOptions.Exports). Its literals, interface maps, thread-locals (which another image cannot
    /// address), its fixups, the functions it numbers as it makes them, what each image makes its own (ImageOwn), and the
    /// linker's own symbols stay as they are; so do a library's program functions, which answer for it alone (its clients
    /// have their own), and its arrays' interface tables:
    /// an array of an enum is an array of its underlying type in HNIR, so another image's table named by the array's type and
    /// the interface may be another element type's (a Color[]'s IEnumerable boxing ints).
    /// </summary>
    void ExportImage()
    {
        // A filter or an outlined finally block reaches its parent's frame (EmitFilter, its outlining), so it stays the parent's:
        // exported, it would outlive a try the optimizer removes, whose frame offset it reads.
        var exported = new List<IntPtr>();
        var programOwn = _programOwn.Values.ToHashSet();
        var libraryFilter = _image == BackendImage.Library && _publicSymbols is not null ? LibraryExports(_publicSymbols) : default;
        var filtered = _image == BackendImage.Library && _publicSymbols is not null;
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) == 0 && LLVMGetLinkage(f) == LlvmLinkage.Internal && NameOf(f) is var name
                && !name.Contains("$filter", StringComparison.Ordinal) && !name.Contains("$finally", StringComparison.Ordinal)
                && !name.StartsWith("__nc_invoke_all.", StringComparison.Ordinal) && !name.StartsWith("__nc_fixups", StringComparison.Ordinal) && !ImageOwn(name)
                && !(_image == BackendImage.Library && (_programFunctions.Contains(name) || programOwn.Contains(f)))
                && (!filtered || libraryFilter.Functions.Contains(name))) exported.Add(f);
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
            if (LLVMIsDeclaration(g) == 0 && LLVMGetLinkage(g) == LlvmLinkage.Internal && LLVMIsThreadLocal(g) == 0 && Exported(NameOf(g))
                && (!filtered || LibraryGlobalExported(NameOf(g), libraryFilter))) exported.Add(g);
        foreach (var value in exported)
        {
            var name = NameOf(value);
            _exports?.Add(name);
            var symbol = ImageSymbol(_imageName, name);
            LLVMSetValueName2(value, symbol, (nuint)System.Text.Encoding.UTF8.GetByteCount(symbol));
            LLVMSetLinkage(value, LlvmLinkage.External);
            if (!_isPosix) LLVMSetDLLStorageClass(value, DllExport);
        }
    }

    /// <summary>Whether a global of a library DLL belongs to its public export closure (LibraryExports).</summary>
    static bool LibraryGlobalExported(string name, (HashSet<string> Functions, HashSet<string> Globals, HashSet<string> Types, HashSet<string> Arrays) filter)
    {
        if (filter.Globals.Contains(name)) return true;
        if (name.StartsWith("table.", StringComparison.Ordinal))
        {
            var rest = name[6..];
            var pipe = rest.IndexOf('|');
            if (pipe >= 0)
            {
                var body = rest[..pipe];
                if (body.StartsWith("struct.", StringComparison.Ordinal)) return filter.Types.Contains(body[7..]);
                if (body.StartsWith("value.", StringComparison.Ordinal)) return filter.Types.Contains(body[6..]);
                if (body.StartsWith("array.", StringComparison.Ordinal)) return filter.Arrays.Contains(body[6..]);
                return filter.Types.Contains(body);
            }
            // Class interface table: table.{className}.{interfaceName}[.via.{via}][.slot.{slot}].
            foreach (var type in filter.Types)
                if (rest.Length > type.Length && rest[type.Length] == '.' && rest.StartsWith(type, StringComparison.Ordinal))
                    return true;
        }
        return false;
    }

    /// <summary>
    /// Computes the sound export closure of a library DLL from its .nlib's public surface (<paramref name="publicSymbols"/>):
    /// public types, public/protected/inherited/interface/ctor/dtor/initializer functions, public statics, and the closed
    /// generic instantiations and array types referenced in public signatures and struct layouts.
    /// </summary>
    (HashSet<string> Functions, HashSet<string> Globals, HashSet<string> Types, HashSet<string> Arrays) LibraryExports(IReadOnlySet<string> publicSymbols)
    {
        var functions = new HashSet<string>(StringComparer.Ordinal) { "__nc_library_start", "__nc_library_stop" };
        var globals = new HashSet<string>(StringComparer.Ordinal) { "__nc_abi" };
        var types = new HashSet<string>(StringComparer.Ordinal);
        var arrays = new HashSet<string>(StringComparer.Ordinal);
        var typeQueue = new Queue<string>();
        var scannedFunctions = new HashSet<string>(StringComparer.Ordinal);

        static string TemplateName(string name) => name.IndexOf('[') is >= 0 and var i ? name[..i] : name;
        bool IsPublicName(string name) => publicSymbols.Contains(name) || (name.Contains('[') && publicSymbols.Contains(TemplateName(name)));

        var initializersByOwner = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var init in module.Initializers.Concat(module.FirstUseInitializers).Concat(module.DataInitializers).Distinct(StringComparer.Ordinal))
        {
            var dot = init.IndexOf("..cctor", StringComparison.Ordinal);
            var owner = dot > 0 ? init[..dot] : init.LastIndexOf('.') is > 0 and var last ? init[..last] : "";
            if (owner.Length == 0) continue;
            if (!initializersByOwner.TryGetValue(owner, out var list)) initializersByOwner[owner] = list = [];
            list.Add(init);
        }
        void ExportInitializersOf(string owner)
        {
            if (!initializersByOwner.TryGetValue(owner, out var list)) return;
            foreach (var init in list)
            {
                functions.Add(init);
                functions.Add("$initialized." + init);
                globals.Add("initialized." + init);
            }
        }
        void EnqueueType(string name)
        {
            if (types.Add(name)) typeQueue.Enqueue(name);
        }
        void AddType(HType t)
        {
            switch (t)
            {
                case ClassType c: EnqueueType(c.Name); break;
                case StructType s: EnqueueType(s.Name); break;
                case InterfaceType i: EnqueueType(i.Name); break;
                case EnumType e: EnqueueType(e.Name); break;
                case ArrayType a:
                    var net = NetName(a.Element) + "[]";
                    if (arrays.Add(net)) globals.Add("desc.Array." + net);
                    AddType(a.Element);
                    break;
                case NullableType n: AddType(n.Value); break;
                case PointerType p: AddType(p.Element); break;
                case DelegateType d:
                    foreach (var p in d.Parameters) AddType(p);
                    AddType(d.Return);
                    break;
            }
        }
        void ExportFunction(string name)
        {
            functions.Add(name);
            if (!scannedFunctions.Add(name) || !_all.TryGetValue(name, out var f)) return;
            foreach (var p in f.Parameters) AddType(p.Type);
            AddType(f.Return);
            if (f.Kind == FunctionKind.Static) functions.Add(name + "$thunk");
            if (f.Kind == FunctionKind.Constructor)
            {
                functions.Add("$new." + name);
                functions.Add("$construct." + name);
            }
            if (f.Owner is { } owner)
            {
                EnqueueType(owner);
                ExportInitializersOf(owner);
            }
            else if (name.LastIndexOf('.') is > 0 and var dot)
            {
                var beforeParen = name.IndexOf('(') is > 0 and var paren ? name[..paren] : name;
                if (beforeParen.LastIndexOf('.') is > 0 and var ownerDot) ExportInitializersOf(beforeParen[..ownerDot]);
            }
        }

        // Index functions and globals by owner once.
        var functionsByOwner = new Dictionary<string, List<Function>>(StringComparer.Ordinal);
        foreach (var f in module.Functions)
        {
            if (f.Owner is { } owner)
            {
                if (!functionsByOwner.TryGetValue(owner, out var list)) functionsByOwner[owner] = list = [];
                list.Add(f);
            }
            if (IsPublicName(f.Name)) ExportFunction(f.Name);
        }
        var globalsByPrefix = new Dictionary<string, List<Global>>(StringComparer.Ordinal);
        foreach (var g in module.Globals)
        {
            if (g.Name.LastIndexOf('.') is > 0 and var dot)
            {
                var owner = g.Name[..dot];
                if (!globalsByPrefix.TryGetValue(owner, out var list)) globalsByPrefix[owner] = list = [];
                list.Add(g);
            }
            if (IsPublicName(g.Name))
            {
                globals.Add("global." + g.Name);
                AddType(g.Type);
                if (g.Name.LastIndexOf('.') is > 0 and var dot2) ExportInitializersOf(g.Name[..dot2]);
            }
        }
        foreach (var c in module.Classes)
            if (IsPublicName(c.Name)) EnqueueType(c.Name);
        foreach (var s in module.Structs)
            if (IsPublicName(s.Name)) EnqueueType(s.Name);
        foreach (var i in module.Interfaces)
            if (IsPublicName(i.Name)) EnqueueType(i.Name);
        foreach (var name in publicSymbols)
            if (!_classes.ContainsKey(name) && !_structs.ContainsKey(name) && !_interfaceDefs.ContainsKey(name) && !_all.ContainsKey(name))
                EnqueueType(name);

        while (typeQueue.Count > 0)
        {
            var typeName = typeQueue.Dequeue();
            ExportInitializersOf(typeName);
            if (_classes.TryGetValue(typeName, out var cls))
            {
                globals.Add("desc." + typeName);
                if (cls.Def.Base is { } b) EnqueueType(b);
                foreach (var iface in cls.Def.Interfaces) EnqueueType(iface);
                foreach (var slot in cls.Vmt) ExportFunction(slot);
                foreach (var slot in cls.ClassSide) ExportFunction(slot);
                foreach (var impl in cls.Def.Implementations) ExportFunction(impl.Function);
                if (_destructors.TryGetValue(typeName, out var dtor)) ExportFunction(dtor.Name);
                if (!cls.Def.Sealed)
                {
                    functions.Add("__destroy." + typeName);
                    functions.Add("__fields." + typeName);
                    functions.Add("__initfields." + typeName);
                }
                if (functionsByOwner.TryGetValue(typeName, out var owned))
                {
                    var isGenericInst = typeName.Contains('[');
                    foreach (var f in owned)
                        if (isGenericInst || f.Kind is FunctionKind.Constructor or FunctionKind.Virtual || f.Overrides is not null)
                            ExportFunction(f.Name);
                }
                if (typeName.Contains('[') && globalsByPrefix.TryGetValue(typeName, out var instGlobals))
                    foreach (var g in instGlobals)
                    {
                        globals.Add("global." + g.Name);
                        AddType(g.Type);
                    }
            }
            else if (_structs.TryGetValue(typeName, out var st))
            {
                globals.Add("desc.Box.struct." + typeName);
                functions.Add("__nc_retain." + typeName);
                functions.Add("__nc_release." + typeName);
                functions.Add("__nc_end." + typeName);
                foreach (var iface in st.Def.Interfaces) EnqueueType(iface);
                foreach (var field in st.Def.Fields) AddType(field.Type);
                foreach (var impl in st.Def.Implementations) ExportFunction(impl.Function);
                if (functionsByOwner.TryGetValue(typeName, out var owned))
                    foreach (var f in owned) ExportFunction(f.Name);
                if (typeName.Contains('[') && globalsByPrefix.TryGetValue(typeName, out var instGlobals))
                    foreach (var g in instGlobals)
                    {
                        globals.Add("global." + g.Name);
                        AddType(g.Type);
                    }
            }
            else if (_interfaceDefs.TryGetValue(typeName, out var iface))
            {
                globals.Add("desc.I." + typeName);
                foreach (var b in iface.Bases) AddType(b);
                if (functionsByOwner.TryGetValue(typeName, out var owned))
                    foreach (var f in owned)
                    {
                        foreach (var p in f.Parameters) AddType(p.Type);
                        AddType(f.Return);
                        if (f.Kind == FunctionKind.Static && !f.IsAbstract) ExportFunction(f.Name);
                    }
            }
            else
            {
                // Enum (or static class): export its box descriptor and value methods/interfaces if any.
                globals.Add("desc.Box.enum." + typeName);
                foreach (var vm in module.ValueMethods)
                    if (vm.Type is EnumType e && e.Name == typeName) ExportFunction(vm.Function);
                foreach (var vi in module.ValueInterfaces)
                    if (vi.Type is EnumType e && e.Name == typeName)
                    {
                        AddType(vi.Interface);
                        foreach (var impl in vi.Implementations) ExportFunction(impl.Function);
                    }
            }
        }
        return (functions, globals, types, arrays);
    }

    /// <summary>Whether an image exports a global of this name (ExportImage).</summary>
    static bool Exported(string name) =>
        !ImageOwn(name) && (name.StartsWith("desc.", StringComparison.Ordinal)
        || name.StartsWith("global.", StringComparison.Ordinal) || name.StartsWith("table.", StringComparison.Ordinal)
        || name.StartsWith("initialized.", StringComparison.Ordinal) || name.StartsWith("hook.", StringComparison.Ordinal)
        || name.StartsWith("__nc_", StringComparison.Ordinal) && !name.StartsWith("__nc_map.", StringComparison.Ordinal) && !name.StartsWith("__nc_fixups", StringComparison.Ordinal)
            && !name.StartsWith("__nc_abi.", StringComparison.Ordinal) && name != "__nc_core_started"
            && name != "__nc_library_started" && name != "__nc_library_stopped");

    /// <summary>__nc_abi's type: { the ABI version, the layout hash in 64 hexadecimal digits }, 72 bytes, words aligned.</summary>
    IntPtr AbiType => LLVMStructTypeInContext(context, [_i64, LLVMArrayType2(_i8, 64)], 2, 0);

    /// <summary>__nc_abi's value for an ABI version and a layout hash of 64 hexadecimal digits.</summary>
    IntPtr AbiValue(int version, string layoutHash) => LLVMConstStructInContext(context,
        [LLVMConstInt(_i64, (ulong)version, 0), LLVMConstArray2(_i8, [.. System.Text.Encoding.ASCII.GetBytes(layoutHash).Select(c => LLVMConstInt(_i8, c, 0))], 64)], 2, 0);

    /// <summary>
    /// A library's __nc_abi (BackendImage.Library): the ABI version and the layout hash its .nlib names, which ExportImage
    /// exports for the starts of the images that import from it (EmitAbiCheck). Made after ImportFromImages, so that it stays
    /// its own where a library it binds exports one too. None where it has no layout hash.
    /// </summary>
    void EmitLibraryAbi(int version, string layoutHash)
    {
        if (layoutHash.Length != 64) return;
        var abi = LLVMAddGlobal(llvmModule, AbiType, "__nc_abi");
        LLVMSetLinkage(abi, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(abi, 1);
        LLVMSetInitializer(abi, AbiValue(version, layoutHash));
    }

    /// <summary>
    /// The check of a library's DLL at an image's start (EmitImagesStart; the object ABI draft's question 5): its __nc_abi
    /// compared word by word with what the image was built against; a DLL of another ABI version or layout fails fast, as
    /// Environment.FailFast does (FailFastArguments), the DLL's name and both layouts written to the standard error first.
    /// </summary>
    void EmitAbiCheck(IntPtr b, BackendLibraryImage image)
    {
        var actual = LLVMAddGlobal(llvmModule, AbiType, ImageSymbol(image.Module, "__nc_abi"));
        MarkImported(actual);
        var expected = LLVMAddGlobal(llvmModule, AbiType, "__nc_abi.expected." + image.Module);
        LLVMSetLinkage(expected, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(expected, 1);
        LLVMSetInitializer(expected, AbiValue(image.AbiVersion, image.LayoutHash));
        var differences = IntPtr.Zero;
        for (int i = 0; i < 9; i++)
        {
            var difference = LLVMBuildXor(b, LLVMBuildLoad2(b, _i64, At(b, actual, i * 8), ""), LLVMBuildLoad2(b, _i64, At(b, expected, i * 8), ""), "");
            differences = differences == IntPtr.Zero ? difference : LLVMBuildOr(b, differences, difference, "");
        }
        var function = LLVMGetBasicBlockParent(LLVMGetInsertBlock(b));
        var other = BlockOf(function, "abi.other");
        var same = BlockOf(function, "abi.same");
        LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.NE, differences, LLVMConstInt(_i64, 0, 0), ""), other, same);
        LLVMPositionBuilderAtEnd(b, other);
        var ext = _isMachO ? ".dylib" : _isElf ? ".so" : ".dll";
        var kind = _isMachO ? "dylib" : _isElf ? "shared object" : "DLL";
        var message = System.Text.Encoding.ASCII.GetBytes($"Process terminated. {image.Module}{ext} is not the {kind} this image was built against, of ABI version {image.AbiVersion} and layout {image.LayoutHash}: its layout is ");
        var text = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)message.Length), "__nc_abi.message." + image.Module);
        LLVMSetLinkage(text, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(text, 1);
        LLVMSetInitializer(text, LLVMConstArray2(_i8, [.. message.Select(c => LLVMConstInt(_i8, c, 0))], (ulong)message.Length));
        var end = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, 3), "__nc_abi.end." + image.Module);
        LLVMSetLinkage(end, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(end, 1);
        LLVMSetInitializer(end, LLVMConstArray2(_i8, [LLVMConstInt(_i8, '.', 0), LLVMConstInt(_i8, 13, 0), LLVMConstInt(_i8, 10, 0)], 3));
        WriteStandardError(b, text, (uint)message.Length);
        WriteStandardError(b, At(b, actual, 8), 64);
        WriteStandardError(b, end, 3);
        EmitFailFastTermination(b);
        LLVMBuildUnreachable(b);
        LLVMPositionBuilderAtEnd(b, same);
    }

    /// <summary>Bytes written to the standard error (GetStdHandle/WriteFile on Windows, write(2) on Mach-O), at an image's start.</summary>
    void WriteStandardError(IntPtr b, IntPtr bytes, uint length) => OsWriteStderr(b, bytes, LLVMConstInt(_i32, length, 0));

    /// <summary>
    /// What a client image's entry does first (BackendImage.Client), and a library's start (EmitLibraryStart): the words of its
    /// constants that refer to other images' data patched (__nc_fixups); a client's program functions stored in the core's
    /// hooks; the core started (__nc_core_start); then each library's image it imports from started (__nc_library_start), each
    /// of which starts those it binds first: all before its own initializers.
    /// </summary>
    void EmitImagesStart(IntPtr b)
    {
        // The libraries' DLLs checked first: one of another layout must not run (TO-DO "Modules: The DLL Gate (M11)").
        foreach (var image in _images)
            if (image.LayoutHash.Length == 64 && image.Exports.Contains("__nc_abi")) EmitAbiCheck(b, image);
        var type = LLVMFunctionType(_void, [], 0, 0);
        _fixups = LLVMAddFunction(llvmModule, "__nc_fixups", type);
        LLVMSetLinkage(_fixups, LlvmLinkage.Internal);
        LLVMBuildCall2(b, type, _fixups, [], 0, "");
        if (_image == BackendImage.Client)
            foreach (var name in _programOwn.Keys)
                if (_coreExports.Contains("hook." + name))
                {
                    var hook = LLVMAddGlobal(llvmModule, _ptr, ImageSymbol(CoreModule, "hook." + name));
                    MarkImported(hook);
                    LLVMBuildStore(b, _functions[name].Value, hook);
                }
        LLVMBuildCall2(b, type, ImportedFunction(CoreModule, "__nc_core_start", type), [], 0, "");
        if (UsesRegions)
        {
            var register = RegionRegisterImage();
            LLVMBuildCall2(b, register.Type, register.Function, [RegionImageGlobal()], 1, "");
        }
        foreach (var image in _images)
            if (image.Exports.Contains("__nc_library_start"))
                LLVMBuildCall2(b, type, ImportedFunction(image.Module, "__nc_library_start", type), [], 0, "");
    }

    /// <summary>
    /// A client's or a library's imports from the core's image and the libraries' (BackendImage.Client, BackendImage.Library),
    /// once the module is lowered as a whole program: each function and global it defined that one of them exports is replaced
    /// by that image's (ImporterOf; a function imported, which LLVM calls and takes the address of through the import table,
    /// ImportedFunction; a global imported, which LLVM reads through the import table), and each word of a constant that held
    /// such a function's or global's address is null, patched at start (EmitFixups), as are the words that held a function the
    /// module declared imported from the start (LowerModule, Constructing): so the image's VMTs and tables hold another image's
    /// function at its own address there, as that image's do, and a delegate made through either is the same. The module's
    /// globals by their HNIR names (_globals) name the imports from then on, never the globals deleted, which FinishDebug reads.
    /// </summary>
    void ImportFromImages()
    {
        // A function whose frame an outlined filter or finally reaches stays the client's own: llvm.localrecover needs it here.
        var reached = Recovering.Select(r => r.Parent).ToHashSet();
        var functions = new List<IntPtr>();
        for (var f = LLVMGetFirstFunction(llvmModule); f != IntPtr.Zero; f = LLVMGetNextFunction(f))
            if (LLVMIsDeclaration(f) == 0 && LLVMGetLinkage(f) == LlvmLinkage.Internal && !reached.Contains(f) && NameOf(f) is var name
                && !_programFunctions.Contains(name) && ImporterOf(name) is not null)
                functions.Add(f);
        foreach (var f in functions)
        {
            var name = NameOf(f);
            var owner = ImporterOf(name)!;
            LLVMSetValueName2(f, "", 0);
            var import = ImportedFunction(owner, name, LLVMGlobalGetValueType(f));
            LLVMReplaceAllUsesWith(f, import);
            LLVMDeleteFunction(f);
        }
        var globals = new List<IntPtr>();
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
            if (LLVMIsDeclaration(g) == 0 && LLVMGetLinkage(g) == LlvmLinkage.Internal && LLVMIsThreadLocal(g) == 0 && ImporterOf(NameOf(g)) is not null) globals.Add(g);
        var imported = new Dictionary<IntPtr, IntPtr>();
        foreach (var g in globals)
        {
            var name = NameOf(g);
            var owner = ImporterOf(name)!;
            LLVMSetValueName2(g, "", 0);
            var import = LLVMAddGlobal(llvmModule, LLVMGlobalGetValueType(g), ImageSymbol(owner, name));
            MarkImported(import);
            LLVMReplaceAllUsesWith(g, import);
            LLVMDeleteGlobal(g);
            imported[g] = import;
        }
        foreach (var (name, known) in _globals.ToList())
            if (imported.TryGetValue(known.Global, out var import)) _globals[name] = (import, known.Type);
        var fixups = new List<(IntPtr Global, ulong Offset, IntPtr Import, long Addend)>();
        for (var g = LLVMGetFirstGlobal(llvmModule); g != IntPtr.Zero; g = LLVMGetNextGlobal(g))
        {
            if (LLVMIsDeclaration(g) != 0) continue;
            var initializer = LLVMGetInitializer(g);
            if (initializer == IntPtr.Zero) continue;
            var found = new List<(ulong Offset, IntPtr Import, long Addend)>();
            var patched = Patched(initializer, LLVMGlobalGetValueType(g), 0, found);
            if (found.Count == 0) continue;
            LLVMSetInitializer(g, patched);
            LLVMSetGlobalConstant(g, 0);
            foreach (var (offset, import, addend) in found) fixups.Add((g, offset, import, addend));
        }
        EmitFixups(fixups);
    }

    /// <summary>Whether a value is another image's function or global, imported (ImportedFunction, ImportFromImages).</summary>
    bool Imported(IntPtr value) =>
        _importedValues.Contains(value)
        || (!_isPosix && LLVMIsAGlobalValue(value) != IntPtr.Zero && LLVMGetDLLStorageClass(value) == DllImport);

    /// <summary>
    /// A constant of the type at an offset in its global, with each word that held an imported function's or global's address, or
    /// an address in an imported global (a getelementptr of it, or of one of those, as a counted base's tagged descriptor is of
    /// its descriptor's word 0 in its prefixed global, ClassSide), null instead, each found with its offset and addend. In a
    /// constant the address of an imported function would be the import library's thunk in this image, not the function's own.
    /// </summary>
    IntPtr Patched(IntPtr constant, IntPtr type, ulong offset, List<(ulong Offset, IntPtr Import, long Addend)> found)
    {
        if (Imported(constant))
        {
            found.Add((offset, constant, 0));
            return LLVMConstNull(type);
        }
        if (InImported(constant) is (var import, var addend))
        {
            found.Add((offset, import, addend));
            return LLVMConstNull(type);
        }
        var kind = LLVMGetTypeKind(type);
        var isStruct = kind == StructKind && LLVMIsAConstantStruct(constant) != IntPtr.Zero;
        if (!isStruct && !(kind == ArrayKind && LLVMIsAConstantArray(constant) != IntPtr.Zero)) return constant;
        var count = (uint)LLVMGetNumOperands(constant);
        var element = isStruct ? IntPtr.Zero : LLVMGetElementType(type);
        var size = isStruct ? 0 : LayoutSize(element);
        IntPtr[]? changed = null;
        for (uint i = 0; i < count; i++)
        {
            var part = LLVMGetOperand(constant, i);
            var patched = isStruct ? Patched(part, LLVMStructGetTypeAtIndex(type, i), offset + LayoutOffset(type, i), found)
                : Patched(part, element, offset + i * size, found);
            if (patched == part) continue;
            if (changed is null)
            {
                changed = new IntPtr[count];
                for (uint j = 0; j < count; j++) changed[j] = LLVMGetOperand(constant, j);
            }
            changed[i] = patched;
        }
        return changed is null ? constant : isStruct ? LLVMConstNamedStruct(type, changed, count) : LLVMConstArray2(element, changed, count);
    }

    /// <summary>
    /// The imported global a constant getelementptr addresses in, through any getelementptrs nested as its base, and the sum of
    /// their byte offsets (Patched); none where the innermost base is not imported, or the constant is no getelementptr.
    /// </summary>
    (IntPtr Import, long Addend)? InImported(IntPtr constant)
    {
        long addend = 0;
        while (LLVMIsAConstantExpr(constant) != IntPtr.Zero && LLVMGetConstOpcode(constant) == GetElementPtrOpcode)
        {
            addend += GepOffset(constant);
            constant = LLVMGetOperand(constant, 0);
            if (Imported(constant)) return (constant, addend);
        }
        return null;
    }

    /// <summary>The byte offset a constant getelementptr adds to its base.</summary>
    long GepOffset(IntPtr gep)
    {
        var type = LLVMGetGEPSourceElementType(gep);
        var operands = (uint)LLVMGetNumOperands(gep);
        var offset = LLVMConstIntGetSExtValue(LLVMGetOperand(gep, 1)) * (long)LayoutSize(type);
        for (uint i = 2; i < operands; i++)
        {
            var index = LLVMConstIntGetSExtValue(LLVMGetOperand(gep, i));
            if (LLVMGetTypeKind(type) == StructKind)
            {
                offset += (long)LayoutOffset(type, (uint)index);
                type = LLVMStructGetTypeAtIndex(type, (uint)index);
            }
            else
            {
                type = LLVMGetElementType(type);
                offset += index * (long)LayoutSize(type);
            }
        }
        return offset;
    }

    /// <summary>
    /// __nc_fixups' body: each imported function's or global's address read once from the import table, then each word a fixup
    /// names set to its import's address and addend, from a constant table of { word's address, import's number, addend }.
    /// </summary>
    void EmitFixups(List<(IntPtr Global, ulong Offset, IntPtr Import, long Addend)> fixups)
    {
        if (_fixups == IntPtr.Zero) return;
        var imports = new List<IntPtr>();
        var numbers = new Dictionary<IntPtr, int>();
        foreach (var f in fixups)
            if (!numbers.ContainsKey(f.Import))
            {
                numbers[f.Import] = imports.Count;
                imports.Add(f.Import);
            }
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(_fixups, "entry");
            LLVMPositionBuilderAtEnd(b, entry);
            if (fixups.Count == 0)
            {
                LLVMBuildRetVoid(b);
                return;
            }
            var valuesType = LLVMArrayType2(_ptr, (ulong)imports.Count);
            var values = LLVMAddGlobal(llvmModule, valuesType, "__nc_fixups.values");
            LLVMSetLinkage(values, LlvmLinkage.Internal);
            LLVMSetInitializer(values, LLVMConstNull(valuesType));
            var entryType = LLVMStructTypeInContext(context, [_ptr, _iptr, _iptr], 3, 0);
            var rows = new IntPtr[fixups.Count];
            for (int i = 0; i < fixups.Count; i++)
            {
                var (global, offset, import, addend) = fixups[i];
                rows[i] = LLVMConstStructInContext(context, [LLVMConstInBoundsGEP2(_i8, global, [PtrUInt(offset)], 1),
                    PtrInt(numbers[import]), PtrInt(addend)], 3, 0);
            }
            var tableType = LLVMArrayType2(entryType, (ulong)rows.Length);
            var table = LLVMAddGlobal(llvmModule, tableType, "__nc_fixups.table");
            LLVMSetLinkage(table, LlvmLinkage.Internal);
            LLVMSetGlobalConstant(table, 1);
            LLVMSetInitializer(table, LLVMConstArray2(entryType, rows, (ulong)rows.Length));
            for (int j = 0; j < imports.Count; j++)
                LLVMBuildStore(b, imports[j], LLVMBuildGEP2(b, _ptr, values, [PtrInt(j)], 1, ""));
            var loop = BlockOf(_fixups, "loop");
            var body = BlockOf(_fixups, "body");
            var done = BlockOf(_fixups, "done");
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var k = LLVMBuildPhi(b, _iptr, "");
            LLVMBuildCondBr(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, k, PtrInt(rows.Length), ""), body, done);
            LLVMPositionBuilderAtEnd(b, body);
            var row = LLVMBuildGEP2(b, entryType, table, [k], 1, "");
            var slot = LLVMBuildLoad2(b, _ptr, row, "");
            var number = LLVMBuildLoad2(b, _iptr, At(b, row, _ptrSize), "");
            var add = LLVMBuildLoad2(b, _iptr, At(b, row, 2 * _ptrSize), "");
            var value = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, values, [number], 1, ""), "");
            LLVMBuildStore(b, LLVMBuildGEP2(b, _i8, value, [add], 1, ""), slot);
            var next = LLVMBuildAdd(b, k, PtrInt(1), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(k, [PtrInt(0), next], [entry, body], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
    }
}
