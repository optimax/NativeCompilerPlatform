// The lowering's statement temporaries and letting go of them (Lowering.cs).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    /// <summary>The statement temporaries made since the statement began (_statementTemporaries), no longer to be let go of by another.</summary>
    List<Local> Decided(int from)
    {
        var made = _statementTemporaries.GetRange(from, _statementTemporaries.Count - from);
        _statementTemporaries.RemoveRange(from, made.Count);
        return made;
    }

    /// <summary>
    /// Statement temporaries set to their defaults, which releases what they hold: an array or an interface's to null, another
    /// to its type's default; made afresh for each place they go.
    /// </summary>
    static List<Stmt> LettingGoOf(List<Local> made) =>
        [.. made.Select(l => (Stmt)new Assign(new LocalRef(l.Name), l.Type is ArrayType or InterfaceType ? new Const(null, HType.Null) : new Default(l.Type)))];

    /// <summary>A block that first lets go of statement temporaries (LettingGoOf): an if's branch, a loop's body.</summary>
    static H.Block Preceded(List<Local> made, H.Block block) =>
        made.Count == 0 ? block : new H.Block([.. LettingGoOf(made), .. block.Statements]) { Span = block.Span };

    /// <summary>
    /// A temporary that holds what an expression gives until its statement has used it, let go of as the statement ends or its
    /// condition is decided (_statementTemporaries) where it is of object, an interface or a type parameter (LetsGo), whose
    /// slot reads the header of what it holds; with <paramref name="counted"/>, where it may hold any counted value too, which
    /// it would otherwise hold to the function's end.
    /// </summary>
    string StatementTemporary(ITypeSymbol? type, SyntaxNode at, bool counted = false)
    {
        var name = Temporary(type, at);
        var made = _locals[^1];
        if (LetsGo(made.Type) || counted && HoldsCounted(made.Type)) _statementTemporaries.Add(made);
        return name;
    }

    /// <summary>Whether a value of a type may hold a counted value (MayHoldCounted), a T?'s as its value's.</summary>
    static bool HoldsCounted(HType type) => type is NullableType nullable ? HoldsCounted(nullable.Value) : MayHoldCounted(type);

    /// <summary>A local the frontend introduces, of a C# type, for a value it must evaluate once.</summary>
    string Temporary(ITypeSymbol? type, SyntaxNode at)
    {
        var name = $"$held{_temporaries++}";
        _locals.Add(new Local(name, Type(type, at)));
        return name;
    }

    /// <summary>
    /// The temporary a pattern tests (is, as, a switch's value) set to its default once the test is decided, before the
    /// program's code goes on (the arm, the section, what follows the test), where it is of object, an interface or a type
    /// parameter: such a slot reads the header of what it holds when let go of, to tell a counted object from a class one,
    /// and a class object that code frees (`if (v is C c) Object.Free(c);`) has none by the time the function's end lets go
    /// of it (implementation.md, "An object slot must not outlive the class object in it"). Null for another type, whose
    /// slot reads nothing of a class object.
    /// </summary>
    Stmt? LetGo(string temporary, HType type, SyntaxNode at) =>
        LetsGo(type) ? new Assign(new LocalRef(temporary), new Default(type)) { Span = At(at) } : null;

    /// <summary>Whether a temporary of a type lets go of what it holds once its value is used (LetGo): of object, an interface or a type parameter.</summary>
    static bool LetsGo(HType type) => type is ObjectType or InterfaceType or TypeParameterType;

    /// <summary>The LetGo of the temporary made last (Temporary), or null; taken as it is made, placed where its value has been used.</summary>
    Stmt? LetGoOfLast(SyntaxNode at) => LetGo(_locals[^1].Name, _locals[^1].Type, at);

    /// <summary>
    /// The LetGo of each of the temporaries a test made (`$held`: the value tested, the values a pattern takes apart, those
    /// of the expression tested; a switch's `$switch`), made afresh for each place it goes.
    /// </summary>
    List<Stmt> LettingGo(IEnumerable<Local> temporaries, SyntaxNode at)
    {
        var lettingGo = new List<Stmt>();
        foreach (var l in temporaries)
            if (!l.ByRef && (l.Name.StartsWith("$held", StringComparison.Ordinal) || l.Name.StartsWith("$switch", StringComparison.Ordinal)) && LetGo(l.Name, l.Type, at) is { } letGo)
                lettingGo.Add(letGo);
        return lettingGo;
    }
}
