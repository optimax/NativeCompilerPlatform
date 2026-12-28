// A class's fields laid out by the platform's rules (TO-DO-PAS "Native Pascal: Classes Laid Out by the Platform's Rules",
// the user's answers (a) to TO-DO "Native Pascal: Classes Laid Out by dcc64's Rules or the Platform's" and A7 (b) to
// question 7 of "Platform: Object Model Part 1, the Class Side and HNIR's Class Handle": "The platform's truth trumps
// language conventions"). The HNIR class holds its own fields in their declaration order, each a field of its type, with
// no padding and no region of bytes, whatever the class's {$A} or packed says; the platform places them after its
// ancestor's, each at its type's natural alignment, and its hidden COM fields after them (the backend's AllFields), as it
// lays out a C# class. So npas knows no class's offsets or size: the run-time type information takes a field's offset
// from HNIR's FieldOffset, and TObject.InstanceSize reads the class's descriptor (word -16, the bytes the platform
// allocates; Lowerer.ClassReferences.cs). Records, packed records and {$A} stay Delphi's (Lowerer.Records.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>A class's own fields in its HNIR class.</summary>
    sealed class ClassLayout
    {
        /// <summary>The class's own fields, each a field of the HNIR class of its name.</summary>
        public HashSet<FieldSymbol> Own { get; } = [];
        /// <summary>The class's own HNIR fields, in declaration order; known once its fields' types are lowered.</summary>
        public ImmutableArray<Field> Fields { get; set; } = [];
    }

    readonly Dictionary<TypeSymbol, ClassLayout> classLayouts = [];

    /// <summary>
    /// A class's layout, made when first asked for: its own fields are known before their types are lowered, since a
    /// field's type may define a class that descends from this one, which names this one's fields.
    /// </summary>
    ClassLayout ClassLayoutOf(TypeSymbol type, SyntaxNode? at)
    {
        var root = TypeRelations.Root(type);
        if (classLayouts.TryGetValue(root, out var known)) return known;
        var layout = new ClassLayout();
        foreach (var field in root.Fields) layout.Own.Add(field);
        classLayouts[root] = layout;
        // A [Weak] or [Unsafe] reference holds its object, uncounted (Lowerer.WeakReferences.cs); a template class's fields of
        // its type parameters or made of them as its template holds them (Lowerer.ClassTemplates.cs).
        layout.Fields = [.. root.Fields.Select(field => new Field(field.Name,
            IsClassDefinition(root) ? TemplateFieldType(root, field) ?? SlotType(field, field.Type, field.Declaration ?? at)
                : SlotType(field, field.Type, field.Declaration ?? at)))];
        return layout;
    }

    /// <summary>A class's field in an object: the HNIR class's field of its name.</summary>
    Expr ClassFieldOf(Expr instance, TypeSymbol owner, FieldSymbol field, SyntaxNode? at)
    {
        var className = ClassOf(owner, at);
        // A C# class's field: its class's field of its own name in its library's code (Lowerer.CSharp.cs).
        if (IsCSharp(field)) return new FieldRef(instance, className, CSharpName(field) ?? field.Name) { Span = SpanOf(at) };
        if (!ClassLayoutOf(owner, at).Own.Contains(field)) return Refused(at, "this field");
        return new FieldRef(instance, className, field.Name) { Span = SpanOf(at) };
    }

    /// <summary>
    /// A class's field's offset in the object, its class's pointer counted, as Delphi's TRttiField gives it: HNIR's
    /// FieldOffset, which the backend answers from the platform's layout, its ancestors' and hidden COM fields included.
    /// </summary>
    Expr ClassFieldOffset(TypeSymbol owner, FieldSymbol field, SyntaxNode? at) =>
        new H.FieldOffset(ClassTypeOf(owner, at), field.Name) { Span = SpanOf(at) };
}
