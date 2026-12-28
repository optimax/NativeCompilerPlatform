// The lowering's calls (Lowering.cs): direct, class, interface and delegate calls and their arguments.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    /// <summary>
    /// A call in the current exception-handling context: an invoke where an exception would unwind to a handler of
    /// this function, and with the funclet bundle inside a funclet, as Windows EH requires.
    /// </summary>
    IntPtr EmitCall(IntPtr functionType, IntPtr function, IntPtr[] arguments, bool mayThrow = true, uint callConv = 0)
    {
        if (callConv == 0 && LLVMIsAFunction(function) != IntPtr.Zero) callConv = LLVMGetFunctionCallConv(function);
        var bundles = _f.Funclet != IntPtr.Zero ? new[] { LLVMCreateOperandBundle("funclet", 7, [_f.Funclet], 1) } : [];
        try
        {
            if (mayThrow && _f.Unwind != IntPtr.Zero)
            {
                var next = NewBlock("invoke.next");
                var result = bundles.Length > 0
                    ? LLVMBuildInvokeWithOperandBundles(_builder, functionType, function, arguments, (uint)arguments.Length, next, _f.Unwind, bundles, (uint)bundles.Length, "")
                    : LLVMBuildInvoke2(_builder, functionType, function, arguments, (uint)arguments.Length, next, _f.Unwind, "");
                if (callConv != 0) LLVMSetInstructionCallConv(result, callConv);
                MoveTo(next);
                return result;
            }
            var call = bundles.Length > 0
                ? LLVMBuildCallWithOperandBundles(_builder, functionType, function, arguments, (uint)arguments.Length, bundles, (uint)bundles.Length, "")
                : LLVMBuildCall2(_builder, functionType, function, arguments, (uint)arguments.Length, "");
            if (callConv != 0) LLVMSetInstructionCallConv(call, callConv);
            return call;
        }
        finally
        {
            foreach (var b in bundles) LLVMDisposeOperandBundle(b);
        }
    }

    /// <summary>
    /// A call's arguments, from parameter <paramref name="first"/> on: values, for a by-reference parameter the address of
    /// the place, which the verifier guarantees the argument is, and for a large struct by value the address of a copy (ByCopy).
    /// </summary>
    IntPtr[] Arguments(Function callee, ImmutableArray<Expr> arguments, int first) =>
        [.. arguments.Select((argument, i) => callee.Parameters[first + i] is var p && p.ByRef ? ComOutPlace(callee, p, PlaceAddress(argument))
            : ByCopy(p.Type, false) ? CopyArgument(argument, p.Type) : Expression(argument))];

    /// <summary>LLVM's calling convention PreserveNone (llvm/IR/CallingConv.h, 21).</summary>
    const uint PreserveNone = 21;

    readonly Dictionary<IntPtr, (IntPtr Function, IntPtr Type)> _preserveNoneBridges = [];

    /// <summary>
    /// Emits a call to a PreserveNone target. On AArch64, LLVM 23.1.4 fails to restore a large-frame caller's x19
    /// stack base pointer across a direct PreserveNone call; routing non-PreserveNone callers through a tiny noinline
    /// AAPCS64 bridge preserves x19 without affecting intra-PreserveNone musttail dispatch.
    /// </summary>
    IntPtr EmitPreserveNoneCall(IntPtr fnType, IntPtr target, IntPtr[] args)
    {
        if (_isX86) return EmitCall(fnType, target, args);
        if (!_isArm64 || _f.Hnir.PreserveNone)
        {
            var direct = EmitCall(fnType, target, args);
            LLVMSetInstructionCallConv(direct, PreserveNone);
            return direct;
        }
        if (!_preserveNoneBridges.TryGetValue(fnType, out var bridge))
        {
            var retType = LLVMGetReturnType(fnType);
            var paramTypes = args.Select(LLVMTypeOf).ToArray();
            bridge = RuntimeFunction($"__nc_pnone_bridge.{_preserveNoneBridges.Count}", retType, [_ptr, .. paramTypes]);
            LLVMAddAttributeAtIndex(bridge.Function, unchecked((uint)-1), LLVMCreateEnumAttribute(context, EnumKind("noinline"), 0));
            var b = LLVMCreateBuilderInContext(context);
            try
            {
                LLVMPositionBuilderAtEnd(b, BlockOf(bridge.Function, "entry"));
                var forwarded = new IntPtr[paramTypes.Length];
                for (int i = 0; i < paramTypes.Length; i++) forwarded[i] = LLVMGetParam(bridge.Function, (uint)(i + 1));
                var inner = LLVMBuildCall2(b, fnType, LLVMGetParam(bridge.Function, 0), forwarded, (uint)forwarded.Length, "");
                LLVMSetInstructionCallConv(inner, PreserveNone);
                if (LLVMGetTypeKind(retType) == VoidKind) LLVMBuildRetVoid(b);
                else LLVMBuildRet(b, inner);
            }
            finally { LLVMDisposeBuilder(b); }
            _preserveNoneBridges[fnType] = bridge;
        }
        return EmitCall(bridge.Type, bridge.Function, [target, .. args]);
    }

    /// <summary>
    /// A call: its result, or for a function that returns a reference, the place's address; a large result is written at
    /// the address given (<see cref="ResultByAddress"/>), its last argument.
    /// </summary>
    IntPtr CallPlace(Call c, IntPtr? into = null)
    {
        var callee = _functions[c.Function];
        if (_cAbiImports.TryGetValue(c.Function, out var cAbi))
            return EmitCAbiCall(callee.Value, cAbi, c.Arguments, callee.Hnir.CallingConvention, into);
        var callArguments = Arguments(callee.Hnir, c.Arguments, 0);
        // C# evaluates the receiver and the arguments, then fails the call on a null receiver.
        var method = callee.Hnir.Kind is FunctionKind.Instance or FunctionKind.Virtual;
        if (method) NullChecked(callArguments[0]);
        // Under BackendOptions.Trace, a call of a class's Free role (Module.RootMethods; Native Pascal's TObject.Free, a static
        // function given nil too) on an object freed already is its second Free, reported where the call meets it, before the role
        // calls its destructor through the freed descriptor; any other method's receiver is checked as the method is called.
        if (_trace && IsFreeRole(c.Function)) NotFreed(callArguments[0], FreedUse.Free, mayBeNull: !method);
        else if (_trace && method && ObjectReceiver(callee.Hnir)) NotFreed(callArguments[0], FreedUse.Call);
        // A version for FMA calls the callee's version for FMA, where it has one (DeclareProcessorVersions).
        var function = _inFmaVersion && _fmaVersions.TryGetValue(c.Function, out var version) ? version : callee.Value;
        var finalArgs = into is { } at ? [.. callArguments, at] : callArguments;
        return callee.Hnir.PreserveNone && !_isX86
            ? EmitPreserveNoneCall(callee.Type, function, finalArgs)
            : EmitCall(callee.Type, function, finalArgs, callConv: LlvmCallConv(callee.Hnir.CallingConvention));
    }

    /// <summary>
    /// A call through an interface reference: the function in the method's slot of the reference's table, called with the
    /// object as its receiver. A reference of an interface that derives from the method's (a base's member called after ?.)
    /// is the base's first, whose table the slot is of (TO-DO "M6: The Binder Natively": ICollection&lt;T&gt;.Count on an
    /// IDictionary&lt;TKey, TValue&gt; called its indexer). A large result is written at the address given.
    /// </summary>
    IntPtr InterfaceCall(VirtualCall vc, InterfaceDef definition, IntPtr? into)
    {
        var method = _all[vc.Function];
        var owner = method.Owner!;
        var receiverArguments = TypeOf(vc.Arguments[0]) is InterfaceType receiver && receiver.Name != owner
            ? vc.Arguments.SetItem(0, new HConvert(vc.Arguments[0], new InterfaceType(owner)) { Span = vc.Span }) : vc.Arguments;
        var arguments = Arguments(method, receiverArguments, 0);
        var table = LLVMBuildExtractValue(_builder, arguments[0], 1, "");
        arguments[0] = NullChecked(LLVMBuildExtractValue(_builder, arguments[0], 0, ""));
        if (_trace) NotFreed(arguments[0], FreedUse.InterfaceCall);
        var entry = LLVMBuildGEP2(_builder, _i8, table, [PtrInt(_ptrSize * definition.Methods.IndexOf(vc.Function))], 1, "");
        return EmitCall(ImplementationType(method), LLVMBuildLoad2(_builder, _ptr, entry, ""), into is { } at ? [.. arguments, at] : arguments);
    }

    /// <summary>A class's virtual call: the receiver's descriptor, then the function in the slot of the called function's root declaration.</summary>
    IntPtr ClassCall(VirtualCall vc, IntPtr? into)
    {
        var target = _functions[vc.Function];
        var arguments = Arguments(target.Hnir, vc.Arguments, 0);
        // A class-side function's receiver is the handle, the descriptor itself, whose class side holds its slot (ClassSide.cs).
        if (target.Hnir.IsClassSide) return EmitCall(target.Type, LLVMBuildLoad2(_builder, _ptr, ClassSideSlot(NullChecked(arguments[0]), vc.Function), ""), into is { } on ? [.. arguments, on] : arguments);
        NullChecked(arguments[0]);
        if (_trace && ObjectReceiver(target.Hnir)) NotFreed(arguments[0], FreedUse.Call);
        var descriptor = LLVMBuildLoad2(_builder, _ptr, arguments[0], "");
        var slotAddress = LLVMBuildGEP2(_builder, _i8, descriptor, [PtrInt(VmtOffset + _ptrSize * _slots[vc.Function])], 1, "");
        var function = LLVMBuildLoad2(_builder, _ptr, slotAddress, "");
        return EmitCall(target.Type, function, into is { } at ? [.. arguments, at] : arguments);
    }

    /// <summary>The LLVM type of the functions a delegate of a type calls: its target, then its parameters (<see cref="Signature"/>).</summary>
    IntPtr DelegateSignature(DelegateType type) => Signature(type.Parameters.Select((p, i) => (p, type.IsByRef(i))), type.Return, false, _ptr)!.Value;

    /// <summary>A delegate's invocation: its function called with its target and the arguments; a large result written at the address given.</summary>
    IntPtr DelegateCall(Invoke iv, IntPtr? into)
    {
        var delegateType = (DelegateType)TypeOf(iv.Delegate);
        if (iv.Direct && iv.Delegate is HConvert { Value: var fnPtr })
        {
            var directTarget = Expression(fnPtr);
            if (!iv.PreserveNone && HasStructByValue(delegateType.Parameters.Select((p, i) => (p, delegateType.IsByRef(i))), delegateType.Return, false))
            {
                var cAbi = ComputeCAbiSignature(delegateType.Parameters.Select((p, i) => (p, delegateType.IsByRef(i))), delegateType.Return, false, boolAsByte: true);
                return EmitCAbiCall(directTarget, cAbi, iv.Arguments, delegateType.CallingConvention, into);
            }
            var directArgs = iv.Arguments.Select((a, i) => delegateType.IsByRef(i) ? PlaceAddress(a)
                : ByCopy(delegateType.Parameters[i], false) ? CopyArgument(a, delegateType.Parameters[i]) : Expression(a)).ToList();
            if (into is { } directInto) directArgs.Add(directInto);
            var directSig = Signature(delegateType.Parameters.Select((p, i) => (p, delegateType.IsByRef(i))), delegateType.Return, false)!.Value;
            return iv.PreserveNone && !_isX86
                ? EmitPreserveNoneCall(directSig, directTarget, [.. directArgs])
                : EmitCall(directSig, directTarget, [.. directArgs], callConv: LlvmCallConv(delegateType.CallingConvention));
        }
        var made = NullChecked(Expression(iv.Delegate));
        var function = LLVMBuildLoad2(_builder, _ptr, At(made, PayloadOffset), "");
        var target = LLVMBuildLoad2(_builder, _ptr, At(made, DelegateTargetOffset), "");
        var arguments = iv.Arguments.Select((a, i) => delegateType.IsByRef(i) ? PlaceAddress(a)
            : ByCopy(delegateType.Parameters[i], false) ? CopyArgument(a, delegateType.Parameters[i]) : Expression(a)).ToList();
        if (into is { } at) arguments.Add(at);
        return EmitCall(DelegateSignature(delegateType), function, [target, .. arguments]);
    }

    /// <summary>
    /// Emits a guaranteed <c>musttail</c> call + immediate <c>ret</c> inside a <c>PreserveNone</c> tail handler when the
    /// return expression is a matching direct function-pointer or static <c>PreserveNone</c> call.
    /// </summary>
    bool TryEmitMustTailReturn(Expr? value)
    {
        if (_isX86 || _f.Unwind != IntPtr.Zero) return false;
        var caller = _f.Hnir;
        if (value is Invoke { Direct: true, PreserveNone: true } iv && iv.Delegate is HConvert { Value: var fnPtr, To: DelegateType sig })
        {
            if (sig.Return != caller.Return || sig.Parameters.Length != caller.Parameters.Length) return false;
            for (int i = 0; i < caller.Parameters.Length; i++)
                if (sig.IsByRef(i) != caller.Parameters[i].ByRef || sig.Parameters[i] != caller.Parameters[i].Type) return false;
            var target = Expression(fnPtr);
            var arguments = iv.Arguments.Select((a, i) => sig.IsByRef(i) ? PlaceAddress(a)
                : ByCopy(sig.Parameters[i], false) ? CopyArgument(a, sig.Parameters[i]) : Expression(a)).ToArray();
            var directSig = Signature(sig.Parameters.Select((p, i) => (p, sig.IsByRef(i))), sig.Return, false)!.Value;
            var call = LLVMBuildCall2(_builder, directSig, target, arguments, (uint)arguments.Length, "");
            LLVMSetInstructionCallConv(call, PreserveNone);
            LLVMSetTailCallKind(call, MustTail);
            if (caller.Return is VoidType) LLVMBuildRetVoid(_builder);
            else LLVMBuildRet(_builder, call);
            return true;
        }
        if (value is Call c && _functions.TryGetValue(c.Function, out var callee) && callee.Hnir.PreserveNone)
        {
            var ch = callee.Hnir;
            if (ch.Return != caller.Return || ch.Parameters.Length != caller.Parameters.Length) return false;
            for (int i = 0; i < caller.Parameters.Length; i++)
                if (ch.Parameters[i].ByRef != caller.Parameters[i].ByRef || ch.Parameters[i].Type != caller.Parameters[i].Type) return false;
            var arguments = Arguments(ch, c.Arguments, 0);
            var call = LLVMBuildCall2(_builder, callee.Type, callee.Value, arguments, (uint)arguments.Length, "");
            LLVMSetInstructionCallConv(call, PreserveNone);
            LLVMSetTailCallKind(call, MustTail);
            if (caller.Return is VoidType) LLVMBuildRetVoid(_builder);
            else LLVMBuildRet(_builder, call);
            return true;
        }
        return false;
    }
}
