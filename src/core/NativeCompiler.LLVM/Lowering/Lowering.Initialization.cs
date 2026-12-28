// The lowering's construction and initialization (Lowering.cs): constructing by roles, and initializers run on first use.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// What New calls to construct (TO-DO "M7: Failed Construction"): in a module with an exception class to catch (its
    /// unhandled-exception handler's), $new.&lt;constructor&gt;, HNIR the backend writes: the constructor in a try whose catch
    /// frees the new object, running its destructor chain on what the constructor reached (its other fields are zero),
    /// and throws the exception on, as NC-003 and the NC-002 amendment require. The catch's Free is InstanceOnly: it runs
    /// no root's Free role, as New with InstanceOnly ran no construction role ("Across" slice 5, the draft's section 7.4). A constructor called by this(...) or
    /// base(...) is called directly, so only the new object's own construction frees it. Otherwise the constructor itself.
    /// </summary>
    string Constructing(string constructor)
    {
        if (module.UnhandledHandler is not { } handler) return constructor;
        if (_constructing.TryGetValue(constructor, out var known)) return known;
        var exceptionClass = ((ClassType)_all[handler].Parameters[0].Type).Name;
        var target = _functions[constructor];
        var name = "$new." + constructor;
        // A client or a library calls the wrapper of a constructor that the core's image or a library's DLL defines (Images.cs).
        if (_image is BackendImage.Client or BackendImage.Library && ImporterOf(name) is { } owner)
        {
            _functions[name] = (ImportedFunction(owner, name, target.Type), target.Type, target.Hnir);
            return _constructing[constructor] = name;
        }
        var parameters = target.Hnir.Parameters;
        var wrapper = new Function(name, FunctionKind.Static, null, parameters, HType.Void, [],
            Block.Of(new Try(Block.Of(new ExprStmt(new Call(constructor, [.. parameters.Select(p => (Expr)new ParamRef(p.Name))]))),
                [new Catch(exceptionClass, null, null, Block.Of(new Free(new ParamRef(parameters[0].Name)) { InstanceOnly = true }, new Rethrow()))], null)));
        var fn = LLVMAddFunction(llvmModule, name, target.Type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[name] = (fn, target.Type, wrapper);
        _constructingPending.Add(wrapper);
        return _constructing[constructor] = name;
    }

    /// <summary>
    /// What New of a class whose root names construction roles calls ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 7.4): $construct.&lt;constructor&gt;, HNIR the backend writes: Constructing on the new object, then the constructor and
    /// Constructed in a try whose catch, of every exception (the module's root), runs Unconstructed, or Free where the root names
    /// none, and throws the exception on. Where the roots name no construction role, or with New's InstanceOnly, Constructing's.
    /// </summary>
    string ConstructingByRoles(string className, string constructor)
    {
        var (before, after, failed) = (RoleOf(className, RootRoles.Constructing), RoleOf(className, RootRoles.Constructed), RoleOf(className, RootRoles.Unconstructed));
        if (before is null && after is null && failed is null) return Constructing(constructor);
        var name = "$construct." + constructor;
        if (_functions.ContainsKey(name)) return name;
        var target = _functions[constructor];
        var parameters = target.Hnir.Parameters;
        Expr self = new ParamRef(parameters[0].Name);
        Stmt Run(string role) => new ExprStmt(new Call(role, [self]));
        var body = new List<Stmt>();
        if (before is not null) body.Add(Run(before));
        var constructing = new List<Stmt> { new ExprStmt(new Call(constructor, [.. parameters.Select(p => (Expr)new ParamRef(p.Name))])) };
        if (after is not null) constructing.Add(Run(after));
        var caught = module.RootClass ?? (module.UnhandledHandler is { } handler ? ((ClassType)_all[handler].Parameters[0].Type).Name : null);
        if (caught is null) body.AddRange(constructing);
        else body.Add(new Try(new Block([.. constructing]), [new Catch(caught, null, null, Block.Of(failed is not null ? Run(failed) : new Free(self), new Rethrow()))], null));
        var wrapper = new Function(name, FunctionKind.Static, null, parameters, HType.Void, [], new Block([.. body]));
        var fn = LLVMAddFunction(llvmModule, name, target.Type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[name] = (fn, target.Type, wrapper);
        _constructingPending.Add(wrapper);
        return name;
    }

    /// <summary>The constructors' wrappers' bodies, once the module's own functions are lowered.</summary>
    void CompleteConstructing()
    {
        foreach (var wrapper in _constructingPending) LowerFunction(wrapper);
    }

    /// <summary>
    /// Writes a line to the standard error (BackendOptions.Trace, and a FailFast's constant message), through kernel32's
    /// GetStdHandle and WriteFile, declared here when the module does not import them itself, in the function being lowered
    /// (whose calls EmitCall makes, also inside its funclets). The line's bytes are one private constant, made by one call
    /// (TO-DO "Backend: A FailFast's Constant Message as One Constant": not a constant of each byte, 6.8 million of them for the
    /// compiler module's pruned stubs). The count WriteFile writes goes to one slot of the function's entry block for all its
    /// lines (FunctionState.TraceWritten). A slot made where the line is, a dynamic alloca, left LLVM no call frame reserved
    /// for the function, so its cleanup funclets moved the stack pointer around each call, which their unwind data, without a
    /// frame register, does not describe: an exception that a finally raised while another unwound was unwound from the wrong
    /// place, an access violation at -O0, at -O2 now and then (TO-DO "Platform: --trace Crashes at -O0 When a finally Throws
    /// While Another Exception Is in Flight").
    /// </summary>
    void TraceWrite(string line)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(line + (_isPosix ? "\n" : Environment.NewLine));
        var text = LLVMAddGlobal(llvmModule, LLVMArrayType2(_i8, (ulong)bytes.Length), "trace");
        LLVMSetInitializer(text, LLVMConstStringInContext2(context, bytes, (nuint)bytes.Length, 1));
        LLVMSetGlobalConstant(text, 1);
        LLVMSetLinkage(text, LlvmLinkage.Private);
        if (_isPosix)
        {
            var write = PosixImport("write");
            EmitCall(write.Type, write.Function, [LLVMConstInt(_i32, 2, 0), text, LLVMConstInt(_i64, (ulong)bytes.Length, 0)], mayThrow: false);
            return;
        }
        if (_f.TraceWritten == IntPtr.Zero) _f.TraceWritten = EntryAlloca(_f.Function, _i32, 4, "written");
        var written = _f.TraceWritten;
        var stdHandle = Import("GetStdHandle");
        var writeFile = Import("WriteFile");
        var error = EmitCall(stdHandle.Type, stdHandle.Function, [LLVMConstInt(_i32, unchecked((ulong)-12), 1)], mayThrow: false);
        EmitCall(writeFile.Type, writeFile.Function, [error, text, LLVMConstInt(_i32, (ulong)bytes.Length, 0), written, LLVMConstNull(_ptr)], mayThrow: false);
    }

    /// <summary>
    /// A first-use initializer's state (TO-DO "Async and Await"): 0 before it starts, the system's id of the thread running
    /// it, then -1 once it is done, however it ended.
    /// </summary>
    IntPtr InitializedFlag(string initializer)
    {
        if (_initializedFlags.TryGetValue(initializer, out var flag)) return flag;
        flag = LLVMAddGlobal(llvmModule, _i64, "initialized." + initializer);
        LLVMSetInitializer(flag, LLVMConstInt(_i64, 0, 0));
        LLVMSetLinkage(flag, LlvmLinkage.Internal);
        return _initializedFlags[initializer] = flag;
    }

    const ulong Initialized = ulong.MaxValue;

    /// <summary>Whether a first-use initializer is done: its state read as an acquire, so that what it stored is seen too.</summary>
    IntPtr IsInitialized(string initializer)
    {
        var state = LLVMBuildLoad2(_builder, _i64, InitializedFlag(initializer), "");
        LLVMSetOrdering(state, LlvmAtomicOrdering.Acquire);
        LLVMSetAlignment(state, 8);
        return LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, state, LLVMConstInt(_i64, Initialized, 0), "");
    }

    /// <summary>
    /// $initialized.X: marks a first-use initializer done, as a release. The initializer's body runs in a try whose
    /// finally calls it, so that a thread waiting for it goes on however it ends.
    /// </summary>
    string InitializedMark(string initializer)
    {
        var name = "$initialized." + initializer;
        if (_functions.ContainsKey(name)) return name;
        var type = LLVMFunctionType(_void, [], 0, 0);
        var fn = LLVMAddFunction(llvmModule, name, type);
        LLVMSetLinkage(fn, LlvmLinkage.Internal);
        _functions[name] = (fn, type, new Function(name, FunctionKind.Static, null, [], HType.Void, [], Block.Of()));
        var b = LLVMCreateBuilderInContext(context);
        try
        {
            LLVMPositionBuilderAtEnd(b, BlockOf(fn, "entry"));
            var store = LLVMBuildStore(b, LLVMConstInt(_i64, Initialized, 0), InitializedFlag(initializer));
            LLVMSetOrdering(store, LlvmAtomicOrdering.Release);
            LLVMSetAlignment(store, 8);
            LLVMBuildRetVoid(b);
        }
        finally { LLVMDisposeBuilder(b); }
        return name;
    }
}
