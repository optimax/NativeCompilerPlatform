// System.Xml.XPath's extensions of System.Xml.Linq in the native core (TO-DO "M6: Binder: XPath of Include"): the XPath
// 1.0 Roslyn's <include file='...' path='...'/> selects an included file's elements with. An expression is parsed as
// .NET's XPathParser parses it, so that one .NET cannot parse throws .NET's XPathException with its message; a prefix, a
// variable or a function XPath does not have throws .NET's message for an expression that needs a namespace manager or
// an XsltContext. Location paths (every axis but the namespace axis, every node test), predicates, filters, the
// operators and XPath's core functions are evaluated over the tree as XPath 1.0 defines them, as .NET's navigator sees
// it (no text at the document's level, namespace declarations not attributes). What the core does not evaluate throws
// NotSupportedException rather than guess: id(), as .NET's navigator of a tree throws, and a string of a number that is
// not whole.
#nullable enable

namespace System.Xml.XPath
{
    using System.Collections.Generic;
    using System.Xml.Linq;
    public class XPathException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131943);
        public XPathException() : base("An XPath error has occurred.") { }
        public XPathException(string? message) : base(message) { }
        public XPathException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public static class Extensions
    {
        /// <summary>
        /// The elements an expression selects from a node, in document order, as .NET's: a node-set with another kind of
        /// node, or a value that is not a node-set, throws InvalidOperationException naming its type.
        /// </summary>
        public static IEnumerable<XElement> XPathSelectElements(this XNode node, string expression)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (expression == null) throw new ArgumentNullException(nameof(expression));
            return NativeCore.XPathEvaluator.SelectElements(node, expression);
        }

        /// <summary>The first element an expression selects from a node, or null.</summary>
        public static XElement? XPathSelectElement(this XNode node, string expression)
        {
            var elements = (List<XElement>)XPathSelectElements(node, expression);
            var first = elements.Count > 0 ? elements[0] : null;
            Object.Free(elements);
            return first;
        }
    }
}

namespace NativeCore
{
    using System.Collections.Generic;
    using System.Xml.Linq;
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Xml;
    using System.Xml.Linq;
    using System.Xml.XPath;

    enum XPathToken
    {
        Eof, Name, Axis, Number, String, Slash, SlashSlash, Dot, DotDot, LParens, RParens, LBracket, RBracket, Star, Comma, At, Dollar,
        Union, Plus, Minus, Eq, Ne, Lt, Le, Gt, Ge, Other,
    }

    /// <summary>An XPath expression's tokens, as .NET's XPathScanner reads them.</summary>
    sealed class XPathScanner
    {
        readonly string _text;
        int _pos;
        public XPathToken Kind;
        public string Name = "", Prefix = "", Literal = "";
        public double Number;
        public bool CanBeFunction;

        public XPathScanner(string text)
        {
            _text = text;
            Next();
        }

        public string Text => _text;

        public XPathException InvalidToken() => new XPathException("'" + _text + "' has an invalid token.");

        char At(int offset) => _pos + offset < _text.Length ? _text[_pos + offset] : '\0';

        static bool IsSpace(char c) => c == ' ' || c == '\t' || c == '\r' || c == '\n';

        static bool IsNameStart(char c) => c != ':' && XmlTextReaderCore.IsNameStart(c);

        static bool IsNameChar(char c) => c != ':' && XmlTextReaderCore.IsName(c);

        void SkipSpace()
        {
            while (_pos < _text.Length && IsSpace(_text[_pos])) _pos++;
        }

        string ReadNCName()
        {
            int start = _pos;
            while (_pos < _text.Length && IsNameChar(_text[_pos])) _pos++;
            return _text.Substring(start, _pos - start);
        }

        public void Next()
        {
            SkipSpace();
            CanBeFunction = false;
            Prefix = "";
            if (_pos >= _text.Length)
            {
                Kind = XPathToken.Eof;
                return;
            }
            char c = _text[_pos];
            switch (c)
            {
                case '(': Kind = XPathToken.LParens; _pos++; return;
                case ')': Kind = XPathToken.RParens; _pos++; return;
                case '[': Kind = XPathToken.LBracket; _pos++; return;
                case ']': Kind = XPathToken.RBracket; _pos++; return;
                case '@': Kind = XPathToken.At; _pos++; return;
                case ',': Kind = XPathToken.Comma; _pos++; return;
                case '$': Kind = XPathToken.Dollar; _pos++; return;
                case '|': Kind = XPathToken.Union; _pos++; return;
                case '+': Kind = XPathToken.Plus; _pos++; return;
                case '-': Kind = XPathToken.Minus; _pos++; return;
                case '=': Kind = XPathToken.Eq; _pos++; return;
                case '*': Kind = XPathToken.Star; _pos++; return;
                case '!':
                    Kind = At(1) == '=' ? XPathToken.Ne : XPathToken.Other;
                    _pos += Kind == XPathToken.Ne ? 2 : 1;
                    return;
                case '<':
                    Kind = At(1) == '=' ? XPathToken.Le : XPathToken.Lt;
                    _pos += Kind == XPathToken.Le ? 2 : 1;
                    return;
                case '>':
                    Kind = At(1) == '=' ? XPathToken.Ge : XPathToken.Gt;
                    _pos += Kind == XPathToken.Ge ? 2 : 1;
                    return;
                case '/':
                    Kind = At(1) == '/' ? XPathToken.SlashSlash : XPathToken.Slash;
                    _pos += Kind == XPathToken.SlashSlash ? 2 : 1;
                    return;
                case '.':
                    if (At(1) == '.')
                    {
                        Kind = XPathToken.DotDot;
                        _pos += 2;
                        return;
                    }
                    if (At(1) >= '0' && At(1) <= '9')
                    {
                        ScanNumber();
                        return;
                    }
                    Kind = XPathToken.Dot;
                    _pos++;
                    return;
                case '\'':
                case '"':
                {
                    int end = _pos + 1;
                    while (end < _text.Length && _text[end] != c) end++;
                    if (end >= _text.Length) throw new XPathException("This is an unclosed string.");
                    Literal = _text.Substring(_pos + 1, end - _pos - 1);
                    Kind = XPathToken.String;
                    _pos = end + 1;
                    return;
                }
            }
            if (c >= '0' && c <= '9')
            {
                ScanNumber();
                return;
            }
            if (!IsNameStart(c))
            {
                // A char no token begins with is a token of its own, which the parser finds where it cannot be, as .NET's.
                Kind = XPathToken.Other;
                _pos++;
                return;
            }
            Name = ReadNCName();
            if (At(0) == ':' && At(1) != ':')
            {
                // A qualified name, or a prefix's every name.
                _pos++;
                Prefix = Name;
                if (At(0) == '*')
                {
                    _pos++;
                    Name = "*";
                }
                else if (IsNameStart(At(0))) Name = ReadNCName();
                else throw InvalidToken();
            }
            SkipSpace();
            if (Prefix.Length == 0 && At(0) == ':' && At(1) == ':')
            {
                _pos += 2;
                Kind = XPathToken.Axis;
                return;
            }
            CanBeFunction = At(0) == '(';
            Kind = XPathToken.Name;
        }

        /// <summary>Digits with a fraction or without, or a fraction alone: its value as .NET's XPath reads it.</summary>
        void ScanNumber()
        {
            int start = _pos;
            while (_pos < _text.Length && _text[_pos] >= '0' && _text[_pos] <= '9') _pos++;
            if (_pos < _text.Length && _text[_pos] == '.')
            {
                _pos++;
                while (_pos < _text.Length && _text[_pos] >= '0' && _text[_pos] <= '9') _pos++;
            }
            Number = XPathEvaluator.ParseNumber(_text.Substring(start, _pos - start));
            Kind = XPathToken.Number;
        }
    }

    enum XPathOp
    {
        Or, And, Eq, Ne, Lt, Le, Gt, Ge, Add, Sub, Mul, Div, Mod, Negate, Union, Root, Step, Filter, Literal, Number, Function, Variable,
    }

    enum XPathAxis
    {
        Ancestor, AncestorOrSelf, Attribute, Child, Descendant, DescendantOrSelf, Following, FollowingSibling, Namespace, Parent, Preceding,
        PrecedingSibling, Self,
    }

    enum XPathTest { Name, Star, Node, Text, Comment, Instruction }

    /// <summary>A node of an expression's syntax tree: an operator and its operands, a step, a filter, a function call or a value. The tree's nodes are freed together (XPathTree).</summary>
    sealed class XPathAst
    {
        public XPathOp Op;
        public XPathAst? Left, Right;
        public readonly List<XPathAst> Items = new List<XPathAst>();
        public string Name = "", Prefix = "", Literal = "";
        public double Number;
        public XPathAxis Axis;
        public XPathTest Test;

        public XPathAst(XPathOp op)
        {
            Op = op;
        }

        ~XPathAst()
        {
            Object.Free(Items);
        }
    }

    /// <summary>A parsed expression: its root and every node the parse made, which it frees.</summary>
    sealed class XPathTree
    {
        public readonly XPathAst Root;
        readonly List<XPathAst> _nodes;

        public XPathTree(XPathAst root, List<XPathAst> nodes)
        {
            Root = root;
            _nodes = nodes;
        }

        ~XPathTree()
        {
            for (int i = 0; i < _nodes.Count; i++) Object.Free(_nodes[i]);
            Object.Free(_nodes);
        }
    }

    /// <summary>An expression parsed as .NET's XPathParser parses it, with its errors.</summary>
    sealed class XPathParser
    {
        readonly XPathScanner _scanner;
        readonly List<XPathAst> _made = new List<XPathAst>();

        XPathParser(XPathScanner scanner)
        {
            _scanner = scanner;
        }

        /// <summary>An expression's tree; .NET's XPathException for one .NET's parser cannot parse.</summary>
        public static XPathTree Parse(string text)
        {
            var scanner = new XPathScanner(text);
            var parser = new XPathParser(scanner);
            XPathTree tree;
            try
            {
                var root = parser.ParseExpr();
                if (scanner.Kind != XPathToken.Eof) throw scanner.InvalidToken();
                tree = new XPathTree(root, parser._made);
            }
            catch
            {
                for (int i = 0; i < parser._made.Count; i++) Object.Free(parser._made[i]);
                Object.Free(parser._made);
                throw;
            }
            finally
            {
                Object.Free(scanner);
                Object.Free(parser);
            }
            return tree;
        }

        XPathAst New(XPathOp op)
        {
            var ast = new XPathAst(op);
            _made.Add(ast);
            return ast;
        }

        XPathAst Binary(XPathOp op, XPathAst left, XPathAst right)
        {
            var ast = New(op);
            ast.Left = left;
            ast.Right = right;
            return ast;
        }

        void Pass(XPathToken kind)
        {
            if (_scanner.Kind != kind) throw _scanner.InvalidToken();
            _scanner.Next();
        }

        bool IsOperator(string name) => _scanner.Kind == XPathToken.Name && _scanner.Prefix.Length == 0 && _scanner.Name == name;

        XPathAst ParseExpr() => ParseOr();

        XPathAst ParseOr()
        {
            var left = ParseAnd();
            while (IsOperator("or"))
            {
                _scanner.Next();
                left = Binary(XPathOp.Or, left, ParseAnd());
            }
            return left;
        }

        XPathAst ParseAnd()
        {
            var left = ParseEquality();
            while (IsOperator("and"))
            {
                _scanner.Next();
                left = Binary(XPathOp.And, left, ParseEquality());
            }
            return left;
        }

        XPathAst ParseEquality()
        {
            var left = ParseRelational();
            while (_scanner.Kind is XPathToken.Eq or XPathToken.Ne)
            {
                var op = _scanner.Kind == XPathToken.Eq ? XPathOp.Eq : XPathOp.Ne;
                _scanner.Next();
                left = Binary(op, left, ParseRelational());
            }
            return left;
        }

        XPathAst ParseRelational()
        {
            var left = ParseAdditive();
            while (_scanner.Kind is XPathToken.Lt or XPathToken.Le or XPathToken.Gt or XPathToken.Ge)
            {
                var op = _scanner.Kind == XPathToken.Lt ? XPathOp.Lt : _scanner.Kind == XPathToken.Le ? XPathOp.Le : _scanner.Kind == XPathToken.Gt ? XPathOp.Gt : XPathOp.Ge;
                _scanner.Next();
                left = Binary(op, left, ParseAdditive());
            }
            return left;
        }

        XPathAst ParseAdditive()
        {
            var left = ParseMultiplicative();
            while (_scanner.Kind is XPathToken.Plus or XPathToken.Minus)
            {
                var op = _scanner.Kind == XPathToken.Plus ? XPathOp.Add : XPathOp.Sub;
                _scanner.Next();
                left = Binary(op, left, ParseMultiplicative());
            }
            return left;
        }

        XPathAst ParseMultiplicative()
        {
            var left = ParseUnary();
            while (_scanner.Kind == XPathToken.Star || IsOperator("div") || IsOperator("mod"))
            {
                var op = _scanner.Kind == XPathToken.Star ? XPathOp.Mul : _scanner.Name == "div" ? XPathOp.Div : XPathOp.Mod;
                _scanner.Next();
                left = Binary(op, left, ParseUnary());
            }
            return left;
        }

        XPathAst ParseUnary()
        {
            if (_scanner.Kind != XPathToken.Minus) return ParseUnion();
            _scanner.Next();
            var negate = New(XPathOp.Negate);
            negate.Left = ParseUnary();
            return negate;
        }

        XPathAst ParseUnion()
        {
            var left = ParsePath();
            while (_scanner.Kind == XPathToken.Union)
            {
                _scanner.Next();
                left = Binary(XPathOp.Union, left, ParsePath());
            }
            return left;
        }

        static bool IsNodeType(string name) => name is "node" or "text" or "comment" or "processing-instruction";

        bool IsPrimary() => _scanner.Kind is XPathToken.String or XPathToken.Number or XPathToken.Dollar or XPathToken.LParens
            || _scanner.Kind == XPathToken.Name && _scanner.CanBeFunction && !(_scanner.Prefix.Length == 0 && IsNodeType(_scanner.Name));

        XPathAst ParsePath()
        {
            if (!IsPrimary()) return ParseLocationPath();
            var filter = ParseFilter();
            if (_scanner.Kind == XPathToken.Slash)
            {
                _scanner.Next();
                return ParseRelativeLocationPath(filter);
            }
            if (_scanner.Kind == XPathToken.SlashSlash)
            {
                _scanner.Next();
                return ParseRelativeLocationPath(DescendantOrSelf(filter));
            }
            return filter;
        }

        XPathAst DescendantOrSelf(XPathAst? input) => StepOf(input, XPathAxis.DescendantOrSelf, XPathTest.Node);

        XPathAst StepOf(XPathAst? input, XPathAxis axis, XPathTest test)
        {
            var step = New(XPathOp.Step);
            step.Left = input;
            step.Axis = axis;
            step.Test = test;
            return step;
        }

        XPathAst ParseFilter()
        {
            var primary = ParsePrimary();
            if (_scanner.Kind != XPathToken.LBracket) return primary;
            var filter = New(XPathOp.Filter);
            filter.Left = primary;
            while (_scanner.Kind == XPathToken.LBracket) filter.Items.Add(ParsePredicate());
            return filter;
        }

        XPathAst ParsePredicate()
        {
            Pass(XPathToken.LBracket);
            var predicate = ParseExpr();
            Pass(XPathToken.RBracket);
            return predicate;
        }

        XPathAst ParsePrimary()
        {
            switch (_scanner.Kind)
            {
                case XPathToken.String:
                {
                    var literal = New(XPathOp.Literal);
                    literal.Literal = _scanner.Literal;
                    _scanner.Next();
                    return literal;
                }
                case XPathToken.Number:
                {
                    var number = New(XPathOp.Number);
                    number.Number = _scanner.Number;
                    _scanner.Next();
                    return number;
                }
                case XPathToken.Dollar:
                {
                    _scanner.Next();
                    if (_scanner.Kind != XPathToken.Name) throw _scanner.InvalidToken();
                    var variable = New(XPathOp.Variable);
                    variable.Name = _scanner.Name;
                    variable.Prefix = _scanner.Prefix;
                    _scanner.Next();
                    return variable;
                }
                case XPathToken.LParens:
                {
                    _scanner.Next();
                    var inner = ParseExpr();
                    Pass(XPathToken.RParens);
                    return inner;
                }
                default:
                {
                    var call = New(XPathOp.Function);
                    call.Name = _scanner.Name;
                    call.Prefix = _scanner.Prefix;
                    _scanner.Next();
                    Pass(XPathToken.LParens);
                    if (_scanner.Kind != XPathToken.RParens)
                    {
                        call.Items.Add(ParseExpr());
                        while (_scanner.Kind == XPathToken.Comma)
                        {
                            _scanner.Next();
                            call.Items.Add(ParseExpr());
                        }
                    }
                    Pass(XPathToken.RParens);
                    if (call.Prefix.Length == 0) CheckArity(call);
                    return call;
                }
            }
        }

        /// <summary>A core function called with a number of arguments it does not take throws .NET's message.</summary>
        void CheckArity(XPathAst call)
        {
            int n = call.Items.Count, min, max;
            switch (call.Name)
            {
                case "last": case "position": case "true": case "false": min = max = 0; break;
                case "count": case "id": case "boolean": case "not": case "lang": case "sum": case "floor": case "ceiling": case "round": min = max = 1; break;
                case "local-name": case "namespace-uri": case "name": case "string": case "string-length": case "normalize-space": case "number": min = 0; max = 1; break;
                case "concat": min = 2; max = int.MaxValue; break;
                case "starts-with": case "contains": case "substring-before": case "substring-after": min = max = 2; break;
                case "substring": min = 2; max = 3; break;
                case "translate": min = max = 3; break;
                default: return;
            }
            if (n < min || n > max) throw new XPathException("Function '" + call.Name + "' in '" + _scanner.Text + "' has an invalid number of arguments.");
        }

        XPathAst ParseLocationPath()
        {
            if (_scanner.Kind == XPathToken.Slash)
            {
                _scanner.Next();
                var root = New(XPathOp.Root);
                if (_scanner.Kind is XPathToken.Dot or XPathToken.DotDot or XPathToken.At or XPathToken.Axis or XPathToken.Star or XPathToken.Name)
                    return ParseRelativeLocationPath(root);
                return root;
            }
            if (_scanner.Kind == XPathToken.SlashSlash)
            {
                _scanner.Next();
                return ParseRelativeLocationPath(DescendantOrSelf(New(XPathOp.Root)));
            }
            return ParseRelativeLocationPath(null);
        }

        XPathAst ParseRelativeLocationPath(XPathAst? input)
        {
            var path = ParseStep(input);
            while (true)
            {
                if (_scanner.Kind == XPathToken.SlashSlash)
                {
                    _scanner.Next();
                    path = ParseStep(DescendantOrSelf(path));
                }
                else if (_scanner.Kind == XPathToken.Slash)
                {
                    _scanner.Next();
                    path = ParseStep(path);
                }
                else return path;
            }
        }

        XPathAst ParseStep(XPathAst? input)
        {
            if (_scanner.Kind == XPathToken.Dot)
            {
                _scanner.Next();
                return StepOf(input, XPathAxis.Self, XPathTest.Node);
            }
            if (_scanner.Kind == XPathToken.DotDot)
            {
                _scanner.Next();
                return StepOf(input, XPathAxis.Parent, XPathTest.Node);
            }
            var axis = XPathAxis.Child;
            if (_scanner.Kind == XPathToken.At)
            {
                axis = XPathAxis.Attribute;
                _scanner.Next();
            }
            else if (_scanner.Kind == XPathToken.Axis)
            {
                axis = AxisOf(_scanner.Name);
                _scanner.Next();
            }
            var step = StepOf(input, axis, XPathTest.Name);
            ParseNodeTest(step);
            while (_scanner.Kind == XPathToken.LBracket) step.Items.Add(ParsePredicate());
            return step;
        }

        XPathAxis AxisOf(string name)
        {
            switch (name)
            {
                case "ancestor": return XPathAxis.Ancestor;
                case "ancestor-or-self": return XPathAxis.AncestorOrSelf;
                case "attribute": return XPathAxis.Attribute;
                case "child": return XPathAxis.Child;
                case "descendant": return XPathAxis.Descendant;
                case "descendant-or-self": return XPathAxis.DescendantOrSelf;
                case "following": return XPathAxis.Following;
                case "following-sibling": return XPathAxis.FollowingSibling;
                case "namespace": return XPathAxis.Namespace;
                case "parent": return XPathAxis.Parent;
                case "preceding": return XPathAxis.Preceding;
                case "preceding-sibling": return XPathAxis.PrecedingSibling;
                case "self": return XPathAxis.Self;
                default: throw _scanner.InvalidToken();
            }
        }

        /// <summary>A name, a prefix's every name, *, or a node type's test; anything else is not a node-set, as .NET says.</summary>
        void ParseNodeTest(XPathAst step)
        {
            if (_scanner.Kind == XPathToken.Star)
            {
                step.Test = XPathTest.Star;
                _scanner.Next();
                return;
            }
            if (_scanner.Kind != XPathToken.Name) throw new XPathException("Expression must evaluate to a node-set.");
            if (_scanner.CanBeFunction && _scanner.Prefix.Length == 0 && IsNodeType(_scanner.Name))
            {
                step.Test = _scanner.Name switch { "node" => XPathTest.Node, "text" => XPathTest.Text, "comment" => XPathTest.Comment, _ => XPathTest.Instruction };
                _scanner.Next();
                Pass(XPathToken.LParens);
                if (step.Test == XPathTest.Instruction && _scanner.Kind == XPathToken.String)
                {
                    step.Literal = _scanner.Literal;
                    _scanner.Next();
                }
                Pass(XPathToken.RParens);
                return;
            }
            step.Test = _scanner.Name == "*" ? XPathTest.Star : XPathTest.Name;
            step.Name = _scanner.Name;
            step.Prefix = _scanner.Prefix;
            _scanner.Next();
        }
    }

    /// <summary>An XPath value: a node-set in document order (which it owns), a number, a string or a boolean.</summary>
    struct XPathValue
    {
        public int Kind;
        public List<XObject>? Nodes;
        public double Number;
        public string Text;
        public bool Boolean;

        public const int NodeSet = 0, Numeric = 1, Textual = 2, Logical = 3;

        public static XPathValue Of(List<XObject> nodes) => new XPathValue { Kind = NodeSet, Nodes = nodes, Text = "" };
        public static XPathValue Of(double number) => new XPathValue { Kind = Numeric, Number = number, Text = "" };
        public static XPathValue Of(string text) => new XPathValue { Kind = Textual, Text = text };
        public static XPathValue Of(bool boolean) => new XPathValue { Kind = Logical, Boolean = boolean, Text = "" };
    }

    /// <summary>An expression evaluated over a tree, as XPath 1.0 defines it and .NET's navigator of a tree sees the tree.</summary>
    sealed class XPathEvaluator
    {
        const string NeedsContext = "Namespace Manager or XsltContext needed. This query has a prefix, variable, or user-defined function.";
        readonly XObject _root;
        readonly List<XObject> _all = new List<XObject>();
        readonly Dictionary<XObject, int> _order = new Dictionary<XObject, int>();

        XPathEvaluator(XObject root)
        {
            _root = root;
            Walk(root);
        }

        /// <summary>The elements an expression selects from a node, in a list the caller owns.</summary>
        public static List<XElement> SelectElements(XNode node, string expression)
        {
            var tree = XPathParser.Parse(expression);
            var ast = tree.Root;
            XPathEvaluator? evaluator = null;
            XPathValue value = default;
            var elements = new List<XElement>();
            try
            {
                CheckResolvable(ast);
                XObject root = node;
                while (root._parent != null) root = root._parent;
                evaluator = new XPathEvaluator(root);
                value = evaluator.Evaluate(ast, node, 1, 1);
                if (value.Kind != XPathValue.NodeSet)
                    throw new InvalidOperationException("The XPath expression evaluated to unexpected type " + (value.Kind == XPathValue.Numeric ? "System.Double" : value.Kind == XPathValue.Textual ? "System.String" : "System.Boolean") + ".");
                var nodes = value.Nodes!;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var element = nodes[i] as XElement;
                    if (element == null) throw new InvalidOperationException("The XPath expression evaluated to unexpected type " + TypeName(nodes[i]) + ".");
                    elements.Add(element);
                }
            }
            catch
            {
                Object.Free(elements);
                throw;
            }
            finally
            {
                Release(value);
                Object.Free(evaluator);
                Object.Free(tree);
            }
            return elements;
        }

        static string TypeName(XObject o)
        {
            if (o is XDocument) return "System.Xml.Linq.XDocument";
            if (o is XAttribute) return "System.Xml.Linq.XAttribute";
            if (o is XCData) return "System.Xml.Linq.XCData";
            if (o is XText) return "System.Xml.Linq.XText";
            if (o is XComment) return "System.Xml.Linq.XComment";
            if (o is XProcessingInstruction) return "System.Xml.Linq.XProcessingInstruction";
            return "System.Xml.Linq.XElement";
        }

        /// <summary>A prefix, a variable or a function XPath does not have needs a context .NET's call has not: .NET's error.</summary>
        static void CheckResolvable(XPathAst ast)
        {
            if (ast.Op == XPathOp.Variable || ast.Prefix.Length > 0 || ast.Op == XPathOp.Function && !IsCoreFunction(ast.Name)) throw new XPathException(NeedsContext);
            if (ast.Left != null) CheckResolvable(ast.Left);
            if (ast.Right != null) CheckResolvable(ast.Right);
            for (int i = 0; i < ast.Items.Count; i++) CheckResolvable(ast.Items[i]);
        }

        static bool IsCoreFunction(string name) => name is "last" or "position" or "count" or "id" or "local-name" or "namespace-uri" or "name" or "string"
            or "concat" or "starts-with" or "contains" or "substring-before" or "substring-after" or "substring" or "string-length" or "normalize-space"
            or "translate" or "boolean" or "not" or "true" or "false" or "lang" or "number" or "sum" or "floor" or "ceiling" or "round";

        static void Release(XPathValue value) => Object.Free(value.Nodes);

        // ----- The tree as XPath sees it -----

        /// <summary>Every node in document order, an element's attributes after it (not its namespace declarations), with their places.</summary>
        void Walk(XObject node)
        {
            _order.Add(node, _all.Count);
            _all.Add(node);
            if (node is XElement element)
                for (int i = 0; i < element._attributes.Count; i++)
                    if (!element._attributes[i].IsNamespaceDeclaration)
                    {
                        _order.Add(element._attributes[i], _all.Count);
                        _all.Add(element._attributes[i]);
                    }
            if (node is XContainer container)
                for (int i = 0; i < container._nodes.Count; i++)
                    if (Visible(container._nodes[i])) Walk(container._nodes[i]);
        }

        /// <summary>Whether XPath sees a node: not text at the document's level, as .NET's navigator does not.</summary>
        static bool Visible(XNode node) => !(node._parent is XDocument && node is XText);

        static bool IsAncestorOf(XObject ancestor, XObject node)
        {
            for (var n = node._parent; n != null; n = n._parent)
                if ((object)n == ancestor) return true;
            return false;
        }

        /// <summary>The nodes of an axis from a node, nearest first: document order for a forward axis, its reverse for a reverse one.</summary>
        List<XObject> AxisNodes(XObject node, XPathAxis axis)
        {
            var nodes = new List<XObject>();
            switch (axis)
            {
                case XPathAxis.Self:
                    nodes.Add(node);
                    break;
                case XPathAxis.Parent:
                    if (node._parent != null) nodes.Add(node._parent);
                    break;
                case XPathAxis.Ancestor:
                case XPathAxis.AncestorOrSelf:
                    if (axis == XPathAxis.AncestorOrSelf) nodes.Add(node);
                    for (var n = node._parent; n != null; n = n._parent) nodes.Add(n);
                    break;
                case XPathAxis.Attribute:
                    if (node is XElement element)
                        for (int i = 0; i < element._attributes.Count; i++)
                            if (!element._attributes[i].IsNamespaceDeclaration) nodes.Add(element._attributes[i]);
                    break;
                case XPathAxis.Child:
                    if (node is XContainer container)
                        for (int i = 0; i < container._nodes.Count; i++)
                            if (Visible(container._nodes[i])) nodes.Add(container._nodes[i]);
                    break;
                case XPathAxis.Descendant:
                case XPathAxis.DescendantOrSelf:
                {
                    if (axis == XPathAxis.DescendantOrSelf) nodes.Add(node);
                    if (node is XAttribute) break;
                    int at = _order[node];
                    for (int i = at + 1; i < _all.Count && IsAncestorOf(node, _all[i]); i++)
                        if (!(_all[i] is XAttribute)) nodes.Add(_all[i]);
                    break;
                }
                case XPathAxis.FollowingSibling:
                case XPathAxis.PrecedingSibling:
                {
                    if (node is XAttribute || node._parent == null) break;
                    var siblings = node._parent._nodes;
                    int at = siblings.IndexOf((XNode)node);
                    if (axis == XPathAxis.FollowingSibling)
                    {
                        for (int i = at + 1; i < siblings.Count; i++)
                            if (Visible(siblings[i])) nodes.Add(siblings[i]);
                    }
                    else
                        for (int i = at - 1; i >= 0; i--)
                            if (Visible(siblings[i])) nodes.Add(siblings[i]);
                    break;
                }
                case XPathAxis.Following:
                {
                    // After the node and its descendants in document order; an attribute's following starts at its element's children.
                    var from = node is XAttribute ? node._parent! : node;
                    for (int i = _order[node] + 1; i < _all.Count; i++)
                        if (!(_all[i] is XAttribute) && !IsAncestorOf(from, _all[i])) nodes.Add(_all[i]);
                    break;
                }
                case XPathAxis.Preceding:
                {
                    var from = node is XAttribute ? node._parent! : node;
                    for (int i = _order[from] - 1; i >= 0; i--)
                        if (!(_all[i] is XAttribute) && !IsAncestorOf(_all[i], from)) nodes.Add(_all[i]);
                    break;
                }
                case XPathAxis.Namespace:
                    break;
            }
            return nodes;
        }

        static bool Matches(XObject node, XPathAst step)
        {
            bool principal = step.Axis == XPathAxis.Attribute ? node is XAttribute : node is XElement;
            switch (step.Test)
            {
                case XPathTest.Node:
                    return step.Axis != XPathAxis.Attribute || node is XAttribute;
                case XPathTest.Star:
                    return principal;
                case XPathTest.Text:
                    return node is XText;
                case XPathTest.Comment:
                    return node is XComment;
                case XPathTest.Instruction:
                    return node is XProcessingInstruction pi && (step.Literal.Length == 0 || pi.Target == step.Literal);
                default:
                    if (!principal) return false;
                    var name = node is XElement element ? element.Name : ((XAttribute)node).Name;
                    return name.LocalName == step.Name && name.NamespaceName.Length == 0;
            }
        }

        /// <summary>The nodes marked, in document order.</summary>
        List<XObject> InOrder(bool[] marked)
        {
            var nodes = new List<XObject>();
            for (int i = 0; i < marked.Length; i++)
                if (marked[i]) nodes.Add(_all[i]);
            return nodes;
        }

        /// <summary>The nodes a predicate keeps: a number keeps the node at that position, any other value the nodes it is true for.</summary>
        List<XObject> Filter(List<XObject> nodes, XPathAst predicate)
        {
            var kept = new List<XObject>();
            try
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    var value = Evaluate(predicate, nodes[i], i + 1, nodes.Count);
                    bool keep = value.Kind == XPathValue.Numeric ? value.Number == i + 1 : ToBoolean(value);
                    Release(value);
                    if (keep) kept.Add(nodes[i]);
                }
            }
            catch
            {
                Object.Free(kept);
                throw;
            }
            return kept;
        }

        XPathValue Step(XPathAst step, XObject context, int position, int size)
        {
            var inputs = step.Left == null ? null : NodeSet(Evaluate(step.Left, context, position, size));
            var marked = new bool[_all.Count];
            try
            {
                int count = inputs == null ? 1 : inputs.Count;
                for (int k = 0; k < count; k++)
                {
                    var from = inputs == null ? context : inputs[k];
                    var axis = AxisNodes(from, step.Axis);
                    var candidates = new List<XObject>();
                    for (int i = 0; i < axis.Count; i++)
                        if (Matches(axis[i], step)) candidates.Add(axis[i]);
                    Object.Free(axis);
                    try
                    {
                        for (int p = 0; p < step.Items.Count; p++)
                        {
                            var kept = Filter(candidates, step.Items[p]);
                            Object.Free(candidates);
                            candidates = kept;
                        }
                        for (int i = 0; i < candidates.Count; i++) marked[_order[candidates[i]]] = true;
                    }
                    finally
                    {
                        Object.Free(candidates);
                    }
                }
            }
            finally
            {
                Object.Free(inputs);
            }
            return XPathValue.Of(InOrder(marked));
        }

        /// <summary>A node-set the caller owns, else .NET's error for a value used as one.</summary>
        List<XObject> NodeSet(XPathValue value)
        {
            if (value.Kind == XPathValue.NodeSet) return value.Nodes!;
            throw new XPathException("Expression must evaluate to a node-set.");
        }

        XPathValue Evaluate(XPathAst ast, XObject context, int position, int size)
        {
            switch (ast.Op)
            {
                case XPathOp.Root:
                {
                    var nodes = new List<XObject>();
                    nodes.Add(_root);
                    return XPathValue.Of(nodes);
                }
                case XPathOp.Step:
                    return Step(ast, context, position, size);
                case XPathOp.Filter:
                {
                    var nodes = NodeSet(Evaluate(ast.Left!, context, position, size));
                    try
                    {
                        for (int p = 0; p < ast.Items.Count; p++)
                        {
                            var kept = Filter(nodes, ast.Items[p]);
                            Object.Free(nodes);
                            nodes = kept;
                        }
                    }
                    catch
                    {
                        Object.Free(nodes);
                        throw;
                    }
                    return XPathValue.Of(nodes);
                }
                case XPathOp.Union:
                {
                    var left = NodeSet(Evaluate(ast.Left!, context, position, size));
                    List<XObject> right;
                    try
                    {
                        right = NodeSet(Evaluate(ast.Right!, context, position, size));
                    }
                    catch
                    {
                        Object.Free(left);
                        throw;
                    }
                    var marked = new bool[_all.Count];
                    for (int i = 0; i < left.Count; i++) marked[_order[left[i]]] = true;
                    for (int i = 0; i < right.Count; i++) marked[_order[right[i]]] = true;
                    Object.Free(left);
                    Object.Free(right);
                    return XPathValue.Of(InOrder(marked));
                }
                case XPathOp.Literal:
                    return XPathValue.Of(ast.Literal);
                case XPathOp.Number:
                    return XPathValue.Of(ast.Number);
                case XPathOp.Or:
                {
                    if (Truth(ast.Left!, context, position, size)) return XPathValue.Of(true);
                    return XPathValue.Of(Truth(ast.Right!, context, position, size));
                }
                case XPathOp.And:
                {
                    if (!Truth(ast.Left!, context, position, size)) return XPathValue.Of(false);
                    return XPathValue.Of(Truth(ast.Right!, context, position, size));
                }
                case XPathOp.Eq:
                case XPathOp.Ne:
                case XPathOp.Lt:
                case XPathOp.Le:
                case XPathOp.Gt:
                case XPathOp.Ge:
                {
                    var left = Evaluate(ast.Left!, context, position, size);
                    XPathValue right;
                    try
                    {
                        right = Evaluate(ast.Right!, context, position, size);
                    }
                    catch
                    {
                        Release(left);
                        throw;
                    }
                    bool result = Compare(ast.Op, left, right);
                    Release(left);
                    Release(right);
                    return XPathValue.Of(result);
                }
                case XPathOp.Add:
                case XPathOp.Sub:
                case XPathOp.Mul:
                case XPathOp.Div:
                case XPathOp.Mod:
                {
                    double a = NumberOf(ast.Left!, context, position, size), b = NumberOf(ast.Right!, context, position, size);
                    return XPathValue.Of(ast.Op switch { XPathOp.Add => a + b, XPathOp.Sub => a - b, XPathOp.Mul => a * b, XPathOp.Div => a / b, _ => Remainder(a, b) });
                }
                case XPathOp.Negate:
                    return XPathValue.Of(-NumberOf(ast.Left!, context, position, size));
                case XPathOp.Function:
                    return Call(ast, context, position, size);
                default:
                    throw new XPathException(NeedsContext);
            }
        }

        bool Truth(XPathAst ast, XObject context, int position, int size)
        {
            var value = Evaluate(ast, context, position, size);
            bool truth = ToBoolean(value);
            Release(value);
            return truth;
        }

        double NumberOf(XPathAst ast, XObject context, int position, int size)
        {
            var value = Evaluate(ast, context, position, size);
            double number = ToNumber(value);
            Release(value);
            return number;
        }

        string StringOf(XPathAst ast, XObject context, int position, int size)
        {
            var value = Evaluate(ast, context, position, size);
            string text = ToText(value);
            Release(value);
            return text;
        }

        // ----- Conversions, as XPath 1.0 defines them -----

        static bool ToBoolean(XPathValue v) => v.Kind switch
        {
            XPathValue.NodeSet => v.Nodes!.Count > 0,
            XPathValue.Numeric => v.Number != 0 && v.Number == v.Number,
            XPathValue.Textual => v.Text.Length > 0,
            _ => v.Boolean,
        };

        static double ToNumber(XPathValue v) => v.Kind switch
        {
            XPathValue.NodeSet => ParseNumber(ToText(v)),
            XPathValue.Numeric => v.Number,
            XPathValue.Textual => ParseNumber(v.Text),
            _ => v.Boolean ? 1 : 0,
        };

        static string ToText(XPathValue v) => v.Kind switch
        {
            XPathValue.NodeSet => v.Nodes!.Count > 0 ? StringValue(v.Nodes[0]) : "",
            XPathValue.Numeric => NumberText(v.Number),
            XPathValue.Textual => v.Text,
            _ => v.Boolean ? "true" : "false",
        };

        /// <summary>A node's string-value: an element's or a document's text below it, an attribute's or a text node's value.</summary>
        static string StringValue(XObject node) => node switch
        {
            XAttribute a => a.Value,
            XText t => t.Value,
            XComment c => c.Value,
            XProcessingInstruction pi => pi.Data,
            XElement e => e.Value,
            _ => TextBelow((XContainer)node),
        };

        static string TextBelow(XContainer container)
        {
            var text = new StringBuilder();
            foreach (var node in container.DescendantNodes())
                if (node is XText t && Visible(t)) text.Append(t.Value);
            var value = text.ToString();
            Object.Free(text);
            return value;
        }

        /// <summary>A number's string as XPath writes it: a whole number's digits; NaN and the infinities by name. A fraction is not done.</summary>
        static string NumberText(double d)
        {
            if (d != d) return "NaN";
            if (d == double.PositiveInfinity) return "Infinity";
            if (d == double.NegativeInfinity) return "-Infinity";
            if (d == 0) return "0";
            if (d > -1e15 && d < 1e15 && d == (long)d) return ((long)d).ToString();
            throw new NotSupportedException("The native core does not write an XPath number that is not a whole number below 10^15 as a string.");
        }

        /// <summary>A string as XPath reads a number: optional white space around an optional '-' and digits with a fraction or not; else NaN.</summary>
        public static double ParseNumber(string text)
        {
            int i = 0, end = text.Length;
            while (i < end && IsSpace(text[i])) i++;
            while (end > i && IsSpace(text[end - 1])) end--;
            bool negative = i < end && text[i] == '-';
            if (negative) i++;
            if (i >= end) return double.NaN;
            double value = 0;
            int digits = 0;
            while (i < end && text[i] >= '0' && text[i] <= '9')
            {
                value = value * 10 + (text[i] - '0');
                i++;
                digits++;
            }
            if (i < end && text[i] == '.')
            {
                i++;
                double scale = 1;
                long fraction = 0;
                int fractionDigits = 0;
                while (i < end && text[i] >= '0' && text[i] <= '9')
                {
                    if (fractionDigits < 18)
                    {
                        fraction = fraction * 10 + (text[i] - '0');
                        scale *= 10;
                        fractionDigits++;
                    }
                    i++;
                    digits++;
                }
                value += fraction / scale;
            }
            if (i != end || digits == 0) return double.NaN;
            return negative ? -value : value;
        }

        static bool IsSpace(char c) => c == ' ' || c == '\t' || c == '\r' || c == '\n';

        static bool CompareAtoms(XPathOp op, XPathValue a, XPathValue b)
        {
            if (op is XPathOp.Eq or XPathOp.Ne)
            {
                bool equal;
                if (a.Kind == XPathValue.Logical || b.Kind == XPathValue.Logical) equal = ToBoolean(a) == ToBoolean(b);
                else if (a.Kind == XPathValue.Numeric || b.Kind == XPathValue.Numeric) equal = ToNumber(a) == ToNumber(b);
                else equal = ToText(a) == ToText(b);
                return op == XPathOp.Eq ? equal : !equal;
            }
            double x = ToNumber(a), y = ToNumber(b);
            return op switch { XPathOp.Lt => x < y, XPathOp.Le => x <= y, XPathOp.Gt => x > y, _ => x >= y };
        }

        static XPathOp Swapped(XPathOp op) => op switch { XPathOp.Lt => XPathOp.Gt, XPathOp.Le => XPathOp.Ge, XPathOp.Gt => XPathOp.Lt, XPathOp.Ge => XPathOp.Le, _ => op };

        /// <summary>A comparison: of node-sets, whether one node's string-value (or its number) compares so with the other side's.</summary>
        static bool Compare(XPathOp op, XPathValue a, XPathValue b)
        {
            if (a.Kind != XPathValue.NodeSet && b.Kind != XPathValue.NodeSet) return CompareAtoms(op, a, b);
            if (a.Kind != XPathValue.NodeSet) return Compare(Swapped(op), b, a);
            var nodes = a.Nodes!;
            if (b.Kind == XPathValue.NodeSet)
            {
                for (int i = 0; i < nodes.Count; i++)
                    for (int j = 0; j < b.Nodes!.Count; j++)
                        if (CompareAtoms(op, XPathValue.Of(StringValue(nodes[i])), XPathValue.Of(StringValue(b.Nodes[j])))) return true;
                return false;
            }
            if (b.Kind == XPathValue.Logical) return CompareAtoms(op, XPathValue.Of(nodes.Count > 0), b);
            for (int i = 0; i < nodes.Count; i++)
            {
                var atom = b.Kind == XPathValue.Numeric ? XPathValue.Of(ParseNumber(StringValue(nodes[i]))) : XPathValue.Of(StringValue(nodes[i]));
                if (CompareAtoms(op, atom, b)) return true;
            }
            return false;
        }

        // ----- XPath's core functions -----

        XPathValue Call(XPathAst call, XObject context, int position, int size)
        {
            var args = call.Items;
            switch (call.Name)
            {
                case "last": return XPathValue.Of((double)size);
                case "position": return XPathValue.Of((double)position);
                case "true": return XPathValue.Of(true);
                case "false": return XPathValue.Of(false);
                case "count":
                {
                    var nodes = NodeSet(Evaluate(args[0], context, position, size));
                    int count = nodes.Count;
                    Object.Free(nodes);
                    return XPathValue.Of((double)count);
                }
                case "id":
                    throw new NotSupportedException("This XPathNavigator does not support IDs.");
                case "local-name":
                case "namespace-uri":
                case "name":
                {
                    XObject? node = context;
                    List<XObject>? nodes = null;
                    if (args.Count > 0)
                    {
                        nodes = NodeSet(Evaluate(args[0], context, position, size));
                        node = nodes.Count > 0 ? nodes[0] : null;
                    }
                    string text;
                    try
                    {
                        text = node == null ? "" : NameOf(node, call.Name);
                    }
                    finally
                    {
                        Object.Free(nodes);
                    }
                    return XPathValue.Of(text);
                }
                case "string":
                    return XPathValue.Of(args.Count == 0 ? StringValue(context) : StringOf(args[0], context, position, size));
                case "concat":
                {
                    var text = new StringBuilder();
                    for (int i = 0; i < args.Count; i++) text.Append(StringOf(args[i], context, position, size));
                    var value = text.ToString();
                    Object.Free(text);
                    return XPathValue.Of(value);
                }
                case "starts-with":
                {
                    string s = StringOf(args[0], context, position, size), prefix = StringOf(args[1], context, position, size);
                    return XPathValue.Of(Find(s, prefix) == 0 || prefix.Length == 0);
                }
                case "contains":
                    return XPathValue.Of(Find(StringOf(args[0], context, position, size), StringOf(args[1], context, position, size)) >= 0);
                case "substring-before":
                {
                    string s = StringOf(args[0], context, position, size), t = StringOf(args[1], context, position, size);
                    int at = Find(s, t);
                    return XPathValue.Of(at < 0 ? "" : s.Substring(0, at));
                }
                case "substring-after":
                {
                    string s = StringOf(args[0], context, position, size), t = StringOf(args[1], context, position, size);
                    int at = Find(s, t);
                    return XPathValue.Of(at < 0 ? "" : s.Substring(at + t.Length));
                }
                case "substring":
                {
                    string s = StringOf(args[0], context, position, size);
                    double start = Round(NumberOf(args[1], context, position, size));
                    double end = args.Count > 2 ? start + Round(NumberOf(args[2], context, position, size)) : double.PositiveInfinity;
                    // The chars at positions p with start <= p < end, counting from 1; NaN takes none.
                    var text = new StringBuilder();
                    for (int p = 1; p <= s.Length; p++)
                        if (p >= start && p < end) text.Append(s[p - 1]);
                    var value = text.ToString();
                    Object.Free(text);
                    return XPathValue.Of(value);
                }
                case "string-length":
                    return XPathValue.Of((double)(args.Count == 0 ? StringValue(context) : StringOf(args[0], context, position, size)).Length);
                case "normalize-space":
                {
                    string s = args.Count == 0 ? StringValue(context) : StringOf(args[0], context, position, size);
                    var text = new StringBuilder();
                    bool space = false;
                    for (int i = 0; i < s.Length; i++)
                    {
                        if (IsSpace(s[i]))
                        {
                            space = text.Length > 0;
                            continue;
                        }
                        if (space) text.Append(' ');
                        space = false;
                        text.Append(s[i]);
                    }
                    var value = text.ToString();
                    Object.Free(text);
                    return XPathValue.Of(value);
                }
                case "translate":
                {
                    string s = StringOf(args[0], context, position, size), from = StringOf(args[1], context, position, size), to = StringOf(args[2], context, position, size);
                    var text = new StringBuilder();
                    for (int i = 0; i < s.Length; i++)
                    {
                        int at = -1;
                        for (int k = 0; k < from.Length && at < 0; k++)
                            if (from[k] == s[i]) at = k;
                        if (at < 0) text.Append(s[i]);
                        else if (at < to.Length) text.Append(to[at]);
                    }
                    var value = text.ToString();
                    Object.Free(text);
                    return XPathValue.Of(value);
                }
                case "boolean":
                    return XPathValue.Of(Truth(args[0], context, position, size));
                case "not":
                    return XPathValue.Of(!Truth(args[0], context, position, size));
                case "lang":
                    return XPathValue.Of(Lang(context, StringOf(args[0], context, position, size)));
                case "number":
                    return XPathValue.Of(args.Count == 0 ? ParseNumber(StringValue(context)) : NumberOf(args[0], context, position, size));
                case "sum":
                {
                    var nodes = NodeSet(Evaluate(args[0], context, position, size));
                    double sum = 0;
                    for (int i = 0; i < nodes.Count; i++) sum += ParseNumber(StringValue(nodes[i]));
                    Object.Free(nodes);
                    return XPathValue.Of(sum);
                }
                case "floor":
                    return XPathValue.Of(Floor(NumberOf(args[0], context, position, size)));
                case "ceiling":
                    return XPathValue.Of(-Floor(-NumberOf(args[0], context, position, size)));
                case "round":
                    return XPathValue.Of(Round(NumberOf(args[0], context, position, size)));
                default:
                    throw new XPathException(NeedsContext);
            }
        }

        static string NameOf(XObject node, string function)
        {
            XName? name = node is XElement e ? e.Name : node is XAttribute a ? a.Name : null;
            if (name == null) return function == "name" || function == "local-name" ? node is XProcessingInstruction pi ? pi.Target : "" : "";
            if (function == "local-name") return name.LocalName;
            if (function == "namespace-uri") return name.NamespaceName;
            if (name.NamespaceName.Length == 0) return name.LocalName;
            var scope = node is XElement element ? element : ((XAttribute)node).Parent;
            var prefix = scope == null ? null : scope.GetPrefixOfNamespace(name.Namespace);
            return string.IsNullOrEmpty(prefix) ? name.LocalName : prefix + ":" + name.LocalName;
        }

        /// <summary>Whether the nearest xml:lang above or on the node is the language or one of its kinds, ignoring case.</summary>
        static bool Lang(XObject node, string language)
        {
            for (var n = node is XElement ? node : node._parent; n != null; n = n._parent)
            {
                var element = n as XElement;
                if (element == null) continue;
                var attribute = element.Attribute(XNamespace.Xml + "lang");
                if (attribute == null) continue;
                var value = attribute.Value;
                if (value.Length < language.Length || value.Length > language.Length && value[language.Length] != '-') return false;
                for (int i = 0; i < language.Length; i++)
                    if (char.ToLowerInvariant(value[i]) != char.ToLowerInvariant(language[i])) return false;
                return true;
            }
            return false;
        }

        /// <summary>The first place of a string in another, ordinal; -1 when it is not there.</summary>
        static int Find(string s, string part)
        {
            for (int i = 0; i + part.Length <= s.Length; i++)
            {
                int k = 0;
                while (k < part.Length && s[i + k] == part[k]) k++;
                if (k == part.Length) return i;
            }
            return -1;
        }

        static double Floor(double d)
        {
            if (d != d || d == double.PositiveInfinity || d == double.NegativeInfinity || d >= 4503599627370496.0 || d <= -4503599627370496.0) return d;
            double whole = (long)d;
            return whole > d ? whole - 1 : whole == 0 && d < 0 ? -0.0 : whole;
        }

        /// <summary>
        /// XPath's mod, C#'s % of doubles: what is left of a after the whole quotient's multiple of b, with a's sign. Computed
        /// here, since a native program does not link the C runtime's fmod, which the backend's % of doubles calls.
        /// </summary>
        static double Remainder(double a, double b)
        {
            if (a != a || b != b || b == 0 || a == double.PositiveInfinity || a == double.NegativeInfinity) return double.NaN;
            if (b == double.PositiveInfinity || b == double.NegativeInfinity) return a;
            double q = a / b;
            double whole = q >= 0 ? Floor(q) : -Floor(-q);
            double r = a - b * whole;
            if (r == 0) return a < 0 ? -0.0 : 0.0;
            return r;
        }

        /// <summary>XPath's round: the nearest whole number, a half toward positive infinity, -0.5 to -0.</summary>
        static double Round(double d)
        {
            if (d != d || d == double.PositiveInfinity || d == double.NegativeInfinity) return d;
            if (d < 0 && d >= -0.5) return -0.0;
            return Floor(d + 0.5);
        }

        ~XPathEvaluator()
        {
            Object.Free(_all);
            Object.Free(_order);
        }
    }
}
