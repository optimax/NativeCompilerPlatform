// System's and System.Math's transcendental functions (TO-DO-PAS "Native Pascal: Transcendental Functions"; TO-DO-PAS "Native
// Pascal: System and System.Math on the CoreMath Library"): calls of the correctly rounded math library's, CoreMath.nlib, CORE-MATH's
// functions in C#, the code C#'s Math and MathF run too, so that a Pascal program's results are a C# program's on every machine
// (Documents/architecture/core-math-library-v1-draft.md, section 10). The compilation takes the library when the lowering first
// reaches one of them (PascalCompilation.LinkCoreMath), so that a program that uses none needs none. System's Sin, Cos, ArcTan, Ln
// and Exp are cr_sin, cr_cos, cr_atan, cr_log and cr_exp of their argument as a Double; a run-time library routine declared
// external '$coremath' name 'cr_tan' (System.Math's) is the library's function of the name, named as its declarations name it.
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether the correctly rounded math library's F2613 has been reported, once for the build (CoreMathFunction).</summary>
    bool mathRefused;

    /// <summary>A transcendental System routine as a call of the correctly rounded math library's function; null for any other routine.</summary>
    Expr? CoreMathIntrinsic(Intrinsic intrinsic, SyntaxNode call, Expr argument)
    {
        var name = intrinsic switch
        {
            Intrinsic.Sin => "cr_sin",
            Intrinsic.Cos => "cr_cos",
            Intrinsic.ArcTan => "cr_atan",
            Intrinsic.Ln => "cr_log",
            Intrinsic.Exp => "cr_exp",
            _ => null,
        };
        if (name is null) return null;
        return CoreMathFunction(name, call) is { } function ? new H.Call(function, [argument]) { Span = SpanOf(call) } : Int(0);
    }

    /// <summary>
    /// A run-time library routine declared external '$coremath': the correctly rounded math library's function its name gives,
    /// which it is; null for any other routine.
    /// </summary>
    string? CoreMathExternal(RoutineSymbol routine)
    {
        if (!routine.IsExternal || routine.Unit is not { } unit || !compilation.IsLibraryUnit(unit) || ExternalOf(routine) is not ("$coremath", { } name))
            return null;
        // Refused, the module is not handed over: the name never matters.
        return CoreMathFunction(name, routine.Declaration) ?? "$coremath";
    }

    /// <summary>
    /// The correctly rounded math library's function of the name, the library taken first: its HNIR name, as the library's
    /// declarations give it; null where it cannot be, with F2613 naming CoreMath.nlib where the library is not found (once), or
    /// NP0001 where it declares no function of the name.
    /// </summary>
    string? CoreMathFunction(string name, SyntaxNode? at)
    {
        if (compilation.LinkCoreMath(out var error) is not { } math)
        {
            if (!mathRefused) refusals.Add(new FrontendDiagnostic("F2613", Severity.Error, error!, SpanOf(at)));
            mathRefused = true;
            return null;
        }
        if (math.Function(name) is { } function) return function;
        Refuse(at, $"{DeclaredLibrary.MathFile}'s {name}, which it does not declare");
        return null;
    }
}
