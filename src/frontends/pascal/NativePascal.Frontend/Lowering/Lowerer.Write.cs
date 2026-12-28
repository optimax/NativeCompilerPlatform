// Write and WriteLn to the console (TO-DO-PAS "Native Pascal: The First Programs"): each argument a call of the System
// unit's routine for its type (_WriteBoolean, _WriteChar, _WriteInteger, _WriteUnsigned, _WriteReal, _WriteCurrency
// with a Currency's Int64, _WriteComp with a Comp's, _WriteString) with
// its width (23 for a real without one, as dcc64's, 0 for another value) and a real's decimals (-1 for none, as any
// negative number); WriteLn's line end; the buffer written out at the end; then, under {$I+}, _IOCheck.
// Write to a file is Lowerer.Files.cs' (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn").
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    void LowerWrite(bool line, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        // To a file given first (Lowerer.Files.cs).
        if (arguments.Count > 0 && IsFileType(TypeOf(arguments[0].Expression)))
        {
            LowerFileWrite(line, call, arguments, into);
            return;
        }
        int given = current.GivenCalls;
        int templates = current.GivenTemplates.Count;
        var written = ImmutableArray.CreateBuilder<Stmt>();
        foreach (var argument in arguments)
            written.Add(new ExprStmt(WriteCall(argument, null)) { Span = SpanOf(argument) });
        if (line) written.Add(new ExprStmt(new H.Call(SystemFunction("_WriteLine"), [])));
        written.Add(new ExprStmt(new H.Call(SystemFunction("_WriteFlush"), [])));
        WrittenAsOne(written, given, templates, into);
        // Under {$I+} an I/O error the program left pending under {$I-} raised after the text is written, as dcc64 37.0's
        // console Write and WriteLn raise it (TO-DO-PAS "Native Pascal: I/O Routines While InOutRes Is Set, and a Pending
        // I/O Error at a Console Write, as dcc64's").
        IOCheck(call, into);
    }

    /// <summary>
    /// Write's statements, its values' and its line end's, as one statement of HNIR's where its values call functions whose
    /// results the platform gives (GivenCalls since <paramref name="given"/>; Lowerer.ManagedRecords.cs' Made), so that their
    /// temporaries are all begun as the statement starts and ended after its line end, the last first, as dcc64 37.0 begins and
    /// ends them (`WriteLn(MakeR(7).V, ' ', MakeR(8).V)`; the lifetime draft's section 9.3); else as they are. A template's
    /// calls of a type parameter of values (GivenTemplates since <paramref name="templates"/>) make them one statement only at
    /// an instance whose argument has value hooks, which the platform's pass chooses (HookedFact), so that at any other its
    /// arguments' temporaries stay each statement's, as before.
    /// </summary>
    void WrittenAsOne(ImmutableArray<Stmt>.Builder written, int given, int templates, ImmutableArray<Stmt>.Builder into)
    {
        if (written.Count < 2 || OneStatement(written.ToImmutable()) is not { } one) into.AddRange(written);
        else if (current.GivenCalls > given) into.Add(one);
        else if (current.GivenTemplates.Count > templates)
        {
            Stmt chosen = new H.Block(written.ToImmutable());
            foreach (var valued in current.GivenTemplates.Skip(templates).Distinct())
                chosen = new If(HookedFact(valued), H.Block.Of(one), H.Block.Of(chosen)) { Span = one.Span };
            into.Add(chosen);
        }
        else into.AddRange(written);
    }

    /// <summary>
    /// One of Write's values: the System unit's routine of its type with its width and a real's decimals, the console's
    /// or, given a text file's address, the file's (_FWriteInteger for _WriteInteger...).
    /// </summary>
    Expr WriteCall(ArgumentSyntax argument, Expr? file)
    {
        var integer = SystemType("Integer");
        var expression = argument.Expression;
        var type = TypeOf(expression);
        var root = type is null ? null : TypeRelations.Root(type);
        var lowered = Lower(type, expression);
        // Without a width, dcc64's 23 characters for a real (a Currency's and a Comp's too), none for another value; a
        // width given is the program's, a negative one (-1 too) taken as 0 by the routines, as dcc64 takes it.
        Expr width = argument.Width is { } given ? LowerTo(given, integer) : new Const(root?.TypeKind == TypeKind.Real ? 23 : 0, HType.I32);
        Expr Decimals() => argument.Precision is { } decimals ? LowerTo(decimals, integer) : new Const(-1, HType.I32);
        Expr Value(HType to) => compilation.GetConstantValue(expression) is { } value
            ? ConstantValue(value, to, expression)
            : Coerce(LowerExpression(expression), lowered, to, expression);
        H.Call Write(string routine, params Expr[] values) =>
            file is null ? new(SystemFunction(routine), [.. values]) : new(SystemFunction("_F" + routine[1..]), [file, .. values]);
        return root?.TypeKind switch
        {
            TypeKind.Boolean => Write("_WriteBoolean", Value(HType.Bool), width),
            // An AnsiChar as the character the ANSI code page makes of its byte (#128 '€' of code page 1252), its width
            // counting that text's bytes as a string's does, as dcc64 37.0 writes it (TO-DO-PAS "Native Pascal: WriteLn of an
            // AnsiString's Non-ASCII Bytes", its probes), not padded where the width is not above 0 (_WriteAnsiChar; TO-DO-PAS
            // "Native Pascal: Write Widths Near Low(Integer) as dcc64's"); a Char's width counts the one character.
            TypeKind.Char when root!.Size == 1 => Write("_WriteAnsiChar", SystemCall("_UStrFromLStr", ToBytes(expression, 0)), width),
            TypeKind.Char => Write("_WriteChar", Value(HType.Char), width),
            // A 4-byte subrange from 0 within an Integer's bounds as an Integer, its bits as they are (-1 of a 0..70000 holding
            // -1), as dcc64 37.0 writes it (IsSubrangeAsInteger).
            TypeKind.Integer or TypeKind.Subrange when IsSubrangeAsInteger(type, lowered) =>
                Write("_WriteInteger", Coerce(Value(HType.I32), HType.I32, HType.I64, expression), width),
            // Ord of an enumeration, a ByteBool or a WordBool of its argument's size as an Integer widened by the argument's
            // sign, Ord(BB) -1 of True and Ord(E) 144 of a three values' ShortInt holding 144, as dcc64 37.0 writes it
            // (Lowerer.Expressions' OrdWidening).
            TypeKind.Integer when OrdOwnType(expression, lowered) is not null =>
                Write("_WriteInteger", Coerce(Value(HType.I32), HType.I32, HType.I64, expression), width),
            TypeKind.Integer or TypeKind.Subrange when lowered.IsUnsigned => Write("_WriteUnsigned", Value(HType.U64), width),
            TypeKind.Integer or TypeKind.Subrange => Write("_WriteInteger", Value(HType.I64), width),
            // A Currency's and a Comp's exact digits, from their Int64 (ten-thousandths, units), as dcc64 writes them.
            TypeKind.Real when IsScaled(lowered) =>
                Write(IsCurrency(lowered) ? "_WriteCurrency" : "_WriteComp", BitsOf(Value(lowered), lowered), width, Decimals()),
            TypeKind.Real => Write("_WriteReal", Value(HType.F64), width, Decimals()),
            TypeKind.String when lowered is StringType => Write("_WriteString", Value(HType.String), width),
            // A byte string's or a short string's characters, in its code page.
            TypeKind.String => Write("_WriteString", AsString(expression), width),
            // A PChar's, a PWideChar's or a PAnsiChar's characters up to their #0, as Delphi writes them.
            TypeKind.Pointer when root!.ElementType is { } pointed && TypeRelations.Root(pointed).TypeKind == TypeKind.Char =>
                Write("_WriteString", pointed.Size == 1
                    ? SystemCall("_UStrFromLStr", SystemCall("_LStrFromPChar", Value(BytePointer), CodePage(0, expression)))
                    : SystemCall("_StrOfPChar", Value(new PointerType(HType.Char))), width),
            // A zero-based array of characters' characters up to its first #0, or all of them (Lowerer.CharArrays.cs), an open
            // one's of its High + 1, where dcc64 37.0 reads on past them to a #0 (TO-DO-PAS "Native Pascal: An Open Array of
            // Characters Given to a String, as dcc64").
            TypeKind.Array or TypeKind.OpenArray when (TypeRelations.ZeroBasedCharElement(root!) ?? TypeRelations.OpenCharElement(root!)) is { } element =>
                Write("_WriteString", element.Size == 1 ? SystemCall("_UStrFromLStr", CharArrayText(expression, element)) : CharArrayText(expression, element), width),
            // A variant's text, as VarToStr gives it but Null's an error (Lowerer.Variants.cs).
            TypeKind.Variant => Write("_WriteString", VariantCall("_VarToStr", expression, LowerExpression(expression)), width),
            _ => Refused(expression, "Write of this type"),
        };
    }

    /// <summary>The System unit's ExitCode, which the main block returns.</summary>
    Expr ExitCodeValue(SyntaxNode at)
    {
        foreach (var symbol in compilation.System.Interface.Find("ExitCode") ?? [])
            if (symbol is VariableSymbol exitCode) return Variable(exitCode, at);
        return new Const(0, HType.I32);
    }
}
