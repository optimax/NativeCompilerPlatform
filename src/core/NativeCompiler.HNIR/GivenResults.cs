// Results with value hooks given by the caller (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9; TO-DO "Platform:
// Results With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)"): the platform's rule of which functions have a given
// result, from the result's type alone, beside the model, so that the verifier, the lowering of given results, the lifetime lowering
// and the backend ask the same function. A struct with value hooks is the one the rule for parameters passed in place calls so
// (InPlaceParameters.HasValueHooks).
using System.Collections.Immutable;

namespace NativeCompiler.Hnir;

/// <summary>
/// The rule of given results (the lifetime draft's section 9.1) over a module's structs: a function whose result type, closed, is a
/// struct with value hooks, or a distinct type over one, and that does not return a reference, has a given result. Its caller gives
/// the storage of the result, begun, and ends it; the function neither begins nor ends it, and writes the result into it. HNIR carries
/// no flag for it: a function, its overrides and their slot, an interface's method and its implementations, a delegate type and its
/// functions agree because their result types are the same. Each struct is decided once.
/// </summary>
public sealed class GivenResults
{
    readonly Dictionary<string, StructDef> _structs = new(StringComparer.Ordinal);
    readonly Dictionary<string, bool> _hooked = new(StringComparer.Ordinal);
    // How deep HasValueHooks has gone: a struct that holds itself, which no module verifies, ends there.
    int _depth;

    /// <summary>The rule over the structs of a module.</summary>
    public GivenResults(Module module) : this(module.Structs) { }

    /// <summary>The rule over the structs given, each by its name.</summary>
    public GivenResults(ImmutableArray<StructDef> structs)
    {
        foreach (var s in structs) _structs.TryAdd(s.Name, s);
    }

    /// <summary>Whether a function's result is given: not a reference, and of a type whose results are given (IsGiven).</summary>
    public bool IsGiven(Function f) => !f.ReturnsByRef && IsGiven(f.Return);

    /// <summary>Whether a delegate type's result is given (IsGiven): a delegate's functions have results of its result type.</summary>
    public bool IsGiven(DelegateType d) => IsGiven(d.Return);

    /// <summary>Whether a result of a type is given: a struct with value hooks (HasValueHooks), or a distinct type over one.</summary>
    public bool IsGiven(HType result) => result switch
    {
        StructType s => HasValueHooks(s),
        DistinctType d => IsGiven(d.Underlying),
        _ => false,
    };

    /// <summary>
    /// Whether a type is a fixed-length array (StructDef.FixedArray), or a distinct type over one: a call whose result is of it is
    /// never given its target itself, its result always going through a temporary of the statement (the lifetime draft's 9.3).
    /// </summary>
    public bool IsFixedArray(HType type) => type switch
    {
        StructType s => _structs.TryGetValue(s.Name, out var definition) && definition.FixedArray,
        DistinctType d => IsFixedArray(d.Underlying),
        _ => false,
    };

    /// <summary>
    /// Whether a struct has value hooks (InPlaceParameters.HasValueHooks), from its definition and its fields at its type arguments;
    /// none for a struct not defined, and none past a depth no valid module reaches. A struct without type arguments is decided once.
    /// </summary>
    public bool HasValueHooks(StructType s)
    {
        var closed = s.TypeArguments.IsEmpty;
        if (closed && _hooked.TryGetValue(s.Name, out var known)) return known;
        if (!_structs.TryGetValue(s.Name, out var definition) || _depth > 32) return false;
        _depth++;
        bool hooked;
        try
        {
            var fields = definition.Fields;
            if (!definition.TypeParameters.IsEmpty)
            {
                var map = Generic.Map(definition.TypeParameters, s.TypeArguments);
                var substituted = new Field[fields.Length];
                for (var i = 0; i < substituted.Length; i++) substituted[i] = fields[i] with { Type = Generic.Substitute(fields[i].Type, map) };
                fields = [.. substituted];
            }
            hooked = InPlaceParameters.HasValueHooks(definition, fields, HasValueHooks);
        }
        finally { _depth--; }
        if (closed) _hooked[s.Name] = hooked;
        return hooked;
    }
}
