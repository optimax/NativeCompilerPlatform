// Regions (Documents/architecture/compiler-ownership-v1-draft.md; TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)"):
// a region is address space reserved for the class objects a thread makes while the region is its current one, each
// object after a 16-byte header that holds its size, allocated by moving a pointer and committed 4 MB at a time. A
// region's objects are freed together (RegionCall Free): each is finalized as Free finalizes one (its destructor chain and
// its counted fields), then every reference to one of them outside the region is cleared, in the statics, in each
// thread's thread-locals, in the process heap's blocks that are the program's objects and in the other regions' objects,
// reading only the words that are references (each descriptor's reference map: TO-DO "Runtime: Precise Escape Scans"),
// so that a cache or a pool that kept one finds none instead of freed memory (a static an initializer gave an object
// finds that one again: RegionRestore); then the address space is released. Counted objects (strings, arrays, boxes, delegates,
// counted classes) stay on the process heap, counted as before, and so do the exceptions the runtime throws and the
// objects a first-use initializer makes (LowerFunction), which outlive any region. A region's objects are made by the
// threads whose current region it is, each in chunks the region gives it; a thread started, or a task run, while it is
// current holds it and makes its objects in it (RegionOp.Hold; the core's Thread and thread pool), and its free waits
// until every hold is released (TO-DO "Runtime: Regions Across Threads").
using NativeCompiler.Hnir;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>The address space a region reserves (64 GB on 64-bit, 64 MB on Win32 x86), and how much more of it a region commits at a time.</summary>
    ulong RegionReserve => _isX86 ? 64UL << 20 : 1UL << 36;
    const ulong RegionCommit = 1UL << 22;

    /// <summary>
    /// The chunk a region gives a thread that makes objects in it (RegionAlloc), from the region's base: a region's next
    /// free byte is always at a chunk's start, and what a thread's objects leave of its chunk stays zero.
    /// </summary>
    const ulong RegionChunk = 1UL << 16;

    /// <summary>
    /// A region's record, on the process heap: its base, the next free byte, the end of what is committed, the end of what is
    /// reserved, the next of the live regions, whether it is being freed (its objects' Free then does nothing), its number
    /// (unique in the process, so that a thread's chunk is never taken for a later region's whose record has the same
    /// address), how many holds it has (RegionOp.Hold), and the lock under which it gives chunks (a slim reader/writer lock).
    /// </summary>
    const int RegionBase = 0, RegionNext = 8, RegionCommitted = 16, RegionReserved = 24, RegionLink = 32, RegionFreeing = 40, RegionId = 48,
        RegionHolds = 56, RegionLock = 64, RegionRecord = 72;

    /// <summary>A thread's chunk (RegionChunkOf): the number of its region, its next free byte and its end.</summary>
    const int ChunkId = 0, ChunkNext = 8, ChunkEnd = 16;

    /// <summary>
    /// How many references cleared a program reports under BackendOptions.Trace, of each kind of place (the image, the heap,
    /// a region, a static given back): the heap's thousands do not hide the statics, where caches are.
    /// </summary>
    const ulong RegionReportLimit = 200;

    /// <summary>The local in which a first-use initializer keeps the thread's current region while it runs with none (LowerFunction).</summary>
    const string RegionSaved = "$region.saved";

    /// <summary>An image's region registration record (__nc_region_image): linked into NativeCore's __nc_region_images list at start.</summary>
    int ImageNext => 0;
    int ImageRegistered => _ptrSize;
    int ImageOrigin => 2 * _ptrSize;
    int ImageDescriptorsBegin => 3 * _ptrSize;
    int ImageDescriptorsEnd => 4 * _ptrSize;
    int ImageMapsBegin => 5 * _ptrSize;
    int ImageMapsEnd => 6 * _ptrSize;
    int ImageStaticTable => 7 * _ptrSize;
    int ImageStaticCount => 8 * _ptrSize;
    int ImageSlotTable => 9 * _ptrSize;
    int ImageSlotCount => 10 * _ptrSize;
    int ImageScanThreads => 11 * _ptrSize;

    IntPtr _regionCurrent, _regionList, _regionsLock, _regionIds, _regionChunk, _regionReports, _regionSlotTable, _regionSlotCount, _regionStaticTable, _regionStaticCount, _tlsIndex, _threads, _threadsLock, _threadLink;
    IntPtr _regionImages, _regionImage, _regionImageType;
    (IntPtr Function, IntPtr Type) _regionNew, _regionAlloc, _regionAllocCurrent, _regionCurrentGet, _regionUse, _regionHold, _regionRelease, _regionOf, _regionFree, _regionRegisterImage, _regionScanObject, _regionScanObjects, _regionScanThread, _regionScanImageThreads, _regionRestore, _committed;

    /// <summary>
    /// Each static of a class's type (not a counted one) that an initializer assigns, and its shadow, which holds what the
    /// initializer gave it: freeing a region gives that back to a static that refers to one of its objects (RegionRestore),
    /// so that a cache a program replaces as it grows (an immutable dictionary that starts empty) is as it was before.
    /// </summary>
    readonly Dictionary<string, (IntPtr Static, IntPtr Initial)> _regionStatics = new(StringComparer.Ordinal);

    /// <summary>
    /// The shadow of a static that an initializer assigns (Statement), made when first needed; none where the module
    /// uses no regions, for a thread-local, and for a static of any other type than a class that is not counted: what the
    /// initializer gave such a one is made outside any region (LowerFunction) and never freed, but a counted one may be.
    /// </summary>
    IntPtr? InitialOf(string name)
    {
        if (!UsesRegions || _threadLocals.Contains(name)) return null;
        if (_regionStatics.TryGetValue(name, out var known)) return known.Initial;
        var (global, type) = _globals[name];
        if (type is not ClassType || IsCountedType(type)) return null;
        var initial = RuntimeGlobal("initial." + name, _ptr, LLVMConstNull(_ptr));
        _regionStatics[name] = (global, initial);
        return initial;
    }

    /// <summary>
    /// Whether the module uses regions: in a single-module executable, where it makes one (RegionCall New); in NativeCore.dll,
    /// always, so that libraries and clients can create and free regions across images; in a library or client, where the core's
    /// DLL exports the region runtime (__nc_region_new).
    /// </summary>
    bool UsesRegions => _image == BackendImage.Core || (_image is BackendImage.Client or BackendImage.Library ? _coreExports.Contains("__nc_region_new") : Survey.MakesRegion);

    /// <summary>Whether regions span separately linked images (Core, Library, Client).</summary>
    bool MultiImageRegions => UsesRegions && _image != BackendImage.Executable;

    /// <summary>
    /// Whether this image's descriptors in .ncdesc must be writable: Library and Client images patch imported pointers inside
    /// descriptors at start (EmitFixups), which clears GlobalConstant; keeping every descriptor and both .ncdesc markers
    /// writable ensures lld-link merges .ncdesc$a, .ncdesc$m, and .ncdesc$z into one section rather than splitting RO and RW.
    /// </summary>
    bool DescriptorsWritable => _image is BackendImage.Client or BackendImage.Library;

    /// <summary>A region runtime function imported from NativeCore.dll by a Library or Client image.</summary>
    (IntPtr Function, IntPtr Type) ImportedCoreRegion(string name, IntPtr returnType, IntPtr[] parameters)
    {
        var type = LLVMFunctionType(returnType, parameters, (uint)parameters.Length, 0);
        return (ImportedFunction(CoreModule, name, type), type);
    }

    /// <summary>The linked list of registered images in NativeCore.dll (each an ImageRegionInfo global).</summary>
    IntPtr RegionImages => _regionImages != IntPtr.Zero ? _regionImages : _regionImages = RuntimeGlobal("__nc_region_images", _ptr, LLVMConstNull(_ptr));

    /// <summary>The LLVM struct type of an image's __nc_region_image registration record.</summary>
    IntPtr RegionImageType => _regionImageType != IntPtr.Zero ? _regionImageType
        : _regionImageType = LLVMStructTypeInContext(context, [_ptr, _iptr, _ptr, _ptr, _ptr, _ptr, _ptr, _ptr, _iptr, _ptr, _iptr, _ptr], 12, 0);

    /// <summary>This image's __nc_region_image record, registered with NativeCore.dll at start and initialized by CompleteRegionImage.</summary>
    IntPtr RegionImageGlobal()
    {
        if (_regionImage != IntPtr.Zero) return _regionImage;
        _regionImage = LLVMAddGlobal(llvmModule, RegionImageType, "__nc_region_image");
        LLVMSetLinkage(_regionImage, LlvmLinkage.Internal);
        LLVMSetInitializer(_regionImage, LLVMConstNull(RegionImageType));
        return _regionImage;
    }

    /// <summary>The address of this thread's current region, a thread-local (null: none).</summary>
    IntPtr RegionCurrent(IntPtr b)
    {
        if (_regionCurrent == IntPtr.Zero)
        {
            _regionCurrent = LLVMAddGlobal(llvmModule, _ptr, "__nc_region_current");
            LLVMSetLinkage(_regionCurrent, LlvmLinkage.Internal);
            LLVMSetInitializer(_regionCurrent, LLVMConstNull(_ptr));
            LLVMSetThreadLocal(_regionCurrent, 1);
        }
        return LLVMBuildCall2(b, LLVMFunctionType(_ptr, [_ptr], 1, 0), Intrinsic("llvm.threadlocal.address", [_ptr]), [_regionCurrent], 1, "");
    }

    /// <summary>The first of the live regions, each linked to the next by its record.</summary>
    IntPtr RegionList => _regionList != IntPtr.Zero ? _regionList : _regionList = RuntimeGlobal("__nc_region_list", _ptr, LLVMConstNull(_ptr));

    /// <summary>
    /// The lock of the live regions' list (a slim reader/writer lock): taken shared to read the list (RegionOf, the other
    /// regions a free scans), exclusively to change it (RegionNew, RegionFree), so that no record is freed while read.
    /// </summary>
    IntPtr RegionsLock => _regionsLock != IntPtr.Zero ? _regionsLock : _regionsLock = RuntimeGlobal("__nc_regions_lock", _ptr, LLVMConstNull(_ptr));

    /// <summary>The number of the last region made (RegionNew, under RegionsLock).</summary>
    IntPtr RegionIds => _regionIds != IntPtr.Zero ? _regionIds : _regionIds = RuntimeGlobal("__nc_region_ids", _i64, Bytes(0));

    /// <summary>
    /// The thread's chunk of a region (ChunkId, ChunkNext, ChunkEnd), a thread-local: the objects the thread makes in that
    /// region while it has room (RegionAlloc). A region's number never comes again, so a chunk of a freed region is never used.
    /// </summary>
    IntPtr RegionChunkOf
    {
        get
        {
            if (_regionChunk != IntPtr.Zero) return _regionChunk;
            var type = LLVMArrayType2(_i64, 3);
            _regionChunk = LLVMAddGlobal(llvmModule, type, "__nc_region_chunk");
            LLVMSetLinkage(_regionChunk, LlvmLinkage.Internal);
            LLVMSetInitializer(_regionChunk, LLVMConstNull(type));
            LLVMSetThreadLocal(_regionChunk, 1);
            return _regionChunk;
        }
    }

    /// <summary>How many references cleared the program has reported, of each kind of place (ReportCleared).</summary>
    IntPtr RegionReports => _regionReports != IntPtr.Zero ? _regionReports
        : _regionReports = RuntimeGlobal("__nc_region_reports", LLVMArrayType2(_i64, 4), LLVMConstNull(LLVMArrayType2(_i64, 4)));

    IntPtr RuntimeGlobal(string name, IntPtr type, IntPtr initial)
    {
        var global = LLVMAddGlobal(llvmModule, type, name);
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetInitializer(global, initial);
        return global;
    }

    IntPtr LlvmModule => llvmModule;

    IntPtr Bytes(ulong value) => LLVMConstInt(_i64, value, 0);

    IntPtr Word(IntPtr b, IntPtr p, int offset, IntPtr type) => LLVMBuildLoad2(b, type, At(b, p, offset), "");

    void SetWord(IntPtr b, IntPtr p, int offset, IntPtr value) => LLVMBuildStore(b, value, At(b, p, offset));

    IntPtr Offset(IntPtr b, IntPtr p, IntPtr bytes) => LLVMBuildGEP2(b, _i8, p, [bytes], 1, "");

    IntPtr Address(IntPtr b, IntPtr value) => LLVMBuildIntToPtr(b, value, _ptr, "");

    IntPtr Integer(IntPtr b, IntPtr pointer) => LLVMBuildPtrToInt(b, pointer, _i64, "");

    IntPtr Compare(IntPtr b, LlvmIntPredicate predicate, IntPtr left, IntPtr right) => LLVMBuildICmp(b, predicate, left, right, "");

    /// <summary>__nc_region_new(): a new region, at the head of the live ones; a region that cannot be reserved traps.</summary>
    (IntPtr Function, IntPtr Type) RegionNew()
    {
        if (_regionNew.Function != IntPtr.Zero) return _regionNew;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionNew = ImportedCoreRegion("__nc_region_new", _ptr, []);
        _regionNew = RuntimeFunction("__nc_region_new", _ptr, []);
        var fn = _regionNew.Function;
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var made = BlockOf(fn, "made");
            var failed = BlockOf(fn, "failed");
            LLVMPositionBuilderAtEnd(b, entry);
            if (_isPosix && ThreadSlots().Count > 0) CallIn(b, PosixRegisterThread());
            var record = _isPosix
                ? CallIn(b, PosixImport("calloc"), Bytes(1), Bytes(RegionRecord))
                : CallIn(b, Import("HeapAlloc"), CallIn(b, Import("GetProcessHeap")), LLVMConstInt(_i32, 8 /* HEAP_ZERO_MEMORY */, 0), PtrInt(RegionRecord));
            var reserved = OsVirtualReserve(b, Bytes(RegionReserve));
            LLVMBuildCondBr(b, LLVMBuildOr(b, LLVMBuildIsNull(b, record, ""), LLVMBuildIsNull(b, reserved, ""), ""), failed, made);
            LLVMPositionBuilderAtEnd(b, failed);
            TrapIn(b);
            LLVMPositionBuilderAtEnd(b, made);
            SetWord(b, record, RegionBase, reserved);
            SetWord(b, record, RegionNext, reserved);
            SetWord(b, record, RegionCommitted, reserved);
            SetWord(b, record, RegionReserved, Offset(b, reserved, Bytes(RegionReserve)));
            OsLockExclusive(b, RegionsLock);
            var id = LLVMBuildAdd(b, LLVMBuildLoad2(b, _i64, RegionIds, ""), Bytes(1), "");
            LLVMBuildStore(b, id, RegionIds);
            SetWord(b, record, RegionId, id);
            SetWord(b, record, RegionLink, LLVMBuildLoad2(b, _ptr, RegionList, ""));
            LLVMBuildStore(b, record, RegionList);
            OsUnlockExclusive(b, RegionsLock);
            LLVMBuildRet(b, record);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionNew;
    }

    /// <summary>
    /// __nc_region_alloc(region, size): a zeroed object of size bytes in the region, after its header, which holds the size;
    /// null where the region's address space or the machine's memory is used up (the caller then takes the process heap).
    /// The object is placed in the thread's chunk of the region (RegionChunkOf), and where that has no room, in a new chunk
    /// the region gives the thread under its lock; an object larger than a quarter of a chunk takes chunks of its own.
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionAlloc()
    {
        if (_regionAlloc.Function != IntPtr.Zero) return _regionAlloc;
        _regionAlloc = RuntimeFunction("__nc_region_alloc", _ptr, [_ptr, _i64]);
        var fn = _regionAlloc.Function;
        var record = LLVMGetParam(fn, 0);
        var size = LLVMGetParam(fn, 1);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var cached = BlockOf(fn, "cached");
            var bump = BlockOf(fn, "bump");
            var refill = BlockOf(fn, "refill");
            var grow = BlockOf(fn, "grow");
            var commit = BlockOf(fn, "commit");
            var committed = BlockOf(fn, "committed");
            var taken = BlockOf(fn, "taken");
            var small = BlockOf(fn, "small");
            var large = BlockOf(fn, "large");
            var fail = BlockOf(fn, "fail");
            LLVMPositionBuilderAtEnd(b, entry);
            var total = LLVMBuildAdd(b, Bytes(16), LLVMBuildAnd(b, LLVMBuildAdd(b, size, Bytes(15), ""), Bytes(~15UL), ""), "");
            var chunk = ThreadLocalAddress(b, RegionChunkOf);
            var id = Word(b, record, RegionId, _i64);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, Word(b, chunk, ChunkId, _i64), id), cached, refill);

            // The thread's chunk of this region, where the object fits.
            LLVMPositionBuilderAtEnd(b, cached);
            var p = Word(b, chunk, ChunkNext, _i64);
            var end = LLVMBuildAdd(b, p, total, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, end, Word(b, chunk, ChunkEnd, _i64)), bump, refill);
            LLVMPositionBuilderAtEnd(b, bump);
            LLVMBuildStore(b, size, Address(b, p));
            SetWord(b, chunk, ChunkNext, end);
            LLVMBuildRet(b, Address(b, LLVMBuildAdd(b, p, Bytes(16), "")));

            // A new chunk from the region, or chunks of its own for a large object, committed 4 MB at a time.
            LLVMPositionBuilderAtEnd(b, refill);
            if (_isPosix && ThreadSlots().Count > 0) CallIn(b, PosixRegisterThread());
            var isLarge = Compare(b, LlvmIntPredicate.UGT, total, Bytes(RegionChunk / 4));
            var bytes = LLVMBuildSelect(b, isLarge, LLVMBuildAnd(b, LLVMBuildAdd(b, total, Bytes(RegionChunk - 1), ""), Bytes(~(RegionChunk - 1)), ""), Bytes(RegionChunk), "");
            var regionLock = At(b, record, RegionLock);
            OsLockExclusive(b, regionLock);
            var start = Integer(b, Word(b, record, RegionNext, _ptr));
            var stop = LLVMBuildAdd(b, start, bytes, "");
            var committedEnd = Word(b, record, RegionCommitted, _ptr);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, stop, Integer(b, committedEnd)), taken, grow);
            LLVMPositionBuilderAtEnd(b, grow);
            var reservedEnd = Integer(b, Word(b, record, RegionReserved, _ptr));
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.UGT, stop, reservedEnd), fail, commit);
            LLVMPositionBuilderAtEnd(b, commit);
            var wanted = LLVMBuildAnd(b, LLVMBuildAdd(b, stop, Bytes(RegionCommit - 1), ""), Bytes(~(RegionCommit - 1)), "");
            var limit = LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.UGT, wanted, reservedEnd), reservedEnd, wanted, "");
            var made = OsVirtualCommit(b, committedEnd, LLVMBuildSub(b, limit, Integer(b, committedEnd), ""));
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, made, ""), fail, committed);
            LLVMPositionBuilderAtEnd(b, committed);
            SetWord(b, record, RegionCommitted, Address(b, limit));
            LLVMBuildBr(b, taken);
            LLVMPositionBuilderAtEnd(b, taken);
            SetWord(b, record, RegionNext, Address(b, stop));
            OsUnlockExclusive(b, regionLock);
            LLVMBuildStore(b, size, Address(b, start));
            LLVMBuildCondBr(b, isLarge, large, small);
            LLVMPositionBuilderAtEnd(b, small);
            SetWord(b, chunk, ChunkId, id);
            SetWord(b, chunk, ChunkNext, LLVMBuildAdd(b, start, total, ""));
            SetWord(b, chunk, ChunkEnd, stop);
            LLVMBuildRet(b, Address(b, LLVMBuildAdd(b, start, Bytes(16), "")));
            LLVMPositionBuilderAtEnd(b, large);
            LLVMBuildRet(b, Address(b, LLVMBuildAdd(b, start, Bytes(16), "")));

            LLVMPositionBuilderAtEnd(b, fail);
            OsUnlockExclusive(b, regionLock);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionAlloc;
    }

    /// <summary>
    /// Where the walk of a region goes after the header at, whose word is size: past the object, or where the word is 0, the
    /// rest of a chunk that no object filled, to the next chunk.
    /// </summary>
    IntPtr NextInRegion(IntPtr b, IntPtr at, IntPtr size, IntPtr regionBase)
    {
        var pastObject = LLVMBuildAdd(b, at, LLVMBuildAdd(b, Bytes(16), LLVMBuildAnd(b, LLVMBuildAdd(b, size, Bytes(15), ""), Bytes(~15UL), ""), ""), "");
        var nextChunk = LLVMBuildAdd(b, regionBase, LLVMBuildAdd(b, LLVMBuildOr(b, LLVMBuildSub(b, at, regionBase, ""), Bytes(RegionChunk - 1), ""), Bytes(1), ""), "");
        return LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.EQ, size, Bytes(0)), nextChunk, pastObject, "");
    }

    /// <summary>__nc_region_current_get(): this thread's current region pointer (exported by NativeCore.dll).</summary>
    (IntPtr Function, IntPtr Type) RegionCurrentGet()
    {
        if (_regionCurrentGet.Function != IntPtr.Zero) return _regionCurrentGet;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionCurrentGet = ImportedCoreRegion("__nc_region_current_get", _ptr, []);
        _regionCurrentGet = RuntimeFunction("__nc_region_current_get", _ptr, []);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(_regionCurrentGet.Function, "entry"));
            LLVMBuildRet(b, LLVMBuildLoad2(b, _ptr, RegionCurrent(b), ""));
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionCurrentGet;
    }

    /// <summary>__nc_region_use(region): sets this thread's current region pointer (exported by NativeCore.dll).</summary>
    (IntPtr Function, IntPtr Type) RegionUse()
    {
        if (_regionUse.Function != IntPtr.Zero) return _regionUse;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionUse = ImportedCoreRegion("__nc_region_use", _void, [_ptr]);
        _regionUse = RuntimeFunction("__nc_region_use", _void, [_ptr]);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(_regionUse.Function, "entry"));
            LLVMBuildStore(b, LLVMGetParam(_regionUse.Function, 0), RegionCurrent(b));
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionUse;
    }

    /// <summary>__nc_region_hold(region) / __nc_region_release(region): changes a region's hold count (exported by NativeCore.dll).</summary>
    (IntPtr Function, IntPtr Type) RegionHoldOrRelease(bool hold)
    {
        ref var slot = ref (hold ? ref _regionHold : ref _regionRelease);
        if (slot.Function != IntPtr.Zero) return slot;
        var name = hold ? "__nc_region_hold" : "__nc_region_release";
        if (_image is BackendImage.Client or BackendImage.Library) return slot = ImportedCoreRegion(name, _void, [_ptr]);
        slot = RuntimeFunction(name, _void, [_ptr]);
        var fn = slot.Function;
        var held = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var change = BlockOf(fn, "change");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, held, ""), done, change);
            LLVMPositionBuilderAtEnd(b, change);
            LLVMBuildAtomicRMW(b, hold ? LlvmAtomicRmwOp.Add : LlvmAtomicRmwOp.Sub, At(b, held, RegionHolds), Bytes(1),
                LlvmAtomicOrdering.SequentiallyConsistent, 0);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return slot;
    }

    /// <summary>__nc_region_alloc_current(size): allocates zeroed bytes in this thread's current region, or on the process heap.</summary>
    (IntPtr Function, IntPtr Type) RegionAllocCurrent()
    {
        if (_regionAllocCurrent.Function != IntPtr.Zero) return _regionAllocCurrent;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionAllocCurrent = ImportedCoreRegion("__nc_region_alloc_current", _ptr, [_i64]);
        _regionAllocCurrent = RuntimeFunction("__nc_region_alloc_current", _ptr, [_i64]);
        var fn = _regionAllocCurrent.Function;
        var size = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var inRegion = BlockOf(fn, "alloc.region");
            var onHeap = BlockOf(fn, "alloc.heap");
            var failed = BlockOf(fn, "alloc.fail");
            var ok = BlockOf(fn, "alloc.ok");
            LLVMPositionBuilderAtEnd(b, entry);
            var current = LLVMBuildLoad2(b, _ptr, RegionCurrent(b), "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, current, ""), onHeap, inRegion);
            LLVMPositionBuilderAtEnd(b, inRegion);
            var placed = CallIn(b, RegionAlloc(), current, size);
            var placedOk = BlockOf(fn, "alloc.placed");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, placed, ""), onHeap, placedOk);
            LLVMPositionBuilderAtEnd(b, placedOk);
            LLVMBuildRet(b, placed);
            LLVMPositionBuilderAtEnd(b, onHeap);
            var heap = OsHeapAllocZero(b, size);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, heap, ""), failed, ok);
            LLVMPositionBuilderAtEnd(b, failed);
            TrapIn(b);
            LLVMPositionBuilderAtEnd(b, ok);
            LLVMBuildRet(b, heap);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionAllocCurrent;
    }

    /// <summary>__nc_region_register_image(info): registers an image's descriptors, reference maps, statics and thread scanner with NativeCore.dll.</summary>
    (IntPtr Function, IntPtr Type) RegionRegisterImage()
    {
        if (_regionRegisterImage.Function != IntPtr.Zero) return _regionRegisterImage;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionRegisterImage = ImportedCoreRegion("__nc_region_register_image", _void, [_ptr]);
        _regionRegisterImage = RuntimeFunction("__nc_region_register_image", _void, [_ptr]);
        var fn = _regionRegisterImage.Function;
        var info = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var add = BlockOf(fn, "add");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            OsLockExclusive(b, RegionsLock);
            var already = _isX86 ? LLVMBuildZExt(b, Word(b, info, ImageRegistered, _i32), _i64, "") : Word(b, info, ImageRegistered, _i64);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, already, Bytes(0)), done, add);
            LLVMPositionBuilderAtEnd(b, add);
            SetWord(b, info, ImageRegistered, PtrInt(1));
            var head = LLVMBuildLoad2(b, _ptr, RegionImages, "");
            SetWord(b, info, ImageNext, head);
            var store = LLVMBuildStore(b, info, RegionImages);
            LLVMSetOrdering(store, LlvmAtomicOrdering.Release);
            LLVMSetAlignment(store, (uint)_ptrSize);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            OsUnlockExclusive(b, RegionsLock);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionRegisterImage;
    }

    /// <summary>__nc_region_of(p): the live region whose objects p is among; null for any other address.</summary>
    (IntPtr Function, IntPtr Type) RegionOf()
    {
        if (_regionOf.Function != IntPtr.Zero) return _regionOf;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionOf = ImportedCoreRegion("__nc_region_of", _ptr, [_ptr]);
        _regionOf = RuntimeFunction("__nc_region_of", _ptr, [_ptr]);
        var fn = _regionOf.Function;
        var p = LLVMGetParam(fn, 0);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var fastNone = BlockOf(fn, "fast.none");
            var locked = BlockOf(fn, "locked");
            var loop = BlockOf(fn, "loop");
            var test = BlockOf(fn, "test");
            var step = BlockOf(fn, "step");
            var found = BlockOf(fn, "found");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            var peek = LLVMBuildLoad2(b, _ptr, RegionList, "");
            LLVMSetOrdering(peek, LlvmAtomicOrdering.Acquire);
            LLVMSetAlignment(peek, (uint)_ptrSize);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, peek, ""), fastNone, locked);
            LLVMPositionBuilderAtEnd(b, fastNone);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
            LLVMPositionBuilderAtEnd(b, locked);
            OsLockShared(b, RegionsLock);
            var first = LLVMBuildLoad2(b, _ptr, RegionList, "");
            var address = Integer(b, p);
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var region = LLVMBuildPhi(b, _ptr, "region");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, region, ""), none, test);
            LLVMPositionBuilderAtEnd(b, test);
            var inside = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, address, Integer(b, Word(b, region, RegionBase, _ptr))),
                Compare(b, LlvmIntPredicate.ULT, address, Integer(b, Word(b, region, RegionNext, _ptr))), "");
            LLVMBuildCondBr(b, inside, found, step);
            LLVMPositionBuilderAtEnd(b, step);
            var link = Word(b, region, RegionLink, _ptr);
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(region, [first, link], [locked, step], 2);
            LLVMPositionBuilderAtEnd(b, found);
            OsUnlockShared(b, RegionsLock);
            LLVMBuildRet(b, region);
            LLVMPositionBuilderAtEnd(b, none);
            OsUnlockShared(b, RegionsLock);
            LLVMBuildRet(b, LLVMConstNull(_ptr));
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionOf;
    }

    /// <summary>
    /// In fn, where b is: the word at place cleared if it is the address of an object of the region of [regionBase,
    /// regionNext), whose objects' starts the bitmap marks; count, plus one if it was. Under BackendOptions.Trace each is
    /// reported, the first RegionReportLimit of the program's of each kind: the object's type, where the word was (from
    /// origin, the image's base for a static, else null) and in what (kind: 0 the image, 1 the heap, 2 a region). The
    /// builder is left in a block of its own after the check.
    /// </summary>
    IntPtr ClearIn(IntPtr b, IntPtr fn, IntPtr place, IntPtr regionBase, IntPtr regionNext, IntPtr starts, IntPtr origin, IntPtr kind, IntPtr count)
    {
        var check = BlockOf(fn, "check");
        var clear = BlockOf(fn, "clear");
        var after = BlockOf(fn, "after");
        var from = LLVMGetInsertBlock(b);
        var word = _isX86 ? LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, place, ""), _i64, "") : LLVMBuildLoad2(b, _i64, place, "");
        var inside = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, word, regionBase), Compare(b, LlvmIntPredicate.ULT, word, regionNext), "");
        LLVMBuildCondBr(b, inside, check, after);

        LLVMPositionBuilderAtEnd(b, check);
        LLVMBuildCondBr(b, IsRegionObject(b, word, regionBase, starts), clear, after);

        LLVMPositionBuilderAtEnd(b, clear);
        if (_trace) ReportCleared(b, fn, Address(b, word), place, origin, kind);
        LLVMBuildStore(b, PtrInt(0), place);
        var incremented = LLVMBuildAdd(b, count, Bytes(1), "");
        var clearedFrom = LLVMGetInsertBlock(b);
        LLVMBuildBr(b, after);

        LLVMPositionBuilderAtEnd(b, after);
        var counted = LLVMBuildPhi(b, _i64, "counted");
        LLVMAddIncoming(counted, [count, count, incremented], [from, check, clearedFrom], 3);
        return counted;
    }

    /// <summary>
    /// The bounds of the descriptors and of the reference maps (DescriptorGlobal, ReferenceMap): markers in the sections the
    /// linker sorts before and after theirs, as it sorts the sections of a name by what follows its `$`.
    /// </summary>
    (IntPtr DescriptorsBegin, IntPtr DescriptorsEnd, IntPtr MapsBegin, IntPtr MapsEnd) SectionBounds()
    {
        if (_descriptorsBegin == IntPtr.Zero)
        {
            if (_isMachO)
            {
                _descriptorsBegin = LLVMAddGlobal(llvmModule, _i8, "\x01section$start$__DATA$__ncdesc");
                _descriptorsEnd = LLVMAddGlobal(llvmModule, _i8, "\x01section$end$__DATA$__ncdesc");
                _mapsBegin = LLVMAddGlobal(llvmModule, _i8, "\x01section$start$__DATA_CONST$__ncmap");
                _mapsEnd = LLVMAddGlobal(llvmModule, _i8, "\x01section$end$__DATA_CONST$__ncmap");
            }
            else if (_isElf)
            {
                _descriptorsBegin = LLVMAddGlobal(llvmModule, _i8, "__start_nc_desc");
                _descriptorsEnd = LLVMAddGlobal(llvmModule, _i8, "__stop_nc_desc");
                _mapsBegin = LLVMAddGlobal(llvmModule, _i8, "__start_nc_map");
                _mapsEnd = LLVMAddGlobal(llvmModule, _i8, "__stop_nc_map");
                // Mark hidden so each ELF image (.so or PIE executable) binds to its own nc_desc/nc_map bounds,
                // and emit zero-value 8-byte anchors kept via llvm.used so thin clients with zero local classes
                // still materialize non-empty nc_desc/nc_map sections for ld.lld to synthesize __start_*/__stop_*.
                const int hidden = 1;
                LLVMSetVisibility(_descriptorsBegin, hidden);
                LLVMSetVisibility(_descriptorsEnd, hidden);
                LLVMSetVisibility(_mapsBegin, hidden);
                LLVMSetVisibility(_mapsEnd, hidden);
                var descAnchor = SectionMarker("__nc_descriptors_anchor", "nc_desc", constant: !DescriptorsWritable);
                var mapAnchor = SectionMarker("__nc_maps_anchor", "nc_map", constant: true);
                KeepUsed(descAnchor);
                KeepUsed(mapAnchor);
            }
            else
            {
                _descriptorsBegin = SectionMarker("__nc_descriptors_begin", DescriptorSection + "$a", constant: !DescriptorsWritable);
                _descriptorsEnd = SectionMarker("__nc_descriptors_end", DescriptorSection + "$z", constant: !DescriptorsWritable);
                _mapsBegin = SectionMarker("__nc_maps_begin", MapSection + "$a", constant: true);
                _mapsEnd = SectionMarker("__nc_maps_end", MapSection + "$z", constant: true);
            }
        }
        return (_descriptorsBegin, _descriptorsEnd, _mapsBegin, _mapsEnd);
    }

    IntPtr SectionMarker(string name, string section, bool constant = true)
    {
        var marker = LLVMAddGlobal(llvmModule, _i64, name);
        LLVMSetLinkage(marker, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(marker, constant ? 1 : 0);
        LLVMSetInitializer(marker, Bytes(0));
        LLVMSetSection(marker, section);
        return marker;
    }

    /// <summary>
    /// __nc_region_scan_object(object, size, base, next, starts, kind): where the block of size bytes at object is one of the
    /// program's objects (its first word a descriptor among the descriptors, the word before that a reference map among the
    /// maps), each word its map lists cleared as ClearIn clears one; how many there were, or -1 for a block that is not the
    /// program's object (LLVM's, the loader's, a thread's thread-locals, a freed object kept under BackendOptions.Trace).
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionScanObject()
    {
        if (_regionScanObject.Function != IntPtr.Zero) return _regionScanObject;
        _regionScanObject = RuntimeFunction("__nc_region_scan_object", _i64, [_ptr, _i64, _i64, _i64, _ptr, _i32]);
        var fn = _regionScanObject.Function;
        var (instance, size, regionBase, regionNext, starts, kind) =
            (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2), LLVMGetParam(fn, 3), LLVMGetParam(fn, 4), LLVMGetParam(fn, 5));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var mapped = BlockOf(fn, "mapped");
            var scan = BlockOf(fn, "scan");
            var outer = BlockOf(fn, "outer");
            var element = BlockOf(fn, "element");
            var inner = BlockOf(fn, "inner");
            var slot = BlockOf(fn, "slot");
            var place = BlockOf(fn, "place");
            var innerNext = BlockOf(fn, "inner.next");
            var outerNext = BlockOf(fn, "outer.next");
            var done = BlockOf(fn, "done");
            var none = BlockOf(fn, "none");
            LLVMPositionBuilderAtEnd(b, entry);
            var descriptor = Integer(b, LLVMBuildLoad2(b, _ptr, instance, ""));
            var aligned = Compare(b, LlvmIntPredicate.EQ, LLVMBuildAnd(b, descriptor, Bytes((ulong)(_ptrSize - 1)), ""), Bytes(0));
            IntPtr map;
            if (MultiImageRegions)
            {
                var imgStart = BlockOf(fn, "img.start");
                var imgLoop = BlockOf(fn, "img.loop");
                var imgCheck = BlockOf(fn, "img.check");
                var imgNext = BlockOf(fn, "img.next");
                LLVMBuildCondBr(b, aligned, imgStart, none);
                LLVMPositionBuilderAtEnd(b, imgStart);
                var firstImg = LLVMBuildLoad2(b, _ptr, RegionImages, "");
                LLVMSetOrdering(firstImg, LlvmAtomicOrdering.Acquire);
                LLVMSetAlignment(firstImg, (uint)_ptrSize);
                LLVMBuildBr(b, imgLoop);
                LLVMPositionBuilderAtEnd(b, imgLoop);
                var img = LLVMBuildPhi(b, _ptr, "img");
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, img, ""), none, imgCheck);
                LLVMPositionBuilderAtEnd(b, imgCheck);
                var dBegin = Word(b, img, ImageDescriptorsBegin, _ptr);
                var dEnd = Word(b, img, ImageDescriptorsEnd, _ptr);
                var amongDescriptors = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, descriptor, Integer(b, Offset(b, dBegin, Bytes((ulong)_ptrSize)))),
                    Compare(b, LlvmIntPredicate.ULT, descriptor, Integer(b, dEnd)), "");
                LLVMBuildCondBr(b, amongDescriptors, mapped, imgNext);
                LLVMPositionBuilderAtEnd(b, imgNext);
                var nextImg = Word(b, img, ImageNext, _ptr);
                LLVMBuildBr(b, imgLoop);
                LLVMAddIncoming(img, [firstImg, nextImg], [imgStart, imgNext], 2);

                LLVMPositionBuilderAtEnd(b, mapped);
                map = LLVMBuildLoad2(b, _ptr, Address(b, LLVMBuildSub(b, descriptor, Bytes((ulong)_ptrSize), "")), "");
                var mapAt = Integer(b, map);
                var mBegin = Word(b, img, ImageMapsBegin, _ptr);
                var mEnd = Word(b, img, ImageMapsEnd, _ptr);
                var amongMaps = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, mapAt, Integer(b, mBegin)), Compare(b, LlvmIntPredicate.ULT, mapAt, Integer(b, mEnd)), "");
                LLVMBuildCondBr(b, amongMaps, scan, none);
            }
            else
            {
                var (descriptorsBegin, descriptorsEnd, mapsBegin, mapsEnd) = SectionBounds();
                var amongDescriptors = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, descriptor, Integer(b, Offset(b, descriptorsBegin, Bytes((ulong)_ptrSize)))),
                    Compare(b, LlvmIntPredicate.ULT, descriptor, Integer(b, descriptorsEnd)), "");
                LLVMBuildCondBr(b, LLVMBuildAnd(b, amongDescriptors, aligned, ""), mapped, none);

                LLVMPositionBuilderAtEnd(b, mapped);
                map = LLVMBuildLoad2(b, _ptr, Address(b, LLVMBuildSub(b, descriptor, Bytes((ulong)_ptrSize), "")), "");
                var mapAt = Integer(b, map);
                var amongMaps = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, mapAt, Integer(b, mapsBegin)), Compare(b, LlvmIntPredicate.ULT, mapAt, Integer(b, mapsEnd)), "");
                LLVMBuildCondBr(b, amongMaps, scan, none);
            }

            // An object's words at the map's offsets; with an element size, an array's, a box's or a delegate's: each
            // element's, from 16, as many as its length at LengthOffset. A word past the block's end is not read.
            LLVMPositionBuilderAtEnd(b, scan);
            var elementSize = Word(b, map, 0, _i64);
            var count = Word(b, map, 8, _i64);
            var offsets = At(b, map, 16);
            var elements = Compare(b, LlvmIntPredicate.NE, elementSize, Bytes(0));
            var length = LLVMBuildSelect(b, elements, LLVMBuildZExt(b, Word(b, instance, LengthOffset, _i32), _i64, ""), Bytes(1), "");
            var first = LLVMBuildSelect(b, elements, Bytes(16), Bytes(0), "");
            LLVMBuildBr(b, outer);

            LLVMPositionBuilderAtEnd(b, outer);
            var index = LLVMBuildPhi(b, _i64, "index");
            var total = LLVMBuildPhi(b, _i64, "total");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, index, length), element, done);

            LLVMPositionBuilderAtEnd(b, element);
            var elementAt = LLVMBuildAdd(b, first, LLVMBuildMul(b, index, elementSize, ""), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, LLVMBuildAdd(b, elementAt, elementSize, ""), size), inner, done);

            LLVMPositionBuilderAtEnd(b, inner);
            var k = LLVMBuildPhi(b, _i64, "k");
            var sum = LLVMBuildPhi(b, _i64, "sum");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, k, count), slot, outerNext);

            LLVMPositionBuilderAtEnd(b, slot);
            var at = LLVMBuildAdd(b, elementAt, LLVMBuildLoad2(b, _i64, LLVMBuildGEP2(b, _i64, offsets, [k], 1, ""), ""), "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULE, LLVMBuildAdd(b, at, Bytes((ulong)_ptrSize), ""), size), place, innerNext);

            LLVMPositionBuilderAtEnd(b, place);
            var cleared = ClearIn(b, fn, Offset(b, instance, at), regionBase, regionNext, starts, LLVMConstNull(_ptr), kind, sum);
            var placed = LLVMGetInsertBlock(b);
            LLVMBuildBr(b, innerNext);

            LLVMPositionBuilderAtEnd(b, innerNext);
            var afterSlot = LLVMBuildPhi(b, _i64, "after.slot");
            LLVMAddIncoming(afterSlot, [sum, cleared], [slot, placed], 2);
            var nextK = LLVMBuildAdd(b, k, Bytes(1), "");
            LLVMBuildBr(b, inner);
            LLVMAddIncoming(k, [Bytes(0), nextK], [element, innerNext], 2);
            LLVMAddIncoming(sum, [total, afterSlot], [element, innerNext], 2);

            LLVMPositionBuilderAtEnd(b, outerNext);
            var nextIndex = LLVMBuildAdd(b, index, Bytes(1), "");
            LLVMBuildBr(b, outer);
            LLVMAddIncoming(index, [Bytes(0), nextIndex], [scan, outerNext], 2);
            LLVMAddIncoming(total, [Bytes(0), sum], [scan, outerNext], 2);

            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, total);

            LLVMPositionBuilderAtEnd(b, none);
            LLVMBuildRet(b, Bytes(ulong.MaxValue));
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionScanObject;
    }

    /// <summary>
    /// The words of the thread-locals that may hold a class object (RegionSlots): each global and the word's offset in it.
    /// Each thread has a copy of them in a block of its own (C#'s [ThreadStatic]), which the loader makes; the free finds
    /// each thread's through the threads' registry (Threads).
    /// </summary>
    List<(IntPtr Global, ulong Offset)> ThreadSlots()
    {
        var slots = new List<(IntPtr Global, ulong Offset)>();
        foreach (var (name, (global, type)) in _globals)
        {
            if (!_threadLocals.Contains(name)) continue;
            var offsets = new List<ulong>();
            RegionSlots(type, 0, offsets, 0);
            foreach (var offset in offsets) slots.Add((global, offset));
        }
        return slots;
    }

    /// <summary>
    /// The first of the threads' blocks of thread-locals, each linked to the next by its copy of ThreadLink, which the
    /// image's TLS callback keeps (TlsCallback): a thread's block is added when the thread starts (the main thread's
    /// before the entry point) and removed when it ends, under a lock that the free takes too, so that no block it reads
    /// is freed meanwhile. The loader makes the blocks where the free's walk of the process heap does not see them.
    /// </summary>
    IntPtr Threads => _threads != IntPtr.Zero ? _threads : _threads = RuntimeGlobal("__nc_threads", _ptr, LLVMConstNull(_ptr));

    IntPtr ThreadsLock => _threadsLock != IntPtr.Zero ? _threadsLock : _threadsLock = RuntimeGlobal("__nc_threads_lock", _i32, LLVMConstInt(_i32, 0, 0));

    /// <summary>The thread-local by which a thread's block is linked to the next in Threads.</summary>
    IntPtr ThreadLink
    {
        get
        {
            if (_threadLink != IntPtr.Zero) return _threadLink;
            _threadLink = LLVMAddGlobal(llvmModule, _ptr, "__nc_thread_link");
            LLVMSetLinkage(_threadLink, LlvmLinkage.Internal);
            LLVMSetInitializer(_threadLink, LLVMConstNull(_ptr));
            LLVMSetThreadLocal(_threadLink, 1);
            return _threadLink;
        }
    }

    /// <summary>In fn, where b is: the threads' lock taken, spinning while another thread holds it.</summary>
    void LockThreads(IntPtr b, IntPtr fn)
    {
        var spin = BlockOf(fn, "lock.spin");
        var taken = BlockOf(fn, "lock.taken");
        LLVMBuildBr(b, spin);
        LLVMPositionBuilderAtEnd(b, spin);
        var exchanged = LLVMBuildAtomicCmpXchg(b, ThreadsLock, LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 1, 0), LlvmAtomicOrdering.Acquire, LlvmAtomicOrdering.Monotonic, 0);
        LLVMBuildCondBr(b, LLVMBuildExtractValue(b, exchanged, 1, ""), taken, spin);
        LLVMPositionBuilderAtEnd(b, taken);
    }

    void UnlockThreads(IntPtr b) => LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Xchg, ThreadsLock, LLVMConstInt(_i32, 0, 0), LlvmAtomicOrdering.Release, 0);

    /// <summary>
    /// __nc_tls_callback(module, reason, reserved), the image's TLS callback where the module uses regions
    /// (EmitTlsDirectory): the thread's block of thread-locals added to Threads when the thread starts (DLL_PROCESS_ATTACH
    /// for the main thread, DLL_THREAD_ATTACH) and taken out of it when the thread ends (DLL_THREAD_DETACH).
    /// </summary>
    IntPtr TlsCallback()
    {
        var (fn, _) = RuntimeFunction("__nc_tls_callback", _void, [_ptr, _i32, _ptr]);
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        var reason = LLVMGetParam(fn, 1);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var attach = BlockOf(fn, "attach");
            var other = BlockOf(fn, "other");
            var detach = BlockOf(fn, "detach");
            var find = BlockOf(fn, "find");
            var test = BlockOf(fn, "test");
            var found = BlockOf(fn, "found");
            var unlock = BlockOf(fn, "unlock");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var mine = ThreadBlock(b);
            var link = ThreadLocalAddress(b, ThreadLink);
            var linkOffset = LLVMBuildSub(b, Integer(b, link), Integer(b, mine), "");
            var attaching = LLVMBuildOr(b, Compare(b, LlvmIntPredicate.EQ, reason, LLVMConstInt(_i32, 1, 0)), Compare(b, LlvmIntPredicate.EQ, reason, LLVMConstInt(_i32, 2, 0)), "");
            LLVMBuildCondBr(b, attaching, attach, other);

            LLVMPositionBuilderAtEnd(b, attach);
            LockThreads(b, fn);
            LLVMBuildStore(b, LLVMBuildLoad2(b, _ptr, Threads, ""), link);
            LLVMBuildStore(b, mine, Threads);
            LLVMBuildBr(b, unlock);

            LLVMPositionBuilderAtEnd(b, other);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, reason, LLVMConstInt(_i32, 3, 0)), detach, done);

            // The thread's block out of the list: the link that points to it made to point to the next.
            LLVMPositionBuilderAtEnd(b, detach);
            LockThreads(b, fn);
            var lockedFrom = LLVMGetInsertBlock(b);
            LLVMBuildBr(b, find);
            LLVMPositionBuilderAtEnd(b, find);
            var place = LLVMBuildPhi(b, _ptr, "place");
            var block = LLVMBuildLoad2(b, _ptr, place, "");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, block, ""), unlock, test);
            LLVMPositionBuilderAtEnd(b, test);
            var blockLink = Offset(b, block, linkOffset);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, Integer(b, block), Integer(b, mine)), found, find);
            LLVMAddIncoming(place, [Threads, blockLink], [lockedFrom, test], 2);
            LLVMPositionBuilderAtEnd(b, found);
            LLVMBuildStore(b, LLVMBuildLoad2(b, _ptr, link, ""), place);
            LLVMBuildBr(b, unlock);

            LLVMPositionBuilderAtEnd(b, unlock);
            UnlockThreads(b);
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return fn;
    }

    /// <summary>A thread-local's address in this thread's block (llvm.threadlocal.address).</summary>
    IntPtr ThreadLocalAddress(IntPtr b, IntPtr global) =>
        LLVMBuildCall2(b, LLVMFunctionType(_ptr, [_ptr], 1, 0), Intrinsic("llvm.threadlocal.address", [_ptr]), [global], 1, "");

    /// <summary>This thread's block of thread-locals: TEB gs:0x58[_tls_index] on Win64, fs:0x2C[_tls_index] on Win32, ThreadLink's TLV address on POSIX.</summary>
    IntPtr ThreadBlock(IntPtr b)
    {
        if (_isPosix) return ThreadLocalAddress(b, ThreadLink);
        var vector = _isX86
            ? LLVMBuildLoad2(b, _ptr, LLVMBuildIntToPtr(b, PtrInt(0x2C), LLVMPointerTypeInContext(context, 257), ""), "")
            : LLVMBuildLoad2(b, _ptr, LLVMBuildIntToPtr(b, Bytes(0x58), LLVMPointerTypeInContext(context, 256), ""), "");
        var index = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, _tlsIndex, ""), _i64, "");
        return LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, vector, [index], 1, ""), "");
    }

    /// <summary>
    /// __nc_region_scan_thread(block, mine, base, next, starts): a thread's block of thread-locals, each word of ThreadSlots
    /// in it, at the offset its copy has in this thread's block (mine), cleared as ClearIn clears one; how many there were.
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionScanThread(List<(IntPtr Global, ulong Offset)> slots)
    {
        if (_regionScanThread.Function != IntPtr.Zero) return _regionScanThread;
        _regionScanThread = RuntimeFunction("__nc_region_scan_thread", _i64, [_ptr, _ptr, _i64, _i64, _ptr]);
        var fn = _regionScanThread.Function;
        var (block, mine, regionBase, regionNext, starts) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2), LLVMGetParam(fn, 3), LLVMGetParam(fn, 4));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var origin = Integer(b, mine);
            var count = Bytes(0);
            foreach (var (global, offset) in slots)
            {
                var at = LLVMBuildAdd(b, LLVMBuildSub(b, Integer(b, ThreadLocalAddress(b, global)), origin, ""), Bytes(offset), "");
                count = ClearIn(b, fn, Offset(b, block, at), regionBase, regionNext, starts, LLVMConstNull(_ptr), LLVMConstInt(_i32, 1, 0), count);
            }
            LLVMBuildRet(b, count);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionScanThread;
    }

    /// <summary>Whether a word inside the region of base is the address of one of its objects, whose starts the bitmap marks.</summary>
    IntPtr IsRegionObject(IntPtr b, IntPtr word, IntPtr regionBase, IntPtr starts)
    {
        var offset = LLVMBuildSub(b, word, regionBase, "");
        var index = LLVMBuildLShr(b, offset, Bytes(4), "");
        var marks = LLVMBuildZExt(b, LLVMBuildLoad2(b, _i8, Offset(b, starts, LLVMBuildLShr(b, index, Bytes(3), "")), ""), _i64, "");
        var marked = LLVMBuildAnd(b, LLVMBuildLShr(b, marks, LLVMBuildAnd(b, index, Bytes(7), ""), ""), Bytes(1), "");
        return LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.EQ, LLVMBuildAnd(b, offset, Bytes(15), ""), Bytes(0)), Compare(b, LlvmIntPredicate.NE, marked, Bytes(0)), "");
    }

    /// <summary>
    /// __nc_region_scan_image_threads(base, next, starts): locks this image's Threads list, scans each thread's block
    /// of this image's thread-locals through RegionScanThread, and returns how many references were cleared.
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionScanImageThreads(List<(IntPtr Global, ulong Offset)> slots)
    {
        if (_regionScanImageThreads.Function != IntPtr.Zero) return _regionScanImageThreads;
        var scanThread = RegionScanThread(slots);
        _regionScanImageThreads = RuntimeFunction("__nc_region_scan_image_threads", _i64, [_i64, _i64, _ptr]);
        var fn = _regionScanImageThreads.Function;
        var (regionBase, regionNext, starts) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var threadLoop = BlockOf(fn, "threads.loop");
            var threadBody = BlockOf(fn, "threads.body");
            var threadsDone = BlockOf(fn, "threads.done");
            LLVMPositionBuilderAtEnd(b, entry);
            var mine = ThreadBlock(b);
            var linkOffset = LLVMBuildSub(b, Integer(b, ThreadLocalAddress(b, ThreadLink)), Integer(b, mine), "");
            LockThreads(b, fn);
            var firstThread = LLVMBuildLoad2(b, _ptr, Threads, "");
            var lockedFrom = LLVMGetInsertBlock(b);
            LLVMBuildBr(b, threadLoop);
            LLVMPositionBuilderAtEnd(b, threadLoop);
            var threadBlock = LLVMBuildPhi(b, _ptr, "thread.block");
            var inThreads = LLVMBuildPhi(b, _i64, "in.threads");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, threadBlock, ""), threadsDone, threadBody);
            LLVMPositionBuilderAtEnd(b, threadBody);
            var afterThread = LLVMBuildAdd(b, inThreads, CallIn(b, scanThread, threadBlock, mine, regionBase, regionNext, starts), "");
            var nextThread = LLVMBuildLoad2(b, _ptr, Offset(b, threadBlock, linkOffset), "");
            LLVMBuildBr(b, threadLoop);
            LLVMAddIncoming(threadBlock, [firstThread, nextThread], [lockedFrom, threadBody], 2);
            LLVMAddIncoming(inThreads, [Bytes(0), afterThread], [lockedFrom, threadBody], 2);
            LLVMPositionBuilderAtEnd(b, threadsDone);
            UnlockThreads(b);
            LLVMBuildRet(b, inThreads);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionScanImageThreads;
    }

    /// <summary>
    /// __nc_region_restore(table, count, base, next, starts, origin): each static an initializer assigned (InitialOf) that holds the
    /// address of an object of the region of [base, next), whose objects' starts the bitmap marks, given back what the
    /// initializer gave it (null, where that is the region's too); how many there were. Under BackendOptions.Trace each is
    /// reported as RegionScan reports a reference cleared, where it was from origin, the image's base.
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionRestore()
    {
        if (_regionRestore.Function != IntPtr.Zero) return _regionRestore;
        if (!MultiImageRegions)
        {
            _regionStaticTable = RuntimeGlobal("__nc_region_statics", _ptr, LLVMConstNull(_ptr));
            _regionStaticCount = RuntimeGlobal("__nc_region_static_count", _i64, Bytes(0));
        }
        _regionRestore = RuntimeFunction("__nc_region_restore", _i64, [_ptr, _i64, _i64, _i64, _ptr, _ptr]);
        var fn = _regionRestore.Function;
        var (table, count, regionBase, regionNext, starts, origin) =
            (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2), LLVMGetParam(fn, 3), LLVMGetParam(fn, 4), LLVMGetParam(fn, 5));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var check = BlockOf(fn, "check");
            var restore = BlockOf(fn, "restore");
            var step = BlockOf(fn, "step");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            LLVMBuildBr(b, loop);

            LLVMPositionBuilderAtEnd(b, loop);
            var index = LLVMBuildPhi(b, _i64, "index");
            var restored = LLVMBuildPhi(b, _i64, "restored");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, index, count), body, done);

            LLVMPositionBuilderAtEnd(b, body);
            var pair = LLVMBuildShl(b, index, Bytes(1), "");
            var place = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, table, [pair], 1, ""), "");
            var initialPlace = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, table, [LLVMBuildAdd(b, pair, Bytes(1), "")], 1, ""), "");
            var word = _isX86 ? LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, place, ""), _i64, "") : LLVMBuildLoad2(b, _i64, place, "");
            LLVMBuildCondBr(b, LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, word, regionBase), Compare(b, LlvmIntPredicate.ULT, word, regionNext), ""), check, step);

            LLVMPositionBuilderAtEnd(b, check);
            LLVMBuildCondBr(b, IsRegionObject(b, word, regionBase, starts), restore, step);

            LLVMPositionBuilderAtEnd(b, restore);
            if (_trace) ReportCleared(b, fn, Address(b, word), place, origin, LLVMConstInt(_i32, 3, 0));
            var initial = _isX86 ? LLVMBuildZExt(b, LLVMBuildLoad2(b, _i32, initialPlace, ""), _i64, "") : LLVMBuildLoad2(b, _i64, initialPlace, "");
            var initialInside = LLVMBuildAnd(b, Compare(b, LlvmIntPredicate.UGE, initial, regionBase), Compare(b, LlvmIntPredicate.ULT, initial, regionNext), "");
            var restoredVal = LLVMBuildSelect(b, initialInside, Bytes(0), initial, "");
            LLVMBuildStore(b, _isX86 ? LLVMBuildTrunc(b, restoredVal, _i32, "") : restoredVal, place);
            var incremented = LLVMBuildAdd(b, restored, Bytes(1), "");
            var restoredFrom = LLVMGetInsertBlock(b);
            LLVMBuildBr(b, step);

            LLVMPositionBuilderAtEnd(b, step);
            var after = LLVMBuildPhi(b, _i64, "after");
            LLVMAddIncoming(after, [restored, restored, incremented], [body, check, restoredFrom], 3);
            var nextIndex = LLVMBuildAdd(b, index, Bytes(1), "");
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(index, [Bytes(0), nextIndex], [entry, step], 2);
            LLVMAddIncoming(restored, [Bytes(0), after], [entry, step], 2);

            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, restored);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionRestore;
    }

    /// <summary>The table RegionRestore reads, once every function is lowered (LowerModule): each static and its shadow.</summary>
    void CompleteRegionStatics()
    {
        if (_regionStaticTable == IntPtr.Zero) return;
        IntPtr[] pairs = [.. _regionStatics.Values.SelectMany(s => new[] { s.Static, s.Initial })];
        var table = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, (ulong)pairs.Length), "__nc_region_static_table");
        LLVMSetLinkage(table, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(table, 1);
        LLVMSetInitializer(table, LLVMConstArray2(_ptr, pairs, (ulong)pairs.Length));
        LLVMSetInitializer(_regionStaticTable, table);
        LLVMSetInitializer(_regionStaticCount, Bytes((ulong)(pairs.Length / 2)));
    }

    // ----- Where references are (TO-DO "Runtime: Precise Escape Scans") -----
    //
    // Where the module uses regions, each descriptor of the program's objects is prefixed by the address of its reference
    // map, and the descriptors and the maps lie in sections of their own (DescriptorSection, MapSection), between markers
    // (SectionBounds): a block's first word is a program object's descriptor where it lies among the descriptors and the
    // word before it among the maps. So a region's free reads only the words of an object that may hold a class object's
    // address, and leaves alone the blocks that are not the program's objects (LLVM's, the loader's) and the words that
    // are not references (a long that holds a number that looks like an address). A map is { element size, count,
    // offsets[count] }: an object's words at those offsets or, with an element size, an array's (a box's, a delegate's),
    // its length at 12 and its elements from 16, each element's words at those offsets. A descriptor of objects that hold
    // no such word (a string's, an array's of numbers) has the empty map, { 0, 0 }.

    /// <summary>The sections of the descriptors and of the reference maps, which the linker sorts by what follows their `$`.</summary>
    const string DescriptorSection = ".ncdesc", MapSection = ".ncmap";

    IntPtr _descriptorsBegin, _descriptorsEnd, _mapsBegin, _mapsEnd;

    /// <summary>The reference maps made, by their words, which several descriptors share.</summary>
    readonly Dictionary<string, IntPtr> _referenceMaps = new(StringComparer.Ordinal);

    /// <summary>Each prefixed descriptor (DescriptorGlobal): its global, which holds the map's address and then the descriptor.</summary>
    readonly Dictionary<IntPtr, IntPtr> _prefixedDescriptors = [];

    ulong LayoutSize(IntPtr type) => LLVMABISizeOfType(LLVMGetModuleDataLayout(llvmModule), type);

    ulong LayoutOffset(IntPtr structType, uint element) => LLVMOffsetOfElement(LLVMGetModuleDataLayout(llvmModule), structType, element);

    /// <summary>
    /// Where a value of a type may hold a class object's address, from at: a class's, object's or interface's reference
    /// (an interface's object word, its first), and a struct's or a nullable's fields', at any depth. A string, an array,
    /// a delegate or a box is counted, on the process heap, and never a region's.
    /// </summary>
    void RegionSlots(HType type, ulong at, List<ulong> offsets, int depth)
    {
        switch (type)
        {
            case ClassType or ObjectType or InterfaceType:
                offsets.Add(at);
                break;
            case StructType s when depth < 64 && _structs.TryGetValue(s.Name, out var known):
                uint index = 0;
                foreach (var field in known.Def.Fields) RegionSlots(field.Type, at + LayoutOffset(known.Type, index++), offsets, depth + 1);
                break;
            case NullableType n:
                RegionSlots(n.Value, at, offsets, depth + 1);
                break;
        }
    }

    /// <summary>The reference map of the element size and offsets, one per distinct map, among the maps; none where the module uses no regions.</summary>
    IntPtr ReferenceMap(ulong elementSize, List<ulong> offsets)
    {
        if (!UsesRegions) return IntPtr.Zero;
        if (offsets.Count == 0) elementSize = 0;
        var key = elementSize + ":" + string.Join(",", offsets);
        if (_referenceMaps.TryGetValue(key, out var known)) return known;
        var words = new List<IntPtr> { Bytes(elementSize), Bytes((ulong)offsets.Count) };
        foreach (var offset in offsets) words.Add(Bytes(offset));
        var type = LLVMArrayType2(_i64, (ulong)words.Count);
        var map = LLVMAddGlobal(llvmModule, type, "__nc_map." + _referenceMaps.Count);
        LLVMSetLinkage(map, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(map, 1);
        LLVMSetInitializer(map, LLVMConstArray2(_i64, [.. words], (ulong)words.Count));
        LLVMSetSection(map, _isMachO ? "__DATA_CONST,__ncmap" : _isElf ? "nc_map" : MapSection + "$m");
        return _referenceMaps[key] = map;
    }

    /// <summary>A class's objects' map: each field's words that may hold a class object, after the header.</summary>
    IntPtr ClassMap(ClassInfo info)
    {
        if (!UsesRegions) return IntPtr.Zero;
        var offsets = new List<ulong>();
        for (int i = 0; i < info.Fields.Length; i++) RegionSlots(info.Fields[i].Type, LayoutOffset(info.Struct, (uint)i + info.Header), offsets, 0);
        return ReferenceMap(0, offsets);
    }

    /// <summary>The map of arrays of an element type, and of boxes of a value type (an array of one).</summary>
    IntPtr ElementsMap(HType element)
    {
        if (!UsesRegions) return IntPtr.Zero;
        var offsets = new List<ulong>();
        RegionSlots(element, 0, offsets, 0);
        return ReferenceMap(offsets.Count == 0 ? 0 : LayoutSize(LlvmType(element)!.Value), offsets);
    }

    /// <summary>The delegates' map: an array of one element (DelegateSize), whose target is its second word.</summary>
    IntPtr DelegateMap() => ReferenceMap(DelegateSize, new List<ulong> { 8 });

    /// <summary>
    /// A descriptor's global, internal and constant, of the type: where the module uses regions, prefixed by its map's
    /// address (InitializeDescriptor) and among the descriptors' section; the descriptor is the address after the prefix.
    /// </summary>
    IntPtr DescriptorGlobal(string name, IntPtr type)
    {
        if (!UsesRegions)
        {
            var plain = LLVMAddGlobal(llvmModule, type, name);
            LLVMSetLinkage(plain, LlvmLinkage.Internal);
            LLVMSetGlobalConstant(plain, 1);
            return plain;
        }
        var prefixed = LLVMStructTypeInContext(context, [_ptr, type], 2, 0);
        var global = LLVMAddGlobal(llvmModule, prefixed, name);
        LLVMSetLinkage(global, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(global, DescriptorsWritable ? 0 : 1);
        LLVMSetSection(global, _isMachO ? "__DATA,__ncdesc" : _isElf ? "nc_desc" : DescriptorSection + "$m");
        var descriptor = LLVMConstInBoundsGEP2(prefixed, global, [LLVMConstInt(_i32, 0, 0), LLVMConstInt(_i32, 1, 0)], 2);
        _prefixedDescriptors[descriptor] = global;
        return descriptor;
    }

    /// <summary>A descriptor's words, and where it is prefixed, its map's address before them (the empty map where none is given).</summary>
    void InitializeDescriptor(IntPtr descriptor, IntPtr initializer, IntPtr map)
    {
        if (!_prefixedDescriptors.TryGetValue(descriptor, out var global))
        {
            LLVMSetInitializer(descriptor, initializer);
            return;
        }
        var mapAddress = map != IntPtr.Zero ? map : ReferenceMap(0, new List<ulong>());
        LLVMSetInitializer(global, LLVMConstStructInContext(context, [mapAddress, initializer], 2, 0));
    }

    /// <summary>
    /// The table the free reads, once every function is lowered (LowerModule): the address of each word of a static that
    /// may hold a class object (RegionSlots), a thread-local's aside (ThreadSlots), and of each static's shadow (InitialOf).
    /// </summary>
    void CompleteRegionSlots()
    {
        if (_regionSlotTable == IntPtr.Zero) return;
        var slots = new List<IntPtr>();
        foreach (var (name, (global, type)) in _globals)
        {
            if (_threadLocals.Contains(name)) continue;
            var offsets = new List<ulong>();
            RegionSlots(type, 0, offsets, 0);
            foreach (var offset in offsets) slots.Add(offset == 0 ? global : LLVMConstInBoundsGEP2(_i8, global, [Bytes(offset)], 1));
        }
        foreach (var shadowed in _regionStatics.Values) slots.Add(shadowed.Initial);
        var table = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, (ulong)slots.Count), "__nc_region_slot_table");
        LLVMSetLinkage(table, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(table, 1);
        LLVMSetInitializer(table, LLVMConstArray2(_ptr, [.. slots], (ulong)slots.Count));
        LLVMSetInitializer(_regionSlotTable, table);
        LLVMSetInitializer(_regionSlotCount, Bytes((ulong)slots.Count));
    }

    /// <summary>
    /// __nc_region_scan_objects(other, base, next, starts): RegionScanObject over each object of another live region, which
    /// may refer to the region being freed; how many references it cleared.
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionScanObjects()
    {
        if (_regionScanObjects.Function != IntPtr.Zero) return _regionScanObjects;
        _regionScanObjects = RuntimeFunction("__nc_region_scan_objects", _i64, [_ptr, _i64, _i64, _ptr]);
        var fn = _regionScanObjects.Function;
        var (other, regionBase, regionNext, starts) = (LLVMGetParam(fn, 0), LLVMGetParam(fn, 1), LLVMGetParam(fn, 2), LLVMGetParam(fn, 3));
        var scanObject = RegionScanObject();
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loop = BlockOf(fn, "loop");
            var body = BlockOf(fn, "body");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var first = Integer(b, Word(b, other, RegionBase, _ptr));
            var last = Integer(b, Word(b, other, RegionNext, _ptr));
            LLVMBuildBr(b, loop);
            LLVMPositionBuilderAtEnd(b, loop);
            var at = LLVMBuildPhi(b, _i64, "at");
            var count = LLVMBuildPhi(b, _i64, "count");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, at, last), body, done);
            LLVMPositionBuilderAtEnd(b, body);
            var size = LLVMBuildLoad2(b, _i64, Address(b, at), "");
            var instance = Address(b, LLVMBuildAdd(b, at, Bytes(16), ""));
            // An object freed in that region has the freed descriptor, outside the descriptors' section, and is no object.
            var cleared = CallIn(b, scanObject, instance, size, regionBase, regionNext, starts, LLVMConstInt(_i32, 2, 0));
            var none = Compare(b, LlvmIntPredicate.EQ, cleared, Bytes(ulong.MaxValue));
            var sum = LLVMBuildAdd(b, count, LLVMBuildSelect(b, none, Bytes(0), cleared, ""), "");
            var nextAt = NextInRegion(b, at, size, first);
            LLVMBuildBr(b, loop);
            LLVMAddIncoming(at, [first, nextAt], [entry, body], 2);
            LLVMAddIncoming(count, [Bytes(0), sum], [entry, body], 2);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, count);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionScanObjects;
    }

    /// <summary>
    /// Completes this image's __nc_region_image registration record in multi-image builds (Core, Library, Client): its
    /// descriptors' and maps' section bounds, its own static restore table and static slot table, and its thread-local
    /// scanner if it has thread-local reference slots.
    /// </summary>
    void CompleteRegionImage()
    {
        if (!MultiImageRegions) return;
        var (descriptorsBegin, descriptorsEnd, mapsBegin, mapsEnd) = SectionBounds();
        var staticPairs = new List<IntPtr>();
        foreach (var (name, pair) in _regionStatics)
        {
            if (_image is BackendImage.Client or BackendImage.Library && ImporterOf("global." + name) is not null) continue;
            staticPairs.Add(pair.Static);
            staticPairs.Add(pair.Initial);
        }
        var staticTable = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, (ulong)staticPairs.Count), "__nc_region_static_table");
        LLVMSetLinkage(staticTable, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(staticTable, 1);
        LLVMSetInitializer(staticTable, LLVMConstArray2(_ptr, [.. staticPairs], (ulong)staticPairs.Count));

        var slots = new List<IntPtr>();
        foreach (var (name, (global, type)) in _globals)
        {
            if (_threadLocals.Contains(name)) continue;
            if (_image is BackendImage.Client or BackendImage.Library && ImporterOf("global." + name) is not null) continue;
            var offsets = new List<ulong>();
            RegionSlots(type, 0, offsets, 0);
            foreach (var offset in offsets) slots.Add(offset == 0 ? global : LLVMConstInBoundsGEP2(_i8, global, [Bytes(offset)], 1));
        }
        foreach (var (name, shadowed) in _regionStatics)
        {
            if (_image is BackendImage.Client or BackendImage.Library && ImporterOf("global." + name) is not null) continue;
            slots.Add(shadowed.Initial);
        }
        var slotTable = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, (ulong)slots.Count), "__nc_region_slot_table");
        LLVMSetLinkage(slotTable, LlvmLinkage.Internal);
        LLVMSetGlobalConstant(slotTable, 1);
        LLVMSetInitializer(slotTable, LLVMConstArray2(_ptr, [.. slots], (ulong)slots.Count));

        var threadSlots = ThreadSlots();
        var scanThreads = threadSlots.Count > 0 ? RegionScanImageThreads(threadSlots).Function : LLVMConstNull(_ptr);
        var info = RegionImageGlobal();
        LLVMSetInitializer(info, LLVMConstStructInContext(context,
        [
            LLVMConstNull(_ptr),
            PtrInt(0),
            ImageBase(),
            descriptorsBegin,
            descriptorsEnd,
            mapsBegin,
            mapsEnd,
            staticTable,
            PtrInt(staticPairs.Count / 2),
            slotTable,
            PtrInt(slots.Count),
            scanThreads,
        ], 12, 0));
    }

    /// <summary>Emits the region runtime functions and desc.Freed in NativeCore.dll so every library and client can import them.</summary>
    void EmitCoreRegions()
    {
        if (_image != BackendImage.Core || !UsesRegions) return;
        FreedDescriptor();
        if (_isPosix)
        {
            PosixHeapAlloc();
            PosixHeapRealloc();
            PosixHeapFree();
        }
        RegionNew();
        RegionCurrentGet();
        RegionUse();
        RegionHoldOrRelease(hold: true);
        RegionHoldOrRelease(hold: false);
        RegionAllocCurrent();
        RegionOf();
        RegionFree();
        RegionRegisterImage();
        Committed();
    }

    /// <summary>
    /// __nc_region_free(region): the region's objects finalized, each as Free finalizes one unless Free did; the references
    /// to them outside the region cleared (ClearIn), only where references are: in the statics (CompleteRegionSlots), in
    /// each thread's thread-locals (RegionScanThread), in the process heap's blocks that are the program's objects and in
    /// the other live regions' objects, by their maps (RegionScanObject); the region's address space released and its
    /// record freed. It begins once the region's holds are released (RegionOp.Hold: the threads and tasks that make objects
    /// in it have ended). Its objects' Free does nothing meanwhile, and the thread's objects go to the process heap; the
    /// thread's current region is restored after, or none if it was this one. How many references were cleared; under
    /// BackendOptions.Trace, that is reported too.
    /// </summary>
    (IntPtr Function, IntPtr Type) RegionFree()
    {
        if (_regionFree.Function != IntPtr.Zero) return _regionFree;
        if (_image is BackendImage.Client or BackendImage.Library) return _regionFree = ImportedCoreRegion("__nc_region_free", _i64, [_ptr]);
        _regionFree = RuntimeFunction("__nc_region_free", _i64, [_ptr]);
        var fn = _regionFree.Function;
        var record = LLVMGetParam(fn, 0);
        var scanObject = RegionScanObject();
        var scanObjects = RegionScanObjects();
        var threadSlots = MultiImageRegions ? [] : ThreadSlots();
        var scanThread = threadSlots.Count > 0 ? RegionScanThread(threadSlots) : default;
        var freed = FreedDescriptor();
        if (!MultiImageRegions)
        {
            _regionSlotTable = RuntimeGlobal("__nc_region_slots", _ptr, LLVMConstNull(_ptr));
            _regionSlotCount = RuntimeGlobal("__nc_region_slot_count", _i64, Bytes(0));
        }
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var holds = BlockOf(fn, "holds");
            var wait = BlockOf(fn, "wait");
            var waited = BlockOf(fn, "waited");
            var failed = BlockOf(fn, "failed");
            var walk = BlockOf(fn, "walk");
            var walkObject = BlockOf(fn, "walk.object");
            var walkMark = BlockOf(fn, "walk.mark");
            var walkDestroy = BlockOf(fn, "walk.destroy");
            var walkNext = BlockOf(fn, "walk.next");
            var image = BlockOf(fn, "image");
            var statics = BlockOf(fn, "statics");
            var staticsBody = BlockOf(fn, "statics.body");
            var threads = BlockOf(fn, "threads");
            var heap = BlockOf(fn, "heap");
            var heapLoop = BlockOf(fn, "heap.loop");
            var heapBody = BlockOf(fn, "heap.body");
            var heapCheck = _isPosix ? IntPtr.Zero : BlockOf(fn, "heap.check");
            var heapObject = BlockOf(fn, "heap.object");
            var heapNext = BlockOf(fn, "heap.next");
            var heapDone = BlockOf(fn, "heap.done");
            var others = BlockOf(fn, "others");
            var othersBody = BlockOf(fn, "others.body");
            var othersScan = BlockOf(fn, "others.scan");
            var othersNext = BlockOf(fn, "others.next");
            var unlink = BlockOf(fn, "unlink");
            var unlinkHead = BlockOf(fn, "unlink.head");
            var unlinkLoop = BlockOf(fn, "unlink.loop");
            var unlinkFound = BlockOf(fn, "unlink.found");
            var release = BlockOf(fn, "release");

            LLVMPositionBuilderAtEnd(b, entry);
            var heapEntry = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 5), "heap.entry");
            var current = RegionCurrent(b);
            var saved = LLVMBuildLoad2(b, _ptr, current, "saved");
            LLVMBuildStore(b, LLVMConstNull(_ptr), current);
            LLVMBuildBr(b, holds);
            // The work other threads do in the region ended first (RegionOp.Hold): what they made is then in it.
            LLVMPositionBuilderAtEnd(b, holds);
            var held = LLVMBuildAtomicRMW(b, LlvmAtomicRmwOp.Or, At(b, record, RegionHolds), Bytes(0), LlvmAtomicOrdering.SequentiallyConsistent, 0);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, held, Bytes(0)), waited, wait);
            LLVMPositionBuilderAtEnd(b, wait);
            OsSleepMs(b, 1);
            LLVMBuildBr(b, holds);
            LLVMPositionBuilderAtEnd(b, waited);
            SetWord(b, record, RegionFreeing, Bytes(1));
            var regionBase = Integer(b, Word(b, record, RegionBase, _ptr));
            var regionNext = Integer(b, Word(b, record, RegionNext, _ptr));
            // A bit for each 16 bytes of the region: those where an object starts (16 KB page-aligned on Mach-O).
            var rawStartsSize = LLVMBuildAdd(b, LLVMBuildLShr(b, LLVMBuildSub(b, regionNext, regionBase, ""), Bytes(7), ""), Bytes(16), "");
            var startsSize = _isPosix
                ? LLVMBuildAnd(b, LLVMBuildAdd(b, rawStartsSize, Bytes(16383), ""), Bytes(~16383UL), "")
                : rawStartsSize;
            var starts = OsVirtualAllocReadWrite(b, startsSize);
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, starts, ""), failed, walk);
            LLVMPositionBuilderAtEnd(b, failed);
            TrapIn(b);

            // Each object: its start marked, and finalized unless Free finalized it; the rest of a chunk no object filled skipped.
            LLVMPositionBuilderAtEnd(b, walk);
            var at = LLVMBuildPhi(b, _i64, "at");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, at, regionNext), walkObject, image);
            LLVMPositionBuilderAtEnd(b, walkObject);
            var size = LLVMBuildLoad2(b, _i64, Address(b, at), "size");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, size, Bytes(0)), walkNext, walkMark);
            LLVMPositionBuilderAtEnd(b, walkMark);
            var instanceAddress = LLVMBuildAdd(b, at, Bytes(16), "");
            var instance = Address(b, instanceAddress);
            var index = LLVMBuildLShr(b, LLVMBuildSub(b, instanceAddress, regionBase, ""), Bytes(4), "");
            var markAt = Offset(b, starts, LLVMBuildLShr(b, index, Bytes(3), ""));
            var mark = LLVMBuildTrunc(b, LLVMBuildShl(b, Bytes(1), LLVMBuildAnd(b, index, Bytes(7), ""), ""), _i8, "");
            LLVMBuildStore(b, LLVMBuildOr(b, LLVMBuildLoad2(b, _i8, markAt, ""), mark, ""), markAt);
            var descriptor = LLVMBuildLoad2(b, _ptr, instance, "descriptor");
            var live = LLVMBuildAnd(b, LLVMBuildIsNotNull(b, descriptor, ""), Compare(b, LlvmIntPredicate.NE, descriptor, freed), "");
            LLVMBuildCondBr(b, live, walkDestroy, walkNext);
            LLVMPositionBuilderAtEnd(b, walkDestroy);
            LLVMBuildCall2(b, LLVMFunctionType(_void, [_ptr], 1, 0), LLVMBuildLoad2(b, _ptr, At(b, descriptor, DestroyOffset), ""), [instance], 1, "");
            LLVMBuildBr(b, walkNext);
            LLVMPositionBuilderAtEnd(b, walkNext);
            var nextAt = NextInRegion(b, at, size, regionBase);
            LLVMBuildBr(b, walk);
            LLVMAddIncoming(at, [regionBase, nextAt], [waited, walkNext], 2);

            // The statics and thread-locals: in a single-module executable, this image's tables and Threads list;
            // in multi-image builds (Core), every registered image in __nc_region_images.
            LLVMPositionBuilderAtEnd(b, image);
            IntPtr threadCount;
            IntPtr threadCountFrom;
            if (MultiImageRegions)
            {
                var imgLoop = BlockOf(fn, "images.loop");
                var imgBody = BlockOf(fn, "images.body");
                var imgThreadsCall = BlockOf(fn, "images.threads.call");
                var imgNext = BlockOf(fn, "images.next");
                var firstImg = LLVMBuildLoad2(b, _ptr, RegionImages, "");
                LLVMSetOrdering(firstImg, LlvmAtomicOrdering.Acquire);
                LLVMSetAlignment(firstImg, (uint)_ptrSize);
                LLVMBuildBr(b, imgLoop);

                LLVMPositionBuilderAtEnd(b, imgLoop);
                var img = LLVMBuildPhi(b, _ptr, "img");
                var totalImgCount = LLVMBuildPhi(b, _i64, "images.count");
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, img, ""), heap, imgBody);

                LLVMPositionBuilderAtEnd(b, imgBody);
                var origin = Word(b, img, ImageOrigin, _ptr);
                var staticTable = Word(b, img, ImageStaticTable, _ptr);
                var staticCount = _isX86 ? LLVMBuildZExt(b, Word(b, img, ImageStaticCount, _i32), _i64, "") : Word(b, img, ImageStaticCount, _i64);
                var restored = LLVMBuildAdd(b, totalImgCount, CallIn(b, RegionRestore(), staticTable, staticCount, regionBase, regionNext, starts, origin), "");
                var slotTable = Word(b, img, ImageSlotTable, _ptr);
                var slotCount = _isX86 ? LLVMBuildZExt(b, Word(b, img, ImageSlotCount, _i32), _i64, "") : Word(b, img, ImageSlotCount, _i64);
                LLVMBuildBr(b, statics);

                LLVMPositionBuilderAtEnd(b, statics);
                var slotIndex = LLVMBuildPhi(b, _i64, "slot.index");
                var imageCount = LLVMBuildPhi(b, _i64, "image.count");
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, slotIndex, slotCount), staticsBody, threads);
                LLVMPositionBuilderAtEnd(b, staticsBody);
                var slotPlace = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, slotTable, [slotIndex], 1, ""), "");
                var inStatics = ClearIn(b, fn, slotPlace, regionBase, regionNext, starts, origin, LLVMConstInt(_i32, 0, 0), imageCount);
                var nextSlot = LLVMBuildAdd(b, slotIndex, Bytes(1), "");
                var staticsFrom = LLVMGetInsertBlock(b);
                LLVMBuildBr(b, statics);
                LLVMAddIncoming(slotIndex, [Bytes(0), nextSlot], [imgBody, staticsFrom], 2);
                LLVMAddIncoming(imageCount, [restored, inStatics], [imgBody, staticsFrom], 2);

                LLVMPositionBuilderAtEnd(b, threads);
                var scanThreadsFn = Word(b, img, ImageScanThreads, _ptr);
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, scanThreadsFn, ""), imgNext, imgThreadsCall);
                LLVMPositionBuilderAtEnd(b, imgThreadsCall);
                var scanThreadsType = LLVMFunctionType(_i64, [_i64, _i64, _ptr], 3, 0);
                var inThreads = LLVMBuildAdd(b, imageCount, LLVMBuildCall2(b, scanThreadsType, scanThreadsFn, [regionBase, regionNext, starts], 3, ""), "");
                LLVMBuildBr(b, imgNext);
                LLVMPositionBuilderAtEnd(b, imgNext);
                var afterImg = LLVMBuildPhi(b, _i64, "after.img");
                LLVMAddIncoming(afterImg, [imageCount, inThreads], [threads, imgThreadsCall], 2);
                var nextImg = Word(b, img, ImageNext, _ptr);
                LLVMBuildBr(b, imgLoop);
                LLVMAddIncoming(img, [firstImg, nextImg], [image, imgNext], 2);
                LLVMAddIncoming(totalImgCount, [Bytes(0), afterImg], [image, imgNext], 2);
                threadCount = totalImgCount;
                threadCountFrom = imgLoop;
            }
            else
            {
                var module = _isPosix ? ImageBase() : CallIn(b, Import("GetModuleHandleW"), LLVMConstNull(_ptr));
                // A static that an initializer assigned gets back what it gave it, before the rest are cleared (RegionRestore).
                var restored = CallIn(b, RegionRestore(), LLVMBuildLoad2(b, _ptr, _regionStaticTable, ""), LLVMBuildLoad2(b, _i64, _regionStaticCount, ""), regionBase, regionNext, starts, module);
                var slotTable = LLVMBuildLoad2(b, _ptr, _regionSlotTable, "");
                var slotCount = LLVMBuildLoad2(b, _i64, _regionSlotCount, "");
                LLVMBuildBr(b, statics);
                LLVMPositionBuilderAtEnd(b, statics);
                var slotIndex = LLVMBuildPhi(b, _i64, "slot.index");
                var imageCount = LLVMBuildPhi(b, _i64, "image.count");
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, slotIndex, slotCount), staticsBody, threads);
                LLVMPositionBuilderAtEnd(b, staticsBody);
                var slotPlace = LLVMBuildLoad2(b, _ptr, LLVMBuildGEP2(b, _ptr, slotTable, [slotIndex], 1, ""), "");
                var inStatics = ClearIn(b, fn, slotPlace, regionBase, regionNext, starts, module, LLVMConstInt(_i32, 0, 0), imageCount);
                var nextSlot = LLVMBuildAdd(b, slotIndex, Bytes(1), "");
                var staticsFrom = LLVMGetInsertBlock(b);
                LLVMBuildBr(b, statics);
                LLVMAddIncoming(slotIndex, [Bytes(0), nextSlot], [image, staticsFrom], 2);
                LLVMAddIncoming(imageCount, [restored, inStatics], [image, staticsFrom], 2);

                // Each thread's thread-locals, its block found through the threads' registry (Threads).
                LLVMPositionBuilderAtEnd(b, threads);
                threadCount = imageCount;
                if (threadSlots.Count > 0)
                {
                    var threadLoop = BlockOf(fn, "threads.loop");
                    var threadBody = BlockOf(fn, "threads.body");
                    var threadsDone = BlockOf(fn, "threads.done");
                    var mine = ThreadBlock(b);
                    var linkOffset = LLVMBuildSub(b, Integer(b, ThreadLocalAddress(b, ThreadLink)), Integer(b, mine), "");
                    LockThreads(b, fn);
                    var firstThread = LLVMBuildLoad2(b, _ptr, Threads, "");
                    var lockedFrom = LLVMGetInsertBlock(b);
                    LLVMBuildBr(b, threadLoop);
                    LLVMPositionBuilderAtEnd(b, threadLoop);
                    var threadBlock = LLVMBuildPhi(b, _ptr, "thread.block");
                    var inThreads = LLVMBuildPhi(b, _i64, "in.threads");
                    LLVMBuildCondBr(b, LLVMBuildIsNull(b, threadBlock, ""), threadsDone, threadBody);
                    LLVMPositionBuilderAtEnd(b, threadBody);
                    var afterThread = LLVMBuildAdd(b, inThreads, CallIn(b, scanThread, threadBlock, mine, regionBase, regionNext, starts), "");
                    var nextThread = LLVMBuildLoad2(b, _ptr, Offset(b, threadBlock, linkOffset), "");
                    LLVMBuildBr(b, threadLoop);
                    LLVMAddIncoming(threadBlock, [firstThread, nextThread], [lockedFrom, threadBody], 2);
                    LLVMAddIncoming(inThreads, [imageCount, afterThread], [lockedFrom, threadBody], 2);
                    LLVMPositionBuilderAtEnd(b, threadsDone);
                    UnlockThreads(b);
                    threadCount = inThreads;
                }
                threadCountFrom = LLVMGetInsertBlock(b);
                LLVMBuildBr(b, heap);
            }
            _ = threadCountFrom;

            // The process heap's blocks in use that are the program's objects (counted objects, objects made outside any
            // region), by their maps: HeapWalk on Windows, or PosixHeapHead intrusive list on Mach-O.
            LLVMPositionBuilderAtEnd(b, heap);
            IntPtr processHeap = IntPtr.Zero;
            IntPtr heapCount;
            if (_isPosix)
            {
                PosixLock(b, PosixHeapLock);
                var firstNode = LLVMBuildLoad2(b, _ptr, PosixHeapHead, "");
                LLVMBuildBr(b, heapLoop);
                LLVMPositionBuilderAtEnd(b, heapLoop);
                var node = LLVMBuildPhi(b, _ptr, "heap.node");
                heapCount = LLVMBuildPhi(b, _i64, "heap.count");
                LLVMBuildCondBr(b, LLVMBuildIsNull(b, node, ""), heapDone, heapBody);
                LLVMPositionBuilderAtEnd(b, heapBody);
                var data = Offset(b, node, Bytes(PosixHeapHeaderSize));
                var dataSize = Word(b, node, 16, _i64);
                var inObject = CallIn(b, scanObject, data, dataSize, regionBase, regionNext, starts, LLVMConstInt(_i32, 1, 0));
                var notObject = Compare(b, LlvmIntPredicate.EQ, inObject, Bytes(ulong.MaxValue));
                LLVMBuildCondBr(b, notObject, heapNext, heapObject);
                LLVMPositionBuilderAtEnd(b, heapObject);
                var afterObject = LLVMBuildAdd(b, heapCount, inObject, "");
                LLVMBuildBr(b, heapNext);
                LLVMPositionBuilderAtEnd(b, heapNext);
                var afterBlock = LLVMBuildPhi(b, _i64, "after.block");
                LLVMAddIncoming(afterBlock, [heapCount, afterObject], [heapBody, heapObject], 2);
                var nextNode = Word(b, node, 8, _ptr);
                LLVMBuildBr(b, heapLoop);
                LLVMAddIncoming(node, [firstNode, nextNode], [heap, heapNext], 2);
                LLVMAddIncoming(heapCount, [threadCount, afterBlock], [heap, heapNext], 2);
                LLVMPositionBuilderAtEnd(b, heapDone);
                PosixUnlock(b, PosixHeapLock);
            }
            else
            {
                processHeap = CallIn(b, Import("GetProcessHeap"));
                CallIn(b, Import("HeapLock"), processHeap);
                for (int i = 0; i < 5; i++) LLVMBuildStore(b, Bytes(0), At(b, heapEntry, 8 * i));
                LLVMBuildBr(b, heapLoop);
                LLVMPositionBuilderAtEnd(b, heapLoop);
                heapCount = LLVMBuildPhi(b, _i64, "heap.count");
                var walked = CallIn(b, Import("HeapWalk"), processHeap, heapEntry);
                LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.NE, walked, LLVMConstInt(_i32, 0, 0)), heapBody, heapDone);
                LLVMPositionBuilderAtEnd(b, heapBody);
                var busy = Compare(b, LlvmIntPredicate.NE, LLVMBuildAnd(b, Word(b, heapEntry, _isX86 ? 10 : 14, _i16), LLVMConstInt(_i16, 4 /* PROCESS_HEAP_ENTRY_BUSY */, 0), ""), LLVMConstInt(_i16, 0, 0));
                LLVMBuildCondBr(b, busy, heapCheck, heapNext);
                // Every block is 8/16-byte granular, so its first word can be read.
                LLVMPositionBuilderAtEnd(b, heapCheck);
                var data = Word(b, heapEntry, 0, _ptr);
                var dataSize = LLVMBuildZExt(b, Word(b, heapEntry, _isX86 ? 4 : 8, _i32), _i64, "");
                var inObject = CallIn(b, scanObject, data, dataSize, regionBase, regionNext, starts, LLVMConstInt(_i32, 1, 0));
                var notObject = Compare(b, LlvmIntPredicate.EQ, inObject, Bytes(ulong.MaxValue));
                LLVMBuildCondBr(b, notObject, heapNext, heapObject);
                LLVMPositionBuilderAtEnd(b, heapObject);
                var afterObject = LLVMBuildAdd(b, heapCount, inObject, "");
                LLVMBuildBr(b, heapNext);
                LLVMPositionBuilderAtEnd(b, heapNext);
                var afterBlock = LLVMBuildPhi(b, _i64, "after.block");
                LLVMAddIncoming(afterBlock, [heapCount, heapCount, afterObject], [heapBody, heapCheck, heapObject], 3);
                LLVMBuildBr(b, heapLoop);
                LLVMAddIncoming(heapCount, [threadCount, afterBlock], [heap, heapNext], 2);
                LLVMPositionBuilderAtEnd(b, heapDone);
                CallIn(b, Import("HeapUnlock"), processHeap);
            }
            OsLockShared(b, RegionsLock);
            var firstOther = LLVMBuildLoad2(b, _ptr, RegionList, "");
            LLVMBuildBr(b, others);

            // The other live regions' objects.
            LLVMPositionBuilderAtEnd(b, others);
            var other = LLVMBuildPhi(b, _ptr, "other");
            var othersCount = LLVMBuildPhi(b, _i64, "others.count");
            LLVMBuildCondBr(b, LLVMBuildIsNull(b, other, ""), unlink, othersBody);
            LLVMPositionBuilderAtEnd(b, othersBody);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, other, record), othersNext, othersScan);
            LLVMPositionBuilderAtEnd(b, othersScan);
            var inOther = LLVMBuildAdd(b, othersCount, CallIn(b, scanObjects, other, regionBase, regionNext, starts), "");
            LLVMBuildBr(b, othersNext);
            LLVMPositionBuilderAtEnd(b, othersNext);
            var afterOther = LLVMBuildPhi(b, _i64, "after.other");
            LLVMAddIncoming(afterOther, [othersCount, inOther], [othersBody, othersScan], 2);
            var nextOther = Word(b, other, RegionLink, _ptr);
            LLVMBuildBr(b, others);
            LLVMAddIncoming(other, [firstOther, nextOther], [heapDone, othersNext], 2);
            LLVMAddIncoming(othersCount, [heapCount, afterOther], [heapDone, othersNext], 2);

            // The region out of the list of live ones.
            LLVMPositionBuilderAtEnd(b, unlink);
            OsUnlockShared(b, RegionsLock);
            OsLockExclusive(b, RegionsLock);
            var link = Word(b, record, RegionLink, _ptr);
            var head = LLVMBuildLoad2(b, _ptr, RegionList, "");
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, head, record), unlinkHead, unlinkLoop);
            LLVMPositionBuilderAtEnd(b, unlinkHead);
            LLVMBuildStore(b, link, RegionList);
            LLVMBuildBr(b, release);
            LLVMPositionBuilderAtEnd(b, unlinkLoop);
            var before = LLVMBuildPhi(b, _ptr, "before");
            var after = Word(b, before, RegionLink, _ptr);
            LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.EQ, after, record), unlinkFound, unlinkLoop);
            LLVMAddIncoming(before, [head, after], [unlink, unlinkLoop], 2);
            LLVMPositionBuilderAtEnd(b, unlinkFound);
            SetWord(b, before, RegionLink, link);
            LLVMBuildBr(b, release);

            // Its memory released, and the thread's current region as it was.
            LLVMPositionBuilderAtEnd(b, release);
            OsUnlockExclusive(b, RegionsLock);
            OsVirtualRelease(b, Address(b, regionBase), Bytes(RegionReserve));
            OsVirtualRelease(b, starts, startsSize);
            if (_isPosix) CallIn(b, PosixImport("free"), record);
            else CallIn(b, Import("HeapFree"), processHeap, LLVMConstInt(_i32, 0, 0), record);
            LLVMBuildStore(b, LLVMBuildSelect(b, Compare(b, LlvmIntPredicate.EQ, saved, record), LLVMConstNull(_ptr), saved, ""), current);
            if (_trace)
            {
                var trace = new TraceText(this, b);
                trace.Text("region freed: 0x");
                trace.Hex(othersCount);
                trace.Text(" references to its objects cleared\r\n");
            }
            LLVMBuildRet(b, othersCount);
        }
        finally { LLVMDisposeBuilder(b); }
        return _regionFree;
    }

    /// <summary>
    /// Under BackendOptions.Trace, a reference cleared (RegionScan): the type of the object it referred to (a freed one's, as
    /// "a freed object"), where it was, from origin, and in what; the first RegionReportLimit of the program's of that kind.
    /// </summary>
    void ReportCleared(IntPtr b, IntPtr fn, IntPtr instance, IntPtr place, IntPtr origin, IntPtr kind)
    {
        var report = BlockOf(fn, "report");
        var named = BlockOf(fn, "report.named");
        var unnamed = BlockOf(fn, "report.freed");
        var where = BlockOf(fn, "report.where");
        var reported = BlockOf(fn, "reported");
        var counter = LLVMBuildGEP2(b, _i64, RegionReports, [LLVMBuildZExt(b, kind, _i64, "")], 1, "");
        var count = LLVMBuildLoad2(b, _i64, counter, "");
        LLVMBuildCondBr(b, Compare(b, LlvmIntPredicate.ULT, count, Bytes(RegionReportLimit)), report, reported);
        LLVMPositionBuilderAtEnd(b, report);
        LLVMBuildStore(b, LLVMBuildAdd(b, count, Bytes(1), ""), counter);
        var trace = new TraceText(this, b);
        trace.Text("region: a reference to ");
        var descriptor = LLVMBuildLoad2(b, _ptr, instance, "");
        LLVMBuildCondBr(b, LLVMBuildAnd(b, LLVMBuildIsNotNull(b, descriptor, ""), Compare(b, LlvmIntPredicate.NE, descriptor, FreedDescriptor()), ""), named, unnamed);
        LLVMPositionBuilderAtEnd(b, named);
        trace.Name(descriptor);
        LLVMBuildBr(b, where);
        LLVMPositionBuilderAtEnd(b, unnamed);
        trace.Text("a freed object");
        LLVMBuildBr(b, where);
        LLVMPositionBuilderAtEnd(b, where);
        trace.Text(" cleared at +0x");
        trace.Hex(LLVMBuildSub(b, Integer(b, place), Integer(b, origin), ""));
        trace.Text(" in ");
        trace.Digit(kind);
        trace.Text(" (0 the image, 1 the heap, 2 a region, 3 a static given back its initializer's value)\r\n");
        LLVMBuildBr(b, reported);
        LLVMPositionBuilderAtEnd(b, reported);
    }

    /// <summary>Text written to the standard error in a runtime function, as CheckNotFreed writes it.</summary>
    sealed class TraceText(Lowering lowering, IntPtr b)
    {
        public void Text(string line)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(line);
            var text = LLVMAddGlobal(lowering.LlvmModule, LLVMArrayType2(lowering._i8, (ulong)bytes.Length), "trace");
            LLVMSetInitializer(text, LLVMConstArray2(lowering._i8, [.. bytes.Select(c => LLVMConstInt(lowering._i8, c, 0))], (ulong)bytes.Length));
            LLVMSetLinkage(text, LlvmLinkage.Internal);
            Write(text, LLVMConstInt(lowering._i32, (ulong)bytes.Length, 0));
        }

        /// <summary>A 64-bit value as sixteen hexadecimal digits.</summary>
        public void Hex(IntPtr value)
        {
            var digits = LLVMBuildAlloca(b, LLVMArrayType2(lowering._i8, 16), "hex");
            for (int i = 0; i < 16; i++)
            {
                var nibble = LLVMBuildTrunc(b, LLVMBuildAnd(b, LLVMBuildLShr(b, value, LLVMConstInt(lowering._i64, (ulong)(60 - 4 * i), 0), ""), LLVMConstInt(lowering._i64, 15, 0), ""), lowering._i8, "");
                var digit = LLVMBuildSelect(b, LLVMBuildICmp(b, LlvmIntPredicate.ULT, nibble, LLVMConstInt(lowering._i8, 10, 0), ""),
                    LLVMBuildAdd(b, nibble, LLVMConstInt(lowering._i8, 48, 0), ""), LLVMBuildAdd(b, nibble, LLVMConstInt(lowering._i8, 87, 0), ""), "");
                LLVMBuildStore(b, digit, LLVMBuildGEP2(b, lowering._i8, digits, [LLVMConstInt(lowering._i64, (ulong)i, 0)], 1, ""));
            }
            Write(digits, LLVMConstInt(lowering._i32, 16, 0));
        }

        /// <summary>A value from 0 to 9 as its digit.</summary>
        public void Digit(IntPtr value)
        {
            var digit = LLVMBuildAlloca(b, lowering._i8, "digit");
            LLVMBuildStore(b, LLVMBuildAdd(b, LLVMBuildTrunc(b, value, lowering._i8, ""), LLVMConstInt(lowering._i8, 48, 0), ""), digit);
            Write(digit, LLVMConstInt(lowering._i32, 1, 0));
        }

        /// <summary>A type's name, from its descriptor: the descriptor's third word, a string, its length at 12 and its UTF-16 units at 16.</summary>
        public void Name(IntPtr descriptor)
        {
            var name = LLVMBuildLoad2(b, lowering._ptr, lowering.At(b, descriptor, lowering.NameOffset), "");
            var units = LLVMBuildLoad2(b, lowering._i32, lowering.At(b, name, lowering.LengthOffset), "");
            if (lowering._isPosix) CallIn(b, lowering.PosixWriteUtf16Stderr(), lowering.At(b, name, 16), units);
            else Write(lowering.At(b, name, 16), LLVMBuildMul(b, units, LLVMConstInt(lowering._i32, 2, 0), ""));
        }

        void Write(IntPtr bytes, IntPtr length) => lowering.OsWriteStderr(b, bytes, length);
    }

    /// <summary>__nc_committed(): the memory the process has committed (K32GetProcessMemoryInfo on Windows, task_info on macOS).</summary>
    (IntPtr Function, IntPtr Type) Committed()
    {
        if (_committed.Function != IntPtr.Zero) return _committed;
        if (_image is BackendImage.Client or BackendImage.Library && ImporterOf("__nc_committed") is not null)
            return _committed = ImportedCoreRegion("__nc_committed", _i64, []);
        _committed = RuntimeFunction("__nc_committed", _i64, []);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(_committed.Function, "entry"));
            if (_isPosix) EmitPosixCommittedBody(b);
            else
            {
                // PROCESS_MEMORY_COUNTERS: 40 bytes on Win32 (PagefileUsage u32 at 32), 72 bytes on Win64 (PagefileUsage u64 at 56).
                var counters = LLVMBuildAlloca(b, LLVMArrayType2(_i64, 9), "counters");
                var cb = _isX86 ? 40UL : 72UL;
                LLVMBuildStore(b, LLVMConstInt(_i32, cb, 0), counters);
                CallIn(b, Import("K32GetProcessMemoryInfo"), CallIn(b, Import("GetCurrentProcess")), counters, LLVMConstInt(_i32, cb, 0));
                LLVMBuildRet(b, _isX86 ? LLVMBuildZExt(b, Word(b, counters, 32, _i32), _i64, "") : Word(b, counters, 56, _i64));
            }
        }
        finally { LLVMDisposeBuilder(b); }
        return _committed;
    }

    /// <summary>A RegionCall: its runtime function called, a region's handle the record's address.</summary>
    IntPtr Region(RegionCall rc)
    {
        // A module that makes no region has none current (UsesRegions); its arguments are evaluated all the same.
        if (!UsesRegions)
        {
            foreach (var argument in rc.Arguments) Expression(argument);
            return rc.Op is RegionOp.Use or RegionOp.Hold or RegionOp.Release ? IntPtr.Zero : LLVMConstInt(_i64, 0, 0);
        }
        switch (rc.Op)
        {
            case RegionOp.New:
                return LLVMBuildPtrToInt(_builder, EmitCall(RegionNew().Type, RegionNew().Function, [], mayThrow: false), _i64, "");
            case RegionOp.Current:
                return _image is BackendImage.Client or BackendImage.Library
                    ? LLVMBuildPtrToInt(_builder, EmitCall(RegionCurrentGet().Type, RegionCurrentGet().Function, [], mayThrow: false), _i64, "")
                    : LLVMBuildPtrToInt(_builder, LLVMBuildLoad2(_builder, _ptr, RegionCurrent(_builder), ""), _i64, "");
            case RegionOp.Use:
                if (_image is BackendImage.Client or BackendImage.Library)
                    EmitCall(RegionUse().Type, RegionUse().Function, [LLVMBuildIntToPtr(_builder, Expression(rc.Arguments[0]), _ptr, "")], mayThrow: false);
                else
                {
                    // Every Thread.Run() calls RegionOp.Use at startup (even with region 0), so registering here
                    // ensures threads that never allocate in a region still have their [ThreadStatic] slots scanned.
                    if (_isPosix && ThreadSlots().Count > 0)
                    {
                        var reg = PosixRegisterThread();
                        EmitCall(reg.Type, reg.Function, [], mayThrow: false);
                    }
                    LLVMBuildStore(_builder, LLVMBuildIntToPtr(_builder, Expression(rc.Arguments[0]), _ptr, ""), RegionCurrent(_builder));
                }
                return IntPtr.Zero;
            case RegionOp.Hold or RegionOp.Release:
            {
                if (_image is BackendImage.Client or BackendImage.Library)
                {
                    var fn = RegionHoldOrRelease(rc.Op == RegionOp.Hold);
                    EmitCall(fn.Type, fn.Function, [LLVMBuildIntToPtr(_builder, Expression(rc.Arguments[0]), _ptr, "")], mayThrow: false);
                    return IntPtr.Zero;
                }
                // The region's count of holds changed, which its free waits to see 0 (RegionFree); a region of 0 is none.
                var held = LLVMBuildIntToPtr(_builder, Expression(rc.Arguments[0]), _ptr, "");
                var change = NewBlock("region.hold");
                var changed = NewBlock("region.held");
                LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, held, ""), changed, change);
                MoveTo(change);
                LLVMBuildAtomicRMW(_builder, rc.Op == RegionOp.Hold ? LlvmAtomicRmwOp.Add : LlvmAtomicRmwOp.Sub, At(held, RegionHolds), Bytes(1),
                    LlvmAtomicOrdering.SequentiallyConsistent, 0);
                LLVMBuildBr(_builder, changed);
                MoveTo(changed);
                return IntPtr.Zero;
            }
            default:
                var region = LLVMBuildIntToPtr(_builder, Expression(rc.Arguments[0]), _ptr, "");
                return EmitCall(RegionFree().Type, RegionFree().Function, [region], mayThrow: false);
        }
    }

    /// <summary>
    /// A class's new object in this thread's current region, if it has one and the region has room, else on the process
    /// heap; zeroed, either way, of the class's instance size (InstanceSize), the region's header not counted.
    /// </summary>
    IntPtr AllocateInRegion(ClassInfo info)
    {
        var size = LLVMConstInt(_i64, InstanceSize(info), 0);
        if (MultiImageRegions)
        {
            var allocCurrent = RegionAllocCurrent();
            return EmitCall(allocCurrent.Type, allocCurrent.Function, [size], mayThrow: false);
        }
        var current = LLVMBuildLoad2(_builder, _ptr, RegionCurrent(_builder), "");
        var inRegion = NewBlock("alloc.region");
        var onHeap = NewBlock("alloc.heap");
        var made = NewBlock("alloc.made");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, current, ""), onHeap, inRegion);
        MoveTo(inRegion);
        var placed = EmitCall(RegionAlloc().Type, RegionAlloc().Function, [current, size], mayThrow: false);
        var placedFrom = LLVMGetInsertBlock(_builder);
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, placed, ""), onHeap, made);
        MoveTo(onHeap);
        var heap = OsHeapAllocZero(_builder, size);
        var ok = NewBlock("alloc.ok");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, heap, ""), TrapBlock(), ok);
        MoveTo(ok);
        LLVMBuildBr(_builder, made);
        MoveTo(made);
        var instance = LLVMBuildPhi(_builder, _ptr, "instance");
        LLVMAddIncoming(instance, [placed, heap], [placedFrom, ok], 2);
        return instance;
    }

    /// <summary>
    /// Free of an object in a region: finalized and marked freed, its memory the region's until the region is freed;
    /// nothing while its region is being freed, which finalizes it, or when Free finalized it already. Its block is left
    /// for Free's own code when the object is on the process heap. Under BackendOptions.Trace, a Free of an object that Free
    /// finalized already is reported, as on the heap (FreeObject), while the region is being freed too: its free's walk
    /// finalizes the objects it finds without marking them, so only Free has marked this one.
    /// </summary>
    void FreeInRegion(IntPtr instance, IntPtr onHeap, IntPtr done)
    {
        var region = EmitCall(RegionOf().Type, RegionOf().Function, [instance], mayThrow: false);
        var inRegion = NewBlock("free.region");
        var finalize = NewBlock("free.region.finalize");
        LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, region, ""), onHeap, inRegion);
        MoveTo(inRegion);
        if (_trace) NotFreed(instance, FreedUse.Free);
        var freeing = LLVMBuildLoad2(_builder, _i64, At(region, RegionFreeing), "");
        var descriptor = LLVMBuildLoad2(_builder, _ptr, instance, "");
        var skip = LLVMBuildOr(_builder, Compare(_builder, LlvmIntPredicate.NE, freeing, Bytes(0)), Compare(_builder, LlvmIntPredicate.EQ, descriptor, FreedDescriptor()), "");
        LLVMBuildCondBr(_builder, skip, done, finalize);
        MoveTo(finalize);
        EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), LLVMBuildLoad2(_builder, _ptr, At(descriptor, DestroyOffset), ""), [instance]);
        LLVMBuildStore(_builder, FreedDescriptor(), instance);
        LLVMBuildBr(_builder, done);
    }
}
