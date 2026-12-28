// Places, what an assignment, a var or out argument and @ take (TO-DO-PAS "Native Pascal: The First Programs"): a variable,
// a parameter, a typed constant, P^, P[I] of a pointer to a static array (P^[I]) and of a pointer under {$POINTERMATH};
// a function's name in its own body is its Result. A string's characters are read, S[I] from 1; writing one comes with
// TO-DO-PAS "Native Pascal: Strings, Arrays and Sets".
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether an assignment's target is the name of the function being lowered, which is its Result.</summary>
    bool IsResultName(ExpressionSyntax target) =>
        current.ResultLocal is not null && current.Routine is { } routine && SymbolOf(target) is RoutineSymbol
        && target is IdentifierNameSyntax name && name.Identifier.ValueText.Equals(routine.Name, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The Result an assignment's target names in a nested routine: that of the function around it, out to the innermost
    /// whose name the target is (TO-DO-PAS "Native Pascal: A Method's Name Assigned as Its Result"), which the nested
    /// routines capture as they do Result (Lowerer.Closures.cs); null for any other target.
    /// </summary>
    VariableSymbol? OuterResultName(ExpressionSyntax target) =>
        target is IdentifierNameSyntax && SymbolOf(target) is RoutineSymbol && current.Routine is RoutineSymbol routine
            ? ResultNamed(target, routine.Container) : null;

    /// <summary>The Result of the innermost function from one routine outward that a name names; null where none is named.</summary>
    static VariableSymbol? ResultNamed(ExpressionSyntax target, Symbol? from)
    {
        if (target is not IdentifierNameSyntax name) return null;
        for (var routine = from as RoutineSymbol; routine is not null; routine = routine.Container as RoutineSymbol)
            if (routine.ReturnType is not null && name.Identifier.ValueText.Equals(routine.Name, StringComparison.OrdinalIgnoreCase))
                return routine.Locals?.Find("Result")?.OfType<VariableSymbol>().FirstOrDefault(v => v.VariableKind == VariableKind.Result);
        return null;
    }

    /// <summary>
    /// Whether an expression begins an assignment's target through fields and elements only: the target itself, or R of
    /// R.X, R.A[I] and R[I] (not in parentheses, a typecast or a with statement's object), as the binder's Writable takes it.
    /// </summary>
    static bool BeginsTarget(ExpressionSyntax expression)
    {
        SyntaxNode node = expression;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Expression == node || node.Parent is IndexExpressionSyntax index && index.Expression == node)
            node = node.Parent;
        return node.Parent is AssignmentStatementSyntax assignment && assignment.Target == node;
    }

    /// <summary>
    /// Whether an expression begins through fields and elements only (as BeginsTarget) a place passed by reference: an
    /// argument of a var, an out or an untyped parameter of a routine, a method or a procedural value, the place Inc, Dec or
    /// FillChar changes, Move's source or destination, or the operand of @ or Addr (Word(S[2]) of SetW(Word(S[2])),
    /// TPair(S[1]) of Inc(TPair(S[1]).Lo)), which a long string's or a byte string's character is in the string made the
    /// variable's own first (Lowerer.RecordTypecasts.cs' IsWrittenCharacter).
    /// </summary>
    bool BeginsReference(ExpressionSyntax expression)
    {
        SyntaxNode node = expression;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Expression == node || node.Parent is IndexExpressionSyntax index && index.Expression == node)
            node = node.Parent;
        if (node.Parent is AddressOfExpressionSyntax) return true;
        if (node.Parent is not ArgumentSyntax { Parent: SeparatedSyntaxList<ArgumentSyntax> { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } list } argument)
            return false;
        int at = 0;
        while (at < list.Count && list[at] != argument) at++;
        static bool Referenced(IReadOnlyList<ParameterSymbol> parameters, int at) =>
            at < parameters.Count && parameters[at] is { Type: null } or { Modifier: ParameterModifier.Var or ParameterModifier.Out };
        return SymbolOf(call.Expression) switch
        {
            RoutineSymbol { Intrinsic: Intrinsic.Inc or Intrinsic.Dec or Intrinsic.FillChar } => at == 0,
            RoutineSymbol { Intrinsic: Intrinsic.Move } => at <= 1,
            RoutineSymbol { Intrinsic: Intrinsic.Addr } => true,
            RoutineSymbol { Intrinsic: not Intrinsic.None } or TypeSymbol => false,
            RoutineSymbol routine => Referenced(routine.Parameters, at),
            _ => TypeOf(call.Expression) is { } called && TypeRelations.Root(called).Signature is { } signature && Referenced(signature.Parameters, at),
        };
    }

    /// <summary>
    /// Whether a function's name begins an assignment's target, in its own body (MakeRec.X := 1 in MakeRec, a method's too)
    /// or in a routine nested in it (Outer.X := N), where it is the function's Result, as dcc64 takes it (TO-DO-PAS "Native
    /// Pascal: A Field of a Function's Result Written Through Its Name"): a record's or static array's part, and an object's
    /// field, a pointer's target (MakePtr.X, not MakePtr^.X, which calls it) or a dynamic array's element reached from it.
    /// </summary>
    bool IsResultBeginningTarget(ExpressionSyntax name) =>
        name is IdentifierNameSyntax && SymbolOf(name) is RoutineSymbol && BeginsTarget(name) && (IsResultName(name) || OuterResultName(name) is not null);

    /// <summary>The Result a function's name that begins an assignment's target stands for (IsResultBeginningTarget); null for any other expression.</summary>
    Expr? ResultBeginningTarget(ExpressionSyntax name) =>
        !IsResultBeginningTarget(name) ? null : IsResultName(name) ? ResultRef(name) : Variable(OuterResultName(name)!, name);

    Expr Target(ExpressionSyntax target) =>
        IsResultName(target) ? ResultRef(target) : OuterResultName(target) is { } outer ? Variable(outer, target) : Place(target);

    TypeSymbol? TargetType(ExpressionSyntax target) =>
        IsResultName(target) ? current.Routine!.ReturnType : OuterResultName(target) is { } outer ? outer.Type : TypeOf(target);

    Expr Place(ExpressionSyntax place)
    {
        switch (place)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return Place(parenthesized.Expression);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax when UncountedTarget(place) is not null:
                // Only assigned (Lowerer.WeakReferences.cs): a place written otherwise would not be counted or registered.
                return Refused(place, "a [Weak] or [Unsafe] reference passed by reference, its address taken, or changed but by an assignment");
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                return SymbolOf(place) switch
                {
                    VariableSymbol variable => Variable(variable, place),
                    ParameterSymbol parameter => ParameterRef(parameter, place),
                    ConstantSymbol { IsTyped: true } constant => TypedConstantRef(constant, place),
                    // A resource string's place, @S's: its TResStringRec (Lowerer.ResourceStrings.cs).
                    ConstantSymbol { IsResourceString: true } resource => new GlobalRef(ResourceRecord(resource, place)),
                    FieldSymbol field => FieldAccess(place, field),
                    // A property that reads a field, @A.Tag's: the field (TO-DO-PAS "Native Pascal: Addresses of Properties
                    // and Ancestors' Overloads of Bare Names"; the binder takes no property as a var argument).
                    PropertySymbol { Reader: FieldSymbol read, IndexSpecifier: null, Parameters.Count: 0 } => FieldAccess(place, read),
                    // A function's name that begins an assignment's target, its Result (MakeRec of MakeRec.X := 1).
                    RoutineSymbol when ResultBeginningTarget(place) is { } result => result,
                    _ => Refused(place, "this place"),
                };
            case DereferenceExpressionSyntax dereference:
                return new Deref(LowerExpression(dereference.Expression)) { Span = SpanOf(place) };
            case InvocationExpressionSyntax cast when SameTypecast(cast) is { } castPlace:
                // TVarData(V) of a variant, a typecast to a type of the same HNIR type: the place itself (Lowerer.Variants.cs).
                return Place(castPlace);
            case InvocationExpressionSyntax cast when ComBitsPlace(cast) is { } comPlace:
                // IComFoo(N) of an 8-byte integer or a pointer N: a COM reference where N is (Lowerer.InterfaceBits.cs).
                return comPlace;
            case InvocationExpressionSyntax cast when ReferenceBitsPlace(cast) is { } referencePlace:
                // TRef(N) of a method reference type and an 8-byte ordinal or a pointer: N's place seen as the reference; a long
                // string's, a dynamic array's or a plain procedural value's typecast with an ordinal refused (Lowerer.ReferenceBits.cs).
                return referencePlace;
            case InvocationExpressionSyntax cast when RecordOrdinalPlace(cast) is { } bitsPlace:
                // WordRec(W) of a Word, TPair(W) of a record of its size, TWMKey(M) of a TMessage: W's place seen as the type
                // (Lowerer.RecordTypecasts.cs).
                return bitsPlace;
            case InvocationExpressionSyntax cast when UntypedTarget(cast) is { } untypedTarget:
                // Integer(Ptr^) := 7, TRec(Ptr^).B := 1, TProc0(Ptr^) := Other of an untyped pointer: the variable where it points.
                return untypedTarget;
            case InvocationExpressionSyntax { Arguments.Arguments: [var untypedArgument] } cast when IsUntypedTypecast(cast) && UntypedCastType(cast) is { } castType:
                // T(X) of an untyped parameter, as Delphi writes through one (IPersist(elt) := Item of an enumerator's Next;
                // TO-DO-PAS "Native Pascal: COM's Out IUnknowns and the Rest of Winapi.ActiveX"): a T where X's address points.
                return new Deref(new H.Convert(UntypedArgument(untypedArgument.Expression), new PointerType(Lower(castType, cast)))) { Span = SpanOf(place) };
            case IndexExpressionSyntax moved when MovedCountedText(moved) is not null:
                // PS[I, J] of a long string's or a byte string's character through a pointer that moves by an index, as S[J]: the
                // character's place in the string made its own first (Lowerer.MovedIndexes.cs, Lowerer.Strings.cs' OwnCharacter).
                return OwnCharacter(moved) ?? Refused(place, "an assignment to this place");
            case IndexExpressionSyntax index when TypeOf(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind == TypeKind.Pointer:
                return Index(index);
            case IndexExpressionSyntax index when TypeOf(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind == TypeKind.DynamicArray:
                return ArrayIndex(index);
            case IndexExpressionSyntax index when TypeOf(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind == TypeKind.Array:
                return StaticIndex(index);
            case IndexExpressionSyntax index when IsOpenArray(TypeOf(index.Expression)):
                return OpenIndex(index);
            case IndexExpressionSyntax index when TextOf(TypeOf(index.Expression)) == Text.Short:
                return NarrowIndex(index);
            case IndexExpressionSyntax text when OwnCharacter(text) is { } own:
                // S[I] of a long string's or a byte string's character given by reference or changed by Inc or Dec: the
                // character's place in the string made its own first, as dcc64 37.0 makes it (Lowerer.Strings.cs).
                return own;
            default:
                return Refused(place, "an assignment to this place");
        }
    }

    /// <summary>
    /// Whether T(X) is a typecast of an untyped parameter X of the routine lowered, or of one around it that the routine uses
    /// (IsUntypedHeld), a T where X's address points, which a field's write and a with statement reach (TMessage(Message).Result
    /// := 0 of a DefaultHandler; TO-DO-PAS "Native Pascal: A Record Cast to Another Record of Its Size"), string(X) too
    /// (UntypedCastType; TO-DO-PAS "Native Pascal: string(X) of an Untyped Parameter, as dcc64").
    /// </summary>
    bool IsUntypedTypecast(InvocationExpressionSyntax cast) =>
        cast.Arguments.Arguments.Count == 1 && UntypedCastType(cast) is not null && IsUntypedHeld(cast.Arguments.Arguments[0].Expression);

    /// <summary>The type of a typecast's T(X): its type's symbol, or of string(X), whose type is a keyword's, the type the binder gives the cast.</summary>
    TypeSymbol? UntypedCastType(InvocationExpressionSyntax cast) =>
        SymbolOf(cast.Expression) as TypeSymbol ?? (cast.Expression is StringTypeSyntax ? TypeOf(cast) : null);

    /// <summary>
    /// T(Ptr^) of an untyped pointer Ptr, string(Ptr^) too: the T where Ptr points, read, called and written as dcc64 37.0
    /// does, an Integer's, a record's, a string's, an object's, a procedural variable's (@@P, @R, @@Arr[1]) (TO-DO-PAS
    /// "Native Pascal: A Typecast of an Untyped Pointer's Dereference to a Procedural Type" and "Native Pascal: A Typecast
    /// of an Untyped Pointer's Dereference to Other Types"); null for any other typecast. The memory is npas's T, so what
    /// Delphi lays out otherwise is read as npas holds it: a Pointer's code read as a procedural type (Ptr := @CodePtr) is
    /// no delegate, and a method pointer read as a TMethod (Ptr := @@M) no code and object (the Language Reference's
    /// section 3.5, item 3).
    /// </summary>
    Expr? UntypedTarget(InvocationExpressionSyntax cast) =>
        UntypedDereference(cast) is var (pointer, type)
            ? new Deref(new H.Convert(LowerExpression(pointer), new PointerType(Lower(type, cast)))) { Span = SpanOf(cast) }
            : null;

    /// <summary>The untyped pointer and the type of T(Ptr^) or string(Ptr^) of an untyped pointer Ptr; null for any other expression.</summary>
    (ExpressionSyntax Pointer, TypeSymbol Type)? UntypedDereference(InvocationExpressionSyntax cast)
    {
        if (TypecastOf(cast) is not var (argument, type) || WithoutParentheses(argument) is not DereferenceExpressionSyntax dereference
            || TypeOf(dereference.Expression) is not { } pointer || TypeRelations.Root(pointer) is not { TypeKind: TypeKind.Pointer, ElementType: null })
            return null;
        return (dereference.Expression, type);
    }

    /// <summary>
    /// S[I] of a string, from 1, checked under {$R+} only, as dcc64 37.0's (CountedElement); P[I] of a pointer to a static
    /// array, P^[I] (StaticIndex), and of another pointer, the I-th element after P.
    /// </summary>
    Expr Index(IndexExpressionSyntax index)
    {
        // An array property's value, a default one's too (Lowerer.Methods.cs).
        if (PropertyOf(index) is var (property, indexes, instance)) return PropertyRead(index, property, indexes, instance);
        var indexed = TypeOf(index.Expression);
        // V[I, J…] of a variant array (Lowerer.Variants.cs).
        if (IsVariant(indexed)) return VariantIndex(index);
        if (indexed is not null && TypeRelations.Root(indexed).TypeKind == TypeKind.DynamicArray) return ArrayIndex(index);
        if (indexed is not null && TypeRelations.Root(indexed).TypeKind == TypeKind.Array || TypeRelations.IndexedArray(indexed) is not null) return StaticIndex(index);
        if (IsOpenArray(indexed)) return OpenIndex(index);
        // P[I, J…] of a pointer that moves by an index, P[I][J…] (Lowerer.MovedIndexes.cs).
        if (indexed is not null && index.Indexes.Count > 1 && TypeRelations.Root(indexed).TypeKind == TypeKind.Pointer && MovedIndex(index) is { } moved) return moved;
        if (indexed is null || index.Indexes.Count != 1) return Refused(index, "this index");
        if (IsNarrowString(indexed)) return NarrowIndex(index);
        var root = TypeRelations.Root(indexed);
        var position = index.Indexes[0];
        if (root.TypeKind == TypeKind.String && Lower(indexed, index) is StringType)
        {
            var text = LowerExpression(index.Expression);
            var from = Coerce(LowerExpression(position), TypeOf(position), HType.I32, position);
            return CountedElement(text, HType.String, new Binary(BinaryOp.Sub, from, new Const(1, HType.I32)), HType.Char, 0, index);
        }
        if (root.TypeKind == TypeKind.Pointer)
        {
            var offset = Coerce(LowerExpression(position), TypeOf(position), HType.I64, position);
            return new Deref(new Binary(BinaryOp.Add, LowerExpression(index.Expression), offset)) { Span = SpanOf(index) };
        }
        return Refused(index, "indexes of arrays and properties");
    }

    /// <summary>@X of a variable, a parameter or a typed constant, of the type the binder gives it (Pointer under {$T-}).</summary>
    Expr AddressOf(AddressOfExpressionSyntax address)
    {
        if (address.OperatorToken.Kind == SyntaxKind.AtAtToken)
        {
            // @@R.Hook of a field of a procedural type of native code: the field's address, where @R.Hook is its code (Lowerer.CodePointers.cs).
            if (CodeFieldOf(address.Operand) is { } field)
                return Coerce(new H.AddressOf(FieldAccess(WithoutParentheses(address.Operand), field)) { Span = SpanOf(address) }, new PointerType(CodePointer),
                    Lower(TypeOf(address), address), address);
            // @@M of a method pointer variable or parameter: its own address, as dcc64 37.0 gives it (a const or var parameter's
            // the caller's variable's), where @M is its code; the delegate npas holds there, read as TMethod(M), not through it.
            // @@P of a plain procedural variable too, where @P is its code (TO-DO-PAS "Native Pascal: A Procedural Variable's
            // Address Against a Pointer").
            if ((IsMethodPointerType(TypeOf(address.Operand)) || IsPlainProcedural(TypeOf(address.Operand))) && IsPlace(address.Operand))
            {
                Expr taken = new H.AddressOf(Place(address.Operand));
                if (Lower(TypeOf(address), address) is PointerType type) taken = new H.Convert(taken, type);
                return taken with { Span = SpanOf(address) };
            }
        }
        return AddressOf(address.Operand, address, TypeOf(address));
    }

    /// <summary>
    /// Whether a place is lowered whose parts dcc64 37.0 takes where a property a field reads holds them, that property being
    /// the field (IsPlace): what @ takes the address of, a record a method is called on, a static array an open array is given.
    /// </summary>
    bool addressingParts;

    /// <summary>
    /// What a lowering gives with a property a field reads taken as the field (addressingParts): @C.SA[1], C.B.Bump, with C.B,
    /// C.B.P := 1 of a writer method, for N in C.B, C.SA given to an open array, as dcc64 37.0 takes them (TO-DO-PAS "Native
    /// Pascal: @ of an Element of a Static Array Property", "Native Pascal: A Property That Reads a Field Taken as the Field
    /// Beyond @").
    /// </summary>
    T InParts<T>(Func<T> lowering)
    {
        var outer = addressingParts;
        addressingParts = true;
        try
        {
            return lowering();
        }
        finally
        {
            addressingParts = outer;
        }
    }

    /// <summary>@X or Addr(X): a variable's, a parameter's or a typed constant's address, or a routine's (Lowerer.RoutineAddresses.cs).</summary>
    Expr AddressOf(ExpressionSyntax operand, SyntaxNode at, TypeSymbol? addressType)
    {
        // @(GetP) of a function's procedural result in parentheses: the code it holds (Lowerer.MethodPointers.cs).
        if (ResultCode(operand, at, addressType) is { } resultCode) return resultCode;
        if (SymbolOf(operand) is RoutineSymbol routine)
            // A class's method: its code (Lowerer.MethodPointers.cs); another routine's thunk (Lowerer.RoutineAddresses.cs).
            return routine.Container is TypeSymbol && MethodAddress(routine, operand, at, addressType) is { } code ? code : RoutineAddress(routine, at, addressType);
        // @E of a method pointer, its code (Lowerer.MethodPointers.cs); of another procedural value, refused. @R of a reference
        // to a routine is its variable's address, as any variable's, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @ of a
        // Reference-to Variable as Its Address"). @V of a type parameter's value in an instance's body is V's address, whatever
        // the type argument, as dcc64 37.0 compiles a generic's body once (System.Generics.Defaults' @Left of a method pointer;
        // TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's Bytes").
        if (ProceduralSignature(operand) is not null && !IsReferenceType(TypeOf(operand)) && !OfTypeParameter(operand))
            return ProceduralAddress(operand, at, addressType);
        // @Obj of an untyped parameter: the address it holds (Lowerer.Interfaces.cs).
        if (SymbolOf(operand) is ParameterSymbol { Type: null } && Lower(addressType, at) is PointerType untyped)
            return new H.Convert(UntypedArgument(operand), untyped) { Span = SpanOf(at) };
        Expr taken;
        // @S[I] and @PS[I, J] of a variable's long or byte string's character: the string made the variable's own first, as
        // dcc64 37.0 makes it (Lowerer.Strings.cs).
        if (operand is IndexExpressionSyntax own && OwnCharacterAddress(own) is { } owned) taken = owned;
        // @S[I] of a const parameter's string or of a value that is no variable: the address of the character where it is.
        else if (operand is IndexExpressionSyntax index && TypeOf(index.Expression) is { } indexed && TypeRelations.Root(indexed).TypeKind == TypeKind.String
            && Lower(indexed, index) is StringType && Index(index) is var character and (StringChar or Deref))
            taken = new H.AddressOf(character);
        // @S[I] of a byte string: its byte's address.
        else if (operand is IndexExpressionSyntax bytes && TextOf(TypeOf(bytes.Expression)) == Text.Bytes) taken = new H.AddressOf(NarrowIndex(bytes));
        // @PS[I, J] of a string's character through a pointer that moves by an index (Lowerer.MovedIndexes.cs).
        else if (operand is IndexExpressionSyntax moved && MovedCountedText(moved) is not null) taken = new H.AddressOf(Index(moved));
        // A property a field reads is the field in what @ takes the address of (@C.SA[1], @C.R.A[2]; IsPlace).
        else taken = new H.AddressOf(InParts(() => Place(operand)));
        if (Lower(addressType, at) is PointerType type) taken = new H.Convert(taken, type);
        return taken with { Span = SpanOf(at) };
    }

    /// <summary>
    /// A call as a statement, or a System procedure (Write, Inc, Exit, Break…), whose result, if any, is dropped, or kept
    /// until its block ends where its release may run code, as dcc64 keeps it (Lowerer.DiscardedResults.cs). In parentheses
    /// it is the call without them, as the binder binds it ((GetValue);, (F.M);; Binder.BindExpressionStatement).
    /// </summary>
    void LowerCallStatement(ExpressionSyntax expression, ImmutableArray<Stmt>.Builder into)
    {
        expression = WithoutParentheses(expression);
        var target = expression is InvocationExpressionSyntax invocation ? invocation.Expression : expression;
        var arguments = expression is InvocationExpressionSyntax call ? call.Arguments.Arguments : (IReadOnlyList<ArgumentSyntax>)[];
        // A call statement to an unimplemented partial method is erased completely (zero code, arguments unevaluated).
        if (SymbolOf(target) is RoutineSymbol { IsUnimplementedPartial: true }) return;
        // System's _Finalize, which Halt calls: HNIR's RunFinalizers, the program's finalizers not begun ("Across" slice 3,
        // Documents/architecture/pascal-csharp-across-draft.md, section 5.7, item 2).
        if (SymbolOf(target) is RoutineSymbol { IsExternal: true } finalize && finalize.Unit == compilation.System && ExternalOf(finalize) is ("$hnir", "run-finalizers"))
        {
            into.Add(new RunFinalizers { Span = SpanOf(expression) });
            return;
        }
        // System's _CleanupInstanceOf and _FreeInstanceOf, which TObject's CleanupInstance and FreeInstance call: HNIR's EndInstance,
        // the object's fields ended, its memory kept, and its Free with InstanceOnly, which runs no Free role of TObject's
        // (Documents/architecture/object-model-v1-draft.md, section 6.5, part C, item 2; TO-DO-PAS "Native Pascal: A Constructor
        // Calling Its Class's NewInstance, as Delphi").
        if (SymbolOf(target) is RoutineSymbol { IsExternal: true } ending && ending.Unit == compilation.System && arguments.Count == 1
            && ExternalOf(ending) is ("$hnir", { } operation) && operation is "cleanup-instance" or "free-instance")
        {
            var instance = LowerTo(arguments[0].Expression, ending.Parameters[0].Type);
            into.Add(operation == "cleanup-instance" ? new EndInstance(instance) { Span = SpanOf(expression) } : new Free(instance) { Span = SpanOf(expression), InstanceOnly = true });
            return;
        }
        // Round(R); and Trunc(R); of a record, its own class operator's call, are a call's statement, below.
        if (SymbolOf(target) is RoutineSymbol { Intrinsic: not Intrinsic.None } routine && !IsRoundingOperatorCall(expression))
        {
            LowerIntrinsicStatement(routine.Intrinsic, expression, arguments, into);
            return;
        }
        // A procedural value named alone: its call without arguments (Lowerer.Procedural.cs); a typecast to a procedural type
        // too (TProc0(Code);, TNotify(N);, TProc0(Ptr^);), as dcc64 37.0 calls it (Binder.BindExpressionStatement).
        if ((expression is not InvocationExpressionSyntax || expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } cast
            && SymbolOf(cast.Expression) is TypeSymbol) && ProceduralSignature(expression) is { } signature)
        {
            DropOrKeep(InvokeValue(expression, signature, [], expression), signature.ReturnType, expression, into);
            return;
        }
        // Its result's type: an invocation's as the binder found it, a routine's named alone its own.
        var resultType = expression is not InvocationExpressionSyntax && SymbolOf(expression) is RoutineSymbol named ? named.ReturnType : TypeOf(expression);
        // Its result dropped or kept as a discarded one, in no hidden local of the expressions' results (Lowerer.DiscardedResults.cs).
        WithDirectResult(expression, () => DropOrKeep(LowerExpression(expression), resultType, expression, into));
    }
}
