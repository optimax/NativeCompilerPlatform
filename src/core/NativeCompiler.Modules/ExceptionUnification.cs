// Cross-language exception unification at a join ("Across" slice 8, Documents/architecture/pascal-csharp-across-draft.md,
// section 10): when a values-root module (C#'s NativeCore) joins another language's root and exception model (Pascal's
// System and System.SysUtils), their base exception classes become one class (rebased onto the other language's root so it
// satisfies both hierarchies), shared built-in failure classes and shared exception classes unify into the values-root's
// classes with its parent chain (approved decision (a)), shared fields and virtual methods map onto the unified class, and
// the other language's lifetime hooks are wired to the values-root's ExceptionLifetime protocol. Single-language builds
// (no values root, or no other language's root/exception model/hooks) pass through unchanged.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeCompiler.Modules;

internal static class ExceptionUnification
{
    /// <summary>
    /// Unifies cross-language exceptions, shared failure classes, and exception lifetime hooks in a joined module.
    /// Returns <paramref name="module"/> unchanged when only one language participates. When <paramref name="sharedCore"/> is
    /// true (linking against a pre-built NativeCore DLL), NativeCore's exception class layouts, bases, and VMTs remain
    /// untouched, Pascal exception Destroy overrides become HNIR destructors, unmerged Pascal-only fields become no-ops,
    /// cross-root conversions reinterpret without a TObject check, and NotifyCaught is registered dynamically at startup.
    /// </summary>
    public static Module Unify(Module module, string? valuesRoot, List<string> roots, ExceptionModel? valuesException,
        List<ExceptionModel> otherExceptions, ExceptionHooks? valuesHooks, List<ExceptionHooks> otherHooks,
        ImmutableDictionary<Failure, FailureClass> valuesFailures, ImmutableDictionary<Failure, FailureClass> otherFailures,
        bool sharedCore = false)
    {
        if (valuesRoot is null || valuesException is null) return module;
        var otherRoot = roots.FirstOrDefault(r => r != valuesRoot);
        if (otherRoot is null && otherExceptions.Count == 0 && otherHooks.Count == 0) return module;

        var classes = module.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
        var functions = module.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
        if (!classes.TryGetValue(valuesException.Class, out var valuesExClass)) return module;

        // 1. Rebase the values-root exception class (System.Exception) onto the other language's root (System.TObject),
        // which Rebase already rebased onto valuesRoot (object), forming object -> TObject -> System.Exception.
        // In shared-core mode NativeCore.dll already fixed System.Exception's base (object) and VMT, so do not rebase it.
        var rebasedRoot = otherRoot;
        if (rebasedRoot is null && otherExceptions.Count > 0 && classes.TryGetValue(otherExceptions[0].Class, out var firstOther) && firstOther.Base is { } ob && ob != valuesRoot)
            rebasedRoot = ob;
        if (!sharedCore && rebasedRoot is not null && classes.ContainsKey(rebasedRoot) && valuesExClass.Base == valuesRoot)
            classes[valuesException.Class] = valuesExClass = valuesExClass with { Base = rebasedRoot };

        // 2. Collect class renames, method renames, field renames, unmerged fields (shared-core), and lost-ancestor fields.
        var classMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var methodMap = new Dictionary<string, string>(StringComparer.Ordinal);
        var fieldRenames = new Dictionary<(string Class, string Field), string>();
        var unmergedFields = new Dictionary<(string Class, string Field), HType>();
        var stackTraceConsumers = new List<string>();
        var valuesShared = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var sc in valuesException.SharedClasses) valuesShared.TryAdd(sc.Role, sc.Class);

        bool DerivesFrom(string cls, string ancestor)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string? cur = cls; cur is not null && seen.Add(cur); cur = classes.TryGetValue(cur, out var def) ? def.Base : null)
                if (cur == ancestor) return true;
            return false;
        }

        // Old base chains snapshot before mutating classes, used to identify lost ancestor fields.
        var oldBases = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var c in module.Classes) oldBases[c.Name] = c.Base;

        foreach (var otherEx in otherExceptions)
        {
            if (otherEx.Class == valuesException.Class || !classes.TryGetValue(otherEx.Class, out var otherExClass)) continue;
            if (!classMap.TryAdd(otherEx.Class, valuesException.Class)) continue;

            // Merge non-shared fields and TypeInfo from otherEx into valuesException (single-image), or record unmerged fields (shared-core).
            var existingFields = valuesExClass.Fields.Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
            var addedFields = new List<Field>();
            foreach (var f in otherExClass.Fields)
            {
                if (f.Name == otherEx.MessageField && valuesException.MessageField is { } vmf)
                {
                    if (f.Name != vmf) fieldRenames[(valuesException.Class, f.Name)] = vmf;
                    continue;
                }
                if (f.Name == otherEx.InnerField && valuesException.InnerField is { } vif)
                {
                    if (f.Name != vif) fieldRenames[(valuesException.Class, f.Name)] = vif;
                    continue;
                }
                if (sharedCore)
                {
                    if (!existingFields.Contains(f.Name)) unmergedFields[(valuesException.Class, f.Name)] = f.Type;
                }
                else if (existingFields.Add(f.Name))
                {
                    addedFields.Add(f);
                }
            }
            if (!sharedCore)
            {
                if (addedFields.Count > 0) valuesExClass = valuesExClass with { Fields = valuesExClass.Fields.AddRange(addedFields) };
                if (valuesExClass.TypeInfo is null && otherExClass.TypeInfo is not null)
                    valuesExClass = valuesExClass with { TypeInfo = otherExClass.TypeInfo };
                classes[valuesException.Class] = valuesExClass;
            }

            if (otherEx.ToStringMethod is { } ots && valuesException.ToStringMethod is { } vts && ots != vts && functions.ContainsKey(ots) && functions.ContainsKey(vts))
                methodMap.TryAdd(ots, vts);
            if (otherEx.GetBaseExceptionMethod is { } ogb && valuesException.GetBaseExceptionMethod is { } vgb && ogb != vgb && functions.ContainsKey(ogb) && functions.ContainsKey(vgb))
                methodMap.TryAdd(ogb, vgb);
            if (otherEx.MessageGetter is { } omg && valuesException.MessageGetter is { } vmg && omg != vmg && functions.ContainsKey(omg) && functions.ContainsKey(vmg))
                methodMap.TryAdd(omg, vmg);
            if (otherEx.StackTraceGetter is { } ostg && valuesException.StackTraceGetter is not null && ostg != valuesException.StackTraceGetter && functions.ContainsKey(ostg))
                stackTraceConsumers.Add(ostg);

            // Unify shared built-in failure classes (only classes deriving from otherEx.Class, never TObject).
            foreach (var (failure, otherFailure) in otherFailures)
            {
                if (!DerivesFrom(otherFailure.Class, otherEx.Class)) continue;
                if (valuesFailures.TryGetValue(failure, out var valuesFailure) && otherFailure.Class != valuesFailure.Class
                    && classes.ContainsKey(otherFailure.Class) && classes.ContainsKey(valuesFailure.Class))
                    classMap.TryAdd(otherFailure.Class, valuesFailure.Class);
            }

            // Unify additional shared exception classes declared by neutral role.
            foreach (var sc in otherEx.SharedClasses)
            {
                if (valuesShared.TryGetValue(sc.Role, out var vCls) && sc.Class != vCls
                    && classes.ContainsKey(sc.Class) && classes.ContainsKey(vCls))
                    classMap.TryAdd(sc.Class, vCls);
            }
        }

        // 3. Merge fields, TypeInfo, unseal if subclassed, and detect lost ancestor fields accessed on unified classes.
        // In shared-core mode, leave NativeCore classes untouched and record unmerged / lost-ancestor fields for no-op lowering.
        var lostAncestorFields = new Dictionary<(string Ancestor, string Field), HashSet<string>>();
        var unmergedLostFields = new Dictionary<(string Ancestor, string Field), (HType Type, HashSet<string> Targets)>();
        var accessedLost = FindLostAncestorFieldAccesses(module, classes, oldBases, classMap);

        foreach (var (otherName, valuesName) in classMap)
        {
            if (otherName == valuesException.Class || valuesName == valuesException.Class) continue;
            var otherCls = classes[otherName];
            var valuesCls = classes[valuesName];
            var existingFields = valuesCls.Fields.Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
            var addedFields = new List<Field>();
            foreach (var f in otherCls.Fields)
            {
                if (sharedCore)
                {
                    if (!existingFields.Contains(f.Name)) unmergedFields[(valuesName, f.Name)] = f.Type;
                }
                else if (existingFields.Add(f.Name))
                {
                    addedFields.Add(f);
                }
            }

            // Copy fields from old ancestors that are no longer in the unified class's parent chain (e.g. EExternal's
            // FRecord/ExceptionRecord for EAccessViolation unified with NullReferenceException), only where accessed.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string? anc = oldBases.GetValueOrDefault(otherName); anc is not null && seen.Add(anc); anc = oldBases.GetValueOrDefault(anc))
            {
                if (classMap.ContainsKey(anc) || DerivesFrom(valuesName, anc) || !classes.TryGetValue(anc, out var ancDef)) continue;
                if (!accessedLost.TryGetValue((otherName, anc), out var usedFields)) continue;
                foreach (var f in ancDef.Fields)
                {
                    if (!usedFields.Contains(f.Name)) continue;
                    if (sharedCore)
                    {
                        if (!unmergedLostFields.TryGetValue((anc, f.Name), out var entry))
                            unmergedLostFields[(anc, f.Name)] = entry = (f.Type, new HashSet<string>(StringComparer.Ordinal));
                        entry.Targets.Add(valuesName);
                    }
                    else
                    {
                        if (existingFields.Add(f.Name)) addedFields.Add(f);
                        if (!lostAncestorFields.TryGetValue((anc, f.Name), out var targets))
                            lostAncestorFields[(anc, f.Name)] = targets = new HashSet<string>(StringComparer.Ordinal);
                        targets.Add(valuesName);
                    }
                }
            }

            if (!sharedCore)
            {
                if (addedFields.Count > 0) valuesCls = valuesCls with { Fields = valuesCls.Fields.AddRange(addedFields) };
                if (valuesCls.TypeInfo is null && otherCls.TypeInfo is not null)
                    valuesCls = valuesCls with { TypeInfo = otherCls.TypeInfo };
                if (valuesCls.Sealed && module.Classes.Any(c => !classMap.ContainsKey(c.Name) && c.Base == otherName))
                    valuesCls = valuesCls with { Sealed = false };
                classes[valuesName] = valuesCls;
            }
        }

        // 3b. In shared-core mode, NativeCore.dll owns System.Exception's VMT: remove absorbed base Destroy, convert
        // subclass Destroy overrides into HNIR FunctionKind.Destructor, demote extra virtuals on the absorbed exception
        // base (e.g. RaisingException) to Instance, and remap/demote TObject virtual overrides on exception subclasses.
        var removedVirtuals = new HashSet<string>(StringComparer.Ordinal);
        var removedDestructors = new HashSet<string>(StringComparer.Ordinal);
        var convertedDestructors = new HashSet<string>(StringComparer.Ordinal);
        var demotedVirtuals = new HashSet<string>(StringComparer.Ordinal);
        var overrideRemap = new Dictionary<string, string>(StringComparer.Ordinal);
        var mergedAutoDestructors = new Dictionary<string, Function>(StringComparer.Ordinal);
        string? rootDestroy = null, rootToString = null, rootGetHashCode = null, rootEquals = null;
        string? valuesToString = null, valuesGetHashCode = null, valuesEquals = null;
        var rootNoOpVirtuals = new HashSet<string>(StringComparer.Ordinal);
        if (sharedCore)
        {
            foreach (var rm in module.RootMethods)
            {
                if (rm.Class == valuesRoot)
                {
                    if (rm.Role == RootRoles.ToStringMethod) valuesToString = rm.Function;
                    else if (rm.Role == RootRoles.GetHashCodeMethod) valuesGetHashCode = rm.Function;
                    else if (rm.Role == RootRoles.EqualsMethod) valuesEquals = rm.Function;
                }
                else if (rebasedRoot is not null && rm.Class == rebasedRoot)
                {
                    if (rm.Role == RootRoles.ToStringMethod) rootToString = rm.Function;
                    else if (rm.Role == RootRoles.GetHashCodeMethod) rootGetHashCode = rm.Function;
                    else if (rm.Role == RootRoles.EqualsMethod) rootEquals = rm.Function;
                    else if (rm.Role is RootRoles.FreeInstance or RootRoles.NewInstance)
                        rootNoOpVirtuals.Add(rm.Function);
                }
            }
            if (rebasedRoot is not null)
            {
                if (functions.ContainsKey(rebasedRoot + ".Destroy")) rootDestroy = rebasedRoot + ".Destroy";
                if (functions.ContainsKey(rebasedRoot + ".BeforeDestruction")) rootNoOpVirtuals.Add(rebasedRoot + ".BeforeDestruction");
                if (functions.ContainsKey(rebasedRoot + ".AfterConstruction")) rootNoOpVirtuals.Add(rebasedRoot + ".AfterConstruction");
                if (functions.ContainsKey(rebasedRoot + ".FreeInstance")) rootNoOpVirtuals.Add(rebasedRoot + ".FreeInstance");
            }

            var absorbedBases = otherExceptions.Select(o => o.Class).ToHashSet(StringComparer.Ordinal);
            bool DerivesFromAbsorbed(string? owner) =>
                owner is not null && absorbedBases.Any(ab => DerivesFrom(owner, ab));

            foreach (var f in module.Functions)
            {
                if (f.Owner is null || !absorbedBases.Contains(f.Owner) || f.Kind != FunctionKind.Virtual || methodMap.ContainsKey(f.Name)) continue;
                if ((rootDestroy is not null && f.Overrides == rootDestroy) || f.Name.EndsWith(".Destroy", StringComparison.Ordinal))
                {
                    removedVirtuals.Add(f.Name);
                    removedDestructors.Add(f.Name);
                }
                else
                {
                    demotedVirtuals.Add(f.Name);
                }
            }

            // Propagate destructor conversion and virtual demotion down exception subclass hierarchies.
            bool progressed;
            do
            {
                progressed = false;
                foreach (var f in module.Functions)
                {
                    if (f.Kind != FunctionKind.Virtual || f.Owner is null || absorbedBases.Contains(f.Owner) || methodMap.ContainsKey(f.Name)) continue;
                    if (!DerivesFromAbsorbed(f.Owner)) continue;
                    if (f.Overrides is { } ov)
                    {
                        if ((removedDestructors.Contains(ov) || convertedDestructors.Contains(ov) || ov == rootDestroy)
                            && convertedDestructors.Add(f.Name))
                        {
                            progressed = true;
                        }
                        else if (demotedVirtuals.Contains(ov) && demotedVirtuals.Add(f.Name))
                        {
                            progressed = true;
                        }
                        else if (ov == rootToString && (valuesException.ToStringMethod ?? valuesToString) is { } vts)
                        {
                            overrideRemap[f.Name] = vts;
                        }
                        else if (ov == rootGetHashCode && valuesGetHashCode is { } vgh)
                        {
                            overrideRemap[f.Name] = vgh;
                        }
                        else if ((rootNoOpVirtuals.Contains(ov) || ov == rootEquals) && demotedVirtuals.Add(f.Name))
                        {
                            progressed = true;
                        }
                    }
                }
            } while (progressed);

            // If an exception subclass already has a compiler-synthesized HNIR destructor (e.g. for [Weak] fields),
            // fold its body into the converted Destroy destructor so each class has at most one FunctionKind.Destructor.
            if (convertedDestructors.Count > 0)
            {
                var existingDtorByOwner = new Dictionary<string, Function>(StringComparer.Ordinal);
                foreach (var f in module.Functions)
                    if (f.Kind == FunctionKind.Destructor && f.Owner is not null)
                        existingDtorByOwner.TryAdd(f.Owner, f);
                foreach (var name in convertedDestructors)
                {
                    if (functions.TryGetValue(name, out var dtor) && dtor.Owner is not null
                        && existingDtorByOwner.TryGetValue(dtor.Owner, out var autoDtor))
                    {
                        mergedAutoDestructors[name] = autoDtor;
                        removedVirtuals.Add(autoDtor.Name);
                    }
                }
            }
        }

        // 4. Remove absorbed classes and replaced/removed virtual methods, convert shared-core destructors/demotions,
        // then apply HnirRenaming across the module.
        var keptClasses = ImmutableArray.CreateBuilder<ClassDef>(module.Classes.Length);
        foreach (var c in module.Classes)
            if (!classMap.ContainsKey(c.Name)) keptClasses.Add(classes[c.Name]);

        var keptFunctions = ImmutableArray.CreateBuilder<Function>(module.Functions.Length);
        foreach (var f in module.Functions)
        {
            if (methodMap.ContainsKey(f.Name) || removedVirtuals.Contains(f.Name)) continue;
            var fn = f;
            if (convertedDestructors.Contains(f.Name))
            {
                var body = fn.Body;
                var locals = fn.Locals;
                if (mergedAutoDestructors.TryGetValue(f.Name, out var autoDtor) && body is not null && autoDtor.Body is not null)
                {
                    var extraStmts = autoDtor.Body.Statements;
                    if (!autoDtor.Parameters.IsEmpty && !fn.Parameters.IsEmpty && autoDtor.Parameters[0].Name != fn.Parameters[0].Name)
                        extraStmts = RenameParam(extraStmts, autoDtor.Parameters[0].Name, fn.Parameters[0].Name);
                    body = new Block([.. body.Statements, .. extraStmts]);
                    locals = locals.AddRange(autoDtor.Locals);
                }
                fn = body is not null
                    ? fn with { Kind = FunctionKind.Destructor, Overrides = null, Locals = locals, Body = body }
                    : fn with { Kind = FunctionKind.Destructor, Overrides = null, Locals = locals };
            }
            else if (demotedVirtuals.Contains(f.Name))
            {
                fn = fn with { Kind = FunctionKind.Instance, Overrides = null };
            }
            else if (overrideRemap.TryGetValue(f.Name, out var newOv))
            {
                fn = fn with { Overrides = newOv };
            }
            keptFunctions.Add(fn);
        }

        var updated = module with
        {
            Classes = keptClasses.ToImmutable(),
            Functions = keptFunctions.ToImmutable(),
        };

        if (classMap.Count > 0 || methodMap.Count > 0)
        {
            var renameMap = new Dictionary<string, string>(classMap, StringComparer.Ordinal);
            foreach (var (k, v) in methodMap) renameMap.TryAdd(k, v);
            updated = HnirRenaming.Rename(updated, renameMap);
        }

        // Deduplicate TypeInfos by Key if two unified classes both had entries.
        if (!updated.TypeInfos.IsEmpty)
        {
            var seenKeys = new Dictionary<string, int>(StringComparer.Ordinal);
            var deduped = new List<TypeInfoEntry>(updated.TypeInfos.Length);
            bool changed = false;
            foreach (var entry in updated.TypeInfos)
            {
                var key = entry.Key;
                if (!seenKeys.TryGetValue(key, out var idx))
                {
                    seenKeys[key] = deduped.Count;
                    deduped.Add(entry);
                }
                else
                {
                    changed = true;
                    if (deduped[idx].Global is null && entry.Global is not null) deduped[idx] = entry;
                }
            }
            if (changed) updated = updated with { TypeInfos = [.. deduped] };
        }

        // 5. Rewrite FieldRef / FieldOffset for unified fields and lost-ancestor fields, and wire stack-trace & lifetime hooks.
        var finalClasses = updated.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
        bool DerivesFinal(string cls, string ancestor)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string? cur = cls; cur is not null && seen.Add(cur); cur = finalClasses.TryGetValue(cur, out var def) ? def.Base : null)
                if (cur == ancestor) return true;
            return false;
        }

        var rewired = new Dictionary<string, Function>(StringComparer.Ordinal);
        var finalFunctions = updated.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);

        // Wire stack trace consumer stubs (System.SysUtils._ExceptionStackTrace -> System.Exception.get_StackTrace()).
        if (valuesException.StackTraceGetter is { } vStack && finalFunctions.ContainsKey(vStack))
        {
            foreach (var consumer in stackTraceConsumers)
            {
                if (!finalFunctions.TryGetValue(consumer, out var fn) || fn.Parameters.Length != 1) continue;
                var body = Block.Of(new Return(new VirtualCall(vStack, [new ParamRef(fn.Parameters[0].Name)])));
                rewired[consumer] = fn with { Locals = [], Body = body };
            }
        }

        // Wire lifetime hooks (System._ExceptionRaised/_ExceptionCaught/_ExceptionReleased/_ExceptionAcquired/_ExceptionUnacquired
        // -> NativeCore.ExceptionLifetime, NativeCore.ExceptionLifetime.NotifyCaught -> System._ClearRaised, and silence CaughtElsewhere).
        var addedNotifyFunctions = new List<Function>();
        var addedNotifyInits = new List<string>();
        var addedNotifyFins = new List<string>();
        var registeredClears = new HashSet<string>(StringComparer.Ordinal);
        if (valuesHooks is not null && otherHooks.Count > 0)
        {
            var exType = new ClassType(valuesException.Class);
            foreach (var oh in otherHooks)
            {
                WireBoolHook(oh.Thrown, valuesHooks.Thrown, twoArgs: true, valuesException.Class, exType, finalFunctions, rewired);
                WireBoolHook(oh.Caught, valuesHooks.Caught, twoArgs: true, valuesException.Class, exType, finalFunctions, rewired);
                WireBoolHook(oh.Released, valuesHooks.Released, twoArgs: false, valuesException.Class, exType, finalFunctions, rewired);
                WireBoolHook(oh.Acquired, valuesHooks.Acquired, twoArgs: false, valuesException.Class, exType, finalFunctions, rewired);
                WireBoolHook(oh.Unacquired, valuesHooks.Unacquired, twoArgs: false, valuesException.Class, exType, finalFunctions, rewired);
                if (valuesHooks.ClearRaised is { } notifyName && oh.ClearRaised is { } clearName && rebasedRoot is not null
                    && finalFunctions.ContainsKey(clearName))
                {
                    if (!sharedCore)
                    {
                        if (finalFunctions.TryGetValue(notifyName, out var notifyFn) && notifyFn.Parameters.Length == 1)
                        {
                            var p = new ParamRef(notifyFn.Parameters[0].Name);
                            var body = Block.Of(new If(new IsInstance(p, rebasedRoot),
                                Block.Of(new ExprStmt(new Call(clearName, [new HConvert(p, new ClassType(rebasedRoot))]))), null));
                            rewired[notifyName] = notifyFn with { Locals = [], Body = body };
                        }
                    }
                    else if (registeredClears.Add(clearName))
                    {
                        var paren = notifyName.IndexOf('(');
                        var dot = paren >= 0 ? notifyName.LastIndexOf('.', paren) : notifyName.LastIndexOf('.');
                        var prefix = dot > 0 ? notifyName[..dot] : "";
                        Function? FindHook(string method)
                        {
                            var full = prefix.Length > 0 ? prefix + "." + method : method;
                            if (finalFunctions.TryGetValue(full, out var exact)) return exact;
                            var withParen = full + "(";
                            foreach (var (k, v) in finalFunctions)
                                if (k.StartsWith(withParen, StringComparison.Ordinal)) return v;
                            return null;
                        }
                        if (FindHook("RegisterNotifyCaught") is { } registerFn
                            && FindHook("UnregisterNotifyCaught") is { } unregisterFn
                            && registerFn.Parameters is [{ Type: DelegateType delType }] && delType.Parameters.Length == 1)
                        {
                            var paramType = delType.Parameters[0];
                            var bridgeName = "$notifyClearRaised." + clearName;
                            var regName = "$registerNotifyCaught." + clearName;
                            var unregName = "$unregisterNotifyCaught." + clearName;
                            var pTaken = new ParamRef("taken");
                            var cond = new Binary(BinaryOp.LogicalOr,
                                new IsInstance(pTaken, rebasedRoot),
                                new IsInstance(pTaken, valuesException.Class));
                            var tmpRef = new LocalRef("$tmp");
                            var reinterpreted = new Deref(new HConvert(new AddressOf(tmpRef), new PointerType(new ClassType(rebasedRoot))));
                            var bridge = new Function(bridgeName, FunctionKind.Static, null,
                                [new Parameter("taken", paramType)], HType.Void,
                                [new Local("$tmp", paramType)],
                                Block.Of(
                                    new If(cond, Block.Of(
                                        new Assign(tmpRef, pTaken),
                                        new ExprStmt(new Call(clearName, [reinterpreted]))), null),
                                    new Return(null)));
                            var delLocal = new LocalRef("d");
                            var regFn = new Function(regName, FunctionKind.Static, null, [], HType.Void,
                                [new Local("d", delType)],
                                Block.Of(
                                    new Assign(delLocal, new MakeDelegate(bridgeName, null, delType)),
                                    new ExprStmt(new Call(registerFn.Name, [delLocal])),
                                    new Return(null)));
                            var unregFn = new Function(unregName, FunctionKind.Static, null, [], HType.Void,
                                [new Local("d", delType)],
                                Block.Of(
                                    new Assign(delLocal, new MakeDelegate(bridgeName, null, delType)),
                                    new ExprStmt(new Call(unregisterFn.Name, [delLocal])),
                                    new Return(null)));
                            addedNotifyFunctions.Add(bridge);
                            addedNotifyFunctions.Add(regFn);
                            addedNotifyFunctions.Add(unregFn);
                            addedNotifyInits.Add(regName);
                            addedNotifyFins.Add(unregName);
                        }
                        // Also register the other language's root Free role (e.g. System.TObject.Free) with NativeCore's
                        // ExceptionLifetime.RegisterFreeOther so a bare catch in another image runs TObject.Destroy/Free.
                        var rootFreeFn = updated.RootMethods.FirstOrDefault(rm => rm.Class == rebasedRoot && rm.Role == RootRoles.Free)?.Function;
                        if (rootFreeFn is not null && finalFunctions.ContainsKey(rootFreeFn)
                            && FindHook("RegisterFreeOther") is { } regFreeFn
                            && FindHook("UnregisterFreeOther") is { } unregFreeFn
                            && regFreeFn.Parameters is [{ Type: DelegateType freeDelType }] && freeDelType.Parameters.Length == 1)
                        {
                            var freeParamType = freeDelType.Parameters[0];
                            var freeBridgeName = "$freeOtherRoot." + rebasedRoot;
                            var freeRegName = "$registerFreeOther." + rebasedRoot;
                            var freeUnregName = "$unregisterFreeOther." + rebasedRoot;
                            var pObj = new ParamRef("obj");
                            var freeBridge = new Function(freeBridgeName, FunctionKind.Static, null,
                                [new Parameter("obj", freeParamType)], HType.Bool, [],
                                Block.Of(
                                    new If(new IsInstance(pObj, rebasedRoot), Block.Of(
                                        new ExprStmt(new Call(rootFreeFn, [new HConvert(pObj, new ClassType(rebasedRoot))])),
                                        new Return(new Const(true, HType.Bool))), null),
                                    new Return(new Const(false, HType.Bool))));
                            var delLocal = new LocalRef("d");
                            var freeReg = new Function(freeRegName, FunctionKind.Static, null, [], HType.Void,
                                [new Local("d", freeDelType)],
                                Block.Of(
                                    new Assign(delLocal, new MakeDelegate(freeBridgeName, null, freeDelType)),
                                    new ExprStmt(new Call(regFreeFn.Name, [delLocal])),
                                    new Return(null)));
                            var freeUnreg = new Function(freeUnregName, FunctionKind.Static, null, [], HType.Void,
                                [new Local("d", freeDelType)],
                                Block.Of(
                                    new Assign(delLocal, new MakeDelegate(freeBridgeName, null, freeDelType)),
                                    new ExprStmt(new Call(unregFreeFn.Name, [delLocal])),
                                    new Return(null)));
                            addedNotifyFunctions.Add(freeBridge);
                            addedNotifyFunctions.Add(freeReg);
                            addedNotifyFunctions.Add(freeUnreg);
                            addedNotifyInits.Add(freeRegName);
                            addedNotifyFins.Add(freeUnregName);
                        }
                    }
                }
            }
            // Silence RootRoles.Caught (CaughtElsewhere) on valuesRoot because Pascal's _HandlerStarts now calls ExceptionLifetime.Caught directly.
            // In shared-core mode, NativeCore.dll owns CaughtElsewhere, so remove the RootMethod entry from this image instead of mutating it.
            if (sharedCore)
            {
                var keptRootMethods = updated.RootMethods.Where(rm => !(rm.Class == valuesRoot && rm.Role == RootRoles.Caught)).ToImmutableArray();
                if (keptRootMethods.Length != updated.RootMethods.Length)
                    updated = updated with { RootMethods = keptRootMethods };
            }
            else
            {
                foreach (var rm in updated.RootMethods)
                {
                    if (rm.Class == valuesRoot && rm.Role == RootRoles.Caught && finalFunctions.TryGetValue(rm.Function, out var caughtFn))
                        rewired[rm.Function] = caughtFn with { Locals = [], Body = Block.Of() };
                }
            }
        }

        var sharedCtx = sharedCore && rebasedRoot is not null
            ? new SharedCoreContext(valuesException.Class, rebasedRoot, finalClasses, finalFunctions,
                updated.Globals.ToDictionary(g => g.Name, StringComparer.Ordinal),
                unmergedFields, unmergedLostFields, removedDestructors, convertedDestructors, demotedVirtuals,
                rootDestroy, rootNoOpVirtuals, rootToString, rootGetHashCode, rootEquals,
                valuesException.ToStringMethod ?? valuesToString, valuesGetHashCode, valuesEquals, DerivesFinal)
            : null;
        var needsRewrite = fieldRenames.Count > 0 || lostAncestorFields.Count > 0 || sharedCtx is not null;
        if (needsRewrite || rewired.Count > 0 || addedNotifyFunctions.Count > 0)
        {
            var rewritten = ImmutableArray.CreateBuilder<Function>(updated.Functions.Length + addedNotifyFunctions.Count);
            foreach (var f in updated.Functions)
            {
                if (rewired.TryGetValue(f.Name, out var replaced))
                {
                    rewritten.Add(replaced);
                    continue;
                }
                rewritten.Add(needsRewrite ? RewriteFunction(f, fieldRenames, lostAncestorFields, DerivesFinal, sharedCtx) : f);
            }
            rewritten.AddRange(addedNotifyFunctions);
            updated = updated with
            {
                Functions = rewritten.ToImmutable(),
                Capabilities = addedNotifyFunctions.Count > 0 ? updated.Capabilities.Add(Capabilities.Delegates) : updated.Capabilities,
                Initializers = addedNotifyInits.Count > 0 ? [.. addedNotifyInits, .. updated.Initializers] : updated.Initializers,
                Finalizers = addedNotifyFins.Count > 0 ? [.. updated.Finalizers, .. addedNotifyFins] : updated.Finalizers,
            };
        }

        return updated;
    }

    static void WireBoolHook(string? consumerName, string? providerName, bool twoArgs, string exClassName, ClassType exType,
        Dictionary<string, Function> functions, Dictionary<string, Function> rewired)
    {
        if (consumerName is null || providerName is null) return;
        if (!functions.TryGetValue(consumerName, out var fn) || !functions.ContainsKey(providerName)) return;
        if (fn.Parameters.Length != (twoArgs ? 2 : 1)) return;
        var p0 = new ParamRef(fn.Parameters[0].Name);
        ImmutableArray<Expr> args = twoArgs
            ? [new HConvert(p0, exType), new ParamRef(fn.Parameters[1].Name)]
            : [new HConvert(p0, exType)];
        var body = Block.Of(
            new If(new IsInstance(p0, exClassName), Block.Of(new ExprStmt(new Call(providerName, args)), new Return(new Const(true, HType.Bool))), null),
            new Return(new Const(false, HType.Bool)));
        rewired[consumerName] = fn with { Locals = [], Body = body };
    }

    /// <summary>
    /// Scans functions for FieldRef accesses targeting an old ancestor class on an instance statically typed as one of the
    /// unified classes (or a subclass of one), returning which fields of that ancestor each unified class actually reads/writes.
    /// </summary>
    static Dictionary<(string OtherClass, string Ancestor), HashSet<string>> FindLostAncestorFieldAccesses(
        Module module, Dictionary<string, ClassDef> classes, Dictionary<string, string?> oldBases, Dictionary<string, string> classMap)
    {
        var result = new Dictionary<(string, string), HashSet<string>>();
        if (classMap.Count == 0) return result;

        // Collect all old ancestors of mapped classes that are not themselves mapped and have fields.
        var candidateAncestors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var otherName in classMap.Keys)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string? anc = oldBases.GetValueOrDefault(otherName); anc is not null && seen.Add(anc); anc = oldBases.GetValueOrDefault(anc))
                if (!classMap.ContainsKey(anc) && classes.TryGetValue(anc, out var def) && !def.Fields.IsEmpty)
                    candidateAncestors.Add(anc);
        }
        if (candidateAncestors.Count == 0) return result;

        string? UnifiedRootOf(string cls)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (string? cur = cls; cur is not null && seen.Add(cur); cur = oldBases.GetValueOrDefault(cur))
                if (classMap.ContainsKey(cur)) return cur;
            return null;
        }

        var pending = new List<object>();
        foreach (var f in module.Functions)
        {
            if (f.Body is null) continue;
            var vars = VariableTypes(f);
            pending.Clear();
            pending.Add(f.Body);
            while (pending.Count > 0)
            {
                var node = pending[^1];
                pending.RemoveAt(pending.Count - 1);
                if (node is FieldRef fr && candidateAncestors.Contains(fr.Class))
                {
                    if (StaticClassOf(fr.Instance, vars) is { } instCls && UnifiedRootOf(instCls) is { } unifiedOther)
                    {
                        if (!result.TryGetValue((unifiedOther, fr.Class), out var fields))
                            result[(unifiedOther, fr.Class)] = fields = new HashSet<string>(StringComparer.Ordinal);
                        fields.Add(fr.Field);
                    }
                }
                Nodes.AddChildren(node, pending);
            }
        }
        return result;
    }

    static Dictionary<string, HType> VariableTypes(Function f)
    {
        var vars = new Dictionary<string, HType>(StringComparer.Ordinal);
        foreach (var p in f.Parameters) vars[p.Name] = p.Type;
        foreach (var l in f.Locals) vars[l.Name] = l.Type;
        return vars;
    }

    static string? StaticClassOf(Expr expr, Dictionary<string, HType> vars) => expr switch
    {
        ParamRef p when vars.TryGetValue(p.Name, out var pt) && pt is ClassType ct => ct.Name,
        LocalRef l when vars.TryGetValue(l.Name, out var lt) && lt is ClassType ct => ct.Name,
        HConvert { To: ClassType ct } => ct.Name,
        New n => n.Class,
        _ => null,
    };

    sealed record SharedCoreContext(
        string ExceptionClass,
        string RebasedRoot,
        Dictionary<string, ClassDef> Classes,
        Dictionary<string, Function> Functions,
        Dictionary<string, Global> Globals,
        Dictionary<(string Class, string Field), HType> UnmergedFields,
        Dictionary<(string Ancestor, string Field), (HType Type, HashSet<string> Targets)> UnmergedLostFields,
        HashSet<string> RemovedDestructors,
        HashSet<string> ConvertedDestructors,
        HashSet<string> DemotedVirtuals,
        string? RootDestroy,
        HashSet<string> RootNoOpVirtuals,
        string? RootToString,
        string? RootGetHashCode,
        string? RootEquals,
        string? ValuesToString,
        string? ValuesGetHashCode,
        string? ValuesEquals,
        Func<string, string, bool> Derives);

    static ImmutableArray<Stmt> RenameParam(ImmutableArray<Stmt> stmts, string oldName, string newName)
    {
        Expr E(Expr e) => e switch
        {
            ParamRef p when p.Name == oldName => new ParamRef(newName),
            FieldRef fr => fr with { Instance = E(fr.Instance) },
            AddressOf ao => ao with { Place = E(ao.Place) },
            Deref dr => dr with { Pointer = E(dr.Pointer) },
            HConvert cv => cv with { Value = E(cv.Value) },
            Call c => c with { Arguments = [.. c.Arguments.Select(E)] },
            VirtualCall vc => vc with { Arguments = [.. vc.Arguments.Select(E)] },
            Binary b => b with { Left = E(b.Left), Right = E(b.Right) },
            Unary u => u with { Operand = E(u.Operand) },
            _ => e,
        };
        Stmt S(Stmt s) => s switch
        {
            Block b => b with { Statements = [.. b.Statements.Select(S)] },
            ExprStmt es => es with { Expression = E(es.Expression) },
            Assign a => a with { Target = E(a.Target), Value = E(a.Value) },
            Release rl => rl with { Value = E(rl.Value) },
            If i => i with { Condition = E(i.Condition), Then = (Block)S(i.Then), Else = i.Else is null ? null : (Block)S(i.Else) },
            _ => s,
        };
        return [.. stmts.Select(S)];
    }

    static Function RewriteFunction(Function f, Dictionary<(string Class, string Field), string> fieldRenames,
        Dictionary<(string Ancestor, string Field), HashSet<string>> lostAncestorFields, Func<string, string, bool> derives,
        SharedCoreContext? shared)
    {
        if (f.Body is null) return f;
        var vars = VariableTypes(f);
        var changed = false;
        var addedLocals = new List<Local>();
        var tmpIndex = 0;
        var inConvertedDestructor = shared is not null && shared.ConvertedDestructors.Contains(f.Name);

        HType? TypeOfExpr(Expr e)
        {
            if (shared is null) return null;
            switch (e)
            {
                case ParamRef p: return vars.GetValueOrDefault(p.Name);
                case LocalRef l: return vars.GetValueOrDefault(l.Name);
                case GlobalRef g: return shared.Globals.TryGetValue(g.Name, out var gd) ? gd.Type : null;
                case HConvert cv: return cv.To;
                case New n: return new ClassType(n.Class) { TypeArguments = n.TypeArguments };
                case NewThrough nt: return TypeOfExpr(nt.Handle) is ClassHandleType nh ? new ClassType(nh.Class) : null;
                case BeginInstance bi: return TypeOfExpr(bi.Handle) is ClassHandleType bh ? new ClassType(bh.Class) : null;
                case Call c: return shared.Functions.TryGetValue(c.Function, out var cf) ? cf.Return : null;
                case VirtualCall vc: return shared.Functions.TryGetValue(vc.Function, out var vf) ? vf.Return : null;
                case ClassHandleCall chc: return ClassHandleCall.ResultType(chc.Op);
                case Invoke inv: return TypeOfExpr(inv.Delegate) is DelegateType dt ? dt.Return : null;
                case ClassOf co: return TypeOfExpr(co.Instance) is ClassType ct ? new ClassHandleType(ct.Name) : null;
                case ClassHandle ch: return new ClassHandleType(ch.Class);
                case FieldRef fr:
                {
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    for (string? cur = fr.Class; cur is not null && seen.Add(cur) && shared.Classes.TryGetValue(cur, out var def); cur = def.Base)
                        foreach (var fld in def.Fields)
                            if (fld.Name == fr.Field) return fld.Type;
                    return null;
                }
                case ArrayElement ae: return TypeOfExpr(ae.Array) is ArrayType at ? at.Element : null;
                case Deref dr: return TypeOfExpr(dr.Pointer) is PointerType pt ? pt.Element : null;
                case Conditional cond: return TypeOfExpr(cond.Then) ?? TypeOfExpr(cond.Else);
                case Sequence seq: return TypeOfExpr(seq.Value);
                case Take tk: return TypeOfExpr(tk.Place);
                case Retain rt: return TypeOfExpr(rt.Value);
                case CopyOf cp: return TypeOfExpr(cp.Object);
                case Unbox ub: return ub.Type;
                case Default d: return d.Type;
                case Const c: return c.Type;
                default: return null;
            }
        }

        bool IsExceptionClass(HType? t) =>
            shared is not null && t is ClassType { TypeArguments.IsEmpty: true } ct && derives(ct.Name, shared.ExceptionClass);

        bool IsRebasedRoot(HType? t) =>
            shared is not null && t is ClassType { TypeArguments.IsEmpty: true } ct && ct.Name == shared.RebasedRoot;

        bool IsUnrelatedHandlePair(HType? from, HType? to) =>
            shared is not null && from is ClassHandleType fh && to is ClassHandleType th
            && ((derives(fh.Class, shared.ExceptionClass) && th.Class == shared.RebasedRoot)
                || (fh.Class == shared.RebasedRoot && derives(th.Class, shared.ExceptionClass)));

        Expr ReinterpretToRoot(Expr expr, HType fromType)
        {
            changed = true;
            var name = $"$ex2root.{tmpIndex++}";
            var local = new Local(name, fromType);
            addedLocals.Add(local);
            vars[name] = fromType;
            var lref = new LocalRef(name);
            return new Sequence([new Assign(lref, expr)],
                new Deref(new HConvert(new AddressOf(lref), new PointerType(new ClassType(shared!.RebasedRoot)))));
        }

        Expr CoerceIfNeeded(Expr expr, HType? expected)
        {
            if (shared is null || expected is null) return expr;
            var actual = TypeOfExpr(expr);
            if (IsRebasedRoot(expected) && IsExceptionClass(actual))
                return ReinterpretToRoot(expr, actual!);
            if (expected is ClassHandleType toH && IsUnrelatedHandlePair(actual, toH))
            {
                changed = true;
                return new HConvert(new HConvert(expr, new PointerType(HType.Void)), toH);
            }
            return expr;
        }

        bool IsUnmergedFieldRef(FieldRef fr, out HType fieldType)
        {
            fieldType = HType.Void;
            if (shared is null) return false;
            if (shared.UnmergedFields.TryGetValue((fr.Class, fr.Field), out var found))
            {
                fieldType = found;
                return true;
            }
            if (shared.UnmergedLostFields.TryGetValue((fr.Class, fr.Field), out var lost)
                && TypeOfExpr(fr.Instance) is ClassType ct && !derives(ct.Name, fr.Class)
                && lost.Targets.Any(t => derives(ct.Name, t)))
            {
                fieldType = lost.Type;
                return true;
            }
            return false;
        }

        bool RootsAtUnmergedField(Expr e) => e switch
        {
            FieldRef fr => IsUnmergedFieldRef(fr, out _) || RootsAtUnmergedField(fr.Instance),
            ArrayElement ae => RootsAtUnmergedField(ae.Array),
            Deref dr => RootsAtUnmergedField(dr.Pointer),
            AddressOf ao => RootsAtUnmergedField(ao.Place),
            HConvert cv => RootsAtUnmergedField(cv.Value),
            Binary b => RootsAtUnmergedField(b.Left) || RootsAtUnmergedField(b.Right),
            _ => false,
        };

        bool TakesUnmergedAddress(Expr arg) => arg switch
        {
            AddressOf ao => RootsAtUnmergedField(ao.Place),
            HConvert { Value: var inner } => TakesUnmergedAddress(inner),
            _ => false,
        };

        ImmutableArray<Expr> CoerceArguments(string calleeName, ImmutableArray<Expr> args, int paramOffset)
        {
            if (shared is null || !shared.Functions.TryGetValue(calleeName, out var callee)) return args;
            Expr[]? copy = null;
            for (int i = 0; i < args.Length && i + paramOffset < callee.Parameters.Length; i++)
            {
                var p = callee.Parameters[i + paramOffset];
                if (p.ByRef) continue;
                var coerced = CoerceIfNeeded(args[i], p.Type);
                if (!ReferenceEquals(coerced, args[i]))
                {
                    copy ??= [.. args];
                    copy[i] = coerced;
                }
            }
            return copy is null ? args : [.. copy];
        }

        Block RewriteBlock(Block b)
        {
            var list = RewriteStmts(b.Statements);
            return list == b.Statements ? b : b with { Statements = list };
        }

        ImmutableArray<Stmt> RewriteStmts(ImmutableArray<Stmt> stmts)
        {
            Stmt[]? copy = null;
            for (int i = 0; i < stmts.Length; i++)
            {
                var r = RewriteStmt(stmts[i]);
                if (!ReferenceEquals(r, stmts[i]))
                {
                    copy ??= [.. stmts];
                    copy[i] = r;
                    changed = true;
                }
            }
            return copy is null ? stmts : [.. copy];
        }

        ImmutableArray<Expr> RewriteExprs(ImmutableArray<Expr> exprs)
        {
            Expr[]? copy = null;
            for (int i = 0; i < exprs.Length; i++)
            {
                var r = RewriteExpr(exprs[i]);
                if (!ReferenceEquals(r, exprs[i]))
                {
                    copy ??= [.. exprs];
                    copy[i] = r;
                    changed = true;
                }
            }
            return copy is null ? exprs : [.. copy];
        }

        Stmt RewriteStmt(Stmt s)
        {
            switch (s)
            {
                case Block b: return RewriteBlock(b);
                case ExprStmt e:
                {
                    if (shared is not null)
                    {
                        if (e.Expression is Call callStmt)
                        {
                            if ((inConvertedDestructor && (shared.RemovedDestructors.Contains(callStmt.Function)
                                    || shared.ConvertedDestructors.Contains(callStmt.Function)
                                    || callStmt.Function == shared.RootDestroy))
                                || shared.RemovedDestructors.Contains(callStmt.Function))
                            {
                                changed = true;
                                return Block.Of();
                            }
                            if (callStmt.Arguments.Any(TakesUnmergedAddress))
                            {
                                changed = true;
                                return Block.Of();
                            }
                        }
                        else if (e.Expression is VirtualCall vcStmt && !vcStmt.Arguments.IsEmpty)
                        {
                            if (inConvertedDestructor && (shared.RemovedDestructors.Contains(vcStmt.Function)
                                || shared.ConvertedDestructors.Contains(vcStmt.Function)
                                || vcStmt.Function == shared.RootDestroy))
                            {
                                changed = true;
                                return Block.Of();
                            }
                            if (shared.RemovedDestructors.Contains(vcStmt.Function)
                                || shared.ConvertedDestructors.Contains(vcStmt.Function)
                                || (vcStmt.Function == shared.RootDestroy && IsExceptionClass(TypeOfExpr(vcStmt.Arguments[0]))))
                            {
                                changed = true;
                                return new Free(RewriteExpr(vcStmt.Arguments[0]));
                            }
                            if (shared.RootNoOpVirtuals.Contains(vcStmt.Function) && IsExceptionClass(TypeOfExpr(vcStmt.Arguments[0])))
                            {
                                changed = true;
                                return Block.Of();
                            }
                        }
                    }
                    var ne = RewriteExpr(e.Expression);
                    return ReferenceEquals(ne, e.Expression) ? e : e with { Expression = ne };
                }
                case Assign a:
                {
                    if (RootsAtUnmergedField(a.Target))
                    {
                        changed = true;
                        var nvSide = RewriteExpr(a.Value);
                        return nvSide is Call or VirtualCall or New ? new ExprStmt(nvSide) : Block.Of();
                    }
                    var nt = RewriteExpr(a.Target);
                    var nv = CoerceIfNeeded(RewriteExpr(a.Value), TypeOfExpr(nt));
                    return ReferenceEquals(nt, a.Target) && ReferenceEquals(nv, a.Value) ? a : a with { Target = nt, Value = nv };
                }
                case If i:
                {
                    var nc = RewriteExpr(i.Condition);
                    var nt = RewriteBlock(i.Then);
                    var ne = i.Else is null ? null : RewriteBlock(i.Else);
                    return ReferenceEquals(nc, i.Condition) && ReferenceEquals(nt, i.Then) && ReferenceEquals(ne, i.Else)
                        ? i : i with { Condition = nc, Then = nt, Else = ne };
                }
                case While w:
                {
                    var nc = RewriteExpr(w.Condition);
                    var nb = RewriteBlock(w.Body);
                    var ns = w.Step is null ? null : RewriteBlock(w.Step);
                    return ReferenceEquals(nc, w.Condition) && ReferenceEquals(nb, w.Body) && ReferenceEquals(ns, w.Step)
                        ? w : w with { Condition = nc, Body = nb, Step = ns };
                }
                case BreakableBlock bb:
                    return RewriteBlock(bb.Body) is var nbb && !ReferenceEquals(nbb, bb.Body) ? bb with { Body = nbb } : bb;
                case Return r when r.Value is not null:
                {
                    var nv = CoerceIfNeeded(RewriteExpr(r.Value), f.Return);
                    return ReferenceEquals(nv, r.Value) ? r : r with { Value = nv };
                }
                case BindRef br:
                    return RewriteExpr(br.Place) is var np && !ReferenceEquals(np, br.Place) ? br with { Place = np } : br;
                case Free fr:
                    return RewriteExpr(fr.Instance) is var ni && !ReferenceEquals(ni, fr.Instance) ? fr with { Instance = ni } : fr;
                case EndInstance ei:
                    return RewriteExpr(ei.Instance) is var nei && !ReferenceEquals(nei, ei.Instance) ? ei with { Instance = nei } : ei;
                case Release rl:
                    return RewriteExpr(rl.Value) is var nrl && !ReferenceEquals(nrl, rl.Value) ? rl with { Value = nrl } : rl;
                case Throw th:
                    return RewriteExpr(th.Exception) is var nth && !ReferenceEquals(nth, th.Exception) ? th with { Exception = nth } : th;
                case FailFast ff when ff.Message is not null:
                    return RewriteExpr(ff.Message) is var nff && !ReferenceEquals(nff, ff.Message) ? ff with { Message = nff } : ff;
                case Try t:
                    return RewriteTry(t);
                default:
                    return s;
            }
        }

        Try RewriteTry(Try t)
        {
            var nb = RewriteBlock(t.Body);
            var nf = t.Finally is null ? null : RewriteBlock(t.Finally);
            Catch[]? nc = null;
            for (int i = 0; i < t.Catches.Length; i++)
            {
                var c = t.Catches[i];
                var cf = c.Filter is null ? null : RewriteExpr(c.Filter);
                var cb = RewriteBlock(c.Body);
                if (!ReferenceEquals(cf, c.Filter) || !ReferenceEquals(cb, c.Body))
                {
                    nc ??= [.. t.Catches];
                    nc[i] = c with { Filter = cf, Body = cb };
                    changed = true;
                }
            }
            return ReferenceEquals(nb, t.Body) && ReferenceEquals(nf, t.Finally) && nc is null
                ? t : t with { Body = nb, Catches = nc is null ? t.Catches : [.. nc], Finally = nf };
        }

        Expr RewriteExpr(Expr e)
        {
            switch (e)
            {
                case FieldRef fr:
                {
                    if (IsUnmergedFieldRef(fr, out var unmergedType))
                    {
                        changed = true;
                        return new Default(unmergedType);
                    }
                    var ni = RewriteExpr(fr.Instance);
                    var cls = fr.Class;
                    var fld = fr.Field;
                    if (fieldRenames.TryGetValue((cls, fld), out var mapped)) fld = mapped;
                    else if (lostAncestorFields.TryGetValue((cls, fld), out var targets)
                        && StaticClassOf(ni, vars) is { } instCls && !derives(instCls, cls))
                    {
                        foreach (var target in targets)
                            if (derives(instCls, target)) { cls = target; break; }
                    }
                    if (!ReferenceEquals(ni, fr.Instance) || cls != fr.Class || fld != fr.Field)
                    {
                        changed = true;
                        return fr with { Instance = ni, Class = cls, Field = fld };
                    }
                    return fr;
                }
                case FieldOffset fo when fo.Type is ClassType ct && shared is not null && shared.UnmergedFields.ContainsKey((ct.Name, fo.Field)):
                    changed = true;
                    return new Const(0L, HType.I64);
                case FieldOffset fo when fo.Type is ClassType ct && fieldRenames.TryGetValue((ct.Name, fo.Field), out var mapped):
                    changed = true;
                    return fo with { Field = mapped };
                case ArrayElement ae:
                {
                    var na = RewriteExpr(ae.Array); var ni = RewriteExpr(ae.Index);
                    return ReferenceEquals(na, ae.Array) && ReferenceEquals(ni, ae.Index) ? ae : ae with { Array = na, Index = ni };
                }
                case ArrayLength al:
                {
                    var na = RewriteExpr(al.Array);
                    return ReferenceEquals(na, al.Array) ? al : al with { Array = na };
                }
                case ArrayIsUnique au:
                {
                    var na = RewriteExpr(au.Array);
                    return ReferenceEquals(na, au.Array) ? au : au with { Array = na };
                }
                case ResizeArray ra:
                {
                    var na = RewriteExpr(ra.Array); var nl = RewriteExpr(ra.Length);
                    return ReferenceEquals(na, ra.Array) && ReferenceEquals(nl, ra.Length) ? ra : ra with { Array = na, Length = nl };
                }
                case NewArray na:
                {
                    var nl = RewriteExpr(na.Length);
                    return ReferenceEquals(nl, na.Length) ? na : na with { Length = nl };
                }
                case New n:
                {
                    var na = CoerceArguments(n.Constructor, RewriteExprs(n.Arguments), paramOffset: 1);
                    return na == n.Arguments ? n : n with { Arguments = na };
                }
                case ClassOf co:
                {
                    var ni = RewriteExpr(co.Instance);
                    return ReferenceEquals(ni, co.Instance) ? co : co with { Instance = ni };
                }
                case NewThrough nt:
                {
                    var nh = RewriteExpr(nt.Handle);
                    var na = CoerceArguments(nt.Constructor, RewriteExprs(nt.Arguments), paramOffset: 1);
                    return ReferenceEquals(nh, nt.Handle) && na == nt.Arguments ? nt : nt with { Handle = nh, Arguments = na };
                }
                case BeginInstance bi:
                {
                    var nh = RewriteExpr(bi.Handle); var nm = bi.Memory is null ? null : RewriteExpr(bi.Memory);
                    return ReferenceEquals(nh, bi.Handle) && ReferenceEquals(nm, bi.Memory) ? bi : bi with { Handle = nh, Memory = nm };
                }
                case ClassHandleCall chc:
                {
                    var na = RewriteExprs(chc.Arguments);
                    return na == chc.Arguments ? chc : chc with { Arguments = na };
                }
                case CopyOf cp:
                {
                    var no = RewriteExpr(cp.Object);
                    return ReferenceEquals(no, cp.Object) ? cp : cp with { Object = no };
                }
                case Call c:
                {
                    var na = CoerceArguments(c.Function, RewriteExprs(c.Arguments), paramOffset: 0);
                    return na == c.Arguments ? c : c with { Arguments = na };
                }
                case VirtualCall vc:
                {
                    var na = RewriteExprs(vc.Arguments);
                    if (shared is not null)
                    {
                        if (shared.DemotedVirtuals.Contains(vc.Function))
                        {
                            changed = true;
                            return new Call(vc.Function, CoerceArguments(vc.Function, na, paramOffset: 0)) { TypeArguments = vc.TypeArguments, Span = vc.Span };
                        }
                        if (!na.IsEmpty && IsExceptionClass(TypeOfExpr(na[0])))
                        {
                            if (vc.Function == shared.RootToString && shared.ValuesToString is { } vts)
                            {
                                changed = true;
                                return new VirtualCall(vts, na) { Span = vc.Span };
                            }
                            if (vc.Function == shared.RootGetHashCode && shared.ValuesGetHashCode is { } vgh)
                            {
                                changed = true;
                                return new VirtualCall(vgh, [new HConvert(na[0], HType.Object)]) { Span = vc.Span };
                            }
                            if (vc.Function == shared.RootEquals && shared.ValuesEquals is { } veq && na.Length == 2)
                            {
                                changed = true;
                                return new VirtualCall(veq, [new HConvert(na[0], HType.Object), new HConvert(na[1], HType.Object)]) { Span = vc.Span };
                            }
                        }
                    }
                    na = CoerceArguments(vc.Function, na, paramOffset: 0);
                    return na == vc.Arguments ? vc : vc with { Arguments = na };
                }
                case ConstrainedCall cc:
                {
                    var na = RewriteExprs(cc.Arguments);
                    return na == cc.Arguments ? cc : cc with { Arguments = na };
                }
                case MakeDelegate md when md.Target is not null:
                {
                    var nt = RewriteExpr(md.Target);
                    return ReferenceEquals(nt, md.Target) ? md : md with { Target = nt };
                }
                case Invoke inv:
                {
                    var nd = RewriteExpr(inv.Delegate);
                    var na = RewriteExprs(inv.Arguments);
                    if (shared is not null && TypeOfExpr(nd) is DelegateType dt)
                    {
                        Expr[]? copy = null;
                        for (int i = 0; i < na.Length && i < dt.Parameters.Length; i++)
                        {
                            if (dt.IsByRef(i)) continue;
                            var coerced = CoerceIfNeeded(na[i], dt.Parameters[i]);
                            if (!ReferenceEquals(coerced, na[i])) { copy ??= [.. na]; copy[i] = coerced; }
                        }
                        if (copy is not null) na = [.. copy];
                    }
                    return ReferenceEquals(nd, inv.Delegate) && na == inv.Arguments ? inv : inv with { Delegate = nd, Arguments = na };
                }
                case CombineDelegates cd:
                {
                    var nl = RewriteExpr(cd.Left); var nr = RewriteExpr(cd.Right);
                    return ReferenceEquals(nl, cd.Left) && ReferenceEquals(nr, cd.Right) ? cd : cd with { Left = nl, Right = nr };
                }
                case RemoveDelegate rd:
                {
                    var ns = RewriteExpr(rd.Source); var nv = RewriteExpr(rd.Value);
                    return ReferenceEquals(ns, rd.Source) && ReferenceEquals(nv, rd.Value) ? rd : rd with { Source = ns, Value = nv };
                }
                case DelegatesEqual de:
                {
                    var nl = RewriteExpr(de.Left); var nr = RewriteExpr(de.Right);
                    return ReferenceEquals(nl, de.Left) && ReferenceEquals(nr, de.Right) ? de : de with { Left = nl, Right = nr };
                }
                case DelegateCode dc:
                {
                    var nd = RewriteExpr(dc.Delegate);
                    return ReferenceEquals(nd, dc.Delegate) ? dc : dc with { Delegate = nd };
                }
                case DelegateTarget dt:
                {
                    var nd = RewriteExpr(dt.Delegate);
                    return ReferenceEquals(nd, dt.Delegate) ? dt : dt with { Delegate = nd };
                }
                case DelegateOf dof:
                {
                    var nc = RewriteExpr(dof.Code); var nt = RewriteExpr(dof.Target);
                    return ReferenceEquals(nc, dof.Code) && ReferenceEquals(nt, dof.Target) ? dof : dof with { Code = nc, Target = nt };
                }
                case Binary b:
                {
                    var nl = RewriteExpr(b.Left); var nr = RewriteExpr(b.Right);
                    return ReferenceEquals(nl, b.Left) && ReferenceEquals(nr, b.Right) ? b : b with { Left = nl, Right = nr };
                }
                case Unary u:
                {
                    var no = RewriteExpr(u.Operand);
                    return ReferenceEquals(no, u.Operand) ? u : u with { Operand = no };
                }
                case HConvert cv:
                {
                    var nv = RewriteExpr(cv.Value);
                    if (shared is not null)
                    {
                        var actual = TypeOfExpr(nv);
                        if (IsRebasedRoot(cv.To) && IsExceptionClass(actual))
                            return ReinterpretToRoot(nv, actual!);
                        if (cv.To is ClassHandleType toH && IsUnrelatedHandlePair(actual, toH))
                        {
                            changed = true;
                            return new HConvert(new HConvert(nv, new PointerType(HType.Void)), toH);
                        }
                    }
                    return ReferenceEquals(nv, cv.Value) ? cv : cv with { Value = nv };
                }
                case IsInstance ii:
                {
                    var nv = RewriteExpr(ii.Value);
                    return ReferenceEquals(nv, ii.Value) ? ii : ii with { Value = nv };
                }
                case Conditional cond:
                {
                    var nc = RewriteExpr(cond.Condition);
                    var nt = RewriteExpr(cond.Then);
                    var ne = RewriteExpr(cond.Else);
                    if (shared is not null)
                    {
                        var tt = TypeOfExpr(nt);
                        var et = TypeOfExpr(ne);
                        if (IsRebasedRoot(tt) && IsExceptionClass(et)) ne = ReinterpretToRoot(ne, et!);
                        else if (IsRebasedRoot(et) && IsExceptionClass(tt)) nt = ReinterpretToRoot(nt, tt!);
                        else if (tt is ClassHandleType tth && IsUnrelatedHandlePair(et, tth))
                        {
                            changed = true;
                            ne = new HConvert(new HConvert(ne, new PointerType(HType.Void)), tth);
                        }
                        else if (et is ClassHandleType eth && IsUnrelatedHandlePair(tt, eth))
                        {
                            changed = true;
                            nt = new HConvert(new HConvert(nt, new PointerType(HType.Void)), eth);
                        }
                    }
                    return ReferenceEquals(nc, cond.Condition) && ReferenceEquals(nt, cond.Then) && ReferenceEquals(ne, cond.Else)
                        ? cond : cond with { Condition = nc, Then = nt, Else = ne };
                }
                case Sequence seq:
                {
                    var ns = RewriteStmts(seq.Statements); var nv = RewriteExpr(seq.Value);
                    return ns == seq.Statements && ReferenceEquals(nv, seq.Value) ? seq : seq with { Statements = ns, Value = nv };
                }
                case ThrowExpression te:
                {
                    var ne = RewriteExpr(te.Exception);
                    return ReferenceEquals(ne, te.Exception) ? te : te with { Exception = ne };
                }
                case MakeNullable mn:
                {
                    var nv = RewriteExpr(mn.Value);
                    return ReferenceEquals(nv, mn.Value) ? mn : mn with { Value = nv };
                }
                case HasValue hv:
                {
                    var nn = RewriteExpr(hv.Nullable);
                    return ReferenceEquals(nn, hv.Nullable) ? hv : hv with { Nullable = nn };
                }
                case ValueOf vo:
                {
                    var nn = RewriteExpr(vo.Nullable);
                    return ReferenceEquals(nn, vo.Nullable) ? vo : vo with { Nullable = nn };
                }
                case StringLength sl:
                {
                    var ns = RewriteExpr(sl.String);
                    return ReferenceEquals(ns, sl.String) ? sl : sl with { String = ns };
                }
                case StringChar sc:
                {
                    var ns = RewriteExpr(sc.String); var ni = RewriteExpr(sc.Index);
                    return ReferenceEquals(ns, sc.String) && ReferenceEquals(ni, sc.Index) ? sc : sc with { String = ns, Index = ni };
                }
                case StringOf so:
                {
                    var ns = RewriteExpr(so.Source); var nst = RewriteExpr(so.Start); var nl = RewriteExpr(so.Length);
                    return ReferenceEquals(ns, so.Source) && ReferenceEquals(nst, so.Start) && ReferenceEquals(nl, so.Length)
                        ? so : so with { Source = ns, Start = nst, Length = nl };
                }
                case UniqueString us:
                {
                    var np = RewriteExpr(us.Place); var nl = us.Length is null ? null : RewriteExpr(us.Length);
                    return ReferenceEquals(np, us.Place) && ReferenceEquals(nl, us.Length) ? us : us with { Place = np, Length = nl };
                }
                case Retain rt:
                {
                    var nv = RewriteExpr(rt.Value);
                    return ReferenceEquals(nv, rt.Value) ? rt : rt with { Value = nv };
                }
                case Take tk:
                {
                    var np = RewriteExpr(tk.Place);
                    return ReferenceEquals(np, tk.Place) ? tk : tk with { Place = np };
                }
                case GivenCall gc:
                {
                    var nc = RewriteExpr(gc.Call); var ns = RewriteExpr(gc.Storage);
                    return ReferenceEquals(nc, gc.Call) && ReferenceEquals(ns, gc.Storage) ? gc : gc with { Call = nc, Storage = ns };
                }
                case RegionCall rc:
                {
                    var na = RewriteExprs(rc.Arguments);
                    return na == rc.Arguments ? rc : rc with { Arguments = na };
                }
                case TypeNameOf tno:
                {
                    var ni = RewriteExpr(tno.Instance);
                    return ReferenceEquals(ni, tno.Instance) ? tno : tno with { Instance = ni };
                }
                case ValueHook vh:
                {
                    var np = RewriteExpr(vh.Place); var ns = vh.Source is null ? null : RewriteExpr(vh.Source);
                    return ReferenceEquals(np, vh.Place) && ReferenceEquals(ns, vh.Source) ? vh : vh with { Place = np, Source = ns };
                }
                case Box bx:
                {
                    var nv = RewriteExpr(bx.Value);
                    return ReferenceEquals(nv, bx.Value) ? bx : bx with { Value = nv };
                }
                case Unbox ub:
                {
                    var no = RewriteExpr(ub.Object);
                    return ReferenceEquals(no, ub.Object) ? ub : ub with { Object = no };
                }
                case TypeTest tt:
                {
                    var nv = RewriteExpr(tt.Value);
                    return ReferenceEquals(nv, tt.Value) ? tt : tt with { Value = nv };
                }
                case IdentityHash ih:
                {
                    var ni = RewriteExpr(ih.Instance);
                    return ReferenceEquals(ni, ih.Instance) ? ih : ih with { Instance = ni };
                }
                case BitCast bc:
                {
                    var nv = RewriteExpr(bc.Value);
                    return ReferenceEquals(nv, bc.Value) ? bc : bc with { Value = nv };
                }
                case SquareRoot sr:
                {
                    var nv = RewriteExpr(sr.Value);
                    return ReferenceEquals(nv, sr.Value) ? sr : sr with { Value = nv };
                }
                case FusedMultiplyAdd fma:
                {
                    var nx = RewriteExpr(fma.X); var ny = RewriteExpr(fma.Y); var nz = RewriteExpr(fma.Z);
                    return ReferenceEquals(nx, fma.X) && ReferenceEquals(ny, fma.Y) && ReferenceEquals(nz, fma.Z)
                        ? fma : fma with { X = nx, Y = ny, Z = nz };
                }
                case MultiplyHigh mh:
                {
                    var nl = RewriteExpr(mh.Left); var nr = RewriteExpr(mh.Right);
                    return ReferenceEquals(nl, mh.Left) && ReferenceEquals(nr, mh.Right) ? mh : mh with { Left = nl, Right = nr };
                }
                case LeadingZeroCount lzc:
                {
                    var nv = RewriteExpr(lzc.Value);
                    return ReferenceEquals(nv, lzc.Value) ? lzc : lzc with { Value = nv };
                }
                case MakeVector mv:
                {
                    var ne = RewriteExprs(mv.Elements);
                    return ne == mv.Elements ? mv : mv with { Elements = ne };
                }
                case VectorElement ve:
                {
                    var nv = RewriteExpr(ve.Vector); var ni = RewriteExpr(ve.Index);
                    return ReferenceEquals(nv, ve.Vector) && ReferenceEquals(ni, ve.Index) ? ve : ve with { Vector = nv, Index = ni };
                }
                case AddressOf ao:
                {
                    if (RootsAtUnmergedField(ao.Place))
                    {
                        changed = true;
                        return new Const(null, new PointerType(TypeOfExpr(ao.Place) ?? HType.Void));
                    }
                    var np = RewriteExpr(ao.Place);
                    return ReferenceEquals(np, ao.Place) ? ao : ao with { Place = np };
                }
                case Deref dr:
                {
                    var np = RewriteExpr(dr.Pointer);
                    return ReferenceEquals(np, dr.Pointer) ? dr : dr with { Pointer = np };
                }
                case StackAlloc sa:
                {
                    var nc = RewriteExpr(sa.Count);
                    return ReferenceEquals(nc, sa.Count) ? sa : sa with { Count = nc };
                }
                case Atomic at:
                {
                    var np = at.Place is null ? null : RewriteExpr(at.Place);
                    var nv = at.Value is null ? null : RewriteExpr(at.Value);
                    var nc = at.Comparand is null ? null : RewriteExpr(at.Comparand);
                    return ReferenceEquals(np, at.Place) && ReferenceEquals(nv, at.Value) && ReferenceEquals(nc, at.Comparand)
                        ? at : at with { Place = np, Value = nv, Comparand = nc };
                }
                case ElementTypeCall etc:
                {
                    var na = RewriteExprs(etc.Arguments);
                    return na == etc.Arguments ? etc : etc with { Arguments = na };
                }
                default:
                    return e;
            }
        }

        var newBody = RewriteBlock(f.Body);
        if (!changed && addedLocals.Count == 0) return f;
        return f with { Locals = addedLocals.Count == 0 ? f.Locals : f.Locals.AddRange(addedLocals), Body = newBody };
    }
}
