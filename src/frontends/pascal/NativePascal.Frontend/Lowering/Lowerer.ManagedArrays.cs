// Arrays of managed records (TO-DO-PAS "Platform: Array Elements Finalized by the Frontend"): a dynamic array whose
// element is a managed record (or a record or static array holding one) is HNIR's counted array of the element's struct,
// whose finalizer, $Finalize<S>, one of the value hooks the struct names (Lowerer.ManagedRecords.cs' ValueHooks), ends one
// element as a local's end does (its Finalize, then its fields' from the last); the platform calls it on each element, in
// order, when it destroys the array, wherever its last reference goes (an assignment, a scope's end, an object's or a
// record's release, SetLength's old array). What adds an element to such an array initializes it (the struct's value
// initializer, $Initialize<S>: Initialize, its fields' first), and what puts a value into one assigns it (its assigner,
// $Assign<S>: Assign, or field by field), never a copy of its bits, which both the value's owner and the array would end:
// SetLength, Copy, Concat, Delete and Insert, by their templates' ValueHook, as dcc64 37.0 calls the operators there, an
// element taken from another array assigned into a new one without being initialized (Lowerer.Arrays.cs), and a list's
// [A, B] given to a dynamic array or to an open array parameter ($NewArray<T>, then each element assigned its value).
// SetLength moves the elements of an array that nothing else holds, as Delphi does (HNIR's ArrayIsUnique and
// ResizeArray: no operator for those it keeps, the finalizer of those it drops, Initialize of those it adds), and copies
// those of a shared one: their Assign into the new array, then Initialize of those it adds, the old one left to its other
// holders (TO-DO-PAS "Native Pascal: SetLength Moving Managed Records", "Native Pascal: A Dynamic Array of Managed Records
// Grown, Copied or Joined as dcc64").
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// The managed element types of the program's arrays, by their struct with its type arguments (a generic record's template's
    /// instance's, Lowerer.RecordTemplates.cs), and where each was first lowered.
    /// </summary>
    readonly Dictionary<string, (TypeSymbol Type, SyntaxNode? At)> managedElements = new(StringComparer.Ordinal);

    /// <summary>
    /// An array's managed element type, kept by its struct with its type arguments, whose struct names its finalizer,
    /// $Finalize&lt;T&gt;, with its other value hooks since it was made (Lowerer.ManagedRecords.cs' ValueHooks), a template's its
    /// templates (Lowerer.RecordTemplates.cs' RecordTemplateHooks).
    /// </summary>
    void ManagedElement(TypeSymbol element, HType lowered, SyntaxNode? at)
    {
        if (lowered is StructType structType && structs.ContainsKey(structType.Name)) managedElements.TryAdd(structType.ToString(), (element, at));
    }

    readonly Dictionary<TypeSymbol, bool> releasedInOtherOrder = [];

    /// <summary>
    /// Whether dcc64 37.0 releases a value of a type in another order than the platform, which releases a struct's counted
    /// parts from the first: a record (an old-style object too) with two fields or more whose release runs code
    /// (ReleaseRunsCode), whose fields dcc64 releases from the last (FinalizeParts), or a record or a static array holding
    /// such a record, at any depth.
    /// </summary>
    bool ReleasedInOtherOrder(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (releasedInOtherOrder.TryGetValue(root, out var known)) return known;
        releasedInOtherOrder[root] = false;
        bool result = root.TypeKind switch
        {
            TypeKind.Record => root.Fields.Count(field => field.Type is { } fieldType && ReleaseRunsCode(fieldType)) >= 2
                || root.Fields.Any(field => field.Type is { } fieldType && ReleasedInOtherOrder(fieldType)),
            TypeKind.Array => Shape(root).Element is { } element && ReleasedInOtherOrder(element),
            _ => false,
        };
        return releasedInOtherOrder[root] = result;
    }

    /// <summary>
    /// A type whose values the platform ends where they are no variable's (a dynamic array's or an open array's list's
    /// element, a class's field): a managed record's struct given its finalizer (ManagedElement); a record's or a static
    /// array's whose parts dcc64 37.0 releases in another order (ReleasedInOtherOrder) given a finalizer, $Finalize&lt;T&gt;,
    /// once, which makes its counted parts nil in dcc64's order (FinalizeParts: a record's fields from the last, a static
    /// array's elements from the first), so that the platform's release of them after it finds them nil (TO-DO-PAS "Native
    /// Pascal: A Dynamic Array's Record Elements' Fields Released From the Last").
    /// </summary>
    void FinalizedElement(TypeSymbol? element, HType lowered, SyntaxNode? at)
    {
        if (element is null) return;
        if (IsManaged(element))
        {
            ManagedElement(element, lowered, at);
            return;
        }
        if (!ReleasedInOtherOrder(element) || lowered is not StructType structType || !structs.TryGetValue(structType.Name, out var definition)
            || definition.Finalizer is not null)
            return;
        var name = "$Finalize<" + structType.Name + ">";
        var body = ImmutableArray.CreateBuilder<Stmt>();
        FinalizeParts(new ParamRef("value"), element, (element.Declaration ?? TypeRelations.Root(element).Declaration ?? at)!, body);
        functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("value", structType) { ByRef = true }], HType.Void, [], new H.Block(body.ToImmutable())));
        structs[structType.Name] = definition with { Finalizer = name };
    }

    /// <summary>The managed record type of an array's elements, or null where they are not managed.</summary>
    TypeSymbol? ManagedElementType(HType element) =>
        element is StructType structType && managedElements.TryGetValue(structType.ToString(), out var known) ? known.Type : null;

    /// <summary>
    /// A new array of Count elements: of a managed element, each initialized by its struct's value initializer
    /// ($NewArray&lt;T&gt;, Lowerer.Arrays.cs' NewArrayTemplate); else HNIR's, of zeros.
    /// </summary>
    Expr NewElements(HType element, Expr count) =>
        ManagedElementType(element) is not null || element is TypeParameterType || element is StructType { TypeArguments.IsEmpty: false }
            ? TemplateCall(NewArrayTemplate(), element, [count]) : new NewArray(element, count);

    /// <summary>
    /// A new array of a list's elements, each converted to the element type: of a template's valued parameter/record,
    /// assigned by its value hooks; of a managed record, each element initialized and assigned its value (<see cref="AssignManagedFrom"/>);
    /// else each stored. Made holds the array.
    /// </summary>
    void FillArray(LocalRef made, HType element, TypeSymbol? elementType, IReadOnlyList<ExpressionSyntax> values, ImmutableArray<Stmt>.Builder statements)
    {
        statements.Add(new Assign(made, NewElements(element, Int(values.Count))));
        for (int i = 0; i < values.Count; i++)
        {
            if (ValuedParameter(elementType) is { } valued)
            {
                if (valued is TypeParameterType)
                    statements.Add(new ExprStmt(TemplateCall(SetElementTemplate(), element,
                        [new ArrayElement(made, Int(i)), LowerTo(values[i], elementType)])) { Span = SpanOf(values[i]) });
                else
                    AssignTemplateValue(new ArrayElement(made, Int(i)), values[i], valued, elementType!, values[i], variantCopy: false, statements, itself: false);
            }
            else if (elementType is not null && ManagedElementType(element) is not null)
                AssignManagedFrom(new ArrayElement(made, Int(i)), values[i], elementType, values[i], statements);
            else
                statements.Add(new Assign(new ArrayElement(made, Int(i)), LowerTo(values[i], elementType)));
        }
    }
}
