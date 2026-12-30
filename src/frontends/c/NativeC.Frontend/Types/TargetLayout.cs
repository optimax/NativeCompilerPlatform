// The target's sizes, alignments and struct layouts, as its own C compiler has them, and the HNIR types values are kept in.
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

public sealed class TargetLayout(TargetDescription target)
{
    public TargetDescription Target { get; } = target;
    public bool IsWindows { get; } = target.Os == TargetOs.Windows;
    public int PointerSize { get; } = target.PointerSize;
    /// <summary>long is 32 bits on Windows and on 32-bit targets.</summary>
    public int LongSize { get; } = target.Os == TargetOs.Windows ? 4 : target.PointerSize;

    public CType SizeType => PointerSize == 4 ? CType.UnsignedInt : IsWindows ? CType.UnsignedLongLong : CType.UnsignedLong;
    public CType DifferenceType => PointerSize == 4 ? CType.Int : IsWindows ? CType.LongLong : CType.Long;
    public CType WideCharacterType => IsWindows ? CType.UnsignedShort : Target.Arch == TargetArch.Arm64 && Target.Os == TargetOs.Linux ? CType.UnsignedInt : CType.Int;

    public long SizeOf(CType type) => type.Kind switch
    {
        CKind.Bool or CKind.Char or CKind.SignedChar or CKind.UnsignedChar => 1,
        CKind.Short or CKind.UnsignedShort => 2,
        CKind.Int or CKind.UnsignedInt or CKind.Float or CKind.Enum => 4,
        CKind.Long or CKind.UnsignedLong => LongSize,
        CKind.LongLong or CKind.UnsignedLongLong or CKind.Double or CKind.LongDouble => 8,
        CKind.Pointer => PointerSize,
        CKind.Array => (type.Length ?? 0) * SizeOf(type.Element!),
        CKind.Struct => type.Tag!.Size,
        _ => 1,
    };

    public int AlignmentOf(CType type) => type.Kind switch
    {
        CKind.Array => AlignmentOf(type.Element!),
        CKind.Struct => type.Tag!.Alignment,
        _ => (int)SizeOf(type),
    };

    /// <summary>The HNIR type a scalar's value is of: every pointer is a void*, and _Bool a byte of 0 or 1.</summary>
    public HType Scalar(CType type) => type.Kind switch
    {
        CKind.Bool or CKind.UnsignedChar => HType.U8,
        CKind.Char or CKind.SignedChar => HType.I8,
        CKind.Short => HType.I16,
        CKind.UnsignedShort => HType.U16,
        CKind.Int or CKind.Enum => HType.I32,
        CKind.UnsignedInt => HType.U32,
        CKind.Long => LongSize == 4 ? HType.I32 : HType.I64,
        CKind.UnsignedLong => LongSize == 4 ? HType.U32 : HType.U64,
        CKind.LongLong => HType.I64,
        CKind.UnsignedLongLong => HType.U64,
        CKind.Float => HType.F32,
        CKind.Double or CKind.LongDouble => HType.F64,
        CKind.Void => HType.Void,
        _ => new PointerType(HType.Void),
    };

    public static long Aligned(long offset, int alignment) => (offset + alignment - 1) / alignment * alignment;

    /// <summary>A member as it is declared: its type, its bit-field's width, and the alignment _Alignas gives it, 0 for none.</summary>
    public readonly record struct Declared(string? Name, CType Type, int? Width, int Alignment);

    /// <summary>
    /// Lays a struct or a union out. A bit-field goes on in the unit of the one before it where its bits fit: on Windows only where the
    /// two types have one size, elsewhere wherever it does not cross a boundary of its own type's (System V's rule).
    /// </summary>
    public void Lay(StructTag tag, List<Declared> members, int pack, int alignment)
    {
        long bits = 0, end = 0, unitStart = -1;
        int most = 1, unitSize = 0;
        for (int i = 0; i < members.Count; i++)
        {
            var member = members[i];
            long size = SizeOf(member.Type);
            int aligned = AlignmentOf(member.Type);
            if (pack > 0) aligned = Math.Min(aligned, pack);
            aligned = Math.Max(aligned, member.Alignment);
            if (tag.IsUnion) { bits = 0; unitStart = -1; }
            if (member.Width is { } width)
            {
                if (width == 0)
                {
                    // An unnamed field of no width ends the unit. Microsoft's does so only after another bit-field.
                    if (!IsWindows || unitStart >= 0) bits = Aligned(Aligned(bits, 8) / 8, aligned) * 8;
                    if (IsWindows && unitStart >= 0) most = Math.Max(most, aligned);
                    unitStart = -1;
                    continue;
                }
                long at, unit;
                if (IsWindows)
                {
                    if (unitStart < 0 || unitSize != size || bits + width > (unitStart + size) * 8)
                    {
                        long free = unitStart < 0 ? Aligned(bits, 8) / 8 : unitStart + unitSize;
                        unitStart = Aligned(free, aligned);
                        unitSize = (int)size;
                        bits = unitStart * 8;
                    }
                    at = bits;
                    unit = unitStart;
                    end = Math.Max(end, unitStart + size);
                }
                else
                {
                    if (pack == 0 && bits / (size * 8) != (bits + width - 1) / (size * 8)) bits = Aligned(bits, (int)size * 8);
                    at = bits;
                    unit = at / (size * 8) * size;
                    unitStart = unit;
                    end = Math.Max(end, (at + width + 7) / 8);
                }
                bits = at + width;
                if (member.Name is not null || IsWindows) most = Math.Max(most, aligned);
                if (member.Name is not null) tag.Members.Add(new Member(member.Name, member.Type, unit, (int)(at - unit * 8), width));
                continue;
            }
            long offset = IsWindows && unitStart >= 0 ? unitStart + unitSize : Aligned(bits, 8) / 8;
            unitStart = -1;
            offset = Aligned(offset, aligned);
            tag.Members.Add(new Member(member.Name, member.Type, offset));
            bits = (offset + size) * 8;
            end = Math.Max(end, offset + size);
            most = Math.Max(most, aligned);
        }
        tag.Alignment = Math.Max(most, alignment);
        tag.Size = Aligned(end, tag.Alignment);
        tag.IsComplete = true;
    }
}
