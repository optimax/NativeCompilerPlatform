program LineBreakStyles;
{ SetLineBreakStyle, DefaultTextLineBreakStyle and SetTextBuf (TO-DO-PAS "Native Pascal: System Routines npas Lacks"),
  as dcc64 37.0's program runs them: AssignFile gives a text file DefaultTextLineBreakStyle's line breaks, and
  SetLineBreakStyle another to an assigned file that is closed (WriteLn's LF alone, or CR LF); for a file not assigned
  or open, I/O error 107, nothing changed, which $I+ does not check; SetTextBuf, with and without the buffer's size,
  sets no error. }

{$APPTYPE CONSOLE}

var
  Name: string;
  T, Never: Text;
  Bytes: file of Byte;
  Buf: array[0..255] of AnsiChar;
  Code: Integer;

procedure Show(const What: string);
begin
  Code := IOResult;
  WriteLn(What, ' ', Code);
end;

{ The file's bytes. }
procedure Dump(const What: string);
var
  B: Byte;
begin
  Write(What, ':');
  AssignFile(Bytes, Name);
  Reset(Bytes);
  while not Eof(Bytes) do
  begin
    Read(Bytes, B);
    Write(' ', B);
  end;
  CloseFile(Bytes);
  WriteLn;
end;

begin
  Name := ParamStr(0) + '.txt';
  WriteLn(SizeOf(TTextLineBreakStyle), ' ', Ord(DefaultTextLineBreakStyle), ' ', Ord(tlbsLF), ' ', Ord(tlbsCRLF));
  {$I-}
  SetLineBreakStyle(Never, tlbsLF); Show('not assigned');
  AssignFile(T, Name);
  SetTextBuf(T, Buf);
  Show('SetTextBuf');
  SetLineBreakStyle(T, tlbsLF); Show('closed');
  Rewrite(T);
  WriteLn(T, 'a');
  SetLineBreakStyle(T, tlbsCRLF); Show('open');
  WriteLn(T, 'b');
  CloseFile(T);
  Dump('LF');
  SetLineBreakStyle(T, tlbsCRLF);
  SetTextBuf(T, Buf, 16);
  Rewrite(T);
  WriteLn(T, 'c');
  CloseFile(T);
  Dump('CRLF');
  DefaultTextLineBreakStyle := tlbsLF;
  AssignFile(T, Name);
  Rewrite(T);
  WriteLn(T, 'd');
  Write(T, 'e', sLineBreak);
  CloseFile(T);
  Dump('default LF');
  DefaultTextLineBreakStyle := tlbsCRLF;
  {$I+}
  Reset(T);
  SetLineBreakStyle(T, tlbsCRLF);
  Show('not checked');
  CloseFile(T);
  Erase(T);
end.

(* Output:
1 1 0 1
not assigned 107
SetTextBuf 0
closed 0
open 107
LF: 97 10 98 10
CRLF: 99 13 10
default LF: 100 10 101 13 10
not checked 107
*)
