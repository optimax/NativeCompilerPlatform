// The native core's exception classes (M3, NC-006), under .NET's names: Native C# source that the C# frontend
// compiles with every program (runtime\NativeCore\README.md). A program binds to these instead of .NET's, which it
// still uses on the CLR, so their behavior is .NET's where the program can see it: the hierarchy, the constructors,
// Message with .NET's default texts, ParamName, InnerException, HResult with .NET's values, and ToString, a thrown one's
// with its stack trace, whose frames are named by module and offset (StackTrace). The platform throws the failure
// classes among them (NativeCore.Failures).
#nullable enable
namespace System
{
    public class Exception
    {
        readonly string? _message;
        readonly Exception? _innerException;
        // The runtime's ownership of a thrown exception (NativeCore.ExceptionLifetime), in one atomic count, so that whoever
        // brings it to nothing frees it, once (TO-DO "Native C#: The Other Exception Owners That Let Go on Two Threads"): each
        // thread it is in flight on, each catch clause that holds it, each task that keeps it, faulted with it (TO-DO "Async and
        // Await"), and each outer exception; and a bit of its own while the program has acquired it, which then frees it.
        internal int _nativeOwners;

        public Exception() { }
        public Exception(string? message) { _message = message; }

        /// <summary>
        /// An exception with an inner one, which it acquires and keeps, as a task keeps its exception (NativeCore.ExceptionLifetime.Keep):
        /// it lets go of it when it is freed itself (Disowned).
        /// </summary>
        public Exception(string? message, Exception? innerException)
        {
            _message = message;
            _innerException = innerException;
            if (innerException != null) NativeCore.ExceptionLifetime.Keep(NativeCore.ExceptionLifetime.Acquire(innerException));
        }

        /// <summary>
        /// .NET's serialization constructor, obsolete there, which derived exceptions still declare (TO-DO "M6: Binder: SRM's
        /// Core Members") and call (TO-DO "M6: Binder: Types II"): a SerializationInfo cannot be made natively, so it is
        /// null, which .NET refuses as this does.
        /// </summary>
        protected Exception(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));
        }

        ~Exception()
        {
            if (_innerException != null) NativeCore.ExceptionLifetime.Disowned(_innerException);
            Object.Free(_data);
            NativeCore.StackTraces.Release(_nativeFrames);
        }

        NativeCore.ExceptionData? _data;

        /// <summary>Data about the exception, .NET's ListDictionaryInternal (TO-DO "M6: Binder: Non-Generic Interfaces"): made when first read, freed with the exception.</summary>
        public virtual System.Collections.IDictionary Data
        {
            get
            {
                if (_data == null) _data = new NativeCore.ExceptionData();
                return _data;
            }
        }

        /// <summary>The message given, or .NET's default with the runtime class's name.</summary>
        public virtual string Message => _message ?? "Exception of type '" + base.ToString() + "' was thrown.";

        public Exception? InnerException => _innerException;

        // TO-DO "Native C#: Exception's Remaining Members". While the program has set no HResult, _hresult holds the platform's mark
        // of a NullReferenceException it raised itself (PlatformRaised), which HResult does not show.
        internal int _hresult;
        internal bool _hresultSet;

        /// <summary>The mark ExceptionLifetime.PlatformRaised leaves in _hresult: Windows' code of an access violation.</summary>
        internal const int PlatformRaisedMark = unchecked((int)0xC0000005);

        /// <summary>
        /// Whether the platform raised it where an operation failed, a null reference used or a fault converted (ExceptionLifetime.PlatformRaised;
        /// Documents/architecture/access-violation-v1-draft.md, section 5.6), and the program has set no HResult since.
        /// </summary>
        internal bool PlatformRaised => !_hresultSet && _hresult == PlatformRaisedMark;
        string? _source;
        // The frames where the exception was first thrown (NativeCore.ExceptionLifetime.Thrown): a block of the system's memory, its
        // count and their return addresses, its own first, which the exception frees; not a counted array, so that an exception the
        // program keeps and never frees holds nothing the runtime counts. 0 before it is thrown.
        internal nint _nativeFrames;

        /// <summary>
        /// .NET's HResult: the class's own (NativeHResult), as .NET's exception classes set it in their constructors, until the
        /// program sets another.
        /// </summary>
        public int HResult
        {
            get => _hresultSet ? _hresult : NativeHResult;
            set
            {
                _hresult = value;
                _hresultSet = true;
            }
        }

        /// <summary>The HResult of the exception's class, .NET's (COR_E_EXCEPTION); each of the core's classes that has one of its own overrides it.</summary>
        private protected virtual int NativeHResult => unchecked((int)0x80131500);

        public virtual string? HelpLink { get; set; }

        /// <summary>What .NET gives as the name of the assembly that threw it: natively the program's, where it is all compiled; null until it is thrown.</summary>
        public virtual string? Source
        {
            get
            {
                if (_source == null && _nativeFrames != 0) _source = NativeCore.StackTraces.ProgramName();
                return _source;
            }
            set => _source = value;
        }

        /// <summary>
        /// The frames where it was first thrown, one "   at module+0xoffset" line each, its own first, as the native program can
        /// name them without symbols (the linker's map names the functions at those offsets); null before it is thrown. A
        /// rethrow keeps them, `throw;` and `throw e;` alike.
        /// </summary>
        public virtual string? StackTrace => _nativeFrames == 0 ? null : NativeCore.StackTraces.Format(_nativeFrames);

        /// <summary>A method's metadata, which needs reflection, which native programs do not have.</summary>
        public extern System.Reflection.MethodBase? TargetSite { get; }

        /// <summary>The innermost exception of the chain of inner exceptions, as .NET's.</summary>
        public virtual Exception GetBaseException()
        {
            Exception? inner = _innerException;
            Exception back = this;
            while (inner != null)
            {
                back = inner;
                inner = inner._innerException;
            }
            return back;
        }

        /// <summary>The class's name, the message, the inner exception and the stack trace, as .NET writes an exception.</summary>
        public override string ToString()
        {
            var text = base.ToString();
            var message = Message;
            if (message != null && message.Length > 0) text = text + ": " + message;
            var nl = Environment.NewLine;
            if (_innerException != null) text = text + nl + " ---> " + _innerException.ToString() + nl + "   --- End of inner exception stack trace ---";
            var stackTrace = StackTrace;
            if (stackTrace != null) text = text + nl + stackTrace;
            return text;
        }
    }

    public class SystemException : Exception
    {
        private protected override int NativeHResult => unchecked((int)0x80131501);
        public SystemException() : base("System error.") { }
        public SystemException(string? message) : base(message) { }
        public SystemException(string? message, Exception? innerException) : base(message, innerException) { }
        protected SystemException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }

    public class ArithmeticException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80070216);
        public ArithmeticException() : base("Overflow or underflow in the arithmetic operation.") { }
        public ArithmeticException(string? message) : base(message) { }
        public ArithmeticException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class DivideByZeroException : ArithmeticException
    {
        private protected override int NativeHResult => unchecked((int)0x80020012);
        public DivideByZeroException() : base("Attempted to divide by zero.") { }
        public DivideByZeroException(string? message) : base(message) { }
        public DivideByZeroException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class OverflowException : ArithmeticException
    {
        private protected override int NativeHResult => unchecked((int)0x80131516);
        public OverflowException() : base("Arithmetic operation resulted in an overflow.") { }
        public OverflowException(string? message) : base(message) { }
        public OverflowException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public sealed class NullReferenceException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80004003);
        public NullReferenceException() : base("Object reference not set to an instance of an object.") { }
        public NullReferenceException(string? message) : base(message) { }
        public NullReferenceException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public sealed class IndexOutOfRangeException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131508);
        public IndexOutOfRangeException() : base("Index was outside the bounds of the array.") { }
        public IndexOutOfRangeException(string? message) : base(message) { }
        public IndexOutOfRangeException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class InvalidCastException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80004002);
        public InvalidCastException() : base("Specified cast is not valid.") { }
        public InvalidCastException(string? message) : base(message) { }
        public InvalidCastException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class InvalidOperationException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131509);
        public InvalidOperationException() : base("Operation is not valid due to the current state of the object.") { }
        public InvalidOperationException(string? message) : base(message) { }
        public InvalidOperationException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class NotSupportedException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131515);
        public NotSupportedException() : base("Specified method is not supported.") { }
        public NotSupportedException(string? message) : base(message) { }
        public NotSupportedException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>A member that cannot be used: MissingMemberException's base (the object model's part 4, Activator.CreateInstance).</summary>
    public class MemberAccessException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x8013151A);
        public MemberAccessException() : base("Cannot access member.") { }
        public MemberAccessException(string? message) : base(message) { }
        public MemberAccessException(string? message, Exception? inner) : base(message, inner) { }
    }

    /// <summary>A member a type does not have: MissingMethodException's base.</summary>
    public class MissingMemberException : MemberAccessException
    {
        private protected override int NativeHResult => unchecked((int)0x80131512);
        public MissingMemberException() : base("Attempted to access a missing member.") { }
        public MissingMemberException(string? message) : base(message) { }
        public MissingMemberException(string? message, Exception? inner) : base(message, inner) { }
    }

    /// <summary>A method a type does not have: Activator.CreateInstance of a class without a public parameterless constructor, or of an abstract one.</summary>
    public class MissingMethodException : MissingMemberException
    {
        private protected override int NativeHResult => unchecked((int)0x80131513);
        public MissingMethodException() : base("Attempted to access a missing method.") { }
        public MissingMethodException(string? message) : base(message) { }
        public MissingMethodException(string? message, Exception? inner) : base(message, inner) { }
    }

    /// <summary>An operation that ran out of the time it was given (TO-DO "M6: Binder: Regular Expressions": RegexMatchTimeoutException's base).</summary>
    public class TimeoutException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131505);
        public TimeoutException() : base("The operation has timed out.") { }
        public TimeoutException(string? message) : base(message) { }
        public TimeoutException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>A type, or a library, that could not be loaded (TO-DO "Self-Hosting: Native Library Imports").</summary>
    public class TypeLoadException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131522);
        public TypeLoadException() : base("Failure has occurred while loading a type.") { }
        public TypeLoadException(string? message) : base(message) { }
        public TypeLoadException(string? message, Exception? inner) : base(message, inner) { }
    }

    public class DllNotFoundException : TypeLoadException
    {
        private protected override int NativeHResult => unchecked((int)0x80131524);
        public DllNotFoundException() : base("Dll was not found.") { }
        public DllNotFoundException(string? message) : base(message) { }
        public DllNotFoundException(string? message, Exception? inner) : base(message, inner) { }
    }

    public class EntryPointNotFoundException : TypeLoadException
    {
        private protected override int NativeHResult => unchecked((int)0x80131523);
        public EntryPointNotFoundException() : base("Entry point was not found.") { }
        public EntryPointNotFoundException(string? message) : base(message) { }
        public EntryPointNotFoundException(string? message, Exception? inner) : base(message, inner) { }
    }

    /// <summary>A feature the platform does not have (TO-DO "M6: Binder: Regular Expressions").</summary>
    public class PlatformNotSupportedException : NotSupportedException
    {
        private protected override int NativeHResult => unchecked((int)0x80131539);
        public PlatformNotSupportedException() : base("Operation is not supported on this platform.") { }
        public PlatformNotSupportedException(string? message) : base(message) { }
        public PlatformNotSupportedException(string? message, Exception? inner) : base(message, inner) { }
    }

    public class NotImplementedException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80004001);
        public NotImplementedException() : base("The method or operation is not implemented.") { }
        public NotImplementedException(string? message) : base(message) { }
        public NotImplementedException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class FormatException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131537);
        public FormatException() : base("One of the identified items was in an invalid format.") { }
        public FormatException(string? message) : base(message) { }
        public FormatException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class RankException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131517);
        public RankException() : base("Attempted to operate on an array with the incorrect number of dimensions.") { }
        public RankException(string? message) : base(message) { }
        public RankException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class ArrayTypeMismatchException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131503);
        public ArrayTypeMismatchException() : base("Attempted to access an element as a type incompatible with the array.") { }
        public ArrayTypeMismatchException(string? message) : base(message) { }
        public ArrayTypeMismatchException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>Memory that could not be had: Marshal.AllocHGlobal's failure (TO-DO "M6: Binder: .NET Members III").</summary>
    public class OutOfMemoryException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x8007000E);
        public OutOfMemoryException() : base("Insufficient memory to continue the execution of the program.") { }
        public OutOfMemoryException(string? message) : base(message) { }
        public OutOfMemoryException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public sealed class InsufficientExecutionStackException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131578);
        public InsufficientExecutionStackException()
            : base("Insufficient stack to continue executing the program safely. This can happen from having too many functions on the call stack or function on the stack using too much stack space.") { }
        public InsufficientExecutionStackException(string? message) : base(message) { }
        public InsufficientExecutionStackException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>An argument that is not valid; its message names the parameter, as .NET's does.</summary>
    public class ArgumentException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80070057);
        readonly string? _paramName;

        public ArgumentException() : base("Value does not fall within the expected range.") { }
        public ArgumentException(string? message) : base(message) { }
        public ArgumentException(string? message, Exception? innerException) : base(message, innerException) { }
        public ArgumentException(string? message, string? paramName) : base(message) { _paramName = paramName; }
        protected ArgumentException(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
        public ArgumentException(string? message, string? paramName, Exception? innerException) : base(message, innerException) { _paramName = paramName; }

        public virtual string? ParamName => _paramName;

        public override string Message
        {
            get
            {
                var message = base.Message;
                if (_paramName != null && _paramName.Length > 0) message = message + " (Parameter '" + _paramName + "')";
                return message;
            }
        }
    }

    /// <summary>A null argument. Its one-string constructor takes the parameter's name, not a message.</summary>
    public class ArgumentNullException : ArgumentException
    {
        private protected override int NativeHResult => unchecked((int)0x80004003);
        public ArgumentNullException() : base("Value cannot be null.") { }
        public ArgumentNullException(string? paramName) : base("Value cannot be null.", paramName) { }
        public ArgumentNullException(string? message, Exception? innerException) : base(message, innerException) { }
        public ArgumentNullException(string? paramName, string? message) : base(message, paramName) { }

        /// <summary>.NET's guard: ArgumentNullException, named as the argument is written, when it is null (TO-DO "M6: Binder: SRM's Core Members").</summary>
        public static void ThrowIfNull(object? argument, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
            if (argument is null) throw new ArgumentNullException(paramName);
        }
    }

    /// <summary>An argument out of its range. Its one-string constructor takes the parameter's name, not a message.</summary>
    public class OperationCanceledException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x8013153B);
        public OperationCanceledException() : base("The operation was canceled.") { }
        public OperationCanceledException(string? message) : base(message) { }
        public OperationCanceledException(string? message, Exception? innerException) : base(message, innerException) { }
        public OperationCanceledException(System.Threading.CancellationToken token) : this() { CancellationToken = token; }
        public OperationCanceledException(string? message, System.Threading.CancellationToken token) : this(message) { CancellationToken = token; }
        public OperationCanceledException(string? message, Exception? innerException, System.Threading.CancellationToken token) : this(message, innerException)
        {
            CancellationToken = token;
        }

        public System.Threading.CancellationToken CancellationToken { get; private set; }
    }

    /// <summary>A file that is not a valid executable or library, as reading metadata finds it (TO-DO "M6: Binder: .NET Exceptions").</summary>
    public class BadImageFormatException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x8007000B);
        public BadImageFormatException() : base("Format of the executable (.exe) or library (.dll) is invalid.") { }
        public BadImageFormatException(string? message) : base(message) { }
        public BadImageFormatException(string? message, Exception? inner) : base(message, inner) { }
        public BadImageFormatException(string? message, string? fileName) : base(message) { FileName = fileName; }
        public BadImageFormatException(string? message, string? fileName, Exception? inner) : base(message, inner) { FileName = fileName; }

        public string? FileName { get; }
    }

    /// <summary>A disposed object used: .NET's message, with the object's name on a line of its own when it has one.</summary>
    public class ObjectDisposedException : InvalidOperationException
    {
        private protected override int NativeHResult => unchecked((int)0x80131622);
        readonly string _objectName;

        public ObjectDisposedException(string? objectName) : this(objectName, "Cannot access a disposed object.") { }
        public ObjectDisposedException(string? objectName, string? message) : base(message) { _objectName = objectName ?? ""; }
        public ObjectDisposedException(string? message, Exception? innerException) : base(message, innerException) { _objectName = ""; }

        public string ObjectName => _objectName;

        public override string Message
        {
            get
            {
                var message = base.Message;
                return _objectName.Length == 0 ? message : message + Environment.NewLine + "Object name: '" + _objectName + "'.";
            }
        }

        public static void ThrowIf(bool condition, object instance)
        {
            if (condition) throw new ObjectDisposedException(instance.GetType().FullName);
        }
    }

    /// <summary>
    /// Several exceptions as one, as .NET's tasks report them: its inner exceptions, which it acquires as an inner one is
    /// (NativeCore.ExceptionLifetime), the first as InnerException, and lets go of when it is freed; .NET's message and
    /// text, without stack traces.
    /// </summary>
    public class AggregateException : Exception
    {
        readonly Exception[] _innerExceptions;
        System.Collections.ObjectModel.ReadOnlyCollection<Exception>? _view;

        public AggregateException() : base("One or more errors occurred.") { _innerExceptions = new Exception[0]; }
        public AggregateException(string? message) : base(message) { _innerExceptions = new Exception[0]; }
        public AggregateException(params Exception[] innerExceptions) : this("One or more errors occurred.", innerExceptions) { }

        public AggregateException(string? message, params Exception[] innerExceptions)
            : base(message, innerExceptions.Length > 0 ? innerExceptions[0] : null)
        {
            _innerExceptions = new Exception[innerExceptions.Length];
            for (int i = 0; i < innerExceptions.Length; i++)
            {
                if (innerExceptions[i] == null) throw new ArgumentException("An element of innerExceptions was null.");
                _innerExceptions[i] = innerExceptions[i];
                if (i > 0) NativeCore.ExceptionLifetime.Keep(NativeCore.ExceptionLifetime.Acquire(innerExceptions[i]));
            }
        }

        ~AggregateException()
        {
            // The first is Exception's InnerException, which its destructor lets go of.
            for (int i = 1; i < _innerExceptions.Length; i++) NativeCore.ExceptionLifetime.Disowned(_innerExceptions[i]);
            Object.Free(_view);
        }

        /// <summary>The inner exceptions, a view the exception makes once and frees with itself.</summary>
        public System.Collections.ObjectModel.ReadOnlyCollection<Exception> InnerExceptions
        {
            get
            {
                if (_view == null) _view = new System.Collections.ObjectModel.ReadOnlyCollection<Exception>(_innerExceptions);
                return _view;
            }
        }

        /// <summary>Down a chain of aggregates of one inner exception each, the first that is not one, or the last aggregate, as .NET's.</summary>
        public override Exception GetBaseException()
        {
            Exception? back = this;
            AggregateException? backAsAggregate = this;
            while (backAsAggregate != null && backAsAggregate._innerExceptions.Length == 1)
            {
                back = back!.InnerException;
                backAsAggregate = back as AggregateException;
            }
            return back!;
        }

        /// <summary>The message given, then each inner exception's message in parentheses, as .NET's.</summary>
        public override string Message
        {
            get
            {
                var message = base.Message;
                if (_innerExceptions.Length == 0) return message;
                var text = new System.Text.StringBuilder(message);
                for (int i = 0; i < _innerExceptions.Length; i++) text.Append(" (").Append(_innerExceptions[i].Message).Append(')');
                var result = text.ToString();
                Object.Free(text);
                return result;
            }
        }

        /// <summary>Exception's text, then the inner exceptions after the first, numbered, as .NET writes them.</summary>
        public override string ToString()
        {
            var text = new System.Text.StringBuilder(base.ToString());
            var nl = Environment.NewLine;
            for (int i = 1; i < _innerExceptions.Length; i++)
                text.Append(nl).Append(" ---> (Inner Exception #").Append(i).Append(") ").Append(_innerExceptions[i].ToString()).Append("<---").Append(nl);
            var result = text.ToString();
            Object.Free(text);
            return result;
        }
    }

    public class ArgumentOutOfRangeException : ArgumentException
    {
        private protected override int NativeHResult => unchecked((int)0x80131502);
        readonly object? _actualValue;

        public ArgumentOutOfRangeException() : base("Specified argument was out of the range of valid values.") { }
        public ArgumentOutOfRangeException(string? paramName) : base("Specified argument was out of the range of valid values.", paramName) { }
        public ArgumentOutOfRangeException(string? message, Exception? innerException) : base(message, innerException) { }
        public ArgumentOutOfRangeException(string? paramName, string? message) : base(message, paramName) { }

        /// <summary>With the value that was out of range, which the message ends with, as .NET's does (TO-DO "M6: Binder: .NET Exceptions").</summary>
        public ArgumentOutOfRangeException(string? paramName, object? actualValue, string? message) : base(message, paramName) { _actualValue = actualValue; }

        public virtual object? ActualValue => _actualValue;

        public override string Message
        {
            get
            {
                var message = base.Message;
                if (_actualValue == null) return message;
                return message + Environment.NewLine + "Actual value was " + _actualValue.ToString() + ".";
            }
        }

        /// <summary>
        /// .NET 8's guard: ArgumentOutOfRangeException unless the value is greater than the other, with .NET's message (TO-DO
        /// "M6: Binder: SRM's Core Members"); T constrained to IComparable&lt;T&gt; as .NET's, which the primitive types implement
        /// natively (TO-DO "M6: Binder: The Primitive Types' Interfaces").
        /// </summary>
        public static void ThrowIfLessThanOrEqual<T>(T value, T other, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? paramName = null)
            where T : IComparable<T>
        {
            if (value.CompareTo(other) <= 0)
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + value.ToString() + "') must be greater than '" + other.ToString() + "'.");
        }

        /// <summary>.NET 8's guard: ArgumentOutOfRangeException when the value is less than the other, with .NET's message (TO-DO "Native C#: Dictionary, HashSet, Queue and Stack: the Rest").</summary>
        public static void ThrowIfLessThan<T>(T value, T other, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? paramName = null)
            where T : IComparable<T>
        {
            if (value.CompareTo(other) < 0)
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + value.ToString() + "') must be greater than or equal to '" + other.ToString() + "'.");
        }

        /// <summary>.NET 8's guard: ArgumentOutOfRangeException when the value is greater than the other, with .NET's message (TO-DO "M6: Binder: String Members").</summary>
        public static void ThrowIfGreaterThan<T>(T value, T other, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(value))] string? paramName = null)
            where T : IComparable<T>
        {
            if (value.CompareTo(other) > 0)
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + value.ToString() + "') must be less than or equal to '" + other.ToString() + "'.");
        }

        /// <summary>.NET 8's guard: ArgumentOutOfRangeException when the value is negative, with .NET's message.</summary>
        public static void ThrowIfNegative(int value, string? paramName = null)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + value.ToString() + "') must be a non-negative value.");
        }

        public static void ThrowIfNegative(long value, string? paramName = null)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + value.ToString() + "') must be a non-negative value.");
        }

        /// <summary>.NET 8's guard: ArgumentOutOfRangeException when the value is negative or zero, with .NET's message (TO-DO "Native C#: Console's Terminal Members").</summary>
        public static void ThrowIfNegativeOrZero(int value, string? paramName = null)
        {
            if (value <= 0) throw new ArgumentOutOfRangeException(paramName, value, paramName + " ('" + value.ToString() + "') must be a non-negative and non-zero value.");
        }
    }
}

namespace System
{
    public class UnauthorizedAccessException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80070005);
        public UnauthorizedAccessException() : base("Attempted to perform an unauthorized operation.") { }
        public UnauthorizedAccessException(string? message) : base(message) { }
        public UnauthorizedAccessException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>What TimeZoneInfo throws for a zone the system does not have (TO-DO "Native C#: TimeZoneInfo"); its default message is Exception's.</summary>
    public class TimeZoneNotFoundException : Exception
    {
        public TimeZoneNotFoundException() { }
        public TimeZoneNotFoundException(string? message) : base(message) { }
        public TimeZoneNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>What TimeZoneInfo throws for a zone's invalid rules (TO-DO "Native C#: TimeZoneInfo"); its default message is Exception's.</summary>
    public class InvalidTimeZoneException : Exception
    {
        public InvalidTimeZoneException() { }
        public InvalidTimeZoneException(string? message) : base(message) { }
        public InvalidTimeZoneException(string? message, Exception? innerException) : base(message, innerException) { }
    }
}

namespace System.Runtime.Serialization
{
    /// <summary>What TimeZoneInfo.FromSerializedString throws for a string it cannot read (TO-DO "Native C#: TimeZoneInfo").</summary>
    public class SerializationException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x8013150C);
        public SerializationException() : base("Serialization error.") { }
        public SerializationException(string? message) : base(message) { }
        public SerializationException(string? message, Exception? innerException) : base(message, innerException) { }
    }
}

namespace System.Security
{
    /// <summary>
    /// What .NET's registry throws where access to a key is denied, as Environment's variables of the user and the machine
    /// do (TO-DO "Native C#: Environment's Variables of the User and the Machine").
    /// </summary>
    public class SecurityException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x8013150A);
        public SecurityException() : base("Security error.") { }
        public SecurityException(string? message) : base(message) { }
        public SecurityException(string? message, Exception? inner) : base(message, inner) { }
    }
}

namespace System.IO
{
    /// <summary>The I/O exceptions the core's files and directories throw (TO-DO "M8: Console, Files and Arguments").</summary>
    public class IOException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131620);
        public IOException() : base("I/O error occurred.") { }
        public IOException(string? message) : base(message) { }
        public IOException(string? message, Exception? innerException) : base(message, innerException) { }
        public IOException(string? message, int hresult) : base(message) { HResult = hresult; }
    }

    /// <summary>A file found and not loaded: .NET's exception of a sharing violation's HRESULT (NativeCore.ComErrors).</summary>
    public class FileLoadException : IOException
    {
        private protected override int NativeHResult => unchecked((int)0x80131621);
        public FileLoadException() : base("Could not load the specified file.") { }
        public FileLoadException(string? message) : base(message) { }
        public FileLoadException(string? message, Exception? inner) : base(message, inner) { }
        public FileLoadException(string? message, string? fileName) : base(message) { FileName = fileName; }
        public FileLoadException(string? message, string? fileName, Exception? inner) : base(message, inner) { FileName = fileName; }
        public string? FileName { get; }
    }

    public class FileNotFoundException : IOException
    {
        private protected override int NativeHResult => unchecked((int)0x80070002);
        public FileNotFoundException() : base("Unable to find the specified file.") { }
        public FileNotFoundException(string? message) : base(message) { }
        public FileNotFoundException(string? message, string? fileName) : base(message) { FileName = fileName; }
        public FileNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
        public FileNotFoundException(string? message, string? fileName, Exception? innerException) : base(message, innerException) { FileName = fileName; }

        public string? FileName { get; }
    }

    /// <summary>Data that does not decode, as the binder's sources and compressed streams find it (TO-DO "M6: Binder: .NET Exceptions").</summary>
    public class InvalidDataException : SystemException
    {
        public InvalidDataException() : base("Found invalid data while decoding.") { }
        public InvalidDataException(string? message) : base(message) { }
        public InvalidDataException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class EndOfStreamException : IOException
    {
        private protected override int NativeHResult => unchecked((int)0x80070026);
        public EndOfStreamException() : base("Attempted to read past the end of the stream.") { }
        public EndOfStreamException(string? message) : base(message) { }
        public EndOfStreamException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class DirectoryNotFoundException : IOException
    {
        private protected override int NativeHResult => unchecked((int)0x80070003);
        public DirectoryNotFoundException() : base("Attempted to access a path that is not on the disk.") { }
        public DirectoryNotFoundException(string? message) : base(message) { }
        public DirectoryNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    /// <summary>A path or name too long for Windows (ERROR_FILENAME_EXCED_RANGE), as Environment.CurrentDirectory's setter (TO-DO "Native C#: Environment's Members") and the file system's members (TO-DO "Native C#: Files, Directories and Paths: the Common Rest") throw it.</summary>
    public class PathTooLongException : IOException
    {
        private protected override int NativeHResult => unchecked((int)0x800700CE);
        public PathTooLongException() : base("The specified file name or path is too long, or a component of the specified path is too long.") { }
        public PathTooLongException(string? message) : base(message) { }
        public PathTooLongException(string? message, Exception? innerException) : base(message, innerException) { }
    }
}

namespace System.Runtime.CompilerServices
{
    /// <summary>What a switch expression throws when no arm matches its input.</summary>
    public sealed class SwitchExpressionException : InvalidOperationException
    {
        public SwitchExpressionException() : base("Non-exhaustive switch expression failed to match its input.") { }
    }
}

namespace System.Runtime.InteropServices
{
    /// <summary>The base of the exceptions of interop (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"), its error code an HRESULT.</summary>
    public class ExternalException : SystemException
    {
        // E_FAIL, as .NET's (TO-DO "Native C#: Exception's Remaining Members").
        private protected override int NativeHResult => unchecked((int)0x80004005);

        public ExternalException() : base("External component has thrown an exception.") { }
        public ExternalException(string? message) : base(message) { }
        public ExternalException(string? message, Exception? inner) : base(message, inner) { }
        public ExternalException(string? message, int errorCode) : base(message) { HResult = errorCode; }

        /// <summary>The HRESULT, which is the exception's HResult, as .NET's.</summary>
        public virtual int ErrorCode => HResult;
    }

    /// <summary>A COM method's failure HRESULT that maps to no other exception (Marshal.GetExceptionForHR).</summary>
    public class COMException : ExternalException
    {
        public COMException() : base("Error HRESULT E_FAIL has been returned from a call to a COM component.") { }
        public COMException(string? message) : base(message) { }
        public COMException(string? message, Exception? inner) : base(message, inner) { }
        public COMException(string? message, int errorCode) : base(message, errorCode) { }
    }
}

namespace System.Runtime.ExceptionServices
{
    /// <summary>An exception kept to throw again (TO-DO "M6: Binder: SRM's Core Members"): natively thrown as it is, without .NET's saved stack.</summary>
    public sealed class ExceptionDispatchInfo
    {
        readonly Exception _source;

        ExceptionDispatchInfo(Exception source)
        {
            _source = NativeCore.ExceptionLifetime.Keep(source);
        }

        ~ExceptionDispatchInfo()
        {
            if (_source != null) NativeCore.ExceptionLifetime.Unkept(_source);
        }

        public Exception SourceException => _source;

        public static ExceptionDispatchInfo Capture(Exception source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return new ExceptionDispatchInfo(source);
        }

        public void Throw() => throw _source;

        public static void Throw(Exception source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            throw source;
        }
    }
}
