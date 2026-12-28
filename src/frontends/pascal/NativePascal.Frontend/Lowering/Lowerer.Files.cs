// Files (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"): a file variable, Text (TextFile), file of T or file, is
// the System unit's TFileRec, and each of the System unit's routines of files takes its address as a _PFileRec
// (_AssignFile, _ResetFile, _ReadInteger, _FWriteString...); Read, ReadLn, Eof and Eoln without a file read Input's, which
// the routines take nil for. Under {$I+}, the default, a statement of files is followed by _IOCheck, which reports the
// I/O error the routines left in InOutRes (SysUtils' EInOutError, or a runtime error); under {$I-} IOResult gives it.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether a type is a file's: Text, file of T or file.</summary>
    static bool IsFileType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.File;

    HType FilePointer(SyntaxNode at) => Lower(SystemTypeSymbol("_PFileRec"), at);

    /// <summary>A file variable's address, as the System unit's routines take it.</summary>
    Expr FileAddress(ExpressionSyntax file) => new H.Convert(new H.AddressOf(Place(file)), FilePointer(file));

    /// <summary>The console's Input where Read, ReadLn, Eof and Eoln have no file: nil, which the routines take for it.</summary>
    Expr ConsoleInput(SyntaxNode at) => new H.Convert(new Const(null, HType.Null), FilePointer(at));

    /// <summary>A file type's kind for _ResetFile and _RewriteFile: 0 for a text file, 1 for a typed file, 2 for an untyped file.</summary>
    int FileKind(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (root.ElementType is not null) return 1;
        return SystemType("Text") is { } text && ReferenceEquals(TypeRelations.Root(text), root) ? 0 : 2;
    }

    /// <summary>_IOCheck after a statement of files, where {$I+} (IOCHECKS ON), the default, is set at it.</summary>
    void IOCheck(SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (at.FirstToken()?.Settings.IsOn('I') != false) into.Add(new ExprStmt(SystemCall("_IOCheck")) { Span = SpanOf(at) });
    }

    /// <summary>
    /// The System unit's ordinary routines of I/O that dcc64 37.0 checks after under {$I+}, as the file routines it compiles
    /// itself (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): Flush, ChDir, MkDir and RmDir.
    /// </summary>
    static bool IsIOChecked(RoutineSymbol routine) =>
        routine.Name is "Flush" or "ChDir" or "MkDir" or "RmDir"
        && string.Equals(routine.Unit?.Name, "System", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A System routine of files as a statement: AssignFile (Assign), Reset, Rewrite, Append, CloseFile (Close), Erase,
    /// Rename, Seek, BlockRead, BlockWrite, Truncate, and Read and ReadLn, each followed by _IOCheck; SetTextBuf, and GetDir
    /// of folders, which set no error (TO-DO-PAS "Native Pascal: System Routines npas Lacks"); false for another routine.
    /// </summary>
    bool LowerFileStatement(Intrinsic intrinsic, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        var span = SpanOf(call);
        void Add(Expr expression) => into.Add(new ExprStmt(expression) { Span = span });
        Expr File() => FileAddress(arguments[0].Expression);
        Expr Int32(int index) => LowerTo(arguments[index].Expression, IntegerType);
        switch (intrinsic)
        {
            case Intrinsic.AssignFile or Intrinsic.Assign when arguments.Count is 2 or 3:
                Add(SystemCall("_AssignFile", File(), LowerTo(arguments[1].Expression, SystemType("string")),
                    arguments.Count == 3 ? LowerTo(arguments[2].Expression, SystemType("Word")) : CodePage(0, call)));
                break;
            // Reset(F, Name) and Rewrite(F, Name) of a file of any kind assign it the name first, an untyped file's record size
            // after it (Reset(F, Name, 4)); Reset(F, 4, X) of an untyped file takes its record size, X not read, as dcc64 37.0
            // compiles them (TO-DO-PAS "Native Pascal: FilePos's and FileSize's Type and Reset's Extra Arguments, as dcc64",
            // its probes: Reset(F, 4, Side) calls no Side).
            case Intrinsic.Reset or Intrinsic.Rewrite when arguments.Count is 1 or 2 or 3:
            {
                var type = TypeOf(arguments[0].Expression)!;
                int kind = FileKind(type);
                if (arguments.Count > 1 && !IsIntegerType(TypeOf(arguments[1].Expression)))
                {
                    Add(SystemCall("_AssignFile", File(), LowerTo(arguments[1].Expression, SystemType("string")), CodePage(0, call)));
                    var rest = new List<ArgumentSyntax> { arguments[0] };
                    for (int i = 2; i < arguments.Count; i++) rest.Add(arguments[i]);
                    arguments = rest;
                }
                Expr size;
                if (kind == 1)
                {
                    var element = TypeRelations.Root(type).ElementType!;
                    if (element.Size is not { } known)
                    {
                        Refuse(call, "a file of the type " + TypeRelations.DisplayName(element));
                        return true;
                    }
                    size = Int(known);
                }
                else size = kind == 2 && arguments.Count > 1 ? Int32(1) : Int(0);
                Add(SystemCall(intrinsic == Intrinsic.Reset ? "_ResetFile" : "_RewriteFile", File(), Int(kind), size));
                break;
            }
            case Intrinsic.Append when arguments.Count == 1:
                Add(SystemCall("_AppendFile", File()));
                break;
            case Intrinsic.CloseFile or Intrinsic.Close when arguments.Count == 1:
                Add(SystemCall("_CloseFile", File()));
                break;
            case Intrinsic.Erase when arguments.Count == 1:
                Add(SystemCall("_EraseFile", File()));
                break;
            case Intrinsic.Rename when arguments.Count == 2:
                Add(SystemCall("_RenameFile", File(), LowerTo(arguments[1].Expression, SystemType("string"))));
                break;
            case Intrinsic.Seek when arguments.Count == 2:
                Add(SystemCall("_Seek", File(), LowerTo(arguments[1].Expression, SystemType("Int64"))));
                break;
            case Intrinsic.BlockRead or Intrinsic.BlockWrite when arguments.Count is 3 or 4:
            {
                var buffer = arguments[1].Expression;
                Expr done = arguments.Count == 4
                    ? new H.Convert(new H.AddressOf(Place(arguments[3].Expression)), Lower(SystemTypeSymbol("PInteger"), call))
                    : new H.Convert(new Const(null, HType.Null), Lower(SystemTypeSymbol("PInteger"), call));
                Add(SystemCall(intrinsic == Intrinsic.BlockRead ? "_BlockRead" : "_BlockWrite", File(),
                    UntypedAddress(buffer, written: intrinsic == Intrinsic.BlockRead), Int32(2), done));
                break;
            }
            case Intrinsic.Read or Intrinsic.ReadLn:
                LowerRead(intrinsic == Intrinsic.ReadLn, call, arguments, into);
                break;
            case Intrinsic.Truncate when arguments.Count == 1:
                Add(SystemCall("_Truncate", File()));
                break;
            // SetTextBuf's size its buffer's where it is not given, as Delphi's SizeOf(Buf).
            case Intrinsic.SetTextBuf when arguments.Count is 2 or 3:
            {
                var buffer = arguments[1].Expression;
                var size = arguments.Count == 3 ? Int32(2) : Int(TypeOf(buffer)?.Size ?? 0);
                Add(SystemCall("_SetTextBuf", File(), UntypedAddress(buffer), size));
                return true;
            }
            // GetDir's drive cut to a Byte, as dcc64 37.0's, its folder stored in a string of any kind.
            case Intrinsic.GetDir when arguments.Count == 2:
            {
                var byteType = SystemType("Byte");
                var drive = Coerce(LowerTo(arguments[0].Expression, byteType), byteType, HType.I32, arguments[0].Expression);
                if (StoreText(arguments[1].Expression, SystemCall("_GetDir", drive), span) is { } store) into.Add(store);
                return true;
            }
            default:
                return false;
        }
        IOCheck(call, into);
        return true;
    }

    /// <summary>
    /// Read and ReadLn, of the console's Input or of a file given first: of a text file each variable read by the routine
    /// of its type (_ReadInteger32, _ReadInteger, _ReadUnsigned: ReadInteger; _ReadReal, _ReadChar, _ReadString) and ReadLn's line skipped
    /// (_ReadLine); of a typed file each variable read whole (_ReadRecord).
    /// </summary>
    void LowerRead(bool line, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        int first = 0;
        Expr file;
        bool typed = false;
        if (arguments.Count > 0 && TypeOf(arguments[0].Expression) is { } given && IsFileType(given))
        {
            var name = Temporary("file", FilePointer(call));
            into.Add(new Assign(new LocalRef(name), FileAddress(arguments[0].Expression)) { Span = SpanOf(arguments[0]) });
            file = new LocalRef(name);
            typed = FileKind(given) != 0;
            if (typed && line) Refuse(call, "ReadLn of a typed file");
            first = 1;
        }
        else file = ConsoleInput(call);
        for (int i = first; i < arguments.Count; i++)
        {
            var target = arguments[i].Expression;
            var span = SpanOf(arguments[i]);
            if (typed)
            {
                into.Add(new ExprStmt(SystemCall("_ReadRecord", file, UntypedAddress(target))) { Span = span });
                continue;
            }
            var type = TypeOf(target);
            var root = type is null ? null : TypeRelations.Root(type);
            var lowered = Lower(type, target);
            Expr? value = root?.TypeKind switch
            {
                TypeKind.Integer or TypeKind.Subrange => ReadInteger(file, type!, root!, lowered, target),
                TypeKind.Real when lowered is PrimitiveType || IsScaled(lowered) || IsReal48(lowered) => Coerce(SystemCall("_ReadReal", file), HType.F64, lowered, target),
                // A Char's read skips the byte after a #26, an AnsiChar's not, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Read of
                // a Char After #26 as dcc64's").
                TypeKind.Char => Coerce(SystemCall("_ReadChar", file, new Const(root!.Size == 2, HType.Bool)), HType.Char, lowered, target),
                _ => null,
            };
            Stmt read;
            if (value is not null) read = new Assign(Place(target), value) { Span = span };
            else
                switch (TextOf(type))
                {
                    case Text.Unicode:
                        read = new Assign(Place(target), SystemCall("_ReadString", file)) { Span = span };
                        break;
                    case Text.Bytes:
                        read = new Assign(Place(target), SystemCall("_LStrFromUStr", SystemCall("_ReadString", file),
                            CodePage(TypeRelations.CodePageOf(type!), target))) { Span = span };
                        break;
                    case Text.Short:
                        read = new ExprStmt(SystemCall("_SStrFromUStr", ShortAddress(target), ShortMaxLength(target), SystemCall("_ReadString", file)))
                            { Span = span };
                        break;
                    default:
                        Refuse(target, "Read of this type");
                        return;
                }
            into.Add(read);
        }
        if (line) into.Add(new ExprStmt(SystemCall("_ReadLine", file)) { Span = SpanOf(call) });
    }

    /// <summary>
    /// An integer variable's Read of a text file, by the routine dcc64 37.0 reads its type with (TO-DO-PAS "Native Pascal: A
    /// Number Read From a Text File Whose Word Is Not a Number, as dcc64"): UInt64's and NativeUInt's, of 8 bytes and values
    /// beyond Int64's, _ReadUnsigned; another of 8 bytes, or of 4 and values beyond Integer's (Cardinal, 0..4000000000),
    /// _ReadInteger, its low bytes kept (Cardinal of -12 4294967284); any other, whose values Integer holds, _ReadInteger32,
    /// its low bytes kept (Byte of 300 44, of 3000000000 the low byte of 300000000), unchecked under {$R+} too.
    /// </summary>
    Expr ReadInteger(Expr file, TypeSymbol type, TypeSymbol root, HType lowered, SyntaxNode at)
    {
        decimal high = type.High ?? root.High ?? 0;
        int size = ByteSize(lowered);
        if (size == 8 && high > long.MaxValue) return Coerce(SystemCall("_ReadUnsigned", file), HType.U64, lowered, at);
        if (size == 8 || high > int.MaxValue) return Coerce(SystemCall("_ReadInteger", file), HType.I64, lowered, at);
        return Coerce(SystemCall("_ReadInteger32", file), HType.I32, lowered, at);
    }

    /// <summary>
    /// Eof, Eoln, SeekEof and SeekEoln (TO-DO-PAS "Native Pascal: System Routines npas Lacks"): of the console's Input or of
    /// a file, the I/O error checked before the answer is used. Eof of a typed or an untyped file is _RecordEof, I/O error
    /// 103 where it is not open, where a text file's is 104 (TO-DO-PAS "Native Pascal: I/O Routines While InOutRes Is Set,
    /// and a Pending I/O Error at a Console Write, as dcc64's").
    /// </summary>
    Expr LowerEndOf(Intrinsic intrinsic, SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments)
    {
        Expr file = arguments.Count == 1 ? FileAddress(arguments[0].Expression) : ConsoleInput(call);
        bool records = intrinsic == Intrinsic.Eof && arguments.Count == 1 && TypeOf(arguments[0].Expression) is { } type && FileKind(type) != 0;
        Expr answer = SystemCall(records ? "_RecordEof" : "_" + intrinsic, file);
        if (call.FirstToken()?.Settings.IsOn('I') == false) return answer;
        var kept = Temporary("eof", HType.Bool);
        return new Sequence([new Assign(new LocalRef(kept), answer), new ExprStmt(SystemCall("_IOCheck"))], new LocalRef(kept)) { Span = SpanOf(call) };
    }

    /// <summary>
    /// FilePos and FileSize of a file, a const parameter's too, in records: the System unit's _FilePos and _FileSize of its
    /// address, -1 where the file is not open for records (I/O error 103), the I/O error checked before the answer is used,
    /// as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: FilePos and FileSize of a const File Parameter"), an Integer's
    /// low 32 bits, as dcc64 types and cuts them (TO-DO-PAS "Native Pascal: FilePos's and FileSize's Type and Reset's Extra
    /// Arguments, as dcc64", its probes: FileSize of a 3 GB file -1073741824).
    /// </summary>
    Expr LowerFilePosition(Intrinsic intrinsic, SyntaxNode call, ExpressionSyntax file)
    {
        Expr answer = Coerce(SystemCall(intrinsic == Intrinsic.FilePos ? "_FilePos" : "_FileSize", FileAddress(file)), HType.I64, HType.I32, call);
        if (call.FirstToken()?.Settings.IsOn('I') == false) return answer;
        var kept = Temporary("filepos", HType.I32);
        return new Sequence([new Assign(new LocalRef(kept), answer), new ExprStmt(SystemCall("_IOCheck"))], new LocalRef(kept)) { Span = SpanOf(call) };
    }

    /// <summary>
    /// Write and WriteLn to a file given first: to a text file each value by the System unit's routine of its type for
    /// files (_FWriteInteger...), WriteLn's line end, and the console's written out at the end (_FWriteEnd); to a typed
    /// file each value whole as the file's element (_WriteRecord).
    /// </summary>
    void LowerFileWrite(bool line, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, ImmutableArray<Stmt>.Builder into)
    {
        var fileType = TypeOf(arguments[0].Expression)!;
        var name = Temporary("file", FilePointer(call));
        into.Add(new Assign(new LocalRef(name), FileAddress(arguments[0].Expression)) { Span = SpanOf(arguments[0]) });
        Expr file = new LocalRef(name);
        if (FileKind(fileType) != 0)
        {
            var element = TypeRelations.Root(fileType).ElementType;
            if (element is null || line)
            {
                Refuse(call, element is null ? "Write to an untyped file" : "WriteLn to a typed file");
                return;
            }
            var lowered = Lower(element, call);
            for (int i = 1; i < arguments.Count; i++)
            {
                var value = arguments[i].Expression;
                var kept = Temporary("record", lowered);
                into.Add(new Assign(new LocalRef(kept), LowerTo(value, element)) { Span = SpanOf(arguments[i]) });
                into.Add(new ExprStmt(SystemCall("_WriteRecord", file, new H.Convert(new H.AddressOf(new LocalRef(kept)), BytePointer))) { Span = SpanOf(arguments[i]) });
            }
            IOCheck(call, into);
            return;
        }
        // As one statement where its values' calls' results are given (Lowerer.Write.cs' WrittenAsOne).
        int given = current.GivenCalls;
        int templates = current.GivenTemplates.Count;
        var written = ImmutableArray.CreateBuilder<Stmt>();
        for (int i = 1; i < arguments.Count; i++)
            written.Add(new ExprStmt(WriteCall(arguments[i], file)) { Span = SpanOf(arguments[i]) });
        if (line) written.Add(new ExprStmt(SystemCall("_FWriteLine", file)));
        written.Add(new ExprStmt(SystemCall("_FWriteEnd", file)));
        WrittenAsOne(written, given, templates, into);
        IOCheck(call, into);
    }
}
