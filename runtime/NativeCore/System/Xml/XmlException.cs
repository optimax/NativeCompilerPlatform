// .NET's XmlException in the native core (TO-DO "M6: Binder: .NET Exceptions"): what reading an XML documentation
// comment throws, which the binder catches. Its message gives the line and the position when it has them, as .NET's.
#nullable enable

namespace System.Xml
{
    using System;
    public class XmlException : SystemException
    {
        private protected override int NativeHResult => unchecked((int)0x80131940);
        readonly int _lineNumber;
        readonly int _linePosition;

        public XmlException() : base("An XML error has occurred.") { }
        public XmlException(string? message) : base(message) { }
        public XmlException(string? message, Exception? innerException) : base(message, innerException) { }

        public XmlException(string? message, Exception? innerException, int lineNumber, int linePosition)
            : base(Positioned(message, lineNumber, linePosition), innerException)
        {
            _lineNumber = lineNumber;
            _linePosition = linePosition;
        }

        public int LineNumber => _lineNumber;

        public int LinePosition => _linePosition;

        static string? Positioned(string? message, int lineNumber, int linePosition) =>
            lineNumber == 0 ? message : message + " Line " + lineNumber.ToString() + ", position " + linePosition.ToString() + ".";
    }
}
