// Calls (6.5.2.2), and the unnamed arguments of variadic functions. A call is a statement whose value is kept in a local. The unnamed
// arguments are put in memory, eight bytes each and more for a struct, and their address is a last argument that HNIR's function
// has and C's has not; a va_list is a pointer into them.
using System.Collections.Immutable;
using NativeC.Caesar.Syntax;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    /// <summary>The HNIR parameter of a variadic function that points to its unnamed arguments.</summary>
    const string UnnamedArguments = "$arguments";

    Operand Call(CallExpressionSyntax syntax)
    {
        if (syntax.Expression is NameExpressionSyntax { Identifier: var word } && Find(word.ValueText) is null)
        {
            if (word.ValueText == "__builtin_va_area")
            {
                if (function is { Type.IsVariadic: true }) return Value(CType.Pointer(CType.Char), new ParamRef(UnnamedArguments));
                Error(DiagnosticIds.BadStatement, "va_start is for a function with '...'", syntax);
                return Wrong;
            }
            if (word.ValueText is "__builtin_sqrt" or "__builtin_fmod") return MathOperation(syntax, word.ValueText == "__builtin_sqrt");
            if (word.ValueText.Length > 0)
            {
                Error(DiagnosticIds.Undeclared, $"the function '{word.ValueText}' is not declared", syntax);
                for (int i = 0; i < syntax.Arguments.Count; i++) Expression(syntax.Arguments[i]);
                return Wrong;
            }
        }
        var callee = Expression(syntax.Expression);
        var named = callee.Function;
        if (named is null) callee = Rvalue(callee, syntax.Expression);
        var type = named is not null ? callee.Type : callee.Type.IsPointer ? callee.Type.Element! : callee.Type;
        // (*pointer)(…), and a pointer whose value is a known function's.
        if (named is null && callee.Constant is { Target: { Type.Kind: CKind.Function } known }) named = known;
        if (!IsWrong(callee) && type.Kind != CKind.Function) { Error(DiagnosticIds.BadOperand, $"'{callee.Type}' is not a function", syntax); callee = Wrong; }
        var arguments = new List<Operand>();
        bool wrong = IsWrong(callee);
        for (int i = 0; i < syntax.Arguments.Count; i++)
        {
            var argument = Rvalue(Expression(syntax.Arguments[i]), syntax.Arguments[i]);
            if (!wrong && !IsWrong(argument))
                argument = type.HasPrototype && i < type.Parameters.Length ? Assigned(argument, type.Parameters[i], syntax.Arguments[i], $"argument {i + 1}") : Defaulted(argument, syntax.Arguments[i]);
            wrong |= IsWrong(argument);
            arguments.Add(argument);
        }
        if (wrong) return Wrong;
        int wanted = type.Parameters.Length;
        if (type.HasPrototype && (arguments.Count < wanted || arguments.Count > wanted && !type.IsVariadic))
        {
            Error(DiagnosticIds.BadArguments, $"{(named is null ? "the function" : $"'{named.Name}'")} takes {(type.IsVariadic ? "at least " : "")}{wanted} argument{(wanted == 1 ? "" : "s")}, not {arguments.Count}", syntax);
            return Wrong;
        }
        var returns = type.Element!;
        if (returns.Kind != CKind.Void && !returns.IsComplete) { Error(DiagnosticIds.Incomplete, $"the function returns the incomplete type '{returns}'", syntax); return Wrong; }
        var nodes = ImmutableArray.CreateBuilder<Expr>();
        for (int i = 0; i < arguments.Count && (i < wanted || !type.HasPrototype); i++) nodes.Add(arguments[i].Node!);
        if (type.IsVariadic) nodes.Add(Area(arguments, wanted));
        var result = returns.Kind == CKind.Void ? HType.Void : StorageOf(returns);
        Expr call;
        // A function whose parameters are known here is called by its name; any other through its address, as its arguments say.
        if (named is not null && type.HasPrototype && named.Type.HasPrototype) call = new Call(named.HnirName, nodes.ToImmutable());
        else
        {
            var signature = new DelegateType([.. arguments.Take(type.HasPrototype ? wanted : arguments.Count).Select(a => StorageOf(a.Type)), .. type.IsVariadic ? [Nodes.VoidPointer] : Array.Empty<HType>()], result);
            var address = named is null ? callee.Node! : Rvalue(new Operand { Type = named.Type, Function = named }, syntax).Node!;
            call = new Invoke(new HConvert(address, signature), nodes.ToImmutable()) { Direct = true };
        }
        if (returns.Kind == CKind.Void) { Emit(new ExprStmt(call), syntax); return new Operand { Type = CType.Void }; }
        var value = NewLocal("$", result);
        Emit(new Assign(value, call), syntax);
        return new Operand { Type = returns.Unqualified, Node = value, IsPlace = returns.Kind == CKind.Struct };
    }

    // The platform's operations math.h's functions are made of: a square root, and the remainder of a division, exact.
    Operand MathOperation(CallExpressionSyntax syntax, bool root)
    {
        var arguments = syntax.Arguments.Select(a => Rvalue(Expression(a), a)).ToList();
        if (arguments.Exists(IsWrong)) return Wrong;
        if (arguments.Count != (root ? 1 : 2) || !arguments.TrueForAll(a => a.Type.IsFloating && a.Type.Kind == arguments[0].Type.Kind))
        {
            Error(DiagnosticIds.BadArguments, "__builtin_sqrt takes a real number, and __builtin_fmod two of one type", syntax);
            return Wrong;
        }
        return Value(arguments[0].Type, root ? new SquareRoot(arguments[0].Node!) : new Binary(BinaryOp.Rem, arguments[0].Node!, arguments[1].Node!));
    }

    // An argument no parameter's type is known for: promoted, a float to a double (6.5.2.2, 6).
    Operand Defaulted(Operand argument, SyntaxNode at)
    {
        if (argument.Type.Kind == CKind.Void) { Error(DiagnosticIds.BadArguments, "an argument without a value", at); return Wrong; }
        return argument.Type.Kind == CKind.Float ? Converted(argument, CType.Double, at) : argument.Type.IsInteger ? Promoted(argument, at) : argument;
    }

    // The bytes an unnamed argument takes: a multiple of eight.
    long Room(CType type) => TargetLayout.Aligned(layout.SizeOf(type), 8);

    // The unnamed arguments in memory, and its address.
    Expr Area(List<Operand> arguments, int first)
    {
        long size = 0;
        for (int i = first; i < arguments.Count; i++) size += Room(arguments[i].Type);
        if (size == 0) return new Default(Nodes.VoidPointer);
        var area = Nodes.AddressOf(NewLocal("$arguments", program.Block(size, 8)));
        long at = 0;
        for (int i = first; i < arguments.Count; i++)
        {
            Emit(new Assign(Nodes.At(Nodes.Offset(area, at), StorageOf(arguments[i].Type)), arguments[i].Node!));
            at += Room(arguments[i].Type);
        }
        return area;
    }

    // va_arg: the argument the list points to, and the list past it.
    Operand VaArg(VaArgExpressionSyntax syntax)
    {
        var type = TypeOf(syntax.Type);
        var list = Expression(syntax.List);
        if (IsWrong(type) || !Modifiable(list, syntax.List)) return Wrong;
        if (!type.IsComplete || type.Kind == CKind.Array) { Error(DiagnosticIds.Incomplete, $"va_arg gives an object, not '{type}'", syntax); return Wrong; }
        if (type.Kind == CKind.Float || type.IsInteger && Promoted(type).Kind != type.Kind && type.Kind != CKind.Enum)
        {
            Error(DiagnosticIds.BadArguments, $"va_arg of '{type}', which is passed as '{(type.Kind == CKind.Float ? CType.Double : CType.Int)}'", syntax);
            return Wrong;
        }
        list = Once(list);
        var at = Kept(list.Node!, Nodes.VoidPointer);
        Emit(new Assign(list.Node!, Nodes.Offset(at, Room(type))), syntax);
        return Rvalue(Place(type.Unqualified, at), syntax);
    }
}
