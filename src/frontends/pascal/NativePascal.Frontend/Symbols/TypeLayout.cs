// Types' sizes and layouts on Win64 (TO-DO-PAS "Native Pascal: Types and Constant Expressions"), as Delphi 13's SizeOf
// gives them, so that records, arrays and sets laid out by a Delphi program are laid out the same:
//   integers, characters, booleans and reals their own sizes (Extended is Double's 8 bytes on Win64); an enumeration the
//   least of 1, 2 or 4 bytes that holds its values, at least {$Z}'s; a subrange of integers the least of 1, 2, 4 or 8
//   bytes that holds its bounds, of another type its type's size;
//   strings, dynamic arrays, pointers, class references, objects, COM interfaces and anonymous method references 8 bytes;
//   unlike Delphi's (TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's Bytes", by the platform's
//   rule "the platform's truth trumps language conventions"), method pointers (of object) 8 bytes too, the platform's
//   delegate they are, where Delphi's are TMethod's 16, so that SizeOf, a record's fields and System.Generics.Defaults take
//   the bytes the value takes, in a local, an element, a record's field and a class's field alike; a short string its
//   length plus 1;
//   unlike Delphi's (TO-DO-PAS "Native Pascal: The Sizes of Records and Variants Holding Interfaces", the user's answer
//   (a)): any other interface 16 bytes, the platform's reference of an object and its table where Delphi's is one
//   pointer, and Variant 32, its TVarData's VRef such an interface, so that SizeOf and the fields' offsets are where the
//   values are in memory and GetMem, Move and FillChar of SizeOf bytes take all of a value holding one;
//   a set (Max div 8) - (Min div 8) + 1 bytes, its element type's bounds Min and Max (the Language Guide's formula),
//   except that 3 are held in 4 and 5 to 7 in 8, and a subrange of WideChar from #127 or below is laid out over 0..255
//   (SetRange); every set aligned as bytes, whatever its size (TO-DO-PAS "Native Pascal: Sets Aligned as Bytes"), as
//   dcc64 lays them out;
//   a static array its elements' size times their count;
//   a record its fields in order, each at the next offset its alignment allows, the least of its type's alignment and
//   {$A}'s (8 by default, 1 where packed), the variants of its variant part overlaid from one offset, the next that the
//   greatest alignment of their own fields allows (so that Win64's TMessage has WParamLo where WParam is), a nested
//   variant part's fields not among them, each nested part aligned so where it starts, as dcc64 37.0 lays them out; its
//   alignment the greatest of its fields' and its variants' own fields', a variant part's tag and a nested variant part's
//   fields not among them, and its size rounded up to it (TO-DO-PAS "Native Pascal: A Variant Part Laid Out as
//   Delphi's"); Delphi 13's end align N makes a record's alignment N, above or below its fields', its size rounded up to
//   it, and a packed record's nothing; a record holding it as a field caps it at {$A} as any type (TO-DO-PAS "Native
//   Pascal: An end align N Record's Field Capped by {$A}");
//   unlike Delphi's (TO-DO-PAS "Native Pascal: An Interface in a Packed Record's Region"): a record's field that the
//   platform counts (IsCounted), which it holds only as a field of its own at a multiple of 8, at the next multiple of 8
//   where packed, {$A1} to {$A4} or end align N would put it elsewhere, the fields after it laid out from there, and a
//   record holding one aligned at 8 at least.
// A class's fields are not laid out here: the platform lays them out, by its own rules, not Delphi's (TO-DO-PAS "Native
// Pascal: Classes Laid Out by the Platform's Rules"; Lowerer.ClassLayouts.cs). A file type is laid out as the System unit's TFileRec,
// which a file variable is (TO-DO-PAS "Native Pascal: Files in Records and Arrays"), not as Delphi's TFileRec or TTextRec; type
// parameters have no size here.
using NativePascal.Aster.Syntax;

namespace NativePascal.Frontend.Symbols;

internal static class TypeLayout
{
    /// <summary>A type's size (null where not known) and alignment, computed once.</summary>
    public static (int? Size, int Alignment) Of(TypeSymbol type)
    {
        if (type.Layout is { } known) return known;
        if (type.LayingOut) return (null, 1);
        type.LayingOut = true;
        var layout = Compute(type);
        type.LayingOut = false;
        type.Layout = layout;
        return layout;
    }

    /// <summary>
    /// Whether an interface is a COM interface (Lowerer.Com.cs), whose reference is the COM object's pointer, as Delphi's:
    /// a GUID, IUnknown or COM interfaces above it, and each of its methods stdcall or safecall. Every other interface is
    /// the platform's counted interface, whose reference is two words.
    /// </summary>
    internal static bool IsComInterface(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 64) return false;
        var root = TypeRelations.Root(type);
        if (root.TypeKind != TypeKind.Interface || IsUnknown(root)) return false;
        if (IsDispinterface(root)) return true;
        return (root.Definition ?? root.Declaration) is TypeDeclarationSyntax { Type: InterfaceTypeSyntax { Guid: not null } }
            && root.BaseType is { } parent && (IsUnknown(TypeRelations.Root(parent)) || IsComInterface(parent, depth + 1))
            && (root.Members?.Symbols ?? []).OfType<RoutineSymbol>().All(method => Declares(method, "stdcall") || Declares(method, "safecall"));
    }

    /// <summary>System's IInterface (IUnknown is its alias), the counted interface the others descend from.</summary>
    static bool IsUnknown(TypeSymbol root) => root.Name == "IInterface" && root.Unit?.Name == "System";

    /// <summary>
    /// Whether an interface is a dispinterface, a COM interface whose reference is an IDispatch's, as Delphi's: the lowering
    /// takes it as System's IDispatch (TO-DO-PAS "Native Pascal: A Dispinterface Assigned to an IUnknown" and "Native Pascal:
    /// A Dispinterface Field Lowered").
    /// </summary>
    internal static bool IsDispinterface(TypeSymbol? type) => type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Interface } root
        && (root.Definition ?? root.Declaration) is TypeDeclarationSyntax { Type: InterfaceTypeSyntax { Keyword.Kind: SyntaxKind.DispInterfaceKeyword } };

    /// <summary>System's IDispatch, which a dispinterface is assigned to as it is to IInterface.</summary>
    internal static bool IsDispatch(TypeSymbol? type) => type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Interface } root
        && root.Name == "IDispatch" && root.Unit?.Name == "System";

    /// <summary>Whether a routine's declaration has a directive (stdcall).</summary>
    internal static bool Declares(RoutineSymbol routine, string directive) => routine.Declaration is RoutineDeclarationSyntax declaration
        && declaration.Directives.Any(d => d.Keyword.Text.Equals(directive, StringComparison.OrdinalIgnoreCase));

    /// <summary>The target pointer size (4 on Win32, 8 on 64-bit) inferred from a type's owning unit or element/base types.</summary>
    internal static int PointerSizeOf(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 16) return 8;
        if (type.Unit is { } unit) return unit.PointerSize;
        if (type.PointerSizeOverride is { } ov) return ov;
        if (type.ElementType is { } element) return PointerSizeOf(element, depth + 1);
        if (type.BaseType is { } baseType) return PointerSizeOf(baseType, depth + 1);
        if (type.Signature?.Unit is { } sigUnit) return sigUnit.PointerSize;
        return 8;
    }

    static (int? Size, int Alignment) Compute(TypeSymbol type)
    {
        int ptr = PointerSizeOf(type);
        switch (type.TypeKind)
        {
            case TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Variant:
                return type.BaseType is { } original ? Of(original) : (null, 1);
            case TypeKind.Enumeration:
            {
                int least = int.TryParse(type.Settings?.Switch('Z'), out var z) && z is 1 or 2 or 4 ? z : 1;
                int size = Math.Max(least, OrdinalSize(type.Low ?? 0, type.High ?? 0, wide: false));
                return (size, size);
            }
            case TypeKind.Subrange:
            {
                if (type.BaseType is { TypeKind: not TypeKind.Integer } host) return Of(host);
                int size = OrdinalSize(type.Low ?? 0, type.High ?? 0, wide: true);
                return (size, size);
            }
            case TypeKind.String:
                if (type.MaxLength is { } length) return (length + 1, 1);
                return type.BaseType is { } distinct ? Of(distinct) : (ptr, ptr);
            case TypeKind.Pointer or TypeKind.ClassReference or TypeKind.Class or TypeKind.DynamicArray:
                return (ptr, ptr);
            case TypeKind.Interface:
                if (IsComInterface(type)) return (ptr, ptr);
                return (ptr * 2, ptr);
            case TypeKind.Procedural:
                return (ptr, ptr);
            case TypeKind.Set:
            {
                if (SetRange(type.ElementType) is not var (min, max) || min < 0 || max > 255) return (null, 1);
                int span = (int)(Math.Floor(max / 8) - Math.Floor(min / 8) + 1);
                // 3 bytes held in 4 and 5 to 7 in 8, as Delphi 13's dcc64 lays them out on Win64 (TO-DO-PAS "Native Pascal:
                // System.UITypes for the VCL": TOpenOptions, 22 elements, is 4 bytes); every set aligned as bytes, so that
                // record A: Byte; S: set of 0..63 end is 9 bytes, S at 1, whatever {$A} says (TO-DO-PAS "Native Pascal: Sets
                // Aligned as Bytes").
                int size = span switch { 3 => 4, 5 or 6 or 7 => 8, _ => span };
                return (size, 1);
            }
            case TypeKind.Array:
            {
                if (type.ElementType is null) return (null, 1);
                var (elementSize, elementAlignment) = Of(type.ElementType);
                if (elementSize is null) return (null, 1);
                decimal count = 1;
                foreach (var index in type.IndexTypes)
                {
                    if (index.Low is not { } low || index.High is not { } high) return (null, 1);
                    count *= high - low + 1;
                }
                decimal size = count * elementSize.Value;
                if (size > int.MaxValue) return (null, 1);
                return ((int)size, type.IsPacked ? 1 : elementAlignment);
            }
            case TypeKind.Record:
                return type.IsObject ? LayOutObject(type) : LayOutRecord(type);
            case TypeKind.File:
                return type.FileRecord is { } fileRecord ? Of(fileRecord) : (null, 1);
            default:
                return (null, 1);
        }
    }

    /// <summary>
    /// The elements a set of the element type is laid out over: the type's bounds, except that a subrange of WideChar from
    /// #127 or below is laid out over AnsiChar's 0..255, as dcc64 37.0 lays it out (set of 'a'..'z' is 32 bytes, 'a' its bit
    /// 97; set of #128..#255 is 16 bytes, and a subrange of AnsiChar keeps its bounds: TO-DO-PAS "Native Pascal:
    /// System.UITypes for the VCL").
    /// </summary>
    public static (decimal Min, decimal Max)? SetRange(TypeSymbol? element)
    {
        if (element?.Low is not { } min || element.High is not { } max) return null;
        if (element.TypeKind == TypeKind.Subrange && min <= 127 && max <= 255 && TypeRelations.Root(element) is { TypeKind: TypeKind.Char } host
            && Of(host).Size == 2)
            return (0, 255);
        return (min, max);
    }

    /// <summary>The least of 1, 2, 4 (or 8, where <paramref name="wide"/>) bytes that hold the values from low to high.</summary>
    public static int OrdinalSize(decimal low, decimal high, bool wide)
    {
        if (low >= 0)
        {
            if (high <= byte.MaxValue) return 1;
            if (high <= ushort.MaxValue) return 2;
            if (high <= uint.MaxValue || !wide) return 4;
            return 8;
        }
        if (low >= sbyte.MinValue && high <= sbyte.MaxValue) return 1;
        if (low >= short.MinValue && high <= short.MaxValue) return 2;
        if (low >= int.MinValue && high <= int.MaxValue || !wide) return 4;
        return 8;
    }

    /// <summary>The alignment fields are capped at: {$A}'s (1, 2, 4, 8 or 16; <c>{$A-}</c> is 1, <c>{$A+}</c> 8), or 1 where packed.</summary>
    static int MaximumAlignment(TypeSymbol type)
    {
        if (type.IsPacked) return 1;
        var setting = type.Settings?.Switch('A');
        return setting switch
        {
            "-" or "1" => 1,
            "2" => 2,
            "4" => 4,
            "16" => 16,
            _ => 8,
        };
    }

    static int AlignUp(int offset, int alignment) => (offset + alignment - 1) / alignment * alignment;

    static (int? Size, int Alignment) LayOutRecord(TypeSymbol record)
    {
        int ptr = PointerSizeOf(record);
        int cap = MaximumAlignment(record);
        int offset = 0, alignment = 1;
        if (!LayOutFields(record.Fields, cap, ptr, ref offset, ref alignment, alignCounted: true)) return (null, 1);
        // A generic record's instance's variant part as dcc64 37.0 lays it out, otherwise than a record's that is not generic.
        if (record.VariantPart is { } part
            && !(record.GenericDefinition is { TypeParameters.Count: > 0 } ? LayOutGenericVariantPart(part, cap, ptr, ref offset, ref alignment) : LayOutVariantPart(part, cap, ptr, ref offset, ref alignment)))
            return (null, 1);
        // Delphi 13's end align N: the record's alignment N, above or below its fields' (record A: Int64 end align 4 is placed
        // at 4 after a Byte), its size a multiple of it, under any {$A}; nothing for a packed record, as dcc64 37.0 lays them
        // out (TO-DO-PAS "Native Pascal: An end align N Record's Field Capped by {$A}").
        if (record.DeclaredAlignment is { } declared && !record.IsPacked) alignment = declared;
        // A field the platform counts at a multiple of pointerSize (or its alignment if greater, e.g. end align 16; LayOutFields):
        // the record aligned so too, so that its size is the platform's struct's, where it is packed too.
        foreach (var field in record.Fields)
            if (field.Type is { } fieldType)
            {
                int need = Math.Max(ptr, Of(fieldType).Alignment);
                if (alignment < need && IsCounted(fieldType)) alignment = need;
            }
        return (AlignUp(offset, alignment), alignment);
    }

    /// <summary>
    /// An old-style object type laid out as dcc64 37.0 lays it out (TO-DO-PAS "Native Pascal: Old-Style object Types"): its
    /// ancestor's fields where the ancestor has them, its own from the ancestor's size on, as a record's are; the pointer to the
    /// table of virtual methods (TableField) after the fields of the first type of its line that declares a virtual method, at
    /// the next offset that pointerSize, at most {$A}'s (1 where packed), allows. Its alignment is the greatest of its fields' and its
    /// ancestor's, the table's pointer not among them, and its size is rounded up to it.
    /// </summary>
    static (int? Size, int Alignment) LayOutObject(TypeSymbol type)
    {
        int ptr = PointerSizeOf(type);
        int cap = MaximumAlignment(type);
        int offset = 0, alignment = 1, inherited = 0;
        var ancestor = type.BaseType is { IsObject: true } parent ? parent : null;
        if (ancestor is not null)
        {
            var (size, ancestorAlignment) = Of(ancestor);
            if (size is null) return (null, 1);
            (offset, alignment, inherited) = (size.Value, ancestorAlignment, ancestor.Fields.Count);
        }
        if (!LayOutFields(type.Fields.GetRange(inherited, type.Fields.Count - inherited), cap, ptr, ref offset, ref alignment, alignCounted: true)) return (null, 1);
        if ((type.Members?.Symbols ?? []).Any(symbol => symbol is RoutineSymbol { IsVirtual: true }) && (ancestor is null || TableOf(ancestor) is null))
        {
            offset = AlignUp(offset, Math.Min(ptr, cap));
            type.TableField = new FieldSymbol("$vmt", null) { Container = type, Offset = offset };
            offset += ptr;
        }
        // A field the platform counts at a multiple of pointerSize (or its alignment if greater), as a record's (LayOutRecord).
        foreach (var field in type.Fields)
            if (field.Type is { } fieldType)
            {
                int need = Math.Max(ptr, Of(fieldType).Alignment);
                if (alignment < need && IsCounted(fieldType)) alignment = need;
            }
        return (AlignUp(offset, alignment), alignment);
    }

    /// <summary>The hidden field of an object type's table of virtual methods (LayOutObject), its own or an ancestor's; null for a type without one.</summary>
    internal static FieldSymbol? TableOf(TypeSymbol type)
    {
        int guard = 0;
        for (TypeSymbol? current = TypeRelations.Root(type); current is { IsObject: true } && guard < 256; current = current.BaseType, guard++)
        {
            Of(current);
            if (current.TableField is { } field) return field;
        }
        return null;
    }

    /// <summary>
    /// Whether the platform counts a value of a type, and so holds it only as a field of its own at a multiple of 8, its
    /// alignment, never in a record's region of bytes (TO-DO-PAS "Native Pascal: An Interface in a Packed Record's Region";
    /// Lowerer.Records.cs): a long string, a dynamic array, an interface (a COM interface too), a variant, a method pointer,
    /// a method reference, a procedural type without a calling convention of native code (one with stdcall, cdecl, pascal
    /// or winapi may be Delphi's code pointer in a record, Lowerer.CodePointers.cs, which is not counted), and a record
    /// holding one in its fields or a static array of one.
    /// </summary>
    internal static bool IsCounted(TypeSymbol? type, int depth = 0)
    {
        if (type is null || depth > 64) return false;
        var root = TypeRelations.Root(type);
        return root.TypeKind switch
        {
            TypeKind.String => root.MaxLength is null,
            TypeKind.Class => root.IsCountedClass,
            TypeKind.DynamicArray or TypeKind.Interface or TypeKind.Variant => true,
            TypeKind.Procedural => root.IsMethodPointer || root.IsReference || !(root.Signature is { Declaration: ProceduralTypeSyntax syntax }
                && syntax.Directives.Any(directive => directive.Keyword.Text.ToLowerInvariant() is "stdcall" or "cdecl" or "pascal" or "winapi")),
            TypeKind.Record => root.Fields.Any(field => IsCounted(field.Type, depth + 1)),
            TypeKind.Array => IsCounted(root.ElementType, depth + 1),
            _ => false,
        };
    }

    /// <summary>
    /// A field's alignment in a record: its type's, at most {$A}'s (1 where packed), a record declared with Delphi 13's end
    /// align N as any type, as dcc64 37.0 lays it out (record A: Byte; B: TA16 end has B at 8 under {$A8}, at 4 under {$A4}).
    /// </summary>
    static int FieldAlignment(int alignment, int cap) => Math.Min(alignment, cap);

    /// <summary>
    /// Fields laid out in order from an offset, each at the next offset its alignment allows (FieldAlignment); a record's own
    /// fields (<paramref name="alignCounted"/>) one the platform counts at the next multiple of 8, where it holds one.
    /// </summary>
    static bool LayOutFields(List<FieldSymbol> fields, int cap, int ptr, ref int offset, ref int alignment, bool alignCounted = false)
    {
        foreach (var field in fields)
        {
            if (field.Type is null) return false;
            var (size, fieldAlignment) = Of(field.Type);
            if (size is null) return false;
            int align = FieldAlignment(fieldAlignment, cap);
            offset = AlignUp(offset, align);
            if (alignCounted)
            {
                int countedAlign = Math.Max(ptr, fieldAlignment);
                if (offset % countedAlign != 0 && IsCounted(field.Type)) offset = AlignUp(offset, countedAlign);
            }
            field.Offset = offset;
            offset += size.Value;
            alignment = Math.Max(alignment, align);
        }
        return true;
    }

    /// <summary>
    /// The greatest alignment of a variant part's variants' own fields, at most {$A}'s: not their nested variant parts',
    /// each of which is aligned so in turn where it starts, as dcc64 37.0 lays records out.
    /// </summary>
    static int VariantAlignment(VariantPart part, int cap)
    {
        int alignment = 1;
        foreach (var variant in part.Variants)
            foreach (var field in variant.Fields)
                if (field.Type is not null) alignment = Math.Max(alignment, FieldAlignment(Of(field.Type).Alignment, cap));
        return alignment;
    }

    /// <summary>
    /// A variant part laid out from <paramref name="offset"/> as dcc64 37.0 lays it out (TO-DO-PAS "Native Pascal: A Variant
    /// Part Laid Out as Delphi's"): the tag where its alignment allows; the variants overlaid from the next offset that the
    /// greatest alignment of their own fields allows (VariantAlignment), each nested variant part laid out so where its
    /// variant's fields end. Only that alignment of the variants' own fields counts in the record's: not the tag's, and
    /// not a nested variant part's tag or fields, so that a record whose Int64 is in a nested variant part may be 17 bytes.
    /// </summary>
    static bool LayOutVariantPart(VariantPart part, int cap, int ptr, ref int offset, ref int alignment)
    {
        int uncounted = 1;
        if (part.Tag is { } tag && !LayOutFields([tag], cap, ptr, ref offset, ref uncounted)) return false;
        int variantAlignment = VariantAlignment(part, cap);
        int start = AlignUp(offset, variantAlignment), end = start;
        foreach (var variant in part.Variants)
        {
            int variantOffset = start;
            if (!LayOutFields(variant.Fields, cap, ptr, ref variantOffset, ref uncounted)) return false;
            if (variant.VariantPart is not null && !LayOutVariantPart(variant.VariantPart, cap, ptr, ref variantOffset, ref uncounted)) return false;
            end = Math.Max(end, variantOffset);
        }
        offset = end;
        alignment = Math.Max(alignment, variantAlignment);
        return true;
    }

    /// <summary>
    /// A generic record's instance's variant part laid out from <paramref name="offset"/> as dcc64 37.0 lays it out, which is not
    /// as it lays out a record that is not generic (LayOutVariantPart; TO-DO-PAS "Native Pascal: Generic Records' Other Kinds and
    /// Their Last Methods as Templates"): from the next offset that 4, at most {$A}'s (1 where packed), allows; the tag there, at
    /// its alignment; each variant's fields from the tag's end, each at the next offset its own alignment allows (not from one
    /// start that the variants' greatest alignment allows), a nested variant part so where its variant's fields end. Every one of
    /// its fields' alignment counts in the record's, the tag's and a nested part's too, not the 4 (TDuo&lt;Byte&gt; of A: T and case
    /// Integer of 0: (B: Byte) is 5 bytes, B at 4; of case Kind: Byte of 0: (I: Int64); 1: (C: AnsiChar), Kind at 4, I at 8, C at 5).
    /// </summary>
    static bool LayOutGenericVariantPart(VariantPart part, int cap, int ptr, ref int offset, ref int alignment)
    {
        int start = AlignUp(offset, Math.Min(4, cap));
        if (part.Tag is { } tag && !LayOutFields([tag], cap, ptr, ref start, ref alignment)) return false;
        int end = start;
        foreach (var variant in part.Variants)
        {
            int variantOffset = start;
            if (!LayOutFields(variant.Fields, cap, ptr, ref variantOffset, ref alignment)) return false;
            if (variant.VariantPart is not null && !LayOutGenericVariantPart(variant.VariantPart, cap, ptr, ref variantOffset, ref alignment)) return false;
            end = Math.Max(end, variantOffset);
        }
        offset = end;
        return true;
    }
}
