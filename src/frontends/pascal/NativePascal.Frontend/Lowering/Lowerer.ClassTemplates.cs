// Generic classes lowered once as HNIR templates (the generics draft, Documents/architecture/generics-v1-draft.md, section 12.11,
// item 2's part 4, its Left, step 1; TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 1: The Class, Its Methods, Makers
// and Wrappers, Its Type Information and Name" and "Native Pascal: Generic Classes as Templates, Step 1's Rest: Generic, Abstract and
// Virtual Class Methods, Virtual Constructors, Class Properties and a Type Parameter's Enumerator"). A generic class of a unit or a
// program (ClassTemplateKind: not nested, declaring no type, its ancestor a closed Pascal class or another template's class at its
// type parameters (TemplateAncestor, its template class's Base with them as BaseTypeArguments), each interface it and its ancestors
// list a closed Native Pascal one and each property delegating one read by a field or a method (TemplateInterface, ImplementsTaken;
// TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3: Interfaces"), no type parameter of the constructor constraint (which HNIR's new() takes otherwise than Pascal), declaring no published
// member, message method or generic virtual method, each class variable of a closed type or of one of its type parameters, each field
// of one of its type parameters, of a dynamic array or a pointer of one (MadeField) or of a closed type whose release runs no code
// (QuietCounted)), in a program that does not use System.Rtti (whose tables of an instance are the draft's step 4) and not built against the class's unit's
// .nlib nor lowered for one (whose clients' instances are the unit's code's), whose virtual methods and constructors, its abstract
// methods, virtual class methods and virtual constructors among them, are templates (IsTemplate, ClassMethodKind), is one HNIR class
// with its type parameters,
// Unit.TBox<T> (ClassTemplateName): its fields of a type parameter HNIR's TypeParameterType, its Base its ancestor's class, its
// RuntimeName its runtime name pattern (TBox<{0:d}>, RuntimeNamePatternOf), its TypeInfo a generic $typeinfo$ global of its type
// parameters whose generic initializer, listed among the data initializers before $init, fills an instance's information as a
// closed class's is filled (_InitTypeInfo with the TypeName of the class at its type parameters, which is RttiNameOf's;
// _InitClassTypeInfo with its handle at them, its ancestor's information and its unit's name), and the module's generic type entry
// of it, so that TypeInfo(TBox<Integer>), a fact of the instance, is the global its descriptor points to. Its methods are templates
// where they can be (Lowerer.Templates.cs): one that is not virtual, a constructor among them, a static function of the class's
// type parameters (Unit.TBox.Put<T>, Self the class at them), as a generic record's method is; a virtual one, an override of
// Destroy among them, a virtual function the class owns with no type parameters of its own, which the platform's pass makes with
// each instance (Specializer.MakeClass). A constructor's $ctor. wrapper is an HNIR constructor the class owns, calling the
// constructor's template at the class's type parameters (FinishMakers), whose instance the pass makes for each New. An instance is
// the template's class at its type arguments (ClassTemplateInstance, ClassTypeOf) where its arguments are named types, each one a
// field holds a type whose release runs no code, each field the template's at them as the closed code holds it, and its virtual
// methods' and constructors' templates take them (ClassInstanceTaken), decided from its definition and its arguments alone, since
// an object is of one class wherever it is named; any other instance is a class of its own, as the frontend made every instance
// before (Lowerer.Classes.cs' DefineClass), and so is every class no template takes. A generic method of the class is a template of
// the class's type parameters and its own (ClassMethodTemplate); a value of a generic class's template's class at types made of the
// class's type parameters (TListEnum<T>, TList2<TNode<T>> and TListEnum<TNode<T>> in TNode<T>'s method, the class itself at other
// arguments; TemplateClassType), a for-in's enumerator among them, and a dynamic array of such a class or of the class's own
// (HeldElement), is held by the templates that name it, and an instance takes them only where each such class, and each class it is
// made of, is its template's at the instance's arguments (ClassForInTaken, HoldClass, ClassUsesFit, HeldFits; TO-DO-PAS "Native
// Pascal: Generic Classes as Templates, What Step 1's Rest Left: Another Enumerator, Its Own Class Held in Another Type, a Held
// Class's Value Compared, Cast or Passed by var"). An instance's methods that are no templates (one holding its own class in another
// type no template names, a generic record's, HoldsOwnClass; one with a for-in over an enumerator that is no template's class,
// ClassForInTaken), or whose templates do not take its arguments, are lowered for it as before (Lowerer.Generics.cs), taking the
// template's class at its arguments as Self. A class variable is a generic global of the class's type parameters, Unit.TBox.Count<T>
// (Lowerer.RecordTemplates.cs' ClassVarTemplate, ClassVarPlace), which the templates name at the class's type parameters and the
// closed code and the frontend's methods at an instance's arguments, where the instance is the template's class, each instance's
// own; a class constructor and a class destructor are each instance's own, the frontend's, which its unit's class step calls as
// before (Lowerer.ClassConstructors.cs' ClassStep), its class variables begun and ended there; an instance whose class variables
// are another's (OwnClassVariables) is a class of its own. A template holds no class whose instances have a class step
// (ClassStepAtInstances), which the template's instance would not start (TO-DO-PAS "Native Pascal: Generic Classes as Templates,
// Step 2: Class Variables and Class Constructors"). Its Interfaces, Implementations and Slots are a closed class's, and its interface
// thunks, delegating thunks and implements getters functions it owns, Self the class at its type parameters (ThunkSelf), calling the
// templates at them, which the platform's pass makes with each instance; an instance takes them where the templates of its methods
// that its tables, and a derived class's, take do (TemplateClassMethods, InterfacedBelow; TO-DO-PAS "Native Pascal: Generic Classes
// as Templates, Step 3: Interfaces").
// Every use of an instance names its type arguments where HNIR's form takes them (ClassType, ClassHandleType,
// New, ClassHandle, FieldOffset, a method's Self, Call and VirtualCall); X is TBox<Integer> is HNIR's TypeTest of the instance's
// class type (InstanceTest) and on E: TBox<Integer> do a catch of the root class whose filter is that TypeTest, its local cast once
// to the instance's type at the body's start (TemplateHandler), as ATLAS DevTools answered (a) on 2026-11-30: IsInstance and Catch
// take a class name without type arguments. A closed class derived from a template's instance has the template as its Base with the
// instance's BaseTypeArguments (DefineClass), its overrides' Overrides the template's virtual functions, which the pass finds at
// the class's base's arguments.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The generic classes' definitions by their template class's name, null for one that is no template (ClassTemplateName).</summary>
    readonly Dictionary<TypeSymbol, string?> classTemplates = new(ReferenceEqualityComparer.Instance);
    /// <summary>Generic classes whose template eligibility is currently being checked (allows mutually referencing template class fields).</summary>
    readonly HashSet<TypeSymbol> classTemplatesChecking = new(ReferenceEqualityComparer.Instance);
    /// <summary>Generic classes verified while an outer class template check was under way, waiting for DefineClassTemplate.</summary>
    readonly List<(TypeSymbol Definition, string Name)> pendingClassTemplates = [];
    /// <summary>Generic classes decided as templates in order, for rollback if an outer speculative check fails.</summary>
    readonly List<TypeSymbol> classTemplatesDecided = [];
    /// <summary>The generic classes' closed instances by the template's class at their type arguments, null for one the template does not take.</summary>
    readonly Dictionary<TypeSymbol, ClassType?> classTemplateInstances = new(ReferenceEqualityComparer.Instance);
    /// <summary>Closed generic class instances currently being checked by ClassInstanceTaken (supports mutual recursion like TList&lt;T&gt; and TEnumerator).</summary>
    readonly HashSet<TypeSymbol> classInstancesChecking = new(ReferenceEqualityComparer.Instance);
    /// <summary>Closed generic class instances verified while an outer instance check was under way, for rollback or deferred side effects.</summary>
    readonly List<(TypeSymbol Root, TypeSymbol Definition, ClassType Type, SyntaxNode? At)> pendingClassInstances = [];
    /// <summary>The type arguments a $ctor. wrapper of a template's constructor calls the constructor with: the class's type parameters (FinishMakers).</summary>
    readonly Dictionary<string, ImmutableArray<HType>> wrapperTypeArguments = new(StringComparer.Ordinal);
    /// <summary>Template classes whose ClassDef was loaded directly from a .nlib's Code section (skipped in FinishClassData).</summary>
    readonly HashSet<string> libraryTemplateClasses = new(StringComparer.Ordinal);

    /// <summary>
    /// The name of a generic class's template class (this file's head), made with the class when first asked for: its definition's
    /// name with its type parameters, Unit.TBox&lt;T&gt;; null for a definition that is no template. Taken as one while its fields,
    /// virtual methods and constructors are checked, each a template (IsTemplate), and given up where one is not (UndoClassTemplate).
    /// </summary>
    string? ClassTemplateName(TypeSymbol definition)
    {
        if (classTemplates.TryGetValue(definition, out var known)) return known;
        if (!ClassTemplateShape(definition))
        {
            classTemplates[definition] = null;
            return null;
        }
        var allParams = AllTypeParametersOf(definition);
        var name = ModuleName(definition, "<" + string.Join(",", allParams.Select(parameter => parameter.Name)) + ">");
        classTemplates[definition] = name;
        classTemplatesChecking.Add(definition);
        int mark = classTemplatesDecided.Count;
        int pendingMark = pendingClassTemplates.Count;
        bool ok = ClassTemplateKind(definition);
        if (ok)
        {
            foreach (var method in TemplateClassMethods(definition))
                if (method.TypeParameters.Count > 0 && !IsVirtualMethod(method) || !IsTemplate(method))
                {
                    ok = false;
                    break;
                }
        }
        if (ok)
        {
            foreach (var listed in definition.Interfaces.Select(TypeRelations.Root))
                for (TypeSymbol? declaring = listed; declaring is not null && ok; declaring = InterfaceParent(declaring))
                    foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                        if (symbol is RoutineSymbol { Arity: > 0 } genericMethod)
                            if (ImplementingMethod(definition, listed, declaring, genericMethod) is not { Arity: > 0 } impl
                                || !IsTemplate(OriginalOf(impl)) || !IsGenericInterfaceMethodTemplate(genericMethod))
                            {
                                ok = false;
                                break;
                            }
        }
        if (ok)
        {
            foreach (var ancestorMethod in TemplateReferencedAncestorMethods(definition))
                if (!IsTemplate(ancestorMethod))
                {
                    ok = false;
                    break;
                }
        }
        classTemplatesChecking.Remove(definition);
        if (!ok)
        {
            pendingClassTemplates.RemoveRange(pendingMark, pendingClassTemplates.Count - pendingMark);
            foreach (var decided in classTemplatesDecided.Skip(mark).ToList())
                UndoClassTemplate(decided, permanent: false);
            classTemplatesDecided.RemoveRange(mark, classTemplatesDecided.Count - mark);
            UndoClassTemplate(definition, permanent: true);
            return null;
        }
        classTemplatesDecided.Add(definition);
        pendingClassTemplates.Add((definition, name));
        if (classTemplatesChecking.Count == 0)
        {
            while (pendingClassTemplates.Count > 0)
            {
                var (def, defName) = pendingClassTemplates[0];
                pendingClassTemplates.RemoveAt(0);
                if (!classDefinitions.ContainsKey(defName) && classTemplates.GetValueOrDefault(def) == defName)
                    DefineClassTemplate(def, defName);
            }
        }
        return name;
    }

    /// <summary>
    /// All type parameters in scope for a generic type definition or a type nested in one (outer types' parameters first, then its own).
    /// </summary>
    static List<TypeSymbol> AllTypeParametersOf(TypeSymbol type)
    {
        var list = new List<TypeSymbol>();
        Collect(type);
        return list;

        void Collect(TypeSymbol current)
        {
            if (current.Container is TypeSymbol outer) Collect(outer);
            list.AddRange(current.TypeParameters);
        }
    }

    /// <summary>
    /// The canonical template definition of a generic type or nested type inside a generic type (unwrapping GenericDefinition and
    /// NestedGenericOf's Original link); null for a non-generic type not nested in a generic type.
    /// </summary>
    static TypeSymbol? CanonicalDefinitionOf(TypeSymbol type)
    {
        var cur = type.GenericDefinition ?? type;
        for (int guard = 0; guard < 16 && cur.Original is TypeSymbol orig; guard++) cur = orig;
        return AllTypeParametersOf(cur).Count > 0 ? cur : null;
    }

    /// <summary>
    /// All type arguments of a generic type instance or nested type in a generic type (outer types' arguments first, then its own),
    /// or AllTypeParametersOf for a canonical definition itself.
    /// </summary>
    static List<TypeSymbol> AllTypeArgumentsOf(TypeSymbol type)
    {
        var list = new List<TypeSymbol>();
        Collect(type);
        return list;

        void Collect(TypeSymbol current)
        {
            if (current.Container is TypeSymbol outer) Collect(outer);
            if (current.GenericDefinition is { } genDef)
            {
                if (genDef.Arity > 0) list.AddRange(current.TypeArguments);
            }
            else if (current.TypeParameters.Count > 0)
                list.AddRange(current.TypeParameters);
        }
    }

    /// <summary>AllTypeArgumentsOf lowered as HNIR generic type arguments (honoring SystemArrayInstances).</summary>
    ImmutableArray<HType> AllTypeArgumentsHnirOf(TypeSymbol type, SyntaxNode? at)
    {
        var given = AllTypeArgumentsOf(type);
        bool systemArrays = compilation.SystemArrayInstances.Contains(type);
        var arguments = ImmutableArray.CreateBuilder<HType>(given.Count);
        foreach (var argument in given)
            arguments.Add(systemArrays && TypeRelations.IsStructuralArray(argument) ? SystemArrayOf(argument, at) : TypeArgumentOf(argument, at));
        return arguments.MoveToImmutable();
    }

    /// <summary>
    /// Whether a generic type or type nested in a generic type is declared inside units/classes/records (not inside a routine or old-style object).
    /// </summary>
    static bool TemplateContainerNested(TypeSymbol definition)
    {
        for (var container = definition.Container; container is not null; container = container.Container)
            switch (container)
            {
                case UnitSymbol:
                    return true;
                case TypeSymbol { IsObject: false } outer when outer.TypeKind is TypeKind.Class or TypeKind.Record:
                    continue;
                default:
                    return false;
            }
        return false;
    }

    /// <summary>Fast non-recursive shape check before entering ClassTemplateName's speculative check.</summary>
    bool ClassTemplateShape(TypeSymbol definition) =>
        definition is { TypeKind: TypeKind.Class, TypeArguments.Count: 0, GenericDefinition: null, Original: null, IsObject: false, IsForward: false }
        && AllTypeParametersOf(definition).Count > 0
        && TemplateContainerNested(definition) && !IsCSharp(definition)
        && definition.BaseType is { } ancestor && !IsCSharp(TypeRelations.Root(ancestor)) && !TypeRelations.Root(ancestor).IsValuesRoot
        && !AllTypeParametersOf(definition).Any(parameter => parameter.Constraints.HasFlag(TypeConstraints.Constructor));

    /// <summary>
    /// The methods of a generic class that its template class names whatever its instance (ClassTemplateName, ClassInstanceTaken):
    /// its virtual methods and constructors, which the platform's pass makes with each instance and each New names, the methods its
    /// tables take for the interfaces it lists (ImplementingOwnMethods), its own methods that read a property implementing an
    /// interface (ImplementsTaken), its message methods (MessagesOf), its published methods (ClassMethods) and published properties'
    /// own accessors and stored methods (ClassTypeData), and, where the program uses System.Rtti, its RTTI-visible properties' own
    /// accessors and RTTI-visible invocable methods (ClassTemplateRtti); each a template, none generic.
    /// </summary>
    IEnumerable<RoutineSymbol> TemplateClassMethods(TypeSymbol definition)
    {
        var methods = OwnMethods(definition).Where(method => IsVirtualMethod(method)
                || method.RoutineKind == RoutineKind.Constructor && !IsClassSpecial(method)
                || method.MessageId is not null && method.Arity == 0)
            .Concat(ImplementingOwnMethods(definition))
            .Concat(ImplementsProperties(definition).Select(property => property.Reader).OfType<RoutineSymbol>().Where(reader => reader.Container == definition))
            .Concat(PublishedMethods(definition))
            .Concat(PublishedProperties(definition).SelectMany(property => PropertyRoutines(definition, property, includeStored: true))
                .Where(routine => routine.Container == definition));
        if (UsesRtti && !FromLibrary(definition) && RttiDeclared(definition))
            methods = methods
                .Concat(RttiVisibleProperties(definition).SelectMany(property => PropertyRoutines(definition, property, includeStored: false))
                    .Where(routine => routine.Container == definition))
                .Concat(RttiVisibleMethods(definition).Where(method => method.Container == definition && RttiInvocable(method)));
        return methods.Distinct<RoutineSymbol>(ReferenceEqualityComparer.Instance);
    }

    /// <summary>A property's reader, writer and (for published properties) stored method as their original definitions.</summary>
    IEnumerable<RoutineSymbol> PropertyRoutines(TypeSymbol definition, PropertySymbol property, bool includeStored)
    {
        if (property.Reader is RoutineSymbol reader) yield return OriginalOf(reader);
        if (property.Writer is RoutineSymbol writer) yield return OriginalOf(writer);
        if (includeStored && StoredSymbol(definition, property) is RoutineSymbol stored) yield return OriginalOf(stored);
    }

    /// <summary>
    /// Methods of template ancestors referenced by a generic class's published or System.Rtti properties (e.g., a protected
    /// property of TBase&lt;T&gt; promoted to published in TSub&lt;T&gt;): each must be a template and fit the instance.
    /// </summary>
    IEnumerable<RoutineSymbol> TemplateReferencedAncestorMethods(TypeSymbol definition)
    {
        var properties = PublishedProperties(definition).Select(p => (Property: p, Stored: true));
        if (UsesRtti && !FromLibrary(definition) && RttiDeclared(definition))
            properties = properties.Concat(RttiVisibleProperties(definition).Select(p => (Property: p, Stored: false)));
        return properties.SelectMany(entry => PropertyRoutines(definition, entry.Property, entry.Stored))
            .Where(routine => routine.Container != definition && ClassTemplateOwner(routine) is not null)
            .Distinct<RoutineSymbol>(ReferenceEqualityComparer.Instance);
    }

    /// <summary>A class's own methods, as it declares them.</summary>
    static IEnumerable<RoutineSymbol> OwnMethods(TypeSymbol definition) =>
        (definition.Members?.Symbols ?? []).OfType<RoutineSymbol>().Where(method => method.Container == definition);

    /// <summary>
    /// A generic class's template given up where one of its virtual methods or constructors is no template: the definition no template,
    /// its instances decided while it was taken as one and its methods decided again.
    /// </summary>
    void UndoClassTemplate(TypeSymbol definition, bool permanent = true)
    {
        if (classTemplates.TryGetValue(definition, out var oldName) && oldName is not null && !classDefinitions.ContainsKey(oldName))
            moduleNames.Remove(oldName);
        if (permanent) classTemplates[definition] = null;
        else classTemplates.Remove(definition);
        foreach (var instance in classTemplateInstances.Keys.Where(instance => CanonicalDefinitionOf(instance) == definition).ToList()) classTemplateInstances.Remove(instance);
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
            ForgetClassesHeld(routine);
            ForgetInterfacesHeld(routine);
            ForgetRecordsHeld(routine);
        }
    }

    /// <summary>
    /// Whether a generic class is of the kinds this step's template takes (this file's head): a definition of a unit or a program,
    /// lowered with its program, not of a unit given as a .nlib nor lowered for one, in a program that does not use System.Rtti; its
    /// ancestor a closed Pascal class or another template's class at its type parameters (TemplateAncestor), each interface of its
    /// line one its tables take (TemplateInterface) and each property delegating
    /// one a field's or a method's its thunks call (ImplementsTaken), no type parameter of the constructor constraint;
    /// no type, published member, message method or generic virtual method declared in it (ClassMethodKind takes its other methods,
    /// abstract methods, virtual class methods, virtual constructors, generic methods and class properties' static accessors among
    /// them; its class constructor and destructor each instance's own); each class variable of a closed type or of one of its type
    /// parameters, a generic global (Lowerer.RecordTemplates.cs' ClassVarTemplate); each field of one of its type parameters, of a
    /// dynamic array or a pointer of one (MadeField), or of a closed type whose release runs no code (QuietCounted).
    /// </summary>
    bool ClassTemplateKind(TypeSymbol definition)
    {
        var allParams = AllTypeParametersOf(definition);
        if (definition is not { TypeKind: TypeKind.Class, TypeArguments.Count: 0, GenericDefinition: null, Original: null, IsObject: false, IsForward: false }
            || allParams.Count == 0 || !TemplateContainerNested(definition) || IsCSharp(definition))
            return false;
        if (definition.BaseType is not { } ancestor || IsCSharp(TypeRelations.Root(ancestor)) || TypeRelations.Root(ancestor).IsValuesRoot) return false;
        // An ancestor made of its type parameters, another template's class at them (TemplateAncestor; TO-DO-PAS "Native Pascal:
        // Generic Classes as Templates, Step 3: Interfaces").
        if (Open(ancestor) && !TemplateAncestor(definition, ancestor)) return false;
        // Its interfaces and its ancestors', each one a template's tables take (TemplateInterface), and its properties that implement
        // one, each one it takes (ImplementsTaken; TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3: Interfaces").
        for (TypeSymbol? type = definition; type is not null; type = type.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            if (type.Interfaces.Any(listed => !TemplateInterface(definition, listed))) return false;
        if (ImplementsProperties(definition).Any(property => !ImplementsTaken(definition, property))) return false;
        // A type parameter of the constructor constraint: HNIR's new() takes a class that owns a constructor of no parameters, where
        // Pascal's takes every class, TObject's Create among its ancestors' (TypeParameterDefOf).
        if (allParams.Any(parameter => parameter.Constraints.HasFlag(TypeConstraints.Constructor))) return false;
        foreach (var member in definition.Members?.Symbols ?? [])
        {
            switch (member)
            {
                case TypeSymbol:
                    break;
                // A class variable, a generic global of a closed type or of one of its type parameters (Lowerer.RecordTemplates.cs'
                // ClassVarTemplate; TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 2: Class Variables and Class
                // Constructors").
                case FieldSymbol { IsClassVar: true } classVar:
                    if (classVar.Type is not { } classVarType
                        || (classVarType.TypeKind == TypeKind.TypeParameter ? !allParams.Contains(classVarType) : MadeOfTypeParameter(classVarType, 0)))
                        return false;
                    break;
                // A generic virtual method (which Delphi refuses, E2533); a message method (TO-DO-PAS "Native Pascal: Generic
                // Classes as Templates, Step 4: The Rest of the Information"), an abstract method, a virtual class method, a
                // virtual constructor, a generic method and a class property are the template's (ClassMethodKind); a class
                // constructor and a class destructor each instance's own, the frontend's, which its unit's class step calls
                // (Lowerer.ClassConstructors.cs' ClassStep).
                case RoutineSymbol method when method.Container == definition:
                    if (method.TypeParameters.Count > 0 && IsVirtualMethod(method) && method.IsClassMethod) return false;
                    if (method.MessageId is not null && !TemplateMessageMethod(definition, method)) return false;
                    break;
            }
        }
        foreach (var field in definition.Fields)
        {
            if (field.Type is not { } type || field.IsClassVar) return false;
            if (type.TypeKind == TypeKind.TypeParameter)
            {
                if (!allParams.Contains(type)) return false;
                continue;
            }
            if (MadeField(definition, field) is not null || TemplateInterfaceField(definition, field)
                || TemplateClassField(definition, field) || TemplateRecordField(definition, field)
                || TemplateArrayField(definition, field) || TemplateProceduralField(definition, field)
                || RecordNestedPlain(type) == definition) continue;
            if (MadeOfTypeParameter(type, 0) || !ClassFieldTaken(type, 0)) return false;
        }
        // Published properties and System.Rtti members (Step 4: The Rest of the Information).
        foreach (var property in PublishedProperties(definition))
            if (!TemplatePublishedProperty(definition, property)) return false;
        if (UsesRtti && RttiDeclared(definition))
        {
            foreach (var field in RttiVisibleFields(definition))
                if (!TemplateRttiType(definition, field.Type)) return false;
            foreach (var property in RttiVisibleProperties(definition))
                if (!TemplateRttiType(definition, property.Type)
                    || !TemplatePropertyAccessor(definition, property.Reader)
                    || !TemplatePropertyAccessor(definition, property.Writer))
                    return false;
            foreach (var method in RttiVisibleMethods(definition))
                if (!TemplateRttiMethod(definition, method)) return false;
        }
        return true;
    }

    /// <summary>Whether a generic class's own declaration is in a program unit whose members System.Rtti describes (DescribeType).</summary>
    bool RttiDeclared(TypeSymbol definition) => definition.Unit is { View: null } unit && !compilation.IsLibraryUnit(unit);

    /// <summary>A class's own fields visible to System.Rtti under its {$RTTI} settings.</summary>
    static IEnumerable<FieldSymbol> RttiVisibleFields(TypeSymbol definition)
    {
        var visible = RttiVisibilities(definition, CompilerSettings.RttiFields);
        return definition.Fields.Where(field => visible[VisibilityOf(field)] && field.Type is not null);
    }

    /// <summary>A class's own properties visible to System.Rtti under its {$RTTI} settings.</summary>
    static IEnumerable<PropertySymbol> RttiVisibleProperties(TypeSymbol definition)
    {
        var visible = RttiVisibilities(definition, CompilerSettings.RttiProperties);
        return (definition.Members?.Symbols ?? []).OfType<PropertySymbol>()
            .Where(property => property.Parameters.Count == 0 && !property.IsClassProperty && property.Type is not null && visible[VisibilityOf(property)]);
    }

    /// <summary>A class's own methods visible to System.Rtti under its {$RTTI} settings.</summary>
    static IEnumerable<RoutineSymbol> RttiVisibleMethods(TypeSymbol definition)
    {
        var visible = RttiVisibilities(definition, CompilerSettings.RttiMethods);
        return (definition.Members?.Symbols ?? []).OfType<RoutineSymbol>()
            .Where(method => method.Arity == 0 && !method.IsUnimplementedPartial && method.RoutineKind != RoutineKind.Operator
                && !(method.IsClassMethod && method.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor)
                && visible[VisibilityOf(method)]);
    }

    /// <summary>Whether Invoker writes an invoker function for a method (not an interface's, no array of const, no closed managed record).</summary>
    bool RttiInvocable(RoutineSymbol method) =>
        InterfaceOwner(method) is null && !IsManaged(method.ReturnType)
        && !method.Parameters.Any(parameter => parameter.Type is { } type && (TypeRelations.Root(type).TypeKind == TypeKind.ArrayOfConst || IsManaged(type)));

    /// <summary>
    /// Whether a type appearing in a generic class template's System.Rtti metadata (field, property, method parameter or return)
    /// can be described by TemplateRttiTypeInfo and lowered in the template's RTTI helpers: null, a closed type, one of the
    /// class's type parameters, TArray&lt;T&gt; of one, the class itself, or another already-defined template class at its type
    /// parameters or closed types.
    /// </summary>
    bool TemplateRttiType(TypeSymbol definition, TypeSymbol? type)
    {
        if (type is null || !Open(type)) return true;
        var allParams = AllTypeParametersOf(definition);
        if (type.TypeKind == TypeKind.TypeParameter) return allParams.Contains(type);
        if (IsSystemArray(type) && type.TypeArguments[0] is { TypeKind: TypeKind.TypeParameter } elem && allParams.Contains(elem)) return true;
        if (type == definition) return true;
        return type is { TypeKind: TypeKind.Class, IsDistinctClass: false } && CanonicalDefinitionOf(type) is { } generic && generic != definition
            && AllTypeArgumentsOf(type).All(argument => argument.TypeKind == TypeKind.TypeParameter ? allParams.Contains(argument) : !Open(argument))
            && ClassTemplateName(generic) is { } name && classDefinitions.ContainsKey(name);
    }

    /// <summary>Whether a generic class's published property is one its template class's ClassTypeData lowers.</summary>
    bool TemplatePublishedProperty(TypeSymbol definition, PropertySymbol property) =>
        property.Type is { } type && (!Open(type) || type.TypeKind == TypeKind.TypeParameter && AllTypeParametersOf(definition).Contains(type))
        && TemplatePropertyAccessor(definition, property.Reader)
        && TemplatePropertyAccessor(definition, property.Writer)
        && TemplatePropertyAccessor(definition, StoredSymbol(definition, property));

    /// <summary>Whether a property's reader, writer or stored symbol is one a template class's getter/setter/stored helper lowers.</summary>
    bool TemplatePropertyAccessor(TypeSymbol definition, Symbol? accessor) => accessor switch
    {
        null => true,
        FieldSymbol { IsClassVar: false } => true,
        FieldSymbol { IsClassVar: true, Type: { } classVarType } field => field.Container == definition
            ? classVarType.TypeKind == TypeKind.TypeParameter && AllTypeParametersOf(definition).Contains(classVarType) || !MadeOfTypeParameter(classVarType, 0)
            : !Open(classVarType) && field.Container is TypeSymbol holder && !Open(holder),
        RoutineSymbol routine => routine.TypeParameters.Count == 0
            && (OriginalOf(routine).Container == definition
                || routine.Container is TypeSymbol holder && (!Open(holder) || ClassTemplateOwner(OriginalOf(routine)) is not null)),
        _ => false,
    };

    /// <summary>Whether a generic class's message method is one its template class's MessagesOf lowers.</summary>
    bool TemplateMessageMethod(TypeSymbol definition, RoutineSymbol method) =>
        method.Arity == 0 && (method.Parameters.Count != 1 || method.Parameters[0] is not { Modifier: ParameterModifier.Var or ParameterModifier.Out } parameter
            || parameter.Type is null || !Open(parameter.Type)
            || parameter.Type.TypeKind == TypeKind.TypeParameter && AllTypeParametersOf(definition).Contains(parameter.Type));

    /// <summary>Whether a generic class's System.Rtti-visible method is one its template class's ClassTemplateRtti lowers.</summary>
    bool TemplateRttiMethod(TypeSymbol definition, RoutineSymbol method)
    {
        var returnType = method.RoutineKind == RoutineKind.Constructor ? definition : method.ReturnType;
        if (!TemplateRttiType(definition, returnType)) return false;
        foreach (var parameter in method.Parameters)
        {
            var rttiType = parameter.Type is not null && TypeRelations.Root(parameter.Type).TypeKind == TypeKind.ArrayOfConst ? null
                : IsOpenArray(parameter.Type) ? TypeRelations.Root(parameter.Type!).ElementType : parameter.Type;
            if (!TemplateRttiType(definition, rttiType)) return false;
        }
        return true;
    }

    /// <summary>
    /// Whether a generic class's ancestor made of its type parameters is one its template class takes as its Base (ClassTemplateKind;
    /// TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3: Interfaces"): another generic class's instance (TBase&lt;T&gt;
    /// of TSub&lt;T&gt; = class(TBase&lt;T&gt;), TBase&lt;V&gt; of TPair&lt;K, V&gt;), each argument one of the class's type
    /// parameters or a closed type, whose definition is a template defined already (not one whose check is under way, which could be
    /// given up after), the template class at those arguments its Base (DefineClassTemplate, BaseTypeArguments); not a class whose
    /// instances may have a class step (ClassStepAtInstances), which an instance of the class would not start, as a template holds none.
    /// </summary>
    bool TemplateAncestor(TypeSymbol definition, TypeSymbol ancestor)
    {
        var allParams = AllTypeParametersOf(definition);
        var root = TypeRelations.Root(ancestor);
        if (root is not { TypeKind: TypeKind.Class, IsDistinctClass: false } || CanonicalDefinitionOf(root) is not { } generic || generic == definition)
            return false;
        return AllTypeArgumentsOf(root).All(argument => argument.TypeKind == TypeKind.TypeParameter ? allParams.Contains(argument) : HeldArgumentIn(argument, allParams, 0))
            && ClassTemplateName(generic) is not null;
    }

    /// <summary>
    /// The generic class whose template a field or a method of an ancestor made of its type parameters belongs to, by that ancestor
    /// (TBase&lt;T&gt; in TSub&lt;T&gt;'s and TSubSub&lt;T&gt;'s methods; TemplateAncestor): the class whose type parameters the
    /// ancestor's arguments are, a template, the ancestor in its line; null for any other class.
    /// </summary>
    TypeSymbol? TemplateDescendant(TypeSymbol ancestor)
    {
        if (ancestor is not { TypeKind: TypeKind.Class } || CanonicalDefinitionOf(ancestor) is null) return null;
        var args = AllTypeArgumentsOf(ancestor);
        if (args.FirstOrDefault(argument => argument.TypeKind == TypeKind.TypeParameter)?.Container is not TypeSymbol paramOwner) return null;
        // Check paramOwner itself and any nested template class inside it.
        if (paramOwner is { TypeKind: TypeKind.Class, GenericDefinition: null } && ClassTemplateName(paramOwner) is not null)
            for (var type = paramOwner.BaseType; type is not null; type = type.BaseType)
                if (ReferenceEquals(ClassRoot(type), ancestor)) return paramOwner;
        foreach (var member in paramOwner.Members?.Symbols ?? [])
            if (member is TypeSymbol { TypeKind: TypeKind.Class, GenericDefinition: null } nested && ClassTemplateName(nested) is not null)
                for (var type = nested.BaseType; type is not null; type = type.BaseType)
                    if (ReferenceEquals(ClassRoot(type), ancestor)) return nested;
        return null;
    }

    /// <summary>
    /// Whether an interface a generic class or one of its ancestors lists is one a template class's tables take (ClassTemplateKind;
    /// TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3: Interfaces"): a Native Pascal interface of the program or its
    /// units, its ancestors' too, closed (no instance made of the class's type parameters, IFoo&lt;T&gt;, whose interface would be a
    /// template too: the draft's part 5), not a COM interface (whose tables' queries, views and pointers are made per class,
    /// Lowerer.Com.cs' WithComQuery), a dispinterface, a C# interface or a reference to type (Lowerer.ReferenceInterfaces.cs); none
    /// declaring a generic method (Convert&lt;T&gt;), whose instances' implementations a closed class takes as their instances are
    /// named (Lowerer.Generics.cs' GenericInterfaceMethod, lateImplementations).
    /// </summary>
    bool TemplateInterface(TypeSymbol classDef, TypeSymbol listed)
    {
        if (IsReferenceType(TypeRelations.Root(listed))) return false;
        for (TypeSymbol? type = TypeRelations.Root(listed); type is not null; type = InterfaceParent(type))
        {
            if (type.TypeKind != TypeKind.Interface || IsComInterface(type) || TypeLayout.IsDispinterface(type) || IsCSharp(type))
                return false;
            if (Open(type))
            {
                var allParams = AllTypeParametersOf(classDef);
                if (CanonicalDefinitionOf(type) is not { } generic
                    || !AllTypeArgumentsOf(type).All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : HeldArgumentIn(arg, allParams, 0))
                    || InterfaceTemplateName(generic) is null)
                    return false;
            }
        }
        return true;
    }

    /// <summary>
    /// A class's own properties that implement an interface (Lowerer.Delegation.cs' DelegationsOf), found by their declarations, so
    /// that no getter is lowered before the class is decided (ClassTemplateKind).
    /// </summary>
    static IEnumerable<PropertySymbol> ImplementsProperties(TypeSymbol definition) =>
        (definition.Members?.Symbols ?? []).OfType<PropertySymbol>().Where(property => property.Container == definition
            && property.Declaration is PropertyDeclarationSyntax declaration
            && declaration.Specifiers.Any(specifier => specifier.Keyword.Text.Equals("implements", StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// Whether a generic class's property that implements an interface is one its template class takes (ClassTemplateKind; TO-DO-PAS
    /// "Native Pascal: Generic Classes as Templates, Step 3: Interfaces"): an object's, without parameters, of a closed or template
    /// class or interface type, read by a field of the object or by a method without parameters, the class's own a template too
    /// (TemplateClassMethods), so that its delegating thunks and its getter are the template class's at each instance
    /// (Lowerer.Delegation.cs' DelegateFunction, DelegationsFor).
    /// </summary>
    bool ImplementsTaken(TypeSymbol classDef, PropertySymbol property)
    {
        var allParams = AllTypeParametersOf(classDef);
        return !property.IsClassProperty && property.Parameters.Count == 0 && property.Type is { } type
            && (IsClassType(type) && (!Open(type) || CanonicalDefinitionOf(type) is { } cg
                    && AllTypeArgumentsOf(type).All(a => a.TypeKind == TypeKind.TypeParameter ? allParams.Contains(a) : HeldArgumentIn(a, allParams, 0))
                    && ClassTemplateName(cg) is not null)
                || IsInterfaceType(type) && (!Open(type) || TemplateInterface(classDef, type)))
            && property.Reader is FieldSymbol { IsClassVar: false } or RoutineSymbol { Parameters.Count: 0, TypeParameters.Count: 0 };
    }

    /// <summary>
    /// A generic class's own methods that its tables take for the interfaces it lists (ImplementationsOf: the method of a resolution
    /// clause or of the name, from the class up, strict or not), each a template where the class is one (ClassTemplateName), and at
    /// each instance its template's (ClassInstanceTaken), the class's tables naming its function or its thunk (Lowerer.Interfaces.cs'
    /// ImplementingFunction); an interface an ancestor lists, and none the class lists itself, takes the ancestor's.
    /// </summary>
    IEnumerable<RoutineSymbol> ImplementingOwnMethods(TypeSymbol definition)
    {
        var found = new HashSet<RoutineSymbol>(ReferenceEqualityComparer.Instance);
        foreach (var listed in definition.Interfaces.Select(TypeRelations.Root))
            for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
                foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                    if (symbol is RoutineSymbol { Arity: 0 } method)
                        foreach (bool strict in (bool[])[false, true])
                            if (ImplementingMethod(definition, listed, declaring, method, strict) is { } implementing && implementing.Container == definition)
                                found.Add(implementing);
        return found;
    }

    /// <summary>
    /// A generic class's template class (this file's head): its ClassDef with its type parameters and fields, its ancestor's class as
    /// its Base, its runtime name pattern and its generic type information (ClassTemplateTypeInfo); its virtual methods lowered as
    /// templates with it, as a closed class's are with it (DefineClass).
    /// </summary>
    void DefineClassTemplate(TypeSymbol definition, string name)
    {
        if (FromLibrary(definition) && definition.Unit!.Library!.Code.Classes.FirstOrDefault(c => c.Name == name) is { } libClass)
        {
            classNames[definition] = name;
            classes.Add(libClass);
            classDefinitions[name] = libClass;
            classTypeInfos[name] = libClass.TypeInfo ?? ("$typeinfo$" + name);
            libraryTemplateClasses.Add(name);
            return;
        }
        definingClasses++;
        definingClassTemplates++;
        try
        {
            classNames[definition] = name;
            var at = definition.Declaration;
            var baseType = ClassTypeOf(definition.BaseType!, at);
            var typeParameters = ImmutableArray.CreateRange(AllTypeParametersOf(definition).Select(parameter => TypeParameterDefOf(parameter, parameter.Declaration ?? at)));
            var fields = ImmutableArray.CreateBuilder<Field>(definition.Fields.Count);
            foreach (var field in definition.Fields)
            {
                var fieldAt = field.Declaration ?? at;
                fields.Add(new Field(field.Name, TemplateFieldType(definition, field) ?? SlotType(field, field.Type, fieldAt)));
                // A [Weak] reference is given up when the object is freed by the template class's HNIR destructor (Lowerer.WeakReferences.cs).
                if (IsUncounted(field, out bool weak) && weak)
                {
                    weakFields.Add((name, field.Name));
                    SystemFunction("_WeakAssign");
                }
                // A closed field of a record or a static array: its struct's finalizer where it has one, as DefineClass makes it.
                if (field.Type is { } fieldType && fieldType.TypeKind != TypeKind.TypeParameter && MadeField(definition, field) is null
                    && TypeRelations.Root(fieldType).TypeKind is TypeKind.Record or TypeKind.Array)
                    FinalizedElement(fieldType, Lower(fieldType, fieldAt), fieldAt);
            }
            var global = "$typeinfo$" + name;
            // Its interfaces and their implementations, its ancestors' included, and its tables' slots, as a closed class's
            // (DefineClass): each method's function, a virtual one's the function the class owns, another's thunk, an instance
            // function the class owns calling the method's template with the class's type parameters (Lowerer.Interfaces.cs'
            // ImplementingFunction), which the platform's pass makes with each instance (TO-DO-PAS "Native Pascal: Generic Classes
            // as Templates, Step 3: Interfaces"). No COM interface is in its line (TemplateInterface), so none is added to them.
            var (interfaces, constructedInterfaces, implementations, slots) = WithComQuery(name, baseType.Name, ImplementationsOf(definition, at), ListedSlots(definition, at));
            var made = new ClassDef(name, baseType.Name, fields.MoveToImmutable(), interfaces)
            {
                Span = SpanOf(at), RuntimeName = RuntimeNamePatternOf(definition), Sealed = definition.IsSealed, Counted = definition.IsCountedClass, TypeParameters = typeParameters,
                BaseTypeArguments = baseType.TypeArguments, ConstructedInterfaces = constructedInterfaces, TypeInfo = global, Implementations = implementations,
                Slots = [.. interfaces.Where(slots.ContainsKey).Select(i => new InterfaceSlot(i, slots[i]))],
            };
            classes.Add(made);
            classDefinitions[name] = made;
            classTypeInfos[name] = global;
            ClassTemplateTypeInfo(definition, name, global, typeParameters, at);
            foreach (var method in OwnMethods(definition))
                if (IsVirtualMethod(method) && (method.Arity == 0 || IsGenericVirtualTemplate(method)) || method.MessageId is not null && method.Arity == 0)
                    FunctionOf(method);
            LowerGenericMethods(definition);
        }
        finally
        {
            definingClasses--;
            definingClassTemplates--;
        }
    }

    /// <summary>
    /// How many generic classes' template classes are being defined (DefineClassTemplate): while one is, an instance at type parameters,
    /// its ancestor's (TemplateAncestor) and its ancestor's methods' that its tables name, is the template's class at them, as in a
    /// template (ClassTemplateInstance).
    /// </summary>
    int definingClassTemplates;

    /// <summary>Whether a field of a generic class holds another template class (or nested template class) at arguments made of the class's type parameters.</summary>
    bool TemplateClassField(TypeSymbol definition, FieldSymbol field)
    {
        if (field.Type is not { } type) return false;
        var root = TypeRelations.Root(type);
        if (root is not { TypeKind: TypeKind.Class, IsDistinctClass: false } || root == definition) return false;
        if (CanonicalDefinitionOf(root) is not { } generic) return false;
        var args = AllTypeArgumentsOf(root);
        if (!args.Any(Open)) return false;
        var allParams = AllTypeParametersOf(definition);
        return args.All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : HeldArgumentIn(arg, allParams, 0))
            && ClassTemplateName(generic) is not null;
    }

    /// <summary>Whether a field of a generic class holds a template generic record (or nested template record) at arguments made of the class's type parameters.</summary>
    bool TemplateRecordField(TypeSymbol definition, FieldSymbol field)
    {
        if (field.Type is not { } type) return false;
        var root = TypeRelations.Root(type);
        if (root is not { TypeKind: TypeKind.Record, IsObject: false }) return false;
        if (CanonicalDefinitionOf(root) is not { } generic) return false;
        var args = AllTypeArgumentsOf(root);
        if (!args.Any(Open)) return false;
        var allParams = AllTypeParametersOf(definition);
        return args.All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : HeldArgumentIn(arg, allParams, 0))
            && RecordTemplateName(generic) is not null;
    }

    /// <summary>Whether a field of a generic class holds a dynamic array of a template class, record, interface, or closed type declared inline.</summary>
    bool TemplateArrayField(TypeSymbol definition, FieldSymbol field)
    {
        if (field.Type is not { } type || TypeRelations.Root(type) is not { TypeKind: TypeKind.DynamicArray, ElementType: { } element }) return false;
        if (element.TypeKind == TypeKind.TypeParameter) return false;
        if (!Open(element)) return ClassFieldTaken(element, 0);
        return HeldArgumentIn(element, AllTypeParametersOf(definition), 0);
    }

    /// <summary>Whether a field of a generic class holds a generic procedural type at arguments made of the class's type parameters (FCompare: TComparison&lt;T&gt;, F: TFunc&lt;TDuo&lt;T&gt;&gt;).</summary>
    bool TemplateProceduralField(TypeSymbol definition, FieldSymbol field)
    {
        if (field.Type is not { } type || !Open(type) || !TemplateProcedural(type)) return false;
        var allParams = AllTypeParametersOf(definition);
        return AllTypeArgumentsOf(type).All(arg => arg.TypeKind == TypeKind.TypeParameter ? allParams.Contains(arg) : HeldArgumentIn(arg, allParams, 0));
    }

    /// <summary>A generic class's field of one of its type parameters, or of a dynamic array, pointer, class, record, interface or procedural type of them; null for a closed one.</summary>
    HType? TemplateFieldType(TypeSymbol definition, FieldSymbol field)
    {
        if (field.Type is { TypeKind: TypeKind.TypeParameter } parameter) return new TypeParameterType(parameter.Name);
        if (MadeField(definition, field) is { } element) return MadeFieldType(field.Type!, element);
        var at = field.Declaration ?? definition.Declaration;
        if (TemplateClassField(definition, field)) return ClassTypeOf(field.Type!, at);
        if (TemplateRecordField(definition, field)) return RecordTemplateInstance(TypeRelations.Root(field.Type!), at);
        if (TemplateArrayField(definition, field)) return new ArrayType(Lower(TypeRelations.Root(field.Type!).ElementType!, at));
        if (TemplateProceduralField(definition, field)) return Lower(field.Type!, at);
        return null;
    }

    /// <summary>A generic class's type parameters (outer first, then own) as HNIR's types.</summary>
    static ImmutableArray<HType> OwnTypeArguments(TypeSymbol definition) =>
        [.. AllTypeParametersOf(definition).Select(parameter => (HType)new TypeParameterType(parameter.Name))];

    /// <summary>
    /// A generic class's type information (this file's head): a generic global of System's _TTypeInfo of its type parameters,
    /// $typeinfo$Unit.TBox&lt;T&gt;, whose generic initializer fills an instance's information as TypeInfoGlobal's initializer fills a
    /// closed class's: _InitTypeInfo with the instance's runtime name (TypeName of the class at its type parameters), ClassTypeData
    /// with its handle, ancestor, unit name and published properties, methods and fields, and, where the program uses System.Rtti,
    /// its generic _TRtti table (ClassTemplateRtti; TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 4: The Rest of the
    /// Information"). Listed among the data initializers before $init, which the platform's pass lists for each instantiation; and
    /// the module's generic entry of the class at its type parameters, its kind tkClass and its name the definition's entry name
    /// (Unit.TBox&lt;{0:d}&gt;), which a fact of an instance matches.
    /// </summary>
    void ClassTemplateTypeInfo(TypeSymbol definition, string name, string global, ImmutableArray<TypeParameterDef> typeParameters, SyntaxNode? at)
    {
        quietUses++;
        var savedCurrent = current;
        var initContextLocal = new FunctionContext(null);
        current = initContextLocal;
        try
        {
            var arguments = OwnTypeArguments(definition);
            var self = new ClassType(name) { TypeArguments = arguments };
            var initializer = "$typeinfo.init$" + name;
            globals.Add(new Global(global, Lower(SystemTypeSymbol("_TTypeInfo"), at)) { Span = SpanOf(at), TypeParameters = typeParameters, Initializer = initializer });
            var address = new AddressOf(new GlobalRef(global) { TypeArguments = arguments });
            var kinds = SystemTypeSymbol("TTypeKind");
            var kind = KindOf(definition) ?? "tkUnknown";
            var ordinal = kinds.EnumMembers.First(member => member.Name == kind).Value!;
            usesStrings = true;
            var statements = new List<Stmt>
            {
                new ExprStmt(SystemCall("_InitTypeInfo", address, ConstantValue(ordinal, Lower(kinds, at), at), new TypeName(self), new Const(0L, HType.I64),
                    new Const(0L, HType.I64), new Const("", HType.String))) { Span = SpanOf(at) },
            };
            ClassTypeData(definition, global, at, statements, typeParameters, arguments);
            if (UsesRtti)
                ClassTemplateRtti(definition, name, self, global, typeParameters, arguments, at, statements);
            functions.Add(new Function(initializer, FunctionKind.Static, null, [], HType.Void, [.. initContextLocal.Locals], new H.Block([.. statements]))
            {
                Span = SpanOf(at), NoInline = true, TypeParameters = typeParameters,
            });
            classInfoInitializers.Add(initializer);
            typeInfoInitializers.Add(initializer);
            typeInfoEntries.Add(new TypeInfoEntry(self) { Global = global, Kind = (int)(long)ordinal, Name = EntryNameOf(definition), TypeParameters = typeParameters });
        }
        finally
        {
            current = savedCurrent;
            quietUses--;
        }
    }

    /// <summary>
    /// A type's information's address as System's _PTypeInfo for a template class's published property or System.Rtti metadata:
    /// of a type parameter or TArray&lt;T&gt; of one, HNIR's TypeFact(TypeInfo), which the platform's pass resolves per instance;
    /// of any other type, RttiTypeInfo (its entry's fact).
    /// </summary>
    Expr TemplateRttiTypeInfo(TypeSymbol? type, SyntaxNode? at)
    {
        var pointer = Lower(SystemTypeSymbol("_PTypeInfo"), at);
        if (type is { TypeKind: TypeKind.TypeParameter })
        {
            usesTypeFacts = true;
            return new H.Convert(new TypeFact(TypeFactKind.TypeInfo, new TypeParameterType(type.Name)) { Span = SpanOf(at) }, pointer);
        }
        if (type is not null && IsSystemArray(type) && type.TypeArguments[0] is { TypeKind: TypeKind.TypeParameter } elem)
        {
            usesTypeFacts = true;
            return new H.Convert(new TypeFact(TypeFactKind.TypeInfo, new ArrayType(new TypeParameterType(elem.Name))) { Span = SpanOf(at) }, pointer);
        }
        return RttiTypeInfo(type, at);
    }

    /// <summary>
    /// A type parameter's System.TypInfo TOrdType / TFloatType sub-kind by its HNIR form (TypeFact(Form)), folded to a constant
    /// by the specialization pass for a published property of type T (Lowerer.PublishedProperties.cs).
    /// </summary>
    Expr SubKindByForm(HType type)
    {
        usesTypeFacts = true;
        var form = new TypeFact(TypeFactKind.Form, type);
        (int Form, int Sub)[] map =
        [
            (TypeForms.Primitive + (int)PrimitiveKind.U8, 1),
            (TypeForms.Primitive + (int)PrimitiveKind.Bool, 1),
            (TypeForms.Primitive + (int)PrimitiveKind.I16, 2),
            (TypeForms.Primitive + (int)PrimitiveKind.U16, 3),
            (TypeForms.Primitive + (int)PrimitiveKind.Char, 3),
            (TypeForms.Primitive + (int)PrimitiveKind.I32, 4),
            (TypeForms.Primitive + (int)PrimitiveKind.U32, 5),
            (TypeForms.Primitive + (int)PrimitiveKind.F64, 1),
            (TypeForms.Enum + (int)PrimitiveKind.U8, 1),
            (TypeForms.Enum + (int)PrimitiveKind.I16, 2),
            (TypeForms.Enum + (int)PrimitiveKind.U16, 3),
            (TypeForms.Enum + (int)PrimitiveKind.I32, 4),
            (TypeForms.Enum + (int)PrimitiveKind.U32, 5),
        ];
        Expr sub = Int(0);
        for (int i = map.Length - 1; i >= 0; i--)
            sub = new Conditional(new Binary(BinaryOp.Eq, form, Int(map[i].Form)), Int(map[i].Sub), sub);
        return sub;
    }

    /// <summary>
    /// A generic class template's System.Rtti table, filled in its generic type information initializer (ClassTemplateTypeInfo;
    /// TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 4: The Rest of the Information"): a generic _TRtti global
    /// ($rtti$Unit.TBox&lt;T&gt;) filled by _RttiType, _RttiField, _RttiProperty, _RttiMethod and _RttiParameter, guarded by
    /// _RttiDescribed, with generic copy, clear, field-address, property-access and invoker helpers taking the class's type
    /// parameters, which the platform's pass specializes with each instance.
    /// </summary>
    void ClassTemplateRtti(TypeSymbol definition, string name, ClassType self, string infoGlobal, ImmutableArray<TypeParameterDef> typeParameters,
        ImmutableArray<HType> arguments, SyntaxNode? at, List<Stmt> statements)
    {
        var savedRttiType = rttiType;
        var savedRttiFunctions = rttiFunctions;
        rttiType = name;
        rttiFunctions = 0;
        try
        {
            var rtti = "$rtti$" + name;
            globals.Add(new Global(rtti, Lower(SystemTypeSymbol("_TRtti"), at)) { Span = SpanOf(at), TypeParameters = typeParameters });
            var infoType = Lower(SystemTypeSymbol("_PTypeInfo"), at);
            var info = new H.Convert(new AddressOf(new GlobalRef(infoGlobal) { TypeArguments = arguments }), infoType);
            var table = new H.Convert(new AddressOf(new GlobalRef(rtti) { TypeArguments = arguments }), Lower(SystemTypeSymbol("_PRtti"), at));
            bool declared = RttiDeclared(definition);
            int flags = declared ? 1 : 0;
            Expr parent = DescribedAncestor(definition) is { } ancestor ? RttiTypeInfo(ancestor, at) : new H.Convert(NullConstant, infoType);
            var classType = Lower(SystemTypeSymbol("TClass"), at);
            Expr reference = AsTClass(new ClassHandle(name) { TypeArguments = arguments }, definition, classType);
            var pointerType = new PointerType(self);
            var copy = RttiFunction("copy", "_TRttiCopy", (parameters, types, _) =>
                [new Assign(new Deref(new H.Convert(parameters[0], pointerType)), new Deref(new H.Convert(parameters[1], pointerType)))], typeParameters: typeParameters);
            var clear = RttiFunction("clear", "_TRttiClear", (parameters, types, _) =>
                [new Assign(new Deref(new H.Convert(parameters[0], pointerType)), new Default(self))], typeParameters: typeParameters);
            Expr qualified = new Binary(BinaryOp.Add, new Const((definition.Unit?.Name ?? "System") + ".", HType.String), new TypeName(self));
            Expr attributes = declared ? AttributesOf(TypeAttributeListsOf(definition, at), at) : NullConstant;
            var rttiStatements = new List<Stmt>
            {
                new ExprStmt(SystemCall("_RttiType", info, table, qualified, new H.Convert(new SizeOf(self), HType.I32), Int(flags), Int(0), Int(0),
                    RttiDelegate(copy, "_TRttiCopy", arguments), RttiDelegate(clear, "_TRttiClear", arguments), parent, new H.Convert(NullConstant, infoType),
                    reference, attributes)),
            };
            if (declared)
            {
                foreach (var field in RttiVisibleFields(definition))
                {
                    var fieldAt = field.Declaration ?? at!;
                    var address = RttiFunction("field", "_TRttiAddress", (parameters, types, returns) =>
                        [new Return(new H.Convert(new AddressOf(FieldOf(InstanceOf(definition, parameters[0], types[0], fieldAt), definition, field, fieldAt)), returns))],
                        typeParameters: typeParameters);
                    rttiStatements.Add(new ExprStmt(SystemCall("_RttiField", table, new Const(field.Name, HType.String), TemplateRttiTypeInfo(field.Type, fieldAt),
                        new Const((byte)VisibilityOf(field), HType.U8), new H.FieldOffset(self, field.Name) { Span = SpanOf(fieldAt) },
                        RttiDelegate(address, "_TRttiAddress", arguments), AttributesOf(AttributeListsOf(field.Declaration), fieldAt))));
                }
                foreach (var property in RttiVisibleProperties(definition))
                {
                    var propertyAt = property.Declaration ?? at!;
                    rttiStatements.Add(new ExprStmt(SystemCall("_RttiProperty", table, new Const(property.Name, HType.String), TemplateRttiTypeInfo(property.Type, propertyAt),
                        new Const((byte)VisibilityOf(property), HType.U8),
                        PropertyAccess(definition, property, write: false, propertyAt, typeParameters: typeParameters, typeArguments: arguments),
                        PropertyAccess(definition, property, write: true, propertyAt, typeParameters: typeParameters, typeArguments: arguments),
                        AttributesOf(AttributeListsOf(property.Declaration), propertyAt))));
                }
                foreach (var method in RttiVisibleMethods(definition))
                {
                    var methodAt = method.Declaration ?? at!;
                    int methodKind = method.RoutineKind switch
                    {
                        RoutineKind.Constructor => 2,
                        RoutineKind.Destructor => 3,
                        _ => (method.IsClassMethod ? 4 : 0) + (method.ReturnType is null ? 0 : 1),
                    };
                    int methodFlags = (method.IsClassMethod ? 1 : 0) | (method.IsStatic ? 2 : 0) | (IsVirtualMethod(method) ? 4 : 0);
                    var returnType = method.RoutineKind == RoutineKind.Constructor ? definition : method.ReturnType;
                    Expr invoke = Invoker(definition, method, methodAt, typeParameters) is { } invoker ? RttiDelegate(invoker, "_TRttiInvoke", arguments) : NullConstant;
                    rttiStatements.Add(new ExprStmt(SystemCall("_RttiMethod", table, new Const(method.Name, HType.String), new Const((byte)methodKind, HType.U8),
                        new Const((byte)VisibilityOf(method), HType.U8), new Const((byte)methodFlags, HType.U8), TemplateRttiTypeInfo(returnType, methodAt), invoke,
                        AttributesOf(AttributeListsOf(method.Declaration), methodAt))));
                    foreach (var parameter in method.Parameters)
                    {
                        int parameterFlags = parameter.Modifier switch
                        {
                            ParameterModifier.Var => 1,
                            ParameterModifier.Const => 2,
                            ParameterModifier.ConstRef => 2 | 16,
                            ParameterModifier.Out => 32,
                            _ => 0,
                        } | (IsOpenArray(parameter.Type) ? 4 : 0);
                        var parameterType = IsOpenArray(parameter.Type) ? TypeRelations.Root(parameter.Type!).ElementType : parameter.Type;
                        if (parameter.Type is not null && TypeRelations.Root(parameter.Type).TypeKind == TypeKind.ArrayOfConst) parameterType = null;
                        rttiStatements.Add(new ExprStmt(SystemCall("_RttiParameter", table, new Const(parameter.Name, HType.String),
                            TemplateRttiTypeInfo(parameterType, methodAt), new Const((byte)parameterFlags, HType.U8))));
                    }
                }
            }
            var notDescribed = new Binary(BinaryOp.Eq, SystemCall("_RttiDescribed", info), new Const(false, HType.Bool));
            statements.Add(new If(notDescribed, new H.Block([.. rttiStatements]), null));
        }
        finally
        {
            rttiType = savedRttiType;
            rttiFunctions = savedRttiFunctions;
        }
    }

    /// <summary>
    /// Ensures the types referenced by a generic class template instance's System.Rtti metadata (its type arguments, ancestor,
    /// and substituted fields, properties and methods) have their TypeInfo entries and System.Rtti tables queued.
    /// </summary>
    void QueueTemplateRtti(TypeSymbol root, SyntaxNode? at)
    {
        if (!UsesRtti) return;
        void QueueType(TypeSymbol? type, SyntaxNode? where)
        {
            if (type is null || Open(type) || type.TypeKind is TypeKind.TypeParameter or TypeKind.Error || KindOf(type) is null) return;
            TypeInfoGlobal(type, where);
            QueueRtti(type);
        }
        foreach (var argument in AllTypeArgumentsOf(root)) QueueType(argument, at);
        if (DescribedAncestor(root) is { } ancestor) QueueType(ancestor, at);
        if (!RttiDeclared(root)) return;
        foreach (var field in RttiVisibleFields(root)) QueueType(field.Type, field.Declaration ?? at);
        foreach (var property in RttiVisibleProperties(root)) QueueType(property.Type, property.Declaration ?? at);
        foreach (var method in RttiVisibleMethods(root))
        {
            var methodAt = method.Declaration ?? at;
            QueueType(method.RoutineKind == RoutineKind.Constructor ? root : method.ReturnType, methodAt);
            foreach (var parameter in method.Parameters)
            {
                if (parameter.Type is not null && TypeRelations.Root(parameter.Type).TypeKind == TypeKind.ArrayOfConst) continue;
                QueueType(IsOpenArray(parameter.Type) ? TypeRelations.Root(parameter.Type!).ElementType : parameter.Type, methodAt);
            }
        }
    }

    /// <summary>A class type's root as its objects' class: past a distinct class type's (TDistinct = type TA), its original's (ClassOf).</summary>
    static TypeSymbol ClassRoot(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        for (int guard = 0; guard < 256 && root.IsDistinctClass; guard++) root = TypeRelations.Root(root.BaseType!);
        return root;
    }

    /// <summary>
    /// A class type as HNIR's: a generic class's instance that its template takes, and the definition in its template, the template's
    /// class at its type arguments (ClassTemplateInstance); any other class its class of its own (ClassOf).
    /// </summary>
    ClassType ClassTypeOf(TypeSymbol type, SyntaxNode? at) =>
        CSharpClassType(ClassRoot(type), at) ?? ClassTemplateInstance(ClassRoot(type), at) ?? new ClassType(ClassOf(type, at));

    /// <summary>
    /// A generic class's instance as its template's class at its type arguments (this file's head), where its definition is a template
    /// and the instance one it takes (ClassInstanceTaken), each argument's entry written, which names the instance (12.5's {N:d}); in a
    /// template, an instance at type parameters as it is, and the definition itself, Self's, at its own type parameters. Null for any
    /// other class.
    /// </summary>
    ClassType? ClassTemplateInstance(TypeSymbol root, SyntaxNode? at)
    {
        if (root.TypeKind != TypeKind.Class) return null;
        if (CanonicalDefinitionOf(root) is not { } definition || ClassTemplateName(definition) is not { } name) return null;
        if (ReferenceEquals(root, definition))
            return new ClassType(name) { TypeArguments = OwnTypeArguments(definition) };
        var allArgs = AllTypeArgumentsOf(root);
        bool open = template is not null || definingClassTemplates > 0 || definingRecordTemplates > 0 || definingInterfaceTemplates > 0;
        if (allArgs.Any(argument => MadeOfTypeParameter(argument, 0)) || open && allArgs.Any(HoldsDefinition))
            return open && allArgs.All(argument => argument.TypeKind == TypeKind.TypeParameter || HeldArgument(argument, 0))
                ? new ClassType(name) { TypeArguments = AllTypeArgumentsHnirOf(root, at) } : null;
        if (classTemplateInstances.TryGetValue(root, out var known)) return known;
        var type = new ClassType(name) { TypeArguments = AllTypeArgumentsHnirOf(root, at) };
        classTemplateInstances[root] = type;
        classInstancesChecking.Add(root);
        int mark = pendingClassInstances.Count;
        bool ok = ClassInstanceTaken(definition, root, type, at);
        classInstancesChecking.Remove(root);
        if (!ok)
        {
            for (int i = pendingClassInstances.Count - 1; i >= mark; i--)
                classTemplateInstances.Remove(pendingClassInstances[i].Root);
            pendingClassInstances.RemoveRange(mark, pendingClassInstances.Count - mark);
            classTemplateInstances[root] = null;
            return null;
        }
        pendingClassInstances.Add((root, definition, type, at));
        if (classInstancesChecking.Count == 0)
        {
            while (pendingClassInstances.Count > 0)
            {
                var (instRoot, instDef, _, instAt) = pendingClassInstances[0];
                pendingClassInstances.RemoveAt(0);
                var instParams = AllTypeParametersOf(instDef);
                var instArgs = AllTypeArgumentsOf(instRoot);
                for (int i = 0; i < instParams.Count && i < instArgs.Count; i++)
                {
                    var parameter = instParams[i];
                    var argument = instArgs[i];
                    if (TypeRelations.Root(argument).TypeKind is TypeKind.Record or TypeKind.Array
                        && instDef.Fields.Any(field => field.Type == parameter
                            || MadeField(instDef, field) == parameter && TypeRelations.Root(field.Type!).TypeKind == TypeKind.DynamicArray))
                        FinalizedElement(argument, Lower(argument, instAt), instAt);
                }
                foreach (var argument in instArgs) TypeInfoGlobal(argument, instAt);
                if (UsesRtti) QueueTemplateRtti(instRoot, instAt);
            }
        }
        return type;
    }

    /// <summary>
    /// Whether a type is one a template class's field (closed, or a type argument held in a field or dynamic-array field) holds as
    /// DefineClass holds it (ClassTemplateKind, ClassInstanceTaken; TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 5:
    /// Values Needing Hooks"): plain and quiet counted types (QuietCounted), managed records and static arrays of them (initialized
    /// by the platform's __initfields and finalized by __fields via ValueHooks), interfaces (not dispinterfaces), variants, procedural
    /// values, files, dynamic arrays of such types, and records and static arrays of them (including those ReleasedInOtherOrder,
    /// whose structs receive $Finalize via FinalizedElement). Excludes WideString and old-style objects.
    /// </summary>
    bool ClassFieldTaken(TypeSymbol type, int depth)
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
            TypeKind.Procedural => true,
            TypeKind.File => QuietCounted(SystemTypeSymbol("TFileRec"), depth + 1),
            TypeKind.DynamicArray => root.ElementType is { } element && ClassFieldTaken(element, depth + 1),
            TypeKind.Record => AllFields(root).All(field => field.Type is { } fieldType && ClassFieldTaken(fieldType, depth + 1)),
            TypeKind.Array => Shape(root).Element is { } element && ClassFieldTaken(element, depth + 1),
            _ => false,
        };
    }

    /// <summary>
    /// Whether a generic class's template takes a closed instance of it (ClassTemplateInstance): each argument a type with a name of its
    /// own, not an anonymous subrange of integer constants nor another language's type, nor an anonymous array the binder takes as
    /// TArray&lt;X&gt;'s, so that the pass names the instance as RttiNameOf does; each argument a field holds, itself or as a dynamic
    /// array's or a pointer's element, of a type whose release runs no code (QuietCounted), which the platform releases with the
    /// object; each such field the template's at the instance's arguments, as the pass closes it, the closed code's type of it; its
    /// ancestor made of the class's type parameters its template's instance at them (TemplateAncestor); and the templates of its
    /// virtual methods and constructors taking the instance's arguments (InstanceFits), the pass making the former with each instance
    /// and each New naming the latter's wrapper.
    /// </summary>
    bool ClassInstanceTaken(TypeSymbol definition, TypeSymbol root, ClassType type, SyntaxNode? at)
    {
        if (compilation.SystemArrayInstances.Contains(root)) return false;
        var allParams = AllTypeParametersOf(definition);
        var allArgs = AllTypeArgumentsOf(root);
        if (allParams.Count != allArgs.Count) return false;
        foreach (var argument in allArgs)
            if (argument.TypeKind is TypeKind.Error or TypeKind.TypeParameter || argument.Name.Length == 0 || IsConstantRange(argument) || IsCSharp(argument)
                || argument.InferredAt is not null || MadeOfTypeParameter(argument, 0))
                return false;
        for (int i = 0; i < allParams.Count && i < allArgs.Count; i++)
        {
            var parameter = allParams[i];
            if (definition.Fields.Any(field => field.Type == parameter
                    || MadeField(definition, field) == parameter && TypeRelations.Root(field.Type!).TypeKind == TypeKind.DynamicArray)
                && !ClassFieldTaken(allArgs[i], 0))
                return false;
        }
        // A [Weak] or [Unsafe] class variable of a type parameter instantiated with an interface has TObject as its slot type, not the interface.
        foreach (var member in root.Members?.Symbols ?? [])
            if (member is FieldSymbol { IsClassVar: true, Original: FieldSymbol { Type.TypeKind: TypeKind.TypeParameter } } classVar
                && IsUncounted(classVar, out _))
                return false;
        // Its ancestor made of its type parameters (TemplateAncestor): at the instance's arguments, its template's instance (HeldFits),
        // the Base the pass closes the template class's at them.
        if (definition.BaseType is { } ancestor && Open(ancestor) && (root.BaseType is not { } closedAncestor || !HeldFits(ancestor, ClassRoot(closedAncestor), 0)))
            return false;
        // Its open listed interfaces and open template interface/class/record/array fields must be their templates' instances at root's arguments
        // BEFORE SlotType runs (so SlotType never triggers DefineClass as a side effect while classTemplateInstances[root] is speculative).
        for (int i = 0; i < definition.Interfaces.Count && i < root.Interfaces.Count; i++)
            if (Open(definition.Interfaces[i]) && InterfaceTemplateInstance(TypeRelations.Root(root.Interfaces[i]), at) is null)
                return false;
        for (int i = 0; i < definition.Fields.Count && i < root.Fields.Count; i++)
        {
            var defField = definition.Fields[i];
            if (TemplateInterfaceField(definition, defField)
                && (root.Fields[i].Type is not { } closedField || InterfaceTemplateInstance(TypeRelations.Root(closedField), at) is null))
                return false;
            if (TemplateClassField(definition, defField)
                && (root.Fields[i].Type is not { } closedClassField || !HeldFits(defField.Type!, ClassRoot(closedClassField), 0)))
                return false;
            if (TemplateRecordField(definition, defField)
                && (root.Fields[i].Type is not { } closedRecField || RecordTemplateInstance(TypeRelations.Root(closedRecField), at) is null
                    || !HeldFits(defField.Type!, TypeRelations.Root(closedRecField), 0)))
                return false;
            if (TemplateArrayField(definition, defField)
                && TypeRelations.Root(defField.Type!).ElementType is { } defArrElem && Open(defArrElem)
                && (root.Fields[i].Type is not { } closedArrField || TypeRelations.Root(closedArrField).ElementType is not { } closedArrElem
                    || !HeldFits(defArrElem, TypeRelations.Root(closedArrElem), 0)))
                return false;
        }
        var map = Generic.Map(ImmutableArray.CreateRange(allParams.Select(parameter => new TypeParameterDef(parameter.Name))), type.TypeArguments);
        definingClassTemplates++;
        try
        {
            for (int i = 0; i < definition.Fields.Count && i < root.Fields.Count; i++)
            {
                if (TemplateFieldType(definition, definition.Fields[i]) is not { } held) continue;
                if (root.Fields[i].Type is not { } closed || !SlotType(root.Fields[i], closed, at).Equals(Generic.Substitute(held, map))) return false;
            }
        }
        finally { definingClassTemplates--; }
        // Any generic interface implementing methods declared on definition must fit the class's type arguments.
        foreach (var listed in definition.Interfaces.Select(TypeRelations.Root))
            for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
                foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                    if (symbol is RoutineSymbol { Arity: > 0 } genericMethod
                        && ImplementingMethod(definition, listed, declaring, genericMethod) is { Arity: > 0 } impl
                        && OriginalOf(impl) is { } implDef && implDef.Container == definition)
                        if (InstanceMethodOf(root, implDef) is not { } instImpl || !InstanceFits(implDef, instImpl))
                            return false;
        // Published properties of a type parameter: Comp and Currency (whose SubKind TypeFact(Form) cannot tell from a struct),
        // method pointers (whose TypInfo buffer is a TMethod), and managed records stay the frontend's at that instance.
        foreach (var property in PublishedProperties(definition))
            if (property.Type is { TypeKind: TypeKind.TypeParameter } propParameter
                && allParams.IndexOf(propParameter) is >= 0 and var idx && idx < allArgs.Count)
            {
                var arg = allArgs[idx];
                if (IsMethodPointerType(arg) || IsManaged(arg)
                    || TypeRelations.Root(arg) is { TypeKind: TypeKind.Real, Name: "Comp" or "Currency" })
                    return false;
            }
        // System.Rtti invocable methods with a type parameter parameter/return: at a managed record argument Invoker returns nil,
        // so that instance stays the frontend's; any other template class referenced in RTTI metadata must fit at the instance.
        if (UsesRtti && RttiDeclared(definition))
        {
            foreach (var method in RttiVisibleMethods(definition))
            {
                if (!RttiInvocable(method)) continue;
                bool UsesManagedArg(TypeSymbol? t) => t is { TypeKind: TypeKind.TypeParameter } tp
                    && allParams.IndexOf(tp) is >= 0 and var idx && idx < allArgs.Count
                    && IsManaged(allArgs[idx]);
                if (UsesManagedArg(method.ReturnType)) return false;
                foreach (var p in method.Parameters)
                    if (UsesManagedArg(IsOpenArray(p.Type) ? TypeRelations.Root(p.Type!).ElementType : p.Type)) return false;
            }
            if (compilation.Specializer is { } binder && allArgs.Count == allParams.Count)
            {
                var subMap = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
                for (int i = 0; i < allParams.Count; i++) subMap[allParams[i]] = allArgs[i];
                bool CheckRttiHeld(TypeSymbol? t)
                {
                    if (t is not { TypeKind: TypeKind.Class, GenericDefinition: not null, TypeArguments.Count: > 0 } || !Open(t)) return true;
                    return binder.InstancesIn(root.Unit ?? compilation.MainUnit!, () => binder.Substitute(t, subMap)) is { } closed
                        && HeldFits(t, ClassRoot(closed), 0);
                }
                foreach (var f in RttiVisibleFields(definition)) if (!CheckRttiHeld(f.Type)) return false;
                foreach (var p in RttiVisibleProperties(definition)) if (!CheckRttiHeld(p.Type)) return false;
                foreach (var m in RttiVisibleMethods(definition))
                {
                    if (!CheckRttiHeld(m.ReturnType)) return false;
                    foreach (var p in m.Parameters)
                        if (!CheckRttiHeld(IsOpenArray(p.Type) ? TypeRelations.Root(p.Type!).ElementType : p.Type)) return false;
                }
            }
        }
        // Its virtual methods, constructors, message methods, published methods/accessors, RTTI accessors/invokers and the methods
        // its tables take, and the methods a class listing an interface below takes from it (InterfacedBelow): each a template that
        // takes the instance.
        foreach (var method in TemplateClassMethods(definition).Concat(InterfacedBelow(definition, root)).Distinct<RoutineSymbol>(ReferenceEqualityComparer.Instance))
            if (InstanceMethodOf(root, method) is not { } instanceMethod || !IsTemplate(method) || !InstanceFits(method, instanceMethod)
                || IsVirtualMethod(method) && method.Arity > 0 && !IsGenericVirtualTemplate(method))
                return false;
        foreach (var ancestorMethod in TemplateReferencedAncestorMethods(definition))
            if (AncestorInstanceMethodOf(root, ancestorMethod) is not { } instanceMethod || !IsTemplate(ancestorMethod) || !InstanceFits(ancestorMethod, instanceMethod))
                return false;
        // Its class variables another instance's (the binder's ClassVariablesInstance), whose generic global's instance the
        // template's methods would not name (Lowerer.RecordTemplates.cs' ClassVarPlace): a class of its own.
        return OwnClassVariables(root);
    }

    /// <summary>
    /// The methods of generic classes' definitions that a class listing an interface takes for its tables, not virtually, from a closed
    /// instance it derives from, or from a definition at type parameters (InterfacedBelow), by the instance or the definition, found once.
    /// </summary>
    Dictionary<TypeSymbol, HashSet<RoutineSymbol>>? interfacedBelow;

    /// <summary>
    /// The methods of a generic class's definition that a class of the compilation listing an interface takes for its tables, not
    /// virtually, from the instance it derives from (ClassInstanceTaken): from the instance itself, or from the definition at type
    /// parameters (TSub&lt;T&gt; = class(TBox&lt;T&gt;, IFoo)), whose instances derive from its every instance. The class's tables
    /// name each one's thunk of its template, owned by the template class, at the instance's arguments, as the platform's pass makes
    /// it (Lowerer.Interfaces.cs' ImplementingFunction; TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 3:
    /// Interfaces"), so that the instance is its template's only where each such method's template takes it; a virtual method's
    /// function is the template class's, which every instance of it takes.
    /// </summary>
    IEnumerable<RoutineSymbol> InterfacedBelow(TypeSymbol definition, TypeSymbol instance)
    {
        if (interfacedBelow is null)
        {
            interfacedBelow = new Dictionary<TypeSymbol, HashSet<RoutineSymbol>>(ReferenceEqualityComparer.Instance);
            var seen = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
            var pending = new Stack<TypeSymbol>();
            foreach (var unit in compilation.InitializationOrder)
                if (unit.CSharpLibrary is null)
                    foreach (var symbol in unit.Interface.Symbols.Concat(unit.Implementation.Symbols))
                        if (symbol is TypeSymbol declared) pending.Push(declared);
            while (pending.Count > 0)
            {
                var type = pending.Pop();
                if (!seen.Add(type)) continue;
                foreach (var member in type.Members?.Symbols ?? [])
                    if (member is TypeSymbol nested) pending.Push(nested);
                if (type.TypeKind != TypeKind.Class || type.Interfaces.Count == 0) continue;
                foreach (var listed in type.Interfaces.Select(TypeRelations.Root))
                    for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
                        foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                            if (symbol is RoutineSymbol { Arity: 0 } method)
                                foreach (bool strict in (bool[])[false, true])
                                    if (ImplementingMethod(type, listed, declaring, method, strict) is { } implementing && !IsVirtualMethod(implementing)
                                        && implementing.Container is TypeSymbol { TypeKind: TypeKind.Class } holder && CanonicalDefinitionOf(holder) is { } generic)
                                    {
                                        var key = AllTypeArgumentsOf(holder).Any(Open) ? generic : ClassRoot(holder);
                                        if (!interfacedBelow.TryGetValue(key, out var methods)) interfacedBelow[key] = methods = new(ReferenceEqualityComparer.Instance);
                                        methods.Add(OriginalOf(implementing));
                                    }
            }
        }
        return (interfacedBelow.GetValueOrDefault(instance) ?? []).Concat(interfacedBelow.GetValueOrDefault(definition) ?? []);
    }

    /// <summary>
    /// The template a generic class's method that implements an interface's method is (Lowerer.Interfaces.cs' ImplementingFunction):
    /// the definition's own method where its class and it are templates, outside a template too; an instance's method, the
    /// definition's where the instance and its arguments are those the template takes (ClassMethodTemplate); null for any other.
    /// </summary>
    RoutineSymbol? ClassTemplateImplementing(RoutineSymbol implementing)
    {
        if (implementing.TypeArguments.Count > 0 || implementing.TypeParameters.Count > 0) return null;
        if (ClassTemplateOwner(implementing) is not null) return IsTemplate(implementing) ? implementing : null;
        return implementing.Container is TypeSymbol { TypeKind: TypeKind.Class } h && CanonicalDefinitionOf(h) is not null ? ClassMethodTemplate(implementing) : null;
    }

    /// <summary>A generic class's instance's method of a method of its definition; null where the binder made none.</summary>
    static RoutineSymbol? InstanceMethodOf(TypeSymbol instance, RoutineSymbol method) =>
        (instance.Members?.Find(method.Name) ?? []).OfType<RoutineSymbol>().FirstOrDefault(candidate => OriginalOf(candidate) == method);

    /// <summary>An ancestor generic class instance's method corresponding to a method of a template ancestor's definition.</summary>
    static RoutineSymbol? AncestorInstanceMethodOf(TypeSymbol instance, RoutineSymbol method)
    {
        for (var current = instance.BaseType; current is not null; current = ClassRoot(current).BaseType)
        {
            var root = ClassRoot(current);
            if (CanonicalDefinitionOf(root) == method.Container) return InstanceMethodOf(root, method);
        }
        return null;
    }

    // ----- A generic class's methods as templates (Lowerer.Templates.cs): a method of a class whose definition is a template
    // (ClassTemplateOwner), of the kinds ClassMethodKind takes, whose signature and body are a template's (TemplateSignature,
    // TemplateBody), the class's fields of its type parameters places of the template where named alone or on Self
    // (IsClassTemplateField, IsClassTemplateMember), its other methods it calls templates too (ClassMethodCalled), each of its instances
    // only called (ClassMethodOnlyCalled), is one function with the class's type parameters (TemplateName; TemplateParametersOf), a
    // virtual one a function the template class owns with none of its own (LowerTemplate); each call of an instance's method names it
    // with the class's instance's type arguments (TemplateArgumentsOf), where the instance is the template's (ClassTemplateInstance) and
    // its arguments those the method's template takes (InstanceFits). -----

    /// <summary>The generic class (or nested class in a generic type) whose definition is a template that a method is of; null for any other routine.</summary>
    TypeSymbol? ClassTemplateOwner(RoutineSymbol routine) =>
        routine.Container is TypeSymbol { TypeKind: TypeKind.Class, GenericDefinition: null, Original: null } owner
        && AllTypeParametersOf(owner).Count > 0 && ClassTemplateName(owner) is not null ? owner : null;

    /// <summary>
    /// A generic class's method's class (ClassMethodTemplate): an instance whose canonical definition is a template, or the definition itself.
    /// </summary>
    TypeSymbol? ClassMethodHolder(RoutineSymbol routine) =>
        routine.Container is TypeSymbol { TypeKind: TypeKind.Class } holder
        && CanonicalDefinitionOf(holder) is { } definition && ClassTemplateName(definition) is not null
            ? holder : null;

    RoutineSymbol? ClassMethodTemplate(RoutineSymbol routine)
    {
        if (routine.Container is not TypeSymbol { TypeKind: TypeKind.Class } holder) return null;
        if (routine.TypeArguments.Count > 0)
        {
            if (GenericOf(routine) is not { } generic || OriginalOf(generic) is not { } defined || ClassTemplateOwner(defined) is not { } owner || defined.Container != owner)
                return null;
            if (OwnRecordType(holder, owner)) return (template is not null || definingClassTemplates > 0) && IsTemplate(defined) && InstanceFits(defined, routine)
                && (!IsVirtualMethod(defined) || IsGenericVirtualTemplate(defined) && GenericVirtualInstanceFits(defined, routine)) ? defined : null;
            return CanonicalDefinitionOf(holder) == owner && IsTemplate(defined) && ClassTemplateInstance(holder, null) is not null
                && InstanceFits(defined, routine) && (!IsVirtualMethod(defined) || IsGenericVirtualTemplate(defined) && GenericVirtualInstanceFits(defined, routine)) ? defined : null;
        }
        if (ClassTemplateOwner(routine) is not null) return (template is not null || definingClassTemplates > 0) && IsTemplate(routine) ? routine : null;
        if (CanonicalDefinitionOf(holder) is not { } definition || ClassTemplateName(definition) is null || OriginalOf(routine) is not { } method
            || method == routine || method.Container != definition)
            return null;
        return IsTemplate(method) && ClassTemplateInstance(holder, null) is not null && InstanceFits(method, routine) ? method : null;
    }

    /// <summary>
    /// Whether a generic class's method whose class is a template is of a kind a template is: neither external, a message method, an
    /// intrinsic, an operator, a class constructor or destructor (each instance's own, the frontend's) nor inline (Expandable).
    /// An abstract method is one, its body the abstract error's (Lowerer.Declarations.cs' LowerFunction), a virtual function of the
    /// template class as a virtual method is; so is a virtual class method, a class-side virtual function of the class whose Self is
    /// its handle at the class's type parameters, and a virtual constructor, a virtual function of the class that constructs
    /// (Function.Constructs), which New and NewThrough name at the instance's type arguments as the platform's pass makes it. A
    /// generic method that is not virtual is a static function of the class's type parameters and its own (TemplateParametersOf),
    /// as a generic record's is.
    /// </summary>
    bool ClassMethodKind(RoutineSymbol routine) =>
        !routine.IsExternal && routine.Intrinsic == Intrinsic.None && !(routine.TypeParameters.Count > 0 && IsVirtualMethod(routine) && routine.IsClassMethod)
        && routine.RoutineKind != RoutineKind.Operator
        && !(routine.IsClassMethod && routine.RoutineKind is RoutineKind.Constructor or RoutineKind.Destructor) && !Expandable(routine);

    /// <summary>The generic classes' methods (their definitions') with an instance named other than as a call in the compilation (ClassMethodOnlyCalled), found once.</summary>
    HashSet<RoutineSymbol>? classMethodsNamed;

    /// <summary>
    /// Whether every name of a generic class's method's instances in the compilation is a call (CalledInTemplate): not a method
    /// pointer's value or an address, whose delegate or thunk the template's instance would need.
    /// </summary>
    bool ClassMethodOnlyCalled(RoutineSymbol definition)
    {
        if (classMethodsNamed is null)
        {
            classMethodsNamed = new HashSet<RoutineSymbol>(ReferenceEqualityComparer.Instance);
            // A copy of the names: a generic's instance bound as the lowering asks for it names more (Lowerer.InlineCalls.cs).
            foreach (var (name, symbol) in compilation.References.ToArray())
            {
                if (symbol is not RoutineSymbol routine || name is not ExpressionSyntax expression || name.FirstAncestorOrSelf<RoutineHeadingSyntax>() is not null)
                    continue;
                var method = OriginalOf(routine);
                if (method.Container is TypeSymbol { TypeKind: TypeKind.Class, GenericDefinition: null, Original: null } clsOwner
                    && AllTypeParametersOf(clsOwner).Count > 0 && !CalledInTemplate(expression))
                    classMethodsNamed.Add(method);
            }
        }
        return !classMethodsNamed.Contains(definition);
    }

    /// <summary>
    /// Whether an expression is, in a generic class's method, a field of the class by its name alone, Self's (Lowerer.Templates.cs'
    /// IsTemplatePlace): a place of the template of the type the field has, as a parameter is; one of an ancestor made of the class's
    /// type parameters too (FValue of TBase&lt;T&gt; in TSub&lt;T&gt;'s method; TemplateDescendant).
    /// </summary>
    bool IsClassTemplateField(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax && !(expression.Parent is MemberAccessExpressionSyntax member && member.Name == expression)
        && compilation.GetSymbol(expression) is FieldSymbol { IsClassVar: false, Container: TypeSymbol { TypeKind: TypeKind.Class } owner }
        && (owner is { GenericDefinition: null, Original: null } && AllTypeParametersOf(owner).Count > 0 && ClassTemplateName(owner) is not null || TemplateDescendant(owner) is not null);

    bool IsClassTemplateMember(ExpressionSyntax expression)
    {
        if (expression is not MemberAccessExpressionSyntax member
            || compilation.GetSymbol(member.Name) is not FieldSymbol { IsClassVar: false, Container: TypeSymbol { TypeKind: TypeKind.Class } container })
            return false;
        if (IsClassDefinition(container))
            return ClassTemplateName(container) is not null
                && (IsSelfName(member.Expression) || WithoutParentheses(member.Expression) is var receiver && IsTemplatePlace(receiver) && compilation.GetType(receiver) == container);
        // A field of an ancestor made of the class's type parameters reached on Self (Self.FValue of TBase<T> in TSub<T>'s method).
        if (IsSelfName(member.Expression) && TemplateDescendant(container) is not null) return true;
        return container is { IsDistinctClass: false } && CanonicalDefinitionOf(container) is { } generic && AllTypeArgumentsOf(container).Any(Open)
            && ClassTemplateName(generic) is not null && !IsSelfName(member.Expression)
            && WithoutParentheses(member.Expression) is var held && IsTemplatePlace(held) && compilation.GetType(held) == container;
    }

    /// <summary>
    /// Whether a value of a type parameter in a generic class's method is the result of a method of a generic class whose definition is
    /// a template, itself a template (Lowerer.Templates.cs' TemplateValue; TO-DO-PAS "Native Pascal: Generic Classes as Templates,
    /// Step 3: Interfaces"): the class's own (Get, Self.Get), its ancestor's made of its type parameters (Get of TBase&lt;T&gt; in
    /// TSub&lt;T&gt;'s method; TemplateAncestor) or a held class's, a call with parentheses or without, whose name TemplateBody checks
    /// (ClassMethodCalled, the held method's case), a call's result to the lowering (IsCallResult, TemplateMade), as a generic
    /// record's method's is (Lowerer.RecordTemplates.cs' OwnRecordResult). Not a generic method's, which TemplateValue takes as a
    /// template's call.
    /// </summary>
    bool ClassMethodResult(ExpressionSyntax value) =>
        (value is InvocationExpressionSyntax call ? NamedSymbol(call.Expression) : NamedSymbol(value)) is RoutineSymbol { TypeArguments.Count: 0, Intrinsic: Intrinsic.None } routine
        && ClassTemplateOwner(OriginalOf(routine)) is not null && IsTemplate(OriginalOf(routine));

    /// <summary>
    /// Whether a generic class's method's template calls another method of the class as a template does (Lowerer.Templates.cs'
    /// TemplateBody): by its name alone or on Self, a constructor or a method taking no object on the class's own type
    /// (TBox&lt;T&gt;.Create), a template too, called (Lowerer.RecordTemplates.cs' RecordMethodTaken, which takes its sets).
    /// </summary>
    bool ClassMethodCalled(RoutineSymbol definition, RoutineSymbol method, SyntaxNode node, ref bool facts, ref bool ownValues, ref bool ownConst,
        HashSet<string> valued, HashSet<string> informed, HashSet<string> objects, HashSet<string> tested, HashSet<string> made, HashSet<string> coded)
    {
        if (node is not SimpleNameSyntax name || !CalledInTemplate(name)) return false;
        if (name.Parent is MemberAccessExpressionSyntax member && member.Name == name)
        {
            var receiver = WithoutParentheses(member.Expression);
            bool called = compilation.GetSymbol(receiver) is TypeSymbol type
                ? type == method.Container && (method.RoutineKind == RoutineKind.Constructor || !TakesObject(method))
                : IsSelfName(receiver);
            if (!called) return false;
        }
        return RecordMethodTaken(definition, method, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded);
    }

    /// <summary>
    /// Whether a generic class's method's template takes a property of the class it names: each of its accessors a field, a class
    /// variable of the class of a closed type, its generic global at the class's type parameters (Lowerer.RecordTemplates.cs'
    /// ClassVarPlace), or a method of the class that is a template too (RecordMethodTaken), which the lowering calls with the class's
    /// type parameters.
    /// </summary>
    bool ClassPropertyTaken(RoutineSymbol definition, PropertySymbol property, ref bool facts, ref bool ownValues, ref bool ownConst,
        HashSet<string> valued, HashSet<string> informed, HashSet<string> objects, HashSet<string> tested, HashSet<string> made, HashSet<string> coded)
    {
        foreach (var accessor in new[] { property.Reader, property.Writer })
            switch (accessor)
            {
                case null:
                case FieldSymbol { IsClassVar: false }:
                    break;
                case FieldSymbol { IsClassVar: true, Type: { } classVarType } classVar when classVar.Container == ClassTemplateOwner(definition)
                    && !MadeOfTypeParameter(classVarType, 0):
                    break;
                case RoutineSymbol method when OriginalOf(method).Container == ClassTemplateOwner(definition):
                    if (!RecordMethodTaken(definition, OriginalOf(method), ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded)) return false;
                    break;
                default:
                    return false;
            }
        return true;
    }

    /// <summary>
    /// Whether a type, in a generic class's method, holds the class itself as a type argument or a part (TList&lt;TBox&lt;T&gt;&gt;,
    /// array of TBox&lt;T&gt;, TDuo&lt;TBox&lt;T&gt;&gt;), which the binder gives as the definition: a method holding one that is no
    /// class its template holds nor a dynamic array of one (HeldType: a generic record's instance) stays the frontend's at each instance.
    /// </summary>
    static bool HoldsOwnClass(TypeSymbol type, TypeSymbol owner) =>
        !(type is { TypeKind: TypeKind.ClassReference, ElementType: { } referenced } && TypeRelations.Root(referenced) == owner)
        && (type.TypeArguments.Any(argument => NamesClass(argument, owner, 1)) || PartsOf(type).Any(part => NamesClass(part, owner, 1)));

    /// <summary>
    /// Whether a generic class's method's template takes a for-in statement (Lowerer.Templates.cs' TemplateBody): one over an array, a
    /// string or a set; over an enumerator whose GetEnumerator is no method of the class and gives a type made of no type parameter; or
    /// over one whose GetEnumerator is the class's own (for X in Self) or a method of a class it holds (TemplateClassType: TList2&lt;TNode&lt;T&gt;&gt;,
    /// the class at other arguments), a template, and gives a generic class's template's class at types made of the class's type
    /// parameters (TListEnum&lt;T&gt;, TListEnum&lt;TNode&lt;T&gt;&gt;), whose MoveNext and
    /// Current's reader are templates or fields, each held (HoldClass), the loop's variable of a type parameter of values a plain one
    /// (made), since the loop assigns it Current as a plain type's value. Any other's enumerator would be a class lowered at the
    /// template's type parameters.
    /// </summary>
    bool ClassForInTaken(RoutineSymbol definition, ForInStatementSyntax forIn, TypeSymbol? owner, ref bool facts, ref bool ownValues, ref bool ownConst,
        HashSet<string> valued, HashSet<string> informed, HashSet<string> objects, HashSet<string> tested, HashSet<string> made, HashSet<string> coded)
    {
        if (compilation.GetEnumerator(forIn) is not { } enumerator) return true;
        var getEnumerator = enumerator.GetEnumerator;
        var given = OriginalOf(getEnumerator);
        if ((owner is null || given.Container != owner) && getEnumerator.ReturnType is { } closed && !Open(closed)) return true;
        if (getEnumerator.TypeArguments.Count > 0 || getEnumerator.ReturnType is not { } enumeratorType) return false;
        bool enumIsClass = TemplateClassType(enumeratorType, definition);
        bool enumIsRecord = !enumIsClass && TemplateRecordType(enumeratorType, definition);
        bool enumIsInterface = !enumIsClass && !enumIsRecord && TemplateInterfaceValueType(enumeratorType, definition);
        if (!enumIsClass && !enumIsRecord && !enumIsInterface) return false;
        // GetEnumerator on Self or a value of the owner's own type, or on a held class/record/interface.
        if (owner is not null && given.Container == owner && ClassMethodHolder(getEnumerator) is { } ownHolder && ReferenceEquals(ownHolder, owner))
        {
            if (!RecordMethodTaken(definition, given, ref facts, ref ownValues, ref ownConst, valued, informed, objects, tested, made, coded)) return false;
        }
        else if (ClassMethodHolder(getEnumerator) is { } clsHolder && TemplateClassType(clsHolder, definition) && IsTemplate(given))
            HoldClass(definition, clsHolder, given);
        else if (RecordMethodHolder(getEnumerator) is { } recHolder && TemplateRecordType(recHolder, definition) && IsTemplate(given))
            HoldRecord(definition, recHolder, given);
        else if (InterfaceOwner(getEnumerator) is { } ifaceHolder && TemplateInterfaceValueType(ifaceHolder, definition))
            HoldInterface(definition, ifaceHolder);
        else return false;
        if (enumIsClass)
        {
            HoldClass(definition, enumeratorType, null);
            if (OriginalOf(enumerator.MoveNext) is not { } moveNext || !IsTemplate(moveNext)) return false;
            HoldClass(definition, enumeratorType, moveNext);
            switch (enumerator.Current.Reader)
            {
                case FieldSymbol { IsClassVar: false }: break;
                case RoutineSymbol { Parameters.Count: 0 } reader when IsTemplate(OriginalOf(reader)):
                    HoldClass(definition, enumeratorType, OriginalOf(reader));
                    break;
                default: return false;
            }
        }
        else if (enumIsRecord)
        {
            HoldRecord(definition, enumeratorType, null);
            if (OriginalOf(enumerator.MoveNext) is not { } moveNext || !IsTemplate(moveNext)) return false;
            HoldRecord(definition, enumeratorType, moveNext);
            switch (enumerator.Current.Reader)
            {
                case FieldSymbol { IsClassVar: false }: break;
                case RoutineSymbol { Parameters.Count: 0 } reader when IsTemplate(OriginalOf(reader)):
                    HoldRecord(definition, enumeratorType, OriginalOf(reader));
                    break;
                default: return false;
            }
        }
        else
        {
            HoldInterface(definition, enumeratorType);
            if (enumerator.Current.Reader is not RoutineSymbol { Parameters.Count: 0 }) return false;
        }
        var itemType = SymbolAt(forIn) switch
        {
            VariableSymbol variable => variable.Type,
            ParameterSymbol parameter => parameter.Type,
            _ => null,
        };
        if (itemType is { TypeKind: TypeKind.TypeParameter } && !ClassKind(itemType))
            valued.Add(itemType.Name);
        else if (itemType is not null && TemplateRecordType(itemType, definition))
            HoldRecord(definition, itemType, null);
        else if (itemType is not null && TemplateClassType(itemType, definition))
            HoldClass(definition, itemType, null);
        return true;
    }

    // ----- Values of other generic classes' templates in a generic class's templates (TO-DO-PAS "Native Pascal: Generic Classes as
    // Templates, Step 1's Rest: ..." and "... What Step 1's Rest Left: ..."; the draft's section 12.11, item 2's part 4): a class of a
    // generic class whose definition is a template, at types made of the class's type parameters (TListEnum<T> in TList2<T>,
    // TList2<TNode<T>> in TNode<T>, TKeyed<V, K> in TKeyed<K, V>; TemplateClassType), is a parameter's, a local's and Result's type in
    // the class's templates (Lowerer.Templates.cs' TemplateSignature), made by its constructor named on it or by a cast of an object,
    // held, assigned, given (by var and out to its own type too), compared, cast, tested, its fields reached and the receiver of its
    // methods, templates too (TemplateClassValue, IsClassTemplateMember), a for-in's enumerator (ClassForInTaken), and a dynamic
    // array's element, as the class's own is (HeldElement). Each such class and each method of it called is held by the template
    // (HoldClass), and by the class's templates that call it (ClassesHeldTaken), and an instance of the template is its own only where
    // each held class at the instance's arguments is its template's instance, and each class it is made of (HeldFits), each held
    // method's instance its template's (ClassUsesFit), so that a value the template makes is of the class closed code names. -----

    /// <summary>The classes of other generic classes' templates, at a generic class's type parameters, and their methods each template of the class holds and calls (HoldClass).</summary>
    readonly Dictionary<RoutineSymbol, List<(TypeSymbol Held, RoutineSymbol? Method)>> classesHeldBy = new(ReferenceEqualityComparer.Instance);
    /// <summary>Open template calls made inside each template (for transitive class-step registration and held-type checking).</summary>
    readonly Dictionary<RoutineSymbol, List<(RoutineSymbol Target, RoutineSymbol CallInstance)>> callsHeldBy = new(ReferenceEqualityComparer.Instance);
    /// <summary>Those every template of each generic class holds, by the class: what a template that calls one whose check was under way holds (classesHeldOpen).</summary>
    readonly Dictionary<TypeSymbol, List<(TypeSymbol Held, RoutineSymbol? Method)>> classesHeld = new(ReferenceEqualityComparer.Instance);
    /// <summary>The templates of generic classes' methods that call another of the class whose check was under way, taken to hold what the class's do (ClassesHeldTaken).</summary>
    readonly HashSet<RoutineSymbol> classesHeldOpen = new(ReferenceEqualityComparer.Instance);
    /// <summary>The instances whose held classes are being checked (ClassUsesFit), which a check that comes back to them takes as unfit.</summary>
    readonly HashSet<TypeSymbol> classUsesChecked = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Whether a type is, in a generic class's method's template, a class of a generic class whose definition is a template, at type
    /// arguments made of the class's own type parameters (TListEnum&lt;T&gt; in TList2&lt;T&gt;; this section): each one of them, the
    /// class's own definition the binder gives inside it (TList2&lt;TNode&lt;T&gt;&gt;, TListEnum&lt;TNode&lt;T&gt;&gt; in
    /// TNode&lt;T&gt;'s method), another such class (TListEnum&lt;TBox&lt;T&gt;&gt;) or a closed type (HeldArgument), at least one
    /// made of them (Open); the class itself at other arguments too (TKeyed&lt;V, K&gt; in TKeyed&lt;K, V&gt;'s method), not at its own,
    /// which is the definition's, nor a distinct type; not a class whose instances have a class step (ClassStepAtInstances).
    /// </summary>
    bool TemplateClassType(TypeSymbol type, RoutineSymbol definition)
    {
        var available = TemplateParametersOf(definition);
        if (available.Count == 0 || type is not { TypeKind: TypeKind.Class, IsDistinctClass: false }) return false;
        if (CanonicalDefinitionOf(type) is not { } generic) return false;
        var args = AllTypeArgumentsOf(type);
        var owner = ClassTemplateOwner(definition);
        if (!args.Any(Open) || owner is not null && generic == owner && args.SequenceEqual(AllTypeParametersOf(owner)))
            return false;
        return args.All(argument => argument.TypeKind == TypeKind.TypeParameter ? HasTypeParameter(available, argument) : HeldArgumentIn(argument, available, 0))
            && ClassTemplateName(generic) is not null;
    }

    /// <summary>Whether a type parameter symbol matches one of the template's available type parameters (matching by name across separate declaration/body symbols).</summary>
    static bool HasTypeParameter(IReadOnlyList<TypeSymbol> available, TypeSymbol parameter)
    {
        for (int i = 0; i < available.Count; i++)
            if (ReferenceEquals(available[i], parameter) || available[i].Name.Equals(parameter.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>Substitution map from a template's type parameters (including BodyRoutine's own symbols when separate) to an instance's type arguments.</summary>
    static Dictionary<TypeSymbol, TypeSymbol> TemplateSubstitutionMap(RoutineSymbol definition, IReadOnlyList<TypeSymbol> parameters, IReadOnlyList<TypeSymbol> arguments)
    {
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < parameters.Count && i < arguments.Count; i++) map[parameters[i]] = arguments[i];
        if (definition.BodyRoutine != definition)
        {
            var bodyParams = definition.BodyRoutine.TypeParameters;
            int offset = parameters.Count - definition.TypeParameters.Count;
            for (int i = 0; i < bodyParams.Count && offset + i < arguments.Count; i++)
                map[bodyParams[i]] = arguments[offset + i];
        }
        return map;
    }

    /// <summary>
    /// Whether a generic class's instances may have a class step (Lowerer.ClassConstructors.cs' HasClassStep): a class constructor or
    /// destructor, or a class variable of a type parameter or of a closed type whose step ends it (EndedClassVars).
    /// </summary>
    bool ClassStepAtInstances(TypeSymbol definition) =>
        (definition.Members?.Symbols ?? []).Any(member => member is RoutineSymbol routine && routine.Container == definition && IsClassSpecial(routine)
            || member is FieldSymbol { IsClassVar: true, Type: { } type } classVar && classVar.Container == definition
                && (type.TypeKind == TypeKind.TypeParameter || NeedsFinalization(type) && !IsUncounted(classVar, out _)));

    /// <summary>
    /// Whether a type argument of a held template type is one a template names, with all type parameters in scope of available.
    /// </summary>
    bool HeldArgument(TypeSymbol argument, int depth) => HeldArgumentIn(argument, null, depth);

    bool HeldArgumentIn(TypeSymbol argument, IReadOnlyList<TypeSymbol>? available, int depth)
    {
        if (depth > 8) return false;
        if (argument.TypeKind == TypeKind.TypeParameter) return available is null || HasTypeParameter(available, argument);
        if (!Open(argument)) return true;
        var root = TypeRelations.Root(argument);
        if (IsSystemArray(root)) return HeldArgumentIn(root.TypeArguments[0], available, depth + 1);
        if (root is { TypeKind: TypeKind.Class, IsDistinctClass: false } && CanonicalDefinitionOf(root) is { } clsGen)
            return ClassTemplateName(clsGen) is not null && AllTypeArgumentsOf(root).All(inner => HeldArgumentIn(inner, available, depth + 1));
        if (root is { TypeKind: TypeKind.Record, IsObject: false } && CanonicalDefinitionOf(root) is { } recGen)
            return RecordTemplateName(recGen) is not null && AllTypeArgumentsOf(root).All(inner => HeldArgumentIn(inner, available, depth + 1));
        if (root is { TypeKind: TypeKind.Interface } && CanonicalDefinitionOf(root) is { } ifaceGen)
            return InterfaceTemplateName(ifaceGen) is not null && AllTypeArgumentsOf(root).All(inner => HeldArgumentIn(inner, available, depth + 1));
        return false;
    }

    /// <summary>Whether a type is a generic record's (or nested record in a generic type's) canonical definition.</summary>
    static bool IsRecordDefinition(TypeSymbol type) =>
        type is { TypeKind: TypeKind.Record, IsObject: false, GenericDefinition: null, Original: null } && AllTypeParametersOf(type).Count > 0;

    /// <summary>Whether a type is a generic class's (or nested class in a generic type's) canonical definition.</summary>
    static bool IsClassDefinition(TypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsDistinctClass: false, GenericDefinition: null, Original: null } && AllTypeParametersOf(type).Count > 0;

    /// <summary>
    /// Whether a type is a generic type's definition (or nested inside one) or names one as a type argument or a part, at any depth.
    /// </summary>
    static bool HoldsDefinition(TypeSymbol type) => NamesDefinition(type, 0);

    static bool NamesDefinition(TypeSymbol type, int depth)
    {
        if (depth > 8) return false;
        if (IsClassDefinition(type) || IsRecordDefinition(type)) return true;
        if (type is { TypeKind: TypeKind.Interface, GenericDefinition: null, Original: null } && AllTypeParametersOf(type).Count > 0) return true;
        if (type.GenericDefinition is not null && AllTypeArgumentsOf(type).Any(argument => argument.TypeKind == TypeKind.TypeParameter || NamesDefinition(argument, depth + 1)))
            return true;
        return type.TypeArguments.Any(argument => NamesDefinition(argument, depth + 1))
            || PartsOf(type).Any(part => NamesDefinition(part, depth + 1));
    }

    /// <summary>Whether a type is made of type parameters (MadeOfTypeParameter) or names a generic class's definition (HoldsDefinition): no closed type.</summary>
    static bool Open(TypeSymbol type) => MadeOfTypeParameter(type, 0) || HoldsDefinition(type);

    /// <summary>
    /// The class a dynamic array's values hold in a generic class's method's template (TArray&lt;TNode&lt;T&gt;&gt;, array of
    /// TNode&lt;T&gt; in TNode&lt;T&gt;'s method, array of TListEnum&lt;T&gt;): the class's own definition, or a class it holds
    /// (TemplateClassType), whose values are references at every instance; null for any other type. Such an array's values are
    /// those a template takes of an array of a type parameter (Lowerer.Templates.cs' TemplateMadeValue), its elements objects.
    /// </summary>
    TypeSymbol? HeldElement(TypeSymbol type, RoutineSymbol definition) =>
        TypeRelations.Root(type) is { TypeKind: TypeKind.DynamicArray or TypeKind.OpenArray, ElementType: { } element }
        && (ClassTemplateOwner(definition) is { } owner && element == owner
            || TemplateClassType(element, definition)
            || TemplateRecordType(element, definition)
            || TemplateInterfaceValueType(element, definition))
            ? element : null;

    /// <summary>
    /// Whether a type is, in a template, one it holds of its own class or of another template class/record/interface or dynamic array of one.
    /// </summary>
    bool HeldType(TypeSymbol type, RoutineSymbol definition)
    {
        if (TemplateClassType(type, definition))
        {
            HoldClass(definition, type, null);
            return true;
        }
        if (TemplateRecordType(type, definition))
        {
            HoldRecord(definition, type, null);
            return true;
        }
        if (TemplateInterfaceValueType(type, definition))
        {
            HoldInterface(definition, type);
            return true;
        }
        if (HeldElement(type, definition) is not { } element) return false;
        if (element != ClassTemplateOwner(definition))
        {
            if (TemplateClassType(element, definition)) HoldClass(definition, element, null);
            else if (TemplateRecordType(element, definition)) HoldRecord(definition, element, null);
            else if (TemplateInterfaceValueType(element, definition)) HoldInterface(definition, element);
        }
        return true;
    }

    /// <summary>A class of another generic class's template, and its method called, held by a template (this section).</summary>
    void HoldClass(RoutineSymbol definition, TypeSymbol held, RoutineSymbol? method)
    {
        Add(classesHeldBy, definition);
        if ((ClassTemplateOwner(definition) ?? RecordTemplateOwner(definition)) is { } owner) Add(classesHeld, owner);

        void Add<TKey>(Dictionary<TKey, List<(TypeSymbol Held, RoutineSymbol? Method)>> lists, TKey key) where TKey : notnull
        {
            if (!lists.TryGetValue(key, out var list)) lists[key] = list = [];
            if (!list.Any(entry => entry.Held == held && entry.Method == method)) list.Add((held, method));
        }
    }

    /// <summary>
    /// What a template that calls another of its type, a template too, holds of it: the other's held classes and methods;
    /// where the other's check is under way, what every template of the owner holds (classesHeldOpen).
    /// </summary>
    void ClassesHeldTaken(RoutineSymbol definition, RoutineSymbol method, bool open)
    {
        if (open) classesHeldOpen.Add(definition);
        else if (classesHeldOpen.Contains(method)) classesHeldOpen.Add(definition);
        foreach (var (held, heldMethod) in classesHeldBy.GetValueOrDefault(method) ?? []) HoldClass(definition, held, heldMethod);
    }

    /// <summary>Records an open template call made inside definition's body (for transitive class-step and held-type tracking).</summary>
    void HoldCall(RoutineSymbol definition, RoutineSymbol target, RoutineSymbol callInstance)
    {
        if (target == definition) return;
        if (!callsHeldBy.TryGetValue(definition, out var list)) callsHeldBy[definition] = list = [];
        if (!list.Any(e => e.Target == target && e.CallInstance == callInstance)) list.Add((target, callInstance));
    }

    /// <summary>A template's held classes forgotten where its template is decided again.</summary>
    void ForgetClassesHeld(RoutineSymbol definition)
    {
        classesHeldBy.Remove(definition);
        classesHeldOpen.Remove(definition);
        callsHeldBy.Remove(definition);
    }

    /// <summary>
    /// When a template is instantiated for a closed routine instance, registers UseType and MadeInBody for any held template
    /// class or record whose definition has a class step (class constructor/destructor or managed/counted class vars), and follows
    /// transitive open template calls so multi-level BFS start order matches dcc64 37.0.
    /// </summary>
    void UseHeldClassSteps(RoutineSymbol definition, RoutineSymbol instance) =>
        UseHeldClassStepsCore(definition, instance, new HashSet<RoutineSymbol>(ReferenceEqualityComparer.Instance));

    void UseHeldClassStepsCore(RoutineSymbol definition, RoutineSymbol instance, HashSet<RoutineSymbol> visited)
    {
        if (!visited.Add(instance)) return;
        var owner = ClassTemplateOwner(definition) ?? RecordTemplateOwner(definition);
        var clsHeld = classesHeldOpen.Contains(definition) && owner is not null ? classesHeld.GetValueOrDefault(owner) : classesHeldBy.GetValueOrDefault(definition);
        var recHeld = recordsHeldOpen.Contains(definition) && owner is not null ? recordsHeld.GetValueOrDefault(owner) : recordsHeldBy.GetValueOrDefault(definition);
        var calls = callsHeldBy.GetValueOrDefault(definition);
        if (clsHeld is not { Count: > 0 } && recHeld is not { Count: > 0 } && calls is not { Count: > 0 }) return;
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(instance);
        if (arguments.Any(Open) || compilation.Specializer is not { } binder || arguments.Count != parameters.Count) return;
        var map = TemplateSubstitutionMap(definition, parameters, arguments);
        var bodyOwner = BodyInstance(instance);
        var unit = InstancesUnitOf(instance);
        foreach (var (heldType, _) in clsHeld ?? [])
        {
            if (CanonicalDefinitionOf(heldType) is { } def && ClassStepAtInstances(def)
                && binder.InstancesIn(unit, () => binder.Substitute(heldType, map)) is { } closed)
            {
                var closedRoot = ClassRoot(closed);
                UseType(closedRoot);
                RecordMadeInBody(bodyOwner, closedRoot);
            }
        }
        foreach (var (heldType, _) in recHeld ?? [])
        {
            if (CanonicalDefinitionOf(heldType) is { } def && ClassStepAtInstances(def)
                && binder.InstancesIn(unit, () => binder.Substitute(heldType, map)) is { } closed)
            {
                var closedRoot = TypeRelations.Root(closed);
                UseType(closedRoot);
                RecordMadeInBody(bodyOwner, closedRoot);
            }
        }
        foreach (var (target, callInst) in calls ?? [])
        {
            var closedArgs = callInst.TypeArguments.Select(a => binder.InstancesIn(unit, () => binder.Substitute(a, map))!).ToList();
            if (closedArgs.Any(Open)) continue;
            var calleeTarget = target;
            if (callInst.Container is TypeSymbol callOwner && Open(callOwner)
                && binder.InstancesIn(unit, () => binder.Substitute(callOwner, map)) is { } closedOwner
                && InstanceMethodOf(TypeRelations.Root(closedOwner), target) is { } ownerMethod)
                calleeTarget = ownerMethod;
            var closedCall = closedArgs.Count > 0
                ? binder.InstancesIn(unit, () => binder.Instantiate(calleeTarget, closedArgs, null))
                : calleeTarget;
            if (BodyInstance(closedCall) is { } closedBody) RecordMadeInBody(bodyOwner, closedBody);
            UseHeldClassStepsCore(target, closedCall, visited);
        }
    }

    /// <summary>
    /// Whether a template's instance takes the classes its template holds (InstanceFits; this section): each at the
    /// instance's arguments its template's instance (ClassTemplateInstance), each method held of it its template's at them
    /// (ClassMethodTemplate); in a template, at its type parameters, each so, whose own instance asks it.
    /// </summary>
    bool ClassUsesFit(RoutineSymbol definition, RoutineSymbol instance)
    {
        var owner = ClassTemplateOwner(definition) ?? RecordTemplateOwner(definition);
        var held = classesHeldOpen.Contains(definition) && owner is not null ? classesHeld.GetValueOrDefault(owner) : classesHeldBy.GetValueOrDefault(definition);
        if (held is not { Count: > 0 }) return true;
        var parameters = TemplateParametersOf(definition);
        var arguments = InstanceArgumentsOf(instance);
        if (arguments.Any(Open)) return true;
        var checkKey = ClassMethodHolder(instance) ?? (TypeSymbol?)RecordMethodHolder(instance);
        if (compilation.Specializer is not { } binder || arguments.Count != parameters.Count) return false;
        if (checkKey is not null && !classUsesChecked.Add(checkKey)) return true;
        try
        {
            var map = TemplateSubstitutionMap(definition, parameters, arguments);
            foreach (var (type, method) in held.ToList())
            {
                if (binder.InstancesIn(InstancesUnitOf(instance), () => binder.Substitute(type, map)) is not { } closed || !HeldFits(type, ClassRoot(closed), 0))
                    return false;
                if (method is not null && (InstanceMethodOf(ClassRoot(closed), method) is not { } closedMethod || ClassMethodTemplate(closedMethod) != method)) return false;
            }
            return true;
        }
        finally { if (checkKey is not null) classUsesChecked.Remove(checkKey); }
    }

    /// <summary>
    /// Whether a held template type (class, record, interface, or array), at an instance's arguments, is the template type
    /// the template names there (ClassUsesFit, RecordUsesFit): its template's instance, and recursively each type it is made of.
    /// </summary>
    bool HeldFits(TypeSymbol held, TypeSymbol closed, int depth)
    {
        if (depth > 8) return false;
        if (held.TypeKind == TypeKind.TypeParameter || !Open(held)) return true;
        var heldRoot = TypeRelations.Root(held);
        var closedRoot = TypeRelations.Root(closed);
        if (heldRoot.TypeKind == TypeKind.DynamicArray)
            return closedRoot.TypeKind == TypeKind.DynamicArray && heldRoot.ElementType is { } he && closedRoot.ElementType is { } ce && HeldFits(he, ce, depth + 1);
        if (heldRoot.TypeKind == TypeKind.Record)
        {
            if (RecordTemplateInstance(closedRoot, null) is null) return false;
            var recArgs = AllTypeArgumentsOf(heldRoot);
            var closedRecArgs = AllTypeArgumentsOf(closedRoot);
            if (recArgs.Count != closedRecArgs.Count) return false;
            for (int i = 0; i < recArgs.Count; i++)
                if (!HeldFits(recArgs[i], closedRecArgs[i], depth + 1)) return false;
            return true;
        }
        if (heldRoot.TypeKind == TypeKind.Interface)
        {
            if (InterfaceTemplateInstance(closedRoot, null) is null) return false;
            var ifArgs = AllTypeArgumentsOf(heldRoot);
            var closedIfArgs = AllTypeArgumentsOf(closedRoot);
            if (ifArgs.Count != closedIfArgs.Count) return false;
            for (int i = 0; i < ifArgs.Count; i++)
                if (!HeldFits(ifArgs[i], closedIfArgs[i], depth + 1)) return false;
            return true;
        }
        var root = ClassRoot(closed);
        if (classTemplateInstances.TryGetValue(root, out var known) && known is null || ClassTemplateInstance(root, null) is null) return false;
        var arguments = AllTypeArgumentsOf(heldRoot);
        var closedArgs = AllTypeArgumentsOf(root);
        if (arguments.Count != closedArgs.Count) return false;
        for (int i = 0; i < arguments.Count; i++)
            if (!HeldFits(arguments[i], closedArgs[i], depth + 1)) return false;
        return true;
    }

    /// <summary>
    /// Whether a value of a class a generic class's template holds (TemplateClassType) is one a template of the class lowers (this
    /// section; Lowerer.Templates.cs' TemplateBody): a parameter, a local or Result named, a routine's call's result (whose case in
    /// TemplateBody checks it), an element of an array of it a place holds (HeldElement), an object cast to it (C(O)) or given to as
    /// (O as C), assigned, made a statement, gone over by a for-in, the receiver of a member, given to a parameter of its own type of
    /// any kind (var and out too), to one of a closed class by value or const, to Exit and to Assigned; and, as HNIR compares and
    /// casts references at every instance (TO-DO-PAS "Native Pascal: Generic Classes as Templates, What Step 1's Rest Left: Another
    /// Enumerator, Its Own Class Held in Another Type, a Held Class's Value Compared, Cast or Passed by var"), compared by = or &lt;&gt;
    /// with nil or another object, the object of is and as with a closed class, with the class itself or another the template holds,
    /// and cast to a closed class (TObject(E)) or to one the template holds.
    /// </summary>
    bool TemplateClassValue(ExpressionSyntax expression, TypeSymbol type, RoutineSymbol definition)
    {
        var value = WithoutParentheses(expression);
        var context = ContextOf(expression);
        bool place = IsTemplatePlace(value);
        bool made = place || value is InvocationExpressionSyntax call && NamedSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.None }
            || value is not InvocationExpressionSyntax && NamedSymbol(value) is RoutineSymbol { Intrinsic: Intrinsic.None }
            || HeldArrayElement(value, definition) || HeldCast(value, definition) is not null;
        if (!made) return false;
        switch (context)
        {
            case AssignmentStatementSyntax:
                return true;
            case InlineVarStatementSyntax inlineVar:
                return inlineVar.Value is { } initVal && WithoutParentheses(initVal) == value;
            case InlineConstStatementSyntax inlineConst:
                return WithoutParentheses(inlineConst.Value) == value;
            case ExpressionStatementSyntax:
                return !place;
            case AddressOfExpressionSyntax:
                return place || HeldArrayElement(value, definition);
            case ForInStatementSyntax forIn:
                return WithoutParentheses(forIn.Collection) == value;
            case MemberAccessExpressionSyntax member:
                return WithoutParentheses(member.Expression) == value;
            case BinaryExpressionSyntax binary:
                var op = binary.OperatorToken.Text.ToLowerInvariant();
                if (op is "=" or "<>" && binary.SecondOperatorToken is null)
                {
                    var other = WithoutParentheses(binary.Left) == value ? binary.Right : binary.Left;
                    return compilation.GetConstantValue(other) is NilValue || compilation.GetType(other) is { } otherType && IsClassType(otherType);
                }
                return op is "is" or "as" && WithoutParentheses(binary.Left) == value
                    && (binary.SecondOperatorToken is null || op == "is" && binary.SecondOperatorToken.Text.Equals("not", StringComparison.OrdinalIgnoreCase))
                    && compilation.GetSymbol(binary.Right) is TypeSymbol tested && HeldTarget(tested, definition);
            case ArgumentSyntax { Parent: var list } when list?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation:
                int index = invocation.Arguments.Arguments.ToList().FindIndex(argument => argument.Expression == expression);
                return NamedSymbol(invocation.Expression) switch
                {
                    // A typecast of it to a closed class, a pointer, or a class the template holds (HeldCast).
                    TypeSymbol target => invocation.Arguments.Arguments.Count == 1
                        && (HeldTarget(target, definition) || TypeRelations.Root(target).TypeKind == TypeKind.Pointer && !Open(target)),
                    RoutineSymbol { Intrinsic: Intrinsic.Exit or Intrinsic.Assigned or Intrinsic.SizeOf } => true,
                    RoutineSymbol { Intrinsic: Intrinsic.Move } when index is 0 or 1 => place || HeldArrayElement(value, definition),
                    RoutineSymbol { Intrinsic: Intrinsic.FillChar } when index == 0 => place || HeldArrayElement(value, definition),
                    // System.SysUtils' FreeAndNil of a place holding it, which the lowering sets to nil (Lowerer.ClassReferences.cs).
                    RoutineSymbol { Intrinsic: Intrinsic.None } freed when ExternalOf(freed) is ("$hnir", "free-and-nil") => place,
                    RoutineSymbol { Intrinsic: Intrinsic.None } routine when index >= 0 && index < routine.Parameters.Count
                        => routine.Parameters[index] is var parameter
                            && (parameter.Type is null
                                ? (place || HeldArrayElement(value, definition) || parameter.Modifier == ParameterModifier.Const)
                                : parameter.Type == type
                                    || IsClassType(parameter.Type) && (!Open(parameter.Type) || HeldTarget(parameter.Type, definition))
                                        && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const
                                    || IsInterfaceType(parameter.Type) && (!Open(parameter.Type) || TemplateInterfaceValueType(parameter.Type, definition))
                                        && parameter.Modifier is ParameterModifier.Value or ParameterModifier.Const),
                    _ => false,
                };
            default:
                return false;
        }
    }

    /// <summary>
    /// Whether a class is one a held class's value may be tested against, cast to or given to as in a generic class's template
    /// (TemplateClassValue, HeldCast): a closed class, the class's own definition, or a class the template holds (TemplateClassType),
    /// which HNIR's TypeTest and checked Convert take at its type arguments.
    /// </summary>
    bool HeldTarget(TypeSymbol target, RoutineSymbol definition) =>
        IsClassType(target) && !target.IsDistinctClass && (!Open(target) || target == ClassTemplateOwner(definition) || TemplateClassType(target, definition));

    /// <summary>
    /// In a generic class's method, the class an object is cast to or given to as, where it is one the template holds (TemplateClassType):
    /// C(O) of an object (a value of a class), O as C; null for any other expression. The class is held (HoldClass).
    /// </summary>
    TypeSymbol? HeldCast(ExpressionSyntax value, RoutineSymbol definition)
    {
        TypeSymbol? target = null;
        ExpressionSyntax? from = null;
        if (value is InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast && compilation.GetSymbol(cast.Expression) is TypeSymbol castType)
            (target, from) = (castType, only.Expression);
        else if (value is BinaryExpressionSyntax { SecondOperatorToken: null } asCast && asCast.OperatorToken.Text.Equals("as", StringComparison.OrdinalIgnoreCase)
            && compilation.GetSymbol(asCast.Right) is TypeSymbol asType)
            (target, from) = (asType, asCast.Left);
        if (target is null || from is null || !TemplateClassType(target, definition) || compilation.GetType(from) is not { } fromType || !IsClassType(fromType)) return null;
        HoldClass(definition, target, null);
        return target;
    }

    /// <summary>Whether an expression is an element of a dynamic array of a held class (HeldElement) that a place holds (A[I]): a place of the class, as the array's is.</summary>
    bool HeldArrayElement(ExpressionSyntax value, RoutineSymbol definition) =>
        value is IndexExpressionSyntax { Indexes.Count: 1 } index && WithoutParentheses(index.Expression) is var holder && IsTemplatePlace(holder)
        && compilation.GetType(holder) is { } holderType && HeldElement(holderType, definition) is not null;

    static bool NamesClass(TypeSymbol type, TypeSymbol owner, int depth) =>
        depth <= 8 && (type == owner || type.GenericDefinition == owner || type.TypeArguments.Any(argument => NamesClass(argument, owner, depth + 1))
            || PartsOf(type).Any(part => NamesClass(part, owner, depth + 1)));

    /// <summary>
    /// X is C of an object (IsObject): HNIR's IsInstance of C's class, or of a generic class's instance that its template takes, HNIR's
    /// TypeTest of its class type, which the pass makes the instance's own test (this file's head).
    /// </summary>
    Expr InstanceTest(Expr instance, TypeSymbol type, SyntaxNode at) =>
        ClassTypeOf(type, at) is { TypeArguments.IsEmpty: false } generic ? new TypeTest(instance, generic) : new IsInstance(instance, ClassOf(type, at));

    /// <summary>
    /// on E: C do S of a generic class's instance that its template takes (Lowerer.Exceptions.cs' Handler): a catch of the root class,
    /// its local the root's, whose filter is HNIR's TypeTest of the instance's class type (with the handler's own filter after it,
    /// E set first), E the local cast to the instance's type once at the body's start (this file's head). The filter has no effect,
    /// and a false one leaves the exception uncaught, so later handlers and outer frames see it as dcc64 37.0's do.
    /// </summary>
    Catch TemplateHandler(ExceptionHandlerSyntax handler, string count, VariableSymbol? variable, ClassType type)
    {
        var root = ClassOf(ObjectType, handler);
        var caught = Temporary("exception", new ClassType(root));
        string? named = variable is not null && Variable(variable, handler) is LocalRef local ? local.Name : null;
        Expr Cast() => new H.Convert(new LocalRef(caught), type) { Span = SpanOf(handler) };
        Expr filter = new TypeTest(new LocalRef(caught), type) { Span = SpanOf(handler) };
        if (handler.Filter is not null)
        {
            var condition = Condition(handler.Filter);
            filter = new Binary(BinaryOp.LogicalAnd, filter, named is null ? condition : new Sequence([new Assign(new LocalRef(named), Cast())], condition));
        }
        usesFilters = true;
        return new Catch(root, caught, filter, HandlerBody(caught, count, handler, false, into =>
        {
            if (named is not null) into.Add(new Assign(new LocalRef(named), Cast()) { Span = SpanOf(handler) });
            InScope(handler.Statement, lowered => LowerStatement(handler.Statement, lowered), into);
        }));
    }
}
