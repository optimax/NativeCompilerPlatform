extern alias dotnet;

// The platform's operations that the core's source calls: extern methods, which the C# frontend lowers to HNIR
// operations (NativeCore.Intrinsic) instead of calls. Nothing but the core should call them.
namespace NativeCore
{
    static class Intrinsics
    {
        /// <summary>A new string of length chars of source from start (HNIR StringOf); a range outside source fails as IndexOutOfRangeException.</summary>
        public static extern string StringOf(char[] source, int start, int length);

        /// <summary>A new string of length chars of source from start (HNIR StringOf).</summary>
        public static extern string StringOf(string source, int start, int length);

        /// <summary>The runtime name of an object's type (HNIR TypeNameOf); the object must not be null.</summary>
        public static extern string TypeNameOf(object value);

        /// <summary>A hash of an object's identity (HNIR IdentityHash), as object's GetHashCode gives it.</summary>
        public static extern int IdentityHash(object value);

        /// <summary>
        /// Runs the program's finalizers that have not begun, in their order (HNIR RunFinalizers; "Across" slice 4,
        /// Documents/architecture/pascal-csharp-across-draft.md, section 6.8): a statement only.
        /// </summary>
        public static extern void RunFinalizers();

        /// <summary>A string of the module's resource sets, by base name and name; null when there is none. The frontend makes its body.</summary>
        public static extern string? ResourceString(string baseName, string name);

        /// <summary>A double's bits as a long (HNIR BitCast).</summary>
        public static extern long BitsOf(double value);

        /// <summary>A float's bits as an int (HNIR BitCast).</summary>
        public static extern int BitsOf(float value);

        /// <summary>The double of a long's bits (HNIR BitCast).</summary>
        public static extern double DoubleOf(long bits);

        /// <summary>The float of an int's bits (HNIR BitCast).</summary>
        public static extern float SingleOf(int bits);

        /// <summary>The square root, correctly rounded (HNIR SquareRoot): NaN for a negative number, -0 for -0.</summary>
        public static extern double SquareRoot(double value);

        public static extern float SquareRoot(float value);

        /// <summary>
        /// x * y + z rounded once by the processor's FMA instruction (HNIR FusedMultiplyAdd; TO-DO "Native C#: The Core's Math at
        /// Speed"): only where ProcessorFeatures has FmaFeature, since baseline x86-64 has no such instruction.
        /// </summary>
        public static extern double FusedMultiplyAdd(double x, double y, double z);

        public static extern float FusedMultiplyAdd(float x, float y, float z);

        /// <summary>The features of the processor running the program that baseline x86-64 lacks (HNIR SystemValue ProcessorFeatures).</summary>
        public static extern long ProcessorFeatures();

        /// <summary>ProcessorFeatures' bit of FMA3 with AVX's registers saved by the system (HNIR ProcessorFeature.Fma).</summary>
        public const long FmaFeature = 1;

        /// <summary>The high 64 bits of the 128-bit product a * b (HNIR MultiplyHigh): one instruction; its low ones are a * b.</summary>
        public static extern ulong MultiplyHigh(ulong a, ulong b);

        /// <summary>The count of value's leading zero bits, 64 for zero (HNIR LeadingZeroCount).</summary>
        public static extern int LeadingZeroCount(ulong value);

        /// <summary>A decimal as the core's DecimalValue, and back: the frontend makes C#'s decimal that struct, so this is the value itself.</summary>
        public static extern DecimalValue Decimal(decimal value);

        public static extern decimal Decimal(DecimalValue value);

        /// <summary>
        /// A span as .NET's span of its name and elements, which natively it is, as .NET's spans are the core's there: the
        /// value itself (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments").
        /// </summary>
        public static extern dotnet::System.Span<T> DotNetSpan<T>(System.Span<T> span);

        public static extern dotnet::System.ReadOnlySpan<T> DotNetReadOnlySpan<T>(System.ReadOnlySpan<T> span);

        /// <summary>
        /// A Guid as .NET's Guid, and back, which natively are one: the value itself (TO-DO "Native C#: CompareInfo's Searches
        /// and Sort Keys", for .NET's SortVersion, whose SortId and constructor take .NET's Guid).
        /// </summary>
        public static extern dotnet::System.Guid DotNetGuid(System.Guid value);

        public static extern System.Guid CoreGuid(dotnet::System.Guid value);

        /// <summary>Milliseconds since the system started (HNIR SystemValue).</summary>
        public static extern long TickCount();

        /// <summary>The length of an array of any element type, held as an object (HNIR ArrayLength): System.Array's.</summary>
        public static extern int LengthOf(object array);

        /// <summary>
        /// The runtime name of the underlying type of the enum of a runtime name (System.Int32), or null where it names no
        /// enum: the frontend makes the body from the enums the module may box (TO-DO "M6: Binder: .NET Members III").
        /// </summary>
        public static extern string? EnumUnderlying(string name);

        /// <summary>
        /// The value of an enum's box as long bits, a signed type's sign-extended and an unsigned type's zero-extended, by the
        /// frontend's function of the module's enums that EnumUnderlying knows (TO-DO "Native C#: Convert of an Enum's Box, and
        /// ChangeType to Enum"); 0 for another object.
        /// </summary>
        public static extern long EnumBits(object value);

        /// <summary>
        /// A generic type definition's type parameters' names, its enclosing types' first, joined by commas, by its runtime
        /// name (Box`1); null for another name: the frontend makes the body from the types defined in source (TO-DO "M6: Binder: Type Reflection").
        /// </summary>
        public static extern string? TypeParameterNames(string name);

        /// <summary>
        /// The display name of the assembly that defines a type, by its outermost definition's runtime name, where it is not
        /// what the name implies (System.Private.CoreLib under System, the program's otherwise); "!program" and "!corelib"
        /// give those two. The frontend makes the body (TO-DO "M6: Binder: Type Reflection").
        /// </summary>
        public static extern string? AssemblyOf(string name);

        /// <summary>The executable's path (HNIR SystemValue).</summary>
        public static extern string ModulePath();

        /// <summary>The program's assembly attributes of native classes, made as written: the frontend makes the body.</summary>
        public static extern object[] AssemblyAttributes();

        /// <summary>The processors the program may run on (HNIR SystemValue).</summary>
        public static extern int ProcessorCount();

        /// <summary>The bytes left on the thread's stack (HNIR SystemValue).</summary>
        public static extern long StackAvailable();

        /// <summary>Whether T is a reference or a struct with one in it (HNIR ContainsReferences), a constant once T is known.</summary>
        public static extern bool ContainsReferences<T>();

        /// <summary>
        /// A new T made with its constructor without arguments (HNIR NewOf), as Activator.CreateInstance&lt;T&gt;() makes it, for a T
        /// that C# does not know to have one (TO-DO "M6: Binder: the Platform's Stages"); a class without one fails to build. Of any
        /// T, a struct's default, for Lazy&lt;T&gt;() (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest").
        /// </summary>
        public static extern T Created<T>();

        /// <summary>The bytes a T takes (HNIR SizeOf), a constant once T is known.</summary>
        public static extern int SizeOf<T>();

        /// <summary>The T at pointer + index Ts (HNIR Deref), read without assuming alignment.</summary>
        public static unsafe extern T ReadElement<T>(void* pointer, int index);

        /// <summary>A reference to the T at pointer + index Ts (HNIR Deref, a place; TO-DO "M6: Binder: Span Element References").</summary>
        public static unsafe extern ref T RefElement<T>(void* pointer, int index);

        /// <summary>Stores value at pointer + index Ts (HNIR Deref); the frontend makes the call a store, a statement only.</summary>
        public static unsafe extern void WriteElement<T>(void* pointer, int index, T value);

        /// <summary>The address of text[index] (HNIR AddressOf of StringChar), checked as the char is; only to read through (TO-DO "M6: Binder: Read-Only Span References").</summary>
        public static unsafe extern void* PointerOfChar(string text, int index);

        /// <summary>
        /// The address of a read-only table of a constant string's 16-bit units, little-endian, aligned to 16 bytes: an HNIR global of
        /// constant bytes (Global.Data, ReadOnly) that the frontend names by its content, so that a table used twice is one; the string
        /// itself is never made (Documents/architecture/core-math-library-v1-draft.md, section 5.5). The argument must be a constant.
        /// </summary>
        public static unsafe extern byte* ConstantData(string units);

        /// <summary>The address of array[index] (HNIR AddressOf), checked as the element is.</summary>
        public static unsafe extern void* PointerOf<T>(T[] array, int index);

        // Atomic operations on a place of a 32- or 64-bit integer, a pointer, a float, a double or a reference that is not an
        // interface's (HNIR Atomic; TO-DO "Async and Await"): Add, And and Or of integers only. Each but Read and Write gives
        // the old value; a counted reference that Exchange or CompareExchange gives is the caller's.

        /// <summary>The place's value, read as an acquire.</summary>
        public static extern T AtomicRead<T>(ref readonly T location);

        /// <summary>Stores the value, as a release.</summary>
        public static extern void AtomicWrite<T>(ref T location, T value);

        public static extern T AtomicExchange<T>(ref T location, T value);

        /// <summary>Stores the value where the place holds the comparand.</summary>
        public static extern T AtomicCompareExchange<T>(ref T location, T value, T comparand);

        public static extern T AtomicAdd<T>(ref T location, T value);

        public static extern T AtomicAnd<T>(ref T location, T value);

        public static extern T AtomicOr<T>(ref T location, T value);

        /// <summary>A full fence: no memory access moves across it.</summary>
        public static extern void AtomicFence();

        /// <summary>
        /// Whether the array in a place is not null and nothing else holds it: HNIR's ArrayIsUnique, the place read without
        /// a retain (TO-DO "Platform: An Unshared Array Resized in Place").
        /// </summary>
        public static extern bool ArrayIsUnique<T>(ref T[]? array);

        /// <summary>
        /// The unique array in a place resized in place to a length: HNIR's ResizeArray, the dropped elements ended, the kept
        /// ones moved bitwise, the added ones zeroed. Only on an array ArrayIsUnique says is unique.
        /// </summary>
        public static extern void ResizeArray<T>(ref T[]? array, int length);

        // An array's element type at run time (HNIR ElementTypeCall; TO-DO "Native C#: Array's Forms of System.Array"): a handle, the
        // descriptor of the element type's arrays, whose record of the element type the backend makes for each array type.

        /// <summary>The element type of a one-dimensional array, held as an object, not null (HNIR ElementTypeCall Of).</summary>
        public static unsafe extern void* ElementTypeOf(object array);

        /// <summary>
        /// What an element type is (Kind): 0 a reference type of one word (a class, string, an array, a delegate, object), 1 an
        /// interface, 2 another value type (a struct), 3 a nullable value, 16 plus its HNIR PrimitiveKind a primitive type (Bool,
        /// Char, I8, I16, I32, I64, U8, U16, U32, U64, F32, F64, NInt, NUInt), 48 plus its underlying type's an enum.
        /// </summary>
        public static unsafe extern int ElementKind(void* elementType);

        /// <summary>A new array of the element type, zeroed (NewArray); a negative length fails as OverflowException.</summary>
        public static unsafe extern object NewArrayOf(void* elementType, int length);

        /// <summary>
        /// Whether an object, not null, is of the element type (IsInstance): of the class or one derived from it, of a type that
        /// implements the interface, or a box of the value type itself (a nullable's: of its value's type).
        /// </summary>
        public static unsafe extern bool IsElement(void* elementType, object value);

        /// <summary>Whether a value of one element type converts to another by reference or by boxing, as .NET's CanCastTo (Converts).</summary>
        public static unsafe extern bool ElementConverts(void* from, void* to);

        /// <summary>
        /// The element type of the arrays of a runtime name (System.Int32[]) among those the program makes, or null (Named): the
        /// frontend makes the body, a program function, so that a program linked against the core's DLL asks its own arrays first.
        /// </summary>
        public static unsafe extern void* ArrayTypeNamed(string arrayName);

        // A class's handle, its descriptor's address (HNIR ClassOf, ClassHandleCall; the object model's part 4, Documents/architecture/
        // object-model-v1-draft.md, sections 4.2 and 4.6), as a word: what RuntimeType reads for a class's Type.

        /// <summary>The handle of an object's class, where it is an object of a class (IsInstance of System.Object), or 0: a string, an array, a box.</summary>
        public static extern nint ClassHandleOf(object value);

        /// <summary>The runtime name of a handle's class, its descriptor's (ClassHandleCall Name).</summary>
        public static extern string HandleName(nint handle);

        /// <summary>The handle of a handle's class's base, or 0 for System.Object (ClassHandleCall Parent).</summary>
        public static extern nint HandleParent(nint handle);

        /// <summary>
        /// A new object of a handle's class by its public parameterless constructor, or null where the class is not one the program
        /// knows so (Activator.CreateInstance): the frontend makes the body, a program function, a test of the handle for each class.
        /// </summary>
        public static extern object? CreateInstance(nint handle);

        /// <summary>
        /// What the program's tables say a type of a runtime name is, a generic one's by its definition's name (System.Nullable`1): "struct",
        /// "interface" or "abstract" (a class), or null for another or one the program does not define (TypeKind, a program function, which
        /// in a program linked against the core's DLL asks the core's table where the program's has no answer).
        /// </summary>
        public static extern string? TypeKind(string name);
    }
}
