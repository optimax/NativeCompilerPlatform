// System.Array's members that need an array's element type at run time (TO-DO "Native C#: Array's Forms of System.Array", the user's
// answer (a)), by the convention of ArrayMembers.cs, with .NET 10's checks in its order and its messages (measured on the CLR):
// - Copy, ConstrainedCopy and CopyTo between arrays held as System.Array, as .NET's CanAssignArrayType classifies their element types
//   (ElementTypes.AssignType): the same type, integers alike but for their sign (enums as their underlying types) and a reference type
//   to one it converts to are copied as they are; a value type to a reference type it converts to, boxed; a reference type to a value
//   type that converts to it, unboxed, each element of exactly that type; a primitive type to one it widens to, widened; a reference
//   type to one that converts to it, or between an interface and another reference type, cast, each element checked; anything else
//   is .NET's ArrayTypeMismatchException, even of no elements. ConstrainedCopy copies only what is copied as it is. Each element is
//   copied in order, so that those before one a cast refuses stay copied, as .NET's.
// - Clone, a new array of the array's own type (its descriptor) with the same elements.
// - CreateInstance and CreateInstanceFromArrayType of a Type: typeof(X) of any type makes X[] itself (the generic form, which the
//   frontend binds with X); another Type makes an array of the element type whose arrays the program makes, found by the arrays' runtime
//   name (Intrinsics.ArrayTypeNamed), and refuses another with NotSupportedException and the reason, as it does lower bounds that are not 0.
// - Sort and BinarySearch with the non-generic IComparer (Comparer.Default without one), as .NET's SortImpl: keys of references (and items
//   of references, or none) sorted as objects; keys of a primitive type or an enum by Comparer.Default with items of the same, as the
//   generic sort of that type (its NaNs first); others through copies of their elements as objects, written back however the sort ends,
//   as .NET's SorterGenericArray moves them, ArraySort's introspective sort in each case.
// - A rectangular array's object (RectangularArray; TO-DO "Native C#: Rectangular Arrays as Objects"): copied to and from one of the same
//   rank only, its elements as one array's, cloned with its lengths, and made by CreateInstance and CreateInstanceFromArrayType of more
//   than one length.
// These come after the generic forms of ArrayMembers.cs and ArrayStatics.cs (this file's name sorts after theirs), so a T[] argument
// still gets those, as NativeCore.Implementation takes the first form that fits. The element type is the platform's: the record each array
// descriptor points to (HNIR's ElementTypeCall; Documents/architecture/object-abi-v1-draft.md, section 4).
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections;

    /// <summary>An array's element type at run time, by its record (Intrinsics.ElementKind), as .NET's Array.Copy classifies two of them.</summary>
    static unsafe class ElementTypes
    {
        // ElementKind's numbers (HNIR's ElementKinds).
        public const int Reference = 0, Interface = 1, Value = 2, Nullable = 3, Primitive = 16, Enum = 48;
        // HNIR's PrimitiveKind numbers.
        public const int Bool = 0, Char = 1, I8 = 2, I16 = 3, I32 = 4, I64 = 5, U8 = 6, U16 = 7, U32 = 8, U64 = 9, F32 = 10, F64 = 11, NInt = 12, NUInt = 13;
        // How .NET's CanAssignArrayType copies elements of one type to another.
        public const int WrongType = 0, SimpleCopy = 1, BoxEach = 2, UnboxEach = 3, CastEach = 4, Widen = 5;

        const string DownCast = "At least one element in the source array could not be cast down to the destination array type.";

        /// <summary>The primitive type of a primitive or an enum element type (an enum's underlying one), as PrimitiveKind numbers it; -1 for another.</summary>
        public static int PrimitiveOf(int kind) => kind >= Enum ? kind - Enum : kind >= Primitive ? kind - Primitive : -1;

        /// <summary>A primitive type as .NET's arrays alike but for the sign have it: an unsigned integer as the signed one of its size.</summary>
        public static int Normalized(int primitive) => primitive switch { U8 => I8, U16 => I16, U32 => I32, U64 => I64, NUInt => NInt, _ => primitive };

        /// <summary>A primitive type's place in .NET's widening table (ArrayMembers.Widenings): bool, char, sbyte, byte, short, ushort, int, uint, long, ulong, float, double; -1 for nint and nuint.</summary>
        static int Place(int primitive) => primitive switch
        {
            Bool => 0, Char => 1, I8 => 2, U8 => 3, I16 => 4, U16 => 5, I32 => 6, U32 => 7, I64 => 8, U64 => 9, F32 => 10, F64 => 11, _ => -1,
        };

        /// <summary>How .NET's CanAssignArrayType copies elements of one element type to another (the file's comment).</summary>
        public static int AssignType(void* from, void* to)
        {
            if (from == to) return SimpleCopy;
            int source = Intrinsics.ElementKind(from), destination = Intrinsics.ElementKind(to);
            bool fromValue = source >= Value, toValue = destination >= Value;
            if (fromValue && !toValue) return Intrinsics.ElementConverts(from, to) ? BoxEach : WrongType;
            if (!fromValue && toValue) return Intrinsics.ElementConverts(to, from) ? UnboxEach : WrongType;
            if (fromValue)
            {
                int a = PrimitiveOf(source), b = PrimitiveOf(destination);
                if (a < 0 || b < 0) return WrongType;
                if (Normalized(a) == Normalized(b)) return SimpleCopy;
                int p = Place(a), q = Place(b);
                return p >= 0 && q >= 0 && (ArrayMembers.Widenings(p) & (1 << q)) != 0 ? Widen : WrongType;
            }
            if (Intrinsics.ElementConverts(from, to)) return SimpleCopy;
            return Intrinsics.ElementConverts(to, from) || source == Interface || destination == Interface ? CastEach : WrongType;
        }

        /// <summary>length elements, checked before, copied as the assign type copies them (the file's comment); within one array, as if through a copy.</summary>
        public static void Copy(Array source, int sourceIndex, Array destination, int destinationIndex, int length, int assign, void* from, void* to)
        {
            switch (assign)
            {
                case SimpleCopy:
                    Simple(source, sourceIndex, destination, destinationIndex, length, Intrinsics.ElementKind(from), Intrinsics.ElementKind(to));
                    break;
                case BoxEach:
                    Listed(source, sourceIndex, destination, destinationIndex, length);
                    break;
                case UnboxEach:
                    Checked(source, sourceIndex, destination, destinationIndex, length, to, Intrinsics.ElementKind(to) == Nullable ? CastEach : UnboxEach);
                    break;
                case CastEach:
                    Checked(source, sourceIndex, destination, destinationIndex, length, to, CastEach);
                    break;
                default:
                    Widened(source, sourceIndex, destination, destinationIndex, length, PrimitiveOf(Intrinsics.ElementKind(from)), PrimitiveOf(Intrinsics.ElementKind(to)));
                    break;
            }
        }

        /// <summary>
        /// A copy of elements as they are: arrays of class references as arrays of objects, of integers of one size (enums among them) as the
        /// signed ones, of another primitive type as themselves, of another type through their IList.
        /// </summary>
        static void Simple(Array source, int sourceIndex, Array destination, int destinationIndex, int length, int from, int to)
        {
            if (from == Reference && to == Reference)
            {
                StaticArrayMembers.Copied((object?[])source, sourceIndex, (object?[])destination, destinationIndex, length);
                return;
            }
            int primitive = PrimitiveOf(from);
            switch (primitive < 0 ? -1 : Normalized(primitive))
            {
                case Bool: StaticArrayMembers.Copied((bool[])source, sourceIndex, (bool[])destination, destinationIndex, length); break;
                case Char: StaticArrayMembers.Copied((char[])source, sourceIndex, (char[])destination, destinationIndex, length); break;
                case I8: StaticArrayMembers.Copied((sbyte[])source, sourceIndex, (sbyte[])destination, destinationIndex, length); break;
                case I16: StaticArrayMembers.Copied((short[])source, sourceIndex, (short[])destination, destinationIndex, length); break;
                case I32: StaticArrayMembers.Copied((int[])source, sourceIndex, (int[])destination, destinationIndex, length); break;
                case I64: StaticArrayMembers.Copied((long[])source, sourceIndex, (long[])destination, destinationIndex, length); break;
                case F32: StaticArrayMembers.Copied((float[])source, sourceIndex, (float[])destination, destinationIndex, length); break;
                case F64: StaticArrayMembers.Copied((double[])source, sourceIndex, (double[])destination, destinationIndex, length); break;
                case NInt: StaticArrayMembers.Copied((nint[])source, sourceIndex, (nint[])destination, destinationIndex, length); break;
                default: Listed(source, sourceIndex, destination, destinationIndex, length); break;
            }
        }

        /// <summary>Elements copied through the arrays' IList, as objects (a value boxed and unboxed); within one array, as if through a copy.</summary>
        static void Listed(Array source, int sourceIndex, Array destination, int destinationIndex, int length)
        {
            IList from = (IList)source, to = (IList)destination;
            if ((object)source == destination && sourceIndex < destinationIndex)
                for (int i = length - 1; i >= 0; i--) to[destinationIndex + i] = from[sourceIndex + i];
            else
                for (int i = 0; i < length; i++) to[destinationIndex + i] = from[sourceIndex + i];
        }

        /// <summary>
        /// Elements copied through the arrays' IList, each first checked against the destination's element type: unboxed (UnboxEach), not
        /// null and of exactly that type, else .NET's InvalidCastException of no type; cast (CastEach, a nullable's unboxing too), null or of
        /// that type, else .NET's InvalidCastException naming both types.
        /// </summary>
        static void Checked(Array source, int sourceIndex, Array destination, int destinationIndex, int length, void* to, int check)
        {
            IList from = (IList)source, into = (IList)destination;
            for (int i = 0; i < length; i++)
            {
                var value = from[sourceIndex + i];
                if (value == null ? check == UnboxEach : !Intrinsics.IsElement(to, value))
                    throw check == UnboxEach ? new InvalidCastException(DownCast) : CastFailed(value!, destination);
                into[destinationIndex + i] = value;
            }
        }

        /// <summary>.NET's InvalidCastException of an element that an array of another element type cannot hold.</summary>
        static InvalidCastException CastFailed(object value, Array destination)
        {
            var arrays = Intrinsics.TypeNameOf(destination);
            return new InvalidCastException("Unable to cast object of type '" + value.GetType() + "' to type '" + arrays.Substring(0, arrays.Length - 2) + "'.");
        }

        /// <summary>Elements of a primitive type widened to another (both as PrimitiveKind numbers them), each converted as C# converts it.</summary>
        static void Widened(Array source, int sourceIndex, Array destination, int destinationIndex, int length, int from, int to)
        {
            for (int i = 0; i < length; i++)
            {
                long whole = 0;
                ulong unsigned = 0;
                float single = 0;
                // What the element was read as: 0 a whole number, 1 an unsigned long, 2 a float.
                int read = 0;
                switch (from)
                {
                    case Char: whole = ((char[])source)[sourceIndex + i]; break;
                    case I8: whole = ((sbyte[])source)[sourceIndex + i]; break;
                    case U8: whole = ((byte[])source)[sourceIndex + i]; break;
                    case I16: whole = ((short[])source)[sourceIndex + i]; break;
                    case U16: whole = ((ushort[])source)[sourceIndex + i]; break;
                    case I32: whole = ((int[])source)[sourceIndex + i]; break;
                    case U32: whole = ((uint[])source)[sourceIndex + i]; break;
                    case I64: whole = ((long[])source)[sourceIndex + i]; break;
                    case U64: unsigned = ((ulong[])source)[sourceIndex + i]; read = 1; break;
                    default: single = ((float[])source)[sourceIndex + i]; read = 2; break;
                }
                int at = destinationIndex + i;
                switch (to)
                {
                    case Char: ((char[])destination)[at] = (char)whole; break;
                    case I16: ((short[])destination)[at] = (short)whole; break;
                    case U16: ((ushort[])destination)[at] = (ushort)whole; break;
                    case I32: ((int[])destination)[at] = (int)whole; break;
                    case U32: ((uint[])destination)[at] = (uint)whole; break;
                    case I64: ((long[])destination)[at] = whole; break;
                    case U64: ((ulong[])destination)[at] = (ulong)whole; break;
                    case F32: ((float[])destination)[at] = read == 2 ? single : read == 1 ? (float)unsigned : (float)whole; break;
                    default: ((double[])destination)[at] = read == 2 ? single : read == 1 ? (double)unsigned : (double)whole; break;
                }
            }
        }

        /// <summary>
        /// The element type of the arrays of a rank of a type, made by the program (Intrinsics.ArrayTypeNamed): .NET's NotSupportedException for
        /// System.Void and an open type, and the reason for an element type whose arrays the program does not make.
        /// </summary>
        public static void* ArraysOf(Type elementType, int rank)
        {
            var element = (RuntimeType)(object)elementType;
            var name = element.RuntimeName;
            if (name == "System.Void") throw new NotSupportedException("Arrays of System.Void are not supported.");
            if (element.IsGenericParameter) throw new NotSupportedException("Type is not supported.");
            if (element.IsGenericTypeDefinition) throw new NotSupportedException("Cannot create arrays of open type.");
            var arrays = name + "[" + new string(',', rank - 1) + "]";
            var type = Intrinsics.ArrayTypeNamed(arrays);
            if (type == null)
                throw new NotSupportedException("The program makes no " + arrays + ": natively, an array made of a Type is of a type whose arrays the program makes (typeof(X) makes X's).");
            return type;
        }
    }

    /// <summary>A non-generic comparer as IComparer&lt;object?&gt;, for ArraySort's sorts of System.Array; its ToString is the comparer's, which an inconsistent order's message names.</summary>
    /// <summary>
    /// C#'s `is Array`, `as Array`, `(Array)` and the patterns of System.Array, of an object or an interface reference (TO-DO "Native C#:
    /// Arrays' Last Gaps"), which the frontend calls: whether it is an array of any rank, one of one dimension by its type's runtime name
    /// (X[], which no class's or box's name ends with) and one of more by being a rectangular array's object.
    /// </summary>
    static class ArrayObjects
    {
        public static bool IsArray(object? value)
        {
            if (value == null) return false;
            if (value is RectangularArray) return true;
            var name = Intrinsics.TypeNameOf(value);
            return name.Length > 2 && name[name.Length - 1] == ']' && name[name.Length - 2] == '[';
        }

        /// <summary>(Array)value: the object itself, null as null, .NET's InvalidCastException for another.</summary>
        public static object? AsArray(object? value) =>
            value == null || IsArray(value) ? value : throw new InvalidCastException("Unable to cast object of type '" + value.GetType() + "' to type 'System.Array'.");

        /// <summary>value as Array: the object itself, else null.</summary>
        public static object? AsArrayOrNull(object? value) => IsArray(value) ? value : null;
    }

    sealed class ObjectComparer : System.Collections.Generic.IComparer<object?>
    {
        readonly IComparer _comparer;

        public ObjectComparer(IComparer comparer) { _comparer = comparer; }

        public int Compare(object? x, object? y) => _comparer.Compare(x, y);

        public override string ToString() => _comparer.ToString()!;
    }

    static partial class StaticArrayMembers
    {
        const string RankMustMatch = "The specified arrays must have the same number of dimensions.";
        const string SingleDimension = "Only single dimension arrays are supported here.";
        const string NeedRank = "Must provide at least one rank.";
        const string RanksAndBounds = "Number of lengths and lowerBounds must match.";
        const string IndicesRank = "Indices length does not match the array rank.";
        const string MustBeArray = "Must be an array type.";
        const string SingleDimensional = "Only single dimensional arrays are supported for the requested action.";
        const string LowerBoundsZero = "The lower bound of target array must be zero.";
        const string NonZeroBounds = "Arrays whose lower bounds are not 0 are not supported natively.";

        // Copy, ConstrainedCopy and CopyTo between arrays held as System.Array (the file's comment).
        public static void Copy(Array sourceArray, Array destinationArray, int length)
        {
            if (sourceArray == null) throw new ArgumentNullException(nameof(sourceArray));
            if (destinationArray == null) throw new ArgumentNullException(nameof(destinationArray));
            Copy(sourceArray, 0, destinationArray, 0, length);
        }

        public static void Copy(Array sourceArray, Array destinationArray, long length)
        {
            if (length != (int)length) throw new ArgumentOutOfRangeException(nameof(length), HugeArray);
            Copy(sourceArray, destinationArray, (int)length);
        }

        public static void Copy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length) =>
            CopyOf(sourceArray, sourceIndex, destinationArray, destinationIndex, length, false);

        public static void Copy(Array sourceArray, long sourceIndex, Array destinationArray, long destinationIndex, long length)
        {
            if (sourceIndex != (int)sourceIndex) throw new ArgumentOutOfRangeException(nameof(sourceIndex), HugeArray);
            if (destinationIndex != (int)destinationIndex) throw new ArgumentOutOfRangeException(nameof(destinationIndex), HugeArray);
            if (length != (int)length) throw new ArgumentOutOfRangeException(nameof(length), HugeArray);
            Copy(sourceArray, (int)sourceIndex, destinationArray, (int)destinationIndex, (int)length);
        }

        public static void ConstrainedCopy(Array sourceArray, int sourceIndex, Array destinationArray, int destinationIndex, int length) =>
            CopyOf(sourceArray, sourceIndex, destinationArray, destinationIndex, length, true);

        /// <summary>
        /// .NET's CopyImpl: the arrays, their ranks where their types differ, the length, each index and the room after it, then the element
        /// types' assign type, which refuses even no elements; reliably (ConstrainedCopy), only what is copied as it is.
        /// </summary>
        static unsafe void CopyOf(Array? sourceArray, int sourceIndex, Array? destinationArray, int destinationIndex, int length, bool reliable)
        {
            if (sourceArray == null) throw new ArgumentNullException(nameof(sourceArray));
            if (destinationArray == null) throw new ArgumentNullException(nameof(destinationArray));
            if (RectangularArray.RankOf(sourceArray) != RectangularArray.RankOf(destinationArray)) throw new RankException(RankMustMatch);
            sourceArray = RectangularArray.ItemsOf(sourceArray);
            destinationArray = RectangularArray.ItemsOf(destinationArray);
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            if (sourceIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(sourceIndex), sourceIndex, "sourceIndex ('" + sourceIndex.ToString() + "') must be greater than or equal to '0'.");
            if ((uint)(sourceIndex + length) > (uint)sourceArray.Length) throw new ArgumentException(LongerThanSource, nameof(sourceArray));
            if (destinationIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(destinationIndex), destinationIndex, "destinationIndex ('" + destinationIndex.ToString() + "') must be greater than or equal to '0'.");
            if ((uint)(destinationIndex + length) > (uint)destinationArray.Length) throw new ArgumentException(LongerThanDestination, nameof(destinationArray));
            void* from = Intrinsics.ElementTypeOf(sourceArray), to = Intrinsics.ElementTypeOf(destinationArray);
            int assign = ElementTypes.AssignType(from, to);
            if (assign != ElementTypes.SimpleCopy && reliable) throw new ArrayTypeMismatchException(ConstrainedMismatch);
            if (assign == ElementTypes.WrongType) throw new ArrayTypeMismatchException("Source array type cannot be assigned to destination array type.");
            ElementTypes.Copy(sourceArray, sourceIndex, destinationArray, destinationIndex, length, assign, from, to);
        }

        // CreateInstance and CreateInstanceFromArrayType (the file's comment): typeof(X) of any type, which the frontend binds T with, then
        // another Type, by the arrays the program makes.
        public static Array CreateInstance<T>(Type elementType, int length)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            return new T[length];
        }

        public static unsafe Array CreateInstance(Type elementType, int length)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            return (Array)Intrinsics.NewArrayOf(ElementTypes.ArraysOf(elementType, 1), length);
        }

        // A rectangular array's object (RectangularArray), of typeof(X) of any type, then of another Type, by the arrays the program makes.
        public static Array CreateInstance<T>(Type elementType, int length1, int length2)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            ArgumentOutOfRangeException.ThrowIfNegative(length1, nameof(length1));
            ArgumentOutOfRangeException.ThrowIfNegative(length2, nameof(length2));
            return (Array)Array2D<T>.New(length1, length2).Self!;
        }

        public static Array CreateInstance<T>(Type elementType, int length1, int length2, int length3)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            ArgumentOutOfRangeException.ThrowIfNegative(length1, nameof(length1));
            ArgumentOutOfRangeException.ThrowIfNegative(length2, nameof(length2));
            ArgumentOutOfRangeException.ThrowIfNegative(length3, nameof(length3));
            return (Array)ArrayND<T, Rank3>.New(new[] { length1, length2, length3 }).Self!;
        }

        public static unsafe Array CreateInstance(Type elementType, int length1, int length2)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            ArgumentOutOfRangeException.ThrowIfNegative(length1, nameof(length1));
            ArgumentOutOfRangeException.ThrowIfNegative(length2, nameof(length2));
            return (Array)RectangularArray.Made(ElementTypes.ArraysOf(elementType, 1), new[] { length1, length2 });
        }

        public static unsafe Array CreateInstance(Type elementType, int length1, int length2, int length3)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            ArgumentOutOfRangeException.ThrowIfNegative(length1, nameof(length1));
            ArgumentOutOfRangeException.ThrowIfNegative(length2, nameof(length2));
            ArgumentOutOfRangeException.ThrowIfNegative(length3, nameof(length3));
            return (Array)RectangularArray.Made(ElementTypes.ArraysOf(elementType, 1), new[] { length1, length2, length3 });
        }

        public static unsafe Array CreateInstance(Type elementType, params int[] lengths)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            if (lengths == null) throw new ArgumentNullException(nameof(lengths));
            if (lengths.Length == 0) throw new ArgumentException(NeedRank);
            NonNegative(lengths);
            if (lengths.Length == 1) return (Array)Intrinsics.NewArrayOf(ElementTypes.ArraysOf(elementType, 1), lengths[0]);
            return (Array)RectangularArray.Made(ElementTypes.ArraysOf(elementType, 1), lengths);
        }

        public static Array CreateInstance(Type elementType, params long[] lengths)
        {
            if (lengths == null) throw new ArgumentNullException(nameof(lengths));
            if (lengths.Length == 0) throw new ArgumentException(NeedRank);
            var ints = new int[lengths.Length];
            for (int i = 0; i < lengths.Length; i++)
            {
                if (lengths[i] != (int)lengths[i]) throw new ArgumentOutOfRangeException("len", HugeArray);
                ints[i] = (int)lengths[i];
            }
            return CreateInstance(elementType, ints);
        }

        public static Array CreateInstance(Type elementType, int[] lengths, int[] lowerBounds)
        {
            if (elementType == null) throw new ArgumentNullException(nameof(elementType));
            if (lengths == null) throw new ArgumentNullException(nameof(lengths));
            if (lowerBounds == null) throw new ArgumentNullException(nameof(lowerBounds));
            if (lengths.Length != lowerBounds.Length) throw new ArgumentException(RanksAndBounds);
            if (lengths.Length == 0) throw new ArgumentException(NeedRank);
            NonNegative(lengths);
            for (int i = 0; i < lowerBounds.Length; i++)
                if (lowerBounds[i] != 0) throw new NotSupportedException(NonZeroBounds);
            return CreateInstance(elementType, lengths);
        }

        public static unsafe Array CreateInstanceFromArrayType(Type arrayType, int length)
        {
            if (arrayType == null) throw new ArgumentNullException(nameof(arrayType));
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            var type = (RuntimeType)(object)arrayType;
            if (!type.IsArray) throw new ArgumentException(MustBeArray, nameof(arrayType));
            if (type.ArrayRank != 1) throw new ArgumentException(SingleDimensional, nameof(arrayType));
            return (Array)Intrinsics.NewArrayOf(ElementTypes.ArraysOf((Type)(object)type.ElementType!, 1), length);
        }

        public static unsafe Array CreateInstanceFromArrayType(Type arrayType, params int[] lengths)
        {
            if (arrayType == null) throw new ArgumentNullException(nameof(arrayType));
            if (lengths == null) throw new ArgumentNullException(nameof(lengths));
            var type = (RuntimeType)(object)arrayType;
            if (!type.IsArray) throw new ArgumentException(MustBeArray, nameof(arrayType));
            if (type.ArrayRank != lengths.Length) throw new ArgumentException(IndicesRank);
            NonNegative(lengths);
            if (lengths.Length == 1) return (Array)Intrinsics.NewArrayOf(ElementTypes.ArraysOf((Type)(object)type.ElementType!, 1), lengths[0]);
            return (Array)RectangularArray.Made(ElementTypes.ArraysOf((Type)(object)type.ElementType!, 1), lengths);
        }

        public static Array CreateInstanceFromArrayType(Type arrayType, int[] lengths, int[] lowerBounds)
        {
            if (arrayType == null) throw new ArgumentNullException(nameof(arrayType));
            if (lengths == null) throw new ArgumentNullException(nameof(lengths));
            if (lowerBounds == null) throw new ArgumentNullException(nameof(lowerBounds));
            if (lengths.Length != lowerBounds.Length) throw new ArgumentException(RanksAndBounds);
            var type = (RuntimeType)(object)arrayType;
            if (!type.IsArray) throw new ArgumentException(MustBeArray, nameof(arrayType));
            if (type.ArrayRank != lengths.Length) throw new ArgumentException(IndicesRank);
            NonNegative(lengths);
            if (type.ArrayRank == 1 && lowerBounds[0] != 0) throw new ArgumentException(LowerBoundsZero);
            for (int i = 0; i < lowerBounds.Length; i++)
                if (lowerBounds[i] != 0) throw new NotSupportedException(NonZeroBounds);
            return CreateInstanceFromArrayType(arrayType, lengths);
        }

        /// <summary>.NET's check of an array's lengths: each not negative, else ArgumentOutOfRangeException naming its place.</summary>
        static void NonNegative(int[] lengths)
        {
            for (int i = 0; i < lengths.Length; i++)
                if (lengths[i] < 0) throw new ArgumentOutOfRangeException("lengths[" + i.ToString() + "]", NeedNonNegNum);
        }

        // Sort and BinarySearch with the non-generic IComparer (the file's comment).
        public static void Sort(Array array)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            Sort(array, null, 0, array.Length, null);
        }

        public static void Sort(Array keys, Array? items)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            Sort(keys, items, 0, keys.Length, null);
        }

        public static void Sort(Array array, int index, int length) => Sort(array, null, index, length, null);

        public static void Sort(Array keys, Array? items, int index, int length) => Sort(keys, items, index, length, null);

        public static void Sort(Array array, IComparer? comparer)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            Sort(array, null, 0, array.Length, comparer);
        }

        public static void Sort(Array keys, Array? items, IComparer? comparer)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            Sort(keys, items, 0, keys.Length, comparer);
        }

        public static void Sort(Array array, int index, int length, IComparer? comparer) => Sort(array, null, index, length, comparer);

        /// <summary>A range of keys sorted, and the items at their indices with them, as .NET's Sort and SortImpl (the file's comment).</summary>
        public static void Sort(Array keys, Array? items, int index, int length, IComparer? comparer)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            if (keys.Rank != 1 || items != null && items.Rank != 1) throw new RankException(SingleDimension);
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), NeedNonNegNum);
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), NeedNonNegNum);
            if (keys.Length - index < length || items != null && index > items.Length - length) throw new ArgumentException(InvalidOffLen);
            if (length > 1) Sorted(keys, items, index, length, comparer ?? System.Collections.Comparer.Default);
        }

        static void Sorted(Array keys, Array? items, int index, int length, IComparer comparer)
        {
            if (keys is object?[] objectKeys && (items == null || items is object?[]))
            {
                var ordered = new ObjectComparer(comparer);
                try
                {
                    if (items == null) ArraySort.Sort(objectKeys, index, length, ordered);
                    else ArraySort.Sort(objectKeys, (object?[])items, index, length, ordered);
                }
                finally
                {
                    Object.Free(ordered);
                }
                return;
            }
            if ((object)comparer == System.Collections.Comparer.Default && SortedByType(keys, items, index, length)) return;
            // As .NET's SorterGenericArray, which moves the elements as objects: copies of both arrays sorted, then written back, also
            // where the comparer throws, as far as the sort got.
            var keyObjects = Objects(keys);
            var itemObjects = items == null ? null : Objects(items);
            var byComparer = new ObjectComparer(comparer);
            try
            {
                if (itemObjects == null) ArraySort.Sort(keyObjects, index, length, byComparer);
                else ArraySort.Sort(keyObjects, itemObjects, index, length, byComparer);
            }
            finally
            {
                Object.Free(byComparer);
                WrittenBack(keys, keyObjects);
                if (items != null) WrittenBack(items, itemObjects!);
            }
        }

        /// <summary>
        /// Keys of a primitive type or an enum, by Comparer.Default, with items of the same type or none, sorted as the generic sort of
        /// that type does (its NaNs first), as .NET's SortImpl does for them: true; false for others.
        /// </summary>
        static bool SortedByType(Array keys, Array? items, int index, int length)
        {
            int type = SortType(keys);
            if (type < 0 || items != null && SortType(items) != type) return false;
            switch (type)
            {
                case ElementTypes.Bool: SortedAs((bool[])keys, (bool[]?)items, index, length); break;
                case ElementTypes.Char: SortedAs((char[])keys, (char[]?)items, index, length); break;
                case ElementTypes.I8: SortedAs((sbyte[])keys, (sbyte[]?)items, index, length); break;
                case ElementTypes.U8: SortedAs((byte[])keys, (byte[]?)items, index, length); break;
                case ElementTypes.I16: SortedAs((short[])keys, (short[]?)items, index, length); break;
                case ElementTypes.U16: SortedAs((ushort[])keys, (ushort[]?)items, index, length); break;
                case ElementTypes.I32: SortedAs((int[])keys, (int[]?)items, index, length); break;
                case ElementTypes.U32: SortedAs((uint[])keys, (uint[]?)items, index, length); break;
                case ElementTypes.I64: SortedAs((long[])keys, (long[]?)items, index, length); break;
                case ElementTypes.U64: SortedAs((ulong[])keys, (ulong[]?)items, index, length); break;
                case ElementTypes.F32: SortedAs((float[])keys, (float[]?)items, index, length); break;
                default: SortedAs((double[])keys, (double[]?)items, index, length); break;
            }
            return true;
        }

        /// <summary>The primitive type a typed sort sorts an array's elements as (an enum's underlying one), as PrimitiveKind numbers it; -1 for another.</summary>
        static unsafe int SortType(Array array)
        {
            int primitive = ElementTypes.PrimitiveOf(Intrinsics.ElementKind(Intrinsics.ElementTypeOf(array)));
            return primitive is ElementTypes.NInt or ElementTypes.NUInt ? -1 : primitive;
        }

        static void SortedAs<T>(T[] keys, T[]? items, int index, int length)
        {
            if (items == null) ArraySort.Sort(keys, index, length, (System.Collections.Generic.IComparer<T>?)null);
            else ArraySort.Sort(keys, items, index, length, null);
        }

        /// <summary>An array's elements as objects, in a new array of objects.</summary>
        static object?[] Objects(Array array)
        {
            var list = (IList)array;
            var objects = new object?[array.Length];
            for (int i = 0; i < objects.Length; i++) objects[i] = list[i];
            return objects;
        }

        /// <summary>An array's elements set to the objects of a copy Objects made.</summary>
        static void WrittenBack(Array array, object?[] objects)
        {
            var list = (IList)array;
            for (int i = 0; i < objects.Length; i++) list[i] = objects[i];
        }

        public static int BinarySearch(Array array, object? value)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return BinarySearch(array, 0, array.Length, value, null);
        }

        public static int BinarySearch(Array array, int index, int length, object? value) => BinarySearch(array, index, length, value, null);

        public static int BinarySearch(Array array, object? value, IComparer? comparer)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            return BinarySearch(array, 0, array.Length, value, comparer);
        }

        /// <summary>
        /// The index of value in the sorted range, or the complement of the index of the first element greater than it, by the comparer
        /// (Comparer.Default without one); a comparison that throws is .NET's InvalidOperationException around it.
        /// </summary>
        public static int BinarySearch(Array array, int index, int length, object? value, IComparer? comparer)
        {
            if (array == null) throw new ArgumentNullException(nameof(array));
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index), NeedNonNegNum);
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), NeedNonNegNum);
            if (array.Length - index < length) throw new ArgumentException(InvalidOffLen);
            if (array.Rank != 1) throw new RankException(SingleDimension);
            comparer ??= System.Collections.Comparer.Default;
            var list = (IList)array;
            int lo = index, hi = index + length - 1;
            while (lo <= hi)
            {
                int i = lo + ((hi - lo) >> 1);
                int order;
                try
                {
                    order = comparer.Compare(list[i], value);
                }
                catch (Exception e)
                {
                    throw new InvalidOperationException(ComparerFailed, e);
                }
                if (order == 0) return i;
                if (order < 0) lo = i + 1;
                else hi = i - 1;
            }
            return ~lo;
        }
    }

    static partial class ArrayMembers
    {
        const string SingleDimensional = "Only single dimensional arrays are supported for the requested action.";

        /// <summary>Array.CopyTo of an array held as System.Array: Copy's, after .NET's check that the destination has one dimension.</summary>
        public static void CopyTo(this Array array, Array destination, int index)
        {
            var length = array.Length;
            if (destination != null && destination.Rank != 1) throw new ArgumentException(SingleDimensional);
            StaticArrayMembers.Copy(array, 0, destination!, index, length);
        }

        public static void CopyTo(this Array array, Array destination, long index)
        {
            if (index != (int)index) throw new ArgumentOutOfRangeException(nameof(index), HugeArray);
            CopyTo(array, destination, (int)index);
        }

        /// <summary>
        /// A new array of the array's own type (its descriptor's element type) with the same elements (Array.Clone, a shallow copy); of a
        /// rectangular array's object, a new one of the same lengths.
        /// </summary>
        public static unsafe object Clone(this Array array)
        {
            if ((object)array is RectangularArray rectangular) return rectangular.Cloned();
            var length = array.Length;
            void* type = Intrinsics.ElementTypeOf(array);
            var copy = (Array)Intrinsics.NewArrayOf(type, length);
            ElementTypes.Copy(array, 0, copy, 0, length, ElementTypes.SimpleCopy, type, type);
            return copy;
        }
    }
}
