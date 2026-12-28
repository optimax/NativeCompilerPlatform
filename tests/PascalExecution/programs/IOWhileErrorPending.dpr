program IOWhileErrorPending;
{ The I/O routines while an I/O error is pending under $I- (TO-DO-PAS "Native Pascal: I/O Routines While InOutRes Is Set,
  and a Pending I/O Error at a Console Write, as dcc64's"), as dcc64 37.0's program runs them: each runs, of text, typed
  and untyped files and of folders; one that fails sets its own code in IOResult, one that succeeds leaves the pending
  one; a Read of several numbers goes on after one that fails; Eof, Eoln and Read of a text file not open for input
  are 104, Erase and Rename of a file not assigned 102. }

{$APPTYPE CONSOLE}
{$I-}

type
  TIntFile = file of Integer;

var
  Base: string;
  T, Missing, Closed, Never: Text;
  F: TIntFile;
  U: file;
  N, M, K: Integer;
  C: Char;
  S: string;
  B: Boolean;

function GetFileAttributesW(Name: PChar): Cardinal; stdcall; external 'kernel32.dll' name 'GetFileAttributesW';

function Exists(const Name: string): Boolean;
begin
  Result := GetFileAttributesW(PChar(Name)) <> $FFFFFFFF;
end;

procedure Fail;
begin
  Reset(Missing);
end;

procedure Show(const What: string);
var
  Code: Integer;
begin
  Code := IOResult;
  WriteLn(What, ': ', Code);
end;

begin
  Base := ParamStr(0);
  AssignFile(Missing, Base + '\no\such.txt');
  AssignFile(Closed, Base + '.closed');
  AssignFile(T, Base + '.txt');
  Fail;
  Rewrite(T);
  Show('Rewrite while pending');
  WriteLn(T, 'abc');
  WriteLn(T, 'x 5 6 7');
  Fail;
  WriteLn(T, '8 9');
  Show('WriteLn while pending');
  Fail;
  CloseFile(T);
  Show('CloseFile while pending');
  Fail;
  Reset(T);
  Show('Reset while pending');
  Fail;
  Read(T, C);
  Show('Read of a Char while pending');
  Fail;
  ReadLn(T, S);
  Show('ReadLn while pending');
  WriteLn(C, ' ', S);
  Fail;
  B := Eof(T);
  Show('Eof while pending');
  Read(T, N, M, K);
  Show('Read of x 5 6');
  WriteLn(N, ' ', M, ' ', K);
  Fail;
  ReadLn(T);
  Fail;
  Read(T, N, M);
  Show('Read of 8 9 while pending');
  WriteLn(N, ' ', M);
  Fail;
  Read(Closed, C);
  Show('Read of a closed file while pending');
  Fail;
  WriteLn(T, 'x');
  Show('WriteLn to a file open for input while pending');
  CloseFile(T);
  Fail;
  Append(T);
  WriteLn(T, 'appended');
  Show('Append while pending');
  CloseFile(T);
  Reset(T);
  while not Eof(T) do
  begin
    ReadLn(T, S);
    WriteLn('[', S, ']');
  end;
  CloseFile(T);
  Fail;
  Rename(T, Base + '.renamed');
  Show('Rename while pending');
  WriteLn(Exists(Base + '.renamed'));
  Fail;
  Erase(T);
  Show('Erase while pending');
  WriteLn(Exists(Base + '.renamed'));
  B := Eof(Closed);
  Show('Eof of a closed file');
  B := Eoln(Closed);
  Show('Eoln of a closed file');
  ReadLn(Closed, S);
  Show('ReadLn of a closed file');
  WriteLn(Closed, S);
  Show('WriteLn to a closed file');
  Erase(Never);
  Show('Erase of a file not assigned');
  Rename(Never, Base + '.x');
  Show('Rename of a file not assigned');
  AssignFile(F, Base + '.dat');
  Fail;
  Rewrite(F);
  N := 1;
  while N <= 4 do
  begin
    Write(F, N);
    Inc(N);
  end;
  Show('typed Rewrite and Write while pending');
  Fail;
  Seek(F, 1);
  Show('Seek while pending');
  Fail;
  Read(F, N);
  Show('typed Read while pending');
  Fail;
  WriteLn(N, ' ', FilePos(F), ' ', FileSize(F), ' ', Eof(F));
  Show('FilePos, FileSize and Eof while pending');
  Fail;
  Seek(F, 10);
  Show('Seek beyond the end while pending');
  Read(F, N);
  Show('typed Read beyond the end');
  Seek(F, 3);
  Fail;
  Truncate(F);
  Show('Truncate while pending');
  Fail;
  CloseFile(F);
  Show('typed CloseFile while pending');
  B := Eof(F);
  Show('Eof of a closed typed file');
  AssignFile(U, Base + '.dat');
  Fail;
  Reset(U, 4);
  Show('untyped Reset while pending');
  Fail;
  BlockRead(U, N, 1);
  Show('BlockRead while pending');
  WriteLn(N, ' ', FileSize(U));
  CloseFile(U);
  Erase(U);
  Fail;
  MkDir(Base + '.dir');
  Show('MkDir while pending');
  WriteLn(Exists(Base + '.dir'));
  Fail;
  RmDir(Base + '.dir');
  Show('RmDir while pending');
  WriteLn(Exists(Base + '.dir'));
  Fail;
  WriteLn('a console WriteLn while pending under $I-');
  Show('the console');
  Fail;
  N := Flush(Output);
  Show('Flush while pending');
  WriteLn(N);
end.

(* Output:
Rewrite while pending: 3
WriteLn while pending: 3
CloseFile while pending: 3
Reset while pending: 3
Read of a Char while pending: 3
ReadLn while pending: 3
a bc
Eof while pending: 3
Read of x 5 6: 106
0 5 6
Read of 8 9 while pending: 3
8 9
Read of a closed file while pending: 104
WriteLn to a file open for input while pending: 105
Append while pending: 3
[abc]
[x 5 6 7]
[8 9]
[appended]
Rename while pending: 3
TRUE
Erase while pending: 3
FALSE
Eof of a closed file: 104
Eoln of a closed file: 104
ReadLn of a closed file: 104
WriteLn to a closed file: 103
Erase of a file not assigned: 102
Rename of a file not assigned: 102
typed Rewrite and Write while pending: 3
Seek while pending: 3
typed Read while pending: 3
2 2 4 FALSE
FilePos, FileSize and Eof while pending: 3
Seek beyond the end while pending: 3
typed Read beyond the end: 100
Truncate while pending: 3
typed CloseFile while pending: 3
Eof of a closed typed file: 103
untyped Reset while pending: 3
BlockRead while pending: 3
1 3
MkDir while pending: 3
TRUE
RmDir while pending: 3
FALSE
a console WriteLn while pending under $I-
the console: 3
Flush while pending: 3
0
*)
