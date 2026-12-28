// Math.FusedMultiplyAdd and MathF.FusedMultiplyAdd (TO-DO "Native C#: Math's Transcendental Functions"): x * y + z
// rounded once, to nearest with ties to even, as IEEE 754's fusedMultiplyAdd: the CoreMath library's Fused.Fma
// (runtime\CoreMath\Fused.cs), which takes the processor's FMA where it has one and otherwise computes it exactly in integers,
// so that the core's FMA is the one CORE-MATH's functions compute with (Documents/architecture/core-math-library-v1-draft.md,
// section 7). .NET's multiply-add estimate stays here (Fused.Estimate): it is .NET's, not CORE-MATH's.
#nullable enable

namespace NativeCore
{
    static class Fused
    {
        /// <summary>
        /// x * y + z as .NET's MultiplyAddEstimate gives it: rounded once by the processor's FMA where it has one, else the
        /// product rounded and then the sum, as .NET's JIT makes it (TO-DO "Native C#: The Core's Math at Speed", question 1).
        /// In a version for FMA (processor versions) it is one instruction inline.
        /// </summary>
        public static double Estimate(double x, double y, double z) =>
            (Intrinsics.ProcessorFeatures() & Intrinsics.FmaFeature) != 0 ? Intrinsics.FusedMultiplyAdd(x, y, z) : (x * y) + z;

        public static float Estimate(float x, float y, float z) =>
            (Intrinsics.ProcessorFeatures() & Intrinsics.FmaFeature) != 0 ? Intrinsics.FusedMultiplyAdd(x, y, z) : (x * y) + z;
    }

    static partial class StaticMathMembers
    {
        /// <summary>x * y + z rounded once (the processor's FMA where it has one, else in software: CoreMath's Fused.Fma).</summary>
        public static double FusedMultiplyAdd(double x, double y, double z) => CoreMath.Fused.Fma(x, y, z);
    }

    static partial class StaticMathFMembers
    {
        /// <summary>x * y + z rounded once (the processor's FMA where it has one, else in software: CoreMath's Fused.Fma).</summary>
        public static float FusedMultiplyAdd(float x, float y, float z) => CoreMath.Fused.Fma(x, y, z);
    }

    // IFloatingPointIeee754<T>'s FusedMultiplyAdd and INumberBase<T>'s MultiplyAddEstimate of double and float. .NET's
    // estimate is fused on a processor with FMA and not on one without, and so is the core's (Fused.Estimate), its Lerp's
    // too, which .NET computes by the estimate; Half's are float's. .NET 10 declares no estimate on Math or MathF.
    static partial class StaticDoubleMembers
    {
        public static double FusedMultiplyAdd(double left, double right, double addend) => CoreMath.Fused.Fma(left, right, addend);
        public static double MultiplyAddEstimate(double left, double right, double addend) => Fused.Estimate(left, right, addend);
    }

    static partial class StaticSingleMembers
    {
        public static float FusedMultiplyAdd(float left, float right, float addend) => CoreMath.Fused.Fma(left, right, addend);
        public static float MultiplyAddEstimate(float left, float right, float addend) => Fused.Estimate(left, right, addend);
    }
}
