// Generic definitions lowered once as HNIR templates (the generics draft, Documents/architecture/generics-v1-draft.md, sections
// 2 and 12.11, item 2; TO-DO-PAS "Native Pascal: Generic Definitions Lowered Once as Templates"), which the platform's
// specialization pass instantiates for each list of type arguments the module names, as it instantiates the dynamic arrays'
// helpers (Lowerer.Arrays.cs). Item 2 comes in parts (the draft's section 12.11, item 2): its first lowers as templates the
// generic routines whose lowering does not depend on what their type parameters are given, and the frontend still specializes
// every other generic definition (Lowerer.Generics.cs). Such a routine (IsTemplate) is a generic routine of a unit, or a
// generic method of a class or record that is not generic, nor declared in a generic type or routine, neither virtual,
// dynamic, abstract, a message method, an interface's, external, inline, a constructor, a destructor nor an operator, with no
// nested routine or anonymous method, whose every type parameter is one of two kinds:
//   - of no values: no parameter, result, local or expression of its body has a type made of it, but the type itself named
//     as SizeOf's, GetTypeKind's, IsManagedType's, HasWeakRef's and TypeInfo's argument, which a template asks as HNIR's
//     SizeOf and its TypeFact(Kind), TypeFact(Form), TypeFact(Managed) and TypeFact(TypeInfo) (TypeQueryOf), and as a type
//     argument of a template's call;
//   - of the class constraint (class, or a class): its values are references to objects, which every decision the lowering
//     makes by a value's type (passed by reference or not, counted or not, a managed record's or not) takes as a class's,
//     whatever class it is given; its values are parameters, locals and Result read and assigned, given to a parameter of
//     its own type or of a class, cast to a class and from one, and their addresses taken and cast (TInterlocked's).
// TypeInfo(T) of a type parameter (TO-DO-PAS "Native Pascal: Generic Routines Asking TypeInfo(T) as Templates") is its
// open fact, which keeps every type entry's information in the first pruning (Pruning.AskTypeInfo of an open type), and
// which the driver's second pruning, after specialization, drops where no instance took it (Pruning.PruneSpecialized). The
// type parameters whose information a template asks, itself or through a template it calls (informedParameters), have
// their arguments' entries written and their System.Rtti tables queued where the template is instantiated
// (TemplateArgumentsOf), as the instance's body wrote and queued them; an instance whose arguments' information the
// frontend's instance gave otherwise than their entries (InformationFits: the anonymous subranges of integer constants, a
// later place's named apart; an anonymous dynamic array taken as TArray<X>'s) is still specialized by the frontend, and a
// template passes such a routine only its own type parameters or closed types (PassesInformed). A routine is a template
// only where the generic routines it names with its type parameters are templates too, and called, not named as a procedural
// value or an address, whose thunk and delegate would be templates too (TemplateBody, a routine whose check is under way taken
// as one; CalledInTemplate). Such a routine is lowered once, named as its definition with its type parameters
// (Unit.TUtil.Show<T>; TemplateName), a function with its TypeParameterDefs (TypeParameterDefOf), its type parameters HNIR's
// TypeParameterType (Lower); every call, delegate, address and code of one of its instances names the template with the
// instance's type arguments (TemplateArgumentsOf, TypeArgumentsOf), from code that is not generic, from a template with its
// own type parameters, and from an instance the frontend specializes with that instance's arguments. A thunk made for an
// instance (an address's, a method's twin) is the instance's own, named by the instance (InstanceName). The arguments' type
// information entries are written where the call names them, as the instance's body wrote them before, where the template
// asks a type fact of them (TemplateUsesFacts).
// Item 2's second part (TO-DO-PAS "Native Pascal: Values of Type Parameters in Generic Routines as Templates") adds a third
// kind of type parameter, of values: one whose values the routine holds whatever the constraint (its locals, its value, const,
// var and out parameters, its Result), assigns, passes to a template's parameter of the type (passed on to its own type
// parameter in the call, never in a type made of it), gives to SizeOf, Exit, Move and FillChar or an untyped parameter as a
// place, takes the address of, and makes with Default(T) (Valued). Such a routine's instance is the template's where each
// such type parameter is given a type whose values hold nothing counted, managed or that the frontend ends by its kind
// (PlainArgument: an ordinal, a real, a pointer, a class, a class reference, a set, a short string, a record or a static array
// of such values, as the lowering of a value of a type parameter takes every value: copied as its bits, ended by nothing,
// never borrowed nor held); any other instance (a string's, an interface's, a dynamic array's, a variant's, a managed
// record's) is still specialized by the frontend, its own function beside the template (InstanceFits). Such a routine's
// const parameter of the type is passed in place where in memory (Parameter.InPlaceWhereInMemory, InPlaceParameter; the
// generics draft's section 12.10, item 9), which the platform's pass resolves for each instance by the type's size, a managed
// record's or a static array's of them, whose struct has value hooks, in place at every size but 0 as dcc64 37.0 passes it, where
// an instance's function passes it as dcc64 37.0 does by its kind (Lowerer.ConstReferences.cs); one declared [Ref] is the
// caller's variable, by reference as before. A routine with such a parameter is a template only where every name of its
// instances in the compilation is a call (OnlyCalled), since a delegate, a code or an address of the template would need
// its passing before the pass (NCP0043), or a value of a generic procedural type whose delegate it takes (below).
// A generic procedural type's const parameter of its type parameter of values (TO-DO-PAS "Native Pascal: A Generic Procedural
// Type's const Parameter Flagged in Templates"; the generics draft's section 12.10, item 10) is passed in place where in memory
// in its every instance (InPlaceProceduralParameter; Lowerer.Procedural.cs' DelegateOfSignature), so that System.Generics.Defaults'
// TComparison<T> is one HNIR type in templates and in closed code: such an instance of a template's type parameters is a
// template's type (TemplateProcedural), its values held, assigned, passed on, tested and called (TemplateProceduralValue), and a
// template's routine named as one where its parameters pass as the delegate's (ProceduralTemplate, ProceduralFits). Such a value
// is called for a result of a type parameter (F() of a TFunc<T>, TemplateValue), compared with nil or with another after @, its @
// given as a pointer and TMethod(K) taken (TO-DO-PAS "Native Pascal: Generic Procedural Values Compared, Typecast, Addressed or
// Called in Templates, and Template Routines as Plain Procedural Values"), a flagged delegate's code too, which the platform's
// pass resolves (TO-DO-PAS "Native Pascal: Template Routines With a const T Parameter as Procedural Values, and Their Code in
// Templates"), a method pointer's where its type parameter's arguments are those the rule passes as a method takes them
// (codedParameters, RuleAgrees). A template's routine with such a parameter is named as a value of a procedural type that is not
// generic and as an address too, and a template's method as a method pointer's value (InPlaceValueName, OnlyCalled), and a class's
// method's code is taken, closed and in a template (@THolder.Show<Integer>, @THolder.Show<T>; MethodCode), HNIR's FunctionCode
// of the template, which the verifier takes of a function with such a parameter by ATLAS DevTools' decision (a) (TO-DO-PAS
// "Native Pascal: A Template Method's Code, a Pointer Cast to a Generic Procedural Type and a TMethod's Method Pointer in Templates").
// A value of a type parameter used through its constraints (TO-DO-PAS "Native Pascal: Comparisons, is, as and Constrained Calls
// in Generic Routines as Templates"; TemplateConstrained): of the class constraint, compared with nil, with Default(T) or with
// another value of its type (HNIR's comparison of two references), given to Assigned, the object of is and as with a class,
// and the object a field, a property or a method of a class is reached on, as its constraint's class's object (ConstraintClass:
// TObject for class alone, an upcast; dcc64 37.0 binds the body to the constraint's member whatever the argument); an object
// tested and cast with is and as of the type parameter (TemplateClassTest: HNIR's TypeTest and Convert of the TypeParameterType,
// a failed cast an EInvalidCast), whose arguments' classes are used where the template is instantiated (testedParameters), as
// the instance's is and as used them; of an interface constraint (of values, PlainArgument), compared with nil, given to
// Assigned, and the receiver of its interfaces' methods, HNIR's ConstrainedCall, which the pass makes the argument class's call
// through the interface, uncounted, as the instance's. Where the class constraint alone's values are reached as TObject's, the
// instances of a C# class stay the frontend's (objectParameters). Two values of a type parameter of values are not compared
// in a template: HNIR compares two values of a type parameter only as references.
// Values of a dynamic array, an open array or a pointer of a type parameter itself (TO-DO-PAS "Native Pascal: Values of Types
// Made of a Type Parameter in Generic Routines as Templates"; MadeElement: TArray<T> and array of T as HNIR's T[], an open array
// as its elements' T* and its High, ^T as T*, which the pass closes, as the dynamic arrays' helpers' T[]): parameters, locals and
// Result, assigned, indexed or dereferenced (their elements places of the type parameter, TemplateElement), gone over by for-in,
// compared with nil, joined, given to Length, High, Low, SetLength, Copy, Assigned and Exit and to a template's parameter of their
// kind (TemplateMadeValue), an array constructor given where one is expected (MadeConstructor). The lowering takes each element by
// its type, a type parameter's, as a plain type's (FillArray, CopyOpenArray, for-in's assignment), so such a type parameter's
// instances are the template's only where it is given a plain type (madeParameters), any other the frontend's; a static array of
// a type parameter, a struct per element type, keeps its routine with the frontend.
// A routine called or named by a qualified name (TU.Inner<T>(A), V.Get<T> without parentheses, TValue.From<T>(A); TO-DO-PAS
// "Native Pascal: Generic Routines Calling a Template by a Qualified Name With a Value, as Templates") is found by its last
// name's symbol (NamedSymbol), the binder's, wherever a template gives it a value or takes one from it.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The generic routines by whether they are templates (IsTemplate); one whose check is under way is taken as one.</summary>
    readonly Dictionary<RoutineSymbol, bool> templates = new(ReferenceEqualityComparer.Instance);
    /// <summary>The templates that ask a type fact of their type parameters, themselves or through a template they call (TemplateUsesFacts).</summary>
    readonly HashSet<RoutineSymbol> factTemplates = new(ReferenceEqualityComparer.Instance);
    /// <summary>The template being lowered, whose type parameters are HNIR's TypeParameterType (Lower); null outside one.</summary>
    RoutineSymbol? template;
    /// <summary>
    /// The type parameters of values of each template, by name (this file's head; Valued): those whose instances' arguments
    /// InstanceFits asks to be plain. Empty for a template of no values but a class constraint's.
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> valuedParameters = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// The type parameters of each template whose information it asks (TypeInfo(T)), itself or through a template it calls, by
    /// name (this file's head; PassesInformed): those whose arguments' System.Rtti tables are queued where it is instantiated
    /// (TemplateArgumentsOf), and which make InstanceFits ask InformationFits. Empty for a template that asks none.
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> informedParameters = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// The type parameters of the class constraint alone (class, no class) whose values each template reaches as TObject's
    /// objects, or tests objects against, itself or through a template it calls, by name (TemplateConstrained, TemplateClassTest,
    /// PassesClasses): those whose instances' arguments InstanceFits asks to be classes under TObject, not C#'s.
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> objectParameters = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// The type parameters of the class constraint each template tests objects against (O is T, O as T; TemplateClassTest),
    /// itself or through a template it calls, by name (PassesClasses): those whose arguments are used where it is instantiated
    /// (TemplateArgumentsOf), as the instance's is and as used them, which runs their class constructors.
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> testedParameters = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// The type parameters of each template that types made of them hold values of (a dynamic array, an open array or a pointer of
    /// one; MadeElement), itself or through a template it calls, by name (TemplateSignature, PassesValued): those whose instances'
    /// arguments InstanceFits asks to be plain (PlainArgument), whose elements the lowering's decisions by the element's type take
    /// as a type parameter's, which they are only of a plain type. A subset of valuedParameters, but for the class constraint's.
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> madeParameters = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// The type parameters of each template whose method pointers' values it makes or whose code it takes, a method pointer type's
    /// const parameter of them passed in place where in memory (InPlaceProceduralParameter), itself or through a template it calls,
    /// by name (TemplateBody, PassesCoded), and of a template's method named as a procedural value its own const parameters' (namedMethods):
    /// those whose instances' arguments InstanceFits asks to be passed by the platform's rule as Native Pascal's methods take them
    /// (RuleAgrees), since a method pointer of a type the rule passes otherwise holds an adapter, which its TMethod and @ see through
    /// only where the type is known (Lowerer.MethodPointers.cs' AdaptedMethod; TO-DO-PAS "Native Pascal: Template Routines With a
    /// const T Parameter as Procedural Values, and Their Code in Templates").
    /// </summary>
    readonly Dictionary<RoutineSymbol, HashSet<string>> codedParameters = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Whether a generic routine (its definition, not an instance) is lowered once as a template (this file's head): of a unit
    /// or of a class or record that is not generic, of the kinds and body a template lowers, each type parameter of no values,
    /// of the class constraint or of values, every generic routine it names with its type parameters a template too, every
    /// name of its instances a call where it has a const parameter passed in place where in memory (OnlyCalled).
    /// </summary>
    bool IsTemplate(RoutineSymbol definition)
    {
        if (TemplateParametersOf(definition).Count == 0) return false;
        if (templates.TryGetValue(definition, out var known)) return known;
        // A generic class's abstract method or an abstract generic virtual method has no body: its signature alone, its function the abstract error's.
        bool bodiless = definition.IsAbstract && (ClassTemplateOwner(definition) is not null || IsVirtualMethod(definition) && definition.TypeParameters.Count > 0 && !definition.IsClassMethod);
        var declaration = definition.Implementation ?? definition.Declaration as RoutineDeclarationSyntax;
        if (!TemplateKind(definition) || !bodiless && declaration is not { Body: not null }) return templates[definition] = false;
        // Taken as one while its body is checked, so that a routine that names itself, or one that names it, is one; where it is
        // not one after all, those decided while it was taken as one are decided again, without it.
        templates[definition] = true;
        templatesChecked.Add(definition);
        ForgetClassesHeld(definition);
        ForgetInterfacesHeld(definition);
        ForgetRecordsHeld(definition);
        int mark = templatesDecided.Count;
        bool facts = false;
        var valued = valuedParameters[definition] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var informed = informedParameters[definition] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var objects = objectParameters[definition] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tested = testedParameters[definition] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var made = madeParameters[definition] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var coded = codedParameters[definition] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var selfPassed = new List<(string Own, string Given)>();
        // A generic record's method's values of the record's own type (Lowerer.RecordTemplates.cs' OwnRecordValue).
        bool ownValues = false, ownConst = false;
        bool result = TemplateSignature(definition, valued, made, ref ownValues, ref ownConst)
            && (bodiless || TemplateBody(definition, declaration!, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded, selfPassed))
            && (!definition.Parameters.Any(InPlaceKind) || OnlyCalled(definition))
            // A generic record's method: each of its instances only called (Lowerer.RecordTemplates.cs); a generic class's too
            // (Lowerer.ClassTemplates.cs).
            && (RecordTemplateOwner(definition) is null || RecordMethodOnlyCalled(definition))
            && (ClassTemplateOwner(definition) is null || ClassMethodOnlyCalled(definition));
        // A method named as a procedural value (namedMethods): its const parameters' type parameters passed in place where in memory.
        if (result && namedMethods is not null && namedMethods.Contains(definition))
            foreach (var parameter in definition.Parameters)
                if (InPlaceKind(parameter)) coded.Add(parameter.Type!.Name);
        // A generic class's virtual or published method, a virtual constructor among them: its const parameters' type parameters
        // passed in place where in memory, which a closed class's override or a TMethod call through MethodAddress takes as its
        // slot or code passes them (OverridesInPlace), only at arguments the platform's rule passes as Native Pascal's methods
        // take them, as dcc64 37.0 passes it (RuleAgrees).
        if (result && ClassTemplateOwner(definition) is not null && (IsVirtualMethod(definition) || definition.Visibility == Visibility.Published))
            foreach (var parameter in definition.Parameters)
                if (InPlaceKind(parameter)) coded.Add(parameter.Type!.Name);
        // Its own calls of itself that give a type parameter another's place: the given one plain where the place's is (PassesValued).
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var (own, given) in selfPassed)
                if (made.Contains(own) && made.Add(given)) grew = true;
        }
        templatesChecked.Remove(definition);
        if (!result)
        {
            foreach (var decided in templatesDecided.Skip(mark))
            {
                templates.Remove(decided);
                factTemplates.Remove(decided);
                valuedParameters.Remove(decided);
                informedParameters.Remove(decided);
                objectParameters.Remove(decided);
                testedParameters.Remove(decided);
                madeParameters.Remove(decided);
                codedParameters.Remove(decided);
                ownValueTemplates.Remove(decided);
                ownConstTemplates.Remove(decided);
                otherRecordTypes.Remove(decided);
                ForgetClassesHeld(decided);
                ForgetInterfacesHeld(decided);
                ForgetRecordsHeld(decided);
            }
            templatesDecided.RemoveRange(mark, templatesDecided.Count - mark);
            valuedParameters.Remove(definition);
            informedParameters.Remove(definition);
            objectParameters.Remove(definition);
            testedParameters.Remove(definition);
            madeParameters.Remove(definition);
            codedParameters.Remove(definition);
            otherRecordTypes.Remove(definition);
            ForgetClassesHeld(definition);
            ForgetInterfacesHeld(definition);
            ForgetRecordsHeld(definition);
        }
        if (result && ownValues) ownValueTemplates.Add(definition);
        if (result && ownConst) ownConstTemplates.Add(definition);
        templates[definition] = result;
        templatesDecided.Add(definition);
        // A template of values asks its arguments' kinds (TemplateVariantCopy, TemplateHeld), whose entries its uses write.
        if (result && (facts || valued.Count > 0 || made.Count > 0)) factTemplates.Add(definition);
        return result;
    }

    /// <summary>The routines decided by IsTemplate, in the order decided, so that those decided under an assumption that fails are decided again.</summary>
    readonly List<RoutineSymbol> templatesDecided = [];
    /// <summary>The routines whose check is under way (IsTemplate), whose type facts a routine that names one is taken to ask too.</summary>
    readonly HashSet<RoutineSymbol> templatesChecked = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether a template asks a type fact of its type parameters, itself or through a template it calls.</summary>
    bool TemplateUsesFacts(RoutineSymbol definition) => factTemplates.Contains(definition);

    /// <summary>
    /// Whether a generic routine is of a kind a template is: a definition, of a unit, or a method of a class or record that is
    /// not generic nor declared in a generic type, not a helper's, an old-style object type's or an interface's; neither
    /// virtual, abstract, a message method, external, inline (Expandable), a constructor, a destructor nor an operator.
    /// </summary>
    bool TemplateKind(RoutineSymbol routine)
    {
        if (routine.TypeArguments.Count > 0 || routine.Original is not null) return false;
        // A method of a generic record whose struct is a template, with the record's type parameters (Lowerer.RecordTemplates.cs).
        if (RecordTemplateOwner(routine) is not null) return RecordMethodKind(routine);
        // A method of a generic class whose definition is a template, with the class's type parameters (Lowerer.ClassTemplates.cs).
        if (ClassTemplateOwner(routine) is not null) return ClassMethodKind(routine);
        if (routine.TypeParameters.Count == 0) return false;
        bool genericVirtual = IsVirtualMethod(routine) && !routine.IsClassMethod;
        if ((routine.IsVirtual || routine.IsOverride || routine.IsAbstract) && !genericVirtual)
            return false;
        if (routine.IsExternal || routine.MessageId is not null || routine.Intrinsic != Intrinsic.None)
            return false;
        if (routine.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor or RoutineKind.Operator) return false;
        if (HelperOwner(routine) is not null || InterfaceOwner(routine) is not null || IsObjectMethod(routine) || Expandable(routine)) return false;
        switch (routine.Container)
        {
            case UnitSymbol:
                return true;
            case TypeSymbol owner when TypeRelations.Root(owner).TypeKind is TypeKind.Class or TypeKind.Record:
                for (Symbol? container = owner; container is not null and not UnitSymbol; container = container.Container)
                    if (container is RoutineSymbol || container is TypeSymbol type && (type.TypeParameters.Count > 0 || type.TypeArguments.Count > 0)) return false;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Whether a type parameter is of the class constraint: class, or a class its arguments derive from.</summary>
    static bool ClassKind(TypeSymbol parameter) =>
        parameter.Constraints.HasFlag(TypeConstraints.Class) || parameter.BaseType is { } constraint && TypeRelations.Root(constraint).TypeKind == TypeKind.Class;

    /// <summary>
    /// Whether a generic routine's parameters, result and locals are of a template's types: none made of a type parameter but a
    /// type parameter itself, one of the class constraint or one of values, which goes into valued (this file's head), a
    /// generic procedural type's instance of them (TemplateProcedural), whose values are delegates whatever its arguments, and a
    /// dynamic array, an open array or a pointer of a type parameter itself (MadeElement; TO-DO-PAS "Native Pascal: Values of
    /// Types Made of a Type Parameter in Generic Routines as Templates"), whose element goes into made, and into valued where it
    /// is not of the class constraint. A generic record's method's value parameter, const parameter, local and Result of the
    /// record's own type (Lowerer.RecordTemplates.cs' OwnValueRecord) set ownValues, a const one, passed by reference, ownConst
    /// (OwnConstKind); an inline variable of it keeps the method with the frontend, as one of a type parameter does.
    /// </summary>
    bool TemplateSignature(RoutineSymbol definition, HashSet<string> valued, HashSet<string> made, ref bool ownValues, ref bool ownConst)
    {
        bool own = false;
        var ownClass = ClassTemplateOwner(definition);
        bool Fits(TypeSymbol? type)
        {
            // A generic class's method's type holding the class as a type argument or a part (Lowerer.ClassTemplates.cs' HoldsOwnClass),
            // or any template holding another template class/record/interface or dynamic array of one (HeldType).
            if (type is not null && HeldType(type, definition)) return true;
            if (type is not null && ownClass is not null && HoldsOwnClass(type, ownClass)) return false;
            // An enumeration or a set the method's record or class (or enclosing generic type) declares, one HNIR type at every instance.
            if (type is not null && RecordNestedPlain(type) is { } declaring && EnclosesOrEquals(declaring, RecordTemplateOwner(definition) ?? ownClass)) return true;
            // An anonymous dynamic/static array, pointer, or short string of closed types declared inside a generic type.
            if (type is not null && ClosedAnonymousType(type)) return true;
            if (type is null || !Open(type) && !OfTypeParameters(type) || type == ownClass || TemplateProcedural(type)) return true;
            if (TemplateInterfaceValueType(type, definition))
            {
                HoldInterface(definition, type);
                return true;
            }
            if (OwnValueRecord(definition, type) is not null)
            {
                own = true;
                return true;
            }
            // Another instance of the record at the template's type parameters (TDuo<U> in TDuo<T>.Paired<U>; Lowerer.RecordTemplates.cs'
            // OtherRecordOf), its types kept for its instances' check (otherRecordTypes, OthersFit).
            if (OtherRecordOf(type) is { } other && other == RecordTemplateOwner(definition))
            {
                own = true;
                if (!otherRecordTypes.TryGetValue(definition, out var others)) otherRecordTypes[definition] = others = [];
                if (!others.Contains(type)) others.Add(type);
                return true;
            }
            if (MadeElement(type) is { } element)
            {
                if (!ClassKind(element)) valued.Add(element.Name);
                return true;
            }
            if (type.TypeKind != TypeKind.TypeParameter) return false;
            if (!ClassKind(type)) valued.Add(type.Name);
            return true;
        }
        var body = definition.BodyRoutine;
        if (!Fits(definition.ReturnType) || !Fits(body.ReturnType)) return false;
        foreach (var parameter in definition.Parameters.Concat(body.Parameters))
        {
            // A generic record's method's parameter of its own type by reference, an operator's Dest (Lowerer.RecordTemplates.cs).
            if (OwnRecordParameter(definition, parameter)) continue;
            if (!Fits(parameter.Type) || parameter.Type is { } typed && IsOpenArray(typed) && MadeOfTypeParameter(typed, 0) && MadeElement(typed) is null) return false;
            if (parameter.Type is { } openParam && IsOpenArray(openParam) && MadeElement(openParam) is { } openElem
                && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Out)
                made.Add(openElem.Name);
            if (OwnConstKind(parameter)) ownConst = true;
        }
        foreach (var local in body.Locals?.Symbols ?? [])
            switch (local)
            {
                case RoutineSymbol:
                    return false;
                // A generic record's method's Self, the record's struct at its type parameters, its fields reached by their names
                // alone (Lowerer.RecordTemplates.cs' IsRecordTemplateField).
                case VariableSymbol { VariableKind: VariableKind.Self } when RecordTemplateOwner(definition) is not null:
                    break;
                // A generic class's class method's Self, the class's handle at its type parameters (Lowerer.ClassTemplates.cs), which
                // its class methods, constructors and ClassName are called on.
                case VariableSymbol { VariableKind: VariableKind.Self, Type: { TypeKind: TypeKind.ClassReference, ElementType: { } selfClass } }
                    when ClassTemplateOwner(definition) is { } selfOwner && TypeRelations.Root(selfClass) == selfOwner:
                    break;
                case VariableSymbol { Overlays: ConstantSymbol overlaid } when IsGenericTypeConstant(overlaid) && !IsTemplateTypeConstant(overlaid):
                    return false;
                case VariableSymbol variable when !Fits(variable.Type):
                    return false;
                case ConstantSymbol { IsTyped: true, ValueSyntax: { } localConstValue }
                    when localConstValue.DescendantNodesAndSelf().Any(node => compilation.GetSymbol(node) is ConstantSymbol namedConst && IsGenericTypeConstant(namedConst) && !IsTemplateTypeConstant(namedConst)):
                    return false;
                case TypeSymbol type when MadeOfTypeParameter(type, 0):
                    return false;
            }
        if (own) ownValues = true;
        return true;
    }

    /// <summary>
    /// Whether a generic routine's body is one a template lowers (this file's head): no nested routine, anonymous method or asm
    /// block; every generic routine it names with its type parameters a template, called, given its type parameters where it
    /// takes values of its own (PassesValued) or asks their information (PassesInformed), no generic type's instance named so;
    /// every value of a type made of a type parameter one of the class constraint's or of values, used as TemplateValue allows;
    /// a type parameter named as a type only where a type query, Default, a typecast, or is and as of an object take it. Whether
    /// it asks a type fact goes into facts, the type parameters of values it passes on into valued, those whose information it
    /// asks into informed, those of the class constraint alone whose values it reaches as TObject's or tests objects against
    /// into objects, those of the class constraint it tests objects against into tested, those it passes on where a type made of
    /// them holds values into made, those whose method pointers' values it makes or whose code it takes, itself or through a
    /// template it calls, into coded (codedParameters), and its own calls of itself that give a type parameter another's place
    /// into selfPassed. A generic record's method's values of the record's own type are OwnRecordValue's, which sets ownValues where
    /// it holds one, the record's other methods it calls RecordMethodCalled's (Lowerer.RecordTemplates.cs), which set ownValues and
    /// ownConst where theirs are set.
    /// </summary>
    bool TemplateBody(RoutineSymbol definition, RoutineDeclarationSyntax declaration, ref bool facts, ref bool ownValues, ref bool ownConst,
        HashSet<string> valued, HashSet<string> informed, HashSet<string> objects, HashSet<string> tested, HashSet<string> made, HashSet<string> coded,
        List<(string Own, string Given)> selfPassed)
    {
        var ownRecord = RecordTemplateOwner(definition);
        var ownClass = ClassTemplateOwner(definition);
        // Its statements; its declarations' nested routines and types are TemplateSignature's.
        foreach (var node in declaration.Body!.Block.DescendantNodesAndSelf())
        {
            if (node is AnonymousMethodExpressionSyntax or RoutineDeclarationSyntax or AsmStatementSyntax) return false;
            // A type holding a generic class's own type as a type argument or a part, named or a value's, in its method
            // (Lowerer.ClassTemplates.cs' HoldsOwnClass), but a class the template holds or a dynamic array of one (HeldType).
            if (ownClass is not null && (compilation.GetSymbol(node) is TypeSymbol holding && HoldsOwnClass(holding, ownClass) && !HeldType(holding, definition)
                || node is ExpressionSyntax typed && compilation.GetType(typed) is { } typedType && HoldsOwnClass(typedType, ownClass) && !HeldType(typedType, definition)))
                return false;
            // A for-in over an enumerator in a template, whose GetEnumerator gives a template class/record/interface enumerator.
            if (node is ForInStatementSyntax forIn
                && !ClassForInTaken(definition, forIn, ownClass, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                return false;
            // A type parameter's names in a type argument list are types, which the instance's arguments give (TemplateArgumentsOf).
            if (node.FirstAncestorOrSelf<TypeArgumentListSyntax>() is not null) continue;
            // Inline variable/constant declarations: check their type and skip their type annotation and declared identifier names.
            if (node is InlineVarStatementSyntax inlineVarStmt)
            {
                foreach (var nameNode in inlineVarStmt.Names)
                {
                    if (compilation.GetSymbol(nameNode) is not VariableSymbol iv || iv.Type is not { } ivType) return false;
                    if (!TemplateInlineType(ivType, definition, ref ownValues, valued, made)) return false;
                    if ((ivType.TypeKind == TypeKind.TypeParameter && !ClassKind(ivType) || TemplateRecordType(ivType, definition) || OwnValueRecord(definition, ivType) is not null)
                        && inlineVarStmt.Parent is not SeparatedSyntaxList<StatementSyntax> { Parent: CompoundStatementSyntax or RepeatStatementSyntax })
                        return false;
                }
            }
            if (node is InlineConstStatementSyntax inlineConstStmt && InlineConstantLocal(compilation.GetSymbol(inlineConstStmt)) is { Type: { } icType })
            {
                if (!TemplateInlineType(icType, definition, ref ownValues, valued, made)) return false;
                if ((icType.TypeKind == TypeKind.TypeParameter && !ClassKind(icType) || TemplateRecordType(icType, definition) || OwnValueRecord(definition, icType) is not null)
                    && inlineConstStmt.Parent is not SeparatedSyntaxList<StatementSyntax> { Parent: CompoundStatementSyntax or RepeatStatementSyntax })
                    return false;
            }
            if (node.FirstAncestorOrSelf<TypeSyntax>() is { } inlineTypeNode
                && (inlineTypeNode.Parent is InlineVarStatementSyntax { Type: var ivt } && ivt == inlineTypeNode
                    || inlineTypeNode.Parent is InlineConstStatementSyntax { Type: var ict } && ict == inlineTypeNode))
                continue;
            if (node is IdentifierNameSyntax inlineId
                && inlineId.Parent is SeparatedSyntaxList<IdentifierNameSyntax> { Parent: InlineVarStatementSyntax })
                continue;
            // A class operator of a generic record's own type used (A + B, -A, TDuo<T>(X)): a template of the record too, which takes
            // the instance's arguments only where it does (Lowerer.RecordTemplates.cs' RecordMethodTaken).
            if (ownRecord is not null && OperatorOf(node) is RoutineSymbol used && OwnRecordMethod(ownRecord, used) is { } usedMethod
                && !RecordMethodTaken(definition, usedMethod, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                return false;
            // A nested enumeration or set a generic record/class declares given as a type argument (Put<TKind>, TArray<TKind>).
            if ((ownRecord ?? ownClass) is not null && compilation.GetSymbol(node) is RoutineSymbol { TypeArguments.Count: > 0 } nestedGiven
                && nestedGiven.TypeArguments.Any(argument => HoldsRecordNested(argument, 0)))
                return false;
            switch (compilation.GetSymbol(node))
            {
                // A typed constant declared in an open generic type: a generic global where its declaring type is a template.
                case ConstantSymbol typedConst when IsGenericTypeConstant(typedConst):
                    if (!IsTemplateTypeConstant(typedConst)) return false;
                    if (typedConst.Container is TypeSymbol constOwner && Open(constOwner))
                    {
                        if (TemplateClassType(constOwner, definition)) HoldClass(definition, constOwner, null);
                        else if (TemplateRecordType(constOwner, definition)) HoldRecord(definition, constOwner, null);
                    }
                    break;
                // A generic method of a generic record's template called in a template of the record (Put<U>(X, Z), Self.Mapped<T>(A),
                // Twice<Integer>(1)): its definition's method a template too, called as the record's other methods are (RecordMethodCalled),
                // given values of the caller's type parameters as a generic routine is (PassesValued), its instance at closed arguments
                // one it takes (InstanceFits; Lowerer.RecordTemplates.cs' RecordMethodTemplate).
                case RoutineSymbol { TypeArguments.Count: > 0 } ownGeneric when ownRecord is not null && TemplateGenericOf(ownGeneric) is { } ownMethod
                    && ownMethod.Container == ownRecord:
                    if (!RecordMethodCalled(definition, ownMethod, node, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded)
                        || !templatesChecked.Contains(ownMethod) && !InstanceFits(ownMethod, ownGeneric)
                        || !PassesValued(definition, ownMethod, ownGeneric, valued, made, selfPassed) || !PassesInformed(definition, ownMethod, ownGeneric, informed))
                        return false;
                    PassesCoded(ownMethod, ownGeneric, coded);
                    PassesClasses(definition, ownMethod, ownGeneric, objectParameters, objects, baseless: true);
                    PassesClasses(definition, ownMethod, ownGeneric, testedParameters, tested, baseless: false);
                    break;
                // A generic method of a generic class's template called in a template of the class (SizeWith<Byte>, Self.Pick<T>(A, B)),
                // as a generic record's above (Lowerer.ClassTemplates.cs' ClassMethodCalled, ClassMethodTemplate).
                case RoutineSymbol { TypeArguments.Count: > 0 } classGeneric when ownClass is not null && TemplateGenericOf(classGeneric) is { } classOwnMethod
                    && classOwnMethod.Container == ownClass:
                    if (!ClassMethodCalled(definition, classOwnMethod, node, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded)
                        || !templatesChecked.Contains(classOwnMethod) && !InstanceFits(classOwnMethod, classGeneric)
                        || !PassesValued(definition, classOwnMethod, classGeneric, valued, made, selfPassed)
                        || !PassesInformed(definition, classOwnMethod, classGeneric, informed))
                        return false;
                    PassesCoded(classOwnMethod, classGeneric, coded);
                    PassesClasses(definition, classOwnMethod, classGeneric, objectParameters, objects, baseless: true);
                    PassesClasses(definition, classOwnMethod, classGeneric, testedParameters, tested, baseless: false);
                    break;
                case RoutineSymbol { TypeArguments.Count: > 0 } instance when instance.TypeArguments.Any(argument => MadeOfTypeParameter(argument, 0)):
                    // A generic interface method called inside a template (IConverter.Convert<T>, IMapper<T>.Map<U>).
                    if (InterfaceOwner(instance) is { } ifaceMethodOwner)
                    {
                        if (GenericOf(instance) is not { } ifaceGeneric || !IsGenericInterfaceMethodTemplate(ifaceGeneric)) return false;
                        if (node is ExpressionSyntax ifaceRoutineName && !CalledInTemplate(ifaceRoutineName)) return false;
                        if (Open(ifaceMethodOwner)) HoldInterface(definition, ifaceMethodOwner);
                        foreach (var arg in instance.TypeArguments)
                            if (arg.TypeKind == TypeKind.TypeParameter && !ClassKind(arg)) valued.Add(arg.Name);
                        break;
                    }
                    // A generic record's generic method's instance: its definition's method (Lowerer.RecordTemplates.cs' TemplateGenericOf), at a
                    // record instance whose struct is the template's.
                    if (TemplateGenericOf(instance) is not { } generic || !IsTemplate(generic)
                        || RecordMethodHolder(instance) is { GenericDefinition: not null } genericHolder && RecordTemplateInstance(genericHolder, null) is null
                        // One holding values of its record at other type parameters, whose instances' check this one's sets do not say
                        // (Lowerer.RecordTemplates.cs' OthersFit).
                        || otherRecordTypes.ContainsKey(generic))
                        return false;
                    // Called, named as a value of a generic procedural type's instance whose delegate it takes (ProceduralTemplate), or
                    // a class's method's code (MethodCode), the template's FunctionCode with its own type parameters.
                    if (node is ExpressionSyntax routineName && !CalledInTemplate(routineName) && !ProceduralTemplate(routineName, generic)
                        && !MethodCode(routineName, generic))
                        return false;
                    if (TemplateUsesFacts(generic) || templatesChecked.Contains(generic)) facts = true;
                    if (!PassesValued(definition, generic, instance, valued, made, selfPassed) || !PassesInformed(definition, generic, instance, informed)) return false;
                    PassesCoded(generic, instance, coded);
                    PassesClasses(definition, generic, instance, objectParameters, objects, baseless: true);
                    PassesClasses(definition, generic, instance, testedParameters, tested, baseless: false);
                    HoldCall(definition, generic, instance);
                    break;
                // A bare inherited call inside a generic virtual method template (TCircle.Describe<T> calling TShape.Describe<T>).
                case RoutineSymbol { TypeArguments.Count: 0, TypeParameters.Count: > 0 } inheritedGeneric
                    when node is InheritedExpressionSyntax && IsVirtualMethod(definition) && definition.TypeParameters.Count == inheritedGeneric.TypeParameters.Count:
                    var inheritedDef = OriginalOf(inheritedGeneric);
                    if (!IsTemplate(inheritedDef)) return false;
                    if (TemplateUsesFacts(inheritedDef) || templatesChecked.Contains(inheritedDef)) facts = true;
                    if (valuedParameters.TryGetValue(inheritedDef, out var inhValued))
                        for (int i = 0; i < inheritedDef.TypeParameters.Count && i < definition.TypeParameters.Count; i++)
                            if (inhValued.Contains(inheritedDef.TypeParameters[i].Name) && !ClassKind(definition.TypeParameters[i]))
                                valued.Add(definition.TypeParameters[i].Name);
                    if (madeParameters.TryGetValue(inheritedDef, out var inhMade))
                        for (int i = 0; i < inheritedDef.TypeParameters.Count && i < definition.TypeParameters.Count; i++)
                            if (inhMade.Contains(inheritedDef.TypeParameters[i].Name)) made.Add(definition.TypeParameters[i].Name);
                    if (informedParameters.TryGetValue(inheritedDef, out var inhInformed))
                        for (int i = 0; i < inheritedDef.TypeParameters.Count && i < definition.TypeParameters.Count; i++)
                            if (inhInformed.Contains(inheritedDef.TypeParameters[i].Name)) informed.Add(definition.TypeParameters[i].Name);
                    if (codedParameters.TryGetValue(inheritedDef, out var inhCoded))
                        for (int i = 0; i < inheritedDef.TypeParameters.Count && i < definition.TypeParameters.Count; i++)
                            if (inhCoded.Contains(inheritedDef.TypeParameters[i].Name)) coded.Add(definition.TypeParameters[i].Name);
                    if (objectParameters.TryGetValue(inheritedDef, out var inhObjects))
                        for (int i = 0; i < inheritedDef.TypeParameters.Count && i < definition.TypeParameters.Count; i++)
                            if (inhObjects.Contains(inheritedDef.TypeParameters[i].Name)) objects.Add(definition.TypeParameters[i].Name);
                    if (testedParameters.TryGetValue(inheritedDef, out var inhTested))
                        for (int i = 0; i < inheritedDef.TypeParameters.Count && i < definition.TypeParameters.Count; i++)
                            if (inhTested.Contains(inheritedDef.TypeParameters[i].Name)) tested.Add(definition.TypeParameters[i].Name);
                    break;
                // A non-generic method of an open template generic interface called inside a template (G.Get, FComparer.Compare(A, B)).
                case RoutineSymbol { TypeArguments.Count: 0 } ifaceMethod when InterfaceOwner(ifaceMethod) is { } openIfaceOwner && Open(openIfaceOwner):
                    if (node is not ExpressionSyntax ifaceCallName || !CalledInTemplate(ifaceCallName) || !TemplateInterfaceValueType(openIfaceOwner, definition))
                        return false;
                    HoldInterface(definition, openIfaceOwner);
                    break;
                // Another method of a generic record's template called on Self by its name alone, on a place of the record's own type
                // or on the type, a template too, which takes the instance's arguments only where it does (Lowerer.RecordTemplates.cs'
                // RecordMethodCalled).
                case RoutineSymbol { TypeArguments.Count: 0 } routine when ownRecord is not null && OwnRecordMethod(ownRecord, routine) is { } method:
                    if (!RecordMethodCalled(definition, method, node, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                        return false;
                    break;
                // Another method of a generic class's template called by its name alone or on Self, or a constructor on its own type, a
                // template too (Lowerer.ClassTemplates.cs' ClassMethodCalled); not one of the class at other arguments, which it holds
                // (below).
                case RoutineSymbol { TypeArguments.Count: 0 } classMethod when ownClass is not null && OriginalOf(classMethod).Container == ownClass
                    && ClassMethodHolder(classMethod) is { } ownClsHolder && ReferenceEquals(ownClsHolder, ownClass):
                    if (!ClassMethodCalled(definition, OriginalOf(classMethod), node, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                        return false;
                    break;
                // A method of another generic class's template's class at the template's type parameters, called (TListEnum<T>.Create(A),
                // TComparer<T>.Default, E.MoveNext): a template too, held by the template (TemplateClassType, ClassUsesFit).
                case RoutineSymbol { TypeArguments.Count: 0 } heldMethod when ClassMethodHolder(heldMethod) is { } heldHolder
                    && TemplateClassType(heldHolder, definition):
                    if (node is not ExpressionSyntax heldName || !CalledInTemplate(heldName) || !IsTemplate(OriginalOf(heldMethod))) return false;
                    HoldClass(definition, heldHolder, OriginalOf(heldMethod));
                    HoldCall(definition, OriginalOf(heldMethod), heldMethod);
                    break;
                // A method or constructor of a held generic record template (TPair<K,V>.Create, TDuo<TTree<T>>.Create, Enum.MoveNext).
                case RoutineSymbol { TypeArguments.Count: 0 } heldRecMethod when RecordMethodHolder(heldRecMethod) is { } heldRecHolder
                    && TemplateRecordType(heldRecHolder, definition):
                    if (node is not ExpressionSyntax heldRecName || !CalledInTemplate(heldRecName) || !IsTemplate(OriginalOf(heldRecMethod))) return false;
                    HoldRecord(definition, heldRecHolder, OriginalOf(heldRecMethod));
                    HoldCall(definition, OriginalOf(heldRecMethod), heldRecMethod);
                    break;
                // A property of the class, its accessors fields or templates (Lowerer.ClassTemplates.cs' ClassPropertyTaken).
                case PropertySymbol classProperty when ownClass is not null && classProperty.Container == ownClass:
                    if (!ClassPropertyTaken(definition, classProperty, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                        return false;
                    break;
                // An enumeration or a set the record/class (or enclosing generic type) declares named in its method (High(TKind), TDirection.FromEnd).
                case TypeSymbol nested when RecordNestedPlain(nested) is { } nestedOwner && EnclosesOrEquals(nestedOwner, ownRecord ?? ownClass):
                    if (node is ExpressionSyntax nestedNamed && TypeQueryArgument(nestedNamed) == Intrinsic.TypeInfo) return false;
                    continue;
                case TypeSymbol type when OfTypeParameters(type) || Open(type) && type != ownClass:
                    // A generic record's own type named in its method: a call's type, of a method taking no Self or a constructor
                    // making a new record (TDuo<T>.Create(A, B), TDuo<T>.Pair(X, Y)), whose name RecordMethodCalled checks; a class
                    // variable's (TDuo<T>.Count), its generic global at the record's type parameters (ClassVarPlace); Default's type,
                    // whose value OwnRecordValue checks (Lowerer.RecordTemplates.cs).
                    if (ownRecord is not null && OwnRecordOf(type) == ownRecord && node is ExpressionSyntax ownNamed
                        && (ownNamed.Parent is MemberAccessExpressionSyntax qualified && qualified.Expression == ownNamed
                                && compilation.GetSymbol(qualified.Name) is RoutineSymbol or FieldSymbol { IsClassVar: true } or ConstantSymbol { IsTyped: true }
                            || IsDefaultCall(ContextOf(ownNamed) is ArgumentSyntax { Parent: var ownDefault } ? ownDefault?.FirstAncestorOrSelf<InvocationExpressionSyntax>() : null)
                            // A typecast by a class operator of the record (TDuo<T>(X)), which the operator's check above takes.
                            || ownNamed.Parent is InvocationExpressionSyntax ownCast && ownCast.Expression == ownNamed && OperatorOf(ownCast) is RoutineSymbol castOperator
                                && OwnRecordMethod(ownRecord, castOperator) is not null))
                        continue;
                    // A method pointer type of its type parameters a TMethod is cast to (TShow<T>(M), MethodTypecast): the cast's value
                    // as TemplateProceduralValue takes it (called too), and that type parameter's arguments those the platform's rule
                    // passes as a method takes them (coded).
                    if (node is ExpressionSyntax castType && castType.Parent is InvocationExpressionSyntax methodCast && methodCast.Expression == castType
                        && MethodTypecast(methodCast))
                    {
                        if (!TemplateProceduralValue(methodCast, ContextOf(methodCast), compilation.GetType(methodCast) ?? type)) return false;
                        foreach (var parameter in type.Signature!.Parameters)
                            if (InPlaceProceduralParameter(parameter) && parameter.Type is { TypeKind: TypeKind.TypeParameter } codedType) coded.Add(codedType.Name);
                        continue;
                    }
                    // A plain generic procedural type of its type parameters a pointer to native code is cast to (TPick<T>(Code),
                    // NativeTypecast): the cast's value as TemplateProceduralValue takes it (called too), the type parameters native
                    // code is given values of plain ones, whose bits the adapter template passes (NativeValued).
                    if (node is ExpressionSyntax nativeType && nativeType.Parent is InvocationExpressionSyntax nativeCast && nativeCast.Expression == nativeType
                        && NativeTypecast(nativeCast))
                    {
                        if (!TemplateProceduralValue(nativeCast, ContextOf(nativeCast), compilation.GetType(nativeCast) ?? type)) return false;
                        NativeValued(type, valued, made, coded);
                        continue;
                    }
                    // Another generic class's template's class named for its constructor, a class/static method, or a class variable
                    // (TListEnum<T>.Create(A), TComparer<T>.Default, TPlain<T>.FUsed).
                    if (TemplateClassType(type, definition) && node is ExpressionSyntax heldNamed
                        && heldNamed.Parent is MemberAccessExpressionSyntax heldQualified && heldQualified.Expression == heldNamed
                        && compilation.GetSymbol(heldQualified.Name) is RoutineSymbol or FieldSymbol { IsClassVar: true } or ConstantSymbol { IsTyped: true })
                    {
                        HoldClass(definition, type, null);
                        continue;
                    }
                    // Such a class named as an object's typecast (TListEnum<T>(O)) or as the class of is and as (O is TListEnum<T>).
                    if (TemplateClassType(type, definition) && node is ExpressionSyntax heldTarget
                        && (heldTarget.Parent is InvocationExpressionSyntax { Arguments.Arguments: [var castFrom] } heldTypecast && heldTypecast.Expression == heldTarget
                                && compilation.GetType(castFrom.Expression) is { } castFromType && IsClassType(castFromType)
                            || heldTarget.Parent is BinaryExpressionSyntax heldTest && heldTest.Right == heldTarget
                                && heldTest.OperatorToken.Text.ToLowerInvariant() is "is" or "as"
                                && compilation.GetType(heldTest.Left) is { } testedType && IsClassType(testedType)))
                    {
                        HoldClass(definition, type, null);
                        continue;
                    }
                    // A held generic record template named as a type (TPair<K,V>.Create, TDuo<TTree<T>>.Create, Default(TPair<K,V>), SizeOf(TPair<K,V>)).
                    if (TemplateRecordType(type, definition) && node is ExpressionSyntax heldRecNamed
                        && (heldRecNamed.Parent is MemberAccessExpressionSyntax heldRecQual && heldRecQual.Expression == heldRecNamed
                                && compilation.GetSymbol(heldRecQual.Name) is RoutineSymbol or FieldSymbol { IsClassVar: true } or ConstantSymbol { IsTyped: true }
                            || IsDefaultCall(ContextOf(heldRecNamed) is ArgumentSyntax { Parent: var recDef } ? recDef?.FirstAncestorOrSelf<InvocationExpressionSyntax>() : null)
                            || TypeQueryArgument(heldRecNamed) == Intrinsic.SizeOf))
                    {
                        HoldRecord(definition, type, null);
                        continue;
                    }
                    // An open template generic interface named as the target of `as` (O as IGetter<T>) or an explicit typecast (IComparer<T>(nil)).
                    if (TemplateInterfaceValueType(type, definition) && node is ExpressionSyntax ifaceTarget
                        && (ifaceTarget.Parent is BinaryExpressionSyntax ifaceAs && ifaceAs.Right == ifaceTarget
                                && ifaceAs.SecondOperatorToken is null && ifaceAs.OperatorToken.Text.Equals("as", StringComparison.OrdinalIgnoreCase)
                            || ifaceTarget.Parent is InvocationExpressionSyntax { Arguments.Arguments: [var ifaceFrom] } ifaceCast && ifaceCast.Expression == ifaceTarget
                                && (compilation.GetConstantValue(ifaceFrom.Expression) is NilValue
                                    || compilation.GetType(ifaceFrom.Expression) is { } ifFromType && (IsClassType(ifFromType) || IsInterfaceType(ifFromType)))))
                    {
                        HoldInterface(definition, type);
                        continue;
                    }
                    // The type itself: a type query's argument, Default's, or a typecast's type, which the cast's value is checked as.
                    if (type.TypeKind != TypeKind.TypeParameter || node is not ExpressionSyntax named) return false;
                    if (TypeQueryArgument(named) is { } query)
                    {
                        if (query != Intrinsic.SizeOf) facts = true;
                        if (query == Intrinsic.TypeInfo) informed.Add(type.Name);
                        continue;
                    }
                    if (IsDefaultCall(ContextOf(named) is ArgumentSyntax { Parent: var defaultList } ? defaultList?.FirstAncestorOrSelf<InvocationExpressionSyntax>() : null))
                        continue;
                    if (named.Parent is InvocationExpressionSyntax cast && cast.Expression == named && ClassKind(type)) continue;
                    // T(Self) by a class operator of a generic record (Explicit to T), which the operator's check above takes, its value a
                    // call's result (TemplateValue, OwnOperatorCast).
                    if (ownRecord is not null && named.Parent is InvocationExpressionSyntax typecast && typecast.Expression == named && OwnOperatorCast(typecast)) continue;
                    // O is T and O as T of an object and a type parameter of the class constraint (TemplateClassTest).
                    if (TemplateClassTest(named, type))
                    {
                        tested.Add(type.Name);
                        if (type.BaseType is null) objects.Add(type.Name);
                        continue;
                    }
                    return false;
            }
            // A value: not a type's name, nor a routine's name that an invocation calls, whose call is the value, nor the name of a
            // field reached on the record's own place (Self.A, Dest.Item) or of a class variable on its own type (TDuo<T>.Last), whose
            // access is the value (Lowerer.RecordTemplates.cs).
            if (node is ExpressionSyntax expression && compilation.GetSymbol(node) is not TypeSymbol && !IsCallee(expression)
                && !(node.Parent is MemberAccessExpressionSyntax reached && reached.Name == node
                    && (IsRecordTemplateMember(reached) || IsRecordTemplateClassVar(reached) || IsClassTemplateMember(reached)))
                && compilation.GetType(expression) is { } valueType
                && (OfTypeParameters(valueType) || Open(valueType) && valueType != ownClass
                    && !(valueType is { TypeKind: TypeKind.ClassReference, ElementType: { } selfClassRef } && TypeRelations.Root(selfClassRef) == ownClass)))
            {
                // An anonymous dynamic/static array, pointer, or short string of closed types declared inside a generic type.
                if (ClosedAnonymousType(valueType)) continue;
                // A value of an enumeration or a set the record/class (or enclosing generic type) declares, one HNIR type at every instance.
                if (RecordNestedPlain(valueType) is { } valNestedOwner && EnclosesOrEquals(valNestedOwner, ownRecord ?? ownClass)) continue;
                // A field of another generic record's instance at the record's type parameters whose field is reached (Inner of Inner.V),
                // whose access is the value (Lowerer.RecordTemplates.cs' IsInnerRecordPlace).
                if (ownRecord is not null && IsInnerRecordPlace(expression) && ContextOf(expression) is MemberAccessExpressionSyntax innerReached
                    && WithoutParentheses(innerReached.Expression) == WithoutParentheses(expression) && compilation.GetSymbol(innerReached.Name) is FieldSymbol { IsClassVar: false })
                    continue;
                // Such a field as SizeOf's argument (SizeOf(Inner)): HNIR's SizeOf of the other record's struct at the record's type
                // parameters (Lowerer.Generics.cs' GenericIntrinsic; TO-DO-PAS "Native Pascal: Generic Records' Last Forms After the
                // Given Results").
                if (ownRecord is not null && IsInnerRecordPlace(expression) && TypeQueryArgument(expression) == Intrinsic.SizeOf) continue;
                // A value of a generic record's own type in its method (Lowerer.RecordTemplates.cs).
                if (OwnRecordOf(valueType) is { } valueRecord)
                {
                    if (valueRecord != ownRecord || !OwnRecordValue(valueRecord, expression, ref ownValues)) return false;
                    continue;
                }
                // A value of another instance of it, a place its signature declares (Lowerer.RecordTemplates.cs' OtherRecordValue).
                if (ownRecord is not null && OtherRecordOf(valueType) == ownRecord)
                {
                    if (!OtherRecordValue(expression)) return false;
                    ownValues = true;
                    continue;
                }
                // A place of a type parameter given to a value or const parameter of the record's own type of its method, converted by
                // its class operator Implicit (TakenConst(X) in a method of TConv<T>; Lowerer.RecordTemplates.cs' ImplicitArgument): the
                // operator a template too, its result a value of the record's own type held in a temporary of the statement.
                if (ownRecord is not null && ImplicitArgument(ownRecord, expression, valueType) is { } implicitOperator)
                {
                    if (!RecordMethodTaken(definition, implicitOperator, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                        return false;
                    ownValues = true;
                    continue;
                }
                // A value of another generic class's template's class at the template's type parameters (TemplateClassValue).
                if (TemplateClassType(valueType, definition))
                {
                    if (!TemplateClassValue(expression, valueType, definition)) return false;
                    HoldClass(definition, valueType, null);
                    continue;
                }
                // A value of a held generic record template (TDuo<TTree<T>>, TPair<TKey, TValue>, TDictionaryEntry<TKey, TValue>).
                if (TemplateRecordType(valueType, definition))
                {
                    if (!TemplateRecordValue(expression, valueType, definition)) return false;
                    HoldRecord(definition, valueType, null);
                    continue;
                }
                // A dynamic array of the class's own type or of a held template class/record/interface (HeldElement).
                if (HeldElement(valueType, definition) is { } heldElement)
                {
                    if (!TemplateMadeValue(WithoutParentheses(expression), ContextOf(expression), valueType, heldElement)) return false;
                    HeldType(valueType, definition);
                    continue;
                }
                // A value of an open template generic interface held in a template (IGetter<T>, IComparer<T>).
                if (TemplateInterfaceValueType(valueType, definition))
                {
                    if (!TemplateInterfaceValue(expression, valueType, definition)) return false;
                    HoldInterface(definition, valueType);
                    continue;
                }
                if (!TemplateValue(expression, valueType)) return false;
                // A method pointer's code taken (@K, TMethod(K)), or one made of a TMethod (TShow<T>(M), MethodTypecast), where its type
                // passes a const parameter of a type parameter in place where in memory: that type parameter's arguments those the
                // platform's rule passes as a method takes them (coded).
                if (TemplateProcedural(valueType) && IsMethodPointerType(valueType) && (TakesCode(expression) || MethodTypecast(WithoutParentheses(expression))))
                    foreach (var parameter in valueType.Signature!.Parameters)
                        if (InPlaceProceduralParameter(parameter) && parameter.Type is { TypeKind: TypeKind.TypeParameter } codedType) coded.Add(codedType.Name);
                // A plain generic procedural value given native code (@F := P, F := P; NativeCodeGiven): the type parameters native
                // code is given values of plain ones (NativeValued).
                if (TemplateProcedural(valueType) && NativeCodeGiven(WithoutParentheses(expression))) NativeValued(valueType, valued, made, coded);
                // A value of a type parameter that no parameter, local or Result holds (P(F()) and P(F) of a TFunc<T> and a TProc<T>):
                // of values too, its instances' arguments those its lowering takes (InstanceFits).
                if (valueType.TypeKind == TypeKind.TypeParameter && !ClassKind(valueType)) valued.Add(valueType.Name);
                // Reached as TObject's object (TemplateConstrained) where its constraint is class alone: a member reached on it, is or as.
                var context = ContextOf(expression);
                if (ClassKind(valueType) && valueType.BaseType is null && TemplateConstrained(WithoutParentheses(expression), context, valueType)
                    && (context is MemberAccessExpressionSyntax || context is BinaryExpressionSyntax compared && compared.OperatorToken.Text != "=" && compared.OperatorToken.Text != "<>"))
                    objects.Add(valueType.Name);
            }
        }
        // A generic record's method holding values of its own type: each Implicit operator of the record, which the lowering may call
        // to convert one, a template too (Lowerer.RecordTemplates.cs' ImplicitOperators).
        if (ownRecord is not null && ownValues)
            foreach (var implicitOperator in ImplicitOperators(ownRecord))
                if (!RecordMethodTaken(definition, implicitOperator, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded))
                    return false;
        return true;
    }

    /// <summary>
    /// A template's call of a generic routine with type arguments made of its own type parameters: each of its own type
    /// parameters of the class constraint (of class alone where baseless) given to one of the routine's in reached (objectParameters,
    /// testedParameters) goes into into, so that its instances' arguments are classes under TObject too (InstanceFits), or used
    /// (TemplateArgumentsOf). A routine whose check is under way is taken to have every one in reached, but the routine itself
    /// given its own type parameter in its place.
    /// </summary>
    void PassesClasses(RoutineSymbol definition, RoutineSymbol generic, RoutineSymbol instance, Dictionary<RoutineSymbol, HashSet<string>> reached,
        HashSet<string> into, bool baseless)
    {
        bool open = templatesChecked.Contains(generic);
        for (int i = 0; i < instance.TypeArguments.Count && i < generic.TypeParameters.Count; i++)
        {
            var argument = instance.TypeArguments[i];
            if (argument.TypeKind != TypeKind.TypeParameter || !ClassKind(argument) || baseless && argument.BaseType is not null) continue;
            var own = generic.TypeParameters[i].Name;
            bool passed = generic == definition
                ? !argument.Name.Equals(own, StringComparison.OrdinalIgnoreCase)
                : open || reached.TryGetValue(generic, out var theirs) && theirs.Contains(own);
            if (passed) into.Add(argument.Name);
        }
    }

    /// <summary>
    /// The symbol an expression names: its own, or, of a qualified name, its last name's (TU.Inner&lt;T&gt; of TU.Inner&lt;T&gt;(A),
    /// V.Get&lt;T&gt; without parentheses, TValue.From&lt;T&gt;, System.TypeInfo), which the binder gives the name alone (TO-DO-PAS
    /// "Native Pascal: Generic Routines Calling a Template by a Qualified Name With a Value, as Templates"); of an inherited call, its
    /// name's (inherited Create(AValue) in a generic class's constructor whose ancestor is made of its type parameters; TO-DO-PAS
    /// "Native Pascal: Generic Classes as Templates, Step 3: Interfaces").
    /// </summary>
    Symbol? NamedSymbol(ExpressionSyntax expression) =>
        compilation.GetSymbol(expression) ?? expression switch
        {
            MemberAccessExpressionSyntax member => compilation.GetSymbol(member.Name),
            InheritedExpressionSyntax { Name: { } inheritedName } => compilation.GetSymbol(inheritedName),
            _ => null,
        };

    /// <summary>Whether an expression names the routine an invocation calls (F of F(X), TUtil.F of TUtil.F(X), F of TUtil.F(X), inherited F of inherited F(X)).</summary>
    static bool IsCallee(ExpressionSyntax expression)
    {
        SyntaxNode node = expression;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Name == node
            || node.Parent is InheritedExpressionSyntax inherited && inherited.Name == node)
            node = node.Parent;
        return node.Parent is InvocationExpressionSyntax invocation && invocation.Expression == node;
    }

    /// <summary>
    /// Whether a routine's name in a body is its call: an invocation's callee, or a name called without parentheses, not @'s
    /// operand nor a value given where a procedural type is expected (an assignment's, a parameter's), whose thunks and
    /// delegate a template of its type parameters would need as templates too.
    /// </summary>
    bool CalledInTemplate(ExpressionSyntax expression)
    {
        if (IsCallee(expression)) return true;
        SyntaxNode node = expression;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Name == node
            || node.Parent is InheritedExpressionSyntax inherited && inherited.Name == node)
            node = node.Parent;
        var named = (ExpressionSyntax)node;
        var context = ContextOf(named);
        TypeSymbol? expected = context switch
        {
            AssignmentStatementSyntax assignment when WithoutParentheses(assignment.Value) == named => compilation.GetType(assignment.Target),
            ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation
                && NamedSymbol(invocation.Expression) is RoutineSymbol routine
                && invocation.Arguments.Arguments.ToList().IndexOf(argument) is >= 0 and var index && index < routine.Parameters.Count
                => routine.Parameters[index].Type,
            _ => null,
        };
        return context is not AddressOfExpressionSyntax && (expected is null || TypeRelations.Root(expected).TypeKind != TypeKind.Procedural)
            && (compilation.GetType(named) is not { } type || TypeRelations.Root(type).TypeKind != TypeKind.Procedural);
    }

    /// <summary>
    /// The type query whose argument an expression is (SizeOf, GetTypeKind, IsManagedType, HasWeakRef, TypeInfo), named by
    /// itself or by its unit (System.TypeInfo, whose symbol is its name's); null for another place.
    /// </summary>
    Intrinsic? TypeQueryArgument(ExpressionSyntax expression)
    {
        if (ContextOf(expression) is not ArgumentSyntax { Parent: var list } || list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { } call
            || call.Arguments.Arguments.Count != 1
            || NamedSymbol(call.Expression)
                is not RoutineSymbol { Intrinsic: var intrinsic })
            return null;
        return intrinsic is Intrinsic.SizeOf or Intrinsic.GetTypeKind or Intrinsic.IsManagedType or Intrinsic.HasWeakRef or Intrinsic.TypeInfo ? intrinsic : null;
    }

    /// <summary>
    /// Whether a value of a type made of a type parameter is one a template lowers: of a type parameter itself, a parameter,
    /// local or Result named, a template's call of that result or Default of it, or of one of the class constraint a typecast of
    /// an object to it; given to an assignment, to a parameter of its own type, to @, to an untyped parameter, to SizeOf or Exit,
    /// a place to Move or FillChar, and a call's made as a statement; of the class constraint to a class's parameter by value or const and to a typecast to a
    /// class; or such a value's address cast to a pointer type made of no type parameter. A value of a type parameter is given
    /// to a procedural value's call too, as an argument of its own type, and used through its constraints as TemplateConstrained
    /// allows; of the class constraint or an interface constraint to Assigned; of the class constraint made by O as T of an
    /// object (TemplateClassTest). A value of a generic procedural type's instance (TemplateProcedural) as TemplateProceduralValue
    /// allows; of a dynamic array, an open array or a pointer of a type parameter (MadeElement) as TemplateMadeValue allows, whose
    /// element (A[I], P^; TemplateElement) is a place of the type parameter as a parameter is, given an array constructor's
    /// elements too (MadeConstructor).
    /// </summary>
    bool TemplateValue(ExpressionSyntax expression, TypeSymbol type)
    {
        var value = WithoutParentheses(expression);
        var context = ContextOf(expression);
        if (TemplateProcedural(type)) return TemplateProceduralValue(value, context, type);
        // An array constructor given where a dynamic array or an open array of a type parameter is, whatever type the binder gives it.
        if (value is SetConstructorSyntax given && MadeConstructor(given)) return true;
        if (MadeElement(type) is not null) return TemplateMadeValue(value, context, type);
        if (type.TypeKind != TypeKind.TypeParameter)
            return value is AddressOfExpressionSyntax { Operand: var operand } && IsTemplatePlace(WithoutParentheses(operand))
                && context is ArgumentSyntax { Parent: var list } && list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } addressCast
                && compilation.GetSymbol(addressCast.Expression) is TypeSymbol pointer && !MadeOfTypeParameter(pointer, 0);
        bool classKind = ClassKind(type);
        // A template's procedural value called without parentheses where a value of the type parameter is wanted (Result := F,
        // Show<T>(F) and Exit(F) of a TFunc<T>; Binder.OpenTargetCalls): a call's result, kept as F()'s, not the place it names.
        var implicitType = compilation.GetImplicitCall(expression) ?? compilation.GetImplicitCall(value);
        bool implicitCall = implicitType is not null && TemplateProcedural(implicitType);
        bool place = implicitType is null && IsTemplatePlace(value);
        bool made = place || implicitCall || TemplateElement(value)
            || classKind && value is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast && compilation.GetSymbol(cast.Expression) == type
                && compilation.GetType(only.Expression) is { } from && IsClassType(from)
            // O as T of an object, of the class constraint (TemplateClassTest).
            || classKind && value is BinaryExpressionSyntax { SecondOperatorToken: null } asCast && asCast.OperatorToken.Text.Equals("as", StringComparison.OrdinalIgnoreCase)
                && TemplateClassTest(asCast.Right, type)
            || value is InvocationExpressionSyntax call && NamedSymbol(call.Expression) is RoutineSymbol { TypeArguments.Count: > 0 } instance
                && TemplateGenericOf(instance) is { } generic && IsTemplate(generic)
            // A template's call without parentheses (Blank<T>), which TemplateBody found called (CalledInTemplate).
            || value is not InvocationExpressionSyntax && NamedSymbol(value) is RoutineSymbol { TypeArguments.Count: > 0 } named
                && TemplateGenericOf(named) is { } namedGeneric && IsTemplate(namedGeneric)
            // A generic record's method's or class operator's result in a template of the record (First, A + K, T(Self); TO-DO-PAS "Native
            // Pascal: Generic Records' Generic Methods, Their Last Own-Type Forms and Their Other Kinds as Templates"), a call's, which
            // TemplateBody takes (RecordMethodCalled, RecordMethodTaken); a typecast's too (T(Self)), assigned or given to Exit as a call's
            // result (AssignTemplateValue), elsewhere in a temporary of the statement's (Lowerer.Names.cs' LowerExpression, TemplateMade).
            || OwnRecordResult(value)
            || TemplateRecordMethodResult(value)
            // A generic class's method's result in a template of the class (Get, Self.Get, an ancestor's or a held class's; TO-DO-PAS
            // "Native Pascal: Generic Classes as Templates, Step 3: Interfaces"), a call's, which TemplateBody takes (Lowerer.ClassTemplates.cs'
            // ClassMethodResult).
            || ClassMethodResult(value)
            // A template generic interface's method result or a generic interface method template's result (G.Get, C.Convert<T>).
            || InterfaceMethodResult(value)
            // Bare inherited in a generic virtual method template returning a type parameter.
            || value is InheritedExpressionSyntax && compilation.GetSymbol(value) is RoutineSymbol { TypeParameters.Count: > 0 } inhMethod && IsTemplate(OriginalOf(inhMethod))
            // A call of a template's procedural value with parentheses (F() of a TFunc<T>; TemplateProcedural), its result a value of
            // the type parameter, which the lowering keeps as a template's call's (IsCallResult, TemplateMade); of a pointer cast to one
            // too (TPick<T>(Code)(A, B); NativeTypecast).
            || value is InvocationExpressionSyntax procedural
                && (IsTemplatePlace(WithoutParentheses(procedural.Expression)) || NativeTypecast(WithoutParentheses(procedural.Expression)))
                && compilation.GetType(procedural.Expression) is { } proceduralType && TemplateProcedural(proceduralType)
            || IsDefaultCall(value as InvocationExpressionSyntax);
        if (!made) return false;
        // An operand of a generic record's class operator taking it as a value of its type (D * X of a Multiply(const A: TDuo<T>;
        // const K: T)), in a template of the record's method (Lowerer.RecordTemplates.cs' OwnOperatorOperand).
        var operatorNode = context is ArgumentSyntax { Parent: var operands } ? operands?.FirstAncestorOrSelf<InvocationExpressionSyntax>() : context;
        if (operatorNode is not null && OperatorOf(operatorNode) is RoutineSymbol operatorUsed && RecordTemplateOwner(OriginalOf(operatorUsed)) is { } operatorRecord
            && OwnOperatorOperand(operatorRecord, operatorNode, value, type))
            return true;
        // Used through its constraints: compared, tested, cast, a member reached on it (TemplateConstrained).
        if (TemplateConstrained(value, context, type)) return true;
        switch (context)
        {
            case AssignmentStatementSyntax assignment:
                return WithoutParentheses(assignment.Target) == value
                    ? SameTypeOrParam(compilation.GetType(assignment.Value), type)
                        || compilation.GetConstantValue(assignment.Value) is NilValue && (classKind || type.Interfaces.Count > 0)
                        || compilation.GetImplicitCall(assignment.Value) is { } implicitAssign && TemplateProcedural(implicitAssign)
                    : SameTypeOrParam(compilation.GetType(assignment.Target), type)
                        || classKind && compilation.GetType(assignment.Target) is { } targetType && IsClassType(targetType) && !Open(targetType);
            case InlineVarStatementSyntax inlineVar:
                return inlineVar.Value is { } inlineInit && WithoutParentheses(inlineInit) == value
                    && compilation.GetSymbol(inlineVar.Names[0]) is VariableSymbol { Type: { } inlineVarType }
                    && (SameTypeOrParam(inlineVarType, type) || classKind && IsClassType(inlineVarType) && !Open(inlineVarType));
            case InlineConstStatementSyntax inlineConst:
                return WithoutParentheses(inlineConst.Value) == value
                    && InlineConstantLocal(compilation.GetSymbol(inlineConst)) is { Type: { } inlineConstType }
                    && (SameTypeOrParam(inlineConstType, type) || classKind && IsClassType(inlineConstType) && !Open(inlineConstType));
            // A template's call made as a statement, its result a discarded one (Lowerer.DiscardedResults.cs' DropOrKeep).
            case ExpressionStatementSyntax:
                return !IsTemplatePlace(value);
            case AddressOfExpressionSyntax:
                return place || TemplateElement(value);
            // An element of an array constructor (in its list of elements) given where a dynamic array or an open array of the type parameter is.
            case { Parent: SetConstructorSyntax constructor } when context is not ExpressionSyntax:
                return MadeConstructor(constructor);
            case ArgumentSyntax { Parent: var list } when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().FindIndex(argument => argument.Expression == expression);
                switch (NamedSymbol(invocation.Expression))
                {
                    case TypeSymbol target:
                        return classKind && invocation.Arguments.Arguments.Count == 1 && IsClassType(target);
                    case RoutineSymbol { Intrinsic: Intrinsic.None } routine:
                        if (index < 0 || index >= routine.Parameters.Count) return false;
                        var parameter = routine.Parameters[index];
                        // An untyped parameter's argument: the place's address.
                        if (parameter.Type is null) return place || TemplateElement(value);
                        return SameTypeOrParam(parameter.Type, type) || classKind && IsClassType(parameter.Type) && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const
                            || parameter.Type is { } openParam && TypeRelations.Root(openParam).TypeKind == TypeKind.OpenArray && SameTypeOrParam(MadeElement(openParam), type)
                                && (parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) || place || TemplateElement(value));
                    case RoutineSymbol { Intrinsic: Intrinsic.SizeOf or Intrinsic.Exit }:
                        return true;
                    // Assigned of a value of the class constraint, or of an interface constraint's: whether it is nil.
                    case RoutineSymbol { Intrinsic: Intrinsic.Assigned }:
                        return classKind || type.Interfaces.Count > 0;
                    // Move's source and target, FillChar's target: the place's address.
                    case RoutineSymbol { Intrinsic: Intrinsic.Move } when index is 0 or 1:
                    case RoutineSymbol { Intrinsic: Intrinsic.FillChar } when index == 0:
                        return place || TemplateElement(value);
                }
                // A procedural value's call (Cmp(A, B)): an argument of its parameter's own type, a template's procedural value's.
                return NamedSymbol(invocation.Expression) is not TypeSymbol && NamedSymbol(invocation.Expression) is not RoutineSymbol
                    && ProceduralSignature(invocation.Expression) is { } signature && index >= 0 && index < signature.Parameters.Count
                    && SameTypeOrParam(signature.Parameters[index].Type, type) && compilation.GetType(invocation.Expression) is { } called && TemplateProcedural(called);
            default:
                return false;
        }
    }

    static bool SameTypeOrParam(TypeSymbol? left, TypeSymbol? right) =>
        left == right || left is { TypeKind: TypeKind.TypeParameter } && right is { TypeKind: TypeKind.TypeParameter }
            && left.Name.Equals(right.Name, StringComparison.OrdinalIgnoreCase);

    bool TemplateInlineType(TypeSymbol type, RoutineSymbol definition, ref bool ownValues, HashSet<string> valued, HashSet<string> made)
    {
        var ownClass = ClassTemplateOwner(definition);
        if (HeldType(type, definition)) return true;
        if (ownClass is not null && HoldsOwnClass(type, ownClass)) return false;
        if (RecordNestedPlain(type) is { } declaring && EnclosesOrEquals(declaring, RecordTemplateOwner(definition) ?? ownClass)) return true;
        if (ClosedAnonymousType(type)) return true;
        if (!Open(type) && !OfTypeParameters(type) || type == ownClass || TemplateProcedural(type)) return true;
        if (TemplateInterfaceValueType(type, definition))
        {
            HoldInterface(definition, type);
            return true;
        }
        if (OwnValueRecord(definition, type) is not null)
        {
            ownValues = true;
            return true;
        }
        if (MadeElement(type) is { } element)
        {
            if (!ClassKind(element)) valued.Add(element.Name);
            return true;
        }
        if (type.TypeKind != TypeKind.TypeParameter) return false;
        if (!ClassKind(type)) valued.Add(type.Name);
        return true;
    }

    /// <summary>
    /// The type parameter a type is a dynamic array, an open array or a pointer of, itself (TArray&lt;T&gt;, array of T, ^T; TO-DO-PAS
    /// "Native Pascal: Values of Types Made of a Type Parameter in Generic Routines as Templates"): a type a template's values may
    /// have, HNIR's T[], T* and an open array's T* and High, which the platform's pass closes; null for any other type, an array
    /// of const and a type made of such a type (TArray&lt;TArray&lt;T&gt;&gt;) among them.
    /// </summary>
    static TypeSymbol? MadeElement(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        return root.TypeKind is TypeKind.DynamicArray or TypeKind.OpenArray or TypeKind.Pointer && root.ElementType is { TypeKind: TypeKind.TypeParameter } element
            ? element : null;
    }

    /// <summary>
    /// Whether an expression is an element of a dynamic array or an open array of a type parameter (A[I], one index), or a
    /// pointer's target (P^), the array or the pointer a parameter, a local or Result named: a place of the type parameter, which
    /// the template takes as it takes such a parameter.
    /// </summary>
    bool TemplateElement(ExpressionSyntax value)
    {
        var (holder, kinds) = value switch
        {
            IndexExpressionSyntax { Indexes.Count: 1 } index => (WithoutParentheses(index.Expression), new[] { TypeKind.DynamicArray, TypeKind.OpenArray }),
            DereferenceExpressionSyntax dereference => (WithoutParentheses(dereference.Expression), new[] { TypeKind.Pointer }),
            _ => (null, []),
        };
        return holder is not null && IsTemplatePlace(holder) && compilation.GetType(holder) is { } type && MadeElement(type) is not null
            && kinds.Contains(TypeRelations.Root(type).TypeKind);
    }

    /// <summary>
    /// Whether a value of a dynamic array, an open array or a pointer of a type parameter (MadeElement) is one a template lowers:
    /// a parameter, local or Result named; of a dynamic array, a template's call's result, Copy of one, two joined by + and an
    /// array constructor given where one is (MadeConstructor); of a pointer, a template's place's or element's address (typed
    /// under {$T+}). Assigned (not an open array); indexed (an array) or dereferenced (a pointer), its element a place of the type
    /// parameter (TemplateElement); gone over by for-in (an array); compared with nil (not an open array); joined by + to
    /// another dynamic array of its element; given to Length, High and Low (an array), to SetLength (a dynamic array's place), to
    /// Copy (a dynamic array), to Assigned and Exit (not an open array), to a routine's parameter of the same kind and element (a
    /// dynamic array to an open array's too), a pointer to a parameter of Pointer and to a typecast to a pointer type of no type
    /// parameter. Its elements are a type parameter's, which the lowering's decisions by the element's type take as a plain
    /// type's: so its instances' arguments are plain (madeParameters). A dynamic array of a class a generic class's template holds,
    /// its own among them, is taken so too, its element given as held (Lowerer.ClassTemplates.cs' HeldElement), an object at every
    /// instance.
    /// </summary>
    bool TemplateMadeValue(ExpressionSyntax value, SyntaxNode? context, TypeSymbol type, TypeSymbol? held = null)
    {
        var kind = TypeRelations.Root(type).TypeKind;
        var element = MadeElement(type) ?? held;
        TypeSymbol? ElementOf(TypeSymbol other) => MadeElement(other) ?? (held is not null ? TypeRelations.Root(other).ElementType : null);
        bool array = kind is TypeKind.DynamicArray or TypeKind.OpenArray;
        bool place = IsTemplatePlace(value);
        bool made = place
            || kind == TypeKind.Pointer && value is AddressOfExpressionSyntax { Operand: var operand }
                && (IsTemplatePlace(WithoutParentheses(operand)) || TemplateElement(WithoutParentheses(operand)))
            || kind == TypeKind.OpenArray && value is InvocationExpressionSyntax { Arguments.Arguments.Count: 2 } slice
                && NamedSymbol(slice.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Slice }
            || kind == TypeKind.DynamicArray && (TemplateCallResult(value) || value is SetConstructorSyntax constructor && MadeConstructor(constructor)
                || value is InvocationExpressionSyntax { Arguments.Arguments.Count: >= 1 } copy && NamedSymbol(copy.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Copy }
                || value is BinaryExpressionSyntax { SecondOperatorToken: null } joined && joined.OperatorToken.Text == "+");
        if (!made) return false;
        switch (context)
        {
            case AssignmentStatementSyntax:
                return kind != TypeKind.OpenArray;
            case InlineVarStatementSyntax inlineVar:
                return kind != TypeKind.OpenArray && inlineVar.Value is { } inlineInit && WithoutParentheses(inlineInit) == value;
            case InlineConstStatementSyntax inlineConst:
                return kind != TypeKind.OpenArray && WithoutParentheses(inlineConst.Value) == value;
            case IndexExpressionSyntax indexed when WithoutParentheses(indexed.Expression) == value:
                return place && array && indexed.Indexes.Count == 1;
            case DereferenceExpressionSyntax:
                return place && kind == TypeKind.Pointer;
            case ForInStatementSyntax forIn when WithoutParentheses(forIn.Collection) == value:
                return array;
            case BinaryExpressionSyntax { SecondOperatorToken: null } binary:
                var other = WithoutParentheses(binary.Left) == value ? binary.Right : binary.Left;
                return binary.OperatorToken.Text switch
                {
                    "=" or "<>" => kind != TypeKind.OpenArray && compilation.GetConstantValue(other) is NilValue,
                    "+" => kind == TypeKind.DynamicArray && compilation.GetType(other) is { } otherType && ElementOf(otherType) == element
                        && TypeRelations.Root(otherType).TypeKind == TypeKind.DynamicArray,
                    _ => false,
                };
            case ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().IndexOf(argument);
                switch (NamedSymbol(invocation.Expression))
                {
                    case TypeSymbol target:
                        return kind == TypeKind.Pointer && invocation.Arguments.Arguments.Count == 1 && TypeRelations.Root(target).TypeKind == TypeKind.Pointer
                            && !MadeOfTypeParameter(target, 0);
                    case RoutineSymbol { Intrinsic: Intrinsic.Length or Intrinsic.High or Intrinsic.Low }:
                        return array;
                    case RoutineSymbol { Intrinsic: Intrinsic.SizeOf } when kind == TypeKind.OpenArray:
                        return place;
                    case RoutineSymbol { Intrinsic: Intrinsic.Slice } when index == 0 && kind == TypeKind.OpenArray:
                        return place && invocation.Arguments.Arguments.Count == 2;
                    case RoutineSymbol { Intrinsic: Intrinsic.SetLength } when index == 0:
                        return place && kind == TypeKind.DynamicArray && invocation.Arguments.Arguments.Count == 2;
                    case RoutineSymbol { Intrinsic: Intrinsic.Copy } when index == 0:
                        return kind == TypeKind.DynamicArray;
                    case RoutineSymbol { Intrinsic: Intrinsic.Assigned or Intrinsic.Exit }:
                        return kind != TypeKind.OpenArray;
                    case RoutineSymbol { Intrinsic: Intrinsic.None } routine when index >= 0 && index < routine.Parameters.Count:
                        if (routine.Parameters[index].Type is not { } parameterType) return false;
                        var parameterRoot = TypeRelations.Root(parameterType);
                        if (kind == TypeKind.Pointer && parameterRoot.TypeKind == TypeKind.Pointer && parameterRoot.ElementType is null) return true;
                        return SameTypeOrParam(ElementOf(parameterType), element)
                            && (parameterRoot.TypeKind == kind || parameterRoot.TypeKind == TypeKind.OpenArray && kind == TypeKind.DynamicArray);
                }
                return false;
            default:
                return false;
        }
    }

    /// <summary>Whether a value is a template's call's result, with parentheses or without (Blank&lt;T&gt;).</summary>
    bool TemplateCallResult(ExpressionSyntax value) =>
        (value is InvocationExpressionSyntax call ? NamedSymbol(call.Expression) : NamedSymbol(value)) is RoutineSymbol { TypeArguments.Count: > 0 } instance
        && TemplateGenericOf(instance) is { } generic && IsTemplate(generic);

    /// <summary>
    /// Whether an array constructor ([A, B], no range) is given where a dynamic array or an open array of a type parameter is
    /// expected (an assignment's target, a routine's parameter), a new array of the type parameter's values.
    /// </summary>
    bool MadeConstructor(SetConstructorSyntax constructor)
    {
        if (constructor.Elements.Any(item => item is RangeExpressionSyntax)) return false;
        TypeSymbol? expected = ContextOf(constructor) switch
        {
            AssignmentStatementSyntax assignment when WithoutParentheses(assignment.Value) == constructor => compilation.GetType(assignment.Target),
            ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation
                && NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.None } routine
                && invocation.Arguments.Arguments.ToList().IndexOf(argument) is >= 0 and var index && index < routine.Parameters.Count
                => routine.Parameters[index].Type,
            _ => null,
        };
        return expected is not null && MadeElement(expected) is not null && TypeRelations.Root(expected).TypeKind is TypeKind.DynamicArray or TypeKind.OpenArray;
    }

    /// <summary>
    /// Whether a value of a generic procedural type's instance (TemplateProcedural) is one a template lowers: a parameter, local
    /// or Result named, assigned to a place of its own type, given to a parameter of its own type, to Assigned or to Exit, compared
    /// with nil or with another of its type after @, its @ given as a pointer (GivenAsPointer) and a method pointer's TMethod(K)
    /// taken; its call is the procedural value's (TemplateValue), a template's routine named as one is TemplateBody's
    /// (ProceduralTemplate). Its delegate is the same at every instance but for its type parameters, which the pass closes, as it
    /// resolves the flag of its const parameters of them (InPlaceProceduralParameter), its code too (TO-DO "Generics: A Delegate's
    /// Code in a Template Whose In-Place Parameter Is of a Type Parameter"): a plain procedural value's @ gives back the routine's
    /// address recorded for that code, an adapter's too (Lowerer.Procedural.cs' PlainCode), and a method pointer's arguments
    /// where its code is taken are those the rule passes as a method takes them (TemplateBody's coded, RuleAgrees), whose values
    /// hold no adapter (Lowerer.MethodPointers.cs' AdaptedMethod; TO-DO-PAS "Native Pascal: Template Routines With a const T
    /// Parameter as Procedural Values, and Their Code in Templates").
    /// </summary>
    bool TemplateProceduralValue(ExpressionSyntax value, SyntaxNode? context, TypeSymbol type)
    {
        if (NamedSymbol(value) is RoutineSymbol { TypeArguments.Count: > 0 } named && GenericOf(named) is { } generic && IsTemplate(generic))
            return ProceduralTemplate(value, generic);
        // TShow<T>(M) of a TMethod (MethodTypecast): a method pointer made of its code and object, called, assigned to a place of its
        // type or given to a parameter of it, to Assigned or to Exit; TPick<T>(Code) of a pointer (NativeTypecast) likewise, a delegate
        // of the native code (Lowerer.NativeDelegates.cs' TemplateNativeDelegate).
        if (MethodTypecast(value) || NativeTypecast(value))
            return context switch
            {
                InvocationExpressionSyntax called => WithoutParentheses(called.Expression) == value,
                AssignmentStatementSyntax assignment => compilation.GetType(assignment.Target) == type,
                ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation => NamedSymbol(invocation.Expression) switch
                {
                    RoutineSymbol { Intrinsic: Intrinsic.None } routine => invocation.Arguments.Arguments.ToList().IndexOf(argument) is >= 0 and var index
                        && index < routine.Parameters.Count && routine.Parameters[index].Type == type,
                    RoutineSymbol { Intrinsic: Intrinsic.Assigned or Intrinsic.Exit } => true,
                    _ => false,
                },
                _ => false,
            };
        if (!IsTemplatePlace(value)) return false;
        switch (context)
        {
            case AssignmentStatementSyntax assignment:
                // F := P of an untyped pointer: F given the delegate of the native code P points to (Lowerer.Expressions.cs' LowerTo,
                // Lowerer.NativeDelegates.cs' TemplateNativeDelegate), of a type whose adapter is a template (NativeCastFits).
                if (NativeCodeGiven(value)) return NativeCastFits(type);
                return compilation.GetType(assignment.Target) == type;
            case ArgumentSyntax { Parent: var list } when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().FindIndex(argument => WithoutParentheses(argument.Expression) == value);
                return NamedSymbol(invocation.Expression) switch
                {
                    RoutineSymbol { Intrinsic: Intrinsic.None } routine => index >= 0 && index < routine.Parameters.Count && routine.Parameters[index].Type == type,
                    RoutineSymbol { Intrinsic: Intrinsic.Assigned or Intrinsic.Exit } => true,
                    // TMethod(K) of a method pointer: its code and object (Lowerer.MethodPointers.cs' MethodPointerTypecast), as dcc64
                    // 37.0 gives them.
                    TypeSymbol record => IsMethodPointerType(type) && invocation.Arguments.Arguments.Count == 1 && TypeRelations.Root(record) == TypeRelations.Root(MethodRecord),
                    _ => false,
                };
            // @P = nil, nil <> @P and @P = @Q of a plain procedural value or a method pointer (not a reference to a routine, whose @F
            // is its variable's address), as dcc64 37.0 compares them (Lowerer.Procedural.cs' ProceduralComparison): beside nil,
            // whether it holds a routine; beside another place of its type, their code (PlainCodeComparison, CodeComparison).
            case AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address when address.Operand is not ParenthesizedExpressionSyntax
                && !IsReferenceType(type) && ContextOf(address) is BinaryExpressionSyntax { SecondOperatorToken: null } compared && compared.OperatorToken.Text is "=" or "<>":
                var other = WithoutParentheses(WithoutParentheses(compared.Left) == address ? compared.Right : compared.Left);
                return compilation.GetConstantValue(other) is NilValue
                    || other is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken, Operand: var otherOperand } && otherOperand is not ParenthesizedExpressionSyntax
                        && IsTemplatePlace(otherOperand) && compilation.GetType(otherOperand) == type
                    // A pointer of a type made of no type parameter (@S = M.Code, P <> @S): the code compared with it, as dcc64 37.0
                    // compares them (Lowerer.MethodPointers.cs' CodeComparison, Lowerer.Procedural.cs' PlainCodeComparison; TO-DO-PAS
                    // "Native Pascal: A Pointer Cast to a Generic Procedural Type and a Method's Code Compared, in Templates").
                    || other is not AddressOfExpressionSyntax && compilation.GetType(other) is { } pointer && TypeRelations.Root(pointer).TypeKind == TypeKind.Pointer
                        && !MadeOfTypeParameter(pointer, 0);
            // @F := P of a plain procedural value: F given the delegate of the native code P points to (Lowerer.NativeDelegates.cs'
            // AssignRoutineAddress, TemplateNativeDelegate), of a type whose adapter is a template (NativeCastFits).
            case AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address when address.Operand is not ParenthesizedExpressionSyntax
                && NativeCodeGiven(value):
                return NativeCastFits(type);
            // @P given where a pointer is (assigned, typecast, a routine's parameter): a plain procedural value's code, the routine's
            // address (Lowerer.Procedural.cs' PlainCode), a method pointer's code, as dcc64 37.0 gives them.
            case AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address when address.Operand is not ParenthesizedExpressionSyntax
                && !IsReferenceType(type):
                return GivenAsPointer(address);
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a value is a TMethod typecast to a method pointer type of a generic procedural type's instance a template lowers
    /// (TShow&lt;T&gt;(M); TemplateProcedural; TO-DO-PAS "Native Pascal: A Template Method's Code, a Pointer Cast to a Generic Procedural
    /// Type and a TMethod's Method Pointer in Templates"): a delegate of its code and object (Lowerer.MethodPointers.cs'
    /// DelegateOfMethod, HNIR's DelegateOf of the type whose const parameters of its type parameters are flagged, which the
    /// verifier takes in a template since 8592c16f), the code a method's of Native Pascal's own passing, as a template's method's
    /// code is where the rule passes its arguments as a method takes them (TemplateBody's coded, RuleAgrees).
    /// </summary>
    bool MethodTypecast(ExpressionSyntax value) =>
        value is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast && NamedSymbol(cast.Expression) is TypeSymbol target
        && IsMethodPointerType(target) && TemplateProcedural(target)
        && compilation.GetType(only.Expression) is { } from && TypeRelations.Root(from) == TypeRelations.Root(MethodRecord);

    /// <summary>
    /// Whether a value is a pointer cast to a plain generic procedural type of a template's type parameters (TPick&lt;T&gt;(Code), as
    /// Lowerer.Names.cs' typecast takes it; TO-DO-PAS "Native Pascal: A Pointer Cast to a Generic Procedural Type and a Method's Code
    /// Compared, in Templates"), whose adapter is a template (Lowerer.NativeDelegates.cs' NativeCastFits, TemplateNativeDelegate).
    /// </summary>
    bool NativeTypecast(ExpressionSyntax value) =>
        value is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast && NamedSymbol(cast.Expression) is TypeSymbol target
        && IsPlainProcedural(target) && TemplateProcedural(target) && compilation.GetType(only.Expression) is { } from
        && TypeRelations.Root(from).TypeKind == TypeKind.Pointer && NativeCastFits(target);

    /// <summary>
    /// Whether a template's place of a plain procedural type is given the code a pointer points to: @F := P (Lowerer.NativeDelegates.cs'
    /// AssignRoutineAddress), or F := P of an untyped pointer (Lowerer.Expressions.cs' LowerTo), a delegate of the native code.
    /// </summary>
    bool NativeCodeGiven(ExpressionSyntax place)
    {
        if (!IsPlainProcedural(compilation.GetType(place))) return false;
        if (ContextOf(place) is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address && address.Operand is not ParenthesizedExpressionSyntax)
            return ContextOf(address) is AssignmentStatementSyntax target && WithoutParentheses(target.Target) == address;
        return ContextOf(place) is AssignmentStatementSyntax assignment && WithoutParentheses(assignment.Target) == place
            && compilation.GetType(assignment.Value) is { } untyped && TypeRelations.Root(untyped) is { TypeKind: TypeKind.Pointer, ElementType: null };
    }

    /// <summary>
    /// The type parameters of a plain generic procedural type that native code is given values of or returns, where a template gives it
    /// native code (NativeTypecast, NativeCodeGiven; Lowerer.NativeDelegates.cs' NativeTypeParameters): of values (valued), plain (made),
    /// so that their arguments are those whose values the adapter template passes as their bits or their address, as the closed adapter
    /// passes them, and passed by the platform's rule as Native Pascal's own routines take them (coded, RuleAgrees), so that the routine's
    /// own const parameters of them are as its instance's were, every program's output as it was (InstanceFits); any other instance, a
    /// record of 8 bytes' and a set of 64 elements' among them (the Language Reference's section 16, items 311 and 343), is the frontend's.
    /// </summary>
    void NativeValued(TypeSymbol procedural, HashSet<string> valued, HashSet<string> made, HashSet<string> coded)
    {
        if (TypeRelations.Root(procedural).Signature is not { } signature || NativeTypeParameters(signature) is not { } names) return;
        foreach (var name in names)
        {
            valued.Add(name);
            made.Add(name);
            coded.Add(name);
        }
    }

    /// <summary>
    /// Whether a template's procedural value has its code taken (TemplateBody's coded): its @ but beside nil, and TMethod of it.
    /// </summary>
    bool TakesCode(ExpressionSyntax expression)
    {
        switch (ContextOf(expression))
        {
            case AddressOfExpressionSyntax address:
                return !(ContextOf(address) is BinaryExpressionSyntax compared
                    && compilation.GetConstantValue(WithoutParentheses(WithoutParentheses(compared.Left) == address ? compared.Right : compared.Left)) is NilValue);
            case ArgumentSyntax { Parent: var list } when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                return NamedSymbol(invocation.Expression) is TypeSymbol record && TypeRelations.Root(record) == TypeRelations.Root(MethodRecord);
            default:
                return false;
        }
    }

    /// <summary>
    /// A template's call or procedural value of a generic routine with type arguments made of its own type parameters: each of its
    /// own type parameters given to one of the routine's whose method pointers' values it makes or whose code it takes
    /// (codedParameters) goes into coded, so that its instances' arguments are those too (InstanceFits, RuleAgrees).
    /// </summary>
    void PassesCoded(RoutineSymbol generic, RoutineSymbol instance, HashSet<string> coded)
    {
        if (!codedParameters.TryGetValue(generic, out var theirs) || theirs.Count == 0) return;
        for (int i = 0; i < instance.TypeArguments.Count && i < generic.TypeParameters.Count; i++)
            if (theirs.Contains(generic.TypeParameters[i].Name) && instance.TypeArguments[i] is { TypeKind: TypeKind.TypeParameter } argument) coded.Add(argument.Name);
    }

    /// <summary>
    /// Whether the platform's rule passes a const parameter of a type argument as Native Pascal's methods take it, Delphi's own
    /// convention (RuleInPlace on its layout and value hooks; ConstByReference), so that a method pointer of a generic procedural
    /// type's instance at it holds its method's delegate with no adapter (Lowerer.MethodPointers.cs' AdaptedMethod): not, by the
    /// rule today, a record, a static array or a set of 8 bytes holding no managed record, an empty record that is not managed, a
    /// Native Pascal interface, a method pointer, Real48 or a short string of another size than 1, 2, 4 or 8 bytes but string[255];
    /// a managed record and a record or a static array holding one, of any size, agree (the rule's structs with value hooks). A
    /// type parameter itself.
    /// </summary>
    bool RuleAgrees(TypeSymbol argument) =>
        argument.TypeKind == TypeKind.TypeParameter || Open(argument) && HeldArgument(argument, 0)
        || RuleInPlace(Lower(argument, null)) == ConstByReference(argument, systemConvention: false);

    /// <summary>
    /// Whether an expression is given where a pointer type made of no type parameter is expected: an assignment's value, a
    /// typecast's one argument, a routine's parameter's by value or const.
    /// </summary>
    bool GivenAsPointer(ExpressionSyntax given)
    {
        TypeSymbol? expected = ContextOf(given) switch
        {
            AssignmentStatementSyntax assignment when WithoutParentheses(assignment.Value) == given => compilation.GetType(assignment.Target),
            ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation => NamedSymbol(invocation.Expression) switch
            {
                TypeSymbol cast when invocation.Arguments.Arguments.Count == 1 => cast,
                RoutineSymbol { Intrinsic: Intrinsic.None } routine when invocation.Arguments.Arguments.ToList().IndexOf(argument) is >= 0 and var index
                    && index < routine.Parameters.Count && routine.Parameters[index].Modifier is ParameterModifier.Value or ParameterModifier.Const
                    => routine.Parameters[index].Type,
                _ => null,
            },
            _ => null,
        };
        return expected is not null && TypeRelations.Root(expected).TypeKind == TypeKind.Pointer && !MadeOfTypeParameter(expected, 0);
    }

    /// <summary>
    /// Whether a value of a type parameter is used through its constraints as a template lowers it (TO-DO-PAS "Native Pascal:
    /// Comparisons, is, as and Constrained Calls in Generic Routines as Templates"; ConstraintClass). Of the class constraint: the
    /// object a field, a property or a method of a class is reached on (a method called, not named as a value, nor a constructor
    /// or a generic method), as dcc64 37.0 binds it to the constraint's member whatever the argument; an operand of = or &lt;&gt;
    /// beside nil or another value of its type, which dcc64 takes alone (not beside a TObject); the object of is and as with a
    /// class. Of an interface constraint (a type parameter of values, whose template's instances are classes', PlainArgument):
    /// the receiver of a method of its interfaces called, HNIR's ConstrainedCall, not a COM interface's, a dispinterface's or
    /// IInterface's own, which the lowering calls otherwise; an operand of = or &lt;&gt; beside nil.
    /// </summary>
    bool TemplateConstrained(ExpressionSyntax value, SyntaxNode? context, TypeSymbol type)
    {
        bool classKind = ClassKind(type);
        if ((!classKind && type.Interfaces.Count == 0) || !ConstraintsClosed(type)) return false;
        switch (context)
        {
            case MemberAccessExpressionSyntax member when WithoutParentheses(member.Expression) == value:
                return compilation.GetSymbol(member.Name) switch
                {
                    FieldSymbol { IsClassVar: false } or PropertySymbol => classKind,
                    RoutineSymbol { TypeArguments.Count: 0, TypeParameters.Count: 0 } routine when routine.RoutineKind != RoutineKind.Constructor && CalledInTemplate(member) =>
                        classKind ? ClassOwner(routine) is not null
                            : InterfaceOwner(routine) is { } owner && !IsComInterface(owner) && !TypeLayout.IsDispinterface(owner) && !TypeRelations.IsSystemIInterface(owner)
                                && !InPlaceReceiver(value),
                    _ => false,
                };
            case BinaryExpressionSyntax binary:
                var op = binary.OperatorToken.Text.ToLowerInvariant();
                if (op is "=" or "<>" && binary.SecondOperatorToken is null)
                {
                    var other = WithoutParentheses(binary.Left) == value ? binary.Right : binary.Left;
                    return compilation.GetConstantValue(other) is NilValue || classKind && compilation.GetType(other) == type;
                }
                return classKind && op is "is" or "as" && WithoutParentheses(binary.Left) == value
                    && (binary.SecondOperatorToken is null || op == "is" && binary.SecondOperatorToken.Text.Equals("not", StringComparison.OrdinalIgnoreCase))
                    && compilation.GetSymbol(binary.Right) is TypeSymbol tested && IsClassType(tested) && !MadeOfTypeParameter(tested, 0);
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a value of a type parameter is a const parameter of it passed in place where in memory (InPlaceKind), which HNIR's
    /// ConstrainedCall does not take as its receiver where the type parameter is not of the class constraint (the verifier's
    /// NCP0043: a struct's implementation takes its receiver by reference, which may write it): a routine calling a method of an
    /// interface constraint on such a parameter (V.Name of a const V: T, T: IBase) stays the frontend's at each instance.
    /// </summary>
    bool InPlaceReceiver(ExpressionSyntax value) =>
        WithoutParentheses(value) is IdentifierNameSyntax name && compilation.GetSymbol(name) is ParameterSymbol parameter && InPlaceKind(parameter);

    /// <summary>
    /// Whether a type parameter of the class constraint is named as the type of O is T or O as T, of an object O of a class
    /// (TemplateClassType: HNIR's TypeTest and Convert of the type parameter, which the pass makes the argument's class's).
    /// </summary>
    bool TemplateClassTest(ExpressionSyntax named, TypeSymbol type) =>
        ClassKind(type) && ConstraintsClosed(type) && named.Parent is BinaryExpressionSyntax binary && binary.Right == named
        && binary.OperatorToken.Text.ToLowerInvariant() is "is" or "as"
        && (binary.SecondOperatorToken is null || binary.OperatorToken.Text.Equals("is", StringComparison.OrdinalIgnoreCase) && binary.SecondOperatorToken.Text.Equals("not", StringComparison.OrdinalIgnoreCase))
        && compilation.GetType(binary.Left) is { } from && IsClassType(from);

    /// <summary>
    /// Whether a type parameter's class constraint and interface constraints are made of no type parameter: one that is (T:
    /// TBox&lt;T&gt;, T: IEq&lt;T&gt;) is a generic type's instance of the template's own type parameters, which item 2's parts 4
    /// and 5 lower, so that a template neither reaches its members nor tests objects against it.
    /// </summary>
    static bool ConstraintsClosed(TypeSymbol type) =>
        !(type.BaseType is { } constraint && MadeOfTypeParameter(constraint, 0)) && !type.Interfaces.Any(constraint => MadeOfTypeParameter(constraint, 0));

    /// <summary>
    /// In a template, the class a value of a type parameter of the class constraint is reached as where TemplateConstrained
    /// takes it (a member reached on it, is and as with a class): its constraint's class, TObject for class alone, as dcc64 37.0
    /// binds the body to it whatever the argument; null for any other type, and outside a template. The value is then HNIR's
    /// conversion to the class (ConstrainedObject), an upcast at every argument.
    /// </summary>
    TypeSymbol? ConstraintClass(TypeSymbol? type) =>
        template is not null && type is { TypeKind: TypeKind.TypeParameter } parameter && ClassKind(parameter)
            ? parameter.BaseType is { } baseClass && IsClassType(baseClass) ? baseClass : ObjectType : null;

    /// <summary>A template's value of a type parameter of the class constraint as an object of its constraint's class (ConstraintClass).</summary>
    Expr ConstrainedObject(ExpressionSyntax value, TypeSymbol constraint) =>
        new H.Convert(LowerExpression(value), Lower(constraint, value)) { Span = SpanOf(value) };

    /// <summary>
    /// In a template, the type parameter of the class constraint that O is T or O as T names (TemplateClassTest), as HNIR's
    /// type, which the platform's pass makes the argument's class: HNIR's TypeTest and Convert of it, false and a failed cast
    /// (EInvalidCast) where O is an object of another class, as the instance's is and as of the class; null for any other type,
    /// and outside a template.
    /// </summary>
    HType? TemplateClassType(ExpressionSyntax named) =>
        template is not null && SymbolOf(named) is TypeSymbol { TypeKind: TypeKind.TypeParameter } parameter && TemplateClassTest(named, parameter)
            ? Lower(parameter, named) : null;

    /// <summary>
    /// Whether a template's routine's instance named in a body other than as its call is a value a template lowers: given where
    /// a generic procedural type's instance is expected (ProceduralTarget) whose parameters it takes as the type's delegate does
    /// (ProceduralFits), so that its delegate is a MakeDelegate of the template into the type's, both flagged alike, which the
    /// pass resolves alike at each instance.
    /// </summary>
    bool ProceduralTemplate(ExpressionSyntax routineName, RoutineSymbol generic) =>
        !IsCallee(routineName) && ProceduralTarget(routineName) is { } target && ProceduralFits(generic, target);

    /// <summary>
    /// The procedural type a routine's name in a body is given as a value of, where it is a generic procedural type's instance
    /// (TemplateProcedural): an assignment's target's type, or a routine's parameter's; null for any other place.
    /// </summary>
    TypeSymbol? ProceduralTarget(ExpressionSyntax routineName)
    {
        SyntaxNode node = routineName;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Name == node) node = member;
        var named = (ExpressionSyntax)node;
        TypeSymbol? expected = ContextOf(named) switch
        {
            AssignmentStatementSyntax assignment when WithoutParentheses(assignment.Value) == named => compilation.GetType(assignment.Target),
            ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation
                && NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.None } routine
                && invocation.Arguments.Arguments.ToList().IndexOf(argument) is >= 0 and var index && index < routine.Parameters.Count
                => routine.Parameters[index].Type,
            _ => null,
        };
        return expected is not null && TemplateProcedural(expected) ? expected : null;
    }

    /// <summary>
    /// Whether a generic routine's delegate, of its template, is the delegate of a generic procedural type's instance: as many
    /// parameters, each passed alike (a const one of a type parameter of values in place where in memory where the type's is
    /// so, InPlaceKind and InPlaceProceduralParameter; var and out ones where the type's are; any other by value where the
    /// type's is), a static or a unit's routine, or a method on its object or class where the type is a method pointer's or a
    /// reference to a routine (TO-DO-PAS "Native Pascal: Template Routines With a const T Parameter as Procedural Values, and
    /// Their Code in Templates"), so that MakeDelegate takes the template's function into the type's delegate at every instance,
    /// a method's arguments those the platform's rule passes as Native Pascal's methods take them (namedMethods, RuleAgrees).
    /// </summary>
    bool ProceduralFits(RoutineSymbol generic, TypeSymbol target)
    {
        if (target.Signature is not { } signature || generic.Parameters.Count != signature.Parameters.Count) return false;
        if ((TakesObject(generic) || TakesClass(generic)) && !IsMethodPointerType(target) && !IsReferenceType(target)) return false;
        for (int i = 0; i < generic.Parameters.Count; i++)
        {
            var (own, theirs) = (generic.Parameters[i], signature.Parameters[i]);
            if (InPlaceKind(own) != InPlaceProceduralParameter(theirs)) return false;
            bool ownByRef = own.Modifier is ParameterModifier.Var or ParameterModifier.Out || IsRefParameter(own);
            bool theirByRef = theirs.Modifier is ParameterModifier.Var or ParameterModifier.Out || IsRefParameter(theirs);
            if (ownByRef != theirByRef || !InPlaceKind(own) && own.Modifier == ParameterModifier.Const && own.Type?.TypeKind != TypeKind.TypeParameter) return false;
        }
        return true;
    }

    /// <summary>Whether an invocation is Default of a type, Default(T).</summary>
    bool IsDefaultCall(InvocationExpressionSyntax? invocation) =>
        invocation is { Arguments.Arguments: [_] } && NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Default };

    /// <summary>
    /// Whether a template's call of a generic routine with type arguments made of its own type parameters gives each type
    /// parameter of values of the routine's (valuedParameters) one of its own type parameters itself, which goes into valued
    /// where it is not of the class constraint, so that its instances' arguments are the routine's (InstanceFits), never a type
    /// made of one (TArray&lt;T&gt;, whose values are counted). Each of its own given to one of the routine's in madeParameters
    /// goes into made, so that its instances' arguments are plain too; given to another of its own in its own call of itself,
    /// into selfPassed, which IsTemplate makes plain where the place's is. A routine whose check is under way is taken to have
    /// values of every type parameter, each of them in madeParameters, but the routine itself given its own type parameter in
    /// its place.
    /// </summary>
    bool PassesValued(RoutineSymbol definition, RoutineSymbol generic, RoutineSymbol instance, HashSet<string> valued, HashSet<string> made,
        List<(string Own, string Given)> selfPassed)
    {
        bool open = templatesChecked.Contains(generic);
        for (int i = 0; i < instance.TypeArguments.Count && i < generic.TypeParameters.Count; i++)
        {
            var argument = instance.TypeArguments[i];
            if (!MadeOfTypeParameter(argument, 0)) continue;
            var own = generic.TypeParameters[i].Name;
            bool takesValues = generic == definition
                ? argument.TypeKind != TypeKind.TypeParameter || !argument.Name.Equals(own, StringComparison.OrdinalIgnoreCase)
                : open || valuedParameters.TryGetValue(generic, out var theirs) && theirs.Contains(own)
                    || madeParameters.TryGetValue(generic, out var theirMade) && theirMade.Contains(own);
            if (!takesValues) continue;
            if (argument.TypeKind != TypeKind.TypeParameter) return false;
            if (!ClassKind(argument)) valued.Add(argument.Name);
            if (generic == definition) selfPassed.Add((own, argument.Name));
            else if (open || madeParameters.TryGetValue(generic, out var madeOfTheirs) && madeOfTheirs.Contains(own)) made.Add(argument.Name);
        }
        return true;
    }

    /// <summary>
    /// Whether a template's call of a generic routine with type arguments made of its own type parameters gives each type
    /// parameter whose information the routine asks (informedParameters) one of its own type parameters itself, which goes into
    /// informed, or a closed type, never a type made of one (TArray&lt;T&gt;, whose entry no call writes), and arguments whose
    /// information its instances take as the frontend's instance did (InformationFits). A routine whose check is under way is
    /// taken to ask every type parameter's information, but the routine itself given its own type parameter in its place.
    /// </summary>
    bool PassesInformed(RoutineSymbol definition, RoutineSymbol generic, RoutineSymbol instance, HashSet<string> informed)
    {
        bool open = templatesChecked.Contains(generic);
        var theirs = open ? null : informedParameters.GetValueOrDefault(generic);
        if (!open && theirs is not { Count: > 0 }) return true;
        bool asks = false;
        for (int i = 0; i < instance.TypeArguments.Count && i < generic.TypeParameters.Count; i++)
        {
            var argument = instance.TypeArguments[i];
            var own = generic.TypeParameters[i].Name;
            bool asked = generic == definition
                ? argument.TypeKind != TypeKind.TypeParameter || !argument.Name.Equals(own, StringComparison.OrdinalIgnoreCase)
                : open || theirs!.Contains(own);
            if (!asked) continue;
            asks = true;
            if (!MadeOfTypeParameter(argument, 0)) continue;
            if (argument.TypeKind != TypeKind.TypeParameter) return false;
            informed.Add(argument.Name);
        }
        return !asks || InformationFits(instance);
    }

    /// <summary>
    /// Whether an instance of a template that asks its type arguments' information takes each one's as the frontend's instance
    /// of it did (Lowerer.TypeInfo.cs' TypeInfoOf), through the entry of the argument the template is instantiated with: none of
    /// its arguments one of the anonymous subranges of integer constants, whose information at a later place among an instance's
    /// is a global of its own, named ':4' or ':6' (LaterConstantRange); not an instance the binder took as TArray&lt;X&gt;'s of
    /// an anonymous dynamic array or another generic type's (Binder.Made), whose argument X[] (TypeArgumentsOf) is not the
    /// array's own entry (TypeInfoGlobal).
    /// </summary>
    bool InformationFits(RoutineSymbol instance) =>
        !InstanceArgumentsOf(instance).Any(IsConstantRange)
        && !(compilation.SystemArrayInstances.Contains(instance) && instance.TypeArguments.Any(TypeRelations.IsStructuralArray))
        // A generic record's method's instance: its record's instance's arguments (Lowerer.RecordTemplates.cs).
        && !(instance.Container is TypeSymbol { TypeKind: TypeKind.Record } holder && compilation.SystemArrayInstances.Contains(holder)
            && holder.TypeArguments.Any(TypeRelations.IsStructuralArray));

    /// <summary>
    /// Whether an expression names a parameter, a local or Result of the routine whose body is checked, or, in a generic record's
    /// method, a field of the record by its name alone, Self's (Lowerer.RecordTemplates.cs' IsRecordTemplateField), or a class
    /// variable of the record of a type parameter (IsRecordTemplateClassVar).
    /// </summary>
    bool IsTemplatePlace(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax && compilation.GetSymbol(expression) is ParameterSymbol or VariableSymbol { VariableKind: VariableKind.Local or VariableKind.Result }
        || IsRecordTemplateField(expression) || IsRecordTemplateMember(expression) || IsRecordTemplateClassVar(expression)
        // A generic class's field named alone or on Self in its method (Lowerer.ClassTemplates.cs).
        || IsClassTemplateField(expression) || IsClassTemplateMember(expression)
        || NamedSymbol(expression) is ConstantSymbol { IsTyped: true } typedConst && IsTemplateTypeConstant(typedConst);

    /// <summary>What an expression is a part of, past its parentheses: the node around it.</summary>
    static SyntaxNode? ContextOf(ExpressionSyntax expression)
    {
        SyntaxNode? node = expression.Parent;
        while (node is ParenthesizedExpressionSyntax) node = node.Parent;
        return node;
    }

    /// <summary>
    /// The template a generic routine's instance is of, where its definition is one (IsTemplate) and its type arguments are
    /// those the template takes (InstanceFits); null for any other routine, a generic method's instance of a generic type's
    /// instance among them, and an instance of a template that does not take its arguments, which the frontend specializes.
    /// </summary>
    RoutineSymbol? TemplateDefinition(RoutineSymbol routine)
    {
        if (InterfaceOwner(routine) is not null)
        {
            if (routine.TypeArguments.Count > 0)
                return GenericOf(routine) is { } ifaceGeneric && IsGenericInterfaceMethodTemplate(ifaceGeneric) && GenericInterfaceInstanceFits(ifaceGeneric, routine)
                    ? OriginalOf(ifaceGeneric) : null;
            return InterfaceTemplateMethod(routine);
        }
        // Bare inherited inside a generic virtual method template calling the overridden template definition directly.
        if (template is not null && routine.TypeArguments.Count == 0 && routine.TypeParameters.Count > 0 && IsVirtualMethod(routine)
            && IsGenericVirtualTemplate(routine))
            return OriginalOf(routine);
        if (routine.TypeArguments.Count > 0 && RecordMethodHolder(routine) is null && ClassMethodHolder(routine) is null)
        {
            if (GenericOf(routine) is not { } generic) return null;
            if (IsVirtualMethod(generic))
                return IsGenericVirtualTemplate(generic) && GenericVirtualInstanceFits(generic, routine) ? generic : null;
            return IsTemplate(generic) && InstanceFits(generic, routine) ? generic : null;
        }
        // A generic record's method's instance, a generic one's too, or the definition's method called in a template of the record
        // (Lowerer.RecordTemplates.cs); a generic class's (Lowerer.ClassTemplates.cs).
        return RecordMethodTemplate(routine) ?? ClassMethodTemplate(routine);
    }

    /// <summary>
    /// Whether an instance's type arguments are those a template takes: each type parameter of values given a plain type
    /// (PlainArgument) or one of the counted and managed kinds its lowering takes (TemplateArgument), but a plain one where a
    /// dynamic array, an open array or a pointer of it holds values (madeParameters), and, where the template asks a type
    /// parameter's information (informedParameters), arguments whose information its instance takes as the frontend's instance
    /// did (InformationFits).
    /// </summary>
    bool InstanceFits(RoutineSymbol definition, RoutineSymbol instance)
    {
        if (informedParameters.TryGetValue(definition, out var informed) && informed.Count > 0 && !InformationFits(instance)) return false;
        // A generic class's method: the classes of other generic classes' templates its class's templates hold, each the template's
        // instance at the instance's arguments (Lowerer.ClassTemplates.cs' ClassUsesFit).
        if (!ClassUsesFit(definition, instance)) return false;
        if (!InterfaceUsesFit(definition, instance)) return false;
        if (!RecordUsesFit(definition, instance)) return false;
        // A generic record's method's: the record's type parameters and arguments first (Lowerer.RecordTemplates.cs).
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(instance);
        // A generic record's method holding values of the record's own type (ownValueTemplates): each argument the record's fields
        // hold of a type whose release runs no code, so that the record is one too, a plain struct to the template's lowering; with a
        // const parameter of it, passed by reference (ownConstTemplates), a record dcc64 37.0 passes as the caller's variable in the
        // method's convention (ConstByReference; Lowerer.RecordTemplates.cs' OwnConstByReference), not TDuo<Byte> nor an empty one.
        if (RecordTemplateOwner(definition) is { } owner && RecordMethodHolder(instance) is { } holder && !ReferenceEquals(holder, owner))
        {
            var ownerParams = AllTypeParametersOf(owner);
            // A record whose values may run code of their own takes them by its struct's value hooks at every instance whose struct is
            // the template's (Lowerer.RecordTemplates.cs' HookedOwnRecord).
            if (ownValueTemplates.Contains(definition) && !OwnValuesHooked(owner))
                for (int i = 0; i < ownerParams.Count && i < arguments.Count; i++)
                    if (arguments[i].TypeKind != TypeKind.TypeParameter && !Open(arguments[i]) && !QuietCounted(arguments[i], 0) && RecordHoldsParameter(owner, ownerParams[i]))
                        return false;
            if (ownConstTemplates.Contains(definition) && !AllTypeArgumentsOf(holder).Any(Open)
                && !ConstByReference(holder, SystemConvention(definition)))
                return false;
            // Its values of the record at other type parameters (TDuo<U>): at the instance's arguments, the template's struct of quiet
            // values (Lowerer.RecordTemplates.cs' OthersFit).
            if (otherRecordTypes.TryGetValue(definition, out var others) && !OthersFit(definition, instance, others)) return false;
        }
        // A type parameter of the class constraint alone whose values the template reaches as TObject's, or tests objects against
        // (objectParameters): a class under TObject, not C#'s, whose objects the frontend's instance reaches as the C# objects they are.
        if (objectParameters.TryGetValue(definition, out var objects) && objects.Count > 0)
            for (int i = 0; i < parameters.Count && i < arguments.Count; i++)
                if (objects.Contains(parameters[i].Name) && arguments[i].TypeKind != TypeKind.TypeParameter && !Open(arguments[i])
                    && !(IsClassType(arguments[i]) && TypeRelations.DescendsFrom(TypeRelations.Root(arguments[i]), TypeRelations.Root(ObjectType))))
                    return false;
        // A type parameter that a dynamic array's, an open array's or a pointer's values hold (madeParameters): a plain type.
        if (madeParameters.TryGetValue(definition, out var made) && made.Count > 0)
            for (int i = 0; i < parameters.Count && i < arguments.Count; i++)
                if (made.Contains(parameters[i].Name) && !PlainArgument(arguments[i]) && !(Open(arguments[i]) && HeldArgument(arguments[i], 0))) return false;
        // A type parameter whose method pointers' values the template makes or whose code it takes (codedParameters): a type the
        // platform's rule passes as Native Pascal's methods take it, whose method pointers hold no adapter.
        if (codedParameters.TryGetValue(definition, out var coded) && coded.Count > 0)
            for (int i = 0; i < parameters.Count && i < arguments.Count; i++)
                if (coded.Contains(parameters[i].Name) && !RuleAgrees(arguments[i])) return false;
        if (!valuedParameters.TryGetValue(definition, out var valued) || valued.Count == 0) return true;
        for (int i = 0; i < parameters.Count && i < arguments.Count; i++)
            if (valued.Contains(parameters[i].Name) && !TemplateArgument(definition, parameters[i], arguments[i])) return false;
        return true;
    }

    /// <summary>
    /// Whether a type argument is one a template's values of a type parameter take as its instance's function took them: a
    /// type parameter of the template that names it, which its own instances make plain; or a type of values that hold nothing
    /// the platform counts and no managed record (Uncounted), whose values the lowering of an instance copies as their bits,
    /// ends by nothing and neither borrows nor holds, as the template's lowering of a value of a type parameter does.
    /// </summary>
    bool PlainArgument(TypeSymbol argument) =>
        argument.TypeKind == TypeKind.TypeParameter || !MadeOfTypeParameter(argument, 0) && Uncounted(argument, 0) && !IsManaged(argument);

    /// <summary>
    /// Whether a template's type parameter of values takes an argument through the template (InstanceFits): a plain one
    /// (PlainArgument), or one of the counted and managed kinds whose values the template's lowering begins, ends, copies,
    /// assigns, holds and keeps as the frontend's instance did, through ValueHook under TypeFact (CountedArgument); a type
    /// parameter of an interface constraint, whose template values are reached through it (ConstrainedCall), plain ones alone.
    /// Where the template has a const parameter of it, not a record or a static array of such values that the platform's rule
    /// passes otherwise than dcc64 37.0 and the frontend's instance (RuleAgrees: a record of a string, 8 bytes, a copy where dcc64
    /// passes the caller's variable; Lowerer.ConstReferences.cs' PassedByReferenceAsDeclared); a managed record and a record or a
    /// static array holding one, whose struct has value hooks, the rule passes as dcc64 does, in place at every size but 0, by
    /// value at 0 (TO-DO-PAS "Native Pascal: A Small or Empty Custom Managed Record Through a Generic Procedural Type or a
    /// Template, as dcc64").
    /// </summary>
    bool TemplateArgument(RoutineSymbol definition, TypeSymbol parameter, TypeSymbol argument)
    {
        bool inPlace = definition.Parameters.Any(own => InPlaceKind(own) && own.Type!.Name.Equals(parameter.Name, StringComparison.OrdinalIgnoreCase));
        // A plain record or static array whose struct has value hooks, a generic record's template's instance or one holding it
        // (Lowerer.RecordTemplates.cs' RecordTemplateHooks), which the platform's rule passes in place at every size but 0, where
        // dcc64 37.0 passes one of 1, 2 or 4 bytes by value: the frontend's instance at a const parameter of it, as dcc64.
        if (Open(argument)) return HeldArgument(argument, 0);
        if (PlainArgument(argument))
            return !(inPlace && TypeRelations.Root(argument).TypeKind is TypeKind.Record or TypeKind.Array && Lower(argument, null) is StructType hooked
                && StructHasValueHooks(hooked) && !RuleAgrees(argument));
        if (parameter.Interfaces.Count > 0 || MadeOfTypeParameter(argument, 0)) return false;
        if (inPlace && TypeRelations.Root(argument).TypeKind is TypeKind.Record or TypeKind.Array && !RuleAgrees(argument)) return false;
        return CountedArgument(argument, inPlace);
    }

    /// <summary>
    /// Whether a counted or managed type argument is one whose values a template's lowering takes as the frontend's instance
    /// took them (TO-DO-PAS "Native Pascal: Counted and Managed Values of Type Parameters in Generic Routines as Templates"):
    /// a managed record or a static array of them, which its struct's value hooks begin, end and assign (Lowerer.ManagedRecords.cs'
    /// ValueHooks); a long string or a byte string (not WideString, which COM copies where it is given); a dynamic array; a
    /// variant; an interface, but not a dispinterface, nor a Native Pascal one where the template has a const parameter of it,
    /// which the platform passes in place, two words, where dcc64 37.0 and the frontend's instance pass it by value, so that a
    /// caller's own parameter given to it would be counted for the call; a record or a static array holding such values whose
    /// release runs no code (QuietCounted). Not a procedural value, a file, an old-style object, nor a record or a static array
    /// holding an interface, a variant or a reference to a procedure, whose parts the frontend's instance releases from the last.
    /// </summary>
    bool CountedArgument(TypeSymbol argument, bool inPlace)
    {
        var root = TypeRelations.Root(argument);
        if (IsManaged(argument)) return root.TypeKind is TypeKind.Record or TypeKind.Array && !root.IsObject;
        return root.TypeKind switch
        {
            TypeKind.String => IsCountedText(argument),
            TypeKind.DynamicArray => true,
            TypeKind.Variant => true,
            TypeKind.Interface => !TypeLayout.IsDispinterface(root) && (IsComInterface(argument) || !inPlace),
            TypeKind.Record or TypeKind.Array => CountedRecord(argument, 0),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a non-managed record or static array (or a part of one) is one whose values a template's lowering copies and
    /// releases in place as the frontend's instance did (CountedArgument): plain and quiet counted types (QuietCounted),
    /// non-dispinterface interfaces, variants, dynamic arrays of them, and records and static arrays of them whose counted parts
    /// dcc64 37.0 releases in the platform's order (not ReleasedInOtherOrder).
    /// </summary>
    bool CountedRecord(TypeSymbol type, int depth)
    {
        if (depth > 16) return false;
        if (QuietCounted(type, depth)) return true;
        var root = TypeRelations.Root(type);
        if (root.IsObject || IsManaged(type)) return false;
        return root.TypeKind switch
        {
            TypeKind.Interface => !TypeLayout.IsDispinterface(root),
            TypeKind.Variant => true,
            TypeKind.DynamicArray => root.ElementType is { } element && CountedRecord(element, depth + 1),
            TypeKind.Record => !ReleasedInOtherOrder(type) && AllFields(root).All(field => field.Type is { } fieldType && CountedRecord(fieldType, depth + 1)),
            TypeKind.Array => !ReleasedInOtherOrder(type) && Shape(root).Element is { } element && CountedRecord(element, depth + 1),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a type's values hold nothing whose release runs code: plain values (Uncounted), long strings and byte strings,
    /// dynamic arrays of such values, records (not old-style objects nor managed) and static arrays of them; the closed lowering
    /// lets the platform release such a value when its variable ends, at any time, since nothing sees it.
    /// </summary>
    bool QuietCounted(TypeSymbol type, int depth)
    {
        if (depth > 16) return false;
        if (Uncounted(type, depth) && !IsManaged(type)) return true;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.String => IsCountedText(type),
            TypeKind.DynamicArray => root.ElementType is { } element && QuietCounted(element, depth + 1),
            TypeKind.Record => !root.IsObject && !IsManaged(type) && AllFields(root).All(field => field.Type is { } fieldType && QuietCounted(fieldType, depth + 1)),
            TypeKind.Array => Shape(root).Element is { } element && QuietCounted(element, depth + 1),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a type's values hold nothing counted: an ordinal, a real (Real48, Currency and Comp among them), a pointer, a
    /// class (not C#'s System.Object, the platform's object slot) or a class reference, a set, a short string, a record that is
    /// no old-style object type or a static array of such values; not a string, a dynamic array, an interface, a variant, a
    /// procedural value (a delegate), a file.
    /// </summary>
    static bool Uncounted(TypeSymbol type, int depth)
    {
        if (depth > 16) return false;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Set
                or TypeKind.Pointer or TypeKind.ClassReference => true,
            TypeKind.Class => !root.IsValuesRoot,
            TypeKind.String => root.MaxLength is not null,
            TypeKind.Record => !root.IsObject && AllFields(root).All(field => field.Type is { } fieldType && Uncounted(fieldType, depth + 1)),
            TypeKind.Array => Shape(root).Element is { } element && Uncounted(element, depth + 1),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a template's parameter (its definition's) is passed in place where in memory (this file's head): a const one, not
    /// declared [Ref], of a type parameter of values.
    /// </summary>
    static bool InPlaceKind(ParameterSymbol parameter) =>
        parameter.Modifier == ParameterModifier.Const && !IsRefParameter(parameter) && parameter.Type is { TypeKind: TypeKind.TypeParameter } type && !ClassKind(type);

    /// <summary>
    /// Whether a routine's parameter is passed in place where in memory (Parameter.InPlaceWhereInMemory; the generics draft's
    /// section 12.10, item 9): a template's (InPlaceKind), or its instance's of a parameter that is so in the template, which
    /// every call gives its argument as a value, the platform's pass passing the caller's place where it passes the instance's
    /// type in place (Lowerer.ConstReferences.cs' PassedByReference). Not an instance that the frontend specializes, whose
    /// parameter is passed as dcc64 37.0 passes its type. A procedural type's signature's parameter is so where its type is a
    /// generic procedural type's instance and the parameter is so in its definition (InPlaceProceduralParameter). A closed
    /// method's that overrides one so of a generic class's virtual method is so too (OverridesInPlace).
    /// </summary>
    bool InPlaceParameter(ParameterSymbol parameter) =>
        parameter.Modifier == ParameterModifier.Const
        && (InPlaceProceduralParameter(parameter) || TemplateParameterOf(parameter) is { } declared && InPlaceKind(declared) || OverridesInPlace(parameter));

    /// <summary>
    /// Whether a method's const parameter overrides one passed in place where in memory (InPlaceParameter): of a virtual method of a
    /// generic class's template, or of its instance the template takes, a virtual constructor's too (Lowerer.ClassTemplates.cs), so
    /// that the override (TIntBox.Put of TBox&lt;T&gt;.Put(const X: T)) takes it as its slot passes it, which the verifier holds
    /// (NCP0015). The template's instance is taken only at arguments the platform's rule passes as Native Pascal's methods take them
    /// (codedParameters, RuleAgrees), so the override's parameter is passed as dcc64 37.0 passes it.
    /// </summary>
    bool OverridesInPlace(ParameterSymbol parameter)
    {
        if (parameter.Container is not RoutineSymbol { IsOverride: true } method || ClassOwner(method) is null || OverriddenOf(method) is not { } overridden)
            return false;
        for (int i = 0; i < method.Parameters.Count && i < overridden.Parameters.Count; i++)
            if (ReferenceEquals(method.Parameters[i], parameter)) return InPlaceParameter(overridden.Parameters[i]);
        return false;
    }

    /// <summary>
    /// The template's parameter a routine's parameter stands for (InPlaceParameter; Lowerer.RecordTemplates.cs' OwnConstByReference):
    /// a template's own, or its instance's parameter's in the template (TemplateDefinition), a generic record's method's instance's by
    /// its template (Lowerer.RecordTemplates.cs' RecordMethodTemplate); null for a routine that is no template nor a template's
    /// instance, one the frontend specializes among them.
    /// </summary>
    ParameterSymbol? TemplateParameterOf(ParameterSymbol parameter)
    {
        if (parameter.Container is not RoutineSymbol routine) return null;
        if (InterfaceOwner(routine) is not null)
        {
            var ifaceDef = routine.TypeArguments.Count > 0
                ? (GenericOf(routine) is { } ig && IsGenericInterfaceMethodTemplate(ig) && GenericInterfaceInstanceFits(ig, routine) ? OriginalOf(ig) : null)
                : routine.Arity > 0 && IsGenericInterfaceMethodTemplate(routine) ? OriginalOf(routine)
                : InterfaceTemplateMethod(routine);
            if (ifaceDef is null) return null;
            for (int i = 0; i < routine.Parameters.Count && i < ifaceDef.Parameters.Count; i++)
                if (ReferenceEquals(routine.Parameters[i], parameter)) return ifaceDef.Parameters[i];
            return null;
        }
        var definition = routine.TypeArguments.Count > 0 || RecordTemplateOwner(routine) is null && ClassTemplateOwner(routine) is null
            && routine.Container is TypeSymbol holder && CanonicalDefinitionOf(holder) is not null
            ? TemplateDefinition(routine)
            : TemplateParametersOf(routine).Count > 0 && templates.TryGetValue(routine, out var isTemplate) && isTemplate ? routine : null;
        if (definition is null) return null;
        for (int i = 0; i < routine.Parameters.Count && i < definition.Parameters.Count; i++)
            if (ReferenceEquals(routine.Parameters[i], parameter)) return definition.Parameters[i];
        return null;
    }

    /// <summary>
    /// Whether a procedural type's signature's parameter is passed in place where in memory (Parameter.InPlaceWhereInMemory on
    /// a delegate type's parameter; the generics draft's section 12.10, item 10): a generic procedural type's const parameter,
    /// not declared [Ref], of one of its own type parameters of values (InPlaceKind; System.Generics.Defaults' TComparison&lt;T&gt;),
    /// in its every instance, of closed types (TComparison&lt;TTrio&gt;) and of a template's type parameters (TComparison&lt;T&gt;)
    /// alike, so that one Pascal type is one HNIR type in templates and in closed code; an instance's parameter is its clone of
    /// the definition's (its Original). Not a procedural type that is not generic, nor one's parameter of an outer type's type
    /// parameter, which keep dcc64's passing (Lowerer.ConstReferences.cs).
    /// </summary>
    static bool ClosedAnonymousType(TypeSymbol type, int depth = 0) =>
        depth <= 8 && type.Name.Length == 0 && type.TypeKind switch
        {
            TypeKind.DynamicArray or TypeKind.Pointer or TypeKind.Array => type.ElementType is { } element && (!Open(element) || ClosedAnonymousType(element, depth + 1)),
            TypeKind.String => type.MaxLength is not null,
            _ => false,
        };

    static bool EnclosesOrEquals(TypeSymbol candidate, TypeSymbol? inner)
    {
        for (var cur = inner; cur is not null; cur = cur.Container as TypeSymbol)
            if (ReferenceEquals(cur, candidate)) return true;
        return false;
    }

    static bool InPlaceProceduralParameter(ParameterSymbol parameter)
    {
        var original = parameter.Original as ParameterSymbol ?? parameter;
        return original.Container is RoutineSymbol signature && signature.Container is TypeSymbol { TypeKind: TypeKind.Procedural } definition
            && AllTypeParametersOf(definition) is { Count: > 0 } allParams
            && ReferenceEquals(definition.Signature, signature) && original.Type is { } type && allParams.Contains(type) && InPlaceKind(original);
    }

    /// <summary>
    /// Whether a type is a generic procedural type's (or nested procedural type inside a generic type's) instance a template lowers.
    /// </summary>
    bool TemplateProcedural(TypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Procedural || CanonicalDefinitionOf(type) is null || type.Signature is not { } signature) return false;
        bool FitsPart(TypeSymbol? part) => part is null || part.TypeKind == TypeKind.TypeParameter || !Open(part) || HeldArgument(part, 0);
        return AllTypeArgumentsOf(type).All(FitsPart) && FitsPart(signature.ReturnType)
            && signature.Parameters.All(parameter => parameter.Type is { } typed && FitsPart(typed) && !IsOpenArray(typed) && !IsOpenString(parameter));
    }

    /// <summary>The generic routines with an instance named other than as a call in the compilation (OnlyCalled), found once.</summary>
    HashSet<RoutineSymbol>? namedNotCalled;

    /// <summary>
    /// The generic methods of an object or a class with an instance named other than as a call in the compilation, found with
    /// namedNotCalled: a method pointer's value made of the template, whose const parameters' type parameters passed in place where
    /// in memory go into codedParameters (IsTemplate), so that its instances' arguments are those the platform's rule passes as
    /// Native Pascal's methods take them (RuleAgrees) and no value of it needs an adapter.
    /// </summary>
    HashSet<RoutineSymbol>? namedMethods;

    /// <summary>
    /// Whether every name of a generic routine's instances in the compilation is a call (CalledInTemplate), a value of a generic
    /// procedural type whose delegate it takes (ProceduralTemplate), or a value, an address or a method's code that the lowering
    /// makes of the template (InPlaceValueName, MethodCode): no other name whose delegate or thunk the lowering does not make of
    /// the template, so that a routine named so stays the frontend's to specialize.
    /// </summary>
    bool OnlyCalled(RoutineSymbol definition)
    {
        if (namedNotCalled is null)
        {
            namedNotCalled = new HashSet<RoutineSymbol>(ReferenceEqualityComparer.Instance);
            namedMethods = new HashSet<RoutineSymbol>(ReferenceEqualityComparer.Instance);
            // A copy of the names: a generic's instance bound as the lowering asks for it names more (Lowerer.InlineCalls.cs).
            foreach (var (name, symbol) in compilation.References.ToArray())
            {
                if (symbol is not RoutineSymbol { TypeArguments.Count: > 0 } instance || name is not ExpressionSyntax expression || GenericOf(instance) is not { } generic
                    || name.FirstAncestorOrSelf<RoutineHeadingSyntax>() is not null || CalledInTemplate(expression))
                    continue;
                if (TakesObject(generic) || TakesClass(generic)) namedMethods.Add(generic);
                if (!ProceduralTemplate(expression, generic) && !InPlaceValueName(expression, generic, instance)) namedNotCalled.Add(generic);
            }
        }
        return !namedNotCalled.Contains(definition);
    }

    /// <summary>
    /// Whether an instance of a template's routine with a const parameter passed in place where in memory (InPlaceKind), named
    /// other than as its call or a template's procedural value, is one the lowering makes of the template (OnlyCalled; TO-DO-PAS
    /// "Native Pascal: Template Routines With a const T Parameter as Procedural Values, and Their Code in Templates"): a closed one
    /// given where a procedural type is expected (GivenAs), a delegate of the template where the platform's rule passes each such
    /// parameter as the type's delegate does, else, of a static routine, of an adapter of the type that calls it (Lowerer.Procedural.cs'
    /// ProceduralValue, StaticDelegate), a method's instance at an argument the rule passes otherwise than a method takes it
    /// being the frontend's (namedMethods, RuleAgrees); a closed static routine's address (@, Addr), the thunk that calls it with
    /// its values (Lowerer.RoutineAddresses.cs' AddressThunk); a class's method's code (@THolder.Show&lt;Integer&gt;, MethodCode),
    /// closed or in a template, HNIR's FunctionCode of the template, which the verifier takes of a function with such a parameter
    /// by ATLAS DevTools' decision (a) of 2026-11-29 (TO-DO-PAS "Native Pascal: A Template Method's Code, a Pointer Cast to a
    /// Generic Procedural Type and a TMethod's Method Pointer in Templates"), the method's instances at an argument the rule passes
    /// otherwise than a method takes it the frontend's too (namedMethods, RuleAgrees).
    /// </summary>
    bool InPlaceValueName(ExpressionSyntax name, RoutineSymbol generic, RoutineSymbol instance)
    {
        if (MethodCode(name, generic)) return true;
        if (instance.TypeArguments.Any(argument => MadeOfTypeParameter(argument, 0))) return false;
        var (expected, addressed) = GivenAs(name);
        if (expected is not null && TypeRelations.Root(expected).TypeKind == TypeKind.Procedural) return true;
        return addressed && !TakesObject(generic) && !TakesClass(generic);
    }

    /// <summary>
    /// Whether a generic method's name in a body is its code (@THolder.Show&lt;Integer&gt;, Addr(THolder.Kind&lt;T&gt;)): a class's
    /// instance or class method, the operand of @ or Addr given where no procedural type is expected (GivenAs), which the
    /// lowering makes HNIR's FunctionCode of the template with the instance's type arguments, a template's own type parameters
    /// among them (Lowerer.MethodPointers.cs' MethodAddress; TO-DO-PAS "Native Pascal: A Template Method's Code, a Pointer Cast to
    /// a Generic Procedural Type and a TMethod's Method Pointer in Templates").
    /// </summary>
    bool MethodCode(ExpressionSyntax name, RoutineSymbol generic)
    {
        if (!TakesObject(generic) && !TakesClass(generic) || ClassOwner(generic) is null) return false;
        var (expected, addressed) = GivenAs(name);
        return addressed && (expected is null || TypeRelations.Root(expected).TypeKind != TypeKind.Procedural);
    }

    /// <summary>
    /// Where a routine's name in a body is given (InPlaceValueName): the type expected where it, or @ of it, is given (an
    /// assignment's target's, a routine's parameter's), and whether it is the operand of @ or Addr.
    /// </summary>
    (TypeSymbol? Expected, bool Addressed) GivenAs(ExpressionSyntax name)
    {
        SyntaxNode node = name;
        while (node.Parent is MemberAccessExpressionSyntax member && member.Name == node) node = member;
        var named = (ExpressionSyntax)node;
        bool addressed = false;
        if (ContextOf(named) is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address)
        {
            named = address;
            addressed = true;
        }
        TypeSymbol? expected = null;
        switch (ContextOf(named))
        {
            case AssignmentStatementSyntax assignment when WithoutParentheses(assignment.Value) == named:
                expected = compilation.GetType(assignment.Target);
                break;
            case ArgumentSyntax { Parent: var list } argument when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                if (NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Addr }) addressed = true;
                else if (NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.None } routine
                    && invocation.Arguments.Arguments.ToList().IndexOf(argument) is >= 0 and var index && index < routine.Parameters.Count)
                    expected = routine.Parameters[index].Type;
                break;
        }
        return (expected, addressed);
    }

    /// <summary>
    /// The type arguments a call, a delegate, an address or a code of a routine names: a template's instance's, as HNIR's types
    /// (TypeArgumentsOf), each type's entry written where the template asks a type fact of it (TypeInfoGlobal), and its
    /// System.Rtti table queued where it asks the type's information (informedParameters; QueueRtti), as the instance's body
    /// wrote and queued them (TypeInfoAddress), and each class it tests objects against used (testedParameters), as the instance's
    /// is and as used it, which runs its class constructor (Lowerer.ClassConstructors.cs); none for any other routine.
    /// </summary>
    ImmutableArray<HType> TemplateArgumentsOf(RoutineSymbol routine, SyntaxNode? at)
    {
        if (IsCSharp(routine)) return CSharpRoutineTypeArgumentsOf(routine, at);
        if (InterfaceOwner(routine) is { } ifaceOwner)
        {
            if (TemplateDefinition(routine) is null) return [];
            var ownerArgs = InterfaceTypeOf(ifaceOwner, at).TypeArguments;
            var methodArgs = TypeArgumentsOf(routine, at);
            // Queue TypeInfo entries for arguments if any implementer uses type facts.
            foreach (var arg in routine.TypeArguments)
                if (!MadeOfTypeParameter(arg, 0)) TypeInfoGlobal(arg, at);
            return ownerArgs.AddRange(methodArgs);
        }
        // Bare inherited inside a generic virtual method template: pass owner args (if generic class) plus template's method type parameters.
        if (template is not null && routine.TypeArguments.Count == 0 && routine.TypeParameters.Count > 0 && IsVirtualMethod(routine)
            && IsGenericVirtualTemplate(routine))
        {
            var ownArgs = ImmutableArray.CreateRange(template.TypeParameters.Select(p => (HType)new TypeParameterType(p.Name)));
            if (ClassMethodHolder(routine) is { } inhClassHolder)
                return AllTypeArgumentsHnirOf(inhClassHolder, at).AddRange(ownArgs);
            return ownArgs;
        }
        if (TemplateDefinition(routine) is not { } definition) return [];
        // A generic record's method's: the record's type parameters and arguments first (Lowerer.RecordTemplates.cs).
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(routine);
        if (testedParameters.TryGetValue(definition, out var tested) && tested.Count > 0)
            for (int i = 0; i < arguments.Count && i < parameters.Count; i++)
                if (tested.Contains(parameters[i].Name) && !MadeOfTypeParameter(arguments[i], 0)) UseType(arguments[i]);
        UseHeldClassSteps(definition, routine);
        if (TemplateUsesFacts(definition))
        {
            usesTypeFacts = true;
            var informed = informedParameters.GetValueOrDefault(definition);
            for (int i = 0; i < arguments.Count; i++)
            {
                var argument = arguments[i];
                if (MadeOfTypeParameter(argument, 0)) continue;
                if (TypeRelations.Root(argument).TypeKind is TypeKind.Record or TypeKind.Array)
                    FinalizedElement(argument, Lower(argument, at), at);
                TypeInfoGlobal(argument, at);
                if (informed is not null && i < parameters.Count && informed.Contains(parameters[i].Name)) QueueRtti(argument);
            }
        }
        // A generic class's method's: the class's instance's type arguments, its type parameters in its template (Lowerer.ClassTemplates.cs).
        if (ClassMethodHolder(routine) is { } classHolder)
            return AllTypeArgumentsHnirOf(classHolder, at).AddRange(TypeArgumentsOf(routine, at));
        if (RecordMethodHolder(routine) is not { } holder) return TypeArgumentsOf(routine, at);
        return RecordTypeArguments(holder, at).AddRange(TypeArgumentsOf(routine, at));
    }

    /// <summary>
    /// A template's function name: its definition's (ModuleName) with its type parameters, Unit.TUtil.Show&lt;T&gt;, a generic record's
    /// method's the record's (Unit.TPair.Swap&lt;T&gt;).
    /// </summary>
    string TemplateName(RoutineSymbol definition) => ModuleName(definition, "<" + string.Join(",", TemplateParametersOf(definition).Select(p => p.Name)) + ">");

    /// <summary>
    /// The name a routine's own thunks are named by (an address's, a method's twin): its function's, a template's instance's
    /// its definition's with its type arguments' identities (PathOf), as its function was named before the template, so that
    /// each instance has its own.
    /// </summary>
    string InstanceName(RoutineSymbol routine) =>
        TemplateDefinition(routine) is null ? FunctionOf(routine)
            : (routine.Unit?.CodeName ?? "System") + "." + PathOf(routine) + (OverloadIndex(routine) is > 1 and var index ? "$" + index : "");

    /// <summary>
    /// A template's function, lowered once, its type parameters HNIR's TypeParameterType and its constraints its
    /// TypeParameterDefs (TypeParameterDefOf).
    /// </summary>
    void LowerTemplate(RoutineSymbol definition)
    {
        var outer = (template, specialization);
        (template, specialization) = (definition, null);
        try
        {
            LowerFunction(definition);
        }
        finally
        {
            (template, specialization) = outer;
        }
        var name = functionNames[definition];
        // A generic class's virtual method: owned by the template class (which already puts the class's type parameters in scope);
        // only the method's own TypeParameters go on Function.TypeParameters (Verifier prepends OwnerTypeParameters automatically).
        var ownParameters = ClassTemplateOwner(definition) is not null && IsVirtualMethod(definition)
            ? definition.TypeParameters
            : TemplateParametersOf(definition);
        if (ownParameters.Count == 0) return;
        var parameters = ImmutableArray.CreateRange(ownParameters.Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? definition.Declaration)));
        for (int i = functions.Count - 1; i >= 0; i--)
            if (functions[i].Name == name)
            {
                functions[i] = functions[i] with { TypeParameters = parameters };
                return;
            }
    }

    /// <summary>
    /// A type query of a template's type parameter (SizeOf, GetTypeKind, IsManagedType, HasWeakRef; Lowerer.TypeInfo.cs'
    /// TypeConstant; TypeInfo, its TypeInfoOf): HNIR's SizeOf of it; its entry's kind, TypeFact(Kind), else one by its form
    /// (KindByForm), as an instance's GetTypeKind gives it; TypeFact(Managed) but for the kinds tkMethod and tkProcedure, as an
    /// instance's IsManagedType gives it (HoldsManaged: Delphi's answer, but a record or a static array holding a delegate, the
    /// generics draft's section 12.7); HasWeakRef False; TypeFact(TypeInfo), its entry's information's address, null where the
    /// entry has none, as an instance's TypeInfo gives it (TypeInfoAddress), the arguments' entries and tables written where
    /// the template is instantiated (TemplateArgumentsOf). Null outside a template, or of another type.
    /// </summary>
    Expr? TypeQueryOf(Intrinsic intrinsic, SyntaxNode call, TypeSymbol? type)
    {
        if (template is null && definingTypeConstants == 0 || type is not { TypeKind: TypeKind.TypeParameter }) return null;
        var parameter = new TypeParameterType(type.Name);
        var span = SpanOf(call);
        switch (intrinsic)
        {
            case Intrinsic.SizeOf:
                return new H.SizeOf(parameter) { Span = span };
            case Intrinsic.HasWeakRef:
                return new Const(false, HType.Bool);
            case Intrinsic.GetTypeKind:
                usesTypeFacts = true;
                return new H.Convert(KindOfParameter(parameter, span), Lower(SystemTypeSymbol("TTypeKind"), call)) { Span = span };
            case Intrinsic.IsManagedType:
            {
                // The entry's kind alone, since no form's kind is tkMethod or tkProcedure (KindByForm): a condition of facts and
                // constants, which the pass folds to the instance's constant in a Conditional, as it does not in a value.
                usesTypeFacts = true;
                var kinds = SystemTypeSymbol("TTypeKind");
                int Ordinal(string name) => (int)(long)kinds.EnumMembers.First(member => member.Name == name).Value!;
                var kind = new TypeFact(TypeFactKind.Kind, parameter) { Span = span };
                var procedural = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, kind, new Const(Ordinal("tkMethod"), HType.I32)),
                    new Binary(BinaryOp.Eq, kind, new Const(Ordinal("tkProcedure"), HType.I32)));
                var managed = new Binary(BinaryOp.LogicalAnd, new TypeFact(TypeFactKind.Managed, parameter) { Span = span }, new Unary(UnaryOp.Not, procedural));
                return new Conditional(managed, new Const(true, HType.Bool), new Const(false, HType.Bool)) { Span = span };
            }
            case Intrinsic.TypeInfo:
                usesTypeFacts = true;
                return new H.Convert(new TypeFact(TypeFactKind.TypeInfo, parameter) { Span = span }, Lower(TypeOf((ExpressionSyntax)call), call)) { Span = span };
            default:
                return null;
        }
    }

    /// <summary>A template's type parameter's kind, an i32: its entry's (TypeFact(Kind)), else one by its form (KindByForm).</summary>
    Expr KindOfParameter(TypeParameterType parameter, H.SourceSpan? span)
    {
        var kind = new TypeFact(TypeFactKind.Kind, parameter) { Span = span };
        return new Conditional(new Binary(BinaryOp.Ge, kind, new Const(0, HType.I32)), kind, KindByForm(parameter));
    }

    // ----- Counted and managed values of a type parameter (TO-DO-PAS "Native Pascal: Counted and Managed Values of Type
    // Parameters in Generic Routines as Templates"; the generics draft's section 12.11, item 2's part 2). A template's lowering
    // of a value of a type parameter of values does at each instance what the frontend's instance did by the argument's kind,
    // each step under the type facts that tell the kind, which the platform's pass folds: a managed record's (a struct naming a
    // value hook, HookedFact) begun, ended, copied and assigned by its hooks (ValueHook); an interface's, a string's and a
    // variant's held, kept and released where the closed lowering holds, keeps and releases them. -----

    /// <summary>
    /// In a template, the type parameter of values a value's type is, as HNIR's TypeParameterType, whose instances' values the
    /// template's lowering begins, ends, copies, assigns, holds and keeps as the frontend's instance did by the argument's kind
    /// (this section); in a template of a generic record's method, the record's own type where its values may run code of their
    /// own, its template's struct at its type parameters (Lowerer.RecordTemplates.cs' HookedOwnRecord), whose values the template
    /// begins, ends, copies and assigns so too, by the struct's value hooks; null outside a template and for any other type, a
    /// class constraint's among them.
    /// </summary>
    HType? ValuedParameter(TypeSymbol? type) =>
        template is null || type is null ? null
        : type.TypeKind == TypeKind.TypeParameter ? (ClassKind(type) ? null : new TypeParameterType(type.Name))
        : HookedOwnRecord(type);

    /// <summary>
    /// A type fact of a template's type parameter (the generics draft's section 12.4), or of a generic record's struct at them (a
    /// field's, Lowerer.RecordTemplates.cs' InnerRecordField), the module then declaring generics.type-facts.
    /// </summary>
    Expr Fact(TypeFactKind kind, HType parameter)
    {
        usesTypeFacts = true;
        return new TypeFact(kind, parameter);
    }

    /// <summary>
    /// Whether a type parameter's argument is a struct naming a value hook (TypeFact Initializes, Assigns or Finalizes): a managed
    /// record or a static array of them (Lowerer.ManagedRecords.cs' ValueHooks), which the closed lowering takes by IsManaged.
    /// </summary>
    Expr HookedFact(HType parameter) =>
        new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.LogicalOr, Fact(TypeFactKind.Initializes, parameter), Fact(TypeFactKind.Assigns, parameter)),
            Fact(TypeFactKind.Finalizes, parameter));

    /// <summary>Whether a type parameter's argument is of a form to the platform (TypeForms: a string, an interface, a struct).</summary>
    Expr FormFact(HType parameter, int form) => new Binary(BinaryOp.Eq, Fact(TypeFactKind.Form, parameter), new Const(form, HType.I32));

    /// <summary>Whether a type parameter's argument's information is of a kind of System's TTypeKind, by its entry, which the template's uses write (TemplateArgumentsOf).</summary>
    Expr KindFact(HType parameter, string kind)
    {
        int ordinal = (int)(long)SystemTypeSymbol("TTypeKind").EnumMembers.First(member => member.Name == kind).Value!;
        return new Binary(BinaryOp.Eq, Fact(TypeFactKind.Kind, parameter), new Const(ordinal, HType.I32));
    }

    static Expr Not(Expr condition) => new Unary(UnaryOp.Not, condition);

    /// <summary>Statements run where a condition of type facts holds, which the platform's pass keeps or drops at each instance.</summary>
    static Stmt Where(Expr condition, params Stmt[] statements) => new If(condition, new H.Block([.. statements]), null);

    /// <summary>A value hook on a place (the generics draft's section 12.3) as a statement; Assign's source a place.</summary>
    Stmt Hook(ValueHookKind kind, Expr place, Expr? source, SyntaxNode? at)
    {
        usesTypeFacts = true;
        return new ExprStmt(new ValueHook(kind, place, source) { Span = SpanOf(at) }) { Span = SpanOf(at) };
    }

    /// <summary>
    /// A template's Result of a type parameter of values begun where the function begins (LowerBody): by its struct's value
    /// initializer, as a managed record's Result is, and the flag that the function returned (ReturnedFlag) cleared, where its
    /// struct names a finalizer, which TemplateResultRaised asks.
    /// </summary>
    void TemplateResultBegun(HType parameter, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        into.Add(Hook(ValueHookKind.Initialize, ResultRef(at), null, at));
        var flag = Temporary("returned", HType.Bool);
        current.ReturnedFlag = flag;
        into.Add(Where(Fact(TypeFactKind.Finalizes, parameter), new Assign(new LocalRef(flag), new Const(false, HType.Bool)) { Span = SpanOf(at) }));
    }

    /// <summary>The flag that a template's function returned (ReturnedFlag) set, where its Result's struct names a finalizer: at its block's end and at each Exit.</summary>
    Stmt TemplateReturned(HType parameter, SyntaxNode at) =>
        Where(Fact(TypeFactKind.Finalizes, parameter), new Assign(new LocalRef(current.ReturnedFlag!), new Const(true, HType.Bool)) { Span = SpanOf(at) });

    /// <summary>
    /// What ends a template's Result of a type parameter of values where its body raises, last among the routine's finalizers:
    /// its struct's finalizer where the function has not returned (ReturnedFlag), as the closed function's catch of any object
    /// finalizes a managed record's Result after its finally and raises again; a catch, which the pass cannot drop, would stay at
    /// every instance, where a finally whose statements the facts empty goes.
    /// </summary>
    Stmt TemplateResultRaised(HType parameter, SyntaxNode at) =>
        Where(Fact(TypeFactKind.Finalizes, parameter),
            new If(Not(new LocalRef(current.ReturnedFlag!)), H.Block.Of(Hook(ValueHookKind.Finalize, ResultRef(at), null, at)), null));

    /// <summary>
    /// A template's value parameter of a type parameter of values that the routine names: where its argument is a managed record,
    /// the routine's own copy, made at its start as CopyManagedParameter makes it (the argument's bits kept aside, the parameter
    /// zeroed, begun, assigned from the bits), finalized among the copied parameters; where it is another struct (a variant, a
    /// record holding a string), released among them, as CopiedParametersRelease releases a variant or a record whose release
    /// runs code, which makes the platform own it from the routine's start (a record whose release runs none, which the closed
    /// lowering leaves borrowed, held so too, with nothing that sees it).
    /// </summary>
    void CopyTemplateParameter(ParameterSymbol parameter, HType valued, SyntaxNode at, ImmutableArray<Stmt>.Builder into, List<Stmt> finalizers)
    {
        var place = ParameterRef(parameter, at);
        var given = new LocalRef(Temporary("given", valued));
        var hooked = HookedFact(valued);
        into.Add(Where(hooked, new Assign(given, place) { Span = SpanOf(at) }, new Assign(place, new Default(valued)) { Span = SpanOf(at) },
            Hook(ValueHookKind.Initialize, place, null, at), Hook(ValueHookKind.Assign, place, given, at), new Assign(given, new Default(valued)) { Span = SpanOf(at) }));
        finalizers.Add(Where(hooked, Hook(ValueHookKind.Finalize, place, null, at)));
        finalizers.Add(Where(new Binary(BinaryOp.LogicalAnd, FormFact(valued, TypeForms.Struct), Not(HookedFact(valued))), Hook(ValueHookKind.Finalize, place, null, at)));
    }

    /// <summary>
    /// Where a template holds a value parameter of a type parameter of values for its call (LowerBody's HeldParameter): one not
    /// taken by reference that the routine names, where its argument is an interface, a long string or a byte string, as
    /// HoldsInterfaceParameter and HoldsStringParameter hold the closed routine's; null for another parameter.
    /// </summary>
    Expr? TemplateHeld(ParameterSymbol parameter, SyntaxNode body)
    {
        // Not a generic record's own type's (HookedOwnRecord), a record, which is none of those.
        if (parameter.Modifier != ParameterModifier.Value || referencedParameters.Contains(parameter) || ValuedParameter(parameter.Type) is not TypeParameterType valued
            || !NamesParameter(body, parameter))
            return null;
        return new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.LogicalOr, FormFact(valued, TypeForms.String), FormFact(valued, TypeForms.Interface)),
            KindFact(valued, "tkLString"));
    }

    /// <summary>
    /// A template's local of a type parameter of values begun and ended in its place among the routine's locals, as
    /// InitializeLocals begins and ends the closed routine's (its own InitializeLocals step): where its argument is a managed
    /// record, begun by its struct's value initializer, counted among those begun (begun), and finalized in the managed records'
    /// group, the last first, where the count says it was begun; any other counted value released in the other locals' group,
    /// the last first, as an interface's, a variant's or a dynamic array's whose release runs code is (a string's there too, which
    /// nothing sees).
    /// </summary>
    void TemplateLocal(VariableSymbol local, HType valued, LocalRef begun, int count, SyntaxNode at, ImmutableArray<Stmt>.Builder into,
        List<Stmt> finalizers, List<Stmt> released)
    {
        var place = Variable(local, at);
        into.Add(Hook(ValueHookKind.Initialize, place, null, at));
        into.Add(Where(HookedFact(valued), new Assign(begun, Int(count + 1)) { Span = SpanOf(at) }));
        finalizers.Insert(0, Where(Fact(TypeFactKind.Finalizes, valued),
            new If(new Binary(BinaryOp.Gt, begun, Int(count)), H.Block.Of(Hook(ValueHookKind.Finalize, place, null, at)), null)));
        released.Insert(0, Where(Not(HookedFact(valued)), Hook(ValueHookKind.Finalize, place, null, at)));
    }

    /// <summary>
    /// The value a template's call of a routine or a procedural value of a type parameter of values makes, or Default of one
    /// (begins), where it is not an assignment's or Exit's value: in a temporary of the statement's, which the statement ends
    /// when it ends, in its finally, where its flag says it was made, whatever the argument (ManagedTemporaries,
    /// TemplateTemporaryEnded), as dcc64 37.0 ends a generic body's temporary of a type parameter (TO-DO-PAS "Native Pascal: A
    /// Discarded Result of a Type Parameter's Type Released When Its Statement Ends, as dcc64"), made after the call's arguments
    /// made theirs, so that it ends before them; outside a statement in a temporary of the routine's (kept, TemplateKept), which
    /// the routine releases at its end; Default's begun by its struct's value initializer, as NewManagedRecord begins its temporary.
    /// A call's where its argument has value hooks is a given result (Documents/architecture/strings-and-lifetime-v1-draft.md,
    /// section 9.3): the platform gives the call a temporary of the statement's, which it begins when the statement starts and
    /// ends when it ends, and the temporary here, assigned in a sequence, is a copy of its bits, which neither the statement's
    /// end (givenTemplateTemporaries, TemplateTemporaryEnded) nor the routine's (TemplateReleased) ends.
    /// </summary>
    Expr TemplateMade(Expr value, HType valued, TypeSymbol type, SyntaxNode at, string? kept, bool begins)
    {
        var statements = TemplateTemporary(value, valued, type, at, kept, begins, out var temporary);
        if (!begins)
        {
            current.GivenTemplates.Add(valued);
            givenTemplateTemporaries.Add(temporary);
        }
        return new Sequence([.. statements], new LocalRef(temporary)) { Span = SpanOf(at) };
    }

    /// <summary>The temporaries of a template's calls of a type parameter of values, copies of the given result's bits where the argument has value hooks (TemplateMade).</summary>
    readonly HashSet<string> givenTemplateTemporaries = new(StringComparer.Ordinal);

    /// <summary>
    /// A template's call of a type parameter of values made as a statement (Lowerer.DiscardedResults.cs' DropOrKeep): where its
    /// argument is a managed record, the call as it is, a given result, whose temporary the platform begins and ends as the
    /// statement starts and ends; else the statements that keep it (TemplateTemporary).
    /// </summary>
    Stmt TemplateDiscarded(Expr value, HType valued, List<Stmt> kept, SyntaxNode at) =>
        new If(HookedFact(valued), H.Block.Of(new ExprStmt(value) { Span = SpanOf(at) }), new H.Block([.. kept])) { Span = SpanOf(at) };

    /// <summary>The statements that put a template's value of a type parameter of values in its temporary (TemplateMade), and the temporary.</summary>
    List<Stmt> TemplateTemporary(Expr value, HType valued, TypeSymbol type, SyntaxNode at, string? kept, bool begins, out string temporary)
    {
        // A sequence expression holds no condition, and the flag is read only where the argument is a managed record
        // (TemplateTemporaryEnded); it holds Default's hook, which the platform's pass drops where the struct names no initializer
        // (TO-DO "Generics: A Value Hook a Struct Names No Function For, Dropped From a Sequence").
        temporary = kept ?? Temporary("made", valued);
        var statements = new List<Stmt> { new Assign(new LocalRef(temporary), value) { Span = SpanOf(at) } };
        if (begins) statements.Add(Hook(ValueHookKind.Initialize, new LocalRef(temporary), null, at));
        if (current.ManagedTemporaries is { } made)
        {
            var live = Temporary("live", HType.Bool);
            made.Add((temporary, live, type));
            managedTemporaries.Add(temporary);
            statements.Add(new Assign(new LocalRef(live), new Const(true, HType.Bool)));
        }
        return statements;
    }

    /// <summary>
    /// The temporary of the routine's that keeps a template's call's result of a type parameter of values (TemplateMade), made
    /// before the call's arguments make theirs, as KeptResult makes the closed call's, and listed among the results the routine
    /// releases at its end (ReleaseDiscarded, TemplateReleased), where no statement is being lowered; null where the routine keeps
    /// none, and in a statement, whose temporary (TemplateTemporary) the statement ends at every argument, as dcc64 37.0 ends a
    /// generic body's temporary of a type parameter (TemplateTemporaryEnded).
    /// </summary>
    string? TemplateKept(HType valued, TypeSymbol type)
    {
        if (current.Results is not { } results || current.ManagedTemporaries is not null) return null;
        var kept = Temporary("result", valued);
        keptResults.Add(kept);
        results.Add((kept, type));
        return kept;
    }

    /// <summary>
    /// A kept result of a type parameter of values released at the routine's end (ReleaseDiscarded): where its argument is no
    /// managed record, made its type's zero through its address, as a string's kept result is, so that the platform hands it on
    /// at no last read before.
    /// </summary>
    Stmt TemplateReleased(string local, HType valued, SyntaxNode at) =>
        Where(Not(HookedFact(valued)), Hook(ValueHookKind.Finalize, new Deref(new H.AddressOf(new LocalRef(local))), null, at));

    /// <summary>
    /// A temporary of a type parameter of values that a statement made (TemplateTemporary) ended as the statement ends, in its
    /// finally, where its flag says it was made, whatever its argument (TypeFact Managed: a counted value, a struct naming a hook,
    /// or one holding either), as dcc64 37.0 ends a generic body's temporary of a type parameter (TO-DO-PAS "Native Pascal: A
    /// Discarded Result of a Type Parameter's Type Released When Its Statement Ends, as dcc64"): a managed record by its struct's
    /// finalizer, any other made its type's zero through its address, as a kept result is (TemplateReleased); a call's where
    /// the argument has value hooks not at all, the copy of a given result's bits, which the platform ends (TemplateMade).
    /// </summary>
    Stmt TemplateTemporaryEnded(string temporary, string live, HType valued, SyntaxNode at) =>
        Where(Fact(TypeFactKind.Managed, valued), new If(new LocalRef(live),
            H.Block.Of(new Assign(new LocalRef(live), new Const(false, HType.Bool)),
                new If(HookedFact(valued), givenTemplateTemporaries.Contains(temporary) ? H.Block.Of() : H.Block.Of(Hook(ValueHookKind.Finalize, new LocalRef(temporary), null, at)),
                    H.Block.Of(Hook(ValueHookKind.Finalize, new Deref(new H.AddressOf(new LocalRef(temporary))), null, at)))), null));

    /// <summary>
    /// An assignment's or Exit's value given to a template's place of a type parameter of values (LowerAssignment; Exit's
    /// Result): a call's result, where its argument is a managed record, a plain assignment of the call that the platform gives
    /// the place itself or a temporary of the statement's and the struct's assigner (the lifetime draft's section 9.3), Exit's
    /// (<paramref name="itself"/> false) always through such a temporary, as AssignManagedFrom assigns it; Default's in a
    /// temporary of the statement's, begun, assigned by its struct's assigner and finalized as the statement ends; else
    /// assigned as it is, the call's value the place's, as the closed assignment takes it. A place: by its
    /// struct's assigner, which is an assignment where it names none; a variant's assignment (variantCopy) copies it as
    /// VariantCopy does, the place's old value released first (TemplateVariantCopy), not Exit's, which the closed Exit assigns.
    /// A generic record's own type's place (HookedOwnRecord) given a value of another type (Result := X of a T): the record's
    /// Implicit's call, through a temporary of the statement and the type's assignment where its values run code, whatever the
    /// place, as AssignManagedFrom assigns a converted value.
    /// </summary>
    void AssignTemplateValue(Expr target, ExpressionSyntax value, HType valued, TypeSymbol type, SyntaxNode at, bool variantCopy, ImmutableArray<Stmt>.Builder into,
        bool itself = true)
    {
        if (valued is not TypeParameterType && TypeOf(value) is { } from && TypeRelations.Root(from) != TypeRelations.Root(type))
        {
            var converted = LowerTo(value, type);
            into.Add(new If(HookedFact(valued), H.Block.Of(new Assign(NotItself(target), GivenFirst(converted)) { Span = SpanOf(at) }),
                H.Block.Of(AssignValue(target, converted, at))) { Span = SpanOf(at) });
            return;
        }
        var source = WithoutParentheses(value);
        bool begins = IsDefaultCall(source as InvocationExpressionSyntax);
        // A procedural value's call without parentheses (Result := F of a TFunc<T>; Binder.OpenTargetCalls) is a call's result too.
        // T(Self) by a generic record's class operator is a call's result too (Lowerer.RecordTemplates.cs' OwnOperatorCast).
        if (begins || IsCallResult(source) || compilation.GetImplicitCall(value) is not null || compilation.GetImplicitCall(source) is not null
            || source is InvocationExpressionSyntax typecast && OwnOperatorCast(typecast))
        {
            Expr made = null!;
            WithDirectResult(value, () => made = LowerExpression(value));
            // A call's result assigned as it is, whatever the argument: at an instance whose result is given, the platform gives the
            // call the place itself or a temporary of the statement and the type's assignment (Documents/architecture/strings-and-
            // lifetime-v1-draft.md, section 9.3), Exit's value always the temporary (itself false), as a closed managed record's
            // (AssignManagedFrom).
            if (!begins)
            {
                into.Add(itself ? AssignValue(target, GivenFirst(made), at)
                    : new If(HookedFact(valued), H.Block.Of(new Assign(NotItself(target), GivenFirst(made)) { Span = SpanOf(at) }), H.Block.Of(AssignValue(target, made, at))));
                return;
            }
            var hooked = TemplateTemporary(made, valued, type, at, null, begins, out var temporary);
            hooked.Add(Hook(ValueHookKind.Assign, target, new LocalRef(temporary), at));
            var reset = H.Block.Of(Hook(ValueHookKind.Finalize, target, null, at),
                AssignValue(target, made, at), Hook(ValueHookKind.Initialize, target, null, at));
            into.Add(new If(Fact(TypeFactKind.Assigns, valued), new H.Block([.. hooked]),
                new H.Block([new If(Fact(TypeFactKind.Initializes, valued), reset,
                    H.Block.Of(AssignValue(target, made, at))) { Span = SpanOf(at) }])) { Span = SpanOf(at) });
            return;
        }
        var place = LowerExpression(value);
        var assigned = Hook(ValueHookKind.Assign, target, place, at);
        // A generic record's own type (HookedOwnRecord) is no variant.
        into.Add(variantCopy && valued is TypeParameterType
            ? new If(KindFact(valued, "tkVariant"), TemplateVariantCopy(target, place, valued, at), H.Block.Of(assigned)) { Span = SpanOf(at) } : assigned);
    }

    /// <summary>Assigns an already-lowered expression to a place of a template ValuedParameter (e.g. for-in over array or enumerator).</summary>
    void AssignTemplateValueExpr(Expr target, Expr value, HType valued, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into, bool call)
    {
        if (call)
        {
            into.Add(AssignValue(target, GivenFirst(value), at));
            return;
        }
        var assigned = Hook(ValueHookKind.Assign, target, value, at);
        into.Add(valued is TypeParameterType
            ? new If(KindFact(valued, "tkVariant"), TemplateVariantCopy(target, value, valued, at), H.Block.Of(assigned)) { Span = SpanOf(at) } : assigned);
    }

    /// <summary>
    /// A variant place assigned another of a template (AssignTemplateValue), as VariantCopy assigns the closed one: the place's
    /// old value released first, then the variant copied in, nothing done where both are one place, which is asked as the
    /// program runs, by their addresses, where they may be one (MayBeOnePlace: a var parameter beside another).
    /// </summary>
    H.Block TemplateVariantCopy(Expr target, Expr place, HType valued, SyntaxNode at)
    {
        if (SamePlace(target, place)) return H.Block.Of();
        var span = SpanOf(at);
        var copied = H.Block.Of(new Assign(target, new Default(valued)) { Span = span }, new Assign(target, place) { Span = span });
        if (!MayBeOnePlace(target, place)) return copied;
        var differ = new Binary(BinaryOp.Ne, new H.Convert(new H.AddressOf(target), BytePointer), new H.Convert(new H.AddressOf(place), BytePointer));
        return H.Block.Of(new If(differ, copied, null) { Span = span });
    }

    /// <summary>
    /// A template's argument of a type parameter of values for a value or a const parameter of it (BorrowedArgument), read from a
    /// var, an out or a [Ref] parameter, which the platform would retain for the call: read through its place's address, borrowed,
    /// for a const parameter, as the closed caller gives an interface, a string and a dynamic array to a const parameter (a
    /// place still, which the pass passes in place where the argument's type is so), and for a value one where the argument is an
    /// interface, as the closed caller gives it to the routine that holds it (BorrowedRead); any other as it was lowered.
    /// </summary>
    Expr TemplateBorrowed(ParameterSymbol parameter, ExpressionSyntax argument, Expr lowered, HType valued)
    {
        if (lowered is not ParamRef || SymbolAt(argument) is not ParameterSymbol passed
            || !(passed.Modifier is ParameterModifier.Var or ParameterModifier.Out || referencedParameters.Contains(passed)))
            return lowered;
        var through = new Deref(new H.AddressOf(lowered)) { Span = lowered.Span };
        return parameter.Modifier == ParameterModifier.Const ? through
            : parameter.Modifier == ParameterModifier.Value ? new Conditional(FormFact(valued, TypeForms.Interface), through, lowered) { Span = lowered.Span } : lowered;
    }
}
