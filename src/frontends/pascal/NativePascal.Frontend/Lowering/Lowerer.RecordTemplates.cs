// Generic records' structs lowered once as HNIR templates (the generics draft, Documents/architecture/generics-v1-draft.md, section
// 12.11, item 2's part 3; TO-DO-PAS "Native Pascal: Generic Records as Templates"). A generic record of a unit or a program, or
// nested in a class or a record that is not generic (RecordTemplateKind, TemplateContainer: not in a generic type or a routine,
// of no variant part; packed, under {$A} below 8 or declared end align N too, TO-DO-PAS "Native Pascal: Generic Records' Other
// Kinds and Their Last Methods as Templates"), whose fields are each of one of its type parameters, of a pointer to or a dynamic
// array of one (MadeField), of another generic record's instance at them (InnerRecordField), of an enumeration or a set it
// declares (RecordNestedPlain; TO-DO-PAS "Native Pascal: Generic Records' Last Methods, Variant Parts and Nested Generics as
// Templates"), or of a closed type its value hooks take (HookTaken: an ordinal, a real, a pointer, a class, a set, a
// short string, a long string, a managed record, an interface, a variant, a dynamic array or a record of such values), whose
// class variables are generic globals (ClassVarTemplate), and whose Initialize, Finalize and Assign operators are of the forms a
// template takes (RecordOperatorKind), has one struct, Unit.TPair<T> (RecordTemplateName), with its type parameters, its fields
// of a type parameter HNIR's TypeParameterType, naming its value hooks as templates of them where its values may need one
// (RecordTemplateHooks; TO-DO-PAS "Native Pascal: Generic Records' Value Hooks and Their Other Kinds as Templates"). An instance of it
// is that struct at its type arguments (TypeArgumentsOf), which the platform's pass instantiates with its hooks, where each argument a field holds is a type
// whose release runs no code or one the hooks take, its operators' templates take its arguments, and the instance's fields lie
// where the struct's natural layout puts them, as Delphi lays it out (LaysOutNaturally: a set of 4 bytes after a Byte is at 1 in
// Delphi, at 4 in a struct of its u32); any other instance (of a WideString, or laid out otherwise) is a struct
// of its own, as the frontend made every instance before (Lowerer.Records.cs). The record's methods are templates where they can
// be (below), the others lowered for each instance (Lowerer.Generics.cs), taking the template's struct at the instance's
// arguments as Self. A struct's fields as a value of it holds them are its definition's at its type arguments (StructFields),
// which the frontend's decisions by a struct's fields read (its layout, its counted parts, its value hooks for the platform's rule
// of a parameter passed in place where in memory, Lowerer.Procedural.cs' RuleInPlace).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The generic records' definitions by their template struct's name, null for one that is no template (RecordTemplateName).</summary>
    readonly Dictionary<TypeSymbol, string?> recordTemplates = new(ReferenceEqualityComparer.Instance);
    /// <summary>How many generic records' template structs are being defined.</summary>
    int definingRecordTemplates;

    /// <summary>
    /// The name of a generic record's template struct (this file's head), made with the struct when first asked for: its
    /// definition's name with its type parameters, Unit.TPair&lt;T&gt;; null for a definition that is no template.
    /// </summary>
    string? RecordTemplateName(TypeSymbol definition)
    {
        if (recordTemplates.TryGetValue(definition, out var known)) return known;
        // No template while its fields are lowered: a field's type that names an instance of it gives a struct of its own.
        recordTemplates[definition] = null;
        if (!RecordTemplateKind(definition)) return null;
        var allParams = AllTypeParametersOf(definition);
        var name = ModuleName(definition, "<" + string.Join(",", allParams.Select(parameter => parameter.Name)) + ">");
        if (FromLibrary(definition) && definition.Unit!.Library!.Code.Structs.FirstOrDefault(s => s.Name == name) is { } libStruct)
        {
            structs[name] = libStruct;
            recordTemplates[definition] = name;
            return name;
        }
        var at = definition.Declaration;
        var fields = ImmutableArray.CreateBuilder<Field>(definition.Fields.Count);
        definingRecordTemplates++;
        try
        {
            foreach (var field in definition.Fields)
                fields.Add(new Field(field.Name, field.Type!.TypeKind == TypeKind.TypeParameter ? new TypeParameterType(field.Type.Name)
                    : MadeField(definition, field) is { } element ? MadeFieldType(field.Type, element)
                    : InnerRecordField(definition, field)
                        ?? (TemplateClassField(definition, field) ? ClassTypeOf(field.Type, field.Declaration ?? at)
                        : TemplateProceduralField(definition, field) ? Lower(field.Type, field.Declaration ?? at)
                        : Lower(field.Type, field.Declaration ?? at))));
        }
        finally
        {
            definingRecordTemplates--;
        }
        var typeParameters = ImmutableArray.CreateRange(allParams.Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? at)));
        int declaredAlignment = !definition.IsPacked && definition.DeclaredAlignment is > 1 and var declared ? declared : 0;
        structs[name] = new StructDef(name, fields.MoveToImmutable()) { Span = SpanOf(at), TypeParameters = typeParameters, Alignment = declaredAlignment };
        recordTemplates[definition] = name;
        // Its Initialize and Finalize operators without parameters, which its hooks call: templates of its type parameters, or no
        // template of the record at all (RecordOperatorsTemplates).
        if (!RecordOperatorsTemplates(definition))
        {
            UndoRecordTemplate(definition, name);
            return null;
        }
        RecordTemplateHooks(definition, name, typeParameters);
        return name;
    }

    /// <summary>
    /// Whether a generic record's Initialize, Finalize and Assign operators, where it declares them, are templates of its type
    /// parameters (IsTemplate, RecordMethodKind), which its value hooks call with them (RecordTemplateHooks).
    /// </summary>
    bool RecordOperatorsTemplates(TypeSymbol definition)
    {
        foreach (var kind in new[] { "Initialize", "Finalize", "Assign" })
            if (ManagementOperator(definition, kind) is { } management && !IsTemplate(management)) return false;
        return true;
    }

    /// <summary>
    /// Whether a generic record's Initialize, Finalize or Assign operator is of a form a template takes: Initialize and Finalize
    /// without parameters, methods of the record whose Self is the value they begin or end (SelfOperator), or of one parameter, a var or
    /// an out one of the record's own type (OwnRecordType); Assign of its two, the target a var one and the source a var or a const
    /// [Ref] one of the record's own type, as the binder takes it.
    /// </summary>
    static bool RecordOperatorKind(RoutineSymbol management, TypeSymbol definition) =>
        SelfOperator(management)
        || management.Parameters.Count == (management.Name.Equals("Assign", StringComparison.OrdinalIgnoreCase) ? 2 : 1)
            && management.Parameters.All(parameter => OwnRecordType(parameter.Type, definition) && PassedAsPlace(parameter));

    /// <summary>Whether a parameter is passed by reference whatever its type: var, out, or const [Ref] (as the binder reads it, ConstRef, or Const with [Ref]).</summary>
    static bool PassedAsPlace(ParameterSymbol parameter) =>
        parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out or ParameterModifier.ConstRef
        || parameter.Modifier == ParameterModifier.Const && IsRefParameter(parameter);

    /// <summary>
    /// Whether a type is a generic record's own type in its methods: the definition itself, or its instance at its own type
    /// parameters (TDuo&lt;T&gt; in TDuo&lt;T&gt;'s methods), the template's struct at them (RecordTemplateInstance).
    /// </summary>
    static bool OwnRecordType(TypeSymbol? type, TypeSymbol definition) =>
        type is not null && (ReferenceEquals(type, definition)
            || CanonicalDefinitionOf(type) == definition && AllTypeArgumentsOf(type).SequenceEqual(AllTypeParametersOf(definition)));

    /// <summary>
    /// A generic record's template struct given up where its operators are no templates (RecordOperatorsTemplates): the struct
    /// gone, the definition no template, and its methods decided while it was taken as one decided again.
    /// </summary>
    void UndoRecordTemplate(TypeSymbol definition, string name)
    {
        structs.Remove(name);
        recordTemplates[definition] = null;
        foreach (var routine in templates.Keys.Where(routine => routine.Container == definition).ToList())
        {
            templates.Remove(routine);
            factTemplates.Remove(routine);
            valuedParameters.Remove(routine);
            informedParameters.Remove(routine);
            objectParameters.Remove(routine);
            testedParameters.Remove(routine);
            madeParameters.Remove(routine);
            codedParameters.Remove(routine);
            ownValueTemplates.Remove(routine);
            ownConstTemplates.Remove(routine);
            otherRecordTypes.Remove(routine);
            templatesDecided.Remove(routine);
            ForgetRecordsHeld(routine);
        }
    }

    // ----- A generic record's value hooks as templates (the generics draft's sections 12.3 and 12.11, item 2's part 3; TO-DO-PAS
    // "Native Pascal: Generic Records' Value Hooks and Their Other Kinds as Templates"): a template struct with a field of a type
    // parameter of values, of a closed type whose release runs code, or an Initialize or Finalize operator names its value hooks,
    // each a static template function of the record's type parameters (RecordTemplateHooks), made as a managed record's hooks are
    // (Lowerer.ManagedRecords.cs' ValueHooks): a field of a type parameter begun, assigned and ended by HNIR's ValueHook, which
    // the platform's pass makes its argument's hook, an assignment or its release; a closed field as the frontend begins, assigns
    // and ends it, by its type; the operators called with the record's type parameters. The pass makes an instance's hooks with
    // it and drops those whose body does nothing (TDuo<T>[i32] names none), and passes the struct as one with hooks still (the
    // generics draft's section 12.10, item 9: the definition decides). So an instance at arguments whose release runs code (an
    // interface, a variant, a managed record) is the template's struct too (HookTaken). -----

    /// <summary>
    /// A generic record's template struct's value hooks (this section): the ValueInitializer, $Initialize&lt;Unit.TDuo&lt;T&gt;&gt;,
    /// which begins a value as a class's field and a dynamic array's element are begun (InitializeValue as a field's); the
    /// Assigner, $Assign&lt;Unit.TDuo&lt;T&gt;&gt;, where a field of a type parameter or a closed field whose assignment calls an
    /// Assign is; the Finalizer, $Finalize&lt;Unit.TDuo&lt;T&gt;&gt;, which ends a value as Finalize does (FinalizeParts: its
    /// Finalize, then its fields from the last). None where its body does nothing at any argument.
    /// </summary>
    void RecordTemplateHooks(TypeSymbol definition, string name, ImmutableArray<TypeParameterDef> typeParameters)
    {
        var self = new StructType(name) { TypeArguments = RecordTypeArguments(definition, definition.Declaration) };
        var at = (definition.Declaration ?? compilation.MainUnit!.Syntax)!;
        // Made outside the routine being lowered, whose template or instance's substitution the closed fields' types take no part of.
        var outer = (template, specialization);
        (template, specialization) = (null, null);
        try
        {
            var initializer = TemplateHookFunction("Initialize", self, typeParameters, false, (place, _, into) => RecordTemplateInitialize(definition, name, place, at, into));
            var assigner = RecordTemplateAssigns(definition)
                ? TemplateHookFunction("Assign", self, typeParameters, true, (place, source, into) => RecordTemplateAssign(definition, name, place, source!, at, into)) : null;
            var finalizer = TemplateHookFunction("Finalize", self, typeParameters, false, (place, _, into) => RecordTemplateFinalize(definition, name, place, at, into));
            structs[name] = structs[name] with { ValueInitializer = initializer, Assigner = assigner, Finalizer = finalizer };
        }
        finally
        {
            (template, specialization) = outer;
        }
    }

    /// <summary>A template struct's value hook (Lowerer.ManagedRecords.cs' HookFunction) as a template of the record's type parameters; null where its body is empty.</summary>
    string? TemplateHookFunction(string kind, StructType self, ImmutableArray<TypeParameterDef> typeParameters, bool assigns, Action<Expr, Expr?, ImmutableArray<Stmt>.Builder> build)
    {
        if (HookFunction(kind, self, assigns, build) is not { } hook) return null;
        for (int i = functions.Count - 1; i >= 0; i--)
            if (functions[i].Name == hook)
            {
                functions[i] = functions[i] with { TypeParameters = typeParameters };
                break;
            }
        return hook;
    }

    /// <summary>A field of a generic record's definition of one of its type parameters of values (not of the class constraint), as HNIR's TypeParameterType; null for another field.</summary>
    static TypeParameterType? ValuedField(FieldSymbol field) =>
        field.Type is { TypeKind: TypeKind.TypeParameter } parameter && !ClassKind(parameter) ? new TypeParameterType(parameter.Name) : null;

    /// <summary>
    /// The type parameter of a generic record's own that its definition's field holds through a pointer to it or a dynamic array of
    /// it (^T, TArray&lt;T&gt;, array of T; Lowerer.Templates.cs' MadeElement; TO-DO-PAS "Native Pascal: Generic Records' Other
    /// Kinds and Their Last Methods as Templates"), HNIR's T* and T[] in the template's struct (MadeFieldType), which the platform's
    /// pass closes as it closes a template routine's values of them; null for any other field.
    /// </summary>
    static TypeSymbol? MadeField(TypeSymbol definition, FieldSymbol field) =>
        field.Type is { } type && type.TypeKind != TypeKind.TypeParameter && MadeElement(type) is { } element && AllTypeParametersOf(definition).Contains(element) ? element : null;

    /// <summary>
    /// A generic record's field of another generic record's instance at its own type parameters (Inner: TBox&lt;T&gt;; TO-DO-PAS
    /// "Native Pascal: Generic Records' Last Methods, Variant Parts and Nested Generics as Templates") as its template struct holds
    /// it: the other's template struct at them (Unit.TBox&lt;T&gt;[T]), begun, assigned and ended by the struct's value hooks through
    /// ValueHook, which the platform's pass makes the other's instance's hooks, an assignment or nothing; its fields reached in the
    /// record's methods (Inner.V; IsRecordTemplateMember), its methods not called there; an instance the template's where the field's
    /// instance is the other's template struct (RecordTemplateInstance). Null for any other field.
    /// </summary>
    StructType? InnerRecordField(TypeSymbol definition, FieldSymbol field)
    {
        if (field.Type is not { TypeKind: TypeKind.Record, IsObject: false } type) return null;
        if (CanonicalDefinitionOf(type) is not { } inner || inner == definition) return null;
        var args = AllTypeArgumentsOf(type);
        if (args.Count == 0 || !args.Any(Open)) return null;
        var allParams = AllTypeParametersOf(definition);
        if (!args.All(argument => argument.TypeKind == TypeKind.TypeParameter && allParams.Contains(argument) || !Open(argument))
            || RecordTemplateName(inner) is not { } name)
            return null;
        return new StructType(name) { TypeArguments = AllTypeArgumentsHnirOf(type, field.Declaration ?? definition.Declaration) };
    }

    /// <summary>A generic record's field of a pointer to or a dynamic array of one of its type parameters (MadeField) as its template struct holds it: T* or T[].</summary>
    HType MadeFieldType(TypeSymbol type, TypeSymbol element)
    {
        var parameter = new TypeParameterType(element.Name);
        if (TypeRelations.Root(type).TypeKind == TypeKind.Pointer) return new PointerType(parameter);
        usesArrays = true;
        return new ArrayType(parameter);
    }

    /// <summary>
    /// Whether a generic record's instance holds each field of a pointer to or a dynamic array of one of its type parameters
    /// (MadeField) as the closed lowering of its type holds it (RecordTemplateInstance): the template's struct's field at the
    /// instance's type arguments (StructFields), as the platform's pass closes it, the closed code's type of it, so that the
    /// instance's values cross between the template's code and the closed code as they are; and where it is a dynamic array, its
    /// argument one whose release runs no code (QuietCounted), released by the platform with the array in any order.
    /// </summary>
    bool MadeFieldsAgree(TypeSymbol definition, TypeSymbol root, StructType type, SyntaxNode? at)
    {
        var fields = StructFields(type);
        var allParams = AllTypeParametersOf(definition);
        var allArgs = AllTypeArgumentsOf(root);
        for (int i = 0; i < definition.Fields.Count && i < root.Fields.Count && i < fields.Length; i++)
        {
            if (MadeField(definition, definition.Fields[i]) is not { } element) continue;
            int index = allParams.IndexOf(element);
            if (index < 0 || index >= allArgs.Count || root.Fields[i].Type is not { } closed) return false;
            if (TypeRelations.Root(closed).TypeKind == TypeKind.DynamicArray && !QuietCounted(allArgs[index], 0)) return false;
            if (!Lower(closed, at).Equals(fields[i].Type)) return false;
        }
        return true;
    }

    /// <summary>
    /// A template struct's value initializer's body (RecordTemplateHooks), as InitializeValue begins a record as a class's field:
    /// without an Initialize of its own, its fields that end begun one after another, a field of a type parameter by
    /// ValueHook(Initialize), ended by ValueHook(Finalize) where one after it raises, in a try only where a part that ends comes
    /// before one that begins, which type facts say of a type parameter's (TypeFact Managed, Initializes), so that the pass keeps
    /// the try only where an argument needs it (BeginParts); with its own Initialize, its fields' first, then it.
    /// </summary>
    void RecordTemplateInitialize(TypeSymbol definition, string name, Expr place, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        var initialize = ManagementOperator(definition, "Initialize");
        if (initialize is not null)
        {
            foreach (var field in definition.Fields)
            {
                var fieldPlace = new FieldRef(place, name, field.Name);
                if (ValuedField(field) is not null || InnerRecordField(definition, field) is not null) into.Add(Hook(ValueHookKind.Initialize, fieldPlace, null, at));
                else if (field.Type is { } closed && closed.TypeKind != TypeKind.TypeParameter && MadeField(definition, field) is null
                    && !TemplateClassField(definition, field) && !TemplateProceduralField(definition, field) && IsManaged(closed))
                    InitializeValue(fieldPlace, closed, at, into);
            }
            into.Add(new ExprStmt(new H.Call(FunctionOf(initialize), [place]) { Span = SpanOf(at), TypeArguments = RecordTypeArguments(definition, at) }) { Span = SpanOf(at) });
            return;
        }
        var parts = new List<(ImmutableArray<Stmt> Begin, ImmutableArray<Stmt> End)>();
        var conditions = new List<(Expr? Begins, Expr? Ends)>();
        foreach (var field in definition.Fields)
        {
            var fieldPlace = new FieldRef(place, name, field.Name);
            // A field of a type parameter, or of another generic record's struct at them (InnerRecordField), by its facts.
            if ((ValuedField(field) as HType ?? InnerRecordField(definition, field)) is { } valued)
            {
                parts.Add(([Hook(ValueHookKind.Initialize, fieldPlace, null, at)], [Hook(ValueHookKind.Finalize, fieldPlace, null, at)]));
                conditions.Add((Fact(TypeFactKind.Initializes, valued), Fact(TypeFactKind.Managed, valued)));
                continue;
            }
            // A pointer to or a dynamic array of a type parameter (MadeField): nothing to begin, the array released by the platform.
            if (field.Type is not { } closed || closed.TypeKind == TypeKind.TypeParameter || MadeField(definition, field) is not null
                || TemplateClassField(definition, field) || TemplateProceduralField(definition, field) || !NeedsFinalization(closed)) continue;
            var begin = ImmutableArray.CreateBuilder<Stmt>();
            if (IsManaged(closed)) InitializeValue(fieldPlace, closed, at, begin, asField: true);
            var end = ImmutableArray.CreateBuilder<Stmt>();
            FinalizeParts(fieldPlace, closed, at, end);
            parts.Add((begin.ToImmutable(), end.ToImmutable()));
            conditions.Add((begin.Count > 0 ? True : null, end.Count > 0 ? True : null));
        }
        // A try where a part that ends comes before one that begins (BeginParts), a type parameter's by its facts.
        Expr? raises = null;
        for (int k = 0; k < conditions.Count; k++)
            for (int j = 0; j < k; j++) raises = Either(raises, Both(conditions[j].Ends, conditions[k].Begins));
        var plain = ImmutableArray.CreateBuilder<Stmt>();
        foreach (var part in parts) plain.AddRange(part.Begin);
        if (raises is null)
        {
            into.AddRange(plain);
            return;
        }
        var guarded = ImmutableArray.CreateBuilder<Stmt>();
        BeginParts(parts, fromFirst: false, guarded);
        if (ReferenceEquals(raises, True)) into.AddRange(guarded);
        else into.Add(new If(raises, new H.Block(guarded.ToImmutable()), new H.Block(plain.ToImmutable())) { Span = SpanOf(at) });
    }

    /// <summary>The condition that always holds (RecordTemplateInitialize's Either and Both); null is the one that never does.</summary>
    static readonly Expr True = new Const(true, HType.Bool);

    /// <summary>Either of two conditions (null never holds, True always), folded where one of them is known.</summary>
    static Expr? Either(Expr? left, Expr? right) =>
        left is null ? right : right is null ? left : ReferenceEquals(left, True) || ReferenceEquals(right, True) ? True : new Binary(BinaryOp.LogicalOr, left, right);

    /// <summary>Both of two conditions (null never holds, True always), folded where one of them is known.</summary>
    static Expr? Both(Expr? left, Expr? right) =>
        left is null || right is null ? null : ReferenceEquals(left, True) ? right : ReferenceEquals(right, True) ? left : new Binary(BinaryOp.LogicalAnd, left, right);

    /// <summary>
    /// Whether a generic record's template struct names an assigner (RecordTemplateHooks): a field of a type parameter of values, whose
    /// argument's assignment may call an Assign, or a closed field whose assignment calls one (AssignsByOperator).
    /// </summary>
    bool RecordTemplateAssigns(TypeSymbol definition) =>
        ManagementOperator(definition, "Assign") is not null
        || definition.Fields.Any(field => ValuedField(field) is not null || InnerRecordField(definition, field) is not null
            || field.Type is { } closed && closed.TypeKind != TypeKind.TypeParameter && MadeField(definition, field) is null
                && !TemplateClassField(definition, field) && !TemplateProceduralField(definition, field) && IsManaged(closed) && AssignsByOperator(closed));

    /// <summary>
    /// A template struct's assigner's body (RecordTemplateHooks), as AssignValue assigns a record without an Assign of its own field by
    /// field: a field of a type parameter by ValueHook(Assign), which the pass makes its argument's assigner or an assignment; a closed
    /// field whose assignment calls an Assign by it (AssignValue); any other assigned, so that the pass drops an assigner that only
    /// copies each field (TDuo&lt;T&gt;[i32]).
    /// </summary>
    void RecordTemplateAssign(TypeSymbol definition, string name, Expr target, Expr source, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        // Its own Assign: called with the record's type parameters, the hook's target and source its places by reference.
        if (ManagementOperator(definition, "Assign") is { } assign)
        {
            into.Add(new ExprStmt(new H.Call(FunctionOf(assign), [target, source]) { Span = SpanOf(at), TypeArguments = RecordTypeArguments(definition, at) }) { Span = SpanOf(at) });
            return;
        }
        foreach (var field in definition.Fields)
        {
            var (to, from) = (new FieldRef(target, name, field.Name), new FieldRef(source, name, field.Name));
            if (ValuedField(field) is not null || InnerRecordField(definition, field) is not null) into.Add(Hook(ValueHookKind.Assign, to, from, at));
            else if (field.Type is { } closed && closed.TypeKind != TypeKind.TypeParameter && MadeField(definition, field) is null
                && !TemplateClassField(definition, field) && !TemplateProceduralField(definition, field) && IsManaged(closed) && AssignsByOperator(closed))
                AssignValue(to, from, closed, at, into);
            else into.Add(new Assign(to, from) { Span = SpanOf(at) });
        }
    }

    /// <summary>
    /// A template struct's finalizer's body (RecordTemplateHooks), as FinalizeParts ends a record: its own Finalize, then its fields
    /// from the last, a field of a type parameter by ValueHook(Finalize), which the pass makes its argument's finalizer or its release
    /// in its place, a closed field whose release runs code (ReleaseRunsCode) or a managed one as FinalizeParts ends it; a closed one
    /// whose release runs none (a string) left to the platform after it, as nothing sees it, so that the pass drops a finalizer that
    /// does nothing (TDuo&lt;T&gt;[i32]).
    /// </summary>
    void RecordTemplateFinalize(TypeSymbol definition, string name, Expr place, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (ManagementOperator(definition, "Finalize") is { } finalize)
            into.Add(new ExprStmt(new H.Call(FunctionOf(finalize), [place]) { Span = SpanOf(at), TypeArguments = RecordTypeArguments(definition, at) }) { Span = SpanOf(at) });
        for (int i = definition.Fields.Count - 1; i >= 0; i--)
        {
            var field = definition.Fields[i];
            var fieldPlace = new FieldRef(place, name, field.Name);
            if (ValuedField(field) is not null || InnerRecordField(definition, field) is not null) into.Add(Hook(ValueHookKind.Finalize, fieldPlace, null, at));
            else if (field.Type is { } closed && closed.TypeKind != TypeKind.TypeParameter && MadeField(definition, field) is null
                && !TemplateClassField(definition, field) && !TemplateProceduralField(definition, field) && (IsManaged(closed) || ReleaseRunsCode(closed)))
                FinalizeParts(fieldPlace, closed, at, into);
        }
    }

    /// <summary>
    /// Whether a value of a type is one a template struct's value hooks take as the frontend's struct of the instance took it, as a
    /// closed field of the definition or as a type argument a field holds (RecordTemplateKind, RecordTemplateInstance): whose release
    /// runs no code (QuietCounted); a managed record or a static array of them, begun, assigned and ended by its own hooks; an
    /// interface (not a dispinterface), a variant, a dynamic array of such values, ended by its release; a record or a static
    /// array of such values whose counted parts dcc64 37.0 releases in the platform's order (not ReleasedInOtherOrder), whose
    /// release in the hook's place is then the frontend's. A procedural value and a file too. Not a WideString, an old-style object.
    /// </summary>
    bool HookTaken(TypeSymbol type, int depth)
    {
        if (depth > 16) return false;
        if (QuietCounted(type, depth)) return true;
        var root = TypeRelations.Root(type);
        if (root.IsObject) return false;
        if (IsManaged(type)) return root.TypeKind is TypeKind.Record or TypeKind.Array;
        return root.TypeKind switch
        {
            TypeKind.Interface => !TypeLayout.IsDispinterface(root),
            TypeKind.Variant => true,
            // A procedural value, a delegate the platform counts and releases in its place, from the last field, as dcc64 37.0 releases
            // a reference to a routine (TO-DO-PAS "Native Pascal: Generic Records' Generic Methods, Their Last Own-Type Forms and Their
            // Other Kinds as Templates"); a file, System's TFileRec, whose name the platform releases.
            TypeKind.Procedural => true,
            TypeKind.File => QuietCounted(SystemTypeSymbol("TFileRec"), depth + 1),
            TypeKind.DynamicArray => root.ElementType is { } element && HookTaken(element, depth + 1),
            TypeKind.Record => !ReleasedInOtherOrder(type) && AllFields(root).All(field => field.Type is { } fieldType && HookTaken(fieldType, depth + 1)),
            TypeKind.Array => !ReleasedInOtherOrder(type) && Shape(root).Element is { } element && HookTaken(element, depth + 1),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a generic record's definition is one whose struct is a template (this file's head): a record of a unit or a
    /// program, or nested in a class or a record that is not generic nor in a generic type or a routine (TemplateContainer), not an
    /// old-style object, of no variant part (whose layout in a generic record's instance dcc64 37.0 gives otherwise than in a record
    /// that is not generic), its class variables each of a closed type or of one of its type parameters (ClassVarTemplate); packed,
    /// under {$A} below 8 or declared end align N too, its instances the
    /// template's only where the struct's natural layout is Delphi's (LaysOutNaturally; TO-DO-PAS "Native Pascal: Generic Records'
    /// Other Kinds and Their Last Methods as Templates"); its nested types each its instance's, an enumeration or a set of one a
    /// field's type and its methods' values as one HNIR type at every instance (RecordNestedPlain), any other the frontend's instance's
    /// where a method uses it and no template's where a field is of it; its fields each of one of its type parameters, of a pointer to
    /// or a dynamic array of one (MadeField), of another generic record's instance at them (InnerRecordField), or of a closed type its
    /// value hooks take (HookTaken); its Initialize, Finalize and Assign operators of the forms a template takes
    /// (RecordOperatorKind), templates its hooks call (RecordOperatorsTemplates).
    /// </summary>
    bool RecordTemplateKind(TypeSymbol definition)
    {
        if (definition is not { TypeKind: TypeKind.Record, TypeArguments.Count: 0, GenericDefinition: null, Original: null, IsObject: false }
            || AllTypeParametersOf(definition).Count == 0 || definition.VariantPart is not null || !TemplateContainerNested(definition))
            return false;
        var allParams = AllTypeParametersOf(definition);
        foreach (var kind in new[] { "Initialize", "Finalize", "Assign" })
            if (ManagementOperator(definition, kind) is { } management && !RecordOperatorKind(management, definition)) return false;
        // Its class variables, each a generic global of a closed type or of one of its type parameters (ClassVarTemplate).
        foreach (var member in definition.Members?.Symbols ?? [])
            if (member is FieldSymbol { IsClassVar: true } classVar)
            {
                if (classVar.Type is not { } classVarType) return false;
                if (classVarType.TypeKind == TypeKind.TypeParameter ? !allParams.Contains(classVarType) : MadeOfTypeParameter(classVarType, 0)) return false;
            }
        foreach (var field in definition.Fields)
        {
            if (field.Type is not { } type || field.IsClassVar) return false;
            if (type.TypeKind == TypeKind.TypeParameter)
            {
                if (!allParams.Contains(type)) return false;
                continue;
            }
            if (MadeField(definition, field) is not null) continue;
            // An enumeration or a set the record declares, one HNIR type at every instance (RecordNestedPlain); another generic record's
            // instance at its type parameters, that record's template struct at them (InnerRecordField); a template class or procedural field.
            if (RecordNestedPlain(type) == definition || InnerRecordField(definition, field) is not null
                || TemplateClassField(definition, field) || TemplateProceduralField(definition, field))
                continue;
            if (Open(type) || !HookTaken(type, 0) || IsCodeField(field)) return false;
        }
        return true;
    }

    /// <summary>
    /// The generic record a type is declared in, by its definition, where the type is one whose values the lowering takes as one
    /// HNIR type at every instance of the record (TO-DO-PAS "Native Pascal: Generic Records' Last Methods, Variant Parts and Nested
    /// Generics as Templates"): an enumeration the record declares, or a set of one or of an ordinal type made of no type parameter,
    /// the definition's or its instance's at its own type parameters (TDuo&lt;T&gt;.TKind), each instance's its own type of the same
    /// values (TDuo&lt;Integer&gt;.TKind), a field of the template's struct and a value of its methods' templates as an ordinal or a
    /// set is, never a type argument nor TypeInfo's (Lowerer.Templates.cs' TemplateBody); null for any other type.
    /// </summary>
    static TypeSymbol? RecordNestedPlain(TypeSymbol type, int depth = 0)
    {
        if (depth > 4 || type.TypeParameters.Count > 0 || type.TypeArguments.Count > 0) return null;
        // A set of such an enumeration, declared in the record or class or written in a body ([kA, kB]).
        if (type.TypeKind == TypeKind.Set && type.ElementType is { } element && RecordNestedPlain(element, depth + 1) is { } elementOwner) return elementOwner;
        if (type.Container is not TypeSymbol { TypeKind: TypeKind.Record or TypeKind.Class } owner
            || CanonicalDefinitionOf(owner) is not { } definition
            || !ReferenceEquals(owner, definition) && !OwnRecordType(owner, definition))
            return null;
        return type.TypeKind == TypeKind.Enumeration
            || type.TypeKind == TypeKind.Set && type.ElementType is { } ordinal && ordinal.Container != owner && !MadeOfTypeParameter(ordinal, 0) ? definition : null;
    }

    /// <summary>Whether a type is, or is made of, a nested enumeration/set a generic type declares (RecordNestedPlain): a type argument no template can name.</summary>
    static bool HoldsRecordNested(TypeSymbol type, int depth) =>
        depth <= 8 && (RecordNestedPlain(type) is not null || type.Container is TypeSymbol { TypeKind: TypeKind.Record or TypeKind.Class, TypeParameters.Count: > 0 } && type.TypeKind is TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Set
            || type.TypeArguments.Any(argument => HoldsRecordNested(argument, depth + 1)) || PartsOf(type).Any(part => HoldsRecordNested(part, depth + 1)));

    /// <summary>
    /// Whether a generic record is declared where its template may stand for each of its instances (RecordTemplateKind): in a unit
    /// or a program, or nested in classes or records that are neither generic nor old-style objects, in a unit (Unit.TOuter.TInner&lt;T&gt;),
    /// whose instances are each the definition's at their arguments alone; not in a generic type, whose instances each have a nested
    /// generic type of their own (the generics draft's section 12.11, item 2's part 6), nor in a routine.
    /// </summary>
    static bool TemplateContainer(TypeSymbol definition)
    {
        for (var container = definition.Container; container is not null; container = container.Container)
            switch (container)
            {
                case UnitSymbol:
                    return true;
                case TypeSymbol { TypeParameters.Count: 0, TypeArguments.Count: 0, GenericDefinition: null, IsObject: false } outer
                    when outer.TypeKind is TypeKind.Class or TypeKind.Record:
                    continue;
                default:
                    return false;
            }
        return false;
    }

    /// <summary>
    /// A generic record's instance as its template's struct at its type arguments (this file's head), where its definition is a
    /// template and the instance is one it takes: each argument a field holds of a type whose values hold nothing whose release
    /// runs code (QuietCounted), or, where the struct names value hooks, of a type they take (HookTaken), its Initialize and
    /// Finalize operators' templates taking its arguments (InstanceFits), and its fields where the struct's natural layout puts
    /// them (LaysOutNaturally); in a template, an instance of its type parameters too, as they are. Null for any other record,
    /// which is a struct of its own.
    /// </summary>
    StructType? RecordTemplateInstance(TypeSymbol root, SyntaxNode? at)
    {
        if (root.TypeKind != TypeKind.Record) return null;
        if (CanonicalDefinitionOf(root) is not { } definition || RecordTemplateName(definition) is not { } name) return null;
        bool open = template is not null || definingClassTemplates > 0 || definingRecordTemplates > 0 || definingInterfaceTemplates > 0;
        // The definition itself, in a template of its methods: its struct at its own type parameters (Self's).
        if (ReferenceEquals(root, definition))
            return open ? new StructType(name) { TypeArguments = RecordTypeArguments(definition, at) } : null;
        var allArgs = AllTypeArgumentsOf(root);
        if (allArgs.Any(argument => MadeOfTypeParameter(argument, 0)) || open && allArgs.Any(HoldsDefinition))
            return open && allArgs.All(argument => argument.TypeKind == TypeKind.TypeParameter || HeldArgument(argument, 0))
                ? new StructType(name) { TypeArguments = AllTypeArgumentsHnirOf(root, at) } : null;
        // Its class variables another instance's, which the template's methods would not name (ClassVarPlace): the frontend's struct.
        if (!OwnClassVariables(root)) return null;
        var allParams = AllTypeParametersOf(definition);
        if (allParams.Count != allArgs.Count) return null;
        bool hooked = structs[name] is { } made && (made.ValueInitializer is not null || made.Assigner is not null || made.Finalizer is not null);
        for (int i = 0; i < allParams.Count && i < allArgs.Count; i++)
            if (definition.Fields.Any(field => field.Type == allParams[i])
                && !(QuietCounted(allArgs[i], 0) || hooked && HookTaken(allArgs[i], 0)))
                return null;
        // Its operators' templates, which its hooks call with its arguments, take them as its own operators would be lowered.
        foreach (var kind in new[] { "Initialize", "Finalize", "Assign" })
            if (ManagementOperator(definition, kind) is { } operatorTemplate && ManagementOperator(root, kind) is { } instanceOperator
                && !InstanceFits(operatorTemplate, instanceOperator))
                return null;
        // A field of another generic record's or class's instance at its type parameters (InnerRecordField, TemplateClassField).
        for (int i = 0; i < definition.Fields.Count && i < root.Fields.Count; i++)
        {
            if (InnerRecordField(definition, definition.Fields[i]) is not null && (root.Fields[i].Type is not { } inner || RecordTemplateInstance(inner, at) is null))
                return null;
            if (TemplateClassField(definition, definition.Fields[i]) && (root.Fields[i].Type is not { } cls || !HeldFits(definition.Fields[i].Type!, ClassRoot(cls), 0)))
                return null;
        }
        var type = new StructType(name) { TypeArguments = AllTypeArgumentsHnirOf(root, at) };
        return LaysOutNaturally(root, type) && MadeFieldsAgree(definition, root, type, at) ? type : null;
    }

    /// <summary>
    /// Whether a generic record's instance lies as its template's struct at its type arguments lies (RecordTemplateInstance): its
    /// fields in their order, each of the size its type has in the struct, at the offset the struct's natural layout gives it, and
    /// the record's size the struct's, as the backend lays a struct out.
    /// </summary>
    bool LaysOutNaturally(TypeSymbol root, StructType type)
    {
        var fields = StructFields(type);
        if (root.Size is not { } size || fields.Length != root.Fields.Count) return false;
        int declaredAlign = structs[type.Name].Alignment;
        int offset = 0, alignment = Math.Max(1, declaredAlign);
        for (int i = 0; i < fields.Length; i++)
        {
            var field = root.Fields[i];
            var (fieldSize, fieldAlignment) = Natural(fields[i].Type);
            offset = (offset + fieldAlignment - 1) / fieldAlignment * fieldAlignment;
            if (!field.Name.Equals(fields[i].Name, StringComparison.OrdinalIgnoreCase) || field.Offset != offset || field.Type?.Size != fieldSize) return false;
            offset += fieldSize;
            alignment = Math.Max(alignment, fieldAlignment);
        }
        return (offset + alignment - 1) / alignment * alignment == size
            && (declaredAlign <= 1 || alignment == root.Alignment);
    }

    /// <summary>
    /// A generic record's instance's layout (Lowerer.Records.cs' RecordLayoutOf) where it is its template's struct at its type
    /// arguments (RecordTemplateInstance): each field the struct's of its name; null for any other record.
    /// </summary>
    RecordLayout? RecordTemplateLayout(TypeSymbol root, SyntaxNode? at)
    {
        if (RecordTemplateInstance(root, at) is not { } type) return null;
        var layout = new RecordLayout(type);
        var definition = structs[type.Name];
        for (int i = 0; i < root.Fields.Count && i < definition.Fields.Length; i++) layout.Places[root.Fields[i]] = new FieldPlace(definition.Fields[i].Name, null);
        return layout;
    }

    /// <summary>
    /// A struct's fields as a value of it holds them: its definition's, a template's at the struct's type arguments, each field's
    /// type substituted as the platform's pass closes it (Generic.Substitute: a type argument as a value's type); none for a struct
    /// the module does not define.
    /// </summary>
    ImmutableArray<Field> StructFields(StructType type)
    {
        if (!structs.TryGetValue(type.Name, out var definition)) return [];
        if (type.TypeArguments.IsEmpty || definition.TypeParameters.IsEmpty) return definition.Fields;
        var map = Generic.Map(definition.TypeParameters, type.TypeArguments);
        return [.. definition.Fields.Select(field => field with { Type = Generic.Substitute(field.Type, map) })];
    }

    // ----- A generic record's methods as templates (Lowerer.Templates.cs): a method of a record whose struct is a template, a
    // generic one too, neither a destructor, a class constructor, external nor inline, its Initialize, Finalize and Assign of
    // RecordOperatorKind's forms (RecordMethodKind), whose signature and body are a template's (TemplateSignature, TemplateBody), the
    // record's fields of its type parameters places of Self's reached by their names alone (IsRecordTemplateField), or on Self or a
    // parameter of the record's own type by reference (Self.A, Dest.Item; IsRecordTemplateMember, OwnRecordParameter), as a
    // parameter is, values of the record's own type in a record whose values run no code (OwnRecordValue), and the record's other
    // methods and operators it calls templates too (RecordMethodCalled, RecordMethodTaken), each of its instances only called or
    // named as a value the lowering makes of the template (RecordMethodOnlyCalled, RecordMethodValueName), is one function with the
    // record's type parameters, Unit.TPair.Swap<T> (TemplateName), its Self the record's struct at them; each instance's call names
    // it with the record's instance's type arguments (TemplateArgumentsOf), where the instance's struct is the template's
    // (RecordTemplateInstance) and its arguments those the method's template takes (InstanceFits). -----

    /// <summary>The generic record (or nested record in a generic type) whose struct is a template that a method is of; null for any other routine.</summary>
    TypeSymbol? RecordTemplateOwner(RoutineSymbol routine) =>
        routine.Container is TypeSymbol { TypeKind: TypeKind.Record, GenericDefinition: null, Original: null } owner
        && AllTypeParametersOf(owner).Count > 0 && RecordTemplateName(owner) is not null ? owner : null;

    /// <summary>
    /// A template's type parameters (TemplateParametersOf' list): a generic routine's own; a generic record's or class's method's
    /// its owner's (outer first, then own), then the method's own.
    /// </summary>
    IReadOnlyList<TypeSymbol> TemplateParametersOf(RoutineSymbol definition) =>
        (RecordTemplateOwner(definition) ?? ClassTemplateOwner(definition)) is { } owner ? Joined(AllTypeParametersOf(owner), definition.TypeParameters) : definition.TypeParameters;

    /// <summary>Two lists of types, one after the other; the second itself where the first is empty.</summary>
    static IReadOnlyList<TypeSymbol> Joined(IReadOnlyList<TypeSymbol> first, IReadOnlyList<TypeSymbol> second)
    {
        if (first.Count == 0) return second;
        var joined = new List<TypeSymbol>(first.Count + second.Count);
        joined.AddRange(first);
        joined.AddRange(second);
        return joined;
    }

    /// <summary>
    /// A generic record's method's record (RecordMethodTemplate): an instance whose canonical definition's struct is a template,
    /// or the definition itself, whose method a template of the record calls; null for another routine.
    /// </summary>
    TypeSymbol? RecordMethodHolder(RoutineSymbol routine) =>
        routine.Container is TypeSymbol { TypeKind: TypeKind.Record } holder
        && CanonicalDefinitionOf(holder) is { } definition && RecordTemplateName(definition) is not null
            ? holder : null;

    /// <summary>
    /// An instance's type arguments as its template takes them (TemplateParametersOf): a generic routine's own; a generic record's
    /// or class's method's its holder's all type arguments (outer first, then own), then its own.
    /// </summary>
    IReadOnlyList<TypeSymbol> InstanceArgumentsOf(RoutineSymbol instance) =>
        (RecordMethodHolder(instance) ?? ClassMethodHolder(instance)) is { } holder
            ? Joined(AllTypeArgumentsOf(holder), instance.TypeArguments)
            : instance.TypeArguments;

    /// <summary>A generic record's instance's type arguments as HNIR's (AllTypeArgumentsHnirOf); the definition's its type parameters.</summary>
    ImmutableArray<HType> RecordTypeArguments(TypeSymbol holder, SyntaxNode? at) => AllTypeArgumentsHnirOf(holder, at);

    /// <summary>The routine a routine stands for, its Original's, at the end of their line.</summary>
    static RoutineSymbol OriginalOf(RoutineSymbol routine)
    {
        for (int guard = 0; guard < 16 && routine.Original is RoutineSymbol original; guard++) routine = original;
        return routine;
    }

    /// <summary>
    /// The template a generic record's method is (Lowerer.Templates.cs' TemplateDefinition): of an instance's method, its
    /// definition's method where that is a template, the instance's struct the template's (RecordTemplateInstance) and its
    /// arguments those the template takes (InstanceFits); in a template of the record, the definition's method itself, which it
    /// calls with its own type parameters; of a generic method's instance (TDuo&lt;Integer&gt;.Mapped&lt;string&gt;, Put&lt;U&gt;
    /// in a template of the record), whose generic method the binder keeps as the record instance's (GenericOf), the definition's
    /// method that stands at the end of its line (OriginalOf), at the record's arguments and the method's (InstanceArgumentsOf);
    /// null for any other routine.
    /// </summary>
    RoutineSymbol? RecordMethodTemplate(RoutineSymbol routine)
    {
        if (routine.Container is not TypeSymbol { TypeKind: TypeKind.Record } holder) return null;
        if (routine.TypeArguments.Count > 0)
        {
            if (GenericOf(routine) is not { } generic || OriginalOf(generic) is not { } defined || RecordTemplateOwner(defined) is not { } owner || defined.Container != owner)
                return null;
            if (OwnRecordType(holder, owner)) return template is not null && IsTemplate(defined) && InstanceFits(defined, routine) ? defined : null;
            return CanonicalDefinitionOf(holder) == owner && IsTemplate(defined) && RecordTemplateInstance(holder, null) is not null
                && InstanceFits(defined, routine) ? defined : null;
        }
        if (RecordTemplateOwner(routine) is not null) return template is not null && IsTemplate(routine) ? routine : null;
        if (CanonicalDefinitionOf(holder) is not { } record || RecordTemplateName(record) is null || OriginalOf(routine) is not { } method
            || method == routine || method.Container != record)
            return null;
        return IsTemplate(method) && RecordTemplateInstance(holder, null) is not null && InstanceFits(method, routine) ? method : null;
    }

    /// <summary>
    /// Whether a method of a generic record whose struct is a template is of a kind a template is: neither a destructor, a class
    /// constructor, a message method, external nor inline (Expandable); a generic method too (TDuo&lt;T&gt;.Mapped&lt;U&gt;), a
    /// template of the record's type parameters and its own (TemplateParametersOf; TO-DO-PAS "Native Pascal: Generic Records'
    /// Generic Methods, Their Last Own-Type Forms and Their Other Kinds as Templates"); its Initialize, Finalize and Assign
    /// operators only of the forms RecordOperatorKind takes, which its value hooks call (RecordTemplateHooks); its other class
    /// operators (Add, Implicit, Equal...), static functions whose calls Lowerer.Methods.cs' CallOperator makes.
    /// </summary>
    bool RecordMethodKind(RoutineSymbol routine) =>
        !routine.IsVirtual && !routine.IsOverride && !routine.IsAbstract && !routine.IsExternal && routine.MessageId is null
        && routine.Intrinsic == Intrinsic.None && routine.RoutineKind != RoutineKind.Destructor
        // A class operator other than Initialize, Finalize and Assign, a static function of the record's type parameters, its uses
        // calls of it (Lowerer.Methods.cs' CallOperator).
        && (routine.RoutineKind != RoutineKind.Operator || !ManagementName(routine.Name)
            || routine.Container is TypeSymbol owner && ManagementOperator(owner, routine.Name) == routine && RecordOperatorKind(routine, owner))
        && !(routine.IsClassMethod && routine.RoutineKind == RoutineKind.Constructor) && !Expandable(routine);

    /// <summary>Whether a name is a managed record's operator's: Initialize, Finalize or Assign.</summary>
    static bool ManagementName(string name) =>
        name.Equals("Initialize", StringComparison.OrdinalIgnoreCase) || name.Equals("Finalize", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Assign", StringComparison.OrdinalIgnoreCase);

    /// <summary>A record's Initialize or Finalize operator without parameters, a method of the record taking Self (the binder's SelfManagementOperator).</summary>
    static bool SelfOperator(RoutineSymbol routine) =>
        routine is { RoutineKind: RoutineKind.Operator, IsClassMethod: false, Parameters.Count: 0 }
        && (routine.Name.Equals("Initialize", StringComparison.OrdinalIgnoreCase) || routine.Name.Equals("Finalize", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Whether an expression is, in a generic record's method, a field of the record by its name alone, Self's (Lowerer.Templates.cs'
    /// IsTemplatePlace): a place of the template of the type the field has, as a parameter is.
    /// </summary>
    bool IsRecordTemplateField(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax && !(expression.Parent is MemberAccessExpressionSyntax member && member.Name == expression)
        && compilation.GetSymbol(expression) is FieldSymbol { IsClassVar: false, Container: TypeSymbol { TypeKind: TypeKind.Record, GenericDefinition: null, Original: null } owner }
        && AllTypeParametersOf(owner).Count > 0 && RecordTemplateName(owner) is not null;

    /// <summary>
    /// Whether an expression names, in a generic record's method, the record as a place of its own type passed by reference: Self,
    /// or a var, out or const [Ref] parameter of the record's own type (an Assign's Dest and Src), whose fields are the template's
    /// places (IsRecordTemplateMember).
    /// </summary>
    bool IsOwnRecordPlace(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is IdentifierNameSyntax name && compilation.GetSymbol(name) switch
        {
            VariableSymbol { VariableKind: VariableKind.Self, Type: { } self } => OwnRecordOf(self) is not null,
            // A value or const parameter, a local or Result of the record's own type, which a template of a quiet record's method
            // holds as a plain struct, of another record's by its value hooks (OwnValueRecord, HookedOwnRecord).
            VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result, Type: { } own } => OwnRecordOf(own) is not null,
            ParameterSymbol { Type: { } type } => OwnRecordOf(type) is not null,
            _ => false,
        };

    /// <summary>
    /// Whether an expression names, in a generic record's method, a place of the record's own type whose fields are the template's
    /// places (IsOwnRecordPlace) and that may be a method's Self: a const parameter of it too, the caller's variable by reference
    /// (OwnConstKind), which a method called on it writes as dcc64 37.0's does (D.Bump in a method of TDuo&lt;Integer&gt;).
    /// </summary>
    bool IsOwnReceiver(ExpressionSyntax expression) => IsOwnRecordPlace(expression);

    /// <summary>The generic record whose struct is a template that a type is the own type of (OwnRecordType); null for any other type.</summary>
    TypeSymbol? OwnRecordOf(TypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Record || CanonicalDefinitionOf(type) is not { } definition) return null;
        return OwnRecordType(type, definition) && RecordTemplateName(definition) is not null ? definition : null;
    }

    /// <summary>
    /// Whether an expression is, in a generic record's method, a field of the record reached on a place of its own type passed by
    /// reference (Self.A, Dest.Item; IsOwnRecordPlace) or of another of its instances (Result.A of TDuo&lt;U&gt;; IsOtherRecordPlace):
    /// a place of the template of the type the field has, as a field named alone is (IsRecordTemplateField).
    /// </summary>
    bool IsRecordTemplateMember(ExpressionSyntax expression) =>
        expression is MemberAccessExpressionSyntax member && compilation.GetSymbol(member.Name) is FieldSymbol { IsClassVar: false, Container: TypeSymbol owner }
        && (IsOwnRecordPlace(member.Expression) && OwnRecordOf(owner) is not null
            // Another instance of the record's (Result.A of TDuo<U>; IsOtherRecordPlace).
            || IsOtherRecordPlace(member.Expression) && OtherRecordOf(owner) is not null
            // Another generic record's held in a field of the record (Inner.V of Inner: TBox<T>; IsInnerRecordPlace).
            || IsInnerRecordPlace(member.Expression) && owner == compilation.GetType(WithoutParentheses(member.Expression))
            // Any held generic record template place (P.Key of P: TPair<K,V>, FEntries[I].Key).
            || IsTemplateRecordPlace(member.Expression) && owner == compilation.GetType(WithoutParentheses(member.Expression)));

    /// <summary>
    /// Whether an expression is, in a generic record's method, its field of another generic record's instance at its type parameters
    /// (InnerRecordField), named alone or reached on a place of its own type (Inner, Self.Inner), whose fields are the template's
    /// places (IsRecordTemplateMember).
    /// </summary>
    bool IsInnerRecordPlace(ExpressionSyntax expression)
    {
        var value = WithoutParentheses(expression);
        return (IsRecordTemplateField(value) || IsRecordTemplateMember(value))
            && compilation.GetSymbol(value is MemberAccessExpressionSyntax member ? member.Name : value) is FieldSymbol { IsClassVar: false, Container: TypeSymbol holder } field
            // The definition's field, of an instance's at other type parameters too (Result.Inner of TDuo<U>).
            && InnerRecordField(holder.GenericDefinition ?? holder, field.Original as FieldSymbol ?? field) is not null;
    }

    /// <summary>
    /// Whether a generic record's method's parameter is of the record's own type and passed by reference (an Initialize's or a
    /// Finalize's Dest, an Assign's Dest and Src): a place of the template's struct, whose fields it reaches (IsRecordTemplateMember).
    /// </summary>
    bool OwnRecordParameter(RoutineSymbol definition, ParameterSymbol parameter) =>
        RecordTemplateOwner(definition) is { } owner && OwnRecordType(parameter.Type, owner) && PassedAsPlace(parameter);

    /// <summary>
    /// Whether a generic record's method's template calls another method of the record as a template does (Lowerer.Templates.cs'
    /// TemplateBody): by its name alone, on Self, on a place of the record's own type or on the type (OwnMethodCall), a generic
    /// method's name with its type arguments too (Put&lt;U&gt;), a template too, called (RecordMethodTaken); or names it as a
    /// value its template's thunks make, its method pointer or its address (OwnMethodValue).
    /// </summary>
    bool RecordMethodCalled(RoutineSymbol definition, RoutineSymbol method, SyntaxNode node, ref bool facts, ref bool ownValues, ref bool ownConst,
        HashSet<string> valued, HashSet<string> informed, HashSet<string> objects, HashSet<string> tested, HashSet<string> made, HashSet<string> coded) =>
        node is SimpleNameSyntax name && (OwnMethodCall(name, method) && CalledInTemplate(name) || OwnMethodValue(name, method))
        && RecordMethodTaken(definition, method, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded);

    /// <summary>
    /// The generic routine a generic routine's instance is an instance of, as its template is found (Lowerer.Templates.cs'
    /// TemplateDefinition): a generic record's generic method's instance its definition's method (OriginalOf), where the binder
    /// keeps the record instance's generic method (GenericOf: TDuo&lt;Integer&gt;.Mapped&lt;U&gt;), a generic class's whose
    /// definition is a template likewise (Lowerer.ClassTemplates.cs); any other's GenericOf.
    /// </summary>
    RoutineSymbol? TemplateGenericOf(RoutineSymbol instance) =>
        GenericOf(instance) is { } generic && (RecordMethodHolder(instance) ?? ClassMethodHolder(instance)) is not null ? OriginalOf(generic) : GenericOf(instance);

    /// <summary>
    /// Whether a generic record's method's template takes another method of the record that it calls (RecordMethodCalled) or whose
    /// class operator it uses (a binary or unary operator, a typecast or an implicit conversion; TO-DO-PAS "Native Pascal: Generic
    /// Records' Own Type's Values, Other Operators and Other Kinds as Templates"): a template too, its own type parameters' sets
    /// taking the other's, so that an instance the caller's template takes is one the other's takes too, and a method whose check is
    /// under way taken to have values of each of them, plain ones (madeParameters), and to ask their information.
    /// </summary>
    bool RecordMethodTaken(RoutineSymbol definition, RoutineSymbol method, ref bool facts, ref bool ownValues, ref bool ownConst,
        HashSet<string> valued, HashSet<string> informed, HashSet<string> objects, HashSet<string> tested, HashSet<string> made, HashSet<string> coded)
    {
        if (!IsTemplate(method)) return false;
        if (method == definition) return true;
        // One holding values of the record at other type parameters (otherRecordTypes), whose instances' check the caller's sets do not say.
        if (otherRecordTypes.ContainsKey(method)) return false;
        if (templatesChecked.Contains(method))
        {
            facts = true;
            ownValues = true;
            ownConst = true;
            foreach (var parameter in AllTypeParametersOf((RecordTemplateOwner(definition) ?? ClassTemplateOwner(definition))!))
            {
                if (!ClassKind(parameter))
                {
                    valued.Add(parameter.Name);
                    made.Add(parameter.Name);
                }
                informed.Add(parameter.Name);
            }
            // A generic class's method: what every template of the class holds (Lowerer.ClassTemplates.cs' ClassesHeldTaken).
            ClassesHeldTaken(definition, method, open: true);
            InterfacesHeldTaken(definition, method, open: true);
            RecordsHeldTaken(definition, method, open: true);
            return true;
        }
        if (TemplateUsesFacts(method)) facts = true;
        // A generic class's method: the classes the other holds (Lowerer.ClassTemplates.cs' ClassesHeldTaken).
        ClassesHeldTaken(definition, method, open: false);
        InterfacesHeldTaken(definition, method, open: false);
        RecordsHeldTaken(definition, method, open: false);
        // Its values of the record's own type and its const parameter of it passed in place where in memory: the caller's instances
        // those its own take (InstanceFits).
        if (ownValueTemplates.Contains(method)) ownValues = true;
        if (ownConstTemplates.Contains(method)) ownConst = true;
        Take(valuedParameters, valued);
        Take(informedParameters, informed);
        Take(objectParameters, objects);
        Take(testedParameters, tested);
        Take(madeParameters, made);
        Take(codedParameters, coded);
        return true;

        void Take(Dictionary<RoutineSymbol, HashSet<string>> sets, HashSet<string> into)
        {
            if (sets.TryGetValue(method, out var theirs)) into.UnionWith(theirs);
        }
    }

    /// <summary>
    /// Whether a generic record's method's name in a template of the record is called as the template calls it (RecordMethodCalled):
    /// by its name alone, on Self; on a place of the record's own type (L.Swap, Other.First, D.Rotated of a const parameter;
    /// IsOwnRecordPlace, IsOwnReceiver), its Self where it takes one; on a value of it a call or an operator makes in a quiet record
    /// (Rotated.Rotated; OwnMadeReceiver), whose temporary is its Self as the closed lowering makes it (Lowerer.Records.cs'
    /// RecordPlace); on the record's own type named (TDuo&lt;T&gt;.Create(A, B), TDuo&lt;T&gt;.Pair(X, Y)), a constructor making a
    /// new record or a method taking no Self.
    /// </summary>
    bool OwnMethodCall(SimpleNameSyntax name, RoutineSymbol method)
    {
        if (name.Parent is not MemberAccessExpressionSyntax member || member.Name != name) return true;
        var receiver = WithoutParentheses(member.Expression);
        if (compilation.GetSymbol(receiver) is TypeSymbol type)
            return OwnRecordOf(type) == method.Container && (method.RoutineKind == RoutineKind.Constructor || !TakesSelf(method));
        return TakesSelf(method) ? IsOwnReceiver(receiver) || OwnMadeReceiver(receiver, method) : IsOwnRecordPlace(receiver);
    }

    /// <summary>
    /// Whether an invocation is a typecast by a generic record's class operator (T(Self), T(D) through Explicit, TDuo&lt;T&gt;(X)
    /// through Explicit or Implicit) whose definition's operator is a template: a call's result (Lowerer.Templates.cs'
    /// AssignTemplateValue, Lowerer.Names.cs' LowerExpression), which the closed lowering does not keep as one
    /// (Lowerer.DiscardedResults.cs' IsCallResult).
    /// </summary>
    bool OwnOperatorCast(InvocationExpressionSyntax typecast) =>
        typecast.Arguments.Arguments.Count == 1 && compilation.GetSymbol(typecast.Expression) is TypeSymbol
        && OperatorOf(typecast) is RoutineSymbol used && RecordTemplateOwner(OriginalOf(used)) is not null && IsTemplate(OriginalOf(used));

    /// <summary>
    /// The class operator an expression uses, as the lowering calls it: a binary or unary operator's, a routine's name typecast,
    /// the binder's (PascalCompilation.GetOperator); a typecast's Explicit or Implicit, which the binder does not keep, as the
    /// lowering chooses it (Lowerer.Names.cs: ConversionOperator, typecast); null for none.
    /// </summary>
    RoutineSymbol? OperatorOf(SyntaxNode node) =>
        compilation.GetOperator(node)
        ?? (node is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast && compilation.GetSymbol(cast.Expression) is TypeSymbol to
            && compilation.GetType(only.Expression) is { } from ? ConversionOperator(only.Expression, from, to, typecast: true) : null);

    /// <summary>
    /// Whether a value of a type parameter in a template of a generic record is a result of one of the record's methods or class
    /// operators, a template (Lowerer.Templates.cs' TemplateValue): a method's call (First, Self.First, D.First without parentheses
    /// too), a binary or unary operator's (A + K of Add(const D: TDuo&lt;T&gt;; const K: T): T), each a call's result to the
    /// lowering (IsCallResult); a typecast's (T(Self), OwnOperatorCast), which an assignment and Exit take as a call's result
    /// (AssignTemplateValue), and any other place as a template's call's, in a temporary of the statement's (Lowerer.Names.cs'
    /// LowerExpression, TemplateMade; TO-DO-PAS "Native Pascal: Generic Records' Last Methods, Variant Parts and Nested Generics as
    /// Templates"). Not a generic method's, which TemplateValue takes as a template's call.
    /// </summary>
    bool OwnRecordResult(ExpressionSyntax value)
    {
        var routine = value switch
        {
            InvocationExpressionSyntax cast when compilation.GetSymbol(cast.Expression) is TypeSymbol => OwnOperatorCast(cast) ? OperatorOf(cast) as RoutineSymbol : null,
            BinaryExpressionSyntax or UnaryExpressionSyntax => OperatorOf(value) as RoutineSymbol,
            InvocationExpressionSyntax call => NamedSymbol(call.Expression) as RoutineSymbol,
            _ => NamedSymbol(value) as RoutineSymbol,
        };
        return routine is { TypeArguments.Count: 0, Intrinsic: Intrinsic.None } && RecordTemplateOwner(OriginalOf(routine)) is not null && IsTemplate(OriginalOf(routine));
    }

    /// <summary>
    /// Whether a method's receiver in a template of a generic record is a value of the record's own type that is no place: a call's
    /// result or an operator's (Rotated.Rotated, (A + B).Swapped), whose own check is OwnRecordValue's, held in a temporary that is
    /// the method's Self: a plain struct's of a quiet record (QuietRecord), else the template's temporary of the statement, which
    /// the statement ends by the struct's value hooks (Lowerer.Templates.cs' TemplateMade; TO-DO-PAS "Native Pascal: Generic
    /// Records' Remaining Forms as Templates").
    /// </summary>
    bool OwnMadeReceiver(ExpressionSyntax receiver, RoutineSymbol method) =>
        !IsOwnRecordPlace(receiver) && method.Container is TypeSymbol owner && compilation.GetType(receiver) is { } type
        && OwnRecordOf(type) == owner && (receiver is InvocationExpressionSyntax or BinaryExpressionSyntax or UnaryExpressionSyntax
            || NamedSymbol(receiver) is RoutineSymbol);

    // ----- Values of a generic record's own type in its methods' templates (TO-DO-PAS "Native Pascal: Generic Records' Own Type's
    // Values, Other Operators and Other Kinds as Templates"; the generics draft's section 12.11, item 2's part 3): in a method of a
    // quiet record (QuietRecord: no Initialize, Finalize or Assign operator, its closed fields' release running no code), Self as a
    // value, a value or const parameter, a local and Result of the record's own type (TDuo<T>, which the binder gives as the
    // definition itself or its instance at its own type parameters, OwnRecordType), a call of another of its methods giving one
    // (on Self, on such a place, TDuo<T>.Create(A, B) and a class or static method on the type) and Default of it are values of the
    // template's struct at its own type parameters, which the lowering takes as a plain struct, as it takes a closed record whose
    // release runs no code, the platform releasing its counted parts (OwnRecordValue). Such a method's instance is the template's
    // where each argument the record's fields hold is of a type whose release runs no code (QuietCounted: InstanceFits,
    // ownValueTemplates), so that its values are such records too, any other the frontend's instance, as before. A const parameter
    // of the record's own type (not [Ref]) is the caller's variable, by reference (OwnConstKind, OwnConstByReference; TO-DO-PAS
    // "Native Pascal: Generic Records' Generic Methods, Their Last Own-Type Forms and Their Other Kinds as Templates"), as dcc64
    // 37.0 passes a const record of another size than 0, 1, 2 and 4 bytes (Lowerer.ConstReferences.cs' ConstByReference), so that a
    // method called on it (D.Rotated, D.Bump) takes it as its Self, writing the caller's variable as dcc64's does; an instance dcc64
    // passes as a copy (TDuo<Byte>, TDuo<Word>, an empty one) is the frontend's (ownConstTemplates). -----

    /// <summary>The templates of generic records' methods that hold values of the record's own type, themselves or through a method they call (OwnRecordValue).</summary>
    readonly HashSet<RoutineSymbol> ownValueTemplates = new(ReferenceEqualityComparer.Instance);
    /// <summary>The templates of generic records' methods with a const parameter of the record's own type passed by reference, themselves or through a method they call (OwnConstKind).</summary>
    readonly HashSet<RoutineSymbol> ownConstTemplates = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Whether a type is one a template's checks take as made of its type parameters: one made of them (MadeOfTypeParameter), or a
    /// generic record's definition itself, the binder's type of Self and of TDuo&lt;T&gt; written in the record's own methods, whose
    /// struct there is the template's at its own type parameters (RecordTemplateInstance).
    /// </summary>
    static bool OfTypeParameters(TypeSymbol type) =>
        MadeOfTypeParameter(type, 0) || IsRecordDefinition(type);

    /// <summary>
    /// Whether a generic record's values are, at every argument a template takes for them (QuietCounted), values whose release runs
    /// no code, which the lowering takes as a plain struct: no Initialize, Finalize or Assign operator, each field of a type parameter,
    /// of a pointer to or a dynamic array of one (MadeField, whose instances hold arguments whose release runs no code,
    /// MadeFieldsAgree) or of a closed type whose release runs no code.
    /// </summary>
    bool QuietRecord(TypeSymbol definition, int depth = 0) =>
        depth <= 8 && ManagementOperator(definition, "Initialize") is null && ManagementOperator(definition, "Finalize") is null && ManagementOperator(definition, "Assign") is null
        && definition.Fields.All(field => field.Type is { } type && (type.TypeKind == TypeKind.TypeParameter || MadeField(definition, field) is not null
            || TemplateClassField(definition, field) || QuietCounted(type, 0)
            // Another quiet generic record's instance at its type parameters (InnerRecordField), whose arguments RecordHoldsParameter counts.
            || InnerRecordField(definition, field) is not null && QuietRecord(CanonicalDefinitionOf(type)!, depth + 1)));

    /// <summary>
    /// Whether a generic record's values hold a value of one of its type parameters (InstanceFits, OthersFit): a field of it, or a field
    /// of another generic record's instance given it (InnerRecordField: Inner of TBox&lt;T&gt; holds T).
    /// </summary>
    bool RecordHoldsParameter(TypeSymbol definition, TypeSymbol parameter) =>
        definition.Fields.Any(field => field.Type == parameter || InnerRecordField(definition, field) is not null && AllTypeArgumentsOf(field.Type!).Contains(parameter));

    /// <summary>
    /// In a template of a generic record's method, the record's own type (OwnRecordType) where its values may run code of their own
    /// (not QuietRecord: an Initialize, Finalize or Assign operator of its own, or a closed field whose release runs code; TO-DO-PAS
    /// "Native Pascal: Generic Records' Last Forms After the Given Results"), as its template's struct at its type parameters
    /// (RecordTemplateInstance): a value the template's lowering begins, ends, copies and assigns by the struct's value hooks, as it
    /// does a type parameter's (Lowerer.Templates.cs' ValuedParameter), which the platform's pass makes each instance's hooks, the
    /// struct's own templates (RecordTemplateHooks); the closed lowering of a managed record, which would call the record's
    /// operators but not its fields' of a type parameter, takes it as no managed record (Lowerer.ManagedRecords.cs' IsManaged). Its
    /// function results are given (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9) at each instance whose
    /// struct has hooks. The record at other type parameters of the template (TDuo&lt;U&gt;, OtherRecordOf) so too, its template's
    /// struct at them (TO-DO-PAS "Native Pascal: Generic Records' Remaining Forms as Templates"). Null for any other type, and
    /// outside such a template.
    /// </summary>
    StructType? HookedOwnRecord(TypeSymbol type)
    {
        if (template is null || type.TypeKind != TypeKind.Record) return null;
        var root = TypeRelations.Root(type);
        if (RecordTemplateOwner(template) is { } owner
            && (OwnRecordType(root, owner) || OtherRecordOf(root) == owner)
            && OwnValuesHooked(owner))
            return RecordTemplateInstance(root, owner.Declaration);
        if (TemplateRecordType(root, template) && CanonicalDefinitionOf(root) is { } heldDef && OwnValuesHooked(heldDef))
            return RecordTemplateInstance(root, heldDef.Declaration);
        return null;
    }

    /// <summary>
    /// Whether a generic record's values may run code of their own at an instance whose struct is its template's (HookedOwnRecord): it
    /// is not quiet (QuietRecord), or it holds a value of one of its type parameters of values (not of the class constraint), directly
    /// or in another generic record's instance (RecordHoldsParameter), whose argument may be a managed record, an interface or a
    /// variant (HookTaken), as at TDuo&lt;TTracked&gt;.
    /// </summary>
    bool OwnValuesHooked(TypeSymbol definition) =>
        !QuietRecord(definition) || AllTypeParametersOf(definition).Any(parameter => !ClassKind(parameter) && RecordHoldsParameter(definition, parameter));

    /// <summary>
    /// The generic record a method's value of a type is of the record's own type in (this section): the method's record where its struct
    /// is a template and the type its own (OwnRecordType), quiet (QuietRecord) or one whose values the template takes by its value
    /// hooks (HookedOwnRecord's); null for any other type and routine.
    /// </summary>
    TypeSymbol? OwnValueRecord(RoutineSymbol definition, TypeSymbol? type) =>
        type is not null && RecordTemplateOwner(definition) is { } owner && OwnRecordType(type, owner) ? owner : null;

    /// <summary>
    /// Whether a generic record's method's parameter (its definition's) is a const one of the record's own type, or of another of
    /// its instances at the template's type parameters (OtherRecordOf), not declared [Ref], passed by reference in the template
    /// (OwnConstByReference; this section).
    /// </summary>
    bool OwnConstKind(ParameterSymbol parameter) =>
        parameter.Modifier == ParameterModifier.Const && !IsRefParameter(parameter) && parameter.Container is RoutineSymbol routine
        && (OwnValueRecord(routine, parameter.Type) is not null
            || parameter.Type is { } type && (OtherRecordOf(type) is { } other && other == RecordTemplateOwner(routine)
                || TemplateRecordType(type, routine)));

    // ----- Another instance of a generic record's own type in its methods' templates (TO-DO-PAS "Native Pascal: Generic Records'
    // Last Methods, Variant Parts and Nested Generics as Templates"): in a method of a quiet record, a value of the record at other
    // type parameters of the template (TDuo<U> in TDuo<T>.Paired<U>, OtherRecordOf), declared as its result, a parameter or a local,
    // is a value of the template's struct at them (RecordTemplateInstance), which the lowering takes as a plain struct, as it takes
    // the record's own type's (OwnRecordValue): its fields reached (Result.A, IsRecordTemplateMember), assigned, given to Exit
    // (OtherRecordValue). Such a template's instance is the template's where each of those types at the instance's arguments is the
    // template's struct whose fields hold values whose release runs no code, and with a const parameter of it one dcc64 37.0 passes
    // as the caller's variable (OthersFit); the record's methods and the generic routines that call such a method with arguments
    // made of their own type parameters keep it with the frontend (RecordMethodTaken, TemplateBody), whose sets would not say it. -----

    /// <summary>The templates of generic records' methods holding values of their record at other type parameters, with those types (OtherRecordOf).</summary>
    readonly Dictionary<RoutineSymbol, List<TypeSymbol>> otherRecordTypes = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The generic record whose struct is a template that a type is an instance of at type parameters that are not its own
    /// (TDuo&lt;U&gt; in a method of TDuo&lt;T&gt;): every argument a type parameter, the struct at them in a template
    /// (RecordTemplateInstance), a plain struct to the template's lowering in a record whose values never run code of their own,
    /// else one begun, ended, copied and assigned by its value hooks as the record's own type is (HookedOwnRecord; TO-DO-PAS
    /// "Native Pascal: Generic Records' Remaining Forms as Templates"); null for any other type, the record's own type
    /// (OwnRecordOf) among them.
    /// </summary>
    TypeSymbol? OtherRecordOf(TypeSymbol type) =>
        type is { TypeKind: TypeKind.Record } && CanonicalDefinitionOf(type) is { } definition
        && AllTypeArgumentsOf(type) is { Count: > 0 } args && args.All(argument => argument.TypeKind == TypeKind.TypeParameter) && !OwnRecordType(type, definition)
        && RecordTemplateName(definition) is not null ? definition : null;

    /// <summary>
    /// Whether an expression names, in a generic record's method, a parameter, a local or Result of another instance of the record
    /// (OtherRecordOf), whose fields are the template's places (IsRecordTemplateMember).
    /// </summary>
    bool IsOtherRecordPlace(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is IdentifierNameSyntax name && compilation.GetSymbol(name) switch
        {
            ParameterSymbol { Type: { } type } => OtherRecordOf(type) is not null,
            VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result, Type: { } type } => OtherRecordOf(type) is not null,
            _ => false,
        };

    /// <summary>
    /// Whether a value of another instance of a generic record in a template of its method is one the template lowers (this section):
    /// a place of it (IsOtherRecordPlace) whose field is reached, assigned, the target of an assignment, given to Exit, its address
    /// taken (@D), or SizeOf's argument, HNIR's SizeOf of the struct at its type parameters (Lowerer.Generics.cs' GenericIntrinsic).
    /// </summary>
    bool OtherRecordValue(ExpressionSyntax expression)
    {
        var value = WithoutParentheses(expression);
        if (!IsOtherRecordPlace(value)) return false;
        return ContextOf(expression) switch
        {
            MemberAccessExpressionSyntax member => WithoutParentheses(member.Expression) == value && compilation.GetSymbol(member.Name) is FieldSymbol { IsClassVar: false },
            AssignmentStatementSyntax => true,
            AddressOfExpressionSyntax => true,
            ArgumentSyntax { Parent: var list } => list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } call
                && NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Exit or Intrinsic.SizeOf },
            _ => false,
        };
    }

    /// <summary>
    /// Whether a generic record's method's instance takes the template that holds values of its record at other type parameters
    /// (InstanceFits; this section): each such type at the instance's closed arguments the template's struct (RecordTemplateInstance),
    /// each argument its fields hold of a type whose release runs no code (QuietCounted) where the template takes its values as a
    /// plain struct (a record whose values never run code of their own; else by its value hooks, HookedOwnRecord, at any argument
    /// the struct takes), and, given to a const parameter of it, a record dcc64 37.0 passes as the caller's variable in the
    /// method's convention (ConstByReference); a type at arguments made of type parameters is the struct at them.
    /// </summary>
    bool OthersFit(RoutineSymbol definition, RoutineSymbol instance, List<TypeSymbol> others)
    {
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(instance);
        if (compilation.Specializer is not { } binder || arguments.Count != parameters.Count) return false;
        var map = TemplateSubstitutionMap(definition, parameters, arguments);
        foreach (var other in others)
        {
            var otherArgs = AllTypeArgumentsOf(other);
            var given = otherArgs.Select(argument => map.GetValueOrDefault(argument, argument)).ToList();
            if (given.Any(argument => MadeOfTypeParameter(argument, 0))) continue;
            var definitionOfOther = CanonicalDefinitionOf(other)!;
            var defParams = AllTypeParametersOf(definitionOfOther);
            if (binder.InstancesIn(InstancesUnitOf(instance), () => binder.Substitute(other, map)) is not { } closed || RecordTemplateInstance(closed, null) is null)
                return false;
            for (int i = 0; i < defParams.Count && i < given.Count && !OwnValuesHooked(definitionOfOther); i++)
                if (!QuietCounted(given[i], 0) && RecordHoldsParameter(definitionOfOther, defParams[i])) return false;
            if (definition.Parameters.Any(parameter => parameter.Type == other && OwnConstKind(parameter)) && !ConstByReference(closed, SystemConvention(definition)))
                return false;
        }
        return true;
    }

    /// <summary>
    /// Whether a routine's parameter is, in a generic record's method's template or its instance that the template stands for
    /// (Lowerer.Templates.cs' TemplateParameterOf), a const parameter of the record's own type (OwnConstKind), the caller's variable
    /// by reference (Lowerer.ConstReferences.cs' PassedByReference): at each instance the template takes, as dcc64 37.0 passes it
    /// (InstanceFits asks ConstByReference of the record's instance), its Self where a method is called on it.
    /// </summary>
    bool OwnConstByReference(ParameterSymbol parameter) =>
        parameter.Modifier == ParameterModifier.Const && TemplateParameterOf(parameter) is { } declared && OwnConstKind(declared);

    /// <summary>
    /// The method of a generic record whose struct is a template that a routine is, its definition's: the definition's method
    /// itself, or its instance's at the record's own type parameters (TDuo&lt;T&gt;.Create named in the record's methods); null for
    /// any other routine.
    /// </summary>
    static RoutineSymbol? OwnRecordMethod(TypeSymbol owner, RoutineSymbol routine)
    {
        if (routine.Container == owner) return routine;
        return routine.Container is TypeSymbol holder && OwnRecordType(holder, owner) && OriginalOf(routine) is { } method && method.Container == owner ? method : null;
    }

    /// <summary>
    /// Whether a value of a generic record's own type in a template of its quiet method is one the template lowers (this section): a
    /// place of it (Self, a parameter, a local, Result; IsOwnRecordPlace), a call of a method of the record giving one (on Self, on a
    /// place, on the type; its name RecordMethodCalled's), or Default of it; a field reached on it (a place's field is a place of the
    /// template, IsRecordTemplateMember) or a method called on a place (OwnMethodCall); the rest only of a quiet record, a value of
    /// it then held (ownValues): assigned or the target of an assignment, a call made as a statement, @ of a place, given to Exit or
    /// to a parameter of the record's own type, a var, out or const [Ref] one a place's that may be written (IsOwnReceiver).
    /// </summary>
    bool OwnRecordValue(TypeSymbol owner, ExpressionSyntax expression, ref bool ownValues)
    {
        var value = WithoutParentheses(expression);
        var context = ContextOf(expression);
        bool place = IsOwnRecordPlace(value);
        bool made = place || IsDefaultCall(value as InvocationExpressionSyntax)
            // A class operator of the record giving one (A + B, -A, TDuo<T>(X)), which TemplateBody takes (RecordMethodTaken).
            || OperatorOf(value) is RoutineSymbol used && OwnRecordMethod(owner, used) is { } operatorMethod && OwnRecordType(operatorMethod.ReturnType, owner)
            || (value is InvocationExpressionSyntax call ? NamedSymbol(call.Expression) : NamedSymbol(value)) is RoutineSymbol routine
                && OwnRecordMethod(owner, routine) is { } method
                && (OwnRecordType(method.ReturnType, owner) || method.RoutineKind == RoutineKind.Constructor && IsTypeQualified(value));
        if (!made) return false;
        if (context is MemberAccessExpressionSyntax member && WithoutParentheses(member.Expression) == value)
        {
            switch (compilation.GetSymbol(member.Name))
            {
                case FieldSymbol { IsClassVar: false }:
                    // A call's result's field: the result a value held, by the struct's value hooks where the record is not quiet
                    // (HookedOwnRecord).
                    if (place) return true;
                    ownValues = true;
                    return true;
                case RoutineSymbol reached when OwnRecordMethod(owner, reached) is { } calledMethod:
                    if (member.Name is not SimpleNameSyntax reachedName || !OwnMethodCall(reachedName, calledMethod)) return false;
                    if (place) return true;
                    // A method called on a call's result (Rotated.Rotated): the result a value held, its temporary the Self (OwnMadeReceiver).
                    ownValues = true;
                    return true;
                default:
                    return false;
            }
        }
        // A value held: as a plain struct in a quiet record, by the struct's value hooks in another (HookedOwnRecord).
        ownValues = true;
        switch (context)
        {
            case AssignmentStatementSyntax assignment:
                return WithoutParentheses(assignment.Target) != value || IsOwnReceiver(value);
            case ExpressionStatementSyntax:
                return !place;
            case AddressOfExpressionSyntax:
                return place;
            // An operand of a class operator of the record, its argument (TemplateBody takes the operator, RecordMethodTaken).
            case BinaryExpressionSyntax or UnaryExpressionSyntax:
                return OwnOperatorOperand(owner, context, value);
            case ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().IndexOf(argument);
                // A typecast by a class operator of the record (Explicit or Implicit from its own type).
                if (OwnOperatorOperand(owner, invocation, value)) return true;
                switch (NamedSymbol(invocation.Expression))
                {
                    case RoutineSymbol { Intrinsic: Intrinsic.Exit }:
                        return true;
                    case RoutineSymbol { Intrinsic: Intrinsic.None } called when index >= 0 && index < called.Parameters.Count:
                        var parameter = called.Parameters[index];
                        return OwnRecordType(parameter.Type, owner) && (!PassedAsPlace(parameter) || IsOwnReceiver(value));
                }
                return false;
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a value is an operand of a generic record's class operator that an expression uses (a binary or unary operator's, a
    /// typecast's one argument; the binder's GetOperator), given to a value or const parameter of the operator, of the value's
    /// own type where one is given (a type parameter's value; Lowerer.Templates.cs' TemplateValue): the operator's argument, a
    /// method of the record whose template TemplateBody takes (RecordMethodTaken).
    /// </summary>
    bool OwnOperatorOperand(TypeSymbol owner, SyntaxNode? node, ExpressionSyntax value, TypeSymbol? type = null)
    {
        if (node is null || OperatorOf(node) is not RoutineSymbol used || OwnRecordMethod(owner, used) is not { } method) return false;
        int index = node switch
        {
            BinaryExpressionSyntax binary => WithoutParentheses(binary.Left) == value ? 0 : WithoutParentheses(binary.Right) == value ? 1 : -1,
            UnaryExpressionSyntax unary => WithoutParentheses(unary.Operand) == value ? 0 : -1,
            InvocationExpressionSyntax { Arguments.Arguments: [var only] } => WithoutParentheses(only.Expression) == value ? 0 : -1,
            _ => -1,
        };
        return index >= 0 && index < method.Parameters.Count && !PassedAsPlace(method.Parameters[index]) && (type is null || method.Parameters[index].Type == type);
    }

    /// <summary>
    /// The class operators Implicit of a generic record, which convert a value to or from its own type wherever the lowering
    /// converts one (Lowerer.Expressions.cs' LowerTo), no expression of the binder's naming them: a template of a method holding
    /// values of the record's own type takes each of them (Lowerer.Templates.cs' TemplateBody).
    /// </summary>
    static IEnumerable<RoutineSymbol> ImplicitOperators(TypeSymbol definition) =>
        (definition.Members?.Find("Implicit") ?? []).OfType<RoutineSymbol>().Where(routine => routine.RoutineKind == RoutineKind.Operator);

    /// <summary>
    /// The generic record's class operator Implicit (its definition's) that converts a template's place of a type parameter given to
    /// a value or const parameter of the record's own type of one of its methods (TakenConst(X), Taken(X) in a method of TConv&lt;T&gt;;
    /// TO-DO-PAS "Native Pascal: Generic Records' Remaining Forms as Templates"): its call, a template of the record (RecordMethodTaken),
    /// whose result the template holds in a temporary of the statement (Lowerer.Expressions.cs' LowerTo, TemplateMade), the method
    /// given that temporary, by reference where its const parameter is (OwnConstByReference). Null for any other value.
    /// </summary>
    RoutineSymbol? ImplicitArgument(TypeSymbol owner, ExpressionSyntax expression, TypeSymbol type)
    {
        var value = WithoutParentheses(expression);
        if (type.TypeKind != TypeKind.TypeParameter || !IsTemplatePlace(value)
            || ContextOf(expression) is not ArgumentSyntax { Parent: var list } argument || list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { } invocation
            || NamedSymbol(invocation.Expression) is not RoutineSymbol { Intrinsic: Intrinsic.None } routine || OwnRecordMethod(owner, routine) is null)
            return null;
        int index = invocation.Arguments.Arguments.ToList().IndexOf(argument);
        if (index < 0 || index >= routine.Parameters.Count || routine.Parameters[index] is not { Type: { } target } parameter || PassedAsPlace(parameter)
            || !OwnRecordType(target, owner) || ConversionOperator(value, type, target, typecast: false) is not { } conversion)
            return null;
        return OwnRecordMethod(owner, conversion) is { RoutineKind: RoutineKind.Operator } implicitOperator
            && implicitOperator.Name.Equals("Implicit", StringComparison.OrdinalIgnoreCase) ? implicitOperator : null;
    }

    // ----- A generic record's class variables (TO-DO-PAS "Native Pascal: Generic Records' Other Kinds and Their Last Methods as
    // Templates"): of a record whose struct is a template, each a generic global of the record's type parameters, Unit.TDuo.Count<T>
    // (ClassVarTemplate), which the template's methods name at their type parameters and the closed code, the frontend's instances'
    // methods and an instance's class step (Lowerer.ClassConstructors.cs) at the instance's arguments where the instance is the
    // template's struct (ClassVarPlace), so that each instance has one variable of each, as dcc64's has; the platform's pass makes
    // each instance's global. An instance whose class variables are another's (the binder's ClassVariablesInstance: an anonymous
    // subrange of integer constants among its arguments, sharing the widest's) is the frontend's struct, its methods the frontend's,
    // naming the other's variables (RecordTemplateInstance). A generic class's whose definition is a template alike (TO-DO-PAS
    // "Native Pascal: Generic Classes as Templates, Step 2: Class Variables and Class Constructors"; Lowerer.ClassTemplates.cs). -----

    /// <summary>The generic globals of generic records' class variables, by their definition's field (ClassVarTemplate).</summary>
    readonly Dictionary<FieldSymbol, string> classVarTemplates = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// A class variable's place: its global (Lowerer.Context.cs' GlobalOf); of a generic record whose struct is a template, named at
    /// its definition (in a template of its methods) or at an instance that is the template's struct (RecordTemplateInstance), the
    /// definition's generic global (ClassVarTemplate) at the record's type parameters or at the instance's type arguments; of a
    /// generic class whose definition is a template, alike, at an instance that is the template's class (ClassTemplateInstance).
    /// </summary>
    Expr ClassVarPlace(FieldSymbol field, SyntaxNode? at)
    {
        if (IsCSharp(field) && field.Container is TypeSymbol csharpOwner && CSharpTypeArgumentsOf(csharpOwner, at) is { IsEmpty: false } csharpArgs)
            return new GlobalRef(GlobalOf(field, field.Type, null, at)) { TypeArguments = csharpArgs };
        if (ClassVarTemplatePlace(field, at) is { } templated)
        {
            // A use of the instance, which runs its class step, as GlobalOf's of a class variable is.
            if (field.Container is TypeSymbol owner) UseType(owner);
            return templated;
        }
        return new GlobalRef(GlobalOf(field, field.Type, null, at));
    }

    /// <summary>
    /// A generic record's or a generic class's class variable's generic global at the type it is named on (ClassVarPlace, and an
    /// instance's class step's end, Lowerer.ClassConstructors.cs' ClassVarsFinalizer); null for any other class variable.
    /// </summary>
    GlobalRef? ClassVarTemplatePlace(FieldSymbol field, SyntaxNode? at) =>
        field.Container is TypeSymbol { TypeKind: TypeKind.Record or TypeKind.Class } owner && (field.Original ?? field) is FieldSymbol declared
        && declared.Container is TypeSymbol definition
        && (definition.TypeKind == TypeKind.Record ? RecordTemplateName(definition) : ClassTemplateName(definition)) is not null
        && ClassVarArguments(owner, definition, at) is { } arguments
            ? new GlobalRef(ClassVarTemplate(definition, declared)) { TypeArguments = arguments } : null;

    /// <summary>
    /// The type arguments a generic record's class variable's generic global is named at for the record a class variable is
    /// named on (ClassVarPlace): the definition's own type parameters, in a template of its methods; an instance's arguments where
    /// it is the template's struct; null for an instance that is the frontend's struct, whose variables are globals of its own. A
    /// generic class's alike (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 2: Class Variables and Class
    /// Constructors"): an instance's where it is the template's class (Lowerer.ClassTemplates.cs' ClassTemplateInstance).
    /// </summary>
    ImmutableArray<HType>? ClassVarArguments(TypeSymbol owner, TypeSymbol definition, SyntaxNode? at)
    {
        if (definition.TypeKind == TypeKind.Class)
            return ReferenceEquals(owner, definition) ? OwnTypeArguments(definition)
                : CanonicalDefinitionOf(owner) == definition && ClassTemplateInstance(owner, at) is { } classInstance ? classInstance.TypeArguments : null;
        if (ReferenceEquals(owner, definition)) return RecordTypeArguments(definition, at);
        return CanonicalDefinitionOf(owner) == definition && RecordTemplateInstance(owner, at) is { } instance ? instance.TypeArguments : null;
    }

    /// <summary>
    /// A generic record's (or a generic class's) class variable's generic global, made when first named: Unit.TDuo.Count&lt;T&gt;
    /// of the record's type parameters, of the variable's type, a type parameter's or a closed one's (lowered outside the routine
    /// being lowered); its instances begun and ended by each instance's class step as a closed class variable's global is.
    /// </summary>
    string ClassVarTemplate(TypeSymbol definition, FieldSymbol field)
    {
        if (classVarTemplates.TryGetValue(field, out var known)) return known;
        var at = field.Declaration ?? definition.Declaration;
        var allParams = AllTypeParametersOf(definition);
        var name = ModuleName(field, "<" + string.Join(",", allParams.Select(parameter => parameter.Name)) + ">");
        classVarTemplates[field] = name;
        if (FromLibrary(definition) && definition.Unit!.Library!.Code.Globals.FirstOrDefault(g => g.Name == name) is { } libGlobal)
        {
            globals.Add(libGlobal);
            return name;
        }
        var outer = (template, specialization);
        (template, specialization) = (null, null);
        try
        {
            var type = field.Type is { TypeKind: TypeKind.TypeParameter } parameter ? new TypeParameterType(parameter.Name) : SlotType(field, field.Type, at);
            var typeParameters = ImmutableArray.CreateRange(allParams.Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? at)));
            globals.Add(new Global(name, type) { Span = SpanOf(field.Declaration), TypeParameters = typeParameters });
        }
        finally
        {
            (template, specialization) = outer;
        }
        return name;
    }

    /// <summary>
    /// Whether an expression is, in a generic record's method, a class variable of the record of one of its type parameters (Last of
    /// class var Last: T), by its name alone or on the record's own type: a place of the template of that type, as a field is
    /// (Lowerer.Templates.cs' IsTemplatePlace), its generic global's (ClassVarPlace); in a generic class's method, one of the class's
    /// own, the definition the binder gives inside it (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 2: Class
    /// Variables and Class Constructors").
    /// </summary>
    bool IsRecordTemplateClassVar(ExpressionSyntax expression) =>
        (expression is IdentifierNameSyntax && !(expression.Parent is MemberAccessExpressionSyntax member && member.Name == expression)
            || expression is MemberAccessExpressionSyntax { Expression: var qualifier } && compilation.GetSymbol(qualifier) is TypeSymbol)
        && NamedSymbol(expression) is FieldSymbol { IsClassVar: true, Type.TypeKind: TypeKind.TypeParameter, Container: TypeSymbol owner }
        && (OwnRecordOf(owner) is not null
            || owner.TypeKind == TypeKind.Class && CanonicalDefinitionOf(owner) is { } clsGen && ClassTemplateName(clsGen) is not null
            || owner.TypeKind == TypeKind.Record && CanonicalDefinitionOf(owner) is { } recGen && RecordTemplateName(recGen) is not null);

    // ----- Held generic record template values in any template (TDuo<TTree<T>>, TPair<TKey, TValue>, TDictionaryEntry<TKey, TValue>) -----

    readonly Dictionary<RoutineSymbol, List<(TypeSymbol Held, RoutineSymbol? Method)>> recordsHeldBy = new(ReferenceEqualityComparer.Instance);
    readonly Dictionary<TypeSymbol, List<(TypeSymbol Held, RoutineSymbol? Method)>> recordsHeld = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<RoutineSymbol> recordsHeldOpen = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Whether a type is, in a template, an open generic record instance whose definition is a template struct and whose
    /// type arguments are made of the template's type parameters or held template types (TDuo&lt;TTree&lt;T&gt;&gt;, TPair&lt;TKey, TValue&gt;).
    /// </summary>
    bool TemplateRecordType(TypeSymbol type, RoutineSymbol definition)
    {
        var root = TypeRelations.Root(type);
        if (root is not { TypeKind: TypeKind.Record, IsObject: false }) return false;
        if (CanonicalDefinitionOf(root) is not { } generic) return false;
        var args = AllTypeArgumentsOf(root);
        if (!args.Any(Open)) return false;
        if (RecordTemplateOwner(definition) == generic && OwnRecordType(root, generic)) return false;
        var available = TemplateParametersOf(definition);
        if (available.Count == 0) return false;
        return args.All(arg => arg.TypeKind == TypeKind.TypeParameter ? HasTypeParameter(available, arg) : HeldArgumentIn(arg, available, 0))
            && RecordTemplateName(generic) is not null;
    }

    void HoldRecord(RoutineSymbol definition, TypeSymbol held, RoutineSymbol? method)
    {
        var root = TypeRelations.Root(held);
        Add(recordsHeldBy, definition);
        if ((ClassTemplateOwner(definition) ?? RecordTemplateOwner(definition)) is { } owner) Add(recordsHeld, owner);

        void Add<TKey>(Dictionary<TKey, List<(TypeSymbol Held, RoutineSymbol? Method)>> lists, TKey key) where TKey : notnull
        {
            if (!lists.TryGetValue(key, out var list)) lists[key] = list = [];
            if (!list.Any(entry => entry.Held == root && entry.Method == method)) list.Add((root, method));
        }
    }

    void RecordsHeldTaken(RoutineSymbol definition, RoutineSymbol method, bool open)
    {
        if (open) recordsHeldOpen.Add(definition);
        else if (recordsHeldOpen.Contains(method)) recordsHeldOpen.Add(definition);
        foreach (var (held, heldMethod) in recordsHeldBy.GetValueOrDefault(method) ?? []) HoldRecord(definition, held, heldMethod);
    }

    void ForgetRecordsHeld(RoutineSymbol definition)
    {
        recordsHeldBy.Remove(definition);
        recordsHeldOpen.Remove(definition);
    }

    /// <summary>
    /// Whether an instance of a template takes every held generic record type and method (RecordUsesFit): each substituted record
    /// is its template's struct, its values fit quiet/hooked lowering, its held methods fit, and any const parameter of it passes
    /// by reference in the template's convention (ConstByReference).
    /// </summary>
    bool RecordUsesFit(RoutineSymbol definition, RoutineSymbol instance)
    {
        var owner = ClassTemplateOwner(definition) ?? RecordTemplateOwner(definition);
        var held = recordsHeldOpen.Contains(definition) && owner is not null ? recordsHeld.GetValueOrDefault(owner) : recordsHeldBy.GetValueOrDefault(definition);
        if (held is not { Count: > 0 }) return true;
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(instance);
        if (arguments.Any(Open)) return true;
        if (compilation.Specializer is not { } binder || arguments.Count != parameters.Count) return false;
        var map = TemplateSubstitutionMap(definition, parameters, arguments);
        foreach (var (type, method) in held.ToList())
        {
            if (binder.InstancesIn(InstancesUnitOf(instance), () => binder.Substitute(type, map)) is not { } closed) return false;
            var closedRoot = TypeRelations.Root(closed);
            if (RecordTemplateInstance(closedRoot, null) is null || !HeldFits(type, closedRoot, 0)) return false;
            if (CanonicalDefinitionOf(type) is { } recDef && !OwnValuesHooked(recDef))
            {
                var recParams = AllTypeParametersOf(recDef);
                var closedArgs = AllTypeArgumentsOf(closedRoot);
                for (int i = 0; i < recParams.Count && i < closedArgs.Count; i++)
                    if (!QuietCounted(closedArgs[i], 0) && RecordHoldsParameter(recDef, recParams[i])) return false;
            }
            if (definition.Parameters.Any(p => p.Type is not null && TypeRelations.Root(p.Type) == type && OwnConstKind(p))
                && !ConstByReference(closedRoot, SystemConvention(definition)))
                return false;
            if (method is not null && (InstanceMethodOf(closedRoot, method) is not { } closedMethod || RecordMethodTemplate(closedMethod) != method)) return false;
        }
        return true;
    }

    /// <summary>Whether an expression is a place holding an open held generic record template (local, param, Result, field, array element).</summary>
    bool IsTemplateRecordPlace(ExpressionSyntax expression)
    {
        var value = WithoutParentheses(expression);
        if (compilation.GetType(value) is not { } type || TypeRelations.Root(type) is not { TypeKind: TypeKind.Record } root || CanonicalDefinitionOf(root) is null || !Open(root))
            return false;
        if (value is IdentifierNameSyntax && compilation.GetSymbol(value) is ParameterSymbol or VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result } or FieldSymbol { IsClassVar: false })
            return true;
        if (value is MemberAccessExpressionSyntax member && compilation.GetSymbol(member.Name) is FieldSymbol { IsClassVar: false })
            return IsSelfName(member.Expression) || IsTemplatePlace(WithoutParentheses(member.Expression)) || IsTemplateRecordPlace(member.Expression);
        if (value is IndexExpressionSyntax { Indexes.Count: 1 } index && WithoutParentheses(index.Expression) is var holder
            && (IsTemplatePlace(holder) || IsTemplateRecordPlace(holder))
            && compilation.GetType(holder) is { } holderType && TypeRelations.Root(holderType).TypeKind is TypeKind.DynamicArray or TypeKind.OpenArray)
            return true;
        return false;
    }

    /// <summary>Whether a value of a held generic record template (TemplateRecordType) is one a template lowers.</summary>
    bool TemplateRecordValue(ExpressionSyntax expression, TypeSymbol type, RoutineSymbol definition)
    {
        var value = WithoutParentheses(expression);
        var context = ContextOf(expression);
        var root = TypeRelations.Root(type);
        bool place = IsTemplateRecordPlace(value);
        bool made = place || IsDefaultCall(value as InvocationExpressionSyntax)
            || (value is InvocationExpressionSyntax call ? NamedSymbol(call.Expression) : NamedSymbol(value)) is RoutineSymbol { Intrinsic: Intrinsic.None } routine
                && (RecordMethodHolder(routine) is not null && IsTemplate(OriginalOf(routine))
                    || ClassMethodHolder(routine) is not null && IsTemplate(OriginalOf(routine))
                    || InterfaceOwner(routine) is not null && InterfaceMethodResult(value)
                    || routine.TypeArguments.Count > 0 && TemplateGenericOf(routine) is { } gen && IsTemplate(gen));
        if (!made) return false;
        switch (context)
        {
            case MemberAccessExpressionSyntax member when WithoutParentheses(member.Expression) == value:
                return compilation.GetSymbol(member.Name) switch
                {
                    FieldSymbol { IsClassVar: false } => true,
                    RoutineSymbol reached when RecordMethodHolder(reached) is not null => place && IsTemplate(OriginalOf(reached)),
                    PropertySymbol prop when prop.Container is TypeSymbol propOwner && TypeRelations.Root(propOwner) == root =>
                        prop.Reader is FieldSymbol { IsClassVar: false } || prop.Reader is RoutineSymbol pr && IsTemplate(OriginalOf(pr)),
                    _ => false,
                };
            case AssignmentStatementSyntax assignment:
                return WithoutParentheses(assignment.Target) != value || place;
            case InlineVarStatementSyntax inlineVar:
                return inlineVar.Value is { } initVal && WithoutParentheses(initVal) == value;
            case InlineConstStatementSyntax inlineConst:
                return WithoutParentheses(inlineConst.Value) == value;
            case ExpressionStatementSyntax:
                return !place;
            case ForInStatementSyntax forIn:
                return WithoutParentheses(forIn.Collection) == value;
            case AddressOfExpressionSyntax:
                return place;
            case ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().IndexOf(argument);
                return NamedSymbol(invocation.Expression) switch
                {
                    RoutineSymbol { Intrinsic: Intrinsic.Exit or Intrinsic.SizeOf } => true,
                    RoutineSymbol { Intrinsic: Intrinsic.Move } when index is 0 or 1 => place,
                    RoutineSymbol { Intrinsic: Intrinsic.FillChar } when index == 0 => place,
                    RoutineSymbol { Intrinsic: Intrinsic.None } called when index >= 0 && index < called.Parameters.Count =>
                        called.Parameters[index] is var parameter
                        && (parameter.Type is null
                            ? (place || parameter.Modifier == ParameterModifier.Const)
                            : TypeRelations.Root(parameter.Type) == root && (!PassedAsPlace(parameter) || place)),
                    _ => false,
                };
            default:
                return false;
        }
    }

    /// <summary>Whether a value of a type parameter in a template is the result of a method on a held generic record template.</summary>
    bool TemplateRecordMethodResult(ExpressionSyntax value) =>
        (value is InvocationExpressionSyntax call ? NamedSymbol(call.Expression) : NamedSymbol(value)) is RoutineSymbol { TypeArguments.Count: 0, Intrinsic: Intrinsic.None } routine
        && RecordMethodHolder(routine) is not null && IsTemplate(OriginalOf(routine));

    /// <summary>
    /// Whether a generic record's instance has class variables of its own: none of them another instance's (the binder's
    /// ClassVariablesInstance), whose generic global's instance the template's methods would not name (RecordTemplateInstance).
    /// </summary>
    static bool OwnClassVariables(TypeSymbol instance) =>
        (instance.Members?.Symbols ?? []).All(member =>
            (member is not FieldSymbol { IsClassVar: true } variable || variable.Container == instance)
            && (member is not ConstantSymbol { IsTyped: true } constant || constant.Container == instance));

    /// <summary>The generic records' methods (their definitions') with an instance named other than as a call in the compilation (RecordMethodOnlyCalled), found once.</summary>
    HashSet<RoutineSymbol>? recordMethodsNamed;

    /// <summary>
    /// Whether every name of a generic record's method's instances in the compilation is a call (CalledInTemplate) or a value
    /// the lowering makes of the template (RecordMethodValueName): not a method pointer's value or a name in a template, whose
    /// delegate or thunk the template's instance would need.
    /// </summary>
    bool RecordMethodOnlyCalled(RoutineSymbol definition)
    {
        if (recordMethodsNamed is null)
        {
            recordMethodsNamed = new HashSet<RoutineSymbol>(ReferenceEqualityComparer.Instance);
            // A copy of the names: a generic's instance bound as the lowering asks for it names more (Lowerer.InlineCalls.cs).
            foreach (var (name, symbol) in compilation.References.ToArray())
            {
                if (symbol is not RoutineSymbol routine || name is not ExpressionSyntax expression || name.FirstAncestorOrSelf<RoutineHeadingSyntax>() is not null)
                    continue;
                var method = OriginalOf(routine);
                if (method.Container is TypeSymbol { TypeKind: TypeKind.Record, GenericDefinition: null, Original: null } recOwner
                    && AllTypeParametersOf(recOwner).Count > 0 && !CalledInTemplate(expression)
                    && !RecordMethodValueName(expression, routine))
                    recordMethodsNamed.Add(method);
            }
        }
        return !recordMethodsNamed.Contains(definition);
    }

    /// <summary>
    /// Whether a name of a generic record's method's instance, other than its call, is one the lowering makes of the template, as
    /// a generic routine's (Lowerer.Templates.cs' InPlaceValueName). At a closed record instance, or at another generic routine's
    /// type parameters, which the frontend's instance of that routine names closed: its address (@, Addr; @TDuo&lt;Integer&gt;.Swap),
    /// the thunk that calls the template with Self's address first (Lowerer.RoutineAddresses.cs' AddressThunk), its template's
    /// thunks' instance where they are made (TemplateThunkOf); a static method given where a procedural type is expected
    /// (F := TDuo&lt;Integer&gt;.Pair), a delegate of the template, or of an adapter that calls it where the platform passes a
    /// parameter otherwise than the type does (Lowerer.Procedural.cs' ProceduralValue, StaticDelegate); a method taking Self given
    /// as a method pointer where its template's thunks are made (Lowerer.RoutineAddresses.cs' TemplateThunksFit; Lowerer.Methods.cs'
    /// RecordMethodPointer), its code their twin's instance. In a template of the record, at its own type parameters: a method
    /// taking Self whose template's thunks are made, its address on the record's own type or its method pointer (OwnMethodValue;
    /// TO-DO-PAS "Native Pascal: Generic Records' Remaining Forms as Templates"), and a static one's address or procedural value
    /// (TO-DO-PAS "Native Pascal: A Generic Record's Static Method Named Other Than in a Call, in Templates"). Not a generic
    /// method's instance.
    /// </summary>
    bool RecordMethodValueName(ExpressionSyntax name, RoutineSymbol instance)
    {
        if (instance.TypeArguments.Count > 0 || RecordMethodHolder(instance) is not { } holder) return false;
        if (CanonicalDefinitionOf(holder) is { } def && OwnRecordType(holder, def))
            return name is SimpleNameSyntax ownName && OwnMethodValue(ownName, OriginalOf(instance));
        var (expected, addressed) = GivenAs(name);
        return addressed || expected is not null && TypeRelations.Root(expected).TypeKind == TypeKind.Procedural
            && (!TakesSelf(instance) || IsMethodPointerType(expected) && TemplateThunksFit(OriginalOf(instance)));
    }

    /// <summary>
    /// Whether a generic record's method's name in a template of the record, not called, is a value the template makes through
    /// the method's template's thunks (Lowerer.RoutineAddresses.cs' TemplateThunksFit, TemplateThunkOf): its method pointer of a
    /// type made of no type parameter, on Self by its name alone or on a place of the record's own type (Result := Show,
    /// P := Other.Show; IsOwnReceiver), or its address on the record's own type (Addr(TDuo&lt;T&gt;.Show), @TDuo&lt;T&gt;.Show). A
    /// static method, by its name alone or on the record's own type (TO-DO-PAS "Native Pascal: A Generic Record's Static Method
    /// Named Other Than in a Call, in Templates"): its address (Addr(TDuo&lt;T&gt;.Twice), @Twice), or its value of a plain
    /// procedural type or a reference to a routine whose delegate is the template's (StaticValueType; F := TDuo&lt;T&gt;.Twice,
    /// Result := Twice; Lowerer.RoutineAddresses.cs' TemplateDelegate).
    /// </summary>
    bool OwnMethodValue(SimpleNameSyntax name, RoutineSymbol method)
    {
        if (!TemplateThunksFit(method)) return false;
        var member = name.Parent is MemberAccessExpressionSyntax qualified && qualified.Name == name ? qualified : null;
        bool onOwnType = member is not null && compilation.GetSymbol(WithoutParentheses(member.Expression)) is TypeSymbol type && OwnRecordOf(type) == method.Container;
        // Addr's argument first, which CalledInTemplate takes for a call, Addr's parameter being untyped.
        var (expected, addressed) = GivenAs(name);
        if (!TakesSelf(method))
        {
            if (member is not null && !onOwnType) return false;
            if (expected is not null && TypeRelations.Root(expected).TypeKind == TypeKind.Procedural)
                return (addressed || !CalledInTemplate(name)) && StaticValueType(expected, method);
            return addressed;
        }
        if (addressed) return onOwnType;
        return !CalledInTemplate(name) && expected is not null && IsMethodPointerType(expected) && !MadeOfTypeParameter(expected, 0)
            && (member is null || compilation.GetSymbol(WithoutParentheses(member.Expression)) is not TypeSymbol && IsOwnReceiver(WithoutParentheses(member.Expression)));
    }

    /// <summary>
    /// Whether a generic record's static method given to a procedural type in a template of the record is a delegate of its
    /// template as it is (Lowerer.Procedural.cs' ProceduralValue, Lowerer.RoutineAddresses.cs' TemplateDelegate): a plain
    /// procedural type or a reference to a routine, made of no type parameter, of the method's own signature, none of its
    /// parameters passed in place where in memory (InPlaceProceduralParameter), so that no thunk adapts the delegate.
    /// </summary>
    static bool StaticValueType(TypeSymbol expected, RoutineSymbol method) =>
        !IsMethodPointerType(expected) && !MadeOfTypeParameter(expected, 0) && TypeRelations.Root(expected).Signature is { } signature
        && TypeRelations.SameSignature(signature, method) && !signature.Parameters.Any(InPlaceProceduralParameter);
}
