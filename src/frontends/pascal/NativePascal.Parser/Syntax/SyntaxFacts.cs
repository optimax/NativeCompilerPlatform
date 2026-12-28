// What Aster knows of Delphi's words and punctuation (TO-DO-PAS "Aster: Text, Tokens and the Lexer"): the reserved words,
// the directives, and the text of each fixed token. Words are compared without case, as Delphi does.
namespace NativePascal.Aster.Syntax;

public static class SyntaxFacts
{
    static readonly Dictionary<string, SyntaxKind> reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        ["and"] = SyntaxKind.AndKeyword, ["array"] = SyntaxKind.ArrayKeyword, ["as"] = SyntaxKind.AsKeyword,
        ["asm"] = SyntaxKind.AsmKeyword, ["begin"] = SyntaxKind.BeginKeyword, ["case"] = SyntaxKind.CaseKeyword,
        ["class"] = SyntaxKind.ClassKeyword, ["const"] = SyntaxKind.ConstKeyword, ["constructor"] = SyntaxKind.ConstructorKeyword,
        ["destructor"] = SyntaxKind.DestructorKeyword, ["dispinterface"] = SyntaxKind.DispInterfaceKeyword, ["div"] = SyntaxKind.DivKeyword,
        ["do"] = SyntaxKind.DoKeyword, ["downto"] = SyntaxKind.DownToKeyword, ["else"] = SyntaxKind.ElseKeyword,
        ["end"] = SyntaxKind.EndKeyword, ["except"] = SyntaxKind.ExceptKeyword, ["exports"] = SyntaxKind.ExportsKeyword,
        ["file"] = SyntaxKind.FileKeyword, ["finalization"] = SyntaxKind.FinalizationKeyword, ["finally"] = SyntaxKind.FinallyKeyword,
        ["for"] = SyntaxKind.ForKeyword, ["function"] = SyntaxKind.FunctionKeyword, ["goto"] = SyntaxKind.GotoKeyword,
        ["if"] = SyntaxKind.IfKeyword, ["implementation"] = SyntaxKind.ImplementationKeyword, ["in"] = SyntaxKind.InKeyword,
        ["inherited"] = SyntaxKind.InheritedKeyword, ["initialization"] = SyntaxKind.InitializationKeyword, ["inline"] = SyntaxKind.InlineKeyword,
        ["interface"] = SyntaxKind.InterfaceKeyword, ["is"] = SyntaxKind.IsKeyword, ["label"] = SyntaxKind.LabelKeyword,
        ["library"] = SyntaxKind.LibraryKeyword, ["mod"] = SyntaxKind.ModKeyword, ["nil"] = SyntaxKind.NilKeyword,
        ["not"] = SyntaxKind.NotKeyword, ["object"] = SyntaxKind.ObjectKeyword, ["of"] = SyntaxKind.OfKeyword,
        ["or"] = SyntaxKind.OrKeyword, ["packed"] = SyntaxKind.PackedKeyword, ["procedure"] = SyntaxKind.ProcedureKeyword,
        ["program"] = SyntaxKind.ProgramKeyword, ["property"] = SyntaxKind.PropertyKeyword, ["raise"] = SyntaxKind.RaiseKeyword,
        ["record"] = SyntaxKind.RecordKeyword, ["repeat"] = SyntaxKind.RepeatKeyword, ["resourcestring"] = SyntaxKind.ResourceStringKeyword,
        ["set"] = SyntaxKind.SetKeyword, ["shl"] = SyntaxKind.ShlKeyword, ["shr"] = SyntaxKind.ShrKeyword,
        ["string"] = SyntaxKind.StringKeyword, ["then"] = SyntaxKind.ThenKeyword, ["threadvar"] = SyntaxKind.ThreadVarKeyword,
        ["to"] = SyntaxKind.ToKeyword, ["try"] = SyntaxKind.TryKeyword, ["type"] = SyntaxKind.TypeKeyword,
        ["unit"] = SyntaxKind.UnitKeyword, ["until"] = SyntaxKind.UntilKeyword, ["uses"] = SyntaxKind.UsesKeyword,
        ["var"] = SyntaxKind.VarKeyword, ["while"] = SyntaxKind.WhileKeyword, ["with"] = SyntaxKind.WithKeyword,
        ["xor"] = SyntaxKind.XorKeyword,
    };

    static readonly Dictionary<string, SyntaxKind> directives = new(StringComparer.OrdinalIgnoreCase)
    {
        ["absolute"] = SyntaxKind.AbsoluteKeyword, ["abstract"] = SyntaxKind.AbstractKeyword, ["align"] = SyntaxKind.AlignKeyword,
        ["assembler"] = SyntaxKind.AssemblerKeyword,
        ["at"] = SyntaxKind.AtKeyword, ["automated"] = SyntaxKind.AutomatedKeyword, ["cdecl"] = SyntaxKind.CdeclKeyword,
        ["contains"] = SyntaxKind.ContainsKeyword, ["default"] = SyntaxKind.DefaultKeyword, ["delayed"] = SyntaxKind.DelayedKeyword,
        ["deprecated"] = SyntaxKind.DeprecatedKeyword, ["dispid"] = SyntaxKind.DispIdKeyword, ["dynamic"] = SyntaxKind.DynamicKeyword,
        ["experimental"] = SyntaxKind.ExperimentalKeyword, ["export"] = SyntaxKind.ExportKeyword, ["external"] = SyntaxKind.ExternalKeyword,
        ["far"] = SyntaxKind.FarKeyword, ["final"] = SyntaxKind.FinalKeyword, ["forward"] = SyntaxKind.ForwardKeyword,
        ["helper"] = SyntaxKind.HelperKeyword, ["implements"] = SyntaxKind.ImplementsKeyword, ["index"] = SyntaxKind.IndexKeyword,
        ["local"] = SyntaxKind.LocalKeyword, ["message"] = SyntaxKind.MessageKeyword, ["name"] = SyntaxKind.NameKeyword,
        ["near"] = SyntaxKind.NearKeyword, ["nodefault"] = SyntaxKind.NoDefaultKeyword, ["noreturn"] = SyntaxKind.NoReturnKeyword,
        ["on"] = SyntaxKind.OnKeyword,
        ["operator"] = SyntaxKind.OperatorKeyword, ["out"] = SyntaxKind.OutKeyword, ["overload"] = SyntaxKind.OverloadKeyword,
        ["override"] = SyntaxKind.OverrideKeyword, ["package"] = SyntaxKind.PackageKeyword, ["partial"] = SyntaxKind.PartialKeyword, ["pascal"] = SyntaxKind.PascalKeyword,
        ["platform"] = SyntaxKind.PlatformKeyword, ["private"] = SyntaxKind.PrivateKeyword, ["protected"] = SyntaxKind.ProtectedKeyword,
        ["public"] = SyntaxKind.PublicKeyword, ["published"] = SyntaxKind.PublishedKeyword, ["read"] = SyntaxKind.ReadKeyword,
        ["readonly"] = SyntaxKind.ReadOnlyKeyword, ["reference"] = SyntaxKind.ReferenceKeyword, ["register"] = SyntaxKind.RegisterKeyword,
        ["reintroduce"] = SyntaxKind.ReintroduceKeyword, ["requires"] = SyntaxKind.RequiresKeyword, ["resident"] = SyntaxKind.ResidentKeyword,
        ["safecall"] = SyntaxKind.SafeCallKeyword, ["sealed"] = SyntaxKind.SealedKeyword, ["static"] = SyntaxKind.StaticKeyword,
        ["stdcall"] = SyntaxKind.StdCallKeyword, ["stored"] = SyntaxKind.StoredKeyword, ["strict"] = SyntaxKind.StrictKeyword,
        ["unsafe"] = SyntaxKind.UnsafeKeyword, ["varargs"] = SyntaxKind.VarArgsKeyword, ["virtual"] = SyntaxKind.VirtualKeyword,
        ["winapi"] = SyntaxKind.WinApiKeyword, ["write"] = SyntaxKind.WriteKeyword, ["writeonly"] = SyntaxKind.WriteOnlyKeyword,
        ["when"] = SyntaxKind.WhenKeyword,
    };

    /// <summary>The kind of a reserved word, or None for any other word.</summary>
    public static SyntaxKind GetReservedWordKind(string word) => reserved.TryGetValue(word, out var kind) ? kind : SyntaxKind.None;

    /// <summary>The directive a word is where the grammar expects one, or None.</summary>
    public static SyntaxKind GetDirectiveKind(string word) => directives.TryGetValue(word, out var kind) ? kind : SyntaxKind.None;

    public static bool IsReservedWord(SyntaxKind kind) => kind >= SyntaxKind.AndKeyword && kind <= SyntaxKind.XorKeyword;

    public static bool IsDirective(SyntaxKind kind) => kind >= SyntaxKind.AbsoluteKeyword && kind <= SyntaxKind.WhenKeyword;

    public static bool IsPunctuation(SyntaxKind kind) => kind >= SyntaxKind.PlusToken && kind <= SyntaxKind.AtAtToken;

    public static bool IsTrivia(SyntaxKind kind) => kind >= SyntaxKind.WhitespaceTrivia && kind <= SyntaxKind.SkippedTokensTrivia;

    public static bool IsComment(SyntaxKind kind) =>
        kind is SyntaxKind.LineCommentTrivia or SyntaxKind.BraceCommentTrivia or SyntaxKind.ParenStarCommentTrivia;

    /// <summary>The text of a punctuation token, a reserved word or a directive (in lower case), or null for any other kind.</summary>
    public static string? GetText(SyntaxKind kind)
    {
        switch (kind)
        {
            case SyntaxKind.PlusToken: return "+";
            case SyntaxKind.MinusToken: return "-";
            case SyntaxKind.AsteriskToken: return "*";
            case SyntaxKind.SlashToken: return "/";
            case SyntaxKind.EqualsToken: return "=";
            case SyntaxKind.LessThanToken: return "<";
            case SyntaxKind.GreaterThanToken: return ">";
            case SyntaxKind.LessThanEqualsToken: return "<=";
            case SyntaxKind.GreaterThanEqualsToken: return ">=";
            case SyntaxKind.LessThanGreaterThanToken: return "<>";
            case SyntaxKind.OpenBracketToken: return "[";
            case SyntaxKind.CloseBracketToken: return "]";
            case SyntaxKind.OpenParenToken: return "(";
            case SyntaxKind.CloseParenToken: return ")";
            case SyntaxKind.DotToken: return ".";
            case SyntaxKind.DotDotToken: return "..";
            case SyntaxKind.CommaToken: return ",";
            case SyntaxKind.ColonToken: return ":";
            case SyntaxKind.ColonEqualsToken: return ":=";
            case SyntaxKind.SemicolonToken: return ";";
            case SyntaxKind.CaretToken: return "^";
            case SyntaxKind.AtToken: return "@";
            case SyntaxKind.AtAtToken: return "@@";
        }
        foreach (var pair in reserved)
            if (pair.Value == kind) return pair.Key;
        foreach (var pair in directives)
            if (pair.Value == kind) return pair.Key;
        return null;
    }
}
