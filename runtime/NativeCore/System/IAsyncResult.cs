// IAsyncResult and AsyncCallback in the native core (TO-DO "Native C#: Stream's Remaining Members"): .NET's asynchronous
// programming model, the Begin and End methods of Stream and its kin; a Task is an IAsyncResult, as .NET's is, and
// System.Threading.Tasks.TaskToAsyncResult makes one of a task for the classes whose Begin methods run their async ones.
#nullable enable

namespace System
{
    using System.Threading;
    /// <summary>.NET's: the state of an asynchronous operation a Begin method started, which its End method ends.</summary>
    public interface IAsyncResult
    {
        bool IsCompleted { get; }

        WaitHandle AsyncWaitHandle { get; }

        object? AsyncState { get; }

        bool CompletedSynchronously { get; }
    }

    /// <summary>.NET's: what a Begin method calls when the operation it started has completed.</summary>
    public delegate void AsyncCallback(IAsyncResult ar);
}
