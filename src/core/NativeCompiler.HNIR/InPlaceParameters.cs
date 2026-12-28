// Parameters passed in place where their type's values live in memory (Parameter.InPlaceWhereInMemory; TO-DO-PAS "Platform: A const
// Parameter Passed in Place Where Its Type Lives in Memory, Resolved per Instance"; Documents/architecture/generics-v1-draft.md,
// section 12.10, item 9): the platform's rule, from a closed type's layout as the target lays it out and whether a struct has value
// hooks, with no frontend, so that a library's template specializes without its frontend. The same layout values the SizeOf and the
// FieldOffset of a template's condition that the pass folds (the draft's section 12.4). The specialization pass resolves each such parameter by it (Specializer's
// Rewrite) and makes each call's argument for one passed in place a place (Passed). In HNIR, beside the model, so that the verifier
// and a frontend, which references HNIR but not the pass, ask the same function the pass resolves by (TO-DO-PAS "Platform: A
// Delegate Type's const Parameter Passed in Place Where in Memory"; the generics draft's section 12.10, item 10).
using System.Collections.Immutable;

namespace NativeCompiler.Hnir;

public static class InPlaceParameters
{
    /// <summary>
    /// Whether a parameter passed in place where in memory, of a closed type, is passed in place (by reference, the argument's place),
    /// else by value. A struct with value hooks (hasValueHooks: one that names a ValueInitializer, an Assigner or a Finalizer, or holds
    /// a field of such a struct, HasValueHooks), or a distinct type over one, in place at every size but 0 and by value at 0 (ATLAS
    /// DevTools' decision of 2026-11-29; TO-DO-PAS "Native Pascal: A Small or Empty Custom Managed Record Through a Generic Procedural
    /// Type or a Template, as dcc64"), as Delphi passes a const custom managed record; any other type by Windows x64's rule, by which a
    /// value of 1, 2, 4 or 8 bytes that is not a vector goes in a register and any other in memory. A struct's layout is given by its
    /// fields' (structLayout), an interface reference is two words but a COM one's (isCom). Every caller (the specialization pass, the
    /// verifier, a frontend) gives the same predicate, so that a function's parameter and a delegate type's meet as the pass resolves them.
    /// </summary>
    public static bool InPlace(HType closed, Func<StructType, (long Size, long Align)> structLayout, Func<string, bool> isCom,
        Func<StructType, bool> hasValueHooks, int pointerSize = 8)
    {
        if (closed is VectorType) return true;
        var size = Layout(closed, structLayout, isCom, pointerSize).Size;
        return Hooked(closed, hasValueHooks) ? size != 0 : size is not (1 or 2 or 4 or 8);
    }

    /// <summary>
    /// Whether a struct is one with value hooks for the rule (InPlace): its definition names a ValueInitializer, an Assigner or a
    /// Finalizer, or one of its fields (at the struct's type arguments, given) is a struct with value hooks (hasValueHooks, the caller's
    /// predicate, which calls this for a field's struct), a distinct type over one or a fixed buffer of them. The definition decides, as
    /// written before the pass, so that a generic struct's instantiation whose hook the pass drops as empty is one with hooks still.
    /// </summary>
    public static bool HasValueHooks(StructDef definition, ImmutableArray<Field> fields, Func<StructType, bool> hasValueHooks)
    {
        if (definition.ValueInitializer is not null || definition.Assigner is not null || definition.Finalizer is not null) return true;
        foreach (var field in fields)
            if (Held(field.Type, hasValueHooks)) return true;
        return false;
    }

    /// <summary>A struct with value hooks, or a distinct type over one (InPlace).</summary>
    static bool Hooked(HType type, Func<StructType, bool> hasValueHooks) => type switch
    {
        StructType s => hasValueHooks(s),
        DistinctType d => Hooked(d.Underlying, hasValueHooks),
        _ => false,
    };

    /// <summary>A field's type that makes its struct one with value hooks (HasValueHooks): such a struct, or a fixed buffer of them.</summary>
    static bool Held(HType type, Func<StructType, bool> hasValueHooks) =>
        type is FixedBufferType buffer ? Held(buffer.Element, hasValueHooks) : Hooked(type, hasValueHooks);

    /// <summary>
    /// The bytes a value of a closed type takes and its alignment, as the backend's LLVM types lay it out on the target (Windows x64,
    /// natural alignment, plus StructDef.Alignment): a bool a byte; the integers, floats and doubles their sizes; a reference, a pointer,
    /// a class handle and a delegate a word; an interface reference two (object and table), a COM one's one; a vector its bits, aligned to
    /// its size; a fixed buffer its elements; a nullable its value and a flag, as a struct of both; a struct its fields (FieldsLayout)
    /// rounded up to at least StructDef.Alignment.
    /// </summary>
    public static (long Size, long Align) Layout(HType closed, Func<StructType, (long Size, long Align)> structLayout, Func<string, bool> isCom, int pointerSize = 8) => closed switch
    {
        PrimitiveType { Kind: PrimitiveKind.Bool or PrimitiveKind.I8 or PrimitiveKind.U8 } => (1, 1),
        PrimitiveType { Kind: PrimitiveKind.Char or PrimitiveKind.I16 or PrimitiveKind.U16 } => (2, 2),
        PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.F32 } => (4, 4),
        PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.NUInt } => (pointerSize, pointerSize),
        PrimitiveType => (8, 8),
        EnumType e => Layout(e.Underlying, structLayout, isCom, pointerSize),
        DistinctType d => Layout(d.Underlying, structLayout, isCom, pointerSize),
        InterfaceType i => isCom(i.Name) ? (pointerSize, pointerSize) : (2 * pointerSize, pointerSize),
        VectorType v => (v.Bits / 8, v.Bits / 8),
        FixedBufferType f => Repeated(Layout(f.Element, structLayout, isCom, pointerSize), f.Length),
        NullableType n => Fields([Layout(n.Value, structLayout, isCom, pointerSize), (1, 1)]),
        StructType s => structLayout(s),
        // A reference, a pointer, a class handle, a delegate: one word.
        _ => (pointerSize, pointerSize),
    };

    /// <summary>A struct's layout from its fields' types and optional explicit minimum alignment (StructDef.Alignment): each at its alignment in order, the whole rounded up to the largest; none, no bytes.</summary>
    public static (long Size, long Align) FieldsLayout(ImmutableArray<Field> fields, Func<StructType, (long Size, long Align)> structLayout, Func<string, bool> isCom, int alignment = 0, int pointerSize = 8)
    {
        var layouts = new (long Size, long Align)[fields.Length];
        for (var i = 0; i < layouts.Length; i++) layouts[i] = Layout(fields[i].Type, structLayout, isCom, pointerSize);
        return Fields(layouts, alignment);
    }

    /// <summary>
    /// Where the field at index begins among fields of these types, each at its alignment in order, as FieldsLayout lays them out: a
    /// struct's field's offset (Documents/architecture/generics-v1-draft.md, section 12.4's FieldOffset folded), or an object's, the
    /// words before its fields given as fields of their own.
    /// </summary>
    public static long FieldsOffset(IReadOnlyList<HType> fields, int index, Func<StructType, (long Size, long Align)> structLayout, Func<string, bool> isCom, int pointerSize = 8)
    {
        long offset = 0;
        for (var i = 0; i < index; i++)
        {
            var field = Layout(fields[i], structLayout, isCom, pointerSize);
            offset = (offset + field.Align - 1) / field.Align * field.Align + field.Size;
        }
        var align = Layout(fields[index], structLayout, isCom, pointerSize).Align;
        return (offset + align - 1) / align * align;
    }

    static (long Size, long Align) Repeated((long Size, long Align) element, int count) => (element.Size * count, element.Align);

    static (long Size, long Align) Fields((long Size, long Align)[] fields, int minAlignment = 0)
    {
        long size = 0, align = Math.Max(1, minAlignment);
        for (var i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            size = (size + field.Align - 1) / field.Align * field.Align + field.Size;
            align = Math.Max(align, field.Align);
        }
        return ((size + align - 1) / align * align, align);
    }
}
