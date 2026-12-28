// What dcc64 37.0 hints and warns of a block's variables at its end, from the data flow of its statements (TO-DO-PAS
// "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64" and "Native Pascal: W1036 for a Variable That Might
// Not Have Been Initialized"; black-box probes of dcc64 37.0 only): H2077 for a value given to a variable that nothing
// reads, H2164 for a variable declared and never used, W1036 for a variable read where it may have no value yet, W1037 for
// a for loop's variable read after its loop. Kept apart from the binding: the binder hands it a bound routine's body or a
// main block and reports what it finds (Binder.HintValueFlow). The statements are made a graph of nodes, each a list of
// what it does with the variables followed (Event), and two analyses run over it: which values are read later (backward,
// for H2077; a value read only by an assignment whose value nothing reads, of an expression that calls nothing, is not
// read either, as dcc64 finds them), and which variables may have no value yet or the undefined value a for loop leaves
// (forward, for W1036 and W1037).
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>The data flow of a routine's body or of a program's main block, and the hints and warnings dcc64 gives of it.</summary>
internal sealed class ValueFlow
{
    /// <summary>A hint or a warning found: its number, where it is reported, the variable's name and, for H2164, the routine's.</summary>
    public readonly record struct Finding(string Id, SyntaxToken At, string Name, string? Where = null);

    enum Op : byte
    {
        /// <summary>The variable's value read, for an assignment's value (Def: the assignment's index) or for itself (-1).</summary>
        Use,
        /// <summary>The variable given a value (Def: the assignment's index, or -1 for one never hinted).</summary>
        Def,
        /// <summary>X := X + 1, Inc(X): read for the assignment and given a value, a variable without a value left without one, unwarned.</summary>
        Update,
        /// <summary>A for loop ended: its variable's value undefined (W1037 where it is read).</summary>
        Undefine,
        /// <summary>A routine called where calls see the variables (a main block's globals that a routine names): read and given values.</summary>
        Call,
        /// <summary>Every variable read (a loop whose constant condition never ends it: dcc64 hints nothing there).</summary>
        UseAll,
    }

    readonly record struct Event(Op Op, int Variable, SyntaxNode? Site, int Def);

    sealed class Node
    {
        public readonly List<Event> Events = [];
        public readonly List<Node> Next = [];
        public int Id;
    }

    /// <summary>An assignment of a variable followed, where its H2077 is reported; whether its value is read after it.</summary>
    sealed class Assignment(int variable, SyntaxToken report)
    {
        public readonly int Variable = variable;
        public readonly SyntaxToken Report = report;
        public bool Read;
        public bool Reached;
    }

    abstract class Context;

    sealed class LoopContext(Node breakTarget, Node continueTarget) : Context
    {
        public readonly Node Break = breakTarget, Continue = continueTarget;
    }

    /// <summary>A try statement being built: the nodes of its statements, which an exception leaves for its handlers or its finally part.</summary>
    sealed class TryContext(TryStatementSyntax statement, Node? handler) : Context
    {
        public readonly TryStatementSyntax Statement = statement;
        public readonly Node? Handler = handler;
        public readonly List<Node> Members = [];
        /// <summary>Its finally part's copies by the node each goes on to: one for each way out through it.</summary>
        public readonly Dictionary<Node, Node> Copies = [];
    }

    readonly PascalCompilation compilation;
    readonly RoutineSymbol? routine;
    /// <summary>The variables followed by index.</summary>
    readonly List<Symbol> variables = [];
    readonly Dictionary<Symbol, int> indexes = [];
    /// <summary>How much each variable is used in the block (Weight), the order of W1036.</summary>
    readonly Dictionary<Symbol, double> weights = [];
    readonly List<Assignment> assignments = [];
    readonly Dictionary<SyntaxNode, int> assignmentAt = [];
    readonly List<Node> nodes = [];
    readonly List<Context> contexts = [];
    /// <summary>The expressions of assignments whose value an earlier one computed (FindShared): what they read is read.</summary>
    readonly HashSet<SyntaxNode> shared = [];
    Node exit = null!, thrown = null!, aborted = null!;
    /// <summary>The variables without a value where the block starts (its locals, a main block's globals).</summary>
    ulong[] undefinedAtEntry = [];
    /// <summary>The variables a call reads and may give a value (a main block's globals that a routine names).</summary>
    ulong[] callVisible = [];
    /// <summary>The variables H2077 hints (a method pointer is followed for W1036 alone).</summary>
    ulong[] hinted = [];
    int resultIndex = -1;
    int words;

    ValueFlow(PascalCompilation compilation, RoutineSymbol? routine)
    {
        this.compilation = compilation;
        this.routine = routine;
    }

    // ----- What a block's variables are -----

    /// <summary>
    /// Whether H2077 and W1036 follow a variable of a type: dcc64 37.0's scalars, an ordinal, a real, a pointer, a class, a
    /// class reference or a procedure's type (a method pointer for W1036 alone); not a record, a set, an array, a string, a
    /// variant or an interface.
    /// </summary>
    static bool Followed(TypeSymbol? type, bool methodPointers)
    {
        if (type is null) return false;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Enumeration or TypeKind.Subrange => true,
            TypeKind.Pointer or TypeKind.ClassReference => true,
            TypeKind.Class => !root.IsObject,
            TypeKind.Procedural => !root.IsReference && (methodPointers || !root.IsMethodPointer),
            _ => false,
        };
    }

    /// <summary>The name a variable's declaration gives it, which is no use of it.</summary>
    static bool IsDeclaringName(IdentifierNameSyntax name) =>
        name.Parent is SeparatedSyntaxList<IdentifierNameSyntax> { Parent: VarDeclarationSyntax or InlineVarStatementSyntax };

    /// <summary>
    /// Whether a name is the operand of @ or of Addr: its variable's address taken; not a procedural variable's after @ or in
    /// Addr, which give the code it holds, a read of it (AddressOperand, HoldsCode), as dcc64 37.0 reads it (TO-DO-PAS
    /// "Native Pascal: @ of a System Routine or a Type and @ as No Use, as dcc64", its probes: W1036 of PF before P := @PF,
    /// H2077 of PF := F0 before an unread P := @PF, P := Addr(PF) or P := Pointer(@PF), none before an unread P := @@PF).
    /// </summary>
    bool AddressTaken(IdentifierNameSyntax name)
    {
        SyntaxNode operand = name;
        while (operand.Parent is ParenthesizedExpressionSyntax parenthesized) operand = parenthesized;
        if (operand.Parent is AddressOfExpressionSyntax) return AddressOperand(name);
        return operand.Parent is ArgumentSyntax { Parent: SeparatedSyntaxList<ArgumentSyntax> { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } }
            && compilation.GetSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Addr } && !HoldsCode(name);
    }

    /// <summary>Whether a name is a variable's of a procedural type, whose code @ and Addr give (AddressOperand, AddressTaken).</summary>
    bool HoldsCode(IdentifierNameSyntax name) =>
        compilation.GetSymbol(name) is VariableSymbol { Type: { } type } && TypeRelations.Root(type).TypeKind == TypeKind.Procedural;

    /// <summary>
    /// Whether a member access names a member of the type of what it is after, not of its value: a class var (a record's
    /// field after class var among them) or a static method, which read nothing of it, as dcc64 37.0 takes them (its
    /// probes: H2164 of a record used only as R.X of a class var, R.F of a static method; H2077 of O := nil before O.CV).
    /// </summary>
    bool OfType(MemberAccessExpressionSyntax member) => compilation.GetSymbol(member.Name) is FieldSymbol { IsClassVar: true } or RoutineSymbol { IsStatic: true };

    /// <summary>
    /// Whether a name is no use of its variable to dcc64 37.0: what a class var or a static method is after (OfType), or
    /// inside a call that is a constant (SizeOf(X), High(X), Length(A) of a static array; its probes: H2164 of each), or
    /// inside Initialize's or Finalize's of a value whose type needs neither, which dcc64 drops (Binder.NeedsNoInitialize;
    /// TO-DO-PAS "Native Pascal: H2243 for Initialize(I) Named With Its Parentheses, as dcc64", its probes: H2164 of a local
    /// named in Initialize(L) and Finalize(L) alone), or inside IsManagedType's, HasWeakRef's or GetTypeKind's, which read
    /// its type alone, but in a typecast to a long string or an interface type there (TypeQuery, ManagedCast; TO-DO-PAS
    /// "Native Pascal: Default of a Value and IsManagedType of a Variable, as dcc64", its probes: H2164 of a variable named
    /// in IsManagedType(R.V) alone, none of one in IsManagedType(string(P))).
    /// </summary>
    bool NoUse(IdentifierNameSyntax name)
    {
        if (name.Parent is MemberAccessExpressionSyntax member && member.Expression == name && OfType(member)) return true;
        if (AddressOperand(name)) return false;
        bool cast = false;
        for (SyntaxNode? node = name.Parent; node is ExpressionSyntax or ArgumentSyntax or SeparatedSyntaxList<ArgumentSyntax> or ArgumentListSyntax; node = node.Parent)
        {
            if (node is not InvocationExpressionSyntax call) continue;
            if (compilation.GetConstantValue(call) is not null || DroppedInitialize(call) || TypeQuery(call) && !cast)
                return true;
            cast |= ManagedCast(call);
        }
        return false;
    }

    /// <summary>
    /// Whether a name is the operand of @@, or of @ where its variable is of no procedural type (@PF of one its code, a read
    /// of it), whose address dcc64 37.0 takes inside a constant call too (NoUse; TO-DO-PAS "Native Pascal: @@ of a Routine's
    /// Name, as dcc64", its probes: nothing hinted of PF after PF := F0; then SizeOf(@@PF), nor of I after SizeOf(@I); H2077
    /// of PF after SizeOf(@PF)).
    /// </summary>
    bool AddressOperand(IdentifierNameSyntax name)
    {
        SyntaxNode operand = name;
        while (operand.Parent is ParenthesizedExpressionSyntax parenthesized) operand = parenthesized;
        return operand.Parent is AddressOfExpressionSyntax address && (address.OperatorToken.Kind == SyntaxKind.AtAtToken || !HoldsCode(name));
    }

    /// <summary>Whether a call is IsManagedType's, HasWeakRef's or GetTypeKind's (NoUse).</summary>
    bool TypeQuery(InvocationExpressionSyntax call) => compilation.GetSymbol(call.Expression) is RoutineSymbol
        { Intrinsic: Intrinsic.IsManagedType or Intrinsic.HasWeakRef or Intrinsic.GetTypeKind };

    /// <summary>
    /// Whether a call is a typecast to a long string or an interface type (string(P), IInterface(P)), whose operand dcc64
    /// 37.0 reads in a type query's argument too (TypeQuery, SystemCall; its probes: not TArray&lt;Integer&gt;(P),
    /// TObject(P) nor Variant(I)).
    /// </summary>
    bool ManagedCast(InvocationExpressionSyntax call) =>
        call.Arguments.Arguments.Count == 1
        && (call.Expression is StringTypeSyntax || compilation.GetSymbol(call.Expression) is TypeSymbol)
        && compilation.GetType(call) is { } type && TypeRelations.Root(type) is { TypeKind: TypeKind.String or TypeKind.Interface } root
        && !TypeRelations.IsShortString(root);

    /// <summary>Whether a call is Initialize's or Finalize's of a value whose type needs neither (NoUse).</summary>
    bool DroppedInitialize(InvocationExpressionSyntax call) =>
        compilation.GetSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Initialize or Intrinsic.Finalize }
        && call.Arguments.Arguments.Count > 0 && Binder.NeedsNoInitialize(compilation.GetType(call.Arguments.Arguments[0].Expression));

    /// <summary>The variables a var section declares for a container (not absolute ones), in their order.</summary>
    List<(VariableSymbol Variable, SyntaxToken Name)> Declared(IEnumerable<DeclarationSyntax> declarations, Symbol container)
    {
        var declared = new List<(VariableSymbol, SyntaxToken)>();
        foreach (var declaration in declarations)
            if (declaration is VarSectionSyntax { ClassKeyword: null } section && section.Keyword.Kind == SyntaxKind.VarKeyword)
                foreach (var variable in section.Declarations)
                    foreach (var name in variable.Names)
                        if (compilation.GetSymbol(name) is VariableSymbol symbol && symbol.Container == container && symbol.Overlays is null && symbol.AbsoluteOf is null)
                            declared.Add((symbol, name.Identifier));
        return declared;
    }

    /// <summary>The inline variables of a block's own statements (not an anonymous method's), in their order.</summary>
    List<(VariableSymbol Variable, SyntaxToken Name)> DeclaredInline(CompoundStatementSyntax block)
    {
        var declared = new List<(VariableSymbol, SyntaxToken)>();
        foreach (var inline in block.DescendantNodes<InlineVarStatementSyntax>())
            if (inline.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is null)
                foreach (var name in inline.Names)
                    if (compilation.GetSymbol(name) is VariableSymbol symbol) declared.Add((symbol, name.Identifier));
        return declared;
    }

    /// <summary>
    /// Where a node names each of some variables: a name that is not the variable's declaration's, a for or a for-in loop
    /// counting with it, an inline variable's declaration that gives it a value.
    /// </summary>
    IEnumerable<(Symbol Symbol, SyntaxNode At)> Named(SyntaxNode root, HashSet<Symbol> candidates)
    {
        int deletedEnd = -1;
        foreach (var node in root.DescendantNodesAndSelf())
        {
            if (node.Span.Start < deletedEnd) continue;
            if (node is ForStatementSyntax or ForInStatementSyntax or WhileStatementSyntax && Deleted((StatementSyntax)node))
            {
                deletedEnd = node.Span.End;
                continue;
            }
            switch (node)
            {
                case IdentifierNameSyntax name when !IsDeclaringName(name):
                    if (compilation.GetSymbol(name) is { } symbol && candidates.Contains(symbol) && !NoUse(name)) yield return (symbol, name);
                    break;
                case ForStatementSyntax or ForInStatementSyntax:
                    if (compilation.GetSymbol(node) is { } counter && candidates.Contains(counter)) yield return (counter, node);
                    break;
                case InlineVarStatementSyntax { Value: not null } inline:
                    foreach (var declared in inline.Names)
                        if (compilation.GetSymbol(declared) is { } initialized && candidates.Contains(initialized)) yield return (initialized, inline);
                    break;
            }
        }
    }

    /// <summary>
    /// Whether a loop is one dcc64 37.0 deletes (its H2135), which names nothing (its probes: H2164 of a variable named in it
    /// alone): a while loop of the condition False, a for loop of constant bounds that runs no time, its bounds cut to its
    /// variable's size as an assignment cuts them (for B := 1 to 256 of a Byte runs from 1 to 0), but none with a bound so
    /// cut under {$R+}; a for-in loop over a set constant that holds no element (Binder.DeletedForIn).
    /// </summary>
    bool Deleted(StatementSyntax statement)
    {
        if (statement is WhileStatementSyntax whileStatement) return compilation.ConditionConstant(whileStatement.Condition) is false;
        if (statement is ForInStatementSyntax forIn) return Binder.DeletedForIn(forIn, compilation.GetConstantValue(forIn.Collection));
        if (statement is not ForStatementSyntax forStatement || Binder.OrdinalOf(compilation.GetConstantValue(forStatement.Start)) is not { } start
            || Binder.OrdinalOf(compilation.GetConstantValue(forStatement.Finish)) is not { } finish)
            return false;
        var type = compilation.GetSymbol(forStatement) switch { VariableSymbol variable => variable.Type, ParameterSymbol parameter => parameter.Type, _ => null };
        if (type is not null)
        {
            decimal cutStart = Binder.CutToSize(start, type), cutFinish = Binder.CutToSize(finish, type);
            if ((cutStart != start || cutFinish != finish) && forStatement.ForKeyword.Settings?.IsOn('R') == true) return false;
            (start, finish) = (cutStart, cutFinish);
        }
        return forStatement.Direction.Kind == SyntaxKind.DownToKeyword ? start < finish : start > finish;
    }

    /// <summary>
    /// How much a variable named at a node in a block weighs in the order of W1036: 4 for each loop around it, half for each
    /// branch of an if or a case statement around it, as dcc64 37.0 warns of the variables most used first (its probes:
    /// a variable read in a branch after those read outside, one given values in a loop first), else by their declarations.
    /// </summary>
    static double Weight(SyntaxNode at, SyntaxNode block)
    {
        double weight = 1;
        SyntaxNode child = at;
        for (var node = at.Parent; node is not null && child != block; child = node, node = node.Parent)
            switch (node)
            {
                case WhileStatementSyntax or RepeatStatementSyntax:
                case ForStatementSyntax forStatement when child == forStatement.Statement:
                case ForInStatementSyntax forIn when child == forIn.Statement:
                    weight *= 4;
                    break;
                case IfStatementSyntax ifStatement when child != ifStatement.Condition:
                case CaseItemSyntax:
                    weight /= 2;
                    break;
                case CaseStatementSyntax caseStatement when child != caseStatement.Selector:
                    if (child is not CaseItemSyntax && child is not SyntaxList<CaseItemSyntax>) weight /= 2;
                    break;
            }
        return weight;
    }

    /// <summary>
    /// Whether a variable named at a node is followed no further, its address taken, as dcc64 37.0 follows it no further
    /// (its probes: nothing hinted or warned of a variable given to a var parameter): named after @ or Addr, in a declaration
    /// (absolute), given to a var or an out parameter (ByReference), written through a typecast (Integer(X) := 5), or given
    /// to a helper's method as its Self (HelperSelf).
    /// </summary>
    bool Escapes(SyntaxNode at) =>
        at is IdentifierNameSyntax name
        && (AddressTaken(name) || name.FirstAncestorOrSelf<VarDeclarationSyntax>() is not null || ByReference(name) || HelperSelf(name));

    /// <summary>
    /// Whether a name is the value of a type that is no class given to its helper's method or property as Self, by
    /// reference (N.F of a record helper for Integer), as dcc64 37.0 follows it no further (its probes: no H2077 after
    /// N.F, (N).F or N.P; SysUtils' inline helpers aside, Native Pascal Language Reference, section 16); a class or static
    /// method takes no Self (N.CM reads nothing, OfType).
    /// </summary>
    bool HelperSelf(IdentifierNameSyntax name)
    {
        SyntaxNode operand = name;
        while (operand.Parent is ParenthesizedExpressionSyntax parenthesized) operand = parenthesized;
        if (operand.Parent is not MemberAccessExpressionSyntax access || access.Expression != operand) return false;
        var member = compilation.GetSymbol(access.Name);
        if (member is RoutineSymbol routine && (routine.IsClassMethod || routine.IsStatic)) return false;
        if (member is PropertySymbol property && property.IsClassProperty) return false;
        if (!(member is RoutineSymbol || member is PropertySymbol) || member.Container is not TypeSymbol helper) return false;
        return helper.TypeKind == TypeKind.Helper && helper.ElementType is { } helped && TypeRelations.Root(helped).TypeKind != TypeKind.Class;
    }

    /// <summary>
    /// Whether a name is an argument given by reference: to a var or an out parameter, to a System routine that takes it so
    /// (TakenByReference), to a routine not known, or the operand of a typecast that an assignment writes or that is itself
    /// given so (SetObj(TObject(P)), as dcc64 37.0 follows it no further: TO-DO-PAS "Native Pascal: A Typecast as a var
    /// Argument").
    /// </summary>
    bool ByReference(ExpressionSyntax name)
    {
        SyntaxNode operand = name;
        while (operand.Parent is ParenthesizedExpressionSyntax parenthesized) operand = parenthesized;
        if (operand.Parent is not ArgumentSyntax { Parent: SeparatedSyntaxList<ArgumentSyntax> { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } list } argument)
            return false;
        int index = 0;
        while (index < list.Count && list[index] != argument) index++;
        var symbol = compilation.GetSymbol(call.Expression is MemberAccessExpressionSyntax member ? member.Name : call.Expression);
        if (symbol is TypeSymbol) return call.Parent is AssignmentStatementSyntax assignment && assignment.Target == call || ByReference(call);
        if (symbol is RoutineSymbol { Intrinsic: not Intrinsic.None } system) return TakenByReference(system.Intrinsic, index);
        var parameters = symbol is RoutineSymbol routineSymbol ? routineSymbol.Parameters : SignatureOf(symbol)?.Parameters;
        if (parameters is null) return true;
        return index < parameters.Count && parameters[index].Modifier is ParameterModifier.Var or ParameterModifier.Out;
    }

    int Follow(Symbol symbol)
    {
        int index = variables.Count;
        variables.Add(symbol);
        indexes[symbol] = index;
        return index;
    }

    void Size()
    {
        words = (variables.Count + 63) / 64;
        undefinedAtEntry = new ulong[words];
        callVisible = new ulong[words];
        hinted = new ulong[words];
    }

    /// <summary>
    /// Whether a block has what the graph of its statements does not follow: an asm statement, which the parser puts in no
    /// block (dcc64 37.0's E1025 ends the block at it, Parser.RefusedAsm, and the block then has no hints: the binder's
    /// ReadAtMissingEnd); a goto and a label it follows (Statement, LabelNode), a goto into or out of a try statement being E2127.
    /// </summary>
    static bool HasJumps(SyntaxNode block) => block.DescendantNodesAndSelf().Any(node => node is AsmStatementSyntax);

    // ----- A routine's body -----

    /// <summary>
    /// The hints and warnings of a routine's body in dcc64 37.0's order: H2077 and W1037 the last first, then W1036 by the
    /// variables' order, then H2164 by their declarations' (an inline variable's at the block's end). Its locals and inline
    /// variables, its value parameters and its Result are followed where nothing names them in a routine or an anonymous
    /// method inside it, after @ or Addr, or in an absolute declaration; a block with an asm statement (HasJumps) gets
    /// H2164 alone.
    /// </summary>
    public static List<Finding> OfRoutine(PascalCompilation compilation, RoutineBodySyntax body, RoutineSymbol routine)
    {
        if (body.Block is not CompoundStatementSyntax block) return [];
        var flow = new ValueFlow(compilation, routine);
        var declared = flow.Declared(body.Declarations, routine);
        declared.AddRange(flow.DeclaredInline(block));
        var candidates = new HashSet<Symbol>(declared.Select(d => (Symbol)d.Variable));
        foreach (var parameter in routine.Parameters)
            if (parameter.Modifier == ParameterModifier.Value && Followed(parameter.Type, false)) candidates.Add(parameter);
        var result = routine.Locals?.Find("Result") is [VariableSymbol { VariableKind: VariableKind.Result } found] && Followed(found.Type, false) ? found : null;
        if (result is not null) candidates.Add(result);
        if (candidates.Count == 0) return [];
        var used = new HashSet<Symbol>();
        var apart = new HashSet<Symbol>();
        foreach (var (symbol, at) in flow.Named(body, candidates))
        {
            used.Add(symbol);
            if (at.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is not null || at.FirstAncestorOrSelf<RoutineBodySyntax>() != body || flow.Escapes(at))
                apart.Add(symbol);
            else flow.weights[symbol] = flow.weights.GetValueOrDefault(symbol) + Weight(at, block);
        }
        var findings = new List<Finding>();
        if (!HasJumps(block))
        {
            foreach (var (variable, _) in declared)
                if (used.Contains(variable) && !apart.Contains(variable) && Followed(variable.Type, true)) flow.Follow(variable);
            foreach (var parameter in routine.Parameters)
                if (candidates.Contains(parameter) && used.Contains(parameter) && !apart.Contains(parameter)) flow.Follow(parameter);
            if (result is not null && !apart.Contains(result)) flow.resultIndex = flow.Follow(result);
            flow.Size();
            for (int i = 0; i < flow.variables.Count; i++)
            {
                var symbol = flow.variables[i];
                if (symbol is VariableSymbol { VariableKind: VariableKind.Local }) Add(flow.undefinedAtEntry, i);
                if (symbol is ParameterSymbol || symbol == result || Followed((symbol as VariableSymbol)?.Type, false)) Add(flow.hinted, i);
            }
            if (flow.variables.Count > 0) findings.AddRange(flow.Analyse(block.Statements, routine.Name, block.EndKeyword));
        }
        string where = QualifiedName(routine);
        foreach (var (variable, name) in declared)
            if (!used.Contains(variable) && !Unhinted(variable) && !CustomManaged(variable.Type))
                findings.Add(new Finding("H2164", variable.IsInline ? block.EndKeyword : name, variable.Name, where));
        return findings;
    }

    /// <summary>
    /// Whether a type is a custom managed record's (one that declares the class operator Initialize or Finalize), or holds
    /// one in place, in a field, a nested record or a static array: a routine's local of it dcc64 37.0 gives no H2164, which
    /// it initializes or finalizes, a global's it gives (TO-DO-PAS "Native Pascal: H2164 for an Unused Local of a Custom
    /// Managed Record, as dcc64", its probes); not a dynamic array of it, nor a record of Assign alone or of a string.
    /// </summary>
    static bool CustomManaged(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 64) return false;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.Record => root.Fields.Any(field => CustomManaged(field.Type, depth + 1))
                || new[] { "Initialize", "Finalize" }.Any(name => root.Members?.Find(name)?.Any(symbol => symbol is RoutineSymbol { RoutineKind: RoutineKind.Operator }) == true),
            TypeKind.Array => CustomManaged(root.ElementType, depth + 1),
            _ => false,
        };
    }

    /// <summary>A global declared with a value.</summary>
    static bool Initialized(VariableSymbol variable) => variable.Declaration is VarDeclarationSyntax { Initializer: not null };

    /// <summary>
    /// A variable that dcc64 37.0 never gives H2164 (its probes): a global declared with a value, an inline variable of a
    /// type that needs finalization (a string's, an interface's, a managed record's).
    /// </summary>
    static bool Unhinted(VariableSymbol variable) => Initialized(variable) || variable.IsInline && Binder.NeedsFinalization(variable.Type);

    /// <summary>A routine's name as H2164 gives it: a method's after its type's (TFoo.M).</summary>
    static string QualifiedName(RoutineSymbol routine)
    {
        string name = routine.Name;
        for (var container = routine.Container; container is TypeSymbol type; container = type.Container) name = type.Name + "." + name;
        return name;
    }

    // ----- A program's main block -----

    /// <summary>
    /// The hints and warnings of a program's main block (OfRoutine): its globals followed (not one declared with a value), a
    /// call of a routine, a method or a property reading and giving a value to those that a routine of the program names,
    /// those no routine names untouched by calls, H2077 only of these, as dcc64 37.0 hints them (TO-DO-PAS "Native Pascal:
    /// H2077 for a Global Variable a Routine Names, as dcc64", its probes: G := nil; G := @N of a G a routine names none,
    /// an anonymous method's or a unit's finalization's too); then H2164 of its inline variables at the block's end and of the program's
    /// globals at their declarations. Of a block that is end. without its begin, H2164 of the globals nothing names, as
    /// dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64",
    /// its probes: program P; var J: Integer; end., a library's too). The block's end is <paramref name="end"/> where its
    /// statements ended at a token that ends none (the binder's StatementsCut), else its end keyword.
    /// </summary>
    public static List<Finding> OfProgram(PascalCompilation compilation, ProgramSyntax program, UnitSymbol unit, SyntaxToken? end = null)
    {
        var flow = new ValueFlow(compilation, null);
        var globals = flow.Declared(program.Declarations, unit);
        if (program.Body is not { } block)
        {
            var declared = new HashSet<Symbol>(globals.Select(d => (Symbol)d.Variable));
            var names = new HashSet<Symbol>(flow.Named(program, declared).Select(n => n.Symbol));
            return [.. globals.Where(d => !names.Contains(d.Variable) && !Unhinted(d.Variable))
                .Select(d => new Finding("H2164", d.Name, d.Variable.Name, unit.Name))];
        }
        var inline = flow.DeclaredInline(block).Where(d => d.Variable.Container is not RoutineSymbol).ToList();
        var candidates = new HashSet<Symbol>(globals.Select(d => (Symbol)d.Variable).Concat(inline.Select(d => d.Variable)));
        if (candidates.Count == 0) return [];
        var used = new HashSet<Symbol>();
        var apart = new HashSet<Symbol>();
        var named = new HashSet<Symbol>();
        foreach (var (symbol, at) in flow.Named(program, candidates))
        {
            used.Add(symbol);
            bool inBlock = at.Span.Start >= block.Span.Start && at.Span.End <= block.Span.End;
            if (flow.Escapes(at)) apart.Add(symbol);
            else if (!inBlock || at.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is not null) named.Add(symbol);
            if (inBlock) flow.weights[symbol] = flow.weights.GetValueOrDefault(symbol) + Weight(at, block);
        }
        var findings = new List<Finding>();
        if (!HasJumps(block))
        {
            // A global declared with a value is followed nowhere, as dcc64 37.0 follows none (its probes: no H2077 of G := 7
            // of a G: Integer = 5 that nothing reads, nor after WriteLn(G)).
            foreach (var (variable, _) in globals)
                if (used.Contains(variable) && !apart.Contains(variable) && !Initialized(variable)
                    && Followed(variable.Type, true)) flow.Follow(variable);
            foreach (var (variable, _) in inline)
                if (used.Contains(variable) && !apart.Contains(variable) && !named.Contains(variable) && Followed(variable.Type, true)) flow.Follow(variable);
            flow.Size();
            for (int i = 0; i < flow.variables.Count; i++)
            {
                var variable = (VariableSymbol)flow.variables[i];
                if (!Initialized(variable) && !named.Contains(variable)) Add(flow.undefinedAtEntry, i);
                if (named.Contains(variable)) Add(flow.callVisible, i);
                else if (Followed(variable.Type, false)) Add(flow.hinted, i);
            }
            if (flow.variables.Count > 0) findings.AddRange(flow.Analyse(block.Statements, unit.Name, end ?? block.EndKeyword));
        }
        foreach (var (variable, _) in inline)
            if (!used.Contains(variable) && !Unhinted(variable)) findings.Add(new Finding("H2164", end ?? block.EndKeyword, variable.Name, unit.Name));
        foreach (var (variable, name) in globals)
            if (!used.Contains(variable) && !Unhinted(variable)) findings.Add(new Finding("H2164", name, variable.Name, unit.Name));
        return findings;
    }

    // ----- A unit's initialization -----

    /// <summary>
    /// The hints and warnings of a unit's implementation's globals at the unit's end (OfProgram): its initialization's data
    /// flow, those globals followed (not its interface's, which other units see, nor one declared with a value), a call
    /// reading and giving a value to those that a routine or the finalization names, those read after the initialization
    /// too, no H2077 of them (OfProgram); then H2164 of those that nothing in the unit names, as dcc64 37.0 gives them. The initialization's end is
    /// <paramref name="end"/> where its statements ended at a token that ends none (the binder's StatementsCut), else the
    /// finalization's keyword or the unit's end.
    /// </summary>
    public static List<Finding> OfUnit(PascalCompilation compilation, UnitSyntax syntax, UnitSymbol unit, SyntaxToken? end = null)
    {
        var flow = new ValueFlow(compilation, null);
        var globals = flow.Declared(syntax.Implementation.Declarations, unit);
        if (globals.Count == 0) return [];
        var candidates = new HashSet<Symbol>(globals.Select(d => (Symbol)d.Variable));
        var used = new HashSet<Symbol>();
        var apart = new HashSet<Symbol>();
        var named = new HashSet<Symbol>();
        var initialization = syntax.Initialization;
        var parts = new List<SyntaxNode> { syntax.Implementation };
        if (initialization is not null) parts.Add(initialization);
        if (syntax.Finalization is not null) parts.Add(syntax.Finalization);
        foreach (var part in parts)
            foreach (var (symbol, at) in flow.Named(part, candidates))
            {
                used.Add(symbol);
                if (flow.Escapes(at)) apart.Add(symbol);
                else if (part != initialization || at.FirstAncestorOrSelf<AnonymousMethodExpressionSyntax>() is not null) named.Add(symbol);
                else flow.weights[symbol] = flow.weights.GetValueOrDefault(symbol) + Weight(at, initialization);
            }
        var findings = new List<Finding>();
        if (initialization is not null && !HasJumps(initialization))
        {
            // A global declared with a value is followed nowhere, as in a program's main block (OfProgram).
            foreach (var (variable, _) in globals)
                if (used.Contains(variable) && !apart.Contains(variable) && !Initialized(variable)
                    && Followed(variable.Type, true)) flow.Follow(variable);
            flow.Size();
            for (int i = 0; i < flow.variables.Count; i++)
            {
                var variable = (VariableSymbol)flow.variables[i];
                if (!Initialized(variable) && !named.Contains(variable)) Add(flow.undefinedAtEntry, i);
                if (named.Contains(variable)) Add(flow.callVisible, i);
                else if (Followed(variable.Type, false)) Add(flow.hinted, i);
            }
            var sectionEnd = end ?? syntax.Finalization?.FinalizationKeyword ?? syntax.EndKeyword;
            if (flow.variables.Count > 0) findings.AddRange(flow.Analyse(initialization.Statements, unit.Name, sectionEnd));
        }
        foreach (var (variable, name) in globals)
            if (!used.Contains(variable) && !Unhinted(variable)) findings.Add(new Finding("H2164", name, variable.Name, unit.Name));
        return findings;
    }

    // ----- The analyses -----

    /// <summary>
    /// Builds the graph of a block's statements and finds its H2077, W1037 and W1036 in dcc64's order. A W1036 is placed at
    /// the variable's read where the block's start reaches it without a goto and without the statements after an Exit
    /// coming into the way of the start; otherwise at the block's <paramref name="end"/>, as dcc64 37.0 places it (TO-DO-PAS
    /// "Native Pascal: The Data Flow's Hints Where Section 16, Item 48 Still Leaves Them", its probes: if C then goto L;
    /// I := 5; L: WriteLn(I) at the end, Exit; L: WriteLn(I) at the read, begin Exit; WriteLn(G) end else D := 2; WriteLn(D)
    /// at the end).
    /// </summary>
    List<Finding> Analyse(SeparatedSyntaxList<StatementSyntax> statements, string resultName, SyntaxToken end)
    {
        var entry = NewNode();
        exit = NewNode();
        thrown = NewNode();
        aborted = NewNode();
        if (resultIndex >= 0) exit.Events.Add(new Event(Op.Use, resultIndex, null, -1));
        // The globals that a routine names are read after the block's end too, as dcc64 37.0 hints none of their values there.
        AddCall(exit);
        // The block's end where only the statements after an Exit go on to it (exitFallthroughs) reads no Result, as dcc64
        // 37.0 reads none there (its probes: Result := 1; Exit; Result := 2 H2077 of the second).
        var deadEnd = NewNode();
        AddCall(deadEnd);
        FindShared(statements, []);
        var last = Statements(statements, entry);
        for (int i = 0; i < nodes.Count; i++) nodes[i].Id = i;
        var reached = Reachable(entry, false);
        last?.Next.Add(reached[last.Id] ? exit : deadEnd);
        Liveness();
        var (uninitialized, loopUndefined) = Undefined(entry, (_, _) => true);
        var placed = uninitialized;
        if (jumps.Count > 0 || exitFallthroughs.Count > 0)
        {
            var structured = Reachable(entry, true);
            placed = Undefined(entry, (from, to) => !jumps.Contains((from, to)) && (structured[from.Id] || !structured[to.Id])).Uninitialized;
        }
        var ordered = new List<(int Position, Finding Finding)>();
        foreach (var assignment in assignments)
            if (assignment.Reached && !assignment.Read && Has(hinted, assignment.Variable))
            {
                var symbol = variables[assignment.Variable];
                string name = symbol is VariableSymbol { VariableKind: VariableKind.Result } ? resultName : symbol.Name;
                ordered.Add((assignment.Report.Position, new Finding("H2077", assignment.Report, name)));
            }
        foreach (var (variable, site) in loopUndefined) ordered.Add((site.Span.Start, new Finding("W1037", site.FirstToken()!, variables[variable].Name)));
        var findings = ordered.OrderByDescending(o => o.Position).Select(o => o.Finding).ToList();
        foreach (var (variable, site) in uninitialized.OrderByDescending(u => weights.GetValueOrDefault(variables[u.Key])).ThenBy(u => u.Key))
            findings.Add(new Finding("W1036", placed.TryGetValue(variable, out var read) ? read.FirstToken()! : end, variables[variable].Name));
        return findings;
    }

    // ----- What dcc64 computes once -----

    /// <summary>An expression of an assignment's value by its text: the variables it names, whether one is followed.</summary>
    sealed record Computation(string Text, HashSet<Symbol> Names, bool Followed);

    /// <summary>
    /// The operations of assignments' values (a variable followed given a value that calls nothing) that an assignment
    /// before them computed with nothing they name given a value between (shared), by their text, as dcc64 37.0 computes
    /// such an operation once and reads its value again, its variables read (its probes: no H2077 of C after B := C + 1;
    /// B := C + 1, both unread, nor after C in S twice, (C + 1) * 2 then C + 1, nor with a call between of locals; H2077 of
    /// C given a value between, C + 1 then 1 + C, or the first in an if statement's branch). The statements of a compound
    /// statement go on with what is computed; those of a branch, a loop or a try statement start afresh.
    /// </summary>
    void FindShared(SeparatedSyntaxList<StatementSyntax> statements, Dictionary<string, HashSet<Symbol>> available)
    {
        foreach (var statement in statements) FindShared(statement, available);
    }

    void FindShared(StatementSyntax statement, Dictionary<string, HashSet<Symbol>> available)
    {
        switch (statement)
        {
            case CompoundStatementSyntax compound:
                FindShared(compound.Statements, available);
                return;
            case AssignmentStatementSyntax assignment when Target(assignment.Target) is not null && Pure(assignment.Value):
                Computed(assignment.Value, available);
                break;
            default:
                FindNestedShared(statement);
                break;
        }
        if (available.Count > 0) Kill(statement, available);
    }

    /// <summary>The statements under a statement, each list of them afresh (FindShared); not an anonymous method's.</summary>
    void FindNestedShared(SyntaxNode node)
    {
        for (int i = 0; i < node.SlotCount; i++)
            switch (node.GetSlot(i))
            {
                case SeparatedSyntaxList<StatementSyntax> list:
                    FindShared(list, []);
                    break;
                case StatementSyntax statement:
                    FindShared(statement, []);
                    break;
                case ExpressionSyntax:
                    break;
                case SyntaxNode child:
                    FindNestedShared(child);
                    break;
            }
    }

    /// <summary>An expression's text and names, each of its operations that names a variable followed offered (Offer); null for one not computed once.</summary>
    Computation? Computed(ExpressionSyntax expression, Dictionary<string, HashSet<Symbol>> available)
    {
        switch (expression)
        {
            case IdentifierNameSyntax name:
                var symbol = compilation.GetSymbol(name);
                if (symbol is null or FieldSymbol or PropertySymbol) return null;
                var names = new HashSet<Symbol>();
                if (symbol is VariableSymbol or ParameterSymbol) names.Add(symbol);
                return new Computation(name.Identifier.ValueText.ToUpperInvariant(), names, indexes.ContainsKey(symbol));
            case UnaryExpressionSyntax unary:
                if (Computed(unary.Operand, available) is not { } operand) return null;
                return Offer(unary, new Computation(unary.OperatorToken.Text.ToUpperInvariant() + " " + operand.Text, operand.Names, operand.Followed), available);
            case BinaryExpressionSyntax binary:
                var left = Computed(binary.Left, available);
                var right = Computed(binary.Right, available);
                if (left is null || right is null) return null;
                string op = binary.OperatorToken.Text.ToUpperInvariant() + (binary.SecondOperatorToken is { } second ? " " + second.Text.ToUpperInvariant() : "");
                left.Names.UnionWith(right.Names);
                return Offer(binary, new Computation(left.Text + " " + op + " " + right.Text, left.Names, left.Followed || right.Followed), available);
            case MemberAccessExpressionSyntax member:
                var memberSymbol = compilation.GetSymbol(member.Name);
                if (memberSymbol is not (FieldSymbol { IsClassVar: false } or VariableSymbol or ConstantSymbol) || Computed(member.Expression, available) is not { } qualifier)
                    return null;
                if (memberSymbol is VariableSymbol) qualifier.Names.Add(memberSymbol);
                return qualifier with { Text = qualifier.Text + "." + member.Name.FirstToken()!.ValueText.ToUpperInvariant() };
            case DereferenceExpressionSyntax or AnonymousMethodExpressionSyntax or InheritedExpressionSyntax:
                return null;
        }
        // Anything else by its parts: a literal, a parenthesized expression, a member, an element, a typecast, a set.
        var text = new System.Text.StringBuilder();
        var all = new HashSet<Symbol>();
        bool followed = false;
        foreach (var part in Parts(expression))
            if (part is SyntaxToken token) text.Append(token.Text.ToUpperInvariant()).Append(' ');
            else if (Computed((ExpressionSyntax)part, available) is { } computed)
            {
                text.Append(computed.Text).Append(' ');
                all.UnionWith(computed.Names);
                followed |= computed.Followed;
            }
            else return null;
        return new Computation(text.ToString(), all, followed);
    }

    /// <summary>A node's tokens and expressions, in their order, those of its lists and other nodes among them.</summary>
    static IEnumerable<object> Parts(SyntaxNode node)
    {
        for (int i = 0; i < node.SlotCount; i++)
            switch (node.GetSlot(i))
            {
                case SyntaxToken token:
                    yield return token;
                    break;
                case ExpressionSyntax child:
                    yield return child;
                    break;
                case SyntaxNode other:
                    foreach (var part in Parts(other)) yield return part;
                    break;
            }
    }

    /// <summary>An operation computed: shared where one of its text is available, else available from here on.</summary>
    Computation Offer(ExpressionSyntax at, Computation computation, Dictionary<string, HashSet<Symbol>> available)
    {
        if (!computation.Followed) return computation;
        if (available.ContainsKey(computation.Text)) shared.Add(at);
        else available[computation.Text] = [.. computation.Names];
        return computation;
    }

    /// <summary>
    /// What a statement ends of what is computed: what names a variable it gives a value (an assignment's, a var or an out
    /// parameter's, one whose address it takes); after a call, a write through a pointer or into a with statement's record,
    /// what names a variable not its block's own (a global, a var parameter's, a variable a call sees).
    /// </summary>
    void Kill(StatementSyntax statement, Dictionary<string, HashSet<Symbol>> available)
    {
        var written = new HashSet<Symbol>();
        bool unknown = false;
        foreach (var node in statement.DescendantNodesAndSelf())
            switch (node)
            {
                case AssignmentStatementSyntax assignment:
                    if (Root(assignment.Target) is { } root) written.Add(root);
                    else unknown = true;
                    break;
                case InvocationExpressionSyntax call:
                    var called = compilation.GetSymbol(call.Expression is MemberAccessExpressionSyntax member ? member.Name : call.Expression);
                    if (called is TypeSymbol || compilation.GetConstantValue(call) is not null) break;
                    if (called is not RoutineSymbol { Intrinsic: not Intrinsic.None }) unknown = true;
                    var arguments = call.Arguments.Arguments;
                    for (int i = 0; i < arguments.Count; i++)
                        if (ArgumentWritten(called, i) && Root(arguments[i].Expression) is { } argument) written.Add(argument);
                    break;
                case AddressOfExpressionSyntax address:
                    if (Root(address.Operand) is { } addressed) written.Add(addressed);
                    break;
                case ForStatementSyntax or ForInStatementSyntax:
                    if (compilation.GetSymbol(node) is { } counter) written.Add(counter);
                    break;
                case IdentifierNameSyntax name when compilation.GetSymbol(name) is PropertySymbol or RoutineSymbol { Intrinsic: Intrinsic.None }:
                case InheritedExpressionSyntax:
                    unknown = true;
                    break;
            }
        if (written.Count == 0 && !unknown) return;
        foreach (var (text, names) in available.ToList())
            if (names.Any(name => written.Contains(name) || unknown && !OwnVariable(name))) available.Remove(text);
    }

    /// <summary>Whether a call may give its argument at an index a value: a var or an out parameter's, a System routine's by reference, an unknown routine's.</summary>
    bool ArgumentWritten(Symbol? called, int index)
    {
        if (called is RoutineSymbol { Intrinsic: not Intrinsic.None } system)
            return TakenByReference(system.Intrinsic, index) || GivenValue(system.Intrinsic, index) || system.Intrinsic is Intrinsic.Inc or Intrinsic.Dec && index == 0;
        var parameters = called is RoutineSymbol routineSymbol ? routineSymbol.Parameters : SignatureOf(called)?.Parameters;
        return parameters is null || index >= parameters.Count || parameters[index].Modifier is ParameterModifier.Var or ParameterModifier.Out;
    }

    /// <summary>The variable an expression writes into: its own, its field's or its element's; null through a pointer or a with statement.</summary>
    Symbol? Root(ExpressionSyntax expression)
    {
        while (true)
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    break;
                case MemberAccessExpressionSyntax member:
                    expression = member.Expression;
                    break;
                case IndexExpressionSyntax index:
                    expression = index.Expression;
                    break;
                case InvocationExpressionSyntax { Arguments.Arguments: [{ Expression: var operand }] } call when compilation.GetSymbol(call.Expression) is TypeSymbol:
                    expression = operand;
                    break;
                case IdentifierNameSyntax name:
                    return compilation.GetSymbol(name) is VariableSymbol or ParameterSymbol ? compilation.GetSymbol(name) : null;
                default:
                    return null;
            }
    }

    /// <summary>Whether a variable is the block's own, which no call gives a value but through its arguments: a local, a value or a const parameter, a variable followed that calls do not see.</summary>
    bool OwnVariable(Symbol symbol) => indexes.TryGetValue(symbol, out int index) ? !Has(callVisible, index)
        : routine is not null && (symbol is VariableSymbol variable && variable.Container == routine
            || symbol is ParameterSymbol { Modifier: ParameterModifier.Value or ParameterModifier.Const } parameter && routine.Parameters.Contains(parameter));

    /// <summary>The nodes that the statements after an Exit start at, which the data flow follows from it, but which Exit does not reach (Reachable).</summary>
    readonly HashSet<Node> exitFallthroughs = [];

    /// <summary>The nodes the block's start reaches, but by the statements after an Exit (exitFallthroughs), and, with <paramref name="noJumps"/>, by a goto (jumps).</summary>
    bool[] Reachable(Node entry, bool noJumps)
    {
        var reached = new bool[nodes.Count];
        var stack = new Stack<Node>();
        stack.Push(entry);
        reached[entry.Id] = true;
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            foreach (var next in node.Next)
                if (!reached[next.Id] && !exitFallthroughs.Contains(next) && !(noJumps && jumps.Contains((node, next))))
                {
                    reached[next.Id] = true;
                    stack.Push(next);
                }
        }
        return reached;
    }

    /// <summary>
    /// Which assignments' values are read (Assignment.Read): the variables live backward from the block's end (a function's
    /// Result read there), again while an assignment found unread leaves the reads of its value unread too, where it calls nothing.
    /// </summary>
    void Liveness()
    {
        var all = new ulong[words];
        for (int i = 0; i < variables.Count; i++) Add(all, i);
        var assignedLive = new bool[assignments.Count];
        var liveIn = new ulong[nodes.Count][];
        for (int i = 0; i < nodes.Count; i++) liveIn[i] = new ulong[words];
        var live = new ulong[words];
        for (bool changed = true; changed;)
        {
            changed = false;
            for (int n = nodes.Count - 1; n >= 0; n--)
            {
                Array.Clear(live);
                foreach (var next in nodes[n].Next) Or(live, liveIn[next.Id]);
                Backward(nodes[n], live, all, assignedLive, false);
                if (!Equal(live, liveIn[n]))
                {
                    Array.Copy(live, liveIn[n], words);
                    changed = true;
                }
            }
        }
        // The assignments of every node, those of statements nothing reaches too (after a goto, a raise, an endless loop),
        // as dcc64 37.0 hints them (TO-DO-PAS "Native Pascal: The Data Flow's Hints Where Section 16, Item 48 Still Leaves
        // Them", its probes: goto L; I := 2; L: H2077 of I).
        for (int n = 0; n < nodes.Count; n++)
        {
            Array.Clear(live);
            foreach (var next in nodes[n].Next) Or(live, liveIn[next.Id]);
            Backward(nodes[n], live, all, assignedLive, true);
        }
    }

    /// <summary>
    /// A node's events backward over the variables live after it: a read for an assignment counts where the assignment's
    /// variable is live after it (assignedLive, set at the assignment, which comes after its reads); with <paramref name="mark"/>,
    /// its assignments marked read where so.
    /// </summary>
    void Backward(Node node, ulong[] live, ulong[] all, bool[] assignedLive, bool mark)
    {
        for (int e = node.Events.Count - 1; e >= 0; e--)
        {
            var ev = node.Events[e];
            switch (ev.Op)
            {
                case Op.Use:
                    if (ev.Def < 0 || assignedLive[ev.Def]) Add(live, ev.Variable);
                    break;
                case Op.Def:
                    if (ev.Def >= 0)
                    {
                        assignedLive[ev.Def] = Has(live, ev.Variable);
                        if (mark) Mark(ev.Def, assignedLive[ev.Def]);
                    }
                    Remove(live, ev.Variable);
                    break;
                case Op.Update:
                    assignedLive[ev.Def] = Has(live, ev.Variable);
                    if (mark) Mark(ev.Def, assignedLive[ev.Def]);
                    Remove(live, ev.Variable);
                    if (assignedLive[ev.Def]) Add(live, ev.Variable);
                    break;
                case Op.Undefine:
                    Remove(live, ev.Variable);
                    break;
                case Op.Call:
                    Or(live, callVisible);
                    break;
                case Op.UseAll:
                    Or(live, all);
                    break;
            }
        }
    }

    void Mark(int index, bool read)
    {
        var assignment = assignments[index];
        assignment.Reached = true;
        assignment.Read |= read;
    }

    /// <summary>
    /// The variables read where they may have no value yet (W1036) and the for loops' variables read where a loop may have
    /// left them undefined (W1037), each variable's first such read: forward from the block's start, where its locals have
    /// none (a main block's globals neither), a value given by an assignment, a var or out parameter or a call that sees it;
    /// by the ways from one node to the next that <paramref name="follows"/> takes.
    /// </summary>
    (SortedDictionary<int, SyntaxNode> Uninitialized, Dictionary<int, SyntaxNode> LoopUndefined) Undefined(Node entry, Func<Node, Node, bool> follows)
    {
        var undefinedIn = new ulong[nodes.Count][];
        var loopIn = new ulong[nodes.Count][];
        var seen = new bool[nodes.Count];
        for (int i = 0; i < nodes.Count; i++)
        {
            undefinedIn[i] = new ulong[words];
            loopIn[i] = new ulong[words];
        }
        Array.Copy(undefinedAtEntry, undefinedIn[entry.Id], words);
        seen[entry.Id] = true;
        var undefined = new ulong[words];
        var loop = new ulong[words];
        for (bool changed = true; changed;)
        {
            changed = false;
            for (int n = 0; n < nodes.Count; n++)
            {
                if (!seen[n]) continue;
                Array.Copy(undefinedIn[n], undefined, words);
                Array.Copy(loopIn[n], loop, words);
                Forward(nodes[n], undefined, loop, null, null);
                foreach (var next in nodes[n].Next)
                {
                    if (!follows(nodes[n], next)) continue;
                    // A loop's undefined value where every way there leaves it (a Break out of the loop does not, as dcc64
                    // 37.0 warns of it); no value where any way there has none.
                    if (!seen[next.Id])
                    {
                        seen[next.Id] = true;
                        Array.Copy(undefined, undefinedIn[next.Id], words);
                        Array.Copy(loop, loopIn[next.Id], words);
                        changed = true;
                        continue;
                    }
                    changed |= OrChanged(undefinedIn[next.Id], undefined);
                    changed |= AndChanged(loopIn[next.Id], loop);
                }
            }
        }
        var uninitialized = new SortedDictionary<int, SyntaxNode>();
        var loopUndefined = new Dictionary<int, SyntaxNode>();
        for (int n = 0; n < nodes.Count; n++)
        {
            if (!seen[n]) continue;
            Array.Copy(undefinedIn[n], undefined, words);
            Array.Copy(loopIn[n], loop, words);
            Forward(nodes[n], undefined, loop, uninitialized, loopUndefined);
        }
        return (uninitialized, loopUndefined);
    }

    void Forward(Node node, ulong[] undefined, ulong[] loop, SortedDictionary<int, SyntaxNode>? uninitialized, Dictionary<int, SyntaxNode>? loopUndefined)
    {
        foreach (var ev in node.Events)
            switch (ev.Op)
            {
                case Op.Use:
                    if (ev.Site is null) break;
                    if (uninitialized is not null && Has(undefined, ev.Variable)
                        && (!uninitialized.TryGetValue(ev.Variable, out var first) || ev.Site.Span.Start < first.Span.Start))
                        uninitialized[ev.Variable] = ev.Site;
                    if (loopUndefined is not null && Has(loop, ev.Variable)
                        && (!loopUndefined.TryGetValue(ev.Variable, out var before) || ev.Site.Span.Start < before.Span.Start))
                        loopUndefined[ev.Variable] = ev.Site;
                    break;
                case Op.Def:
                    Remove(undefined, ev.Variable);
                    Remove(loop, ev.Variable);
                    break;
                case Op.Undefine:
                    Remove(undefined, ev.Variable);
                    Add(loop, ev.Variable);
                    break;
                case Op.Call:
                    for (int w = 0; w < words; w++)
                    {
                        undefined[w] &= ~callVisible[w];
                        loop[w] &= ~callVisible[w];
                    }
                    break;
            }
    }

    // ----- The graph of the statements -----

    /// <summary>A new node, among the innermost try statement's own where one is being built.</summary>
    Node NewNode()
    {
        var node = new Node();
        nodes.Add(node);
        for (int i = contexts.Count - 1; i >= 0; i--)
            if (contexts[i] is TryContext tryContext)
            {
                tryContext.Members.Add(node);
                break;
            }
        return node;
    }

    /// <summary>A node that one goes on to from another.</summary>
    Node Branch(Node from)
    {
        var node = NewNode();
        from.Next.Add(node);
        return node;
    }

    Node? Join(Node? a, Node? b)
    {
        if (a is null) return b;
        if (b is null || a == b) return a;
        var node = NewNode();
        a.Next.Add(node);
        b.Next.Add(node);
        return node;
    }

    /// <summary>
    /// A list of statements from a node; the node after them, or null where nothing goes on after them. The statements
    /// after an Exit of the list, which nothing else reaches, are followed from it, and go on after the list as any
    /// (exitFallthroughs), as dcc64 37.0 follows them; an Exit last in its list, or in a statement of the list, goes on to
    /// nothing more (TO-DO-PAS "Native Pascal: The Data Flow's Hints Where Section 16, Item 48 Still Leaves Them", its probes:
    /// I := 5; Exit; WriteLn(I) no H2077, Exit; WriteLn(I) W1036, begin Exit; WriteLn(G) end else D := 2; WriteLn(D) W1036,
    /// none after else Exit; nor after if C then Exit else Exit;).
    /// </summary>
    Node? Statements(SeparatedSyntaxList<StatementSyntax> statements, Node? current)
    {
        bool guarded = contexts.Exists(context => context is TryContext);
        for (int i = 0; i < statements.Count; i++)
        {
            // In a try statement each statement a node of its own, so that an exception has the values given before it.
            if (guarded && current is { Events.Count: > 0 }) current = Branch(current);
            // A goto to the label of the statement after it, labelled or not, goes on as no goto, as dcc64 37.0 follows it
            // (its probes: goto L; L: ; WriteLn(I) and goto L; L: goto M; M: WriteLn(I) W1036 at the read).
            var unlabeled = statements[i];
            while (unlabeled is LabeledStatementSyntax outer) unlabeled = outer.Statement;
            if (unlabeled is GotoStatementSyntax jump && i + 1 < statements.Count && statements[i + 1] is LabeledStatementSyntax next
                && string.Equals(jump.Label.Text, next.Label.Text, StringComparison.OrdinalIgnoreCase))
            {
                for (var statement = statements[i]; statement is LabeledStatementSyntax labeled; statement = labeled.Statement)
                {
                    var target = LabelNode(labeled.Label);
                    (current ??= NewNode()).Next.Add(target);
                    current = target;
                }
                continue;
            }
            exited = null;
            current = Statement(statements[i], current);
            if (current is null && exited is { } from && statements[i] is ExpressionStatementSyntax
                && Enumerable.Range(i + 1, statements.Count - i - 1).Any(j => statements[j] is not EmptyStatementSyntax))
            {
                current = Branch(from);
                exitFallthroughs.Add(current);
            }
        }
        return current;
    }

    /// <summary>The node an Exit statement left from, which Statements follows on to the statements after it.</summary>
    Node? exited;

    /// <summary>A statement from a node (from a new one, unreached, where nothing reaches it); the node after it, or null.</summary>
    Node? Statement(StatementSyntax statement, Node? current)
    {
        current ??= NewNode();
        switch (statement)
        {
            case CompoundStatementSyntax compound:
                return Statements(compound.Statements, current);
            case AssignmentStatementSyntax assignment:
                Assign(assignment, current);
                return current;
            case InlineVarStatementSyntax inline:
                if (inline.Value is { } value)
                {
                    int? single = inline.Names.Count == 1 ? Index(inline.Names[0]) : null;
                    int assigned = single is int v ? NewAssignment(inline, v, inline.Names[0].Identifier) : -1;
                    Expression(value, current, Pure(value) ? assigned : -1);
                    foreach (var name in inline.Names)
                        if (Index(name) is int each) current.Events.Add(new Event(Op.Def, each, name, single == each ? assigned : -1));
                }
                return current;
            case ExpressionStatementSyntax expressionStatement:
                return Called(expressionStatement.Expression, current);
            case IfStatementSyntax ifStatement:
            {
                var taken = compilation.ConditionConstant(ifStatement.Condition);
                Expression(ifStatement.Condition, current, -1);
                var then = taken != false ? Statement(ifStatement.Statement, Branch(current)) : null;
                var otherwise = taken == true ? null : ifStatement.ElseStatement is { } elseStatement ? Statement(elseStatement, Branch(current)) : Branch(current);
                return Join(then, otherwise);
            }
            case CaseStatementSyntax caseStatement:
                return Case(caseStatement, current);
            case WhileStatementSyntax whileStatement:
            {
                if (Deleted(whileStatement)) return current;
                var head = Branch(current);
                var after = NewNode();
                bool endless = compilation.ConditionConstant(whileStatement.Condition) is true;
                if (endless) head.Events.Add(new Event(Op.UseAll, -1, null, -1));
                Expression(whileStatement.Condition, head, -1);
                if (!endless) head.Next.Add(after);
                contexts.Add(new LoopContext(after, head));
                Statement(whileStatement.Statement, Branch(head))?.Next.Add(head);
                contexts.RemoveAt(contexts.Count - 1);
                return after;
            }
            case RepeatStatementSyntax repeat:
            {
                var body = Branch(current);
                var after = NewNode();
                var test = NewNode();
                bool endless = compilation.ConditionConstant(repeat.Condition) is false;
                contexts.Add(new LoopContext(after, test));
                Statements(repeat.Statements, body)?.Next.Add(test);
                contexts.RemoveAt(contexts.Count - 1);
                if (endless) test.Events.Add(new Event(Op.UseAll, -1, null, -1));
                Expression(repeat.Condition, test, -1);
                test.Next.Add(body);
                if (!endless) test.Next.Add(after);
                return after;
            }
            case ForStatementSyntax forStatement:
                return Deleted(forStatement) ? current : For(forStatement, current);
            case ForInStatementSyntax forIn:
            {
                if (Deleted(forIn)) return current;
                Expression(forIn.Collection, current, -1);
                var head = Branch(current);
                var after = NewNode();
                head.Next.Add(after);
                var body = Branch(head);
                if (forIn.VarKeyword is null && compilation.GetSymbol(forIn) is { } counter && indexes.TryGetValue(counter, out int v))
                    body.Events.Add(new Event(Op.Def, v, null, -1));
                contexts.Add(new LoopContext(after, head));
                Statement(forIn.Statement, body)?.Next.Add(head);
                contexts.RemoveAt(contexts.Count - 1);
                return after;
            }
            case WithStatementSyntax with:
                foreach (var item in with.Objects) Expression(item, current, -1);
                return Statement(with.Statement, current);
            case TryStatementSyntax tryStatement:
                return Try(tryStatement, current);
            case RaiseStatementSyntax raise:
                if (raise.Exception is { } exception) Expression(exception, current, -1);
                if (raise.Address is { } address) Expression(address, current, -1);
                current.Next.Add(ExceptionTarget(contexts.Count));
                return null;
            // A label's statement goes on from the label's node, which the statement before it and each goto to it go on to,
            // as dcc64 37.0 follows them (LabelNode; TO-DO-PAS "Native Pascal: The Data Flow's Hints Where Section 16, Item 48
            // Still Leaves Them", its probes).
            case LabeledStatementSyntax labeled:
            {
                var target = LabelNode(labeled.Label);
                current.Next.Add(target);
                return Statement(labeled.Statement, target);
            }
            case GotoStatementSyntax jump:
            {
                var target = LabelNode(jump.Label);
                current.Next.Add(target);
                jumps.Add((current, target));
                return null;
            }
            default:
                // An empty statement; an inline constant, whose value is a constant.
                return current;
        }
    }

    int? Index(SyntaxNode name) => compilation.GetSymbol(name) is { } symbol && indexes.TryGetValue(symbol, out int index) ? index : null;

    /// <summary>The labels' nodes of the block being followed, by their names (LabelNode).</summary>
    readonly Dictionary<string, Node> labelNodes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The node of a label, made where a goto or the label's statement first names it, by its text (goto 020 is no goto 20's, as dcc64 37.0 reads it).</summary>
    Node LabelNode(SyntaxToken label)
    {
        if (!labelNodes.TryGetValue(label.Text, out var node)) labelNodes[label.Text] = node = NewNode();
        return node;
    }

    /// <summary>The ways from a goto to its label's node, which W1036 placed at its read does not follow (Analyse).</summary>
    readonly HashSet<(Node From, Node To)> jumps = [];

    /// <summary>An assignment by the node that makes it (one for the copies of a finally part).</summary>
    int NewAssignment(SyntaxNode at, int variable, SyntaxToken report)
    {
        if (assignmentAt.TryGetValue(at, out int existing)) return existing;
        assignments.Add(new Assignment(variable, report));
        assignmentAt[at] = assignments.Count - 1;
        return assignments.Count - 1;
    }

    /// <summary>The variable an assignment gives a value whole: one followed, or Result where the target is the function's name.</summary>
    int? Target(ExpressionSyntax target)
    {
        if (target is not IdentifierNameSyntax) return null;
        if (Index(target) is int index) return index;
        return resultIndex >= 0 && compilation.GetSymbol(target) is RoutineSymbol named && named == routine ? resultIndex : null;
    }

    void Assign(AssignmentStatementSyntax assignment, Node current)
    {
        if (Target(assignment.Target) is int v)
        {
            bool pure = Pure(assignment.Value);
            int assigned = NewAssignment(assignment, v, CaseAround(assignment) ?? assignment.Target.FirstToken()!);
            // X := X + 1 of an expression that calls nothing (System's routines among them: X := Abs(X) is W1036 as dcc64 37.0
            // warns it): X's own value read unwarned, X without a value left without one.
            if (pure && Pure(assignment.Value, inlined: false) && Reads(assignment.Value, v))
            {
                Expression(assignment.Value, current, assigned, skip: v);
                current.Events.Add(new Event(Op.Update, v, assignment.Target, assigned));
            }
            else
            {
                Expression(assignment.Value, current, pure ? assigned : -1);
                current.Events.Add(new Event(Op.Def, v, assignment.Target, assigned));
            }
            return;
        }
        Expression(assignment.Value, current, -1);
        Expression(assignment.Target, current, -1);
    }

    /// <summary>The case keyword of a case statement of a constant selector around a statement, where dcc64 37.0 hints the statement's assignment.</summary>
    SyntaxToken? CaseAround(SyntaxNode statement)
    {
        for (var node = statement.Parent; node is not null and not RoutineBodySyntax; node = node.Parent)
            if (node is CaseStatementSyntax caseStatement && compilation.GetConstantValue(caseStatement.Selector) is not null) return caseStatement.CaseKeyword;
        return null;
    }

    void AddCall(Node current)
    {
        if (!IsEmpty(callVisible)) current.Events.Add(new Event(Op.Call, -1, null, -1));
    }

    /// <summary>
    /// Whether a property is read from a field (read FPF), which dcc64 37.0 reads as the field, no call (TO-DO-PAS "Native
    /// Pascal: @ of a System Routine or a Type and @ as No Use, as dcc64", its probes: H2077 of O := TC.Create before an
    /// unread X := O.PF, P := @@O.PF, P := @O.PF or P := Addr(O.PF), none before one of a property read by a method).
    /// </summary>
    static bool ReadsField(Symbol? symbol) => symbol is PropertySymbol { Reader: FieldSymbol, Parameters.Count: 0 };

    static ExpressionSyntax Unparenthesized(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
        return expression;
    }

    /// <summary>Whether an expression reads a variable followed (not in High(X) or another constant: NoUse).</summary>
    bool Reads(ExpressionSyntax expression, int variable)
    {
        foreach (var node in expression.DescendantNodesAndSelf())
            if (node is IdentifierNameSyntax name && Index(name) == variable && !NoUse(name)) return true;
        return false;
    }

    /// <summary>
    /// Whether an expression calls nothing, so that an unread assignment of it leaves what it reads unread: a typecast, a
    /// constant and the System routines dcc64 37.0 compiles in place are no calls (its probes: Abs, Sqr, Odd, Ord, Chr, Succ,
    /// Pred, Hi, Lo, Swap, Trunc, Round, Assigned, Ptr and Addr; not Int, Frac, Sqrt, Sin, Exp or UpCase), nor a property
    /// read from a field (ReadsField), but not where <paramref name="inlined"/> is false.
    /// </summary>
    bool Pure(ExpressionSyntax expression, bool inlined = true)
    {
        foreach (var node in expression.DescendantNodesAndSelf())
            switch (node)
            {
                case InvocationExpressionSyntax call:
                    var called = compilation.GetSymbol(call.Expression is MemberAccessExpressionSyntax member ? member.Name : call.Expression);
                    if (called is TypeSymbol || compilation.GetConstantValue(call) is not null) break;
                    if (inlined && called is RoutineSymbol { Intrinsic: Intrinsic.Abs or Intrinsic.Sqr or Intrinsic.Odd or Intrinsic.Ord or Intrinsic.Chr
                        or Intrinsic.Succ or Intrinsic.Pred or Intrinsic.Hi or Intrinsic.Lo or Intrinsic.Swap or Intrinsic.Trunc or Intrinsic.Round
                        or Intrinsic.Assigned or Intrinsic.Ptr or Intrinsic.Addr })
                        break;
                    return false;
                case IdentifierNameSyntax name:
                    // A routine called with its arguments is the call's (above); one named alone is called.
                    var symbol = compilation.GetSymbol(name);
                    if (symbol is PropertySymbol property && !ReadsField(property)) return false;
                    if (symbol is RoutineSymbol routineSymbol && (routineSymbol.Intrinsic == Intrinsic.None || name.Parent is not InvocationExpressionSyntax invocation || invocation.Expression != name))
                        return false;
                    break;
                case InheritedExpressionSyntax or AnonymousMethodExpressionSyntax:
                    return false;
            }
        return true;
    }

    /// <summary>
    /// What an expression reads, in its order, into a node: each variable followed that it names (but <paramref name="skip"/>,
    /// which Op.Update reads), for the assignment <paramref name="owner"/> (-1 for none); its calls (AddCall).
    /// </summary>
    void Expression(ExpressionSyntax expression, Node current, int owner, int skip = -1)
    {
        if (owner >= 0 && shared.Contains(expression)) owner = -1;
        switch (expression)
        {
            case IdentifierNameSyntax name:
                if (Index(name) is int v)
                {
                    if (v != skip) current.Events.Add(new Event(Op.Use, v, name, owner));
                }
                else if (compilation.GetSymbol(name) is RoutineSymbol { Intrinsic: Intrinsic.None } or PropertySymbol && !ReadsField(compilation.GetSymbol(name))) AddCall(current);
                return;
            case InvocationExpressionSyntax call:
                // SizeOf(X), High(X), Length(A) of a static array: a constant, nothing read.
                if (compilation.GetConstantValue(call) is null) Invocation(call, current, owner, skip);
                return;
            case MemberAccessExpressionSyntax member:
                if (!OfType(member)) Expression(member.Expression, current, owner, skip);
                if (compilation.GetSymbol(member.Name) is RoutineSymbol or PropertySymbol && !ReadsField(compilation.GetSymbol(member.Name))) AddCall(current);
                return;
            case AddressOfExpressionSyntax address:
                // @PF of a procedural variable a read of it (AddressTaken).
                if (Unparenthesized(address.Operand) is not IdentifierNameSyntax operand || !AddressOperand(operand)) Expression(address.Operand, current, owner, skip);
                return;
            case AnonymousMethodExpressionSyntax:
                return;
            case InheritedExpressionSyntax:
                AddCall(current);
                return;
        }
        Children(expression, current, owner, skip);
    }

    /// <summary>The expressions under a node, in their order (Expression).</summary>
    void Children(SyntaxNode node, Node current, int owner, int skip)
    {
        for (int i = 0; i < node.SlotCount; i++)
            switch (node.GetSlot(i))
            {
                case ExpressionSyntax child:
                    Expression(child, current, owner, skip);
                    break;
                case SyntaxNode other:
                    Children(other, current, owner, skip);
                    break;
            }
    }

    /// <summary>A call's object, its arguments by its parameters, and the call (Expression); a typecast's operand; System's routines by what each argument is to them (SystemCall).</summary>
    void Invocation(InvocationExpressionSyntax call, Node current, int owner, int skip)
    {
        var target = call.Expression;
        var symbol = compilation.GetSymbol(target is MemberAccessExpressionSyntax member ? member.Name : target);
        if (symbol is TypeSymbol)
        {
            Children(call.Arguments, current, owner, skip);
            return;
        }
        if (target is MemberAccessExpressionSyntax access) { if (!OfType(access)) Expression(access.Expression, current, owner, skip); }
        else if (target is not (IdentifierNameSyntax or GenericNameSyntax)) Expression(target, current, owner, skip);
        else if (Index(target) is int procedural) current.Events.Add(new Event(Op.Use, procedural, target, owner));
        if (symbol is RoutineSymbol { Intrinsic: not Intrinsic.None } system)
        {
            SystemCall(system.Intrinsic, call, current, owner, skip);
            return;
        }
        // A variable given to a var or an out parameter is followed no further (Escapes): what is read here is read.
        foreach (var argument in call.Arguments.Arguments) Expression(argument.Expression, current, owner, skip);
        AddCall(current);
    }

    /// <summary>The procedure's type a value of which is called.</summary>
    static RoutineSymbol? SignatureOf(Symbol? symbol)
    {
        var type = symbol switch
        {
            VariableSymbol variable => variable.Type,
            ParameterSymbol parameter => parameter.Type,
            FieldSymbol field => field.Type,
            PropertySymbol property => property.Type,
            _ => null,
        };
        return type is null ? null : TypeRelations.Root(type).Signature;
    }

    /// <summary>
    /// A call of a System routine the compiler makes: which arguments it reads, which it gives a value (GivenValue: an
    /// assignment hinted at the argument, as dcc64 37.0 hints Read(F, I) on I's line) or updates (Inc, Dec).
    /// </summary>
    void SystemCall(Intrinsic intrinsic, InvocationExpressionSyntax call, Node current, int owner, int skip)
    {
        // IsManagedType, HasWeakRef and GetTypeKind read nothing of their argument but its type, a value's too, but the
        // operand of a typecast to a long string or an interface type there (ManagedCast), as dcc64 37.0 takes them
        // (TO-DO-PAS "Native Pascal: Default of a Value and IsManagedType of a Variable, as dcc64", its probes:
        // IsManagedType(R.V) leaves R H2164, IsManagedType(-I) I's value H2077, IsManagedType(string(P)) neither).
        if (intrinsic is Intrinsic.IsManagedType or Intrinsic.HasWeakRef or Intrinsic.GetTypeKind)
        {
            foreach (var cast in call.Arguments.DescendantNodes<InvocationExpressionSyntax>())
                if (ManagedCast(cast) && Outermost(cast))
                    Expression(cast.Arguments.Arguments[0].Expression, current, owner, skip);
            return;
        }
        // A typecast in no other such typecast in the call's argument.
        bool Outermost(InvocationExpressionSyntax cast)
        {
            for (var node = cast.Parent; node is not null && node != call; node = node.Parent)
                if (node is InvocationExpressionSyntax outer && ManagedCast(outer)) return false;
            return true;
        }
        var arguments = call.Arguments.Arguments;
        // New(P, Init(…)) and New(P, Create(…)): the constructor's call before P is given its value, as dcc64 37.0 calls it
        // (the call reads P's value before; TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra
        // Argument", its probes: P := nil before it no H2077 where the constructor reads P).
        bool constructorFirst = intrinsic == Intrinsic.New && arguments.Count == 2;
        for (int k = 0; k < arguments.Count; k++)
        {
            int i = constructorFirst ? 1 - k : k;
            var argument = arguments[i].Expression;
            int? v = Unparenthesized(argument) is IdentifierNameSyntax name ? Index(name) : null;
            if (v is int variable)
            {
                if (intrinsic is Intrinsic.SizeOf or Intrinsic.TypeInfo or Intrinsic.TypeOf or Intrinsic.High or Intrinsic.Low or Intrinsic.Default
                    or Intrinsic.IsManagedType or Intrinsic.HasWeakRef or Intrinsic.GetTypeKind)
                    continue;
                if (intrinsic is Intrinsic.Inc or Intrinsic.Dec && i == 0)
                {
                    bool pure = arguments.Count < 2 || Pure(arguments[1].Expression);
                    int assigned = NewAssignment(call, variable, CaseAround(call) ?? call.FirstToken()!);
                    for (int j = 1; j < arguments.Count; j++) Expression(arguments[j].Expression, current, pure ? assigned : -1, skip);
                    current.Events.Add(new Event(Op.Update, variable, argument, assigned));
                    return;
                }
                if (GivenValue(intrinsic, i))
                {
                    current.Events.Add(new Event(Op.Def, variable, argument, NewAssignment(argument, variable, argument.FirstToken()!)));
                    continue;
                }
            }
            Expression(argument, current, owner, skip);
            if (arguments[i].Width is { } width) Expression(width, current, owner, skip);
            if (arguments[i].Precision is { } precision) Expression(precision, current, owner, skip);
        }
    }

    /// <summary>
    /// Whether a System routine takes its argument at an index by reference, followed no further (Escapes), as dcc64 37.0
    /// follows it no further (its probes: nothing hinted or warned of FillChar's, Move's, BlockRead's, Val's Code,
    /// AtomicCmpExchange's Succeeded, a value given before it too; TO-DO-PAS "Native Pascal: AtomicCmpExchange of a Type
    /// Parameter and of 8- and 16-bit Integers").
    /// </summary>
    static bool TakenByReference(Intrinsic intrinsic, int index) => intrinsic switch
    {
        Intrinsic.Str or Intrinsic.Move or Intrinsic.GetDir => index == 1,
        Intrinsic.Val => index == 2,
        Intrinsic.BlockRead or Intrinsic.BlockWrite => index is 1 or 3,
        Intrinsic.AtomicCmpExchange when index == 3 => true,
        Intrinsic.FillChar or Intrinsic.ReallocMem or Intrinsic.SetLength or Intrinsic.Include
            or Intrinsic.Exclude or Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement or Intrinsic.AtomicExchange
            or Intrinsic.AtomicCmpExchange or Intrinsic.Initialize or Intrinsic.Finalize or Intrinsic.SetString or Intrinsic.Insert
            or Intrinsic.Delete or Intrinsic.UniqueString => index == 0 || intrinsic == Intrinsic.Insert && index == 1,
        _ => false,
    };

    /// <summary>
    /// Whether a System routine gives its argument at an index a value it does not read, as dcc64 37.0 follows it (its
    /// probes: H2077 of a value given before Read(F, I), Val(S, I, Code), New(P) or GetMem(P, N), and of one these give
    /// that nothing reads; no W1036 of a variable they give one): Read's and ReadLn's, Val's variable, New's and GetMem's.
    /// </summary>
    static bool GivenValue(Intrinsic intrinsic, int index) => intrinsic switch
    {
        Intrinsic.Read or Intrinsic.ReadLn => true,
        Intrinsic.Val => index == 1,
        Intrinsic.New or Intrinsic.GetMem => index == 0,
        _ => false,
    };

    /// <summary>A call as a statement: Exit, Break and Continue leave the statements, Halt and RunError the program; anything else is read (Expression).</summary>
    Node? Called(ExpressionSyntax expression, Node current)
    {
        var called = expression is InvocationExpressionSyntax call ? call.Expression : expression;
        if (called is MemberAccessExpressionSyntax member) called = member.Name;
        var intrinsic = compilation.GetSymbol(called) is RoutineSymbol routineSymbol ? routineSymbol.Intrinsic : Intrinsic.None;
        switch (intrinsic)
        {
            case Intrinsic.Exit:
            {
                if (expression is InvocationExpressionSyntax { Arguments.Arguments: [{ Expression: var value }] })
                {
                    Expression(value, current, -1);
                    if (resultIndex >= 0) current.Events.Add(new Event(Op.Def, resultIndex, null, -1));
                }
                current.Next.Add(Through(contexts.Count, exit, 0));
                exited = current;
                return null;
            }
            case Intrinsic.Break or Intrinsic.Continue:
                for (int i = contexts.Count - 1; i >= 0; i--)
                    if (contexts[i] is LoopContext loop)
                    {
                        current.Next.Add(Through(contexts.Count, intrinsic == Intrinsic.Break ? loop.Break : loop.Continue, i + 1));
                        return null;
                    }
                return current;
            case Intrinsic.Halt or Intrinsic.RunError:
                Expression(expression, current, -1);
                current.Next.Add(aborted);
                return null;
        }
        Expression(expression, current, -1);
        return current;
    }

    /// <summary>A case statement: each item's statement a branch, or, of a constant selector, the item it takes alone.</summary>
    Node? Case(CaseStatementSyntax caseStatement, Node current)
    {
        Expression(caseStatement.Selector, current, -1);
        var selector = compilation.GetConstantValue(caseStatement.Selector);
        Node? after = null;
        bool matched = false;
        foreach (var item in caseStatement.Items)
        {
            if (selector is not null)
            {
                if (matched || !Matches(item, selector)) continue;
                matched = true;
            }
            after = Join(after, Statement(item.Statement, Branch(current)));
        }
        if (matched) return after;
        var otherwise = caseStatement.ElseKeyword is not null ? Statements(caseStatement.ElseStatements, Branch(current)) : Branch(current);
        return Join(after, otherwise);
    }

    /// <summary>Whether a constant case selector's value is among an item's labels.</summary>
    bool Matches(CaseItemSyntax item, object selector)
    {
        if (!TryOrdinal(selector, out var value)) return false;
        foreach (var label in item.Labels)
            if (label is RangeExpressionSyntax range)
            {
                if (TryOrdinal(compilation.GetConstantValue(range.Low), out var low) && TryOrdinal(compilation.GetConstantValue(range.High), out var high)
                    && low <= value && value <= high) return true;
            }
            else if (TryOrdinal(compilation.GetConstantValue(label), out var single) && single == value) return true;
        return false;
    }

    static bool TryOrdinal(object? value, out decimal ordinal)
    {
        switch (value)
        {
            case bool b: ordinal = b ? 1 : 0; return true;
            case char c: ordinal = c; return true;
            case string { Length: 1 } s: ordinal = s[0]; return true;
            case sbyte or byte or short or ushort or int or uint or long or ulong or decimal: ordinal = Convert.ToDecimal(value); return true;
            default: ordinal = 0; return false;
        }
    }

    /// <summary>A for loop: its bounds read, its variable given values, undefined where the loop ends but by Break.</summary>
    Node For(ForStatementSyntax forStatement, Node current)
    {
        Expression(forStatement.Start, current, -1);
        Expression(forStatement.Finish, current, -1);
        int? counter = forStatement.VarKeyword is null && compilation.GetSymbol(forStatement) is { } symbol && indexes.TryGetValue(symbol, out int v) ? v : null;
        if (counter is int given) current.Events.Add(new Event(Op.Def, given, null, -1));
        var head = Branch(current);
        var after = NewNode();
        var ended = Branch(head);
        if (counter is int undefined) ended.Events.Add(new Event(Op.Undefine, undefined, null, -1));
        ended.Next.Add(after);
        contexts.Add(new LoopContext(after, head));
        Statement(forStatement.Statement, Branch(head))?.Next.Add(head);
        contexts.RemoveAt(contexts.Count - 1);
        return after;
    }

    /// <summary>
    /// A try statement: an exception anywhere in its statements goes to its handlers (those that take none raising it on) or
    /// through its finally part on out, a copy of the finally part for each way out of the statements (Through).
    /// </summary>
    Node? Try(TryStatementSyntax tryStatement, Node current)
    {
        int depth = contexts.Count;
        var context = new TryContext(tryStatement, tryStatement.Except is not null ? NewNode() : null);
        contexts.Add(context);
        // Its first node empty: an exception before its first statement has done anything.
        var end = Statements(tryStatement.Statements, Branch(Branch(current)));
        contexts.RemoveAt(depth);
        Node? exceptional = tryStatement.Finally is not null ? FinallyCopy(context, ExceptionTarget(depth), depth) : null;
        Node? after = end;
        if (tryStatement.Except is { } except && context.Handler is { } handler)
        {
            foreach (var member in context.Members) member.Next.Add(handler);
            if (except.Handlers.Count == 0) after = Join(end, Statements(except.Statements, Branch(handler)));
            else
            {
                foreach (var on in except.Handlers)
                {
                    var branch = Branch(handler);
                    if (on.Filter is { } filter) Expression(filter, branch, -1);
                    after = Join(after, Statement(on.Statement, branch));
                }
                if (except.ElseKeyword is not null) after = Join(after, Statements(except.ElseStatements, Branch(handler)));
                else handler.Next.Add(exceptional ?? ExceptionTarget(depth));
            }
        }
        else if (exceptional is not null)
            foreach (var member in context.Members) member.Next.Add(exceptional);
        if (exceptional is null || after is null) return after;
        var normal = NewNode();
        after.Next.Add(FinallyCopy(context, normal, depth));
        return normal;
    }

    /// <summary>A try statement's finally part copied for one way out through it, going on to <paramref name="continuation"/>, built outside the statement's contexts; the copy's first node.</summary>
    Node FinallyCopy(TryContext context, Node continuation, int depth)
    {
        if (context.Copies.TryGetValue(continuation, out var existing)) return existing;
        var saved = contexts.GetRange(depth, contexts.Count - depth);
        contexts.RemoveRange(depth, contexts.Count - depth);
        var entry = NewNode();
        context.Copies[continuation] = entry;
        Statements(context.Statement.Finally!.Statements, entry)?.Next.Add(continuation);
        contexts.AddRange(saved);
        return entry;
    }

    /// <summary>Where a jump from inside the contexts below <paramref name="from"/> goes to reach a target outside those from <paramref name="depth"/> up: through the finally parts it leaves, the innermost first.</summary>
    Node Through(int from, Node target, int depth)
    {
        for (int i = from - 1; i >= depth; i--)
            if (contexts[i] is TryContext { Statement.Finally: not null } context)
                return FinallyCopy(context, Through(i, target, depth), i);
        return target;
    }

    /// <summary>Where an exception raised inside the contexts below <paramref name="depth"/> goes: the innermost try statement's handlers or finally part, else out of the block.</summary>
    Node ExceptionTarget(int depth)
    {
        for (int i = depth - 1; i >= 0; i--)
            if (contexts[i] is TryContext context)
                return context.Handler ?? FinallyCopy(context, ExceptionTarget(i), i);
        return thrown;
    }

    // ----- Sets of variables -----

    static void Add(ulong[] set, int i) => set[i >> 6] |= 1UL << (i & 63);

    static void Remove(ulong[] set, int i) => set[i >> 6] &= ~(1UL << (i & 63));

    static bool Has(ulong[] set, int i) => (set[i >> 6] & (1UL << (i & 63))) != 0;

    static void Or(ulong[] set, ulong[] other)
    {
        for (int w = 0; w < set.Length; w++) set[w] |= other[w];
    }

    static bool OrChanged(ulong[] set, ulong[] other)
    {
        bool changed = false;
        for (int w = 0; w < set.Length; w++)
        {
            var merged = set[w] | other[w];
            if (merged == set[w]) continue;
            set[w] = merged;
            changed = true;
        }
        return changed;
    }

    static bool AndChanged(ulong[] set, ulong[] other)
    {
        bool changed = false;
        for (int w = 0; w < set.Length; w++)
        {
            var kept = set[w] & other[w];
            if (kept == set[w]) continue;
            set[w] = kept;
            changed = true;
        }
        return changed;
    }

    static bool Equal(ulong[] a, ulong[] b)
    {
        for (int w = 0; w < a.Length; w++)
            if (a[w] != b[w]) return false;
        return true;
    }

    static bool IsEmpty(ulong[] set)
    {
        foreach (var word in set)
            if (word != 0) return false;
        return true;
    }
}
