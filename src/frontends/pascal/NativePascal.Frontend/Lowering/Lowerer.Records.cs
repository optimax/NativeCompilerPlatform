// Records (TO-DO-PAS "Native Pascal: Records and Managed Records"): a record is an HNIR struct laid out as Delphi lays it
// out (Symbols\TypeLayout.cs gives each field's offset, the record's size and alignment). A field is a field of the
// struct where HNIR's natural layout puts it where Delphi does (its offset a multiple of its alignment, which is not
// above the record's); padding fields keep the offsets between them. The fields that overlap (a variant part's) and those
// HNIR cannot put where Delphi does (a packed record's, one under {$A1} to {$A4}) are a region of bytes, each read and
// written through its address in the region as its own type; a counted field (a string, a dynamic array, an interface, a
// variant, a delegate, a record holding one) is never in a region, as Delphi allows no managed one in a variant part:
// TypeLayout puts one a packed record or {$A} would misalign at the next multiple of 8, and the record's alignment at 8
// (TypeLayout.IsCounted; TO-DO-PAS "Native Pascal: An Interface in a Packed Record's Region"), and one still in a region
// is refused. A field of a procedural type of native code is a code pointer, in a region too (Lowerer.CodePointers.cs). A record is a value: assignment and value parameters copy
// it, a counted field with it (HNIR's lifetime lowering counts a struct's counted fields).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Where a record's field is: a field of the struct, or Offset bytes into a region of bytes (a field of the struct too).</summary>
    readonly record struct FieldPlace(string Field, int? Offset);

    sealed class RecordLayout(StructType type)
    {
        public StructType Type { get; } = type;
        public Dictionary<FieldSymbol, FieldPlace> Places { get; } = [];
    }

    readonly Dictionary<TypeSymbol, RecordLayout?> records = [];
    int anonymousRecords;

    /// <summary>A name not used yet in the module, the name itself where it is free.</summary>
    string AnonymousName(string name)
    {
        var unique = name;
        for (int i = 2; !moduleNames.Add(unique); i++) unique = name + "$" + i;
        return unique;
    }

    /// <summary>A record type's struct.</summary>
    HType RecordType(TypeSymbol type, SyntaxNode? at) => RecordLayoutOf(type, at)?.Type ?? HType.I32;

    /// <summary>A record type's layout, made when first asked for; null where it is refused.</summary>
    RecordLayout? RecordLayoutOf(TypeSymbol type, SyntaxNode? at)
    {
        var root = TypeRelations.Root(type);
        if (records.TryGetValue(root, out var known)) return known;
        // A C# struct: its library's code's, laid out by the platform (Lowerer.CSharp.cs).
        if (CSharpStruct(root, at) is { } csharp) return csharp;
        // A generic record's instance that is its template's struct at its type arguments (Lowerer.RecordTemplates.cs).
        if (RecordTemplateLayout(root, at) is { } templated) return records[root] = templated;
        var alignment = root.Alignment;
        if (root.Size is not { } size)
        {
            Refuse(at, "the type " + TypeRelations.DisplayName(type));
            return records[root] = null;
        }
        // An anonymous record by where it is declared, so that a unit's .nlib and its client name it alike (Lowerer.Libraries.cs).
        var name = root.Name.Length > 0 ? ModuleName(root)
            : root.Declaration?.FirstToken() is { } declared ? AnonymousName((root.Unit?.CodeName ?? "System") + ".record$" + declared.Position)
            : "record$" + ++anonymousRecords;
        var layout = new RecordLayout(new StructType(name));
        // Known before its fields are lowered: a field's pointer type may name the record.
        records[root] = layout;
        // A field of a procedural type of native code: a code pointer (Lowerer.CodePointers.cs).
        var items = AllFields(root).Select(field => (Field: field, Offset: field.Offset ?? 0, Size: field.Type?.Size ?? 0,
                Type: IsCodeField(field) ? CodePointer : SlotType(field, field.Type, field.Declaration ?? at)))
            .ToList();
        // An object type's pointer to its table of virtual methods, its own or its ancestor's, the table's object (Lowerer.Objects.cs).
        if (TypeLayout.TableOf(root) is { Container: TypeSymbol holder } table)
            items.Add((table, table.Offset ?? 0, pointerSize, new ClassType(TableClassOf(holder, at))));
        items = items.OrderBy(item => item.Offset).ToList();
        // The fields that overlap one another are one group, a region of bytes.
        var groups = new List<List<(FieldSymbol Field, int Offset, int Size, HType Type)>>();
        int groupEnd = 0;
        foreach (var item in items)
        {
            if (groups.Count > 0 && item.Offset < groupEnd)
            {
                groups[^1].Add(item);
                groupEnd = Math.Max(groupEnd, item.Offset + item.Size);
            }
            else
            {
                groups.Add([item]);
                groupEnd = item.Offset + item.Size;
            }
        }
        var fields = ImmutableArray.CreateBuilder<Field>();
        int position = 0, pads = 0, regions = 0;
        void PadTo(int offset)
        {
            if (offset > position) fields.Add(new Field("pad$" + ++pads, new FixedBufferType(HType.U8, offset - position)));
            position = Math.Max(position, offset);
        }
        foreach (var group in groups)
        {
            var first = group[0];
            var (naturalSize, naturalAlignment) = Natural(first.Type);
            // A method pointer is its delegate, one reference of 8 bytes, as TypeLayout lays it out (TO-DO-PAS "Native Pascal:
            // SizeOf of a Method Pointer Type Beside Its Value's Bytes"), so it fits as any field of the struct does.
            bool fits = naturalSize == first.Size;
            if (group.Count == 1 && fits && first.Offset % naturalAlignment == 0 && naturalAlignment <= alignment)
            {
                PadTo(first.Offset);
                fields.Add(new Field(first.Field.Name, first.Type));
                layout.Places[first.Field] = new FieldPlace(first.Field.Name, null);
                position = first.Offset + naturalSize;
                continue;
            }
            int start = group.Min(item => item.Offset), end = group.Max(item => item.Offset + item.Size);
            foreach (var item in group)
                if (IsCountedType(item.Type)) Refuse(item.Field.Declaration ?? at, "a managed field that a packed record or a variant part places where HNIR cannot");
            PadTo(start);
            var region = "bytes$" + ++regions;
            fields.Add(new Field(region, new FixedBufferType(HType.U8, Math.Max(1, end - start))));
            foreach (var item in group) layout.Places[item.Field] = new FieldPlace(region, item.Offset - start);
            position = start + Math.Max(1, end - start);
        }
        PadTo(size);
        int structAlignment = !root.IsPacked && root.DeclaredAlignment is > 1 and var declaredAlign ? declaredAlign
            : !root.IsPacked && alignment > 8 ? alignment : 0;
        structs[name] = new StructDef(name, fields.ToImmutable()) { Span = SpanOf(root.Declaration), Alignment = structAlignment };
        // A managed record's struct names its value hooks (Lowerer.ManagedRecords.cs).
        if (IsManaged(root)) ValueHooks(root, layout.Type, at);
        return layout;
    }

    /// <summary>A record's fields: its own, then its variant part's (the tag and each variant's, nested ones too).</summary>
    static IEnumerable<FieldSymbol> AllFields(TypeSymbol record)
    {
        foreach (var field in record.Fields) yield return field;
        if (record.VariantPart is { } part)
            foreach (var field in VariantFields(part)) yield return field;
    }

    static IEnumerable<FieldSymbol> VariantFields(VariantPart part)
    {
        if (part.Tag is { } tag) yield return tag;
        foreach (var variant in part.Variants)
        {
            foreach (var field in variant.Fields) yield return field;
            if (variant.VariantPart is { } inner)
                foreach (var field in VariantFields(inner)) yield return field;
        }
    }

    /// <summary>
    /// Whether a value of a type is counted: a string, an array, a delegate, an object reference, an interface (a COM one
    /// too, and a variant's VRef), a struct with a counted field (TO-DO-PAS "Native Pascal: An Interface in a Packed
    /// Record's Region": an interface in a region was never released); a template's struct by its fields at its type arguments
    /// (Lowerer.RecordTemplates.cs' StructFields).
    /// </summary>
    bool IsCountedType(HType type) => type switch
    {
        StructType s => StructFields(s).Any(field => IsCountedType(field.Type)),
        InterfaceType => true,
        _ => type.IsCounted,
    };

    /// <summary>
    /// An HNIR type's size and alignment as HNIR lays it out natively: a primitive its size, a fixed buffer its elements', a struct
    /// its fields' in order (a template's at its type arguments, StructFields), an interface its reference's (TypeLayout's).
    /// </summary>
    (int Size, int Alignment) Natural(HType type)
    {
        switch (type)
        {
            case PrimitiveType primitive:
                int size = primitive.Kind switch
                {
                    PrimitiveKind.Bool or PrimitiveKind.I8 or PrimitiveKind.U8 => 1,
                    PrimitiveKind.I16 or PrimitiveKind.U16 or PrimitiveKind.Char => 2,
                    PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.F32 => 4,
                    PrimitiveKind.NInt or PrimitiveKind.NUInt => pointerSize,
                    _ => 8,
                };
                return (size, size);
            case FixedBufferType buffer:
                var (elementSize, elementAlignment) = Natural(buffer.Element);
                return (elementSize * buffer.Length, elementAlignment);
            case StructType structType when structs.TryGetValue(structType.Name, out var structDef):
                int offset = 0, alignment = Math.Max(1, structDef.Alignment);
                foreach (var field in StructFields(structType))
                {
                    var (fieldSize, fieldAlignment) = Natural(field.Type);
                    offset = (offset + fieldAlignment - 1) / fieldAlignment * fieldAlignment + fieldSize;
                    alignment = Math.Max(alignment, fieldAlignment);
                }
                return ((offset + alignment - 1) / alignment * alignment, alignment);
            case InterfaceType iface:
                // The platform's reference of an object and its table; a COM interface's, the COM object's pointer (InterfaceOf names it first).
                if (comNames.Contains(iface.Name)) return (pointerSize, pointerSize);
                return (pointerSize * 2, pointerSize);
            default:
                return (pointerSize, pointerSize);
        }
    }

    /// <summary>
    /// A record's field in a place holding the record: the struct's field, or the field's type at its bytes in a region.
    /// A class var is a global.
    /// </summary>
    Expr FieldOf(Expr place, TypeSymbol recordType, FieldSymbol field, SyntaxNode at)
    {
        // A class's field, a field of its HNIR class (Lowerer.ClassLayouts.cs).
        if (ClassOwner(field) is { } fieldClass) return ClassFieldOf(place, fieldClass, field, at);
        if (RecordLayoutOf(recordType, at) is not { } layout) return Refused(at, "this record");
        if (!layout.Places.TryGetValue(field, out var where)) return Refused(at, "this field");
        var fieldRef = new FieldRef(place, layout.Type.Name, where.Field);
        if (where.Offset is not { } offset) return fieldRef;
        // An object type's pointer to its table: the table's object (Lowerer.Objects.cs).
        if (field.Container is TypeSymbol { TableField: { } table } holder && table == field) return InRegion(fieldRef, offset, new ClassType(TableClassOf(holder, at)));
        return InRegion(fieldRef, offset, IsCodeField(field) ? CodePointer : Lower(field.Type, at));
    }

    /// <summary>A value of a type at bytes into a region of bytes, read and written through its address.</summary>
    static Expr InRegion(Expr region, int offset, HType type)
    {
        Expr address = new H.AddressOf(region);
        if (offset != 0) address = new Binary(BinaryOp.Add, address, new Const((long)offset, HType.I64));
        return new Deref(new H.Convert(address, new PointerType(type)));
    }

    /// <summary>
    /// A record expression's place: a place as it is (a pointer's target for P.X), a property a field reads its field, any
    /// other value in a temporary.
    /// </summary>
    Expr RecordPlace(ExpressionSyntax instance, out TypeSymbol? recordType, out ImmutableArray<Stmt> setup)
    {
        setup = [];
        recordType = TypeOf(instance);
        // A template's value of a type parameter of the class constraint: an object of its constraint's class (Lowerer.Templates.cs).
        if (ConstraintClass(recordType) is { } constraint)
        {
            recordType = constraint;
            return ConstrainedObject(instance, constraint);
        }
        // An object: its reference, through which its fields are reached (Lowerer.Classes.cs).
        if (IsClassType(recordType)) return LowerExpression(instance);
        if (recordType is not null && TypeRelations.Root(recordType) is { TypeKind: TypeKind.Pointer, ElementType: { } target })
        {
            // P.X: the record P points to, as P^.X (Delphi's extended syntax).
            recordType = target;
            return new Deref(LowerExpression(instance));
        }
        // A property a field reads is the field a method is called on (C.B.Bump, with C.B do, C.B.P := 1 of a writer method,
        // for N in C.B, C.Arr[2].Bump), as dcc64 37.0 calls it on the field (Lowerer.Places.cs' InParts).
        if (InParts(() => IsPlace(instance))) return InParts(() => Place(instance));
        var value = LowerExpression(instance);
        // A call's result kept in its hidden local until the routine ends: that local (Lowerer.DiscardedResults.cs).
        if (AsKeptResult(value) is var (keeping, local))
        {
            setup = keeping;
            return local;
        }
        var kept = Temporary("record", Lower(recordType, instance));
        setup = [new Assign(new LocalRef(kept), value)];
        return new LocalRef(kept);
    }

    /// <summary>R.X, and X in a method (Self's): the field in the record's place; a class var's global.</summary>
    Expr FieldAccess(ExpressionSyntax name, FieldSymbol field)
    {
        // A generic record's, whose struct is a template, its generic global at the instance's arguments (Lowerer.RecordTemplates.cs).
        if (field.IsClassVar) return ClassVarPlace(field, name);
        if (name is MemberAccessExpressionSyntax member && SymbolOf(member.Expression) is not TypeSymbol)
        {
            var place = RecordPlace(member.Expression, out var recordType, out var setup);
            if (recordType is null) return Refused(name, "this field");
            var access = FieldOf(place, recordType, field, name);
            return setup.IsEmpty ? access : new Sequence(setup, access);
        }
        // Self of an old-style object type, whose ancestor's field this may be: the field of Self's own type (Lowerer.Objects.cs).
        if (SelfPlace(name) is { } self && field.Container is TypeSymbol owner) return FieldOf(self, ObjectSelfType(name) ?? owner, field, name);
        return Refused(name, "fields of classes");
    }

    /// <summary>A method's Self, the record it was called on; null outside a method of a record.</summary>
    Expr? SelfPlace(SyntaxNode at) => SelfRef(at);

    /// <summary>A record typed constant's or initialized variable's fields, each set to its value; a field left out keeps its zero.</summary>
    void InitializeRecord(Expr place, TypeSymbol type, RecordConstantSyntax constant, ImmutableArray<Stmt>.Builder into)
    {
        var root = TypeRelations.Root(type);
        foreach (var item in constant.Fields)
        {
            var field = AllFields(root).FirstOrDefault(f => f.Name.Equals(item.Identifier.ValueText, StringComparison.OrdinalIgnoreCase));
            if (field?.Type is null)
            {
                Refuse(item, "this record constant's field");
                continue;
            }
            var fieldPlace = FieldOf(place, type, field, item);
            // A code field: the routine's code, nil or a pointer (Lowerer.CodePointers.cs).
            if (IsCodeField(field)) into.Add(new Assign(fieldPlace, StoredCode(item.Value, field.Type!)) { Span = SpanOf(item.Value) });
            else Initialize(fieldPlace, field.Type, item.Value, into);
        }
    }
}
