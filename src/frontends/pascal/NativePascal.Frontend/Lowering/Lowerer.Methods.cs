// Records' methods, properties and class operators (TO-DO-PAS "Native Pascal: Records and Managed Records"). A method is
// a static function whose first parameter is Self, the record it is called on, by reference, as Delphi passes a record's
// Self; a class method, a static one and a class operator have none. A constructor called on the type (TRec.Create(…))
// works on a new record, which is its value; called on a record, it works on that record. A property reads and writes
// its field, or calls its reader and writer with its indexes. A class operator is the call of its function: for an
// operator the binder chose it for (PascalCompilation.GetOperator), and for a value converted to another type than its
// own (Implicit, and Explicit or Implicit in a typecast), chosen as the binder checks the conversion.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// The record type a method, a property or a field belongs to; for a record or type helper's method or property, the
    /// type it extends, whose value is its Self as a record's is (Lowerer.Helpers.cs). Null for any other symbol.
    /// </summary>
    static TypeSymbol? RecordOwner(Symbol symbol) =>
        symbol.Container is TypeSymbol owner && TypeRelations.Root(owner).TypeKind == TypeKind.Record ? owner
        : HelperOwner(symbol) is { } extended && TypeRelations.Root(extended).TypeKind != TypeKind.Class ? extended : null;

    /// <summary>
    /// Whether a routine is a method of a record that takes Self: not a class method, a static one or an operator, but
    /// Initialize and Finalize without parameters, whose Self is the record they initialize or finalize, as a parameter's
    /// would be (the binder's SelfManagementOperator; the call's place its Self, Lowerer.ManagedRecords.cs).
    /// </summary>
    static bool TakesSelf(RoutineSymbol routine) =>
        RecordOwner(routine) is not null && !routine.IsClassMethod && !routine.IsStatic;

    /// <summary>
    /// The record a method or a property is used on, as a place, with the statements a temporary for it needs: R of
    /// R.M (the record P points to for P.M), Self for a bare name in a method; null for a type's member (TRec.M).
    /// </summary>
    Expr? InstancePlace(SyntaxNode at, out ImmutableArray<Stmt> setup)
    {
        setup = [];
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if (target is IndexExpressionSyntax index) target = index.Expression;
        if (target is MemberAccessExpressionSyntax member)
            return SymbolOf(member.Expression) is TypeSymbol ? null : RecordPlace(member.Expression, out _, out setup);
        return SelfRef(at);
    }

    /// <summary>The code of each record's method's method pointers (RecordMethodCode), by method.</summary>
    readonly Dictionary<RoutineSymbol, string> recordMethodCodes = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// A method pointer of a record's method, a record or type helper's too (P := R.Show, Self.Show, a bare name in a method or
    /// a with statement, PR^.Show, A[2].Show, a var or const parameter's, a call's result, I.Twice of a helper for Integer), as
    /// dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: A Record's Method Taking Self as a Procedural Value"): its data the
    /// record's address, the place it is named on, or a temporary's that keeps a value that is no place until the routine
    /// ends (InstancePlace); its code the method's function of the method pointer's convention, which takes the data as Self
    /// (RecordMethodCode), a generic record's method's its template's twin at the instance's type arguments where its
    /// template's thunks are made (Lowerer.RoutineAddresses.cs' TemplateThunkOf), in a template of the record too.
    /// </summary>
    Expr RecordMethodPointer(RoutineSymbol routine, ExpressionSyntax named, HType delegateType, SyntaxNode at)
    {
        if (InstancePlace(named, out var setup) is not { } place) return Refused(at, "a record's method without the record it is named on");
        var span = SpanOf(at);
        usesDelegateParts = true;
        var code = TemplateThunkOf(routine, at, address: false) ?? new FunctionCode(RecordMethodCode(routine, at)) { Span = span };
        var made = new DelegateOf(code, new H.Convert(new H.AddressOf(place), VoidPointer), delegateType) { Span = span };
        return setup.IsEmpty ? made : new Sequence(setup, made);
    }

    /// <summary>
    /// A record's method's code in its method pointers (RecordMethodPointer), made once: the function of the method pointer's
    /// convention that takes the record's address first as Self, $method.&lt;the method's function&gt; (Lowerer.RoutineAddresses.cs'
    /// MethodTwin), recorded with the thunk of @TRec.Show where the system passes the method's parameters and result (ThunkOf),
    /// so that TMethod(P).Code is @TRec.Show, as dcc64 37.0's is, and a method pointer made of that TMethod calls it again.
    /// </summary>
    string RecordMethodCode(RoutineSymbol routine, SyntaxNode at)
    {
        if (recordMethodCodes.TryGetValue(routine, out var known)) return known;
        // MethodTwin takes a record's Self first whatever its parameters, so that it is never null here.
        var code = ThunkOf(routine, at) is not null ? "$method." + InstanceName(routine) : MethodTwin(routine, at)!;
        recordMethodCodes[routine] = code;
        return code;
    }

    /// <summary>Whether a call names its routine through a type (TRec.Create).</summary>
    bool IsTypeQualified(SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        return target is MemberAccessExpressionSyntax member && SymbolOf(member.Expression) is TypeSymbol;
    }

    /// <summary>
    /// A routine's call with its arguments lowered: Self first for a method (a new record's for a constructor called on
    /// the type, which the call's value is then), with the statements a temporary record needs before it.
    /// </summary>
    Expr CallWith(RoutineSymbol routine, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        // A class's method on an object (Lowerer.Classes.cs), an interface's through a reference (Lowerer.Interfaces.cs), an
        // old-style object type's on its object (Lowerer.Objects.cs).
        if (TakesObject(routine)) return ObjectCall(routine, arguments, at);
        if (IsObjectMethod(routine)) return ObjectMethodCall(routine, arguments, at);
        if (InterfaceOwner(routine) is not null) return InterfaceCall(routine, arguments, at);
        if (TakesClass(routine)) return ClassMethodCall(routine, arguments, at);
        ImmutableArray<Stmt> setup = [];
        Expr? made = null;
        if (TakesSelf(routine))
        {
            Expr self;
            if (routine.RoutineKind == RoutineKind.Constructor && IsTypeQualified(at))
            {
                // An inline variable's value: the variable itself, as dcc64 37.0 makes it (Lowerer.Statements.cs' LowerStatements).
                if (current.ConstructedIn is var (constructed, inlineVariable) && constructed == at) self = made = inlineVariable;
                // A managed record's: a temporary of the statement's, initialized when it starts (Lowerer.ManagedRecords.cs).
                else if (IsManaged(RecordOwner(routine)))
                {
                    if (NewManagedRecord(RecordOwner(routine)!, at, out setup) is not { } managedRecord) return Int(0);
                    self = made = managedRecord;
                }
                else
                {
                    var type = Lower(RecordOwner(routine), at);
                    var kept = Temporary("new", type);
                    setup = [new Assign(new LocalRef(kept), new Default(type))];
                    self = made = new LocalRef(kept);
                }
            }
            else if (InstancePlace(at, out setup) is { } instance) self = instance;
            else return Refused(at, "a method without the record it is called on");
            arguments = arguments.Insert(0, self);
        }
        // A nested routine that takes the frame around it (Lowerer.Closures.cs).
        if (NestedFrame(routine, at) is { } frame) arguments = arguments.Insert(0, frame);
        // System's ReturnAddress: _ReturnAddress given the address of a variable of the routine, so that the call is never a
        // tail call, and the routine never inlined, so that its caller's frame is the one it skips (System.pas).
        if (IsReturnAddress(routine))
        {
            current.TakesReturnAddress = true;
            var anchor = new LocalRef(Temporary("return", new PointerType(HType.Void)));
            return new H.Call(SystemFunction("_ReturnAddress"), [new H.AddressOf(anchor)]) { Span = SpanOf(at) };
        }
        // A template's instance: the template's call with the instance's type arguments (Lowerer.Templates.cs). An inline
        // routine's expanded copy where dcc64 37.0 expands the call (Lowerer.InlineCalls.cs' CalledFunction).
        Expr call = HnirOperation(routine, arguments, at)
            ?? new H.Call(CalledFunction(routine, at), arguments) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(routine, at) };
        if (made is not null) return new Sequence([.. setup, new ExprStmt(call)], made);
        if (setup.IsEmpty) return call;
        return routine.ReturnType is null ? new Sequence([.. setup, new ExprStmt(call)], Int(0)) : new Sequence(setup, call);
    }

    /// <summary>
    /// A routine's arguments: each converted to its parameter's type, a var one's place, an out one's place cleared first where
    /// Delphi's caller clears it (Lowerer.OutParameters.cs), and the caller's variable or a temporary where Delphi passes the
    /// parameter by reference (Lowerer.ConstReferences.cs); a value converted to a Variant parameter's kept until the routine's
    /// end where its release runs code (Lowerer.DiscardedResults.cs' KeptVariant); an object given to a const parameter of a
    /// reference to type its class implements held uncounted, as Delphi passes its interface (Lowerer.ReferenceInterfaces.cs).
    /// A call dcc64 37.0 expands gives a value parameter its function takes by reference as the expansion does
    /// (Lowerer.InlineCalls.cs' ExpandedArgument).
    /// </summary>
    Expr ArgumentFor(ParameterSymbol parameter, ExpressionSyntax argument) =>
        parameter.Type is null ? UntypedArgument(argument, parameter.Modifier)
        : comDynamicArrays.Contains(parameter) ? ComDynamicArrayArgument(argument, parameter.Type)
        : parameter.Modifier == ParameterModifier.Out ? OutArgument(parameter, argument)
        : parameter.Modifier == ParameterModifier.Var ? VarArgument(parameter, argument)
        : PassedByReference(parameter) || ExpandedArgument(parameter, argument) ? ReferenceArgument(parameter, argument)
        : parameter.Modifier == ParameterModifier.Const && ReferenceOfObject(argument, parameter.Type, borrowed: true) is { } borrowedReference ? borrowedReference
        : BorrowedArgument(parameter, argument,
            ExpandedCopy(parameter, argument, KeptVariant(LowerAssigned(argument, parameter.Type), parameter.Type, argument)));

    /// <summary>
    /// An untyped parameter's argument: its address, or an untyped parameter's own, which is one (Lowerer.Interfaces.cs). An
    /// untyped out parameter's argument is cleared first by its own type, as Delphi's caller clears it (Lowerer.OutParameters.cs):
    /// a COM reference among them, which the callee stores without releasing what it held, as Delphi's CoCreateInstance and
    /// QueryInterface do (Lowerer.Com.cs). An interface type's name given to an untyped const parameter: its GUID's address, in
    /// a temporary, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: E2232 for an Interface Without a GUID Given as a TGUID").
    /// </summary>
    Expr UntypedArgument(ExpressionSyntax argument, ParameterModifier modifier = ParameterModifier.Var)
    {
        if (UntypedHeld(argument) is { } held) return held;
        if (modifier == ParameterModifier.Const && SymbolOf(argument) is TypeSymbol guidOf && IsInterfaceType(guidOf))
        {
            var guid = Temporary("guid", Lower(SystemTypeSymbol("TGUID"), argument));
            return new Sequence([new Assign(new LocalRef(guid), InterfaceGuid(guidOf, argument))], new H.Convert(new H.AddressOf(new LocalRef(guid)), BytePointer));
        }
        if (modifier == ParameterModifier.Const && UntypedConstValue(argument) is { } value) return value;
        if (modifier == ParameterModifier.Out && ClearedAsOut(TypeOf(argument)))
        {
            var (clearing, place) = OutPlace(argument);
            Expr address = new H.Convert(new H.AddressOf(place), BytePointer);
            return clearing.IsEmpty ? address : new Sequence(clearing, address);
        }
        return UntypedAddress(argument);
    }

    /// <summary>
    /// The address an untyped parameter holds, where an expression names one (IsUntypedHeld): in its routine, its own parameter;
    /// in a routine nested in it, its field in the routine's frame, which holds that address, so that the nested routine reads and
    /// writes the caller's variable, as dcc64 37.0's does (Lowerer.Closures.cs; TO-DO-PAS "Native Pascal: An Untyped Parameter
    /// Used by a Nested Routine, as dcc64"); null for any other expression.
    /// </summary>
    Expr? UntypedHeld(ExpressionSyntax expression)
    {
        if (SymbolOf(expression) is not ParameterSymbol { Type: null } untyped) return null;
        if (untyped.Container == current.Routine && current.TryGetName(untyped, out var name)) return new ParamRef(name);
        return CapturedOwner(untyped) is { } owner ? CapturedPlace(untyped, owner, expression) : null;
    }

    /// <summary>Whether an expression names an untyped parameter of the routine lowered, or of one around it that the routine uses (UntypedHeld).</summary>
    bool IsUntypedHeld(ExpressionSyntax expression) =>
        SymbolOf(expression) is ParameterSymbol { Type: null } untyped && (untyped.Container == current.Routine || CapturedOwner(untyped) is not null);

    /// <summary>
    /// What an untyped const parameter takes that is no place (Binder.UntypedConstTakes), as dcc64 37.0 passes it (TO-DO-PAS
    /// "Native Pascal: Untyped Const Arguments Taken but Not Lowered"): a string constant its characters' address, ending with
    /// #0, a byte string constant's its bytes' in its code page, kept in a temporary; a set constant a temporary's of 32 bytes
    /// holding it from element 0; a standalone routine's name its code's (@F's); a typecast of a variable (Byte(I), Char(W),
    /// Integer(P)) the variable's address; a string constant's character (Key[1]) its address in the constant's characters.
    /// Null for another argument, a place.
    /// </summary>
    Expr? UntypedConstValue(ExpressionSyntax argument)
    {
        var inner = WithoutParentheses(argument);
        var constant = compilation.GetConstantValue(inner);
        if (constant is string text)
            return TextOf(TypeOf(inner)) == Text.Bytes
                ? Once(ToBytes(inner, TypeRelations.CodePageOf(TypeOf(inner)!)), BytesType, bytes => SystemCall("_LStrPChar", bytes))
                : new H.Convert(LiteralChars(text, new PointerType(HType.Char), inner), BytePointer);
        if (constant is SetValue || inner is SetConstructorSyntax)
        {
            var shape = new SetShape(0, 32);
            var set = constant is SetValue known ? SetConstant(known, shape, inner) : SetOf((SetConstructorSyntax)inner, shape);
            var kept = Temporary("set", SetType(shape));
            return new Sequence([new Assign(new LocalRef(kept), set)], new H.Convert(new H.AddressOf(new LocalRef(kept)), BytePointer));
        }
        if (SymbolOf(inner) is RoutineSymbol routine) return new H.Convert(RoutineAddress(routine, inner, null), BytePointer);
        if (inner is InvocationExpressionSyntax && TypecastOf(inner) is var (operand, _)) return UntypedArgument(operand, ParameterModifier.Const);
        // A string constant's character (M.WriteBuffer(Key[1], 4) of a const Key = 'abcd'), by a constant index or a variable's:
        // its address in the constant's characters, those after it and the #0 after the last read through it, as dcc64 37.0
        // passes it (TO-DO-PAS "Native Pascal: E2010's Procedure for a Procedural Type, and a Constant String's Character Given
        // to an Untyped Parameter, as dcc64").
        if (inner is IndexExpressionSyntax { Indexes.Count: 1 } index && compilation.GetConstantValue(index.Expression) is string chars
            && TextOf(TypeOf(index.Expression)) == Text.Unicode)
        {
            var position = index.Indexes[0];
            var offset = new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I64, position), new Const(1L, HType.I64));
            return new H.Convert(new Binary(BinaryOp.Add, LiteralChars(chars, new PointerType(HType.Char), index.Expression), offset), BytePointer);
        }
        return null;
    }

    /// <summary>A class operator's call on its operands.</summary>
    Expr CallOperator(RoutineSymbol routine, IReadOnlyList<ExpressionSyntax> operands, SyntaxNode at)
    {
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        for (int i = 0; i < operands.Count && i < routine.Parameters.Count; i++) arguments.Add(ArgumentFor(routine.Parameters[i], operands[i]));
        // A generic record's operator lowered once as a template: with its instance's type arguments (Lowerer.RecordTemplates.cs).
        return new H.Call(FunctionOf(routine), arguments.ToImmutable()) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(routine, at) };
    }

    /// <summary>
    /// The class operator that converts a value of one type to another where either is a record: Implicit (and Explicit
    /// in a typecast) of either record, as dcc64 chooses it (Conversions.Operator: its parameter takes the value and its
    /// result converts to the type, both implicitly); null for none. The binder asks it too, a typecast it makes being no
    /// variable (Binder.PartWritable).
    /// </summary>
    internal static RoutineSymbol? ConversionOperator(TypeSymbol from, TypeSymbol to, bool typecast) => Conversions.Operator(from, to, typecast);

    /// <summary>The class operator that converts an expression's value to a type, an untyped integer constant chosen by its value as the binder chose it.</summary>
    RoutineSymbol? ConversionOperator(ExpressionSyntax value, TypeSymbol from, TypeSymbol to, bool typecast) =>
        Conversions.Operator(from, to, typecast, compilation.UntypedIntegerValue(value, compilation.GetType(value), null));

    /// <summary>
    /// A class operator's value converted to the type its conversion is to: the result of an operator to Cardinal as a Word
    /// or an Int64, of one to a set as a set of another shape (Lowerer.Sets.cs), as dcc64 converts it.
    /// </summary>
    Expr ConvertedBy(RoutineSymbol conversion, Expr converted, TypeSymbol to, SyntaxNode at)
    {
        if (TypeRelations.Root(to).TypeKind == TypeKind.Set && ShapeOf(conversion.ReturnType) is { } made && ShapeOf(to) is { } shape)
            return CopySet(converted, made, shape);
        // A string's, a WideString's or a byte string's result given to a byte string or a short string, or a byte string's to
        // UTF-16 text, converted as a value of its type is (Lowerer.AnsiStrings.cs' NarrowValue), as dcc64 37.0 converts it
        // (TO-DO-PAS "Native Pascal: A Record's Implicit String Result Given to a Byte String or a Short String Lowered").
        if (conversion.ReturnType is { } text && NarrowValue(converted, text, to, at) is { } narrow) return narrow;
        return Coerce(converted, conversion.ReturnType, Lower(to, at), at);
    }

    /// <summary>A property's value: its field's, or its reader's on the record it is used on (instance, for a default array property), with its indexes.</summary>
    Expr PropertyRead(SyntaxNode at, PropertySymbol property, IReadOnlyList<ExpressionSyntax> indexes, ExpressionSyntax? instance)
    {
        switch (property.Reader)
        {
            case FieldSymbol field when field.IsClassVar:
            {
                var access = ClassVarPlace(field, at);
                if (IsUncounted(field, out _)) access = ReadUncounted(access, field.Type, at);
                return AsPropertyType(access, field.Type, property, at);
            }
            case FieldSymbol field:
            {
                var place = PropertyInstance(at, instance, out var setup);
                if (place is null || PropertyFieldOwner(field, at, instance) is not { } owner) return Refused(at, "this property");
                var access = FieldOf(place, owner, field, at);
                // A [Weak] or [Unsafe] field: converted back to its interface type (Lowerer.WeakReferences.cs).
                if (IsUncounted(field, out _)) access = ReadUncounted(access, field.Type, at);
                // A field of a procedural type of native code: the delegate that calls its code (Lowerer.CodePointers.cs).
                else if (IsCodeField(field)) access = CodeFieldValue(access, field, at);
                access = AsPropertyType(access, field.Type, property, at);
                return setup.IsEmpty ? access : new Sequence(setup, access);
            }
            case RoutineSymbol reader when indexes.Count > 0 && at is IndexExpressionSyntax index:
                // An array property's reader: its object and its indexes in dcc64's order, as a call's are (Lowerer.Order.cs).
                return InOrder(PropertyOperands(index, indexes, instance),
                    () => AsPropertyType(PropertyCall(at, reader, indexes, property.IndexSpecifier, null, instance), reader.ReturnType, property, at));
            case RoutineSymbol reader:
                return AsPropertyType(PropertyCall(at, reader, indexes, property.IndexSpecifier, null, instance), reader.ReturnType, property, at);
            default:
                return Refused(at, "a property without a reader");
        }
    }

    /// <summary>
    /// A reader's result or a field of NativeInt for a property of Int64 (NativeUInt and UInt64), one type to dcc64 37.0 on
    /// Win64 (TypeRelations.IsWin64Identical; TO-DO-PAS "Native Pascal: NativeInt as Int64 in Signatures"), and one of
    /// TArray&lt;NativeInt&gt; for a property of TArray&lt;Int64&gt; (TypeRelations.SameDynamicArray; TO-DO-PAS "Native Pascal:
    /// TArray&lt;NativeInt&gt; as TArray&lt;Int64&gt;, as dcc64's"): converted to the property's type, HNIR's nint and i64 being
    /// both of 8 bytes, the array the same; any other as it is.
    /// </summary>
    Expr AsPropertyType(Expr value, TypeSymbol? read, PropertySymbol property, SyntaxNode at) =>
        property.Type is { } type && read is { } result && result != type
        && (TypeRelations.IsWin64Identical(result, type) || TypeRelations.SameDynamicArray(result, type))
        && Lower(result, at) is var made && Lower(type, at) is var taken && made != taken
            ? Coerce(value, made, taken, at) : value;

    /// <summary>A property set to a value: its field assigned, or its writer called with its indexes and the value.</summary>
    Stmt PropertyWrite(SyntaxNode at, PropertySymbol property, IReadOnlyList<ExpressionSyntax> indexes, ExpressionSyntax? instance, ExpressionSyntax value)
    {
        switch (property.Writer)
        {
            case FieldSymbol field when ClearsByDefault(value, field.Type):
            {
                // Default(T) of a record or a static array: its field finalized, then made zero, as an assignment's (Lowerer.Statements.cs).
                var cleared = ImmutableArray.CreateBuilder<Stmt>();
                if (field.IsClassVar) AssignDefault(ClassVarPlace(field, at), field.Type!, at, cleared);
                else
                {
                    var place = PropertyInstance(at, instance, out var setup);
                    if (place is null || PropertyFieldOwner(field, at, instance) is not { } owner) return new ExprStmt(Refused(at, "this property"));
                    cleared.AddRange(setup);
                    AssignDefault(FieldOf(place, owner, field, at), field.Type!, at, cleared);
                }
                return new H.Block(cleared.ToImmutable());
            }
            case FieldSymbol field when ValuedParameter(field.Type) is { } valued:
            {
                var assigned = ImmutableArray.CreateBuilder<Stmt>();
                Expr fieldPlace;
                if (field.IsClassVar) fieldPlace = ClassVarPlace(field, at);
                else
                {
                    var place = PropertyInstance(at, instance, out var setup);
                    if (place is null || PropertyFieldOwner(field, at, instance) is not { } owner) return new ExprStmt(Refused(at, "this property"));
                    assigned.AddRange(setup);
                    fieldPlace = FieldOf(place, owner, field, at);
                }
                AssignTemplateValue(fieldPlace, value, valued, field.Type!, at, variantCopy: true, assigned);
                return assigned.Count == 1 ? assigned[0] : new H.Block(assigned.ToImmutable());
            }
            case FieldSymbol field when IsUncounted(field, out bool weak):
            {
                ImmutableArray<Stmt> setup = [];
                Expr fieldPlace;
                if (field.IsClassVar) fieldPlace = ClassVarPlace(field, at);
                else
                {
                    var place = PropertyInstance(at, instance, out setup);
                    if (place is null || PropertyFieldOwner(field, at, instance) is not { } owner) return new ExprStmt(Refused(at, "this property"));
                    fieldPlace = FieldOf(place, owner, field, at);
                }
                Expr stored = new H.Convert(LowerTo(value, field.Type), Lower(ObjectType, at));
                Stmt assign = weak
                    ? new ExprStmt(new H.Call(SystemFunction("_WeakAssign"), [new H.AddressOf(fieldPlace), stored])) { Span = SpanOf(at) }
                    : new Assign(fieldPlace, stored) { Span = SpanOf(at) };
                return setup.IsEmpty ? assign : new H.Block([.. setup, assign]);
            }
            case FieldSymbol field when field.IsClassVar:
            {
                // An interface made into a variant: built where it lands; a variant read from a place copied after the old value
                // is released (Lowerer.Variants.cs).
                var global = ClassVarPlace(field, at);
                // A short string's length and characters alone (Lowerer.AnsiStrings.cs).
                if (TextOf(field.Type) == Text.Short) return ShortStringWrite(global, field.Type!, value, at);
                var stored = CopiedConstant(value, field.Type, LowerAssigned(value, field.Type));
                return VariantCopy(global, stored, field.Type, value, at) ?? VariantBuiltInPlace(global, stored, at)
                    ?? new Assign(global, stored) { Span = SpanOf(at) };
            }
            case FieldSymbol field when IsManaged(field.Type) && !field.IsClassVar:
            {
                // A managed record's field: assigned as an assignment does (Lowerer.ManagedRecords.cs).
                var place = PropertyInstance(at, instance, out var setup);
                if (place is null || PropertyFieldOwner(field, at, instance) is not { } owner) return new ExprStmt(Refused(at, "this property"));
                var assigned = ImmutableArray.CreateBuilder<Stmt>();
                assigned.AddRange(setup);
                AssignManagedFrom(FieldOf(place, owner, field, at), value, field.Type!, at, assigned);
                return new H.Block(assigned.ToImmutable());
            }
            case FieldSymbol field:
            {
                var place = PropertyInstance(at, instance, out var setup);
                if (place is null || PropertyFieldOwner(field, at, instance) is not { } owner) return new ExprStmt(Refused(at, "this property"));
                // A field of a procedural type of native code: its code (Lowerer.CodePointers.cs); an interface made into a variant
                // built where it lands, a variant read from a place copied after the old value is released (Lowerer.Variants.cs);
                // a string constant a class's field is given copied (Lowerer.Strings.cs' CopiedConstant).
                var fieldPlace = FieldOf(place, owner, field, at);
                // A short string's length and characters alone (Lowerer.AnsiStrings.cs).
                if (TextOf(field.Type) == Text.Short)
                    return setup.IsEmpty ? ShortStringWrite(fieldPlace, field.Type!, value, at) : new H.Block([.. setup, ShortStringWrite(fieldPlace, field.Type!, value, at)]);
                var stored = IsCodeField(field) ? StoredCode(value, field.Type!) : LowerAssigned(value, field.Type);
                if (TypeRelations.Root(owner).TypeKind == TypeKind.Class) stored = CopiedConstant(value, field.Type, stored);
                var assign = VariantCopy(fieldPlace, stored, field.Type, value, at) ?? VariantBuiltInPlace(fieldPlace, stored, at)
                    ?? new Assign(fieldPlace, stored) { Span = SpanOf(at) };
                return setup.IsEmpty ? assign : new H.Block([.. setup, assign]);
            }
            case RoutineSymbol writer:
                return new ExprStmt(PropertyCall(at, writer, indexes, property.IndexSpecifier, value, instance)) { Span = SpanOf(at) };
            default:
                return new ExprStmt(Refused(at, "a property without a writer"));
        }
    }

    Expr? PropertyInstance(SyntaxNode at, ExpressionSyntax? instance, out ImmutableArray<Stmt> setup)
    {
        if (instance is null) return InstancePlace(at, out setup);
        return RecordPlace(instance, out _, out setup);
    }

    /// <summary>
    /// A property's reader or writer called on its record, with the indexes it is used with, its index specifier's constant
    /// (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps") and the value it is given, as Delphi passes them.
    /// </summary>
    Expr PropertyCall(SyntaxNode at, RoutineSymbol method, IReadOnlyList<ExpressionSyntax> indexes, ExpressionSyntax? indexSpecifier, ExpressionSyntax? value,
        ExpressionSyntax? instance)
    {
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        int count = indexes.Count + (indexSpecifier is null ? 0 : 1) + (value is null ? 0 : 1);
        if (method.Parameters.Count != count) return Refused(at, "a property whose reader or writer does not take its indexes and value");
        if (InterfaceOwner(method) is { } interfaceOwner) InterfaceOf(interfaceOwner, at);
        for (int i = 0; i < indexes.Count; i++) arguments.Add(ArgumentFor(method.Parameters[i], indexes[i]));
        if (indexSpecifier is not null) arguments.Add(ArgumentFor(method.Parameters[indexes.Count], indexSpecifier));
        if (value is not null) arguments.Add(ArgumentFor(method.Parameters[^1], value));
        // An interface's property: its method called through the reference (Lowerer.Interfaces.cs).
        if (InterfaceOwner(method) is not null) return InterfaceCall(method, arguments.ToImmutable(), at, instance);
        // An old-style object type's method: on the object, as its ancestor's, through its table where virtual (Lowerer.Objects.cs).
        if (IsObjectMethod(method)) return ObjectMethodCall(method, arguments.ToImmutable(), at, instance, fromProperty: true);
        // A generic record's method lowered once as a template, called with the record's instance's type arguments (Lowerer.RecordTemplates.cs).
        // An inline method's expanded copy where dcc64 37.0 expands it here (Lowerer.DiscardedResults.cs' AccessorFunction, InlineAccessor).
        if (!TakesSelf(method) && !TakesObject(method))
            return new H.Call(AccessorFunction(method, at), arguments.ToImmutable()) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) };
        var self = PropertyInstance(at, instance, out var setup);
        if (self is null) return Refused(at, "a property without the record or object it is used on");
        arguments.Insert(0, self);
        Expr call = IsVirtualMethod(method)
            ? new VirtualCall(FunctionOf(method), arguments.ToImmutable()) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) }
            : new H.Call(AccessorFunction(method, at), arguments.ToImmutable()) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(method, at) };
        if (setup.IsEmpty) return call;
        return method.ReturnType is null ? new Sequence([.. setup, new ExprStmt(call)], Int(0)) : new Sequence(setup, call);
    }

    /// <summary>
    /// The property an assignment's target or an index names: R.P, P, R.Items[I], R[I] (a default array property, used on R:
    /// a record's, a class's, or an interface's, IInterfaceList's List[I] through the reference; TO-DO-PAS "System.Classes for
    /// the VCL: Observers"). An array property's value indexed again is that value's element, no property's (L[0][0];
    /// Binder.IndexesProperty).
    /// </summary>
    (PropertySymbol Property, IReadOnlyList<ExpressionSyntax> Indexes, ExpressionSyntax? Instance)? PropertyOf(ExpressionSyntax target)
    {
        if (target is IndexExpressionSyntax index)
        {
            if (SymbolOf(index.Expression) is PropertySymbol { Parameters.Count: > 0 } arrayProperty && Binding.Binder.IndexesProperty(index))
                return (arrayProperty, index.Indexes, null);
            if (TypeOf(index.Expression) is { } indexed
                && TypeRelations.Root(indexed) is { TypeKind: TypeKind.Record or TypeKind.Class or TypeKind.Interface } record
                && DefaultPropertyOf(record) is { } defaultProperty)
                return (defaultProperty, index.Indexes, index.Expression);
            return null;
        }
        return SymbolOf(target) is PropertySymbol property
            && target is IdentifierNameSyntax or MemberAccessExpressionSyntax or InheritedExpressionSyntax ? (property, [], null) : null;
    }

    /// <summary>A record's, class's or interface's default array property, a class's or interface's ancestors' too; null for none.</summary>
    static PropertySymbol? DefaultPropertyOf(TypeSymbol record)
    {
        for (TypeSymbol? type = record; type is not null; type = TypeRelations.Root(type).BaseType)
            foreach (var symbol in TypeRelations.Root(type).Members?.Symbols ?? [])
                if (symbol is PropertySymbol { IsDefault: true } property) return property;
        return null;
    }
}
