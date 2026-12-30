// Initializers (6.7.9): what each expression of a list initializes is found once (Fill), whoever takes it: the measure of an array
// without a length, a static object's bytes, or an automatic object's statements.
using NativeC.Caesar.Syntax;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    /// <summary>Takes an expression for the part of an object at an offset: a scalar, a bit-field, a struct whole, or an array of characters.</summary>
    delegate void Put(long offset, CType type, Member? bitField, ExpressionSyntax value);

    static ExpressionSyntax Bare(ExpressionSyntax value)
    {
        while (value is ParenthesizedExpressionSyntax p) value = p.Expression;
        return value;
    }

    // Whether an expression is a string that initializes an array of its characters whole (6.7.9, 14 and 15).
    bool IsText(CType type, ExpressionSyntax value)
    {
        if (type.Kind != CKind.Array || Bare(value) is not StringExpressionSyntax text) return false;
        var character = Text(text).Type;
        return character.Kind == CKind.Char ? type.Element!.Kind is CKind.Char or CKind.SignedChar or CKind.UnsignedChar : type.Element!.Kind == character.Kind;
    }

    /// <summary>Gives each part of an object its expression; the result is how many elements an array was given.</summary>
    long Fill(CType type, long offset, Member? bitField, ExpressionSyntax value, Put put)
    {
        if (value is InitializerListSyntax list)
        {
            if (type.IsAggregate && !(list.Elements.Count == 1 && list.Elements[0].Designators.Count == 0 && IsText(type, list.Elements[0].Value)))
            {
                int next = 0;
                return FillParts(type, offset, list, ref next, braced: true, 0, put);
            }
            // { } around a scalar or a string; { } alone is zeros, as C23 has it.
            if (list.Elements.Count > 1) Error(DiagnosticIds.BadInitializer, $"too many initializers for '{type}'", list.Elements[1]);
            if (list.Elements.Count == 0) return 0;
            if (list.Elements[0].Designators.Count > 0) Error(DiagnosticIds.BadInitializer, $"'{type}' has no parts to designate", list.Elements[0]);
            return Fill(type, offset, bitField, list.Elements[0].Value, put);
        }
        if (type.Kind == CKind.Array && !IsText(type, value)) { Error(DiagnosticIds.BadInitializer, $"'{type}' needs braces around its initializers", value); return 1; }
        put(offset, type, bitField, value);
        return type.Kind == CKind.Array ? Text((StringExpressionSyntax)Bare(value)).Units.Count + 1 : 1;
    }

    // Gives the parts of an array or a struct the elements of a list from one on: with braces of its own all of them, without, as
    // many as it takes (6.7.9, 20). The first element's designators from `designator` on are for this object's parts.
    long FillParts(CType type, long offset, InitializerListSyntax list, ref int next, bool braced, int designator, Put put)
    {
        bool isArray = type.Kind == CKind.Array;
        var tag = type.Tag;
        if (!isArray && !tag!.IsComplete) { Error(DiagnosticIds.Incomplete, $"'{type}' is incomplete", list); next = list.Elements.Count; return 0; }
        long count = isArray ? type.Length ?? long.MaxValue : tag!.Members.Count, part = 0, most = 0;
        bool first = true;
        while (next < list.Elements.Count)
        {
            var element = list.Elements[next];
            int from = first ? designator : 0;
            if (element.Designators.Count > from)
            {
                if (!braced && !first) return most;
                if (!first || braced) from = 0;
                var designated = element.Designators[from];
                if (isArray)
                {
                    if (designated is not IndexDesignatorSyntax index) { Error(DiagnosticIds.BadInitializer, $"'{type}' has elements, not members", designated); next++; continue; }
                    if (IntegerConstant(index.Index, "an element's index") is not { } at) { next++; continue; }
                    if (at < 0 || at >= count) { Error(DiagnosticIds.BadInitializer, $"'{type}' has no element {at}", designated); next++; continue; }
                    part = at;
                }
                else
                {
                    if (designated is not MemberDesignatorSyntax member) { Error(DiagnosticIds.BadInitializer, $"'{type}' has members, not elements", designated); next++; continue; }
                    int found = -1;
                    bool inner = false;
                    for (int i = 0; i < tag!.Members.Count && found < 0; i++)
                        if (tag.Members[i].Name == member.Identifier.ValueText) found = i;
                        else if (tag.Members[i] is { Name: null, Type.Tag: { } unnamed } && unnamed.Find(member.Identifier.ValueText) is not null) { found = i; inner = true; }
                    if (found < 0) { Error(DiagnosticIds.Undeclared, $"'{type}' has no member '{member.Identifier.ValueText}'", member); next++; continue; }
                    part = found;
                    if (inner)
                    {
                        // A member of an unnamed member: the same designator is for its parts.
                        FillParts(tag.Members[found].Type, offset + tag.Members[found].Offset, list, ref next, false, from, put);
                        first = false;
                        part = tag.IsUnion ? count : part + 1;
                        continue;
                    }
                }
            }
            else from = -1;
            if (part >= count)
            {
                if (!braced) return most;
                Error(DiagnosticIds.BadInitializer, $"too many initializers for '{type}'", element);
                next = list.Elements.Count;
                return most;
            }
            var (partType, at2, bitField) = isArray ? (type.Element!, offset + part * layout.SizeOf(type.Element!), null)
                : (tag!.Members[(int)part].Type, offset + tag.Members[(int)part].Offset, tag.Members[(int)part].Width is null ? null : tag.Members[(int)part]);
            if (from >= 0 && element.Designators.Count > from + 1)
            {
                if (partType.IsAggregate) FillParts(partType, at2, list, ref next, false, from + 1, put);
                else { Error(DiagnosticIds.BadInitializer, $"'{partType}' has no parts to designate", element.Designators[from + 1]); next++; }
            }
            else if (partType.IsAggregate && element.Value is not InitializerListSyntax && !IsText(partType, element.Value) && !(partType.Kind == CKind.Struct && IsWhole(partType, element.Value)))
                FillParts(partType, at2, list, ref next, false, element.Designators.Count, put);
            else
            {
                Fill(partType, at2, bitField, element.Value, put);
                next++;
            }
            first = false;
            part++;
            most = Math.Max(most, part);
            // A union takes one of its members.
            if (!isArray && tag!.IsUnion) part = count;
        }
        return most;
    }

    // Whether an expression is a struct of a type, which it initializes whole.
    bool IsWhole(CType type, ExpressionSyntax value) => Unevaluated(value) is var operand && operand.Type.Kind == CKind.Struct && (IsWrong(operand) || CType.Compatible(type.Unqualified, operand.Type.Unqualified));

    /// <summary>An array's type with the length its initializer gives it; any other type as it is.</summary>
    CType Measured(CType type, ExpressionSyntax value)
    {
        if (type is not { Kind: CKind.Array, Length: null }) return type;
        long length = Fill(type, 0, null, value, (_, _, _, _) => { });
        if (length > 0) return CType.Array(type.Element!, length);
        Error(DiagnosticIds.BadInitializer, "an array without a length needs an element", value);
        return unknown;
    }

    /// <summary>
    /// A static object's bytes and the addresses in them. Where trying, nothing is reported and the result is whether every
    /// expression is constant.
    /// </summary>
    bool FillStatic(Linked entity, CType type, ExpressionSyntax value, bool trying = false)
    {
        var data = new byte[layout.SizeOf(type)];
        bool constant = true;
        int reported = program.Diagnostics.Count;
        Fill(type, 0, null, value, (offset, part, bitField, expression) =>
        {
            if (trying && !constant) return;
            // A part given twice has its last value.
            long size = layout.SizeOf(part);
            entity.Relocations.RemoveAll(r => r.At >= offset && r.At < offset + size);
            if (part.Kind == CKind.Array)
            {
                var (units, character) = Text((StringExpressionSyntax)Bare(expression));
                int unit = (int)layout.SizeOf(character);
                if (units.Count * unit > size) Error(DiagnosticIds.BadInitializer, $"the string is too long for '{part}'", expression);
                for (long i = 0; i < size; i++) data[offset + i] = i / unit < units.Count ? (byte)(units[(int)(i / unit)] >> (int)(8 * (i % unit))) : (byte)0;
                return;
            }
            var operand = Constantly(expression);
            if (trying && operand.Constant is null) { constant = false; return; }
            operand = Assigned(operand, part, expression, "the initializer");
            if (IsWrong(operand)) return;
            if (operand.Constant is not { } known)
            {
                constant = false;
                Error(DiagnosticIds.NotConstant, "a static object's initializer is constant", expression);
                return;
            }
            if (bitField is not null)
            {
                long mask = bitField.Width == 64 ? -1 : (1L << bitField.Width!.Value) - 1;
                long unit = Constants.Read(data, offset, part, layout).Bits;
                Constants.Write(data, offset, Constant.Of(unit & ~(mask << bitField.Bit) | (known.Bits & mask) << bitField.Bit), part, layout);
            }
            else if (known.Target is not null || part.IsPointer && known.Bits != 0)
            {
                if (!part.IsPointer) { constant = false; if (!trying) Error(DiagnosticIds.NotConstant, "an address as an integer is not a constant here", expression); return; }
                entity.Relocations.Add(new Relocation(offset, known.Target, known.Bits));
            }
            else Constants.Write(data, offset, known, part, layout);
        });
        if (trying) program.Diagnostics.RemoveRange(reported, program.Diagnostics.Count - reported);
        entity.Data = data;
        return constant;
    }

    /// <summary>An automatic object's initialization: zeros, then each part's value, or a copy of a constant image.</summary>
    void FillAutomatic(Operand place, ExpressionSyntax value, SyntaxNode at)
    {
        var type = place.Type;
        place = new Operand { Type = type.Unqualified, Node = place.Node, IsPlace = true };
        if (type.IsScalar || type.Kind == CKind.Struct && value is not InitializerListSyntax)
        {
            Fill(type, 0, null, value, (_, _, _, expression) =>
            {
                var assigned = Assigned(Expression(expression), type, expression, "the initializer");
                if (!IsWrong(assigned)) Store(place, assigned, at, used: false);
            });
            return;
        }
        var storage = StorageOf(type);
        if (layout.SizeOf(type) > 16)
        {
            var image = new Linked("image", "", false);
            if (FillStatic(image, type, value, trying: true) && image.Relocations.Count == 0 && Array.Exists(image.Data!, b => b != 0))
            {
                var constant = program.Internal("image");
                (constant.Type, constant.Data, constant.IsDefined, constant.IsReadOnly) = (type.Unqualified, image.Data, true, true);
                Emit(new Assign(place.Node!, Nodes.At(Constants.Address(constant, 0), storage)), at);
                return;
            }
        }
        Emit(new Assign(place.Node!, new Default(storage)), at);
        Fill(type, 0, null, value, (offset, part, bitField, expression) =>
        {
            if (part.Kind == CKind.Array)
            {
                var text = StringLiteral((StringExpressionSyntax)Bare(expression));
                long size = Math.Min(layout.SizeOf(part), layout.SizeOf(text.Type)), written = layout.SizeOf(text.Type) - layout.SizeOf(text.Type.Element!);
                if (written > layout.SizeOf(part)) Error(DiagnosticIds.BadInitializer, $"the string is too long for '{part}'", expression);
                var copied = program.Block(size, 1);
                Emit(new Assign(Nodes.At(Nodes.Offset(Nodes.AddressOf(place.Node!), offset), copied), Nodes.At(Nodes.AddressOf(text.Node!), copied)), expression);
                return;
            }
            var assigned = Assigned(Expression(expression), part, expression, "the initializer");
            if (!IsWrong(assigned)) Store(Within(place, offset, part.Unqualified, bitField), assigned, expression, used: false);
        });
    }

    // (type){ … } (6.5.2.5): an unnamed object of the block, or a static one outside functions.
    Operand CompoundLiteral(CompoundLiteralSyntax syntax)
    {
        var type = TypeOf(syntax.Type);
        if (!IsWrong(type)) type = Measured(type, syntax.Initializer);
        if (IsWrong(type)) return Wrong;
        if (!type.IsComplete) { Error(DiagnosticIds.Incomplete, $"an object of the incomplete type '{type}'", syntax); return Wrong; }
        if (function is null)
        {
            var entity = program.Internal("literal");
            (entity.Type, entity.IsDefined) = (type, true);
            FillStatic(entity, type, syntax.Initializer);
            return PlaceOf(entity, type);
        }
        var place = new Operand { Type = type, IsPlace = true, Node = NewLocal("$literal", StorageOf(type)) };
        FillAutomatic(place, syntax.Initializer, syntax);
        return place;
    }
}
