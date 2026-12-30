// The expressions of #if and #elif (6.10.1): integers of 64 bits, signed unless a u suffix or a too large value makes them unsigned.
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;

namespace NativeC.Caesar;

public sealed partial class Preprocessor
{
    readonly record struct Number(long Value, bool Unsigned)
    {
        public bool IsTrue => Value != 0;
        public static Number Of(bool value) => new(value ? 1 : 0, false);
    }

    // Whether a group is taken: an #if's or an #elif's expression, or an #ifdef's or an #ifndef's name.
    bool Holds(List<SyntaxToken> tokens, TextSpan span)
    {
        var name = tokens[0].ValueText;
        if (name.EndsWith("def", StringComparison.Ordinal))
        {
            if (tokens.Count < 2 || tokens[1].Kind != SyntaxKind.IdentifierToken)
            {
                Report(DiagnosticIds.BadConditional, $"#{name} needs a macro's name", tokens[0].Source, span);
                return false;
            }
            return IsDefined(tokens[1].ValueText) != name.EndsWith("ndef", StringComparison.Ordinal);
        }
        var condition = new List<SyntaxToken>();
        for (int i = 1; i < tokens.Count; i++)
        {
            var token = tokens[i];
            bool isDefined = token.ValueText == "defined", hasInclude = token.ValueText == "__has_include";
            if (token.Kind != SyntaxKind.IdentifierToken || !isDefined && !hasInclude) { condition.Add(token); continue; }
            bool parenthesized = i + 1 < tokens.Count && tokens[i + 1].Kind == SyntaxKind.OpenParenToken;
            int at = i + (parenthesized ? 2 : 1), close = at + 1;
            bool holds = false, right;
            if (isDefined)
            {
                right = at < tokens.Count && tokens[at].Kind == SyntaxKind.IdentifierToken;
                if (right) holds = IsDefined(tokens[at].ValueText);
            }
            else
            {
                while (parenthesized && close < tokens.Count && tokens[close].Kind != SyntaxKind.CloseParenToken) close++;
                var header = parenthesized ? HeaderName(tokens.GetRange(0, Math.Min(close, tokens.Count)), at, out bool quoted) : HeaderName([], 0, out quoted);
                right = header is not null;
                if (header is not null) holds = Find(header, quoted, frames.Peek().Folder) is not null;
            }
            if (!right || parenthesized && (close >= tokens.Count || tokens[close].Kind != SyntaxKind.CloseParenToken))
            {
                Report(DiagnosticIds.BadExpression, isDefined ? "'defined' needs a macro's name" : "'__has_include' needs a file's name in parentheses", token);
                return false;
            }
            condition.Add(new SyntaxToken(SyntaxKind.NumberToken, holds ? "1" : "0", holds ? "1" : "0", token.Position, token.Source));
            i = parenthesized ? close : at;
        }
        condition = Expand(condition);
        if (condition.Count == 0)
        {
            Report(DiagnosticIds.BadExpression, $"#{name} needs an expression", tokens[0].Source, span);
            return false;
        }
        expression = condition;
        expressionAt = 0;
        expressionFailed = false;
        var value = Ternary(evaluated: true);
        if (!expressionFailed && expressionAt < expression.Count) Fail(expression[expressionAt], $"unexpected '{expression[expressionAt].ValueText}' in a directive's expression");
        return !expressionFailed && value.IsTrue;
    }

    List<SyntaxToken> expression = [];
    int expressionAt;
    bool expressionFailed;

    Number Fail(SyntaxToken? at, string message)
    {
        if (!expressionFailed) Report(DiagnosticIds.BadExpression, message, at ?? expression[^1]);
        expressionFailed = true;
        expressionAt = expression.Count;
        return default;
    }

    bool Accept(SyntaxKind kind)
    {
        if (expressionAt >= expression.Count || expression[expressionAt].Kind != kind) return false;
        expressionAt++;
        return true;
    }

    // An operand that is not evaluated (6.6: the right of 0 &&, a branch not taken) may divide by zero.
    Number Ternary(bool evaluated)
    {
        var condition = Operation(1, evaluated);
        if (!Accept(SyntaxKind.QuestionToken)) return condition;
        var then = Ternary(evaluated && condition.IsTrue);
        if (!Accept(SyntaxKind.ColonToken)) return Fail(null, "':' expected in a directive's expression");
        var other = Ternary(evaluated && !condition.IsTrue);
        return new Number(condition.IsTrue ? then.Value : other.Value, then.Unsigned || other.Unsigned);
    }

    static int Precedence(SyntaxKind kind) => kind switch
    {
        SyntaxKind.BarBarToken => 1,
        SyntaxKind.AmpersandAmpersandToken => 2,
        SyntaxKind.BarToken => 3,
        SyntaxKind.CaretToken => 4,
        SyntaxKind.AmpersandToken => 5,
        SyntaxKind.EqualsEqualsToken or SyntaxKind.ExclamationEqualsToken => 6,
        SyntaxKind.LessToken or SyntaxKind.GreaterToken or SyntaxKind.LessEqualsToken or SyntaxKind.GreaterEqualsToken => 7,
        SyntaxKind.LessLessToken or SyntaxKind.GreaterGreaterToken => 8,
        SyntaxKind.PlusToken or SyntaxKind.MinusToken => 9,
        SyntaxKind.AsteriskToken or SyntaxKind.SlashToken or SyntaxKind.PercentToken => 10,
        _ => 0,
    };

    Number Operation(int least, bool evaluated)
    {
        var left = Operand(evaluated);
        while (expressionAt < expression.Count && Precedence(expression[expressionAt].Kind) is var precedence && precedence >= least && precedence > 0)
        {
            var sign = expression[expressionAt++];
            var right = Operation(precedence + 1, evaluated && !(sign.Kind == SyntaxKind.BarBarToken && left.IsTrue || sign.Kind == SyntaxKind.AmpersandAmpersandToken && !left.IsTrue));
            left = Apply(sign, left, right, evaluated);
        }
        return left;
    }

    Number Apply(SyntaxToken sign, Number a, Number b, bool evaluated)
    {
        bool unsigned = a.Unsigned || b.Unsigned;
        ulong x = (ulong)a.Value, y = (ulong)b.Value;
        int order = unsigned ? x.CompareTo(y) : a.Value.CompareTo(b.Value);
        unchecked
        {
            switch (sign.Kind)
            {
                case SyntaxKind.BarBarToken: return Number.Of(a.IsTrue || b.IsTrue);
                case SyntaxKind.AmpersandAmpersandToken: return Number.Of(a.IsTrue && b.IsTrue);
                case SyntaxKind.BarToken: return new Number(a.Value | b.Value, unsigned);
                case SyntaxKind.CaretToken: return new Number(a.Value ^ b.Value, unsigned);
                case SyntaxKind.AmpersandToken: return new Number(a.Value & b.Value, unsigned);
                case SyntaxKind.EqualsEqualsToken: return Number.Of(a.Value == b.Value);
                case SyntaxKind.ExclamationEqualsToken: return Number.Of(a.Value != b.Value);
                case SyntaxKind.LessToken: return Number.Of(order < 0);
                case SyntaxKind.GreaterToken: return Number.Of(order > 0);
                case SyntaxKind.LessEqualsToken: return Number.Of(order <= 0);
                case SyntaxKind.GreaterEqualsToken: return Number.Of(order >= 0);
                case SyntaxKind.LessLessToken: return new Number(b.Value is < 0 or > 63 ? 0 : a.Value << (int)b.Value, a.Unsigned);
                case SyntaxKind.GreaterGreaterToken:
                    int shift = b.Value is < 0 or > 63 ? 63 : (int)b.Value;
                    return new Number(a.Unsigned ? b.Value is < 0 or > 63 ? 0 : (long)(x >> shift) : a.Value >> shift, a.Unsigned);
                case SyntaxKind.PlusToken: return new Number(a.Value + b.Value, unsigned);
                case SyntaxKind.MinusToken: return new Number(a.Value - b.Value, unsigned);
                case SyntaxKind.AsteriskToken: return new Number(a.Value * b.Value, unsigned);
            }
            if (b.Value == 0) return evaluated ? Fail(sign, "division by zero in a directive's expression") : new Number(0, unsigned);
            bool divide = sign.Kind == SyntaxKind.SlashToken;
            if (unsigned) return new Number((long)(divide ? x / y : x % y), true);
            return b.Value == -1 ? new Number(divide ? -a.Value : 0, false) : new Number(divide ? a.Value / b.Value : a.Value % b.Value, false);
        }
    }

    Number Operand(bool evaluated)
    {
        if (expressionAt >= expression.Count) return Fail(null, "an operand is missing in a directive's expression");
        var token = expression[expressionAt++];
        switch (token.Kind)
        {
            case SyntaxKind.PlusToken: return Operand(evaluated);
            case SyntaxKind.MinusToken: { var value = Operand(evaluated); return new Number(unchecked(-value.Value), value.Unsigned); }
            case SyntaxKind.TildeToken: { var value = Operand(evaluated); return new Number(~value.Value, value.Unsigned); }
            case SyntaxKind.ExclamationToken: return Number.Of(!Operand(evaluated).IsTrue);
            case SyntaxKind.OpenParenToken:
                var inner = Ternary(evaluated);
                return Accept(SyntaxKind.CloseParenToken) || expressionFailed ? inner : Fail(null, "')' expected in a directive's expression");
            case SyntaxKind.IdentifierToken: return new Number(0, false);
            case SyntaxKind.NumberToken:
                if (Literals.Number(token.ValueText, out var error) is IntegerValue number && error is null)
                    return new Number(unchecked((long)number.Value), number.Unsigned || number.Value > long.MaxValue);
                return Fail(token, error ?? "a directive's expression takes integers only");
            case SyntaxKind.CharacterLiteralToken:
                var text = Literals.Characters(token.ValueText, []);
                long units = 0;
                foreach (uint unit in text.Units(text.Encoding == LiteralEncoding.Plain ? 1 : 4)) units = text.Encoding == LiteralEncoding.Plain ? units << 8 | unit : unit;
                return new Number(text.Encoding == LiteralEncoding.Plain && text.Characters.Count == 1 ? (sbyte)units : units, false);
            default: return Fail(token, $"unexpected '{token.ValueText}' in a directive's expression");
        }
    }
}
