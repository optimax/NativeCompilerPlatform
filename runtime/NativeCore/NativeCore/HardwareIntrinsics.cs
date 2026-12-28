// The members of the processors' intrinsic classes that the core implements (NativeCore.Implementation; TO-DO "M6: Binder: .NET Members III"),
// as the vector types are, element by element: SSE2's, which every x64 processor has, are supported; AVX2's (which the
// backend's target does not promise, as Vector256.IsHardwareAccelerated says) and ARM's AdvSimd are not, and a program
// takes their other paths, as .NET's on such a processor would. Their operations still give .NET's results.
#nullable enable

namespace NativeCore
{
    using System.Runtime.Intrinsics;
    static class StaticSse2Members
    {
        public static bool get_IsSupported() => true;

        /// <summary>PMULUDQ: the products of each 64-bit lane's low 32 bits, as 64 bits.</summary>
        public static Vector128<ulong> Multiply(Vector128<uint> left, Vector128<uint> right) =>
            Vector128.Create((ulong)left.GetElement(0) * right.GetElement(0), (ulong)left.GetElement(2) * right.GetElement(2));
    }

    static class StaticAvx2Members
    {
        public static bool get_IsSupported() => false;

        public static Vector256<ulong> Multiply(Vector256<uint> left, Vector256<uint> right) =>
            Vector256.Create((ulong)left.GetElement(0) * right.GetElement(0), (ulong)left.GetElement(2) * right.GetElement(2),
                (ulong)left.GetElement(4) * right.GetElement(4), (ulong)left.GetElement(6) * right.GetElement(6));
    }

    static class StaticAdvSimdMembers
    {
        public static bool get_IsSupported() => false;

        /// <summary>UMULL: the products of the elements, widened.</summary>
        public static Vector128<ulong> MultiplyWideningLower(Vector64<uint> left, Vector64<uint> right) =>
            Vector128.Create((ulong)left.GetElement(0) * right.GetElement(0), (ulong)left.GetElement(1) * right.GetElement(1));
    }
}
