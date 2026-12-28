program TextFileSharing;

{ A text file shared for reading only, as dcc64 37.0 opens it (TO-DO-PAS "Native Pascal: A Text File Being Rewritten
  Opened by No Other Reader"): while one is written by Rewrite or Append, a text file's Reset, Append and Rewrite of it
  fail with I/O error 32, and a typed file's Reset for writing (FileMode 2) too, where one for reading (FileMode 0)
  succeeds; while one is read, another text file reads it, but none writes it, nor a typed file opened for writing;
  while a typed file is open for writing, a text file's Reset fails. A typed or an untyped file is shared for reading and
  writing. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}
{$I-}

var
  T1, T2: Text;
  F1, F2: file of Integer;
  B2: file of Byte;
  U1, U2: file;
  N: Integer;
  TextName, DataName: string;

procedure Report(const What: string);
begin
  WriteLn(What, ': ', IOResult);
end;

begin
  TextName := ParamStr(0) + '.txt';
  DataName := ParamStr(0) + '.dat';
  AssignFile(T1, TextName);
  AssignFile(T2, TextName);
  AssignFile(B2, TextName);
  Rewrite(T1); Report('text Rewrite');
  WriteLn(T1, 'line');
  Reset(T2); Report('text Reset while rewritten');
  CloseFile(T2); Report('its CloseFile');
  Append(T2); Report('text Append while rewritten');
  CloseFile(T2); IOResult;
  Rewrite(T2); Report('text Rewrite while rewritten');
  CloseFile(T2); IOResult;
  FileMode := 0;
  Reset(B2); Report('typed Reset, FileMode 0, while text rewritten');
  CloseFile(B2); IOResult;
  FileMode := 2;
  Reset(B2); Report('typed Reset, FileMode 2, while text rewritten');
  CloseFile(B2); IOResult;
  CloseFile(T1); Report('CloseFile');
  Reset(T2); Report('text Reset after CloseFile');
  CloseFile(T2); IOResult;
  Reset(T1); Report('text Reset');
  Reset(T2); Report('text Reset while read');
  CloseFile(T2); IOResult;
  Rewrite(T2); Report('text Rewrite while read');
  CloseFile(T2); IOResult;
  Append(T2); Report('text Append while read');
  CloseFile(T2); IOResult;
  FileMode := 0;
  Reset(B2); Report('typed Reset, FileMode 0, while text read');
  CloseFile(B2); IOResult;
  FileMode := 2;
  Reset(B2); Report('typed Reset, FileMode 2, while text read');
  CloseFile(B2); IOResult;
  CloseFile(T1); IOResult;
  Append(T1); Report('text Append');
  Reset(T2); Report('text Reset while appended');
  CloseFile(T2); IOResult;
  CloseFile(T1); IOResult;
  Reset(B2); Report('typed Reset');
  Reset(T2); Report('text Reset while typed read');
  CloseFile(T2); IOResult;
  CloseFile(B2); IOResult;
  FileMode := 0;
  Reset(B2); Report('typed Reset, FileMode 0');
  FileMode := 2;
  Reset(T2); Report('text Reset while typed read, FileMode 0');
  CloseFile(T2); IOResult;
  Rewrite(T2); Report('text Rewrite while typed read, FileMode 0');
  CloseFile(T2); IOResult;
  CloseFile(B2); IOResult;
  AssignFile(F1, DataName);
  AssignFile(F2, DataName);
  Rewrite(F1); Report('typed Rewrite');
  N := 5;
  Write(F1, N);
  Reset(F2); Report('typed Reset while rewritten');
  CloseFile(F2); IOResult;
  Rewrite(F2); Report('typed Rewrite while rewritten');
  CloseFile(F2); IOResult;
  AssignFile(U2, DataName);
  Reset(U2, 1); Report('untyped Reset while rewritten');
  CloseFile(U2); IOResult;
  AssignFile(T2, DataName);
  Reset(T2); Report('text Reset of the typed file while it is rewritten');
  CloseFile(T2); IOResult;
  CloseFile(F1); IOResult;
  AssignFile(U1, DataName);
  Rewrite(U1, 1); Report('untyped Rewrite');
  Reset(F2); Report('typed Reset while untyped rewritten');
  CloseFile(F2); IOResult;
  CloseFile(U1); IOResult;
  Erase(T1); Report('Erase text');
  Erase(F1); Report('Erase typed');
end.

(* Output:
text Rewrite: 0
text Reset while rewritten: 32
its CloseFile: 103
text Append while rewritten: 32
text Rewrite while rewritten: 32
typed Reset, FileMode 0, while text rewritten: 0
typed Reset, FileMode 2, while text rewritten: 32
CloseFile: 0
text Reset after CloseFile: 0
text Reset: 0
text Reset while read: 0
text Rewrite while read: 32
text Append while read: 32
typed Reset, FileMode 0, while text read: 0
typed Reset, FileMode 2, while text read: 32
text Append: 0
text Reset while appended: 32
typed Reset: 0
text Reset while typed read: 32
typed Reset, FileMode 0: 0
text Reset while typed read, FileMode 0: 0
text Rewrite while typed read, FileMode 0: 0
typed Rewrite: 0
typed Reset while rewritten: 0
typed Rewrite while rewritten: 0
untyped Reset while rewritten: 0
text Reset of the typed file while it is rewritten: 32
untyped Rewrite: 0
typed Reset while untyped rewritten: 0
Erase text: 0
Erase typed: 0
*)
