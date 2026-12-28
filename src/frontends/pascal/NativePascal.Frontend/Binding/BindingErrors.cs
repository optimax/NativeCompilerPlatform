// The binder's diagnostics (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): DCC's identifiers and words where Delphi
// reports the same error, so that Delphi's users know them, as Aster's are (NativePascal.Parser\Diagnostics.cs).
using NativePascal.Aster;
using NativePascal.Aster.Text;

namespace NativePascal.Frontend.Binding;

internal static class BindingErrors
{
    static AsterDiagnostic Error(string id, string message, SourceText source, TextSpan span) =>
        new(id, DiagnosticSeverity.Error, message, source, span);

    static AsterDiagnostic Fatal(string id, string message, SourceText source, TextSpan span) =>
        new(id, DiagnosticSeverity.Fatal, message, source, span);

    static AsterDiagnostic Hint(string id, string message, SourceText source, TextSpan span) =>
        new(id, DiagnosticSeverity.Hint, message, source, span);

    /// <summary>H2243, Initialize or Finalize named without parentheses, given nothing to initialize (TO-DO-PAS "Native Pascal: System Procedures Named Without Their Parentheses"), or of a value whose type needs neither (Binder.HintNoInitialize).</summary>
    public static AsterDiagnostic NeedsNoInitialize(SourceText source, TextSpan span) =>
        Hint("H2243", "Expression needs no Initialize/Finalize", source, span);

    /// <summary>H2244, Initialize or Finalize of a pointer or nil, which needs neither (Binder.HintNoInitialize), as dcc64 37.0 hints it.</summary>
    public static AsterDiagnostic PointerNeedsNoInitialize(SourceText source, TextSpan span) =>
        Hint("H2244", "Pointer expression needs no Initialize/Finalize - need ^ operator?", source, span);

    /// <summary>H2135, a for loop whose constant bounds it runs zero times between, or a while loop whose condition is the constant False (Binder.HintZeroTimes, HintZeroTimeWhiles), as dcc64 37.0 hints it.</summary>
    public static AsterDiagnostic LoopExecutesZeroTimes(SourceText source, TextSpan span) =>
        Hint("H2135", "FOR or WHILE loop executes zero times - deleted", source, span);

    /// <summary>H2077, a value given to a variable that nothing reads (ValueFlow; TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64").</summary>
    public static AsterDiagnostic ValueNeverUsed(SourceText source, TextSpan span, string name) =>
        Hint("H2077", $"Value assigned to '{name}' never used", source, span);

    /// <summary>H2164, a variable declared and never used (ValueFlow; DCC: "Variable '%s' is declared but never used in '%s'").</summary>
    public static AsterDiagnostic VariableNeverUsed(SourceText source, TextSpan span, string name, string routine) =>
        Hint("H2164", $"Variable '{name}' is declared but never used in '{routine}'", source, span);

    /// <summary>W1036, a variable read where it may not have been given a value (ValueFlow; TO-DO-PAS "Native Pascal: W1036 for a Variable That Might Not Have Been Initialized").</summary>
    public static AsterDiagnostic MightNotBeInitialized(SourceText source, TextSpan span, string name) =>
        new("W1036", DiagnosticSeverity.Warning, $"Variable '{name}' might not have been initialized", source, span);

    /// <summary>W1037, a for loop's variable read after its loop ended (ValueFlow; DCC: "FOR-Loop variable '%s' may be undefined after loop").</summary>
    public static AsterDiagnostic LoopVariableUndefined(SourceText source, TextSpan span, string name) =>
        new("W1037", DiagnosticSeverity.Warning, $"FOR-Loop variable '{name}' may be undefined after loop", source, span);

    /// <summary>E2003, a name that no scope declares (DCC: "Undeclared identifier: 'X'").</summary>
    public static AsterDiagnostic UndeclaredIdentifier(SourceText source, TextSpan span, string name) =>
        AsterErrors.UndeclaredIdentifier(source, span, name);

    /// <summary>E2004, a name declared twice in one scope, or a unit named twice in uses clauses.</summary>
    public static AsterDiagnostic IdentifierRedeclared(SourceText source, TextSpan span, string name) =>
        Error("E2004", $"Identifier redeclared: '{name}'", source, span);

    /// <summary>E2361, a private or strict private member used where it is not visible (TO-DO-PAS "Native Pascal: Classes").</summary>
    public static AsterDiagnostic CannotAccessPrivate(SourceText source, TextSpan span, string type, string member) =>
        Error("E2361", $"Cannot access private symbol {type}.{member}", source, span);

    /// <summary>E2362, a protected or strict protected member used where it is not visible (TO-DO-PAS "Native Pascal: Classes").</summary>
    public static AsterDiagnostic CannotAccessProtected(SourceText source, TextSpan span, string type, string member) =>
        Error("E2362", $"Cannot access protected symbol {type}.{member}", source, span);

    /// <summary>
    /// E2291, a method of an interface a class lists that no method of the class implements, one of another calling convention
    /// included (TO-DO-PAS "Native Pascal: E2291 for an Implementation of Another Calling Convention").
    /// </summary>
    public static AsterDiagnostic MissingInterfaceMethod(SourceText source, TextSpan span, string method) =>
        Error("E2291", $"Missing implementation of interface method {method}", source, span);

    /// <summary>
    /// E2211, a method resolution clause whose word, procedure or function, is not the interface method's kind (procedure
    /// IInterface.QueryInterface = Q; Binder.InterfaceImplementations.cs, CheckResolutionClauses).
    /// </summary>
    public static AsterDiagnostic DiffersFromInterface(SourceText source, TextSpan span, string method, string @interface) =>
        Error("E2211", $"Declaration of '{method}' differs from declaration in interface '{@interface}'", source, span);

    /// <summary>E2510, a constraint that is neither an interface nor a class a type can derive from: TObject, a sealed class, a record, an ordinal type (Binder.BindConstraints).</summary>
    public static AsterDiagnostic InvalidConstraint(SourceText source, TextSpan span, string type) =>
        Error("E2510", $"Type '{type}' is not a valid constraint", source, span);

    /// <summary>E2511, a type argument that is no class for a parameter constrained to <c>class</c> (TO-DO-PAS "Native Pascal: Generics").</summary>
    public static AsterDiagnostic MustBeClassType(SourceText source, TextSpan span, string parameter) =>
        Error("E2511", $"Type parameter '{parameter}' must be a class type", source, span);

    /// <summary>E2512, a type argument that is no value type for a parameter constrained to <c>record</c>.</summary>
    public static AsterDiagnostic MustBeValueType(SourceText source, TextSpan span, string parameter) =>
        Error("E2512", $"Type parameter '{parameter}' must be a non-nullable value type", source, span);

    /// <summary>E2513, a type argument without a public parameterless Create for a parameter constrained to <c>constructor</c>.</summary>
    public static AsterDiagnostic MustHaveConstructor(SourceText source, TextSpan span, string parameter) =>
        Error("E2513", $"Type parameter '{parameter}' must have one public parameterless constructor named Create", source, span);

    /// <summary>E2514, a type argument that does not implement a parameter's interface constraint.</summary>
    public static AsterDiagnostic MustSupportInterface(SourceText source, TextSpan span, string parameter, string interfaceName) =>
        Error("E2514", $"Type parameter '{parameter}' must support interface '{interfaceName}'", source, span);

    /// <summary>E2515, a type argument that is not a parameter's class constraint or a descendant of it.</summary>
    public static AsterDiagnostic NotCompatibleWithConstraint(SourceText source, TextSpan span, string parameter, string type) =>
        Error("E2515", $"Type parameter '{parameter}' is not compatible with type '{type}'", source, span);

    /// <summary>E2531, a generic routine's call whose bracketed list gives a type parameter no type, an empty one (Binder.ListTypeArgument; TO-DO-PAS "Native Pascal: A Type Parameter Inferred From a Bracketed List").</summary>
    public static AsterDiagnostic ExplicitTypeArgumentsRequired(SourceText source, TextSpan span, string method) =>
        Error("E2531", $"Method '{method}' requires explicit type argument(s)", source, span);

    /// <summary>E2532, a generic routine's call whose bracketed list's elements give a type parameter different types (Binder.ListTypeArgument).</summary>
    public static AsterDiagnostic DifferentTypeArguments(SourceText source, TextSpan span, string method) =>
        Error("E2532", $"Couldn't infer generic type argument from different argument types for method '{method}'", source, span);

    /// <summary>E2568, a constructor called on a type parameter without the constructor constraint (T.Create of T: class; TO-DO-PAS "Native Pascal: T.Create of a Type Parameter With the constructor Constraint Given Integer").</summary>
    public static AsterDiagnostic NewInstanceWithoutConstructor(SourceText source, TextSpan span) =>
        Error("E2568", "Can't create new instance without CONSTRUCTOR constraint in type parameter declaration", source, span);

    /// <summary>E2007, a name reported undeclared before (E2003) where a type should be, as dcc64 37.0 reports it (Binder.cs, "Names no scope declares"); a unit's finalization there too (Binder.ReportFinalizationAsType).</summary>
    public static AsterDiagnostic ConstantOrTypeExpected(SourceText source, TextSpan span) =>
        Error("E2007", "Constant or type identifier expected", source, span);

    /// <summary>E2622, a unit's finalization as an inline variable's type, as dcc64 37.0 reports it (Binder.ReportFinalizationAsType).</summary>
    public static AsterDiagnostic TypeIdentifierExpected(SourceText source, TextSpan span) =>
        Error("E2622", "Type identifier expected", source, span);

    /// <summary>E2005, a name where a type should be that is not a type's.</summary>
    public static AsterDiagnostic NotATypeIdentifier(SourceText source, TextSpan span, string name) =>
        Error("E2005", $"'{name}' is not a type identifier", source, span);

    /// <summary>E2018, a with statement's object, or a method's type, that is no record, object or class (a procedure's call's too).</summary>
    public static AsterDiagnostic RecordObjectOrClassRequired(SourceText source, TextSpan span) =>
        Error("E2018", "Record, object or class type required", source, span);

    /// <summary>E2021, <c>class of</c> a type that is no class (TO-DO-PAS "Native Pascal: A Class Reference of a Descendant's Class Reference Type"), or raise's value that is no object.</summary>
    public static AsterDiagnostic ClassTypeRequired(SourceText source, TextSpan span) =>
        Error("E2021", "Class type required", source, span);

    /// <summary>E2074, a label a goto names that no statement sets, at its declaration (Binder.ReportLabelsNotSet), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic LabelNotSet(SourceText source, TextSpan span, string name) =>
        Error("E2074", $"Label declared and referenced, but not set: '{name}'", source, span);

    /// <summary>E2205, a type after a class's first in its heritage, or an interface's parent, that is no interface (Binder.BindHeritage), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InterfaceTypeRequired(SourceText source, TextSpan span) =>
        Error("E2205", "Interface type required", source, span);

    /// <summary>E2208, an interface a class's heritage names again (Binder.BindHeritage), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InterfaceAlreadyImplemented(SourceText source, TextSpan span, string interfaceName, string className) =>
        Error("E2208", $"Interface '{interfaceName}' already implemented by '{className}'", source, span);

    /// <summary>
    /// NP0009, a warning of Native Pascal's own: a COM interface a class lists that an ancestor lists already (Binder's
    /// WarnComListedAgain), which shares the ancestor's pointer where Delphi gives the class one of its own (TO-DO-PAS "Native
    /// Pascal: A Warning Where a Class Lists Again an Interface Its Ancestor Implements").
    /// </summary>
    public static AsterDiagnostic ComInterfaceListedAgain(SourceText source, TextSpan span, string interfaceName, string ancestor, string className) =>
        new("NP0009", DiagnosticSeverity.Warning, $"Interface '{interfaceName}' already implemented by '{ancestor}': '{className}' shares its COM pointer"
            + ", where Delphi gives it one of its own", source, span);

    /// <summary>NP0010, mixing partial and non-partial unit headers for the same unit name.</summary>
    public static AsterDiagnostic PartialUnitMismatch(SourceText source, TextSpan span, string name) =>
        Error("NP0010", $"Unit '{name}' mixes 'partial unit' and non-partial 'unit' declarations", source, span);

    /// <summary>NP0010, mixing partial and non-partial class declarations for the same type name.</summary>
    public static AsterDiagnostic PartialClassMismatch(SourceText source, TextSpan span, string name) =>
        Error("NP0010", $"Type '{name}' has both 'partial' and non-partial class declarations", source, span);

    /// <summary>NP0011, conflicting explicit base classes across parts of a partial class.</summary>
    public static AsterDiagnostic PartialBaseConflict(SourceText source, TextSpan span, string name, string firstBase, string secondBase) =>
        Error("NP0011", $"Partial class '{name}' specifies conflicting base classes '{firstBase}' and '{secondBase}'", source, span);

    /// <summary>NP0012, combining sealed and abstract across parts of a partial class.</summary>
    public static AsterDiagnostic PartialSealedAbstract(SourceText source, TextSpan span, string name) =>
        Error("NP0012", $"Partial class '{name}' cannot be both 'sealed' and 'abstract'", source, span);

    /// <summary>NP0013, mismatched generic type parameters or constraints across parts of a partial class.</summary>
    public static AsterDiagnostic PartialGenericMismatch(SourceText source, TextSpan span, string name, string detail) =>
        Error("NP0013", $"Partial class '{name}' has mismatched generic parameters or constraints: {detail}", source, span);

    /// <summary>NP0014, invalid partial method declaration, implementation, or unimplemented address-of use.</summary>
    public static AsterDiagnostic InvalidPartialMethod(SourceText source, TextSpan span, string name, string detail) =>
        Error("NP0014", $"Invalid partial method '{name}': {detail}", source, span);

    /// <summary>E2023, a function declared the first time without its result type.</summary>
    public static AsterDiagnostic FunctionNeedsResultType(SourceText source, TextSpan span) =>
        Error("E2023", "Function needs result type", source, span);

    /// <summary>E2025, Exit's value where no function's result takes it: in a procedure, a constructor or a destructor, and in a program's main block; a procedure's, a constructor's, a destructor's or a procedural type's result type (Binder.ReportProcedureResult).</summary>
    public static AsterDiagnostic ProcedureCannotHaveResult(SourceText source, TextSpan span) =>
        Error("E2025", "Procedure cannot have a result type", source, span);

    /// <summary>E2037, a routine's implementation whose heading is not its declaration's.</summary>
    public static AsterDiagnostic DeclarationDiffers(SourceText source, TextSpan span, string name) =>
        Error("E2037", $"Declaration of '{name}' differs from previous declaration", source, span);

    /// <summary>E2059, a class, an object type, an interface or a helper a routine declares (TO-DO-PAS "Native Pascal: E2059 for a Local Class").</summary>
    public static AsterDiagnostic LocalClassType(SourceText source, TextSpan span) =>
        Error("E2059", "Local class, interface or object types not allowed", source, span);

    /// <summary>E2433, a method of a local record or a record of no name (Binder.ReportRestrictedMember).</summary>
    public static AsterDiagnostic LocalRecordMethod(SourceText source, TextSpan span) =>
        Error("E2433", "Method declarations not allowed in anonymous record or local record type", source, span);

    /// <summary>E2434, a property of a local record or a record of no name (Binder.ReportRestrictedMember).</summary>
    public static AsterDiagnostic LocalRecordProperty(SourceText source, TextSpan span) =>
        Error("E2434", "Property declarations not allowed in anonymous record or local record type", source, span);

    /// <summary>E2435, a class method, class var or class property of a local record or a record of no name (Binder.ReportRestrictedMember).</summary>
    public static AsterDiagnostic LocalRecordClassMember(SourceText source, TextSpan span) =>
        Error("E2435", "Class member declarations not allowed in anonymous record or local record type", source, span);

    /// <summary>E2436, a type section of a local record or a record of no name (Binder.ReportRestrictedMember).</summary>
    public static AsterDiagnostic LocalRecordType(SourceText source, TextSpan span) =>
        Error("E2436", "Type declarations not allowed in anonymous record or local record type", source, span);

    /// <summary>E2437, a constant section of a local record or a record of no name (Binder.ReportRestrictedMember).</summary>
    public static AsterDiagnostic LocalRecordConstant(SourceText source, TextSpan span) =>
        Error("E2437", "Constant declarations not allowed in anonymous record or local record type", source, span);

    /// <summary>E2058, a class, an object type, an interface or a dispinterface of no name of its own, a variable's or a field's type (Binder.ResolveType).</summary>
    public static AsterDiagnostic ClassOutsideTypeSection(SourceText source, TextSpan span) =>
        Error("E2058", "Class, interface and object types only allowed in type section", source, span);

    /// <summary>E2594, a generic type a routine declares (TO-DO-PAS "Native Pascal: E2059 for a Local Class").</summary>
    public static AsterDiagnostic LocalGenericType(SourceText source, TextSpan span) =>
        Error("E2594", "Parameterized type can not be declared in procedure local scope", source, span);

    /// <summary>E2065, a routine declared forward, in the interface or in a class and never implemented.</summary>
    public static AsterDiagnostic UnsatisfiedForward(SourceText source, TextSpan span, string name) =>
        Error("E2065", $"Unsatisfied forward or external declaration: '{name}'", source, span);

    /// <summary>E2086, a class or interface declared forward that its type section does not complete.</summary>
    public static AsterDiagnostic TypeNotCompletelyDefined(SourceText source, TextSpan span, string name) =>
        Error("E2086", $"Type '{name}' is not yet completely defined", source, span);

    /// <summary>E2136, an abstract method with an implementation.</summary>
    public static AsterDiagnostic AbstractMethodDefined(SourceText source, TextSpan span, string name) =>
        Error("E2136", $"No definition for abstract method '{name}' allowed", source, span);

    /// <summary>E2252, two overloads with the same parameters.</summary>
    public static AsterDiagnostic IdenticalParameters(SourceText source, TextSpan span, string name) =>
        Error("E2252", $"Method '{name}' with identical parameters already exists", source, span);

    /// <summary>E2254, a type's method declared after another of its name, without overload (a function's too); a routine outside types so after overloads of its name.</summary>
    public static AsterDiagnostic OverloadNotMarked(SourceText source, TextSpan span, string name) =>
        Error("E2254", $"Overloaded procedure '{name}' must be marked with the 'overload' directive", source, span);

    /// <summary>E2267, a type's method declared overload after another of its name declared without it; a routine outside types declared after the one routine of its name, which is not overload.</summary>
    public static AsterDiagnostic PreviousNotMarkedOverload(SourceText source, TextSpan span, string name) =>
        Error("E2267", $"Previous declaration of '{name}' was not marked with the 'overload' directive", source, span);

    /// <summary>E2301, two conversion operators (Implicit, Explicit) of a type with the same parameters and result.</summary>
    public static AsterDiagnostic IdenticalParametersAndResult(SourceText source, TextSpan span, string name) =>
        Error("E2301", $"Method '{name}' with identical parameters and result type already exists", source, span);

    /// <summary>E1038, a unit whose heading names it otherwise than the file it was found by.</summary>
    public static AsterDiagnostic UnitNameMismatch(SourceText source, TextSpan span, string name) =>
        Error("E1038", $"Unit identifier '{name}' does not match file name", source, span);

    // ----- Types and constant expressions (TO-DO-PAS "Native Pascal: Types and Constant Expressions") -----

    /// <summary>E1012, a constant outside the range of the type it is given to (a typed constant, a subrange, an enumeration's Succ).</summary>
    public static AsterDiagnostic ConstantViolatesSubrange(SourceText source, TextSpan span) =>
        Error("E1012", "Constant expression violates subrange bounds", source, span);

    /// <summary>E2056, a short string type's length that is an integer constant beyond 0 to 255 (string[300], string[-1]), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic ShortStringTooLong(SourceText source, TextSpan span) =>
        Error("E2056", "String literals may have at most 255 elements", source, span);

    /// <summary>E2013, a short string type's length that is a constant of another type than an integer one (string[1.5], string['a']), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic IntegerExpressionRequired(SourceText source, TextSpan span) =>
        Error("E2013", "Type of expression must be INTEGER", source, span);

    /// <summary>W1013, an integer constant of the value 0 given to a pointer type, which dcc64 37.0 takes as nil (Binder.ZeroToNil).</summary>
    public static AsterDiagnostic ZeroConvertedToNil(SourceText source, TextSpan span) =>
        new("W1013", DiagnosticSeverity.Warning, "Constant 0 converted to NIL", source, span);

    /// <summary>W1012, an integer subrange's own constant beyond its bounds given to it, Succ(High(TSS)), which dcc64 37.0 compiles as it is (TO-DO-PAS "Native Pascal: Succ and Pred Beyond a Type's Bounds as dcc64 Reports Them").</summary>
    public static AsterDiagnostic OwnConstantViolatesSubrange(SourceText source, TextSpan span) =>
        new("W1012", DiagnosticSeverity.Warning, "Constant expression violates subrange bounds", source, span);

    /// <summary>W1012, an integer constant beyond the bounds of its parameter's integer type, which dcc64 37.0 passes cut to the type's size, Random(10000000000) (TO-DO-PAS "Native Pascal: W1012 for an Integer Constant Beyond Every Overload's Range").</summary>
    public static AsterDiagnostic ArgumentViolatesSubrange(SourceText source, TextSpan span) =>
        new("W1012", DiagnosticSeverity.Warning, "Constant expression violates subrange bounds", source, span);

    /// <summary>W1012, an integer constant beyond the bounds of the integer type it is assigned to (an assignment's, Result's, Exit's, a typed constant's, an initialized variable's, a default parameter's, a for loop's bound), which dcc64 37.0 assigns cut to the type's size and sign, B := 300 (TO-DO-PAS "Native Pascal: W1012 for an Integer Constant Assigned Beyond Its Type").</summary>
    public static AsterDiagnostic AssignedViolatesSubrange(SourceText source, TextSpan span) =>
        new("W1012", DiagnosticSeverity.Warning, "Constant expression violates subrange bounds", source, span);

    /// <summary>W1012, a constant index outside a static array's bounds, which dcc64 37.0 compiles as it is (TO-DO-PAS "Native Pascal: W1012 for a Constant Index Outside an Array's Bounds").</summary>
    public static AsterDiagnostic ConstantIndexViolatesSubrange(SourceText source, TextSpan span) =>
        new("W1012", DiagnosticSeverity.Warning, "Constant expression violates subrange bounds", source, span);

    /// <summary>W1012, a set constructor's constant element beyond 0 to 255, which dcc64 37.0 warns of before its E1012, and alone for a high bound of 256, which it takes as 255 (TO-DO-PAS "Native Pascal: A for-in Set's Inline Variable and Its Elements Beyond 255").</summary>
    public static AsterDiagnostic SetElementViolatesSubrange(SourceText source, TextSpan span) =>
        new("W1012", DiagnosticSeverity.Warning, "Constant expression violates subrange bounds", source, span);

    /// <summary>E2573, Delphi 13's end align N with N other than 1, 2, 4, 8 or 16 (TO-DO-PAS "Native Pascal: An end align N Record's Field Capped by {$A}").</summary>
    public static AsterDiagnostic IllegalAlignValue(SourceText source, TextSpan span) =>
        Error("E2573", "Illegal value for the ALIGN directive (valid for one of 1, 2, 4, 8 or 16)", source, span);

    /// <summary>E2204, a string constant given to a TGUID that is not a GUID in braces (TO-DO-PAS "Native Pascal: GUID Constants from Strings").</summary>
    public static AsterDiagnostic ImproperGuidSyntax(SourceText source, TextSpan span) =>
        Error("E2204", "Improper GUID syntax", source, span);

    /// <summary>E2001, a type that must be ordinal and is not (a subrange's bounds, an array's index, a set's element).</summary>
    public static AsterDiagnostic OrdinalTypeRequired(SourceText source, TextSpan span) =>
        Error("E2001", "Ordinal type required", source, span);

    /// <summary>E2009, a routine given to a procedural type it does not fit, for the reason dcc64 37.0 gives ('Parameter lists differ').</summary>
    public static AsterDiagnostic IncompatibleProcedural(SourceText source, TextSpan span, string reason) =>
        Error("E2009", $"Incompatible types: '{reason}'", source, span);

    /// <summary>E2010, a value of a type where another, not compatible with it, is needed; the needed type first.</summary>
    public static AsterDiagnostic IncompatibleTypes(SourceText source, TextSpan span, string target, string value) =>
        Error("E2010", $"Incompatible types: '{target}' and '{value}'", source, span);

    /// <summary>W1058, a UTF-16 string, the left operand of + or a comparison, beside a value that is no string or character, after its E2010, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: E2010 for a String Beside a Record's Operator"); a UTF-16 character there that dcc64 converts to a short string, before its E2008 (Binder.CastWarnedBeside; TO-DO-PAS "Native Pascal: W1058 Before E2008 of a Char Compared With a Number"); a UTF-16 constant given to a byte string whose code page holds no byte for one of its characters, before W1062; an array of Char given to a byte string of another code page than UTF-8's (TO-DO-PAS "Native Pascal: Character Arrays Assigned to a String as dcc64"); UTF-16 text or a Variant that is no constant given to a byte string or a short string, assigned or passed (Binder.WarnStringArgument; TO-DO-PAS "Native Pascal: W1058 for a String or a Char That Is No Constant Given to an AnsiString or a ShortString").</summary>
    public static AsterDiagnostic ImplicitStringCastLoss(SourceText source, TextSpan span, string from, string to) =>
        new("W1058", DiagnosticSeverity.Warning, $"Implicit string cast with potential data loss from '{from}' to '{to}'", source, span);

    /// <summary>W1057, an array of characters given to a string of characters of the other size that loses nothing (an array of AnsiChar to a string or a WideString, an array of Char to a UTF8String), naming the array's element type and the string's, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: Character Arrays Assigned to a String as dcc64"); bytes that are no constant given to a string or a WideString, assigned or passed, Str's short string among them (Binder.WarnStringArgument; TO-DO-PAS "Native Pascal: W1057 for an Implicit String Cast").</summary>
    public static AsterDiagnostic ImplicitStringCast(SourceText source, TextSpan span, string from, string to) =>
        new("W1057", DiagnosticSeverity.Warning, $"Implicit string cast from '{from}' to '{to}'", source, span);

    /// <summary>W1014, a string constant longer than the short string type it is given to (string[N]), which dcc64 37.0 cuts to its length (TO-DO-PAS "Native Pascal: W1014 for a String Constant Cut to a Short String").</summary>
    public static AsterDiagnostic StringConstantTruncated(SourceText source, TextSpan span, int length) =>
        new("W1014", DiagnosticSeverity.Warning, $"String constant truncated to fit STRING[{length}]", source, span);

    /// <summary>E2066, at the name after a dot after a name no scope declares, where dcc64 37.0 ends the statement (TO-DO-PAS "Native Pascal: E2066, E2017 and E2014 After a Name Reported Undeclared").</summary>
    public static AsterDiagnostic MissingOperatorOrSemicolon(SourceText source, TextSpan span) =>
        Error("E2066", "Missing operator or semicolon", source, span);

    /// <summary>E2011, a subrange whose low bound is greater than its high bound.</summary>
    public static AsterDiagnostic LowBoundExceedsHighBound(SourceText source, TextSpan span) =>
        Error("E2011", "Low bound exceeds high bound", source, span);

    /// <summary>E2027, a variant part's label holding a value an earlier label of its variant part holds (TO-DO-PAS "Native Pascal: A Variant Part's Tags Checked as dcc64").</summary>
    public static AsterDiagnostic DuplicateTagValue(SourceText source, TextSpan span) =>
        Error("E2027", "Duplicate tag value", source, span);

    /// <summary>E2030, a case label holding a value an earlier label of its statement holds (TO-DO-PAS "Native Pascal: E2030 for Duplicate Case Labels").</summary>
    public static AsterDiagnostic DuplicateCaseLabel(SourceText source, TextSpan span) =>
        Error("E2030", "Duplicate case label", source, span);

    /// <summary>W1018, a case label outside the range of its selector's type, an enumeration's, a Boolean's or a subrange's of one or of a character type, which dcc64 37.0 compiles (TO-DO-PAS "Native Pascal: W1018 for an Enumeration's Case Label Outside Its Selector's Range").</summary>
    public static AsterDiagnostic CaseLabelOutsideRange(SourceText source, TextSpan span) =>
        new("W1018", DiagnosticSeverity.Warning, "Case label outside of range of case expression", source, span);

    /// <summary>W1061, a WideChar constant above #$FF given to an AnsiChar that Windows' ANSI code page holds no byte for, which dcc64 37.0 narrows to the byte that fits it best, A := #300 'I' (TO-DO-PAS "Native Pascal: Character Constants Beyond Their Type as dcc64 Reports Them").</summary>
    public static AsterDiagnostic NarrowedWideChar(SourceText source, TextSpan span, int code) =>
        new("W1061", DiagnosticSeverity.Warning, $"Narrowing given WideChar constant (#${code:X4}) to AnsiChar lost information", source, span);

    /// <summary>W1062, a UTF-16 constant given to a byte string or a short string, or beside one, of a character above #$FF that the string's code page holds no byte for (TO-DO-PAS "Native Pascal: W1058 and W1062 for a Wide Character Constant Given to an AnsiString or a ShortString").</summary>
    public static AsterDiagnostic NarrowedWideString(SourceText source, TextSpan span) =>
        new("W1062", DiagnosticSeverity.Warning, "Narrowing given wide string constant lost information", source, span);

    /// <summary>E2015, an operator on operands of a type it does not take.</summary>
    public static AsterDiagnostic OperatorNotApplicable(SourceText source, TextSpan span) =>
        Error("E2015", "Operator not applicable to this operand type", source, span);

    /// <summary>E2232, an interface asked for one without a GUID (Intf as INoGuid).</summary>
    public static AsterDiagnostic NoInterfaceIdentification(SourceText source, TextSpan span, string name) =>
        Error("E2232", $"Interface '{name}' has no interface identification", source, span);

    /// <summary>E2026, an expression where a constant's is needed (a constant's value, a bound, a case label) that is no constant's.</summary>
    public static AsterDiagnostic ConstantExpressionExpected(SourceText source, TextSpan span) =>
        Error("E2026", "Constant expression expected", source, span);

    /// <summary>E2028, a set type whose elements' ordinals are not all from 0 to 255.</summary>
    public static AsterDiagnostic SetTooLarge(SourceText source, TextSpan span) =>
        Error("E2028", "Sets may have at most 256 elements", source, span);

    /// <summary>
    /// E2071, a value given to a file (a typed constant's, an initialized variable's, a record constant's field's, an array
    /// constant's element's; TO-DO-PAS "Native Pascal: A Typed Constant of a File Type Refused as dcc64").
    /// </summary>
    public static AsterDiagnostic TypeCannotBeInitialized(SourceText source, TextSpan span) =>
        Error("E2071", "This type cannot be initialized", source, span);

    /// <summary>E2072, a typed constant's array with more or fewer elements than its type's.</summary>
    public static AsterDiagnostic ElementCountDiffers(SourceText source, TextSpan span, long count, long declared) =>
        Error("E2072", $"Number of elements ({count}) differs from declaration ({declared})", source, span);

    /// <summary>E2098, a constant divided by zero.</summary>
    public static AsterDiagnostic DivisionByZero(SourceText source, TextSpan span) =>
        Error("E2098", "Division by zero", source, span);

    /// <summary>E2099, a constant's arithmetic or conversion beyond 64 bits (or a real's range).</summary>
    public static AsterDiagnostic Overflow(SourceText source, TextSpan span) =>
        Error("E2099", "Overflow in conversion or arithmetic operation", source, span);

    /// <summary>E2100, a static array of 2 GB or more.</summary>
    public static AsterDiagnostic DataTypeTooLarge(SourceText source, TextSpan span) =>
        Error("E2100", "Data type too large: exceeds 2 GB", source, span);

    /// <summary>W1050, a set of Char (WideChar) or of a subrange of it from #127 or below, which Delphi makes a set of AnsiChar, and a Char before in, in dcc64 37.0's words (TO-DO-PAS "Native Pascal: W1050 as dcc64 Gives It").</summary>
    public static AsterDiagnostic WideCharReducedInSet(SourceText source, TextSpan span) =>
        new("W1050", DiagnosticSeverity.Warning,
            "WideChar reduced to byte char in set expressions.  Consider using 'CharInSet' function in 'System.SysUtils' unit, or 'TCharHelper.IsInArray' function in 'System.Character' unit.",
            source, span);

    /// <summary>E2430, for-in over a type that is no array, set or string and has no GetEnumerator.</summary>
    public static AsterDiagnostic ForInCannotOperate(SourceText source, TextSpan span, string type) =>
        Error("E2430", $"for-in statement cannot operate on collection type '{type}'", source, span);

    /// <summary>E2431, for-in over a type whose GetEnumerator's enumerator has no MoveNext function or Current property.</summary>
    public static AsterDiagnostic ForInMissingMember(SourceText source, TextSpan span, string type, string enumerator, string member) =>
        Error("E2431", $"for-in statement cannot operate on collection type '{type}' because '{enumerator}' does not contain a member for '{member}', or it is inaccessible", source, span);

    /// <summary>E2537, Default of a value, not a type, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic DefaultExpectsType(SourceText source, TextSpan span) =>
        Error("E2537", "DEFAULT standard function expects a type identifier", source, span);

    /// <summary>E2133, TypeInfo of a value, not a type.</summary>
    public static AsterDiagnostic TypeInfoExpectsType(SourceText source, TextSpan span) =>
        Error("E2133", "TYPEINFO standard function expects a type identifier", source, span);

    /// <summary>E2134, TypeInfo of a type that has none: a file type, an enumeration whose values are given.</summary>
    public static AsterDiagnostic NoTypeInfo(SourceText source, TextSpan span, string type) =>
        Error("E2134", $"Type '{type}' has no type info", source, span);

    /// <summary>NP0003, a unit of Delphi's that Native Pascal does not give, and why; fatal, as F2613 is.</summary>
    public static AsterDiagnostic UnitNotGiven(SourceText source, TextSpan span, string name, string why) =>
        Fatal("NP0003", $"Unit '{name}' is not part of Native Pascal: {why}", source, span);

    /// <summary>W1025, a language feature dcc64 does not support there: an unknown custom attribute where {$WARN UNKNOWN_CUSTOM_ATTRIBUTE OFF} is in force.</summary>
    public static AsterDiagnostic UnsupportedFeature(SourceText source, TextSpan span, string feature) =>
        new("W1025", DiagnosticSeverity.Warning, $"Unsupported language feature: '{feature}'", source, span);

    /// <summary>W1074, an attribute whose name names no class descending from TCustomAttribute; the attribute is ignored.</summary>
    public static AsterDiagnostic UnknownCustomAttribute(SourceText source, TextSpan span) =>
        new("W1074", DiagnosticSeverity.Warning, "Unknown custom attribute", source, span);

    /// <summary>
    /// NP0007, a use of what Native Pascal cannot use of a C# library's view, naming the declaration and why, "yet" where a later
    /// item of the draft's section 8.11 brings it (Documents/architecture/pascal-csharp-across-draft.md, section 8.9; CSharpViews.cs);
    /// NP0004, not fatal, a name that two modules declare in one C# namespace named alone, naming them (the draft's section 8.3;
    /// TO-DO-PAS "Native Pascal: C#'s Namespaces as Units").
    /// </summary>
    public static AsterDiagnostic NotUsable(SourceText source, TextSpan span, NotUsable notUsable) =>
        Error(notUsable.Modules is null ? "NP0007" : "NP0004", notUsable.Message, source, span);

    /// <summary>NP0002, SizeOf of a type whose size Native Pascal does not decide (a file type).</summary>
    public static AsterDiagnostic SizeNotKnown(SourceText source, TextSpan span, string type) =>
        Error("NP0002", $"The size of '{type}' is not known to Native Pascal", source, span);

    // ----- Expressions, calls and statements (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions") -----

    /// <summary>E2008, an argument of a System routine of a type it does not take; a class reference compared with a value that is no reference, or ordered; a value a short string does not take (TO-DO-PAS "Native Pascal: Character Arrays Assigned to a String as dcc64").</summary>
    public static AsterDiagnostic IncompatibleTypesPlain(SourceText source, TextSpan span) =>
        Error("E2008", "Incompatible types", source, span);

    /// <summary>E2198, High of a long string's type (High(string), High(AnsiString)), whose strings have no highest index.</summary>
    public static AsterDiagnostic HighOfLongString(SourceText source, TextSpan span) =>
        Error("E2198", "High cannot be applied to a long string", source, span);

    /// <summary>E2012, a condition (if, while, until) that is no Boolean.</summary>
    public static AsterDiagnostic BooleanRequired(SourceText source, TextSpan span) =>
        Error("E2012", "Type of expression must be BOOLEAN", source, span);

    /// <summary>E2014, an expression where a statement must be, a function's call aside.</summary>
    public static AsterDiagnostic StatementExpected(SourceText source, TextSpan span, string type) =>
        Error("E2014", $"Statement expected, but expression of type '{type}' found", source, span);

    /// <summary>E2016, an index on a value that is no array, string, pointer or object with a default property.</summary>
    public static AsterDiagnostic ArrayTypeRequired(SourceText source, TextSpan span) =>
        Error("E2016", "Array type required", source, span);

    /// <summary>E2193, Slice anywhere but as an argument given to an open array parameter (Binder.Intrinsics.cs' BindSlice).</summary>
    public static AsterDiagnostic SliceOutsideOpenArray(SourceText source, TextSpan span) =>
        Error("E2193", "Slice standard function only allowed as open array argument", source, span);

    /// <summary>E2017, ^ on a value that is no pointer.</summary>
    public static AsterDiagnostic PointerTypeRequired(SourceText source, TextSpan span) =>
        Error("E2017", "Pointer type required", source, span);

    /// <summary>E2032, a for loop's variable of a type that is not ordinal.</summary>
    public static AsterDiagnostic ForVariableOrdinal(SourceText source, TextSpan span) =>
        Error("E2032", "For loop control variable must have ordinal type", source, span);

    /// <summary>W1019, a for or a for-in loop's variable that is a global of the loop's own unit or program, in a routine, an anonymous method or a finalization section (Binder.CheckLoopVariable).</summary>
    public static AsterDiagnostic ForVariableGlobal(SourceText source, TextSpan span) =>
        new("W1019", DiagnosticSeverity.Warning, "For loop control variable must be simple local variable", source, span);

    /// <summary>E1019, a for or a for-in loop's variable that is no simple local variable of the routine it is in, nor a global of its own unit (Binder.CheckLoopVariable).</summary>
    public static AsterDiagnostic ForVariableNotLocal(SourceText source, TextSpan span) =>
        Error("E1019", "For loop control variable must be simple local variable", source, span);

    /// <summary>E2150, an element of a bracketed list given to an array of const of a type it does not take: a record, an enumeration, a set or an array.</summary>
    public static AsterDiagnostic BadConstElement(SourceText source, TextSpan span) =>
        Error("E2150", "Bad argument type in variable type array constructor", source, span);

    /// <summary>E2002, a value parameter of a file type, as dcc64 37.0 reports it (Binder.BindParameters).</summary>
    public static AsterDiagnostic FileTypeNotAllowed(SourceText source, TextSpan span) =>
        Error("E2002", "File type not allowed here", source, span);

    /// <summary>E2024, a function's result of a file type, as dcc64 37.0 reports it (Binder.ResolveResultType).</summary>
    public static AsterDiagnostic InvalidResultType(SourceText source, TextSpan span) =>
        Error("E2024", "Invalid function result type", source, span);

    /// <summary>E2033, a var or out argument whose type is not its parameter's, where it has no type to name.</summary>
    public static AsterDiagnostic VarParameterTypes(SourceText source, TextSpan span) =>
        Error("E2033", "Types of actual and formal var parameters must be identical", source, span);

    /// <summary>
    /// E2033 naming the parameter's type and the argument's, as dcc64 37.0 reports a var or out argument of another type
    /// (Binder.ReportWrongArgument, TypeRelations.VarParameterName: 'Integer and Byte'), to a generic routine's parameter of a
    /// generic type's instance of its type parameters too (Binder.Inferred: 'TArray&lt;T&gt;' and 'TArray&lt;Integer&gt;').
    /// </summary>
    public static AsterDiagnostic VarParameterTypes(SourceText source, TextSpan span, string parameter, string argument) =>
        Error("E2033", $"Types of actual and formal var parameters must be identical: {parameter} and {argument}", source, span);

    /// <summary>E2034, a call with more arguments than its routine has parameters.</summary>
    public static AsterDiagnostic TooManyParameters(SourceText source, TextSpan span) =>
        Error("E2034", "Too many actual parameters", source, span);

    /// <summary>E2091, Ptr given a segment and an offset, as dcc64 37.0 reports Ptr(S, O) (TO-DO-PAS "Native Pascal: A System Routine's Extra Argument as dcc64 Reports It").</summary>
    public static AsterDiagnostic SegmentOffsetPairs(SourceText source, TextSpan span) =>
        Error("E2091", "Segment/Offset pairs not supported", source, span);

    /// <summary>E2035, a call without an argument for a parameter that has no default.</summary>
    public static AsterDiagnostic NotEnoughParameters(SourceText source, TextSpan span) =>
        Error("E2035", "Not enough actual parameters", source, span);

    /// <summary>E2036, @'s operand, a place a System routine writes, or Assigned's routine name, that is no variable.</summary>
    public static AsterDiagnostic VariableRequired(SourceText source, TextSpan span) =>
        Error("E2036", "Variable required", source, span);

    /// <summary>W1073, + - * div or mod of a UInt64 beside a signed operand, which dcc64 37.0 computes unsigned (TO-DO-PAS "Native Pascal: A UInt64 Beside a Signed Operand as dcc64").</summary>
    public static AsterDiagnostic SignedBesideUInt64(SourceText source, TextSpan span) =>
        new("W1073", DiagnosticSeverity.Warning, "Combining signed type and unsigned 64-bit type - treated as an unsigned type", source, span);

    /// <summary>W1021, a comparison of an integer value with a constant that is false over the value's range, B > 255, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: Warnings W1024 and W1021").</summary>
    public static AsterDiagnostic ComparisonAlwaysFalse(SourceText source, TextSpan span) =>
        new("W1021", DiagnosticSeverity.Warning, "Comparison always evaluates to False", source, span);

    /// <summary>W1022, a comparison of an integer value with a constant that is true over the value's range, B >= 0, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: Warnings W1024 and W1021").</summary>
    public static AsterDiagnostic ComparisonAlwaysTrue(SourceText source, TextSpan span) =>
        new("W1022", DiagnosticSeverity.Warning, "Comparison always evaluates to True", source, span);

    /// <summary>W1023, a comparison of an unsigned integer with one that may be negative, C > I, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: Warnings W1024 and W1021").</summary>
    public static AsterDiagnostic ComparingSignedAndUnsigned(SourceText source, TextSpan span) =>
        new("W1023", DiagnosticSeverity.Warning, "Comparing signed and unsigned types - widened both operands", source, span);

    /// <summary>W1024, an operation (+, -, *, div, mod, or, xor) of a Cardinal-sized operand and one that may be negative, an Int64, C + I, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: Warnings W1024 and W1021").</summary>
    public static AsterDiagnostic CombiningSignedAndUnsigned(SourceText source, TextSpan span) =>
        new("W1024", DiagnosticSeverity.Warning, "Combining signed and unsigned types - widened both operands", source, span);

    /// <summary>E2076, an instance method called through its type (TFoo.M0;, I := TFoo.F0, @(TRec.M)), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InstanceMethodThroughType(SourceText source, TextSpan span) =>
        Error("E2076", "This form of method call only allowed for class methods or constructor", source, span);

    /// <summary>E2096, an instance field named through its type (TFoo.X, TFooClass.X, SizeOf(TRec.X), inherited X in a class method), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2096 and E2233 for Instance Fields and Properties Named Through Their Class").</summary>
    public static AsterDiagnostic MethodIdentifierExpected(SourceText source, TextSpan span) =>
        Error("E2096", "Method identifier expected", source, span);

    /// <summary>E2168, a property's read or write specifier that names no field or method of its type or its ancestors (TO-DO-PAS "Native Pascal: E2168 for a Property Accessor That Is No Member").</summary>
    public static AsterDiagnostic FieldOrMethodExpected(SourceText source, TextSpan span) =>
        Error("E2168", "Field or method identifier expected", source, span);

    /// <summary>E2355, a class property's read or write specifier that names an instance field or method, or a class method that is not static (TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and E2467 for Property Accessors of the Wrong Shape").</summary>
    public static AsterDiagnostic ClassPropertyAccessor(SourceText source, TextSpan span) =>
        Error("E2355", "Class property accessor must be a class field or class static method", source, span);

    /// <summary>E2356, an instance property's read or write specifier that names a class var or a static class method (TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and E2467 for Property Accessors of the Wrong Shape").</summary>
    public static AsterDiagnostic InstancePropertyAccessor(SourceText source, TextSpan span) =>
        Error("E2356", "Property accessor must be an instance field or method", source, span);

    /// <summary>E2459, a property's read or write specifier naming a field of a class var (read CV.X), at the dot, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: The Parser Out of Step After E2356 and E2008 in a Property's Reader, as dcc64").</summary>
    public static AsterDiagnostic ClassAccessorFieldSelector(SourceText source, TextSpan span) =>
        Error("E2459", "Class property accessor must not have field selector", source, span);

    /// <summary>E2467, a property's read or write specifier naming a member of a field that is no record or old-style object (read FX.Y of an Integer FX; TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and E2467 for Property Accessors of the Wrong Shape"), and New's second argument given with a pointer to another type (New(P, I) of a PInteger P), as dcc64 37.0 reports them.</summary>
    public static AsterDiagnostic RecordOrObjectTypeRequired(SourceText source, TextSpan span) =>
        Error("E2467", "Record or object type required", source, span);

    /// <summary>E2562, a property's read or write specifier naming a member of a record field that is no field (read FR.GetX; TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and E2467 for Property Accessors of the Wrong Shape").</summary>
    public static AsterDiagnostic FieldIdentifierRequired(SourceText source, TextSpan span) =>
        Error("E2562", "Field identifier required", source, span);

    /// <summary>E2282, a property's write specifier naming a method whose value parameter is var or out (TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and E2467 for Property Accessors of the Wrong Shape").</summary>
    public static AsterDiagnostic PropertySetterVarParameter(SourceText source, TextSpan span) =>
        Error("E2282", "Property setters cannot take var parameters", source, span);

    /// <summary>E2229, a dispinterface declared without its GUID, a forward declaration aside (TO-DO-PAS "Native Pascal: E2229 for a Dispinterface Without Its GUID").</summary>
    public static AsterDiagnostic DispinterfaceWithoutGuid(SourceText source, TextSpan span) =>
        Error("E2229", "A dispinterface type requires an interface identification", source, span);

    /// <summary>E2228, a dispinterface declared with an ancestor, at its open parenthesis (TO-DO-PAS "Native Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64").</summary>
    public static AsterDiagnostic DispinterfaceAncestor(SourceText source, TextSpan span) =>
        Error("E2228", "A dispinterface type cannot have an ancestor interface", source, span);

    /// <summary>E2209, a field of an interface or a dispinterface, at its first name (TO-DO-PAS "Native Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64").</summary>
    public static AsterDiagnostic FieldInInterface(SourceText source, TextSpan span) =>
        Error("E2209", "Field declarations not allowed in interface type", source, span);

    /// <summary>H2219, each name of an interface's field at its unit's end, as dcc64 37.0 hints it (TO-DO-PAS "Native Pascal: Interface Method Directives Ranked, H2219 and E2228, as dcc64").</summary>
    public static AsterDiagnostic PrivateNeverUsed(SourceText source, TextSpan span, string name) =>
        Hint("H2219", $"Private symbol '{name}' declared but never used", source, span);

    /// <summary>E2518, a record's class operator that takes no parameter of the record's type (TO-DO-PAS "Native Pascal: E2518 for a Class Operator Without Its Record's Type"), in dcc64 37.0's words.</summary>
    public static AsterDiagnostic OperatorType(SourceText source, TextSpan span, string name, string record) =>
        Error("E2518", $"Operator '{name}' must take least one '{record}' type in parameters", source, span);

    /// <summary>E2521, a record's conversion operator whose parameter and result are not exactly one of them of the record's type (TO-DO-PAS "Native Pascal: E2518 for a Class Operator Without Its Record's Type").</summary>
    public static AsterDiagnostic ConversionOperatorType(SourceText source, TextSpan span, string name, string record) =>
        Error("E2521", $"Operator '{name}' must take one '{record}' type in parameter or result type", source, span);

    /// <summary>W1055, a class's published section where neither it nor an ancestor is of the {$M+} state (TO-DO-PAS "Native Pascal: W1055 and E2217 for a Published Section, as dcc64"), in dcc64 37.0's words.</summary>
    public static AsterDiagnostic TypeInfoAddedByPublished(SourceText source, TextSpan span, string type) =>
        new("W1055", DiagnosticSeverity.Warning, $"PUBLISHED caused RTTI ($M+) to be added to type '{type}'", source, span);

    /// <summary>E2217, a class's published field of a type that is no class or interface, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic PublishedFieldType(SourceText source, TextSpan span, string name) =>
        Error("E2217", $"Published field '{name}' not a class or interface type", source, span);

    /// <summary>E2186, a class's published property of the type Real48, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic PublishedRealProperty(SourceText source, TextSpan span, string name) =>
        Error("E2186", $"Published Real property '{name}' must be Single, Real, Double or Extended", source, span);

    /// <summary>E2187, a class's published property of a set of more than 4 bytes, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic PublishedSetSize(SourceText source, TextSpan span, string name) =>
        Error("E2187", $"Size of published set '{name}' is >4 bytes", source, span);

    /// <summary>E2188, a class's published property of a pointer, a static array, a plain procedural type or with parameters (POINTER, ARRAY, PROCEDURE), in dcc64 37.0's words.</summary>
    public static AsterDiagnostic PublishedPropertyKind(SourceText source, TextSpan span, string name, string kind) =>
        Error("E2188", $"Published property '{name}' cannot be of type {kind}", source, span);

    /// <summary>E2545, a class's published class property, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic PublishedClassProperty(SourceText source, TextSpan span, string name) =>
        Error("E2545", $"Cannot publish class property '{name}' - only instance properties can be published", source, span);

    /// <summary>E2616, a record's Assign operator of other than two parameters (TO-DO-PAS "Native Pascal: E2618 for an Assign Operator's Plain const Parameter, as dcc64"), in dcc64 37.0's words.</summary>
    public static AsterDiagnostic AssignOperatorParameters(SourceText source, TextSpan span) =>
        Error("E2616", "Assign operator only allowed in record type and takes two parameters", source, span);

    /// <summary>E2617, a record's Assign operator whose first parameter is not a var one of the record's type, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic AssignOperatorTarget(SourceText source, TextSpan span) =>
        Error("E2617", "First parameter of Assign operator must be a var parameter of the container type", source, span);

    /// <summary>E2618, a record's Assign operator whose second parameter is not a const [Ref] or var one of the record's type, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic AssignOperatorSource(SourceText source, TextSpan span) =>
        Error("E2618", "Second parameter of Assign operator must be a const[Ref] or var parameter of the container type", source, span);

    /// <summary>E2640, a record's Initialize operator of more than one parameter, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic InitializeOperatorParameters(SourceText source, TextSpan span) =>
        Error("E2640", "Initialize operator only allowed in record type and takes one out parameter", source, span);

    /// <summary>E2641, a record's Finalize operator of more than one parameter, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic FinalizeOperatorParameters(SourceText source, TextSpan span) =>
        Error("E2641", "Finalize operator only allowed in record type and takes one var parameter", source, span);

    /// <summary>E2644, a record's Initialize operator whose parameter is not an out one of the record's type, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic InitializeOperatorParameter(SourceText source, TextSpan span) =>
        Error("E2644", "The parameter of Initialize operator must be a out parameter of the container type", source, span);

    /// <summary>E2645, a record's Finalize operator whose parameter is not a var one of the record's type, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic FinalizeOperatorParameter(SourceText source, TextSpan span) =>
        Error("E2645", "The parameter of Finalize operator must be a var parameter of the container type", source, span);

    /// <summary>E2646, a record's second Initialize operator, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic MultipleInitializeOperators(SourceText source, TextSpan span, string record) =>
        Error("E2646", $"Multiple Initialize operator found in {record}", source, span);

    /// <summary>E2647, a record's second Finalize operator, in dcc64 37.0's words.</summary>
    public static AsterDiagnostic MultipleFinalizeOperators(SourceText source, TextSpan span, string record) =>
        Error("E2647", $"Multiple Finalize operator found in {record}", source, span);

    /// <summary>
    /// W1000 to W1003, a symbol declared deprecated (with its message), library, platform or experimental, named where its
    /// hint warns (TO-DO-PAS "Native Pascal: W1000 for a Deprecated Symbol"); W1006, W1004, W1005 and W1007 a unit's in a
    /// uses clause, whose message dcc64 37.0 does not give.
    /// </summary>
    public static AsterDiagnostic SymbolHint(SourceText source, TextSpan span, HintKinds hint, string name, string? message, bool unit)
    {
        var (id, text) = hint switch
        {
            HintKinds.Deprecated when unit => ("W1006", "is deprecated"),
            HintKinds.Deprecated => ("W1000", message is null ? "is deprecated" : $"is deprecated: '{message}'"),
            HintKinds.Library => (unit ? "W1004" : "W1001", "is specific to a library"),
            HintKinds.Platform => (unit ? "W1005" : "W1002", "is specific to a platform"),
            _ => (unit ? "W1007" : "W1003", "is experimental"),
        };
        return new(id, DiagnosticSeverity.Warning, $"{(unit ? "Unit" : "Symbol")} '{name}' {text}", source, span);
    }

    /// <summary>W1010, a class's method that hides a virtual method of an ancestor, at its name (TO-DO-PAS "Native Pascal: Hint Directives Read as dcc64 Reads Them: a Second deprecated, unsafe, After external, W1010").</summary>
    public static AsterDiagnostic HiddenVirtual(SourceText source, TextSpan span, string method, string type) =>
        new("W1010", DiagnosticSeverity.Warning, $"Method '{method}' hides virtual method of base type '{type}'", source, span);

    /// <summary>E2124, an instance field, or a method's value, named where no object is (X in a class method, C.X of a class reference, TOuter.X in a nested type's method), and a class property's instance field read or written so (TA.C1), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is", "Native Pascal: E2124 for a Class Property Whose Reader Is an Instance Field").</summary>
    public static AsterDiagnostic InstanceMemberInaccessible(SourceText source, TextSpan span, string name) =>
        Error("E2124", $"Instance member '{name}' inaccessible here", source, span);

    /// <summary>E2233, an instance property named where no object is (P in a class method, C.P, TFoo.P), as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2124 and E2233 for Instance Members Where No Object Is").</summary>
    public static AsterDiagnostic PropertyInaccessible(SourceText source, TextSpan span, string name) =>
        Error("E2233", $"Property '{name}' inaccessible here", source, span);

    /// <summary>E2671, a helper's or an interface's type before a member's name (THelp.M, IFoo.M), and a dot after a routine read for a constant's value (Binder.BindRoutineValues), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic HelperTypeQualifier(SourceText source, TextSpan span) =>
        Error("E2671", "Record, object, class type, or type helper required", source, span);

    /// <summary>E2197, a var or out argument that is no variable that may be written, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic ConstantObjectAsVar(SourceText source, TextSpan span) =>
        Error("E2197", "Constant object cannot be passed as var parameter", source, span);

    /// <summary>E2192, a constant given to an open array parameter, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array Parameter").</summary>
    public static AsterDiagnostic OpenArrayConstant(SourceText source, TextSpan span) =>
        Error("E2192", "Constants cannot be used as open array arguments", source, span);

    /// <summary>E2054, a Write or WriteLn argument of a type they do not write.</summary>
    public static AsterDiagnostic IllegalWriteType(SourceText source, TextSpan span) =>
        Error("E2054", "Illegal type in Write/Writeln statement", source, span);

    /// <summary>E2055, a Read or ReadLn argument of a text file of a type they do not read: an untyped parameter (TO-DO-PAS "Native Pascal: E2055 and E2008 for ReadLn and Str of an Untyped Parameter, as dcc64"), in dcc64 37.0's words.</summary>
    public static AsterDiagnostic IllegalReadType(SourceText source, TextSpan span) =>
        Error("E2055", "Illegal type in Read/Readln statement", source, span);

    /// <summary>E2064, an assignment to something that is no variable.</summary>
    public static AsterDiagnostic LeftSideCannotBeAssigned(SourceText source, TextSpan span) =>
        Error("E2064", "Left side cannot be assigned to", source, span);

    /// <summary>E2089, a typecast between types no typecast joins.</summary>
    public static AsterDiagnostic InvalidTypecast(SourceText source, TextSpan span) =>
        Error("E2089", "Invalid typecast", source, span);

    /// <summary>E2094, a nested routine's name given to a procedural type (TO-DO-PAS "Native Pascal: E2094 for a Nested Routine Given as a Procedural Value").</summary>
    public static AsterDiagnostic LocalRoutineAssigned(SourceText source, TextSpan span, string name) =>
        Error("E2094", $"Local procedure/function '{name}' assigned to procedure variable", source, span);

    /// <summary>
    /// E2127, a goto into or out of a try statement, a for-in statement whose enumerator is freed or finalized, or a block
    /// after an inline variable that needs finalization (TO-DO-PAS "Native Pascal: goto and Labels" and "Native Pascal: E2127
    /// for a goto Out of a Block With Inline Variables"), in dcc64 37.0's words.
    /// </summary>
    public static AsterDiagnostic GotoIntoOrOutOfTry(SourceText source, TextSpan span, string label) =>
        Error("E2127", "'GOTO " + label + "' leads into or out of TRY statement, FOR-IN statement whose enumerator has destructor, or a block containing local variable", source, span);

    /// <summary>E2097, Break or Continue outside a loop.</summary>
    public static AsterDiagnostic BreakOutsideLoop(SourceText source, TextSpan span) =>
        Error("E2097", "BREAK or CONTINUE outside of loop", source, span);

    /// <summary>E2078, Fail outside an old-style object type's constructor (a routine nested in one too), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic FailOutsideObjectConstructor(SourceText source, TextSpan span) =>
        Error("E2078", "Procedure FAIL only allowed in object constructor", source, span);

    /// <summary>E2129, an assignment to a property without a writer.</summary>
    public static AsterDiagnostic ReadOnlyProperty(SourceText source, TextSpan span) =>
        Error("E2129", "Cannot assign to a read-only property", source, span);

    /// <summary>E2130, a property without a reader read.</summary>
    public static AsterDiagnostic WriteOnlyProperty(SourceText source, TextSpan span) =>
        Error("E2130", "Cannot read a write-only property", source, span);

    /// <summary>E2132, default; after a property that is no array property, at default (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as dcc64").</summary>
    public static AsterDiagnostic DefaultPropertyNotArray(SourceText source, TextSpan span) =>
        Error("E2132", "Default property must be an array property", source, span);

    /// <summary>E2149, an object indexed whose class has no default array property.</summary>
    public static AsterDiagnostic NoDefaultProperty(SourceText source, TextSpan span) =>
        Error("E2149", "Class does not have a default property", source, span);

    /// <summary>E2157, a long string indexed by the constant 0, its first character being 1 (TO-DO-PAS "Native Pascal: E2010 for an Index of Another Type Into a Dynamic Array or a String").</summary>
    public static AsterDiagnostic ElementZeroInaccessible(SourceText source, TextSpan span) =>
        Error("E2157", "Element 0 inaccessible - use 'Length' or 'SetLength'", source, span);

    /// <summary>E2250, a call that no overload of its routine takes.</summary>
    public static AsterDiagnostic NoOverload(SourceText source, TextSpan span, string name) =>
        Error("E2250", $"There is no overloaded version of '{name}' that can be called with these arguments", source, span);

    /// <summary>
    /// E2237, a default value given to several parameters at once (A, B: Integer = 0), at the last one's name (TO-DO-PAS
    /// "Native Pascal: E2237 for Several Names With One Default").
    /// </summary>
    public static AsterDiagnostic DefaultForSeveral(SourceText source, TextSpan span, string name) =>
        Error("E2237", $"Parameter '{name}' not allowed here due to default value", source, span);

    /// <summary>
    /// E2239, a default value of a parameter Delphi passes by reference: a var or out one, or one declared [Ref] (TO-DO-PAS
    /// "Native Pascal: const [Ref] Parameters as the Caller's Variable").
    /// </summary>
    public static AsterDiagnostic DefaultByReference(SourceText source, TextSpan span, string name) =>
        Error("E2239", $"Default parameter '{name}' must be by-value or const", source, span);

    /// <summary>
    /// E2555, an anonymous method's use of a variable around it that it cannot capture: a var or out parameter, a const
    /// [Ref] one, or a function's Result (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers").
    /// </summary>
    public static AsterDiagnostic CannotCapture(SourceText source, TextSpan span, string name) =>
        Error("E2555", $"Cannot capture symbol '{name}'", source, span);

    /// <summary>E2196, two or more variables given one value: var A, B := V among statements, A, B: T = V in a var section (TO-DO-PAS "Native Pascal: E2196 for Inline Variables Initialized Together").</summary>
    public static AsterDiagnostic MultipleVariablesInitialized(SourceText source, TextSpan span) =>
        Error("E2196", "Cannot initialize multiple variables", source, span);

    /// <summary>E2088, what a variable is declared absolute over that is no variable's, a parameter's or a typed constant's name (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another Type or a Local").</summary>
    public static AsterDiagnostic VariableNameExpected(SourceText source, TextSpan span) =>
        Error("E2088", "Variable name expected", source, span);

    /// <summary>E2190, a thread variable declared absolute (TO-DO-PAS "Native Pascal: absolute Over a Variable of Another Type or a Local").</summary>
    public static AsterDiagnostic ThreadVariableAbsolute(SourceText source, TextSpan span) =>
        Error("E2190", "Thread local variables cannot be ABSOLUTE", source, span);

    /// <summary>E2195, a value given to a variable of a routine's var section (TO-DO-PAS "Native Pascal: E2196 for Inline Variables Initialized Together").</summary>
    public static AsterDiagnostic LocalVariableInitialized(SourceText source, TextSpan span) =>
        Error("E2195", "Cannot initialize local variables", source, span);

    /// <summary>E2194, a value given to a thread variable (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute Variables, as dcc64").</summary>
    public static AsterDiagnostic ThreadVariableInitialized(SourceText source, TextSpan span) =>
        Error("E2194", "Cannot initialize thread local variables", source, span);

    /// <summary>E2635, a typed constant of a custom managed record (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute Variables, as dcc64").</summary>
    public static AsterDiagnostic ManagedRecordConstant(SourceText source, TextSpan span) =>
        Error("E2635", "Declaring a managed record constant in const section is not allowed", source, span);

    /// <summary>E2632, a variable of a custom managed record given a value (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute Variables, as dcc64").</summary>
    public static AsterDiagnostic ManagedRecordInitialized(SourceText source, TextSpan span) =>
        Error("E2632", "Declaring a managed record with initial expression is not allowed", source, span);

    /// <summary>E2634, a variable of a custom managed record declared absolute (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute Variables, as dcc64").</summary>
    public static AsterDiagnostic ManagedRecordAbsolute(SourceText source, TextSpan span) =>
        Error("E2634", "Declaring a managed record with absolute directive is not allowed", source, span);

    /// <summary>E2653, a thread variable of a custom managed record (TO-DO-PAS "Native Pascal: E2635, E2632, E2653 and E2634 for a Custom Managed Record's Typed Constant, Initialized, Thread and Absolute Variables, as dcc64").</summary>
    public static AsterDiagnostic ManagedRecordThreadVariable(SourceText source, TextSpan span) =>
        Error("E2653", "Declaring a managed record threadvar is not allowed", source, span);

    /// <summary>E2081, an assignment to the variable of a for or a for-in loop around it, Inc and Dec of it too (TO-DO-PAS "Native Pascal: E2081 for an Assignment to a For-In Loop's Variable").</summary>
    public static AsterDiagnostic ForVariableAssigned(SourceText source, TextSpan span, string name) =>
        Error("E2081", $"Assignment to FOR-Loop variable '{name}'", source, span);

    /// <summary>W1015, the variable of a for or a for-in loop around it given to a var parameter.</summary>
    public static AsterDiagnostic ForVariableAsVar(SourceText source, TextSpan span, string name) =>
        new("W1015", DiagnosticSeverity.Warning, $"FOR-Loop variable '{name}' cannot be passed as var parameter", source, span);

    /// <summary>
    /// E2624, a for-in loop's inline variable without its type over a bracketed list whose elements' types dcc64 37.0 infers no
    /// one type of (Binder.MixedKinds), without the related types' lines dcc64 adds.
    /// </summary>
    public static AsterDiagnostic ElementTypeNotInferred(SourceText source, TextSpan span) =>
        Error("E2624", "Couldn't infer dynamic array element type from different element types", source, span);

    /// <summary>E2251, a call that two overloads take equally well.</summary>
    public static AsterDiagnostic AmbiguousOverload(SourceText source, TextSpan span, string name) =>
        Error("E2251", $"Ambiguous overloaded call to '{name}'", source, span);

    /// <summary>
    /// E2494, one of an E2251's related methods at its declaration, which dcc64 37.0 gives where its flood control leaves
    /// the E2251 out (TO-DO-PAS "Native Pascal: E2494 Lines and W1057 or W1058 Beside E2251").
    /// </summary>
    public static AsterDiagnostic RelatedMethod(SourceText source, TextSpan span, string heading) =>
        Error("E2494", $"Related method: {heading}", source, span);

    /// <summary>F2047, units whose interfaces use each other; fatal, as in DCC.</summary>
    public static AsterDiagnostic CircularUnitReference(SourceText source, TextSpan span, string name) =>
        Fatal("F2047", $"Circular unit reference to '{name}'", source, span);

    /// <summary>F2613, a unit found in no folder of the unit path; fatal, as in DCC.</summary>
    public static AsterDiagnostic UnitNotFound(SourceText source, TextSpan span, string name) =>
        Fatal("F2613", $"Unit '{name}' not found.", source, span);

    /// <summary>
    /// F2063, a unit a uses clause names whose source has syntax errors, at the clause's name, after the unit's errors; fatal,
    /// as dcc64 37.0 reports it, naming the unit's file (TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's").
    /// </summary>
    public static AsterDiagnostic CouldNotCompileUnit(SourceText source, TextSpan span, string file) =>
        Fatal("F2063", $"Could not compile used unit '{file}'", source, span);

    /// <summary>E2226, the 101st error found, at its place, which ends the compilation; fatal, as dcc64 37.0 reports it (Binder.Found).</summary>
    public static AsterDiagnostic TooManyErrors(SourceText source, TextSpan span) =>
        Fatal("E2226", "Compilation terminated; too many errors", source, span);

    /// <summary>F2048, a .nlib a uses clause names by its file (in 'X.nlib') that cannot be read; fatal, as DCC reports a unit file.</summary>
    public static AsterDiagnostic BadUnitFormat(SourceText source, TextSpan span, string reason) =>
        Fatal("F2048", $"Bad unit format: {reason}", source, span);

    /// <summary>
    /// NP0004, a unit named without what tells apart the units of its name the build has from two modules or files (TO-DO-PAS
    /// "Native Pascal: Units of One Name From Two Modules"); fatal, as F2613 is. A C# namespace that twin C# libraries declare
    /// is named by its module alone (<paramref name="byFile"/> false), since a C# library's file is no unit (TO-DO-PAS "Native
    /// Pascal: A Twin C# Library's Namespace Named Alone, and a Unit's .nlib That Reaches a Twin"); where one module's library
    /// alone declares it, a library the build has alone but takes under its module's prefix (DeclaredLibrary.Twins), or a twin
    /// whose namespace the other has not, the words say so (NotUsable.InModules; TO-DO-PAS "Native Pascal: A Unit Built Against
    /// Both Twins, Given One Twin by Its Module's Name, Accepted as ncs Accepts It?").
    /// </summary>
    public static AsterDiagnostic UnitInModules(SourceText source, TextSpan span, string name, string modules, bool byFile = true) =>
        Fatal("NP0004", $"Unit {Binding.NotUsable.InModules(name, modules)}: name it with its module in front" + (byFile ? ", or by its file" : ""), source, span);

    /// <summary>
    /// NP0008, a unit's .nlib built against one of two C# libraries of one name from two modules (a twin, its manifest's
    /// `Prefix::Name`) used by a build that has no twin of that module and name (PascalCompilation.CheckTwinsGiven); fatal, as
    /// NP0004 is (TO-DO-PAS "Native Pascal: A Unit Built Against Both Twin Libraries, Used Where Only One Is Named").
    /// </summary>
    public static AsterDiagnostic TwinNotGiven(SourceText source, TextSpan span, string unit, string module, string library) =>
        Fatal("NP0008", TwinNotGivenMessage(unit, module, library), source, span);

    /// <summary>
    /// NP0008's words (TwinNotGiven), a C# library's too, which npas refuses with no place, since no uses clause names the
    /// library itself (PascalFrontend.CheckCSharpLibraries; TO-DO-PAS "Native Pascal: A C# Library Built Against a Twin, Given
    /// to npas With One Twin, Refused With npas's Own Message").
    /// </summary>
    public static string TwinNotGivenMessage(string unit, string module, string library) =>
        $"Unit '{unit}' was built against {module}'s {library}, one of two C# libraries of that name from two modules:"
        + $" name both with --reference NAME=file.nlib, as when {unit} was built";

    /// <summary>E2019, an old-style object type's ancestor that is no object type, TypeOf of a value of another type, and Dispose's second argument given with a pointer to no object type (Dispose(P, I)), as dcc64 37.0 reports them.</summary>
    public static AsterDiagnostic ObjectTypeRequired(SourceText source, TextSpan span) =>
        Error("E2019", "Object type required", source, span);

    /// <summary>E2075, an object type's method named through its type outside its methods and its descendants' (TObj.M), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic ObjectMethodThroughType(SourceText source, TextSpan span) =>
        Error("E2075", "This form of method call only allowed in methods of derived types", source, span);

    /// <summary>E2079, New's second argument that calls no constructor of the object type its pointer points to, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic NewNeedsConstructor(SourceText source, TextSpan span) =>
        Error("E2079", "Procedure NEW needs constructor", source, span);

    /// <summary>E2080, Dispose's second argument that calls no destructor of the object type its pointer points to, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic DisposeNeedsDestructor(SourceText source, TextSpan span) =>
        Error("E2080", "Procedure DISPOSE needs destructor", source, span);

    /// <summary>E2601, New's second argument whose name the record or object type its pointer points to has no member of (New(PR, I)), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic NewNeedsConstructorName(SourceText source, TextSpan span, string type, string name) =>
        Error("E2601", $"Procedure NEW needs constructor identifier of '{type}', but undeclared identifier '{name}' found", source, span);

    /// <summary>E2602, Dispose's second argument whose name the object type its pointer points to has no member of (Dispose(PO, I)), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic DisposeNeedsDestructorName(SourceText source, TextSpan span, string type, string name) =>
        Error("E2602", $"Procedure DISPOSE needs destructor identifier of '{type}', but undeclared identifier '{name}' found", source, span);

    /// <summary>E2082, TypeOf of an object type without a table of virtual methods, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic TypeOfWithoutTable(SourceText source, TextSpan span) =>
        Error("E2082", "TYPEOF can only be applied to object types with a VMT", source, span);

    /// <summary>E2184, a published section in an old-style object type, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic PublishedOnlyInClasses(SourceText source, TextSpan span) =>
        Error("E2184", "PUBLISHED section valid only in class types", source, span);

    /// <summary>E2382, an object type's constructor called on Self, bare or as Self.Init, in a method, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic ConstructorOnInstance(SourceText source, TextSpan span) =>
        Error("E2382", "Cannot call constructors using instance variables", source, span);

    /// <summary>
    /// E2169, a directive of an object type's method that dcc64 37.0 takes for a field's name there (override, dynamic, …),
    /// a field after methods, as it reports it.
    /// </summary>
    public static AsterDiagnostic FieldAfterMethods(SourceText source, TextSpan span) =>
        Error("E2169", "Field definition not allowed after methods or properties", source, span);

    /// <summary>E2383, abstract and sealed both after class or object (class abstract sealed), at the second, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic AbstractAndSealed(SourceText source, TextSpan span) =>
        Error("E2383", "ABSTRACT and SEALED cannot be used together", source, span);

    /// <summary>E2540, a class or an object type declared abstract and sealed, at the token after its end, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic SealedAbstractType(SourceText source, TextSpan span, string name) =>
        Error("E2540", $"Cannot seal abstract type '{name}'", source, span);

    /// <summary>E2599, a field of a record or class helper, wherever it is, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic FieldInHelper(SourceText source, TextSpan span) =>
        Error("E2599", "Field definition not allowed in helper type", source, span);

    /// <summary>E2138, message on a method that is no procedure of one var or out parameter, or a class method, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InvalidMessageParameters(SourceText source, TextSpan span) =>
        Error("E2138", "Invalid message parameter list", source, span);

    /// <summary>E2167, abstract on a method that is not virtual, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic AbstractNotVirtual(SourceText source, TextSpan span) =>
        Error("E2167", "Abstract methods must be virtual or dynamic", source, span);

    /// <summary>E2351, final on a method that is not virtual, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic FinalNotVirtual(SourceText source, TextSpan span) =>
        Error("E2351", "Final methods must be virtual or dynamic", source, span);

    /// <summary>E2376, static on a method that is no class method, or is virtual, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic StaticNotClassMethod(SourceText source, TextSpan span) =>
        Error("E2376", "STATIC can only be used on non-virtual class methods", source, span);

    /// <summary>E2185, dispid on a method of no class's automated section, as dcc64 37.0 reports it whatever the method.</summary>
    public static AsterDiagnostic DispidNotAutomated(SourceText source, TextSpan span, string name) =>
        Error("E2185", $"Overriding automated virtual method '{name}' cannot specify a dispid", source, span);

    // A class's automated section's errors, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: An Automated Section's
    // Errors, and a dispid Read as a Field's Name, as dcc64", its probes; Binder.Objects.cs, CheckAutomatedMethod).

    /// <summary>E2128, a property of an automated section without its reader and writer, at the token where they were wanted.</summary>
    public static AsterDiagnostic AccessorClauseExpected(SourceText source, TextSpan span, bool index, string found) =>
        Error("E2128", $"{(index ? "INDEX, " : "")}READ or WRITE clause expected, but {found} found", source, span);

    /// <summary>E2176, a parameter's, a result's or a property's type that an automated section does not take; an untyped parameter's named as dcc64 names it.</summary>
    public static AsterDiagnostic AutomationIllegalType(SourceText source, TextSpan span, string? name) =>
        Error("E2176", $"Illegal type in OLE automation section: '{name ?? "procedure, untyped pointer or untyped parameter"}'", source, span);

    /// <summary>E2177, a constructor or a destructor in an automated section.</summary>
    public static AsterDiagnostic AutomatedConstructor(SourceText source, TextSpan span) =>
        Error("E2177", "Constructors and destructors not allowed in OLE automation section", source, span);

    /// <summary>E2178, a dynamic or message method in an automated section.</summary>
    public static AsterDiagnostic AutomatedDynamic(SourceText source, TextSpan span) =>
        Error("E2178", "Dynamic methods and message handlers not allowed in OLE automation section", source, span);

    /// <summary>E2179, a calling convention other than register in an automated section.</summary>
    public static AsterDiagnostic AutomatedConvention(SourceText source, TextSpan span) =>
        Error("E2179", "Only register calling convention allowed in OLE automation section", source, span);

    /// <summary>E2180, a dispid given that an automated member of the class or of an ancestor has, named as dcc64 names it.</summary>
    public static AsterDiagnostic DispidUsed(SourceText source, TextSpan span, long dispid, string name) =>
        Error("E2180", $"Dispid '{dispid}' already used by '{name}'", source, span);

    /// <summary>E2398, a record's or a record helper's class method that is not static, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic RecordClassMethodNotStatic(SourceText source, TextSpan span) =>
        Error("E2398", "Class methods in record types must be static", source, span);

    /// <summary>
    /// E2570, a routine declared in a generic method's, a generic type's method's or a nested routine's of either, as dcc64 37.0
    /// reports it (TO-DO-PAS "Native Pascal: E2570 for a Local Procedure in a Generic Method, as dcc64").
    /// </summary>
    public static AsterDiagnostic LocalRoutineInGeneric(SourceText source, TextSpan span) =>
        Error("E2570", "Local procedure in generic method or method of generic type is not supported", source, span);

    /// <summary>E2394, a record's or a record helper's constructor without parameters, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic ParameterlessRecordConstructor(SourceText source, TextSpan span) =>
        Error("E2394", "Parameterless constructors not allowed on record types", source, span);

    /// <summary>E2471, a record's or a record helper's constructor whose parameters all have default values, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic PossiblyParameterlessRecordConstructor(SourceText source, TextSpan span) =>
        Error("E2471", "Possibly parameterless constructors not allowed on record types", source, span);

    /// <summary>E2371, final after abstract on a virtual method, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic AbstractAndFinal(SourceText source, TextSpan span) =>
        Error("E2371", "ABSTRACT and FINAL cannot be used together", source, span);

    /// <summary>E2379, virtual, dynamic or message on a record's method, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic VirtualInRecord(SourceText source, TextSpan span) =>
        Error("E2379", "Virtual methods not allowed in record types", source, span);

    /// <summary>E2598, virtual, dynamic or message on a record helper's method, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic VirtualInRecordHelper(SourceText source, TextSpan span) =>
        Error("E2598", "Virtual methods not allowed in record helper types", source, span);

    /// <summary>E2425, inline on a virtual, dynamic, overriding or message method, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InlineVirtual(SourceText source, TextSpan span) =>
        Error("E2425", "Inline methods must not be virtual nor dynamic", source, span);

    /// <summary>
    /// E2442, inline on a constructor or a destructor, a class one or a record's too, or on a record's Initialize or Finalize
    /// operator, which dcc64 37.0 takes for a constructor and a destructor, as it reports it.
    /// </summary>
    public static AsterDiagnostic InlineConstructor(SourceText source, TextSpan span) =>
        Error("E2442", "Inline directive not allowed in constructor or destructor", source, span);

    /// <summary>
    /// E2648, E2649 and E2580, a calling convention other than register on a record's Initialize, Finalize or Assign
    /// operator, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Initialize and Finalize Operators' Directives as dcc64's").
    /// </summary>
    public static AsterDiagnostic ManagementOperatorConvention(SourceText source, TextSpan span, string name) => name.ToUpperInvariant() switch
    {
        "INITIALIZE" => Error("E2648", "Initialize operator for record type must have REGISTER calling convention", source, span),
        "FINALIZE" => Error("E2649", "Finalize operator for record type must have REGISTER calling convention", source, span),
        _ => Error("E2580", "Assign operator for managed record must have REGISTER calling convention", source, span),
    };

    /// <summary>E2439, inline on a routine with an open array parameter (an array of T, an array of const), as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InlineOpenArray(SourceText source, TextSpan span) =>
        Error("E2439", "Inline function must not have open array argument", source, span);

    /// <summary>E2501, an inline routine's call of a routine nested in it, or its address, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic InlineNestedCall(SourceText source, TextSpan span, string name) =>
        Error("E2501", $"Inline function cannot call nested routine '{name}'", source, span);

    /// <summary>E2137, a class's override of a method no ancestor has of its name and parameters, as dcc64 37.0 reports it (Binder.Objects.cs' CheckOverride).</summary>
    public static AsterDiagnostic OverriddenNotFound(SourceText source, TextSpan span, string name) =>
        Error("E2137", $"Method '{name}' not found in base class", source, span);

    /// <summary>E2170, a class's override of an ancestor's method that is not virtual, as dcc64 37.0 reports it (Binder.Objects.cs' CheckOverride).</summary>
    public static AsterDiagnostic OverrideNonVirtual(SourceText source, TextSpan span) =>
        Error("E2170", "Cannot override a non-virtual method", source, span);

    /// <summary>E2352, a class's override of an ancestor's method declared final, as dcc64 37.0 reports it (Binder.Objects.cs' CheckOverride).</summary>
    public static AsterDiagnostic OverrideFinal(SourceText source, TextSpan span) =>
        Error("E2352", "Cannot override a final method", source, span);

    /// <summary>E2353, an old-style object type or a class descending from one that is sealed or from its descendant, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic SealedAncestor(SourceText source, TextSpan span, string name) =>
        Error("E2353", $"Cannot extend sealed class '{name}'", source, span);

    /// <summary>E2508, an old-style object type with type parameters, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic TypeParametersNotAllowed(SourceText source, TextSpan span) =>
        Error("E2508", "Type parameters not allowed on this type", source, span);

    /// <summary>E2474, a record helper for an old-style object type, as dcc64 37.0 reports it.</summary>
    public static AsterDiagnostic RecordTypeRequired(SourceText source, TextSpan span) =>
        Error("E2474", "Record type required", source, span);

    /// <summary>
    /// NP0001, a .nlib whose code a build with another unit of its name would rename (UnitSymbol.CodePrefix), but which has a
    /// string constant equal to one of the names (HnirRenaming), such as a class's qualified name.
    /// </summary>
    public static AsterDiagnostic SharedNameConstant(SourceText source, TextSpan span, string unit, string name) =>
        Error("NP0001", $"Native Pascal does not yet join the unit {unit} beside another unit of its name where its code has a string constant '{name}', one of the names it renames", source, span);
}

/// <summary>Ends a compilation at a fatal error, as DCC stops at one: the diagnostics up to it are the compilation's.</summary>
internal sealed class FatalErrorException : Exception
{
    public FatalErrorException(AsterDiagnostic diagnostic) : base(diagnostic.Message)
    {
        Diagnostic = diagnostic;
    }

    public AsterDiagnostic Diagnostic { get; }
}
