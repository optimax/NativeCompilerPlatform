// Multi-file partial units, partial classes, and partial methods (Documents\pascal\partial-classes-v1-draft.md):
// - Each part file of a `partial unit` keeps its own interface and implementation `uses` scopes while sharing
//   the unit's single Interface and Implementation symbol tables.
// - `partial class` declarations across parts (or across type sections of a single file) merge into one TypeSymbol
//   in deterministic part order, enforcing NP0010..NP0013 on conflicts.
// - `partial [class] procedure` methods inside a `partial class` enforce NP0014 on invalid modifiers/kinds/out-params
//   and on address-of / method-pointer uses of unimplemented partial methods.
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

sealed partial class Binder
{
    // ----- Partial units -----

    void BindPartialUnitInterface(UnitSymbol unit)
    {
        unit.BindingInterface = true;
        interfacesBinding++;

        // Step 1: Bind each part's interface uses clause into its own UsesScope, unioning into unit.InterfaceUses.
        foreach (var part in unit.Parts)
        {
            var uses = new UsesScope(compilation.Namespaces);
            part.InterfaceUsesScope = uses;
            if (unit != compilation.System)
            {
                uses.Add("System", compilation.System);
                part.InterfaceUses.Add(compilation.System);
                if (!unit.InterfaceUses.Contains(compilation.System)) unit.InterfaceUses.Add(compilation.System);
                UseSysInitForPart(unit, part, uses);
            }
            BindUsesForPart(unit, part.Syntax.Interface.Uses, uses, part.InterfaceUses, unit.InterfaceUses, part.ImplementationUses);
        }
        unit.InterfaceUsesScope = unit.Parts[0].InterfaceUsesScope;

        // Step 2: Pre-declare a single TypeSymbol shell for each (name, arity) partial class across all parts.
        var partialSymbols = new List<TypeSymbol>();
        var predeclared = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
        foreach (var part in unit.Parts)
        {
            foreach (var section in part.Syntax.Interface.Declarations)
            {
                if (section is not TypeSectionSyntax typeSection) continue;
                foreach (var decl in typeSection.Declarations)
                {
                    if (decl.Type is not ClassTypeSyntax { PartialKeyword: not null, Keyword.Kind: SyntaxKind.ClassKeyword }) continue;
                    var name = decl.Identifier.ValueText;
                    int arity = decl.TypeParameters?.Parameters.Count ?? 0;
                    var existing = FindTypeByArity(unit.Interface, name, arity);
                    if (existing is not null) continue;
                    var shell = new TypeSymbol(name, TypeKind.Class, decl)
                    {
                        Container = unit,
                        IsPartial = true,
                        Members = new SymbolTable(),
                    };
                    if (decl.TypeParameters is not null)
                    {
                        shell.TypeParameterTable = new SymbolTable();
                        foreach (var parameter in decl.TypeParameters.Parameters)
                        {
                            var tp = new TypeSymbol(parameter.Identifier.ValueText, TypeKind.TypeParameter, parameter) { Container = shell };
                            if (Declare(shell.TypeParameterTable, tp, parameter.Identifier)) shell.TypeParameters.Add(tp);
                        }
                    }
                    unit.Interface.Add(name, shell);
                    partialSymbols.Add(shell);
                    predeclared.Add(shell);
                }
            }
        }

        // Step 3: Bind each part's interface declarations in deterministic order; defer partial class member binding
        // until all parts have merged their base class, interfaces, modifiers, and generic constraints.
        var deferredMembers = new List<(TypeSymbol Symbol, TypeDeclarationSyntax Decl, ClassTypeSyntax ClassSyntax, Scope TypeScope)>();
        var constraintsBound = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
        int listedBefore = listingClasses.Count;
        foreach (var part in unit.Parts)
        {
            var partScope = new Scope(unit.Interface, part.InterfaceUsesScope, unit);
            foreach (var declaration in part.Syntax.Interface.Declarations)
            {
                if (declaration is TypeSectionSyntax types)
                {
                    UnderTypedPointers(SettingsAfter(declaration), () =>
                        BindPartialInterfaceTypeSection(types.Declarations, partScope, unit.Interface, unit, predeclared, constraintsBound, deferredMembers));
                }
                else
                {
                    UnderTypedPointers(SettingsAfter(declaration), () => BindDeclaration(declaration, partScope, unit, Section.Interface));
                }
            }
        }

        // Step 4: Finalize base class (default TObject), cross-part sealed/abstract check, then bind all part members.
        foreach (var symbol in partialSymbols)
        {
            if (symbol.PartDefinitions.Count == 0)
            {
                if (symbol.Declaration is TypeDeclarationSyntax forwardDecl)
                {
                    symbol.IsForward = true;
                    ReportNotCompletelyDefined(symbol, forwardDecl.Identifier);
                }
                continue;
            }
            if (!symbol.HasExplicitBase && symbol.BaseType is null && !IsSystemType(symbol, "TObject") && symbol.Unit?.View is null)
                symbol.BaseType = SystemType("TObject") is { TypeKind: TypeKind.Class } root ? root : null;
            CheckCrossPartSealedAbstract(symbol);
        }

        foreach (var (symbol, _, cls, typeScope) in deferredMembers)
        {
            var defaultVisibility = HasTypeInfoState(symbol) ? Visibility.Published : Visibility.Public;
            BindMembers(cls.Members, symbol, typeScope, defaultVisibility);
        }

        foreach (var symbol in partialSymbols)
            if (symbol.PartDefinitions.Count > 0) CompletePendingInstances(symbol);

        // Step 5: Check resolution clauses and interface implementations on the merged partial classes.
        foreach (var symbol in partialSymbols)
            if (listingClasses.Contains(symbol)) CheckResolutionClauses(symbol);
        if (listingClasses.Count > listedBefore) CheckSectionImplementations(listedBefore);

        unit.BindingInterface = false;
        interfacesBinding--;
        unit.InterfaceBound = true;
        compilation.QueueImplementation(unit);
    }

    void BindPartialUnitImplementation(UnitSymbol unit)
    {
        if (unit.ImplementationBound) return;
        unit.ImplementationBound = true;
        var outerCaptured = capturedAtBlockEnd;
        capturedAtBlockEnd = null;
        foreach (var part in unit.Parts)
        {
            var uses = new UsesScope(part.InterfaceUsesScope);
            part.ImplementationUsesScope = uses;
            BindUsesForPart(unit, part.Syntax.Implementation.Uses, uses, part.ImplementationUses, unit.ImplementationUses, part.InterfaceUses);
            var ownInterface = new Scope(unit.Interface, uses, unit);
            var scope = new Scope(unit.Implementation, ownInterface, unit);
            TakeAnonymousNumber(unit);
            BindDeclarations(part.Syntax.Implementation.Declarations, scope, unit, Section.Implementation);
            BindUnitSections(part.Syntax.Initialization, part.Syntax.Finalization, scope);
            EndOfBlock(part.Syntax.Finalization?.FinalizationKeyword ?? part.Syntax.EndKeyword);
            HintUnitValueFlowAtCut(part.Syntax, unit);
            HintUnitValueFlow(part.Syntax, unit);
            if (part.Syntax.Rest is { } rest)
            {
                BindDeclarations(rest.Declarations, scope, unit, Section.Implementation);
                BindUnitSections(rest.Initialization, rest.Finalization, scope);
            }
            BindConditionsAfterEnd(part.Syntax.EndOfFile, scope);
        }
        capturedAtBlockEnd = outerCaptured;
        CheckPendingBodies(unit);
        CheckInterfaceImplementations(unit);
        compilation.StopAfterErrors(unit);
    }

    void BindUsesForPart(UnitSymbol unit, UsesClauseSyntax? clause, UsesScope scope, List<UnitSymbol> partList,
        List<UnitSymbol> unitList, List<UnitSymbol> partOtherSectionList)
    {
        if (clause is null) return;
        foreach (var item in clause.Units)
        {
            if (item.Name.Source is { } source) ReadTo(source, item.Name.Span.Start);
            if (item.Name.DescendantTokens().Any(token => token.IsMissing)) continue;
            var name = NameOf(item.Name);
            var file = item.Path?.ValueText;
            var alias = item.Alias is { IsMissing: false } aliasToken ? aliasToken.Text : null;
            if (string.Equals(name, "System", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, unit.Name, StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(name, unit.Name, StringComparison.OrdinalIgnoreCase) && unit.UnitKind == UnitKind.Unit)
                    throw new FatalErrorException(BindingErrors.CircularUnitReference(item.Name.Source!, item.Name.Span, name));
                Report(item.Name, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
                continue;
            }
            var used = compilation.LoadUnit(name, file, item.Name, unit);
            if (partList.Contains(used) || partOtherSectionList.Contains(used))
            {
                Report(item.Name, (s, t) => BindingErrors.IdentifierRedeclared(s, t, name));
                continue;
            }
            if (alias is not null && (scope.Knows(alias) || string.Equals(alias, "System", StringComparison.OrdinalIgnoreCase)
                || string.Equals(alias, unit.Name, StringComparison.OrdinalIgnoreCase)))
            {
                Report(item.Alias!, (s, t) => BindingErrors.IdentifierRedeclared(s, t, alias));
                continue;
            }
            if (used.BindingInterface)
                throw new FatalErrorException(BindingErrors.CircularUnitReference(item.Name.Source!, item.Name.Span, used.Name));
            if (!used.InterfaceBound) BindInterface(used);
            BindImplementationNow(used);
            scope.Add(alias ?? name, used, alone: alias is not null || name.Length > used.Name.Length);
            partList.Add(used);
            if (!unitList.Contains(used)) unitList.Add(used);
            compilation.Reference(item.Name, used);
            WarnUnitHints(used, item.Name);
        }
    }

    void UseSysInitForPart(UnitSymbol unit, UnitPart part, UsesScope uses)
    {
        if (compilation.SysInitFor(unit) is not { } sysInit) return;
        if (sysInit.BindingInterface) return;
        if (!sysInit.InterfaceBound) BindInterface(sysInit);
        uses.Add(sysInit.Name, sysInit);
        part.InterfaceUses.Add(sysInit);
        if (!unit.InterfaceUses.Contains(sysInit)) unit.InterfaceUses.Add(sysInit);
    }

    void BindPartialInterfaceTypeSection(IReadOnlyList<TypeDeclarationSyntax> declarations, Scope scope, SymbolTable table,
        UnitSymbol unit, HashSet<TypeSymbol> predeclared, HashSet<TypeSymbol> constraintsBound,
        List<(TypeSymbol Symbol, TypeDeclarationSyntax Decl, ClassTypeSyntax ClassSyntax, Scope TypeScope)> deferredMembers)
    {
        var pending = new List<(TypeSymbol Type, TypeSyntax Syntax, Scope Scope)>();
        var forwards = new List<(TypeSymbol Type, SyntaxToken Name)>();
        int listedBefore = listingClasses.Count;
        if (typeSectionDepth == 0) typeSection = ++typeSections;
        typeSectionDepth++;
        foreach (var declaration in declarations)
        {
            if (declaration.Type is ClassTypeSyntax { Keyword.Kind: SyntaxKind.ClassKeyword } cls)
            {
                var name = declaration.Identifier.ValueText;
                int arity = declaration.TypeParameters?.Parameters.Count ?? 0;
                var existing = FindTypeByArity(table, name, arity);
                if (cls.PartialKeyword is not null && existing is { IsPartial: true })
                {
                    MergePartialClassPart(existing, declaration, cls, scope, constraintsBound, deferredMembers);
                    continue;
                }
                if (cls.PartialKeyword is null && existing is { IsPartial: true } && predeclared.Contains(existing))
                {
                    Report(declaration.Identifier, (s, t) => BindingErrors.PartialClassMismatch(s, t, name));
                    continue;
                }
            }
            BindTypeDeclaration(declaration, scope, table, unit, Section.Interface, pending, forwards);
        }
        typeSectionDepth--;
        BindingTypeNames(TypeNames.PendingTargets, () =>
        {
            foreach (var (type, syntax, pendingScope) in pending)
                type.ElementType = syntax is ClassOfTypeSyntax classOf ? ClassOf(classOf, pendingScope) : ResolveType(((PointerTypeSyntax)syntax).Type, pendingScope);
        });
        foreach (var (type, name) in forwards)
            if (type.IsForward) ReportNotCompletelyDefined(type, name);
        // Only check non-partial classes here; partial classes are checked in Step 5 after all parts merge.
        if (typeSectionDepth == 0 && listingClasses.Count > listedBefore)
        {
            var ready = new List<TypeSymbol>();
            for (int i = listingClasses.Count - 1; i >= listedBefore; i--)
            {
                if (!listingClasses[i].IsPartial)
                {
                    ready.Add(listingClasses[i]);
                    listingClasses.RemoveAt(i);
                }
            }
            ready.Reverse();
            foreach (var type in ready.OrderBy(t => t.Declaration?.Span.Start ?? int.MaxValue))
                CheckImplementations(type);
        }
    }

    // ----- Partial class merging (multi-file and same-file) -----

    static TypeSymbol? FindTypeByArity(SymbolTable? table, string name, int arity)
    {
        if (table?.Find(name) is not { } found) return null;
        foreach (var s in found)
            if (s is TypeSymbol t && t.Arity == arity) return t;
        return null;
    }

    /// <summary>
    /// Handles <c>partial class</c> declarations (or a non-partial class clashing with an existing partial class)
    /// inside a single-file unit, program, library, or implementation section. Returns true if handled.
    /// </summary>
    bool TryBindSameFilePartialClass(TypeDeclarationSyntax declaration, Scope scope, SymbolTable table, Symbol container,
        SymbolTable? other, List<(TypeSymbol, SyntaxToken)> forwards)
    {
        if (declaration.Type is not ClassTypeSyntax { Keyword.Kind: SyntaxKind.ClassKeyword } cls) return false;
        var name = declaration.Identifier.ValueText;
        int arity = declaration.TypeParameters?.Parameters.Count ?? 0;
        var existing = FindTypeByArity(table, name, arity) ?? FindTypeByArity(other, name, arity);

        if (cls.PartialKeyword is null)
        {
            if (existing is { IsPartial: true })
            {
                Report(declaration.Identifier, (s, t) => BindingErrors.PartialClassMismatch(s, t, name));
                return true;
            }
            return false;
        }

        if (existing is not null && !existing.IsPartial)
        {
            Report(declaration.Identifier, (s, t) => BindingErrors.PartialClassMismatch(s, t, name));
            return true;
        }

        bool isForward = cls.EndKeyword is null && cls.Heritage is null;
        TypeSymbol symbol;
        var constraintsBound = new HashSet<TypeSymbol>(ReferenceEqualityComparer.Instance);
        if (existing is null)
        {
            symbol = new TypeSymbol(name, TypeKind.Class, declaration)
            {
                Container = container,
                IsPartial = true,
                IsForward = isForward,
                Members = new SymbolTable(),
            };
            if (declaration.TypeParameters is not null)
            {
                symbol.TypeParameterTable = new SymbolTable();
                foreach (var parameter in declaration.TypeParameters.Parameters)
                {
                    var tp = new TypeSymbol(parameter.Identifier.ValueText, TypeKind.TypeParameter, parameter) { Container = symbol };
                    if (Declare(symbol.TypeParameterTable, tp, parameter.Identifier)) symbol.TypeParameters.Add(tp);
                }
            }
            if (Declare(table, symbol, declaration.Identifier, other) && isForward)
                forwards.Add((symbol, declaration.Identifier));
            if (isForward)
            {
                compilation.Reference(declaration, symbol);
                return true;
            }
        }
        else
        {
            symbol = existing;
            if (symbol.TypeParameters.Exists(tp => tp.Constraints != TypeConstraints.None || tp.BaseType is not null || tp.Interfaces.Count > 0))
                constraintsBound.Add(symbol);
            if (!isForward) symbol.IsForward = false;
        }

        var deferred = new List<(TypeSymbol Symbol, TypeDeclarationSyntax Decl, ClassTypeSyntax ClassSyntax, Scope TypeScope)>();
        MergePartialClassPart(symbol, declaration, cls, scope, constraintsBound, deferred, bindAttributes: false);
        if (isForward) return true;

        if (!symbol.HasExplicitBase && symbol.BaseType is null && !IsSystemType(symbol, "TObject") && symbol.Unit?.View is null)
            symbol.BaseType = SystemType("TObject") is { TypeKind: TypeKind.Class } root ? root : null;
        CheckCrossPartSealedAbstract(symbol);
        foreach (var (sym, _, partCls, typeScope) in deferred)
            BindMembers(partCls.Members, sym, typeScope, HasTypeInfoState(sym) ? Visibility.Published : Visibility.Public);
        CompletePendingInstances(symbol);
        if (listingClasses.Contains(symbol)) CheckResolutionClauses(symbol);
        return true;
    }

    void MergePartialClassPart(TypeSymbol symbol, TypeDeclarationSyntax declaration, ClassTypeSyntax cls, Scope scope,
        HashSet<TypeSymbol> constraintsBound,
        List<(TypeSymbol Symbol, TypeDeclarationSyntax Decl, ClassTypeSyntax ClassSyntax, Scope TypeScope)> deferredMembers,
        bool bindAttributes = true)
    {
        if (bindAttributes) BindOwnAttributes(declaration, scope);
        compilation.Reference(declaration, symbol);

        bool isForward = cls.EndKeyword is null && cls.Heritage is null;
        var typeScope = scope;
        if (declaration.TypeParameters is { } tpList)
        {
            if (symbol.TypeParameterTable is null)
            {
                symbol.TypeParameterTable = new SymbolTable();
                foreach (var tp in symbol.TypeParameters) symbol.TypeParameterTable.Add(tp.Name, tp);
            }
            typeScope = new Scope(symbol.TypeParameterTable, scope, symbol);
            BindOrCheckPartialTypeParameters(symbol, tpList, typeScope, constraintsBound, isForward);
        }

        if (isForward) return;

        bool firstBody = symbol.PartDefinitions.Count == 0;
        if (firstBody)
        {
            symbol.Definition = declaration;
            symbol.Settings = cls.Keyword.Settings;
            if (symbol.Container is not TypeSymbol && (symbol.Container is RoutineSymbol ? (Symbol?)symbol.Container.Unit : NumberingScope(symbol.Container)) is { } numbering)
                TakeAnonymousNumber(numbering);
        }
        if (cls.PackedKeyword is not null) symbol.IsPacked = true;
        symbol.PartDefinitions.Add(declaration);

        bool samePartAbstractSealed = CheckAbstractSealed(cls);
        BindPartialHeritage(symbol, cls.Heritage, typeScope);
        if (samePartAbstractSealed)
            Reading(cls, () => Report(cls.EndKeyword is { IsMissing: false } end ? end : cls.LastToken()!, (s, t) => BindingErrors.SealedAbstractType(s, t, symbol.Name)));

        deferredMembers.Add((symbol, declaration, cls, typeScope));
    }

    void BindOrCheckPartialTypeParameters(TypeSymbol symbol, TypeParameterListSyntax list, Scope typeScope,
        HashSet<TypeSymbol> constraintsBound, bool isForward)
    {
        var syntaxParams = list.Parameters;
        for (int i = 0; i < syntaxParams.Count && i < symbol.TypeParameters.Count; i++)
        {
            var expected = symbol.TypeParameters[i];
            if (!string.Equals(expected.Name, syntaxParams[i].Identifier.ValueText, StringComparison.OrdinalIgnoreCase))
            {
                Report(syntaxParams[i].Identifier, (s, t) => BindingErrors.PartialGenericMismatch(s, t, symbol.Name,
                    $"expected type parameter '{expected.Name}', found '{syntaxParams[i].Identifier.ValueText}'"));
            }
            compilation.Reference(syntaxParams[i], expected);
        }
        if (isForward) return;

        bool anyExplicitConstraints = false;
        for (int i = 0; i < syntaxParams.Count; i++)
            if (syntaxParams[i].Constraints.Count > 0) { anyExplicitConstraints = true; break; }
        if (!anyExplicitConstraints) return;

        if (constraintsBound.Add(symbol))
        {
            for (int i = 0; i < syntaxParams.Count && i < symbol.TypeParameters.Count; i++)
                BindConstraints(symbol.TypeParameters[i], syntaxParams[i], typeScope);
            return;
        }

        // Another part already supplied constraints: resolve these into temporary parameter shells and verify identical constraints.
        for (int i = 0; i < syntaxParams.Count && i < symbol.TypeParameters.Count; i++)
        {
            if (syntaxParams[i].Constraints.Count == 0) continue;
            var expected = symbol.TypeParameters[i];
            var check = new TypeSymbol(expected.Name, TypeKind.TypeParameter, syntaxParams[i]) { Container = symbol };
            BindConstraints(check, syntaxParams[i], typeScope);
            if (!SameConstraints(expected, check))
            {
                Report(syntaxParams[i], (s, t) => BindingErrors.PartialGenericMismatch(s, t, symbol.Name,
                    $"constraints on '{expected.Name}' differ from another part"));
            }
        }
    }

    static bool SameConstraints(TypeSymbol a, TypeSymbol b)
    {
        if (a.Constraints != b.Constraints) return false;
        var aBase = a.BaseType is { } ab ? TypeRelations.Root(ab) : null;
        var bBase = b.BaseType is { } bb ? TypeRelations.Root(bb) : null;
        if (aBase != bBase) return false;
        if (a.Interfaces.Count != b.Interfaces.Count) return false;
        foreach (var iface in a.Interfaces)
        {
            var root = TypeRelations.Root(iface);
            if (!b.Interfaces.Exists(other => TypeRelations.Root(other) == root)) return false;
        }
        return true;
    }

    void BindPartialHeritage(TypeSymbol type, HeritageSyntax? heritage, Scope scope)
    {
        if (heritage is null) return;
        var seenInThisPart = new List<TypeSymbol>();
        for (int i = 0; i < heritage.Types.Count; i++)
        {
            var parent = ResolveHeritageType(heritage.Types[i], scope);
            if (parent.TypeKind == TypeKind.Error) continue;
            var root = TypeRelations.Root(parent);
            if ((i == 0 || root.TypeKind == TypeKind.Interface) && (root == type || root.GenericDefinition == type || root.IsForward))
            {
                var incomplete = root.GenericDefinition ?? root;
                Report(heritage.Types[i], (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, TypeNotCompleteName(incomplete)));
                continue;
            }
            if (root.IsObject)
            {
                Report(heritage.Types[i], BindingErrors.ClassTypeRequired);
                continue;
            }
            bool first = i == 0;
            var kind = root is { TypeKind: TypeKind.Procedural, IsReference: true } ? TypeKind.Interface : root.TypeKind;
            if (kind is not (TypeKind.TypeParameter or TypeKind.Error) && kind != (first ? TypeKind.Class : TypeKind.Interface))
            {
                // Allow a partial part to list interfaces alone: `partial class(IFoo)`? In Delphi syntax the first heritage
                // entry of a class must be a class type, matching standard Delphi rules (E2021).
                Report(heritage.Types[i], first ? BindingErrors.ClassTypeRequired : BindingErrors.InterfaceTypeRequired);
                continue;
            }
            CheckViewHeritage(heritage.Types[i], type, parent);
            if (i == 0 && root.TypeKind == TypeKind.Class)
            {
                if (type.HasExplicitBase && type.BaseType is { } existingBase)
                {
                    if (TypeRelations.Root(existingBase) != root)
                    {
                        Report(heritage.Types[0], (s, t) => BindingErrors.PartialBaseConflict(s, t, type.Name,
                            TypeRelations.MessageName(existingBase), TypeRelations.MessageName(parent)));
                        continue;
                    }
                }
                else
                {
                    type.BaseType = parent;
                    type.HasExplicitBase = true;
                    if (type.Unit?.View is null && IsSealedLine(root))
                        Reading(heritage, () => Report(heritage.Types[0], (s, t) => BindingErrors.SealedAncestor(s, t, root.Name)));
                }
            }
            else if (seenInThisPart.Contains(root))
            {
                var duplicate = heritage.Types[i];
                Reading(duplicate, () => Report(duplicate, (s, t) => BindingErrors.InterfaceAlreadyImplemented(s, t, TypeRelations.MessageName(root), type.Name)));
            }
            else
            {
                seenInThisPart.Add(root);
                if (!type.Interfaces.Exists(listed => TypeRelations.Root(listed) == root))
                {
                    type.Interfaces.Add(parent);
                    WarnComListedAgain(heritage.Types[i], type, root);
                }
            }
        }
        NoteListingClass(type);
    }

    void CheckCrossPartSealedAbstract(TypeSymbol symbol)
    {
        if (!symbol.IsSealed || !symbol.IsAbstractClass) return;
        // If a single part already declared both `abstract` and `sealed`, CheckAbstractSealed reported it there.
        bool reportedInSinglePart = symbol.PartDefinitions.Exists(d =>
            d.Type is ClassTypeSyntax s
            && s.Modifiers.Any(m => m.Is(SyntaxKind.SealedKeyword))
            && s.Modifiers.Any(m => m.Is(SyntaxKind.AbstractKeyword)));
        if (reportedInSinglePart) return;
        // Report NP0012 on the later part's conflicting modifier.
        SyntaxToken? conflictToken = null;
        bool seenSealed = false, seenAbstract = false;
        foreach (var part in symbol.PartDefinitions)
        {
            if (part.Type is not ClassTypeSyntax s) continue;
            foreach (var mod in s.Modifiers)
            {
                if (mod.Is(SyntaxKind.SealedKeyword))
                {
                    if (seenAbstract) conflictToken ??= mod;
                    seenSealed = true;
                }
                else if (mod.Is(SyntaxKind.AbstractKeyword))
                {
                    if (seenSealed) conflictToken ??= mod;
                    seenAbstract = true;
                }
            }
        }
        if (conflictToken is not null)
            Report(conflictToken, (s, t) => BindingErrors.PartialSealedAbstract(s, t, symbol.Name));
    }

    // ----- Partial methods (Q3(b)) -----

    void CheckPartialMethodDeclaration(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol owner)
    {
        if (!routine.IsPartial) return;
        var at = declaration.Heading.PartialKeyword ?? declaration.Heading.Keyword;
        if (!owner.IsPartial || owner.TypeKind != TypeKind.Class || owner.IsObject)
        {
            Report(at, (s, t) => BindingErrors.InvalidPartialMethod(s, t, routine.QualifiedName,
                "partial methods are only allowed inside a partial class"));
            return;
        }
        if (routine.RoutineKind != RoutineKind.Procedure)
        {
            Report(at, (s, t) => BindingErrors.InvalidPartialMethod(s, t, routine.QualifiedName,
                "partial methods must be procedures"));
            return;
        }
        if (routine.Parameters.Exists(p => p.Modifier == ParameterModifier.Out))
        {
            Report(at, (s, t) => BindingErrors.InvalidPartialMethod(s, t, routine.QualifiedName,
                "partial methods cannot have 'out' parameters"));
            return;
        }
        if (routine.IsVirtual || routine.IsOverride || routine.IsAbstract || routine.MessageId is not null
            || declaration.Directives.Any(d => d.Keyword.Text.Equals("reintroduce", StringComparison.OrdinalIgnoreCase)
                || d.Keyword.Text.Equals("message", StringComparison.OrdinalIgnoreCase)
                || d.Keyword.Text.Equals("dynamic", StringComparison.OrdinalIgnoreCase)))
        {
            Report(at, (s, t) => BindingErrors.InvalidPartialMethod(s, t, routine.QualifiedName,
                "partial methods cannot be virtual, override, abstract, dynamic, reintroduce, or message"));
        }
    }

    /// <summary>
    /// Deduplicates a repeated <c>partial procedure</c> declaration across parts of a partial class, or reports NP0014
    /// if a method mixes <c>partial</c> and non-partial declarations. Returns true if handled.
    /// </summary>
    bool TryDeduplicatePartialMethod(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type, string name)
    {
        if (type.Members?.Find(name) is not { } existingList) return false;
        foreach (var s in existingList)
        {
            if (s is not RoutineSymbol existing || !SameKey(existing, routine)) continue;
            if (!existing.IsPartial && !routine.IsPartial) return false;
            if (existing.IsPartial != routine.IsPartial)
            {
                Report(declaration.Heading.Name, (src, span) => BindingErrors.InvalidPartialMethod(src, span, routine.QualifiedName,
                    "cannot mix 'partial' and non-partial declarations of the same method"));
                return true;
            }
            if (!SameHeading(existing, routine) || existing.IsClassMethod != routine.IsClassMethod)
            {
                Report(declaration.Heading.Name, (src, span) => BindingErrors.InvalidPartialMethod(src, span, routine.QualifiedName,
                    "partial method declarations must have matching signatures"));
                return true;
            }
            compilation.Reference(declaration.Heading.Name, existing);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Records a non-call address-of (<c>@Method</c>) or method-pointer reference to a partial method so NP0014 is reported
    /// if no part implements it.
    /// </summary>
    void NotePartialAddressUse(RoutineSymbol routine, SyntaxNode at)
    {
        var original = routine.Original as RoutineSymbol ?? routine;
        if (!original.IsPartial) return;
        var targetUnit = original.Unit;
        if (targetUnit is null || targetUnit.ImplementationBound || targetUnit.Library is not null)
        {
            if (original.IsUnimplementedPartial)
                Report(at, (s, t) => BindingErrors.InvalidPartialMethod(s, t, original.QualifiedName,
                    "cannot take address of or create a method pointer to an unimplemented partial method"));
        }
        else
        {
            targetUnit.PartialAddressUses.Add((original, at));
        }
    }

    void CheckPartialAddressUses(UnitSymbol unit)
    {
        if (unit.PartialAddressUses.Count == 0) return;
        foreach (var (routine, at) in unit.PartialAddressUses)
        {
            if (routine.IsUnimplementedPartial)
                Report(at, (s, t) => BindingErrors.InvalidPartialMethod(s, t, routine.QualifiedName,
                    "cannot take address of or create a method pointer to an unimplemented partial method"));
        }
        unit.PartialAddressUses.Clear();
    }
}
