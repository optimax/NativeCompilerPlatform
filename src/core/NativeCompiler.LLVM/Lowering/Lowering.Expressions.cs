// The lowering's expressions (Lowering.cs): their types and their values.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;
using static NativeCompiler.Llvm.LlvmApi;

namespace NativeCompiler.Llvm;

sealed partial class Lowering
{
    HType TypeOf(Expr e) => e switch
    {
        Const c => c.Type,
        LocalRef l => _f.Variables[l.Name].Type,
        ParamRef p => _f.Variables[p.Name].Type,
        ResultPlace => _f.Variables[ResultPlaceVariable].Type,
        FieldRef f => _structs.TryGetValue(f.Class, out var s) ? s.Def.Fields.First(x => x.Name == f.Field).Type : _classes[f.Class].Fields[(int)(_classes[f.Class].IndexOf(f.Field) - _classes[f.Class].Header)].Type,
        Default d => d.Type,
        GlobalRef g => _globals[g.Name].Type,
        New n => new ClassType(n.Class),
        CopyOf co => new ClassType(co.Class),
        ClassHandle ch => new ClassHandleType(ch.Class),
        ClassOf cof => new ClassHandleType(((ClassType)TypeOf(cof.Instance)).Name),
        NewThrough nt => ((ClassHandleType)TypeOf(nt.Handle)).Instance,
        BeginInstance bi => ((ClassHandleType)TypeOf(bi.Handle)).Instance,
        ClassHandleCall hc => ClassHandleCall.ResultType(hc.Op),
        IsInstance => HType.Bool,
        Conditional cd => TypeOfEither(cd.Then, cd.Else),
        Sequence sq => TypeOf(sq.Value),
        StringLength or LiveObjects or IdentityHash => HType.I32,
        TypeNameOf or TypeName => HType.String,
        Box => HType.Object,
        ThrowExpression te => te.Type,
        MakeNullable mn => new NullableType(TypeOf(mn.Value)),
        HasValue => HType.Bool,
        ValueOf vo => ((NullableType)TypeOf(vo.Nullable)).Value,
        MakeDelegate md => md.Type,
        Invoke iv => ((DelegateType)TypeOf(iv.Delegate)).Return,
        CombineDelegates cd => TypeOf(cd.Left) is DelegateType left ? left : TypeOf(cd.Right),
        DelegatesEqual => HType.Bool,
        DelegateCode or DelegateTarget or FunctionCode => new PointerType(HType.Void),
        DelegateOf dof => dof.Type,
        RemoveDelegate rd => TypeOf(rd.Source) is DelegateType source ? source : TypeOf(rd.Value),
        Unbox ub => ub.Type,
        TypeTest => HType.Bool,
        StringChar => HType.Char,
        StringOf => HType.String,
        UniqueString => new PointerType(HType.Char),
        ArrayElement ae => ((ArrayType)TypeOf(ae.Array)).Value,
        ArrayLength => HType.I32,
        NewArray na => new ArrayType(na.Element),
        ArrayIsUnique => HType.Bool,
        ResizeArray => HType.Void,
        Retain r => TypeOf(r.Value),
        Binary { Op: BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge
            or BinaryOp.LogicalAnd or BinaryOp.LogicalOr } => HType.Bool,
        // Two pointers subtracted: a long count of their elements, as the verifier types it.
        Binary { Op: BinaryOp.Sub } b when TypeOf(b.Left) is PointerType && TypeOf(b.Right) is PointerType => HType.I64,
        Binary b => TypeOf(b.Left),
        Unary u => TypeOf(u.Operand),
        Call c => _functions[c.Function].Hnir.Return,
        VirtualCall vc => _all[vc.Function].Return,
        HConvert cv => cv.To,
        BitCast bc => bc.To,
        Atomic { Op: AtomicOp.Write or AtomicOp.Fence } => HType.Void,
        Atomic at => TypeOf(at.Place!),
        FunctionAddress => new PointerType(HType.Void),
        SquareRoot sr => TypeOf(sr.Value),
        FusedMultiplyAdd fma => TypeOf(fma.X),
        MultiplyHigh => HType.U64,
        LeadingZeroCount => HType.I32,
        SystemValue sv => sv.Kind switch { SystemValueKind.ProcessorCount => HType.I32, SystemValueKind.ModulePath => HType.String, _ => HType.I64 },
        RegionCall rc => rc.Op is RegionOp.Use or RegionOp.Hold or RegionOp.Release ? HType.Void : HType.I64,
        ElementTypeCall et => ElementTypeCall.ResultType(et.Op),
        ContainsReferences or IsValueType => HType.Bool,
        AddressOf ao => TypeOf(ao.Place) is FixedBufferType buffer ? new PointerType(buffer.Element) : new PointerType(TypeOf(ao.Place)),
        Deref d => TypeOf(d.Pointer) is PointerType pointer ? pointer.Element : HType.Void,
        StackAlloc sa => new PointerType(sa.Element),
        SizeOf or FieldOffset => HType.I32,
        MakeVector mv => mv.Type,
        VectorElement ve => TypeOf(ve.Vector) is VectorType vector ? vector.Element : HType.Void,
        _ => HType.Void,
    };

    IntPtr Expression(Expr e)
    {
        switch (e)
        {
            case Const { Value: bool b }:
                return LLVMConstInt(_i1, b ? 1UL : 0UL, 0);
            case Const { Value: int i }:
                return LLVMConstInt(_i32, unchecked((ulong)i), 1);
            case Const { Value: long l } c:
                return LLVMConstInt(LlvmType(c.Type)!.Value, unchecked((ulong)l), 1);
            case Const { Value: char ch }:
                return LLVMConstInt(_i16, ch, 0);
            case Const { Value: string text }:
                return Literal(text);
            case Const { Value: sbyte or short } c:
                return LLVMConstInt(LlvmType(c.Type)!.Value, unchecked((ulong)System.Convert.ToInt64(c.Value)), 1);
            case Const { Value: byte or ushort or uint or ulong } c:
                return LLVMConstInt(LlvmType(c.Type)!.Value, System.Convert.ToUInt64(c.Value), 0);
            case Const { Value: float single }:
                _usesFloat = true;
                return LLVMConstReal(_f32, single);
            case Const { Value: double d }:
                _usesFloat = true;
                return LLVMConstReal(_f64, d);
            case Const { Value: null, Type: NullType or ClassType or ObjectType or StringType or DelegateType or ClassHandleType }:
                return LLVMConstNull(_ptr);
            case LocalRef or ParamRef:
                var variable = e is LocalRef lr ? lr.Name : ((ParamRef)e).Name;
                var (variableSlot, type) = _f.Variables[variable];
                // In a large cleanup, the slot read where it is, so that LLVM keeps it in memory (CleanupReadsSlots).
                if (_f.ReadsSlots && !_f.ByRef.Contains(variable) && !IsLarge(type) && type is not VectorType)
                {
                    var reader = SlotReader(LlvmType(type)!.Value);
                    return EmitCall(reader.Type, reader.Function, [variableSlot], mayThrow: false);
                }
                var loaded = Whole(Aligned(LLVMBuildLoad2(_builder, LlvmType(type)!.Value, VariableAddress(variable), ""), type), type);
                if (_f.ByRef.Contains(variable) && MayBeUnaligned(type)) LLVMSetAlignment(loaded, 1);
                return loaded;
            case ResultPlace:
                // A given result's storage read as its variable is (ResultPlaceVariable).
                return Expression(new LocalRef(ResultPlaceVariable));
            case GlobalRef global:
                return Whole(Tagged(LLVMBuildLoad2(_builder, LlvmType(_globals[global.Name].Type)!.Value, GlobalAddress(global.Name), ""), _tbaa.Global), _globals[global.Name].Type);
            case FieldRef field when _structs.ContainsKey(field.Class) && InPointersTarget(field.Instance):
            {
                // A field of a pointer's target (C#'s p->F, Pascal's P^.F) read where it is, with the byte alignment a Deref's load
                // assumes, not taken from a whole load of the target: of a struct beyond LargeStructBytes that load is volatile
                // (Whole), which LLVM kept at each field read and made a load per field, byte by byte for an array of bytes (TO-DO
                // "Platform: A Global Record Above 256 Bytes Not Loaded Byte by Byte": Pascal's Hello 277 KB at -O2, not 41 KB).
                var load = Whole(LLVMBuildLoad2(_builder, LlvmType(TypeOf(field))!.Value, FieldAddress(field), ""), TypeOf(field));
                LLVMSetAlignment(load, 1);
                return load;
            }
            case FieldRef field when _structs.TryGetValue(field.Class, out var s) && !IsPlace(field.Instance) && field.Instance is not Deref
                && TypeOf(field.Instance) is var instanceType && IsLarge(instanceType):
            {
                // A field of a large struct value (a call's result, an owned temporary's sequence, an unboxed value) read where
                // the value is (InMemorySource), not taken from a whole load of it, which LLVM makes a load per field: 2,048 for
                // each field read of a struct of 16 KB (TO-DO "Backend: -O0's Large Temporaries Sharing Their Stack Space").
                if (InMemorySource(field.Instance, instanceType) is not { } at) return Zero(TypeOf(field));
                var index = (uint)s.Def.Fields.IndexOf(s.Def.Fields.First(f => f.Name == field.Field));
                return Whole(LLVMBuildLoad2(_builder, LlvmType(TypeOf(field))!.Value, LLVMBuildStructGEP2(_builder, s.Type, at, index, ""), ""), TypeOf(field));
            }
            case FieldRef field when _structs.TryGetValue(field.Class, out var s) && !IsPlace(field.Instance):
                // A field of a struct value, such as a call's result: taken from the value.
                return LLVMBuildExtractValue(_builder, Expression(field.Instance), (uint)s.Def.Fields.IndexOf(s.Def.Fields.First(f => f.Name == field.Field)), "");
            case FieldRef field:
            {
                var load = Whole(Tagged(LLVMBuildLoad2(_builder, LlvmType(TypeOf(field))!.Value, FieldAddress(field), ""), MemoryKind(field)), TypeOf(field));
                if (_structs.ContainsKey(field.Class) && InByRefPlace(field.Instance) && MayBeUnaligned(TypeOf(field)))
                    LLVMSetAlignment(load, 1);
                return load;
            }
            case Default d:
                return Zero(d.Type);
            case CopyOf co:
            {
                // A new object of the class, its whole struct copied (its descriptor with it), then each counted part of
                // each field retained, as the copy holds them too (TO-DO "M6: Binder: MemberwiseClone"). Of a class whose
                // NewInstance slot holds an override, the object is the override's, the fields its BeginInstance began ended
                // (the class's alone, without its destructors) before the source's are copied over them (the object model
                // draft, section 6.5).
                var info = _classes[co.Class];
                var source = NullChecked(Expression(co.Object));
                IntPtr copy;
                if (NewInstanceOverride(co.Class) is { } copyInstance)
                {
                    copy = NewInstanceOf(copyInstance, info);
                    EmitCall(LLVMFunctionType(_void, [_ptr], 1, 0), info.ReleaseFields, [copy]);
                }
                else copy = Allocate(info, copy: true);
                LLVMBuildStore(_builder, LLVMBuildLoad2(_builder, info.Struct, source, ""), copy);
                // A counted copy's count is its own, one, not the source's.
                if (info.Def.Counted) LLVMBuildStore(_builder, PtrInt(1), LLVMBuildStructGEP2(_builder, info.Struct, copy, 1, ""));
                EnsureRuntime();
                for (int i = 0; i < info.Fields.Length; i++)
                {
                    if (CountedParts(info.Fields[i].Type).Length == 0) continue;
                    var value = LLVMBuildLoad2(_builder, LlvmType(info.Fields[i].Type)!.Value, LLVMBuildStructGEP2(_builder, info.Struct, copy, (uint)i + info.Header, ""), "");
                    foreach (var (runtime, arguments) in Counting(_builder, value, info.Fields[i].Type, retain: true)) EmitCall(runtime.Type, runtime.Function, arguments, mayThrow: false);
                }
                return copy;
            }
            case New n:
            {
                var arguments = Arguments(_all[n.Constructor], n.Arguments, 1);
                // The object the override its NewInstance slot holds gives, but with InstanceOnly; made inline where the slot holds
                // the root's own function or no root names the role (the object model draft, section 6.5).
                var instance = !n.InstanceOnly && NewInstanceOverride(n.Class) is { } newInstance ? NewInstanceOf(newInstance, _classes[n.Class]) : Allocate(_classes[n.Class]);
                // A constructor of the class or of a base; a Constructs function as the class's VMT holds it, the class being
                // exact (Documents/architecture/object-model-v1-draft.md, section 4.2).
                var made = ConstructorOf(n.Class, n.Constructor);
                var constructor = _functions[n.InstanceOnly ? Constructing(made) : ConstructingByRoles(n.Class, made)];
                EmitCall(constructor.Type, constructor.Value, [instance, .. arguments]);
                return instance;
            }
            case ClassHandle ch:
                return _classes[ch.Class].Descriptor;
            case ClassOf cof:
            {
                // Under BackendOptions.Trace, an object freed already is reported before its class is read (TO-DO "Platform: --trace Checks
                // a Freed Object's Class and Its Own Interface Counting"): the class would be desc.Freed, and a virtual class method called
                // through it would read its slot there (Pascal's B.Named after B.Free). A counted class's object passes, as in FieldAddress.
                var instance = NullChecked(Expression(cof.Instance));
                if (_trace && !(TypeOf(cof.Instance) is ClassType { Name: var ofClass } && _classes.TryGetValue(ofClass, out var ofInfo) && ofInfo.Def.Counted))
                    NotFreed(instance, FreedUse.Class);
                return LLVMBuildLoad2(_builder, _ptr, instance, "");
            }
            case NewThrough nt:
                return NewThroughHandle(nt);
            case BeginInstance bi:
                return BeginInstanceThroughHandle(bi);
            case ClassHandleCall hc:
                return ClassHandleOperation(hc);
            case IsInstance test:
                return IsInstanceOf(ObjectOf(test.Value), test.Class);
            case Binary { Op: BinaryOp.LogicalAnd or BinaryOp.LogicalOr } b:
                return ShortCircuit(b);
            case StringLength sl:
                return Tagged(LLVMBuildLoad2(_builder, _i32, At(NullChecked(Expression(sl.String)), LengthOffset), ""), _tbaa.Length);
            case StringChar sc:
                return CharAt(sc);
            case StringOf so:
                return StringOfUnits(so);
            case UniqueString us:
                return UniqueChars(us);
            case ArrayElement ae:
            {
                var array = Expression(ae.Array);
                var index = Expression(ae.Index);
                var elementType = TypeOf(ae);
                return Whole(Tagged(LLVMBuildLoad2(_builder, LlvmType(elementType)!.Value, ElementAddress(array, index, TypeOf(ae.Index), elementType), ""), ElementKind(elementType)), elementType);
            }
            case ArrayLength al:
                return Tagged(LLVMBuildLoad2(_builder, _i32, At(NullChecked(Expression(al.Array)), LengthOffset), ""), _tbaa.Length);
            case NewArray na:
                return NewArrayOf(na);
            case ArrayIsUnique au:
            {
                // Not null, and a count of 1, read as other threads' retains and releases write it (TO-DO "Platform: An
                // Unshared Array Resized in Place"); lifetime lowering leaves the place unretained.
                EnsureRuntime();
                var array = Expression(au.Array);
                var from = LLVMGetInsertBlock(_builder);
                var test = NewBlock("unique.test");
                var join = NewBlock("unique.done");
                LLVMBuildCondBr(_builder, LLVMBuildIsNull(_builder, array, ""), join, test);
                MoveTo(test);
                var one = LLVMBuildICmp(_builder, LlvmIntPredicate.EQ, AtomicLoad(_builder, At(array, CountOffset)), LLVMConstInt(_i32, 1, 0), "");
                LLVMBuildBr(_builder, join);
                MoveTo(join);
                var unique = LLVMBuildPhi(_builder, _i1, "");
                LLVMAddIncoming(unique, [LLVMConstInt(_i1, 0, 0), one], [from, test], 2);
                return unique;
            }
            case ResizeArray ra:
            {
                // The place's address, then the length, then the array the place holds by then: null fails as a null
                // reference, a negative length as Overflow (NewArray's); the runtime's resize does the rest and the place
                // takes the array it gives, which may have moved.
                EnsureRuntime();
                var address = PlaceAddress(ra.Array);
                var length = Expression(ra.Length);
                if (TypeOf(ra.Length) != HType.I64) length = LLVMBuildSExt(_builder, length, _i64, "");
                var array = NullChecked(LLVMBuildLoad2(_builder, _ptr, address, ""));
                var ok = NewBlock("length.ok");
                LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.SLT, length, LLVMConstInt(_i64, 0, 0), ""), FailureBlock(Failure.Overflow), ok);
                MoveTo(ok);
                var resize = ArrayResize(((ArrayType)TypeOf(ra.Array)).Element);
                LLVMBuildStore(_builder, EmitCall(resize.Type, resize.Function, [array, length], mayThrow: false), address);
                return IntPtr.Zero;
            }
            case Retain r:
            {
                EnsureRuntime();
                var value = Expression(r.Value);
                foreach (var (runtime, arguments) in Counting(_builder, value, TypeOf(r.Value), retain: true)) EmitCall(runtime.Type, runtime.Function, arguments, mayThrow: false);
                return value;
            }
            case TypeNameOf tn:
            {
                // The name in the object's descriptor, after its base and destroy function.
                var descriptor = LLVMBuildLoad2(_builder, _ptr, NullChecked(Expression(tn.Instance)), "");
                return LLVMBuildLoad2(_builder, _ptr, At(descriptor, NameOffset), "");
            }
            case TypeName tn:
                // The name the type's descriptor holds, as an immortal literal.
                return Literal(NetName(tn.Type));
            case MakeNullable mn:
            {
                // { value, true }: a nullable is the value and a flag, inline.
                var nullableType = LlvmType(TypeOf(mn))!.Value;
                var withValue = LLVMBuildInsertValue(_builder, LLVMConstNull(nullableType), Expression(mn.Value), 0, "");
                return LLVMBuildInsertValue(_builder, withValue, LLVMConstInt(_i1, 1, 0), 1, "");
            }
            case HasValue hv:
                return LLVMBuildExtractValue(_builder, Expression(hv.Nullable), 1, "");
            case ValueOf vo:
            {
                var nullable = Expression(vo.Nullable);
                if (vo.Checked)
                {
                    var ok = NewBlock("has.value");
                    LLVMBuildCondBr(_builder, LLVMBuildExtractValue(_builder, nullable, 1, ""), ok, FailureBlock(Failure.NoValue));
                    MoveTo(ok);
                }
                return LLVMBuildExtractValue(_builder, nullable, 0, "");
            }
            case ThrowExpression te:
            {
                // The throw ends its block; what follows is unreachable, in a block of its own, and gets the type's zero.
                Raise(Expression(te.Exception));
                MoveTo(NewBlock("after.throw"));
                return Zero(te.Type);
            }
            case Box bx when IsLarge(TypeOf(bx.Value)):
                return BoxLarge(bx.Value, TypeOf(bx.Value));
            case Box bx:
            {
                // A box is a counted object of one element: the header, then the value.
                EnsureRuntime();
                var boxed = TypeOf(bx.Value);
                var value = Expression(bx.Value);
                var box = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMSizeOf(LlvmType(boxed)!.Value), BoxDescriptor(bx.Enum ?? boxed)], mayThrow: false);
                LLVMBuildStore(_builder, value, At(box, 16));
                return box;
            }
            case Unbox ub:
                return Whole(LLVMBuildLoad2(_builder, LlvmType(ub.Type)!.Value, UnboxedAddress(ub), ""), ub.Type);
            case TypeTest tt when IsCom(tt.Type):
                return ComTest(Expression(tt.Value), ((InterfaceType)tt.Type).Name);
            // As it is (a language's library's fast path): an array of interfaces or object, or of arrays of those, only natively so (Variance.cs).
            case TypeTest { AsItIs: true, Type: ArrayType asItIs } tt when ThroughInterfaces(asItIs.Element):
                return InterfaceArrayTest(ObjectOf(tt.Value), asItIs.Element, asItIs: true);
            case TypeTest tt when TypeOf(tt.Value) is InterfaceType && tt.Type is ArrayType:
                return IsArrayIn(Expression(tt.Value), tt.Type);
            case TypeTest tt:
                return TypeTestOf(ObjectOf(tt.Value), tt.Type, tt.Span);
            case IdentityHash ih:
            {
                // The address, folded to 32 bits: objects are 16-byte aligned, so the low bits say nothing.
                var address = LLVMBuildPtrToInt(_builder, NullChecked(Expression(ih.Instance)), _iptr, "");
                var shifted = LLVMBuildLShr(_builder, address, PtrInt(4), "");
                if (_isX86) return shifted;
                var folded = LLVMBuildXor(_builder, shifted, LLVMBuildLShr(_builder, address, PtrInt(36), ""), "");
                return LLVMBuildTrunc(_builder, folded, _i32, "");
            }
            case LiveObjects:
            {
                var count = LLVMBuildLoad2(_builder, _i32, Live, "");
                LLVMSetOrdering(count, LlvmAtomicOrdering.Monotonic);
                return count;
            }
            case Sequence sq:
                foreach (var statement in sq.Statements) Statement(statement);
                return Expression(sq.Value);
            case Conditional cd:
            {
                var then = NewBlock("cond.then");
                var otherwise = NewBlock("cond.else");
                var join = NewBlock("cond.end");
                LLVMBuildCondBr(_builder, Expression(cd.Condition), then, otherwise);
                // A null branch of an interface's ?: is a null reference with no table, as the other branch is a pair.
                IntPtr Branch(Expr branch) => TypeOf(cd) is InterfaceType && TypeOf(branch) is NullType ? LLVMConstNull(LlvmType(TypeOf(cd))!.Value) : Expression(branch);
                MoveTo(then);
                var thenValue = Branch(cd.Then);
                var thenEnd = LLVMGetInsertBlock(_builder);
                LLVMBuildBr(_builder, join);
                MoveTo(otherwise);
                var elseValue = Branch(cd.Else);
                var elseEnd = LLVMGetInsertBlock(_builder);
                LLVMBuildBr(_builder, join);
                MoveTo(join);
                var phi = LLVMBuildPhi(_builder, LlvmType(TypeOf(cd))!.Value, "");
                LLVMAddIncoming(phi, [thenValue, elseValue], [thenEnd, elseEnd], 2);
                return phi;
            }
            // Two class handles, or a handle and null, compare as addresses (Eq and Ne only, NCP0038).
            case Binary b when TypeOf(b.Left) is PointerType or ClassHandleType || TypeOf(b.Right) is PointerType or ClassHandleType:
                return PointerOperation(b);
            case Binary b when TypeOf(b.Left) is VectorType vector:
                return VectorOperation(b, vector);
            case Binary b:
                return BinaryOperation(b);
            case Unary u:
                var operand = Expression(u.Operand);
                var operandType = TypeOf(u.Operand);
                return u.Op switch
                {
                    UnaryOp.Neg when operandType.IsFloating => LLVMBuildFNeg(_builder, operand, ""),
                    UnaryOp.Neg => LLVMBuildNeg(_builder, operand, ""),
                    _ => LLVMBuildNot(_builder, operand, ""),   // Not of a bool, BitNot of an integer
                };
            case Call c when CallsByAddress(c):
                return LoadedResult(c);
            case Call c:
            {
                var callee = _functions[c.Function];
                var result = CallPlace(c);
                // A call of a function that returns a reference reads the place it returns.
                if (!callee.Hnir.ReturnsByRef) return result;
                var refLoaded = Whole(LLVMBuildLoad2(_builder, LlvmType(callee.Hnir.Return)!.Value, result, ""), callee.Hnir.Return);
                if (MayBeUnaligned(callee.Hnir.Return)) LLVMSetAlignment(refLoaded, 1);
                return refLoaded;
            }
            case VirtualCall vc when _all[vc.Function].Owner is { } comOwner && IsComInterface(comOwner):
                return ComCall(vc);
            case VirtualCall vc when CallsByAddress(vc):
                return LoadedResult(vc);
            case VirtualCall vc when _all[vc.Function].Owner is { } owner && _interfaceDefs.TryGetValue(owner, out var definition):
                return InterfaceCall(vc, definition, null);
            case VirtualCall vc:
                return ClassCall(vc, null);
            case MakeDelegate md when md.Target is not null && _all.TryGetValue(md.Function, out var slotFunction) && slotFunction.Owner is { } slotOwner
                && _interfaceDefs.TryGetValue(slotOwner, out var slotInterface):
                return InterfaceDelegate(md, slotInterface);
            case MakeDelegate md:
            {
                // A delegate is a counted object of one element, { function, target }; every function in one takes the
                // target first, so a static function without one goes through a thunk that drops it, and one with a
                // target (a closure's lambda) takes it as its first parameter. A null target fails, but where it is a static
                // function's that may be null (NullTarget: C#'s extension method bound to its receiver, as the CLR binds it).
                EnsureRuntime();
                var bound = _functions[md.Function];
                var target = md.Target is null ? LLVMConstNull(_ptr) : md.NullTarget ? Expression(md.Target) : NullChecked(Expression(md.Target));
                // What the delegate holds is compared by DelegatesEqual, so it keeps an address of its own (Sections.cs): a static
                // function's thunk, the backend's, does; a function bound to a target, or each a VMT's slot may hold, is marked.
                IntPtr function;
                if (md.Target is null) function = StaticThunk(md.Function);
                // A class-side virtual function bound to a handle: the function in its slot of the handle's class side (ClassSide.cs).
                else if (bound.Hnir.IsClassSide && !md.Direct)
                {
                    _delegateClassSlots.Add(md.Function);
                    function = LLVMBuildLoad2(_builder, _ptr, ClassSideSlot(target, md.Function), "");
                }
                else if (bound.Hnir.Kind == FunctionKind.Virtual && !md.Direct)
                {
                    _delegateSlots.Add(md.Function);
                    var descriptor = LLVMBuildLoad2(_builder, _ptr, target, "");
                    function = LLVMBuildLoad2(_builder, _ptr, LLVMBuildGEP2(_builder, _i8, descriptor, [PtrInt(VmtOffset + _ptrSize * _slots[md.Function])], 1, ""), "");
                }
                else
                {
                    _addressTaken.Add(md.Function);
                    function = bound.Value;
                }
                var made = EmitCall(_arrayNew.Type, _arrayNew.Function, [LLVMConstInt(_i64, 1, 0), LLVMConstInt(_i64, DelegateSize, 0), DelegateDescriptor()], mayThrow: false);
                LLVMBuildStore(_builder, function, At(made, PayloadOffset));
                LLVMBuildStore(_builder, target, At(made, DelegateTargetOffset));
                // The delegate keeps a target that may be counted (a closure, a task); its destroy function releases it. A
                // native class object is not counted: it is neither retained nor released, so the delegate never reads it once freed.
                // A target in an object slot (an interface method's adapter's, an extension method's on object) is asked which it
                // is now, while it lives (CountedTarget), and the delegate says so in its third word.
                if (md.Target is not null && TypeOf(md.Target) is ObjectType)
                {
                    var counted = CountedTarget(target);
                    EmitCall(_retain.Type, _retain.Function, [LLVMBuildSelect(_builder, counted, target, LLVMConstNull(_ptr), "")], mayThrow: false);
                    LLVMBuildStore(_builder, LLVMBuildZExt(_builder, counted, _iptr, ""), At(made, DelegateRetainedOffset));
                }
                // A class handle is never counted, as a native class object is not (Documents/architecture/object-model-v1-draft.md, section 4.2).
                else if (md.Target is not null && TypeOf(md.Target) is not ClassHandleType && (TypeOf(md.Target) is not ClassType || IsCountedType(TypeOf(md.Target))))
                {
                    EmitCall(_retain.Type, _retain.Function, [target], mayThrow: false);
                    LLVMBuildStore(_builder, PtrInt(1), At(made, DelegateRetainedOffset));
                }
                return made;
            }
            case CombineDelegates cd:
            {
                // Left before right, as C# evaluates them; the result is owned, a new delegate or an operand retained.
                var combine = DelegateCombine();
                var (left, right) = (Expression(cd.Left), Expression(cd.Right));
                return EmitCall(combine.Type, combine.Function, [left, right, InvokeAll((DelegateType)TypeOf(cd))], mayThrow: false);
            }
            case DelegatesEqual de:
            {
                // Left before right; a combined delegate is known by its third word (Listed).
                var equal = DelegateEqual();
                var (left, right) = (Expression(de.Left), Expression(de.Right));
                return LLVMBuildICmp(_builder, LlvmIntPredicate.NE, EmitCall(equal.Type, equal.Function, [left, right], mayThrow: false), LLVMConstInt(_i32, 0, 0), "");
            }
            case DelegateCode dc:
                return DelegatePart(Expression(dc.Delegate), PayloadOffset);
            case DelegateTarget dt:
                return DelegatePart(Expression(dt.Delegate), DelegateTargetOffset);
            case DelegateOf dof:
            {
                var code = Expression(dof.Code);
                var target = Expression(dof.Target);
                return DelegateOfCode(code, target);
            }
            case FunctionCode fc:
                // An address the program may compare keeps a section of its own (Sections.cs).
                _addressTaken.Add(fc.Function);
                return _functions[fc.Function].Value;
            case RemoveDelegate rd:
            {
                var remove = DelegateRemove();
                var (source, value) = (Expression(rd.Source), Expression(rd.Value));
                return EmitCall(remove.Type, remove.Function, [source, value, InvokeAll((DelegateType)TypeOf(rd))], mayThrow: false);
            }
            case Invoke iv:
                return CallsByAddress(iv) ? LoadedResult(iv) : DelegateCall(iv, null);
            case HConvert cv:
                return Conversion(cv);
            case BitCast bc:
                return LLVMBuildBitCast(_builder, Expression(bc.Value), LlvmType(bc.To)!.Value, "");
            case Atomic at:
                return AtomicOperation(at);
            case FunctionAddress fa:
                if (_functions[fa.Function] is var addrTarget && !addrTarget.Hnir.PreserveNone && HasStructByValue(addrTarget.Hnir))
                    return CallbackThunk(fa.Function);
                _addressTaken.Add(fa.Function);
                return _functions[fa.Function].Value;
            case SquareRoot sr:
            {
                // llvm.sqrt is the processor's instruction (sqrtsd, sqrtss), not a call of the C runtime.
                var real = LlvmType(TypeOf(sr.Value))!.Value;
                return LLVMBuildCall2(_builder, LLVMFunctionType(real, [real], 1, 0), Intrinsic("llvm.sqrt", [real]), [Expression(sr.Value)], 1, "");
            }
            case FusedMultiplyAdd fma:
            {
                var factor = TypeOf(fma.X);
                var real = LlvmType(factor)!.Value;
                IntPtr[] operands = [Expression(fma.X), Expression(fma.Y), Expression(fma.Z)];
                // In a version for FMA, llvm.fma is the instruction, inline; elsewhere a call of the function made for FMA.
                if (_inFmaVersion) return LLVMBuildCall2(_builder, LLVMFunctionType(real, [real, real, real], 3, 0), Intrinsic("llvm.fma", [real]), operands, 3, "");
                var helper = Fused(real, factor is PrimitiveType { Kind: PrimitiveKind.F64 });
                return LLVMBuildCall2(_builder, helper.Type, helper.Function, operands, 3, "");
            }
            case MultiplyHigh mh:
            {
                // The 128-bit product's high half, which x64 makes one mul (with the product's low half, a * b, beside it).
                var wide = LLVMIntTypeInContext(context, 128);
                var product = LLVMBuildMul(_builder, LLVMBuildZExt(_builder, Expression(mh.Left), wide, ""), LLVMBuildZExt(_builder, Expression(mh.Right), wide, ""), "");
                return LLVMBuildTrunc(_builder, LLVMBuildLShr(_builder, product, LLVMConstInt(wide, 64, 0), ""), _i64, "");
            }
            case LeadingZeroCount lz:
            {
                // llvm.ctlz, its width for zero (bsr and a cmov on baseline x86-64).
                var integer = LlvmType(TypeOf(lz.Value))!.Value;
                var count = LLVMBuildCall2(_builder, LLVMFunctionType(integer, [integer, _i1], 2, 0), Intrinsic("llvm.ctlz", [integer]), [Expression(lz.Value), LLVMConstInt(_i1, 0, 0)], 2, "");
                return integer == _i32 ? count : LLVMBuildTrunc(_builder, count, _i32, "");
            }
            case SystemValue sv:
                return sv.Kind switch
                {
                    SystemValueKind.TickCount => _isPosix
                        ? EmitCall(PosixTickCount().Type, PosixTickCount().Function, [], mayThrow: false)
                        : CallImport("GetTickCount64"),
                    // ALL_PROCESSOR_GROUPS on Windows; sysconf(_SC_NPROCESSORS_ONLN) on macOS (58) and Linux (84).
                    SystemValueKind.ProcessorCount => _isPosix
                        ? LLVMBuildTrunc(_builder, EmitCall(PosixImport("sysconf").Type, PosixImport("sysconf").Function, [LLVMConstInt(_i32, (ulong)(_isLinux ? LinuxScNprocessorsOnln : DarwinScNprocessorsOnln), 0)], mayThrow: false), _i32, "")
                        : CallImport("GetActiveProcessorCount", LLVMConstInt(_i16, 0xFFFF, 0)),
                    SystemValueKind.ModulePath => _isPosix
                        ? EmitCall(PosixModulePath().Type, PosixModulePath().Function, [], mayThrow: false)
                        : ModulePath(),
                    SystemValueKind.ImageBase => LLVMBuildPtrToInt(_builder, ImageBase(), _i64, ""),
                    // A version for FMA runs only where the processor has FMA, the one feature read.
                    SystemValueKind.ProcessorFeatures when _inFmaVersion => LLVMConstInt(_i64, (ulong)ProcessorFeature.Fma, 0),
                    SystemValueKind.ProcessorFeatures => LLVMBuildZExt(_builder, LLVMBuildCall2(_builder, Features().Type, Features().Function, [], 0, ""), _i64, ""),
                    SystemValueKind.Committed => EmitCall(Committed().Type, Committed().Function, [], mayThrow: false),
                    _ => _f.ItaniumFilterAt != IntPtr.Zero
                        ? _f.ItaniumFilterAt
                        : EmitCall(StackAvailable().Type, StackAvailable().Function, [], mayThrow: false),
                };
            case RegionCall rc:
                return Region(rc);
            case ElementTypeCall et:
                return ElementType(et);
            case ContainsReferences cr:
                return LLVMConstInt(_i1, HasReferences(cr.Type, 0) ? 1UL : 0UL, 0);
            case IsValueType iv:
                return LLVMConstInt(_i1, iv.Type is PrimitiveType or EnumType or StructType or VectorType or NullableType ? 1UL : 0UL, 0);
            case AddressOf ao:
                return PlaceAddress(ao.Place);
            case MakeVector mv:
            {
                // Each lane its element, or the one element in every lane.
                var vector = LLVMGetPoison(LlvmType(mv.Type)!.Value);
                var elements = mv.Elements.Select(Expression).ToList();
                for (int lane = 0; lane < mv.Type.CountFor(_ptrSize)!.Value; lane++)
                    vector = LLVMBuildInsertElement(_builder, vector, elements[elements.Count == 1 ? 0 : lane], LLVMConstInt(_i32, (ulong)lane, 0), "");
                return vector;
            }
            case VectorElement ve:
            {
                var vector = Expression(ve.Vector);
                var index = Expression(ve.Index);
                var ok = NewBlock("lane.ok");
                LLVMBuildCondBr(_builder, LLVMBuildICmp(_builder, LlvmIntPredicate.UGE, index, LLVMConstInt(_i32, (ulong)((VectorType)TypeOf(ve.Vector)).CountFor(_ptrSize)!.Value, 0), ""),
                    FailureBlock(Failure.ArgumentOutOfRange), ok);
                MoveTo(ok);
                return LLVMBuildExtractElement(_builder, vector, index, "");
            }
            case Deref d:
            {
                // C#'s pointers need not be aligned (Unsafe.ReadUnaligned is one): every access assumes byte alignment.
                var load = Whole(LLVMBuildLoad2(_builder, LlvmType(TypeOf(d))!.Value, Expression(d.Pointer), ""), TypeOf(d));
                LLVMSetAlignment(load, 1);
                return load;
            }
            case StackAlloc sa:
            {
                var element = sa.Element is VoidType ? _i8 : LlvmType(sa.Element)!.Value;
                if (FixedStackAlloc(sa, element) is { } slot) return slot;
                // The count evaluated once, as C# evaluates it.
                var value = Expression(sa.Count);
                var count = TypeOf(sa.Count) is { IsUnsigned: false } signed && signed != HType.I64 ? LLVMBuildSExt(_builder, value, _i64, "") : LLVMBuildZExt(_builder, value, _i64, "");
                var block = LLVMBuildArrayAlloca(_builder, element, count, "stackalloc");
                var elementAlign = Math.Min(LLVMABIAlignmentOfType(LLVMGetModuleDataLayout(llvmModule), element), _isX86 ? 4u : 16u);
                if (elementAlign > 1) LLVMSetAlignment(block, elementAlign);
                LLVMBuildMemSet(_builder, block, LLVMConstInt(_i8, 0, 0), LLVMBuildMul(_builder, count, LLVMSizeOf(element), ""), 1);
                return block;
            }
            case SizeOf so:
                return LLVMBuildTrunc(_builder, LLVMSizeOf(LlvmType(so.Type)!.Value), _i32, "");
            case FieldOffset fo:
            {
                // The element's offset in the type's layout: an object's, its descriptor word counted (ClassInfo.IndexOf), or a struct's.
                if (fo.Type is ClassType { Name: var className })
                    return LLVMConstInt(_i32, LayoutOffset(_classes[className].Struct, _classes[className].IndexOf(fo.Field)), 0);
                var offsetStruct = _structs[((StructType)fo.Type).Name];
                var element = (uint)offsetStruct.Def.Fields.IndexOf(offsetStruct.Def.Fields.First(f => f.Name == fo.Field));
                return LLVMConstInt(_i32, LayoutOffset(offsetStruct.Type, element), 0);
            }
            default:
                Refuse($"the expression {e.GetType().Name}", e.Span);
                return Zero(HType.I32);
        }
    }

    /// <summary>An expression's value; for an interface reference, the object it refers to.</summary>
    IntPtr ObjectOf(Expr e)
    {
        var value = Expression(e);
        return TypeOf(e) is InterfaceType && !IsCom(TypeOf(e)) ? LLVMBuildExtractValue(_builder, value, 0, "") : value;
    }
}
