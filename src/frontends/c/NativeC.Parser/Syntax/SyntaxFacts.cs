// What a token's spelling says of its kind.
namespace NativeC.Caesar.Syntax;

public static class SyntaxFacts
{
    static readonly Dictionary<string, SyntaxKind> keywords = new(StringComparer.Ordinal)
    {
        ["auto"] = SyntaxKind.AutoKeyword, ["break"] = SyntaxKind.BreakKeyword, ["case"] = SyntaxKind.CaseKeyword,
        ["char"] = SyntaxKind.CharKeyword, ["const"] = SyntaxKind.ConstKeyword, ["continue"] = SyntaxKind.ContinueKeyword,
        ["default"] = SyntaxKind.DefaultKeyword, ["do"] = SyntaxKind.DoKeyword, ["double"] = SyntaxKind.DoubleKeyword,
        ["else"] = SyntaxKind.ElseKeyword, ["enum"] = SyntaxKind.EnumKeyword, ["extern"] = SyntaxKind.ExternKeyword,
        ["float"] = SyntaxKind.FloatKeyword, ["for"] = SyntaxKind.ForKeyword, ["goto"] = SyntaxKind.GotoKeyword,
        ["if"] = SyntaxKind.IfKeyword, ["inline"] = SyntaxKind.InlineKeyword, ["int"] = SyntaxKind.IntKeyword,
        ["long"] = SyntaxKind.LongKeyword, ["register"] = SyntaxKind.RegisterKeyword, ["restrict"] = SyntaxKind.RestrictKeyword,
        ["return"] = SyntaxKind.ReturnKeyword, ["short"] = SyntaxKind.ShortKeyword, ["signed"] = SyntaxKind.SignedKeyword,
        ["sizeof"] = SyntaxKind.SizeofKeyword, ["static"] = SyntaxKind.StaticKeyword, ["struct"] = SyntaxKind.StructKeyword,
        ["switch"] = SyntaxKind.SwitchKeyword, ["typedef"] = SyntaxKind.TypedefKeyword, ["union"] = SyntaxKind.UnionKeyword,
        ["unsigned"] = SyntaxKind.UnsignedKeyword, ["void"] = SyntaxKind.VoidKeyword, ["volatile"] = SyntaxKind.VolatileKeyword,
        ["while"] = SyntaxKind.WhileKeyword, ["_Alignas"] = SyntaxKind.AlignasKeyword, ["_Alignof"] = SyntaxKind.AlignofKeyword,
        ["_Atomic"] = SyntaxKind.AtomicKeyword, ["_Bool"] = SyntaxKind.BoolKeyword, ["_Complex"] = SyntaxKind.ComplexKeyword,
        ["_Generic"] = SyntaxKind.GenericKeyword, ["_Imaginary"] = SyntaxKind.ImaginaryKeyword, ["_Noreturn"] = SyntaxKind.NoreturnKeyword,
        ["_Static_assert"] = SyntaxKind.StaticAssertKeyword, ["_Thread_local"] = SyntaxKind.ThreadLocalKeyword,
    };

    /// <summary>The keyword an identifier is, or IdentifierToken.</summary>
    public static SyntaxKind KeywordKind(string text) => keywords.TryGetValue(text, out var kind) ? kind : SyntaxKind.IdentifierToken;

    public static bool IsKeyword(SyntaxKind kind) => kind is >= SyntaxKind.AutoKeyword and <= SyntaxKind.ThreadLocalKeyword;

    public static bool IsIdentifierStart(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or '_' or '$' || c >= 0x80 && (char.IsLetter(c) || char.IsSurrogate(c));

    public static bool IsIdentifierPart(char c) => IsIdentifierStart(c) || c is >= '0' and <= '9' || c >= 0x80 && char.IsLetterOrDigit(c);
}
