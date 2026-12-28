// .NET 10's TaskAsyncEnumerableExtensions, ConfiguredCancelableAsyncEnumerable<T> and ConfiguredAsyncDisposable (TO-DO "Native C#:
// using Variables in Lambdas, break in await foreach, and WithCancellation"), as .NET's: WithCancellation gives the token to
// GetAsyncEnumerator, which an async iterator passes to its [EnumeratorCancellation] parameter (the frontend's AsyncIterator);
// ConfigureAwait keeps its flag, which changes nothing natively, where there is no synchronization context; ToBlockingEnumerable
// waits for each MoveNextAsync and the DisposeAsync at the end.
#nullable enable

namespace System.Threading.Tasks
{
    using System.Collections.Generic;
    using System.Runtime.CompilerServices;

    public static class TaskAsyncEnumerableExtensions
    {
        public static ConfiguredAsyncDisposable ConfigureAwait(this IAsyncDisposable source, bool continueOnCapturedContext) =>
            new ConfiguredAsyncDisposable(source, continueOnCapturedContext);

        public static ConfiguredCancelableAsyncEnumerable<T> ConfigureAwait<T>(this IAsyncEnumerable<T> source, bool continueOnCapturedContext) =>
            new ConfiguredCancelableAsyncEnumerable<T>(source, continueOnCapturedContext, default);

        public static ConfiguredCancelableAsyncEnumerable<T> WithCancellation<T>(this IAsyncEnumerable<T> source, CancellationToken cancellationToken) =>
            new ConfiguredCancelableAsyncEnumerable<T>(source, true, cancellationToken);

        /// <summary>.NET's: the sequence's enumerator of the token, each MoveNextAsync waited for, and its DisposeAsync at the end.</summary>
        public static IEnumerable<T> ToBlockingEnumerable<T>(this IAsyncEnumerable<T> source, CancellationToken cancellationToken = default)
        {
            IAsyncEnumerator<T> enumerator = source.GetAsyncEnumerator(cancellationToken);
            try
            {
                while (true)
                {
                    ValueTask<bool> next = enumerator.MoveNextAsync();
                    bool more = next.IsCompleted ? next.Result : next.AsTask().GetAwaiter().GetResult();
                    if (!more) yield break;
                    yield return enumerator.Current;
                }
            }
            finally
            {
                enumerator.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
        }
    }
}

namespace System.Runtime.CompilerServices
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>.NET's: an async sequence with the token its enumerator is made with and the flag its awaits are configured with.</summary>
    public readonly struct ConfiguredCancelableAsyncEnumerable<T>
    {
        readonly IAsyncEnumerable<T> _enumerable;
        readonly CancellationToken _cancellationToken;
        readonly bool _continueOnCapturedContext;

        internal ConfiguredCancelableAsyncEnumerable(IAsyncEnumerable<T> enumerable, bool continueOnCapturedContext, CancellationToken cancellationToken)
        {
            _enumerable = enumerable;
            _continueOnCapturedContext = continueOnCapturedContext;
            _cancellationToken = cancellationToken;
        }

        public ConfiguredCancelableAsyncEnumerable<T> ConfigureAwait(bool continueOnCapturedContext) =>
            new ConfiguredCancelableAsyncEnumerable<T>(_enumerable, continueOnCapturedContext, _cancellationToken);

        public ConfiguredCancelableAsyncEnumerable<T> WithCancellation(CancellationToken cancellationToken) =>
            new ConfiguredCancelableAsyncEnumerable<T>(_enumerable, _continueOnCapturedContext, cancellationToken);

        public Enumerator GetAsyncEnumerator() => new Enumerator(_enumerable.GetAsyncEnumerator(_cancellationToken), _continueOnCapturedContext);

        /// <summary>The sequence's enumerator, its MoveNextAsync and DisposeAsync configured.</summary>
        public readonly struct Enumerator
        {
            readonly IAsyncEnumerator<T> _enumerator;
            readonly bool _continueOnCapturedContext;

            internal Enumerator(IAsyncEnumerator<T> enumerator, bool continueOnCapturedContext)
            {
                _enumerator = enumerator;
                _continueOnCapturedContext = continueOnCapturedContext;
            }

            public ConfiguredValueTaskAwaitable<bool> MoveNextAsync() => _enumerator.MoveNextAsync().ConfigureAwait(_continueOnCapturedContext);

            public T Current => _enumerator.Current;

            public ConfiguredValueTaskAwaitable DisposeAsync() => _enumerator.DisposeAsync().ConfigureAwait(_continueOnCapturedContext);
        }
    }

    /// <summary>.NET's: an IAsyncDisposable whose DisposeAsync's await is configured, which await using takes.</summary>
    public readonly struct ConfiguredAsyncDisposable
    {
        readonly IAsyncDisposable _source;
        readonly bool _continueOnCapturedContext;

        internal ConfiguredAsyncDisposable(IAsyncDisposable source, bool continueOnCapturedContext)
        {
            _source = source;
            _continueOnCapturedContext = continueOnCapturedContext;
        }

        public ConfiguredValueTaskAwaitable DisposeAsync() => _source.DisposeAsync().ConfigureAwait(_continueOnCapturedContext);
    }
}
