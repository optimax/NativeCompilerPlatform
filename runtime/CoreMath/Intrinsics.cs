// The platform's operations that the CoreMath library's source calls (Documents/architecture/core-math-library-v1-draft.md, section
// 6): extern methods, which the C# frontend lowers to HNIR operations instead of calls, as it lowers the native core's
// NativeCore.Intrinsics of the same names. Nothing but the library should call them.
namespace CoreMath
{
    static class Intrinsics
    {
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
        /// x * y + z rounded once by the processor's FMA instruction (HNIR FusedMultiplyAdd): only where ProcessorFeatures has
        /// FmaFeature, since baseline x86-64 has no such instruction.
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

        /// <summary>The T at pointer + index Ts (HNIR Deref), read without assuming alignment.</summary>
        public static unsafe extern T ReadElement<T>(void* pointer, int index);

        /// <summary>
        /// The address of a read-only table of a constant string's 16-bit units, little-endian, aligned to 16 bytes: an HNIR global of
        /// constant bytes (Global.Data, ReadOnly) that the frontend names by its content, so that a table used twice is one; the string
        /// itself is never made (Documents/architecture/core-math-library-v1-draft.md, section 5.5). The argument must be a constant.
        /// </summary>
        public static unsafe extern byte* ConstantData(string units);
    }
}
