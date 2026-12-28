// The lowering's entry points (Lowering.cs): the program's entry and finalizers, a DLL's entry and its exports.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// The entry point the linker names: it runs the module's data initializers, then its initializers, in their order, then
    /// calls its entry function, then runs the module's finalizers in their order (NCP0017 and NCP0023 checked their shapes).
    /// </summary>
    void EmitEntry(string entry, BackendOptions options, bool guarded = false)
    {
        var symbol = options.EntrySymbol;
        _where = symbol;
        var main = _functions[entry];
        // The loader calls the entry point. Returning from it would end only its thread: the process would end with the
        // last thread, which can be one of the loader's own, and with that thread's code, 0 (TO-DO "Modularize Native Execution Testing"). So it
        // ends the process with the program's result, as the C runtime does.
        var fnType = _isPosix ? LLVMFunctionType(_i32, [_i32, _ptr, _ptr], 3, 0) : LLVMFunctionType(_i32, [], 0, 0);
        var fn = LLVMAddFunction(llvmModule, symbol, fnType);
        var builder = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(builder, LLVMAppendBasicBlockInContext(context, fn, "entry"));
            if (_isPosix) StorePosixEntryArgs(builder, fn);
            // A client image patches its words that refer to other images, and starts the core and the libraries, first (Images.cs).
            if (_image == BackendImage.Client) EmitImagesStart(builder);
            // On first use, the FirstUseInitializers run where an EnsureInitialized first names them, not here; $start
            // (Guard) runs the others itself.
            foreach (var name in guarded ? [] : StartFunctions())
            {
                var initializer = _functions[name];
                LLVMBuildCall2(builder, initializer.Type, initializer.Value, [], 0, "");
            }
            var result = LLVMBuildCall2(builder, main.Type, main.Value, [], 0, main.Hnir.Return is VoidType ? "" : "exit");
            // The modules' finalizers once the entry function has returned ("Across" slice 1, Documents/architecture/
            // pascal-csharp-across-draft.md, section 4), those RunFinalizers has not begun ("Across" slice 3, section 5.2); $start
            // runs them itself.
            if (!guarded && _runFinalizers is { } runFinalizers) LLVMBuildCall2(builder, runFinalizers.Type, runFinalizers.Value, [], 0, "");
            var exitCode = main.Hnir.Return is VoidType ? LLVMConstInt(_i32, 0, 0) : result;
            if (_isPosix)
            {
                LLVMBuildRet(builder, exitCode);
            }
            else
            {
                var exit = Import("ExitProcess");
                CallIn(builder, exit, exitCode);
                LLVMBuildUnreachable(builder);
            }
        }
        finally { LLVMDisposeBuilder(builder); }
    }

    /// <summary>
    /// A program's finalizers (Module.Finalizers; the "Across" draft's slice 1, section 4), which its entry runs in
    /// their order once the entry function has returned, or the unhandled-exception handler has: the reverse of the initialization
    /// of what they finalize, as a join lists them (NlibJoin). Not those of another image, which finalizes its own.
    /// </summary>
    IEnumerable<string> ProgramFinalizers() => module.Finalizers.Where(n => !_imported.Contains(n));

    /// <summary>
    /// What a program runs at its start, before its entry function, and a DLL when it is loaded: its data initializers, then its
    /// initializers that run at start ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.2), in
    /// their order; not those of another image, which starts its own.
    /// </summary>
    IEnumerable<string> StartFunctions() =>
        module.DataInitializers.Where(n => !_imported.Contains(n)).Concat(module.Initializers.Where(n => !_firstUse.Contains(n) && !_imported.Contains(n)));

    const string RunFinalizersFunction = "$runFinalizers", RunFinalizersStep = "$runFinalizersStep";

    /// <summary>
    /// Where the module has finalizers of its own (ProgramFinalizers), $runFinalizers ("Across" slice 3, Documents/architecture/
    /// pascal-csharp-across-draft.md, section 5.2): each finalizer a step, which a global counts as it begins, so that one
    /// called again, by RunFinalizers in a finalizer (Pascal's Halt in a finalization section), goes on with the next, and does
    /// nothing once all have begun. The entry, $start, $detach and RunFinalizers call it. Declared before the functions are
    /// lowered, which call it, and lowered after them, as HNIR the backend writes.
    /// </summary>
    Function? DeclareRunFinalizers()
    {
        var finalizers = ProgramFinalizers().ToList();
        if (_image is BackendImage.Client or BackendImage.Library && EmitStopLibraries())
            finalizers.Add("$stopLibraries");
        if (finalizers.Count == 0) return null;
        var step = LLVMAddGlobal(llvmModule, _i32, "global." + RunFinalizersStep);
        LLVMSetLinkage(step, LlvmLinkage.Internal);
        LLVMSetInitializer(step, LLVMConstInt(_i32, 0, 0));
        _globals[RunFinalizersStep] = (step, HType.I32);
        var steps = new List<Stmt>();
        for (int i = 0; i < finalizers.Count; i++)
            steps.Add(new If(new Binary(BinaryOp.Lt, new GlobalRef(RunFinalizersStep), new Const(i + 1, HType.I32)),
                Block.Of(new Assign(new GlobalRef(RunFinalizersStep), new Const(i + 1, HType.I32)), new ExprStmt(new Call(finalizers[i], []))), null));
        var run = new Function(RunFinalizersFunction, FunctionKind.Static, null, [], HType.Void, [], new Block([.. steps]));
        var fnType = LLVMFunctionType(_void, [], 0, 0);
        var fn = LLVMAddFunction(llvmModule, RunFinalizersFunction, fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[RunFinalizersFunction] = (fn, fnType, run);
        _runFinalizers = (fn, fnType);
        return run;
    }

    /// <summary>
    /// $start (TO-DO "M8: Unhandled Exceptions"): the data initializers, the initializers that run at start and the entry point, in a
    /// try whose catch, of the handler's parameter's class, returns the handler's result for the exception; without one, the program's
    /// result. A module with finalizers keeps that result and runs them ($runFinalizers) after the try, in a try of their own whose catch hands the exception to the
    /// handler too, its result then the program's (the "Across" draft's slice 1, section 4).
    /// It is HNIR the backend writes and lowers as any function: the module's own functions are lowered already.
    /// </summary>
    string Guard(string entry, string handler)
    {
        const string name = "$start", caught = "$unhandled", finalizing = "$unhandledFinalizing", exit = "$exitCode";
        var exceptionClass = ((ClassType)_functions[handler].Hnir.Parameters[0].Type).Name;
        var anyObject = module.ExceptionModel is null || exceptionClass != module.ExceptionModel.Class;
        var body = new List<Stmt>(StartFunctions().Select(n => (Stmt)new ExprStmt(new Call(n, []))));
        var finalizers = _runFinalizers is null ? [] : new List<Stmt> { new ExprStmt(new Call(RunFinalizersFunction, [])) };
        Function start;
        if (finalizers.Count == 0)
        {
            if (_functions[entry].Hnir.Return is VoidType) body.AddRange([new ExprStmt(new Call(entry, [])), new Return(new Const(0, HType.I32))]);
            else body.Add(new Return(new Call(entry, [])));
            start = new Function(name, FunctionKind.Static, null, [], HType.I32, [new Local(caught, new ClassType(exceptionClass))],
                Block.Of(new Try(new Block([.. body]), [new Catch(exceptionClass, caught, null, Block.Of(new Return(new Call(handler, [new LocalRef(caught)])))) { AnyObject = anyObject }], null)));
        }
        else
        {
            body.Add(_functions[entry].Hnir.Return is VoidType
                ? new ExprStmt(new Call(entry, [])) : new Assign(new LocalRef(exit), new Call(entry, [])));
            start = new Function(name, FunctionKind.Static, null, [], HType.I32,
                [new Local(caught, new ClassType(exceptionClass)), new Local(finalizing, new ClassType(exceptionClass)), new Local(exit, HType.I32)],
                Block.Of(
                    new Assign(new LocalRef(exit), new Const(0, HType.I32)),
                    new Try(new Block([.. body]), [new Catch(exceptionClass, caught, null, Block.Of(new Assign(new LocalRef(exit), new Call(handler, [new LocalRef(caught)])))) { AnyObject = anyObject }], null),
                    new Try(new Block([.. finalizers]), [new Catch(exceptionClass, finalizing, null, Block.Of(new Assign(new LocalRef(exit), new Call(handler, [new LocalRef(finalizing)])))) { AnyObject = anyObject }], null),
                    new Return(new LocalRef(exit))));
        }
        var fnType = LLVMFunctionType(_i32, [], 0, 0);
        var fn = LLVMAddFunction(llvmModule, name, fnType);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[name] = (fn, fnType, start);
        LowerFunction(start);
        return name;
    }

    /// <summary>
    /// A DLL's entry point (BackendOptions.Dll; TO-DO "Platform: DLLs Loaded by Any Program"), DllMain(instance, reason, reserved),
    /// which the loader calls under its lock: at the loading (1), $attach, the data initializers and the initializers that run at start, in their order; at
    /// a thread's start (2) and end (3), the library notification with the reason; at the unloading (0), $detach, the notification
    /// and then the finalizers, in their order. In a module that can raise an exception and has a handler for it, $attach and
    /// $detach run in a try whose catch hands the exception to the handler, and an exception $attach meets fails the loading
    /// (FALSE). TRUE otherwise.
    /// </summary>
    void EmitDllEntry(BackendOptions options)
    {
        _where = options.EntrySymbol;
        var guard = module.UnhandledHandler is { } handler && _raises ? handler : null;
        Function Guarded(string name, HType result, IEnumerable<Stmt> body, Expr? done, Expr? failed)
        {
            ImmutableArray<Stmt> statements = [.. body, .. done is null ? [] : new Stmt[] { new Return(done) }];
            if (guard is null) return new Function(name, FunctionKind.Static, null, [], result, [], new Block(statements));
            const string caught = "$caught";
            var exceptionClass = ((ClassType)_functions[guard].Hnir.Parameters[0].Type).Name;
            ImmutableArray<Stmt> handled = [new ExprStmt(new Call(guard, [new LocalRef(caught)])), .. failed is null ? [] : new Stmt[] { new Return(failed) }];
            return new Function(name, FunctionKind.Static, null, [], result, [new Local(caught, new ClassType(exceptionClass))],
                Block.Of(new Try(new Block(statements), [new Catch(exceptionClass, caught, null, new Block(handled))], null)));
        }
        Stmt CallOf(string function, params Expr[] arguments) => new ExprStmt(new Call(function, [.. arguments]));
        var initializers = StartFunctions().Select(n => CallOf(n));
        var attach = Guarded("$attach", HType.I32, initializers, new Const(1, HType.I32), new Const(0, HType.I32));
        var notification = module.LibraryNotification;
        var finalizers = (notification is null ? [] : new[] { CallOf(notification, new Const(0, HType.I32)) }).Concat(_runFinalizers is null ? [] : [CallOf(RunFinalizersFunction)]);
        var detach = Guarded("$detach", HType.Void, finalizers, null, null);
        foreach (var f in new[] { attach, detach })
        {
            var type = LLVMFunctionType(f.Return is VoidType ? _void : _i32, [], 0, 0);
            var made = LLVMAddFunction(llvmModule, f.Name, type);
            LLVMSetLinkage(made, LlvmLinkage.Internal);
            _functions[f.Name] = (made, type, f);
            LowerFunction(f);
        }

        if (_isPosix)
        {
            EmitPosixSharedInit(finalizers.Any());
            return;
        }

        var fnType = LLVMFunctionType(_i32, [_ptr, _i32, _ptr], 3, 0);
        var fn = LLVMAddFunction(llvmModule, options.EntrySymbol, fnType);
        if (_isX86) LLVMSetFunctionCallConv(fn, X86StdCall);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            var entry = BlockOf(fn, "entry");
            var loading = BlockOf(fn, "attach");
            var unloading = BlockOf(fn, "detach");
            var thread = BlockOf(fn, "thread");
            var done = BlockOf(fn, "done");
            LLVMPositionBuilderAtEnd(b, entry);
            var reason = LLVMGetParam(fn, 1);
            var choice = LLVMBuildSwitch(b, reason, done, 4);
            LLVMAddCase(choice, LLVMConstInt(_i32, 1, 0), loading);
            LLVMAddCase(choice, LLVMConstInt(_i32, 0, 0), unloading);
            LLVMAddCase(choice, LLVMConstInt(_i32, 2, 0), thread);
            LLVMAddCase(choice, LLVMConstInt(_i32, 3, 0), thread);
            LLVMPositionBuilderAtEnd(b, loading);
            var attached = _functions["$attach"];
            LLVMBuildRet(b, LLVMBuildCall2(b, attached.Type, attached.Value, [], 0, ""));
            LLVMPositionBuilderAtEnd(b, unloading);
            var detached = _functions["$detach"];
            LLVMBuildCall2(b, detached.Type, detached.Value, [], 0, "");
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, thread);
            if (notification is not null)
            {
                var notified = _functions[notification];
                LLVMBuildCall2(b, notified.Type, notified.Value, [reason], 1, "");
            }
            LLVMBuildBr(b, done);
            LLVMPositionBuilderAtEnd(b, done);
            LLVMBuildRet(b, LLVMConstInt(_i32, 1, 0));
        }
        finally { LLVMDisposeBuilder(b); }
    }

    /// <summary>
    /// POSIX shared-library initializer/finalizer for --target dll:
    /// - Mach-O: registers __nc_dylib_init in llvm.global_ctors (__mod_init_func) and, when finalizers or a library
    ///   notification exist, registers __nc_dylib_fini with __cxa_atexit(..., __dso_handle).
    /// - ELF (Linux): registers __nc_dylib_init in llvm.global_ctors (.init_array) and, when finalizers or a library
    ///   notification exist, registers __nc_dylib_fini in llvm.global_dtors (.fini_array) so dlclose and process exit
    ///   invoke $detach automatically without requiring crtbeginS.o or __dso_handle.
    /// </summary>
    void EmitPosixSharedInit(bool hasDetach)
    {
        var voidFn = LLVMFunctionType(_void, [], 0, 0);
        IntPtr fini = IntPtr.Zero;
        if (hasDetach)
        {
            var finiType = _isElf ? voidFn : LLVMFunctionType(_void, [_ptr], 1, 0);
            fini = LLVMAddFunction(llvmModule, "__nc_dylib_fini", finiType);
            LLVMSetLinkage(fini, LlvmLinkage.Internal);
            var fb = LLVMCreateBuilderInContext(context);
            try
            {
                LLVMPositionBuilderAtEnd(fb, BlockOf(fini, "entry"));
                var detached = _functions["$detach"];
                LLVMBuildCall2(fb, detached.Type, detached.Value, [], 0, "");
                LLVMBuildRetVoid(fb);
            }
            finally { LLVMDisposeBuilder(fb); }
        }

        var init = LLVMAddFunction(llvmModule, "__nc_dylib_init", voidFn);
        LLVMSetLinkage(init, LlvmLinkage.Internal);
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(init, "entry"));
            var attached = _functions["$attach"];
            LLVMBuildCall2(b, attached.Type, attached.Value, [], 0, "");
            if (fini != IntPtr.Zero && !_isElf)
            {
                var atexit = PosixImport("__cxa_atexit");
                LLVMBuildCall2(b, atexit.Type, atexit.Function, [fini, LLVMConstNull(_ptr), ImageBase()], 3, "");
            }
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }

        if (_isElf)
        {
            // LLVM-C's LLVMCreateTargetMachine leaves TargetOptions.UseInitArray=false on x86_64-linux-gnu,
            // which would lower llvm.global_ctors/dtors to legacy .ctors/.dtors (requiring crtbeginS.o).
            // Emit explicit .init_array / .fini_array pointer entries directly and retain them via llvm.used.
            var initArr = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, 1), "__nc_init_array");
            LLVMSetLinkage(initArr, LlvmLinkage.Internal);
            LLVMSetGlobalConstant(initArr, 1);
            LLVMSetSection(initArr, ".init_array");
            LLVMSetAlignment(initArr, 8);
            LLVMSetInitializer(initArr, LLVMConstArray2(_ptr, [init], 1));
            KeepUsed(initArr);

            if (fini != IntPtr.Zero)
            {
                var finiArr = LLVMAddGlobal(llvmModule, LLVMArrayType2(_ptr, 1), "__nc_fini_array");
                LLVMSetLinkage(finiArr, LlvmLinkage.Internal);
                LLVMSetGlobalConstant(finiArr, 1);
                LLVMSetSection(finiArr, ".fini_array");
                LLVMSetAlignment(finiArr, 8);
                LLVMSetInitializer(finiArr, LLVMConstArray2(_ptr, [fini], 1));
                KeepUsed(finiArr);
            }
            return;
        }

        var ctorEntryType = LLVMStructTypeInContext(context, [_i32, _ptr, _ptr], 3, 0);
        var ctorEntry = LLVMConstStructInContext(context, [LLVMConstInt(_i32, 65535, 0), init, LLVMConstNull(_ptr)], 3, 0);
        var ctors = LLVMAddGlobal(llvmModule, LLVMArrayType2(ctorEntryType, 1), "llvm.global_ctors");
        LLVMSetLinkage(ctors, LlvmLinkage.Appending);
        LLVMSetInitializer(ctors, LLVMConstArray2(ctorEntryType, [ctorEntry], 1));
    }

    /// <summary>
    /// The module's exports (TO-DO "Platform: DLLs Loaded by Any Program"): each a function of its own, external, named
    /// Backend.ExportSymbol, which the linker exports under the export's name or ordinal; it calls the exported function, which
    /// stays internal, with its arguments and returns its result, a bool as a byte, as C's and Windows' bool and Pascal's Boolean.
    /// In a library image (--target library), each export calls <paramref name="libraryStart"/> first so dynamically loaded
    /// library DLLs run their ABI checks, fixups, dependency starts, and static initializers once on first entry.
    /// </summary>
    void EmitExports(IntPtr libraryStart = default)
    {
        foreach (var export in module.Exports)
        {
            var target = _functions[export.Function];
            var f = target.Hnir;
            var sig = ComputeCAbiSignature(f.Parameters.Select(p => (p.Type, p.ByRef)), f.Return, f.ReturnsByRef, boolAsByte: true);
            var fn = LLVMAddFunction(llvmModule, Backend.ExportSymbol(export), sig.FunctionType);
            if (LlvmCallConv(f.CallingConvention) is var expCc && expCc != 0) LLVMSetFunctionCallConv(fn, expCc);
            ApplyCAbiFunctionAttributes(fn, sig);
            var b = LLVMCreateBuilderInContext(context);
            try { EmitCAbiWrapperBody(b, fn, target, sig, libraryStart); }
            finally { LLVMDisposeBuilder(b); }
        }
    }

    /// <summary>__ImageBase (COFF), __dso_handle (Mach-O), or hidden __ehdr_start (ELF), which the linker defines at the image's start.</summary>
    IntPtr ImageBase()
    {
        if (_imageBase == IntPtr.Zero)
        {
            _imageBase = LLVMAddGlobal(llvmModule, _i8, _isElf ? "__ehdr_start" : _isMachO ? "__dso_handle" : "__ImageBase");
            if (_isElf) LLVMSetVisibility(_imageBase, 1 /* hidden */);
        }
        return _imageBase;
    }
}
