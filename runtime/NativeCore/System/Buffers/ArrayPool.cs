// The native core's System.Buffers.ArrayPool<T> (TO-DO "M8: Runtime Services"): arrays of .NET's shared pool's
// lengths (a power of two from 16 up, or the length asked for past the largest bucket), with its checks, which a
// program gives back and the pool drops: without a collector to spare, an array kept for reuse would only stay
// alive. Reuse is not observable but by identity.
#nullable enable
namespace System.Buffers
{
    public abstract class ArrayPool<T>
    {
        static ArrayPool<T>? s_shared;

        protected ArrayPool() { }

        /// <summary>The one shared pool, made when first asked for.</summary>
        public static ArrayPool<T> Shared
        {
            get
            {
                if (s_shared == null) { long outside = NativeCore.Lasting.Begin(); s_shared = new NativeCore.DroppingArrayPool<T>(1024 * 1024 * 1024); NativeCore.Lasting.End(outside); }
                return s_shared;
            }
        }

        public static ArrayPool<T> Create() => new NativeCore.DroppingArrayPool<T>(1024 * 1024);

        public static ArrayPool<T> Create(int maxArrayLength, int maxArraysPerBucket)
        {
            if (maxArrayLength <= 0) throw new ArgumentOutOfRangeException(nameof(maxArrayLength), "Value must be positive.");
            if (maxArraysPerBucket <= 0) throw new ArgumentOutOfRangeException(nameof(maxArraysPerBucket), "Value must be positive.");
            return new NativeCore.DroppingArrayPool<T>(maxArrayLength);
        }

        public abstract T[] Rent(int minimumLength);

        public abstract void Return(T[] array, bool clearArray = false);
    }
}

namespace NativeCore
{
    /// <summary>A pool whose buckets hold arrays of 16, 32, 64 elements and so on up to the largest length, which drops what it is given back.</summary>
    sealed class DroppingArrayPool<T> : System.Buffers.ArrayPool<T>
    {
        readonly int _largest;

        public DroppingArrayPool(int maxArrayLength)
        {
            int largest = 16;
            while (largest < maxArrayLength && largest < 1024 * 1024 * 1024) largest *= 2;
            _largest = largest;
        }

        /// <summary>The bucket's length for a length: the least power of two from 16 up that holds it.</summary>
        static int BucketLength(int length)
        {
            int bucket = 16;
            while (bucket < length) bucket *= 2;
            return bucket;
        }

        public override T[] Rent(int minimumLength)
        {
            if (minimumLength < 0) throw new System.ArgumentOutOfRangeException(nameof(minimumLength), "Non-negative number required.");
            if (minimumLength == 0) return new T[0];
            return new T[minimumLength > _largest ? minimumLength : BucketLength(minimumLength)];
        }

        public override void Return(T[] array, bool clearArray = false)
        {
            if (array == null) throw new System.ArgumentNullException(nameof(array));
            if (array.Length != 0 && array.Length <= _largest && array.Length != BucketLength(array.Length))
                throw new System.ArgumentException("The buffer is not associated with this pool and may not be returned to it.", nameof(array));
            if (clearArray)
                for (int i = 0; i < array.Length; i++) array[i] = default!;
        }
    }
}
