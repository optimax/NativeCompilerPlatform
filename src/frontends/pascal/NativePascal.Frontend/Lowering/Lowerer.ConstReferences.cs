// Parameters that are the caller's variable though neither var nor out (TO-DO-PAS "Native Pascal: const [Ref] Parameters as
// the Caller's Variable", its probes of dcc64 37.0). Delphi passes such a parameter as the address of the caller's variable,
// not a copy of it: @X in the routine is the variable's address, a change of the variable through another name is seen
// through the parameter, and native code given the address writes the variable. dcc64 passes so a parameter declared
// [Ref] (const [Ref], [Ref] const, and [Ref] alone on a value parameter, which the routine then writes as a var one); a const
// Variant or OleVariant, method pointer or ShortString (a const string[N] of N below 255 is a copy); a const record, static
// array or set whose size is not 1, 2 or 4
// bytes (nor 0) in a routine of Delphi's own conventions (register, the default, and pascal), and there a custom managed
// record, or a record or a static array holding one, of any size but 0 (TO-DO-PAS "Native Pascal: A Small Custom Managed
// Record Given to a const Parameter by Reference, as dcc64", its probes), of more than 8 bytes in one of
// the system's (stdcall, cdecl, safecall, winapi), which take one of up to 8 bytes as a copy. Nothing else: a const integer,
// real, Currency, Comp, pointer, object, string, dynamic array, interface or plain procedural value is a copy, and a const
// string or interface is not counted, as Delphi does not count it. The routine's function takes such a parameter by
// reference (HNIR's ByRef, read-only to the binder but for [Ref] alone), its procedural types' delegates and its interfaces'
// methods too, so that one rule decides each; a call gives it the argument's place where the argument is a place of the
// parameter's own type (a variable, a field, an element, P^, a typed constant, a typecast of a variable seen as a type of its
// size), and a temporary holding the value otherwise (a function's result, a constant, an expression, a value of another
// type converted), as dcc64 gives a temporary's address; a short string variable of any length given to a const ShortString
// is itself (TO-DO-PAS "Native Pascal: A string[N] Given to a const ShortString"), so that the routine copies such a
// parameter's whole value by its length, never past a shorter variable (HoldsShorter). The thunks of routines' addresses and the adapters of code
// pointers (Lowerer.RoutineAddresses.cs, Lowerer.NativeDelegates.cs) and external routines (Lowerer.Declarations.cs) pass
// its address, NativeParameter's rule, so that native code reads and writes the caller's variable. A nested routine that
// uses such a parameter of the routine around it reaches the caller's variable (its frame holds the address); an anonymous
// method that captures one holds a copy made when the routine starts, as Delphi's does (Lowerer.Closures.cs).
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// The parameters that the functions lowered take by reference although they are neither var nor out (PassedByReference),
    /// by the symbols their bodies use: an implementation's heading's own, an anonymous method's.
    /// </summary>
    readonly HashSet<ParameterSymbol> referencedParameters = [];

    /// <summary>
    /// Whether a parameter that is neither var nor out is the caller's variable, passed by reference, as dcc64 37.0 passes it:
    /// one declared [Ref]; a const Variant, method pointer or ShortString; a const record, static array or set of a size
    /// other than 0, 1, 2 and 4 bytes in Delphi's own conventions, and a custom managed record or a record or static array
    /// holding one of any size but 0 (IsManaged; TO-DO-PAS "Native Pascal: A Small Custom Managed Record Given to a const
    /// Parameter by Reference, as dcc64"), of more than 8 bytes in the system's (stdcall, cdecl). Its routine's
    /// declaration (or its procedural type's) decides the convention, so the parameter is the declaration's, not an
    /// implementation heading's (referencedParameters has those). A value parameter that an inline routine whose every call
    /// dcc64 expands writes is the caller's hidden local (Lowerer.InlineCalls.cs' ExpandedByReference). A template's const
    /// parameter of a type parameter of values, and its instance's, and a generic procedural type's const parameter of its
    /// type parameter, is passed in place where in memory, which the platform's pass resolves by the instance's type
    /// (Lowerer.Templates.cs' InPlaceParameter), not by reference here. A generic record's method's template's const parameter of
    /// the record's own type, and its instance's, is by reference (Lowerer.RecordTemplates.cs' OwnConstByReference).
    /// </summary>
    bool PassedByReference(ParameterSymbol parameter) =>
        !InPlaceParameter(parameter) && (PassedByReferenceAsDeclared(parameter) || OwnConstByReference(parameter));

    /// <summary>
    /// Whether a parameter that is neither var nor out is the caller's variable as dcc64 37.0 passes it (PassedByReference),
    /// one passed in place where in memory too: how a routine of the frontend's own takes it, which an interface's method, a
    /// routine given to a generic procedural type (Lowerer.Procedural.cs' InPlaceAdapted) and native code pass as dcc64 does.
    /// </summary>
    bool PassedByReferenceAsDeclared(ParameterSymbol parameter)
    {
        if (parameter.Type is not { } declared || parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || IsOpenArray(declared)) return false;
        if (IsRefParameter(parameter) || ExpandedByReference(parameter)) return true;
        if (parameter.Modifier is not (ParameterModifier.Const or ParameterModifier.ConstRef)) return false;
        return ConstByReference(Substitute(declared) ?? declared, SystemConvention(parameter.Container));
    }

    /// <summary>
    /// Whether dcc64 37.0 passes a const parameter of a type, not declared [Ref], as the caller's variable (PassedByReferenceAsDeclared):
    /// a Variant, a method pointer, a ShortString, a record, a static array or a set of another size than 0, 1, 2 and 4 bytes in
    /// Delphi's own conventions, or a managed one of any size but 0, of more than 8 bytes in the system's (systemConvention).
    /// </summary>
    bool ConstByReference(TypeSymbol type, bool systemConvention)
    {
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.Variant => true,
            TypeKind.Procedural => root.IsMethodPointer,
            TypeKind.String => root.MaxLength is 255,
            TypeKind.Record or TypeKind.Array or TypeKind.Set => type.Size is { } size
                && (systemConvention ? size > 8 : size is not (0 or 1 or 2 or 4) || size > 0 && IsManaged(type)),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a routine, or a procedural type's signature, is declared stdcall, cdecl, safecall or winapi, the system's
    /// convention rather than Delphi's own: its last calling convention, a method pointer type's before of object among them
    /// (procedure(X: Integer) cdecl of object), as the binder takes it (Binder.InterfaceImplementations.cs'
    /// DeclaredConvention).
    /// </summary>
    static bool SystemConvention(Symbol? routine)
    {
        IEnumerable<RoutineDirectiveSyntax> directives;
        if (routine is RoutineSymbol { Declaration: RoutineDeclarationSyntax declaration }) directives = declaration.Directives;
        else if (routine is RoutineSymbol { Declaration: ProceduralTypeSyntax procedural }) directives = procedural.Conventions.Concat(procedural.Directives);
        else return false;
        bool system = false;
        foreach (var directive in directives)
            switch (directive.Keyword.Text.ToLowerInvariant())
            {
                case "stdcall" or "cdecl" or "safecall" or "winapi":
                    system = true;
                    break;
                case "register" or "pascal":
                    system = false;
                    break;
            }
        return system;
    }

    /// <summary>
    /// The argument of a parameter passed by reference that is neither var nor out (PassedByReference): the argument's place
    /// where it is a place of the parameter's own type, the caller's variable, as dcc64 37.0 passes it, and a short string
    /// variable of any length given to a const ShortString, seen as one (IsShorterPlace); else a temporary holding its value
    /// converted to the parameter's type, a value converted to a Variant kept until the routine's end where its release runs
    /// code (Lowerer.DiscardedResults.cs' KeptVariant). A value parameter an expanded inline routine writes is always given a
    /// hidden local of the caller's, a place's copy too (Lowerer.InlineCalls.cs' ExpandedReference, ExpandedArgument).
    /// </summary>
    Expr ReferenceArgument(ParameterSymbol parameter, ExpressionSyntax argument)
    {
        if (ExpandedByReference(parameter) || ExpandedArgument(parameter, argument)) return ExpandedReference(parameter, argument);
        var type = Lower(parameter.Type, argument);
        // A Variant given to a const OleVariant: a temporary of OLE's kinds (_VarToOle), as dcc64 37.0 passes it.
        if (IsReferencePlace(argument, type) && !(IsOleVariant(parameter.Type) && !IsOleVariant(TypeOf(argument)))) return Place(argument);
        if (IsShorterPlace(argument, parameter.Type)) return new Deref(new H.Convert(new H.AddressOf(Place(argument)), new PointerType(type)));
        return ReferenceTo(KeptVariant(LowerAssigned(argument, parameter.Type), parameter.Type, argument), type);
    }

    /// <summary>Whether an argument given to a parameter passed by reference is given as its place: a place of the parameter's HNIR type.</summary>
    bool IsReferencePlace(ExpressionSyntax argument, HType type) =>
        IsPlace(argument) && (argument is not (IdentifierNameSyntax or MemberAccessExpressionSyntax) || UncountedTarget(argument) is null)
        && TypeOf(argument) is { } given && Lower(given, argument) == type;

    /// <summary>
    /// Whether an argument is a short string variable (a string[N], a field, an element) given to a ShortString passed by
    /// reference: the caller's variable whatever its length, as dcc64 37.0 passes it, where the routine reads only its length
    /// and characters (HoldsShorter).
    /// </summary>
    bool IsShorterPlace(ExpressionSyntax argument, TypeSymbol? parameterType) =>
        parameterType is not null && TypeRelations.Root(parameterType) is { TypeKind: TypeKind.String, MaxLength: 255 }
        && IsPlace(argument) && TextOf(TypeOf(argument)) == Text.Short;

    /// <summary>
    /// Whether a routine's parameter may be a shorter short string variable than its type, a ShortString passed by reference
    /// (IsShorterPlace) or an open string (Lowerer.OpenStrings.cs): its whole value is then copied by the System unit's
    /// _SStrAssign, its length and characters, never past the variable (ToShort, an anonymous method's frame).
    /// </summary>
    bool HoldsShorter(Symbol? symbol) =>
        symbol is ParameterSymbol { Type: { } type } parameter && (referencedParameters.Contains(parameter) || IsOpenString(parameter))
        && TypeRelations.Root(type) is { TypeKind: TypeKind.String, MaxLength: 255 };

    /// <summary>
    /// A value the lowering gives a parameter passed by reference: itself where it is a place (a temporary's among them), else
    /// a temporary holding it.
    /// </summary>
    Expr ReferenceTo(Expr value, HType type)
    {
        if (IsHnirPlace(value) || value is Sequence { Value: var last } && IsHnirPlace(last)) return value;
        var copy = new LocalRef(Temporary("ref", type));
        return new Sequence([new Assign(copy, value)], copy);
    }

    /// <summary>
    /// The arguments a call the lowering makes of a routine's function gives: each that a parameter passed by reference takes
    /// as a place or a temporary (ReferenceTo); an open array's two as they are.
    /// </summary>
    Expr[] ReferencesFor(RoutineSymbol routine, Expr[] arguments)
    {
        int index = 0;
        foreach (var parameter in routine.Parameters)
        {
            if (index >= arguments.Length) break;
            if (PassedByReference(parameter)) arguments[index] = ReferenceTo(arguments[index], Lower(parameter.Type, null));
            index += IsOpenArray(parameter.Type) || IsOpenString(parameter) ? 2 : 1;
        }
        return arguments;
    }
}
