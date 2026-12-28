program FilesInRecords;
{ Files in records and arrays (TO-DO-PAS "Native Pascal: Files in Records and Arrays"): a record's text file, of a
  global record and a local one and passed in its record by var, a static array of text files, a record's typed file
  with Seek and FileSize, and an untyped file in an array with BlockRead, each laid out as the System unit's TFileRec,
  written, read back and erased; SizeOf of the record and the array is their parts'. }
type
  TLog = record
    Name: string;
    Lines: Integer;
    F: Text;
  end;

  TStore = record
    Count: Integer;
    Data: file of Integer;
  end;

var
  Log: TLog;
  Pair: array[1..2] of Text;
  Store: TStore;
  Raw: array[0..0] of file;
  Base, Line: string;
  I, N, Got: Integer;
  Bytes: array[0..3] of Byte;

procedure Note(var Target: TLog; const S: string);
begin
  WriteLn(Target.F, S);
  Inc(Target.Lines);
end;

procedure Show(var F: Text);
var
  S: string;
begin
  while not Eof(F) do
  begin
    ReadLn(F, S);
    WriteLn('  ', S);
  end;
end;

procedure LocalRecord;
var
  Local: TLog;
begin
  Local.Name := Base + '.local.txt';
  AssignFile(Local.F, Local.Name);
  Reset(Local.F);
  ReadLn(Local.F, Line);
  CloseFile(Local.F);
  Erase(Local.F);
  WriteLn('a local record read: ', Line);
end;

begin
  Base := ParamStr(0);
  Log.Name := Base + '.log.txt';
  Log.Lines := 0;
  AssignFile(Log.F, Log.Name);
  Rewrite(Log.F);
  Note(Log, 'first');
  Note(Log, 'second');
  CloseFile(Log.F);
  WriteLn('the record wrote ', Log.Lines, ' lines');
  Reset(Log.F);
  Show(Log.F);
  CloseFile(Log.F);
  Erase(Log.F);

  for I := 1 to 2 do
  begin
    AssignFile(Pair[I], Base + '.pair' + Chr(Ord('0') + I) + '.txt');
    Rewrite(Pair[I]);
  end;
  for I := 1 to 2 do
    WriteLn(Pair[I], 'file ', I, ' of the array');
  for I := 1 to 2 do
  begin
    CloseFile(Pair[I]);
    Reset(Pair[I]);
    ReadLn(Pair[I], Line);
    WriteLn(Line);
    CloseFile(Pair[I]);
    Erase(Pair[I]);
  end;

  AssignFile(Store.Data, Base + '.store.dat');
  Rewrite(Store.Data);
  for I := 1 to 5 do
  begin
    N := I * I;
    Write(Store.Data, N);
  end;
  Store.Count := FileSize(Store.Data);
  CloseFile(Store.Data);
  Reset(Store.Data);
  Seek(Store.Data, 3);
  Read(Store.Data, N);
  CloseFile(Store.Data);
  WriteLn('the typed file holds ', Store.Count, ' integers, the fourth ', N);

  AssignFile(Raw[0], Base + '.store.dat');
  Reset(Raw[0], 1);
  BlockRead(Raw[0], Bytes, 4, Got);
  CloseFile(Raw[0]);
  Erase(Raw[0]);
  WriteLn('the untyped file read ', Got, ' bytes: ', Bytes[0], ' ', Bytes[1]);

  AssignFile(Log.F, Base + '.local.txt');
  Rewrite(Log.F);
  WriteLn(Log.F, 'what the global record wrote');
  CloseFile(Log.F);
  LocalRecord;

  WriteLn('SizeOf(Pair) = 2 * SizeOf(Text): ', SizeOf(Pair) = 2 * SizeOf(Text));
  WriteLn('SizeOf(TLog) = 16 + SizeOf(Text): ', SizeOf(TLog) = 16 + SizeOf(Text));
end.
(* Output:
the record wrote 2 lines
  first
  second
file 1 of the array
file 2 of the array
the typed file holds 5 integers, the fourth 16
the untyped file read 4 bytes: 1 0
a local record read: what the global record wrote
SizeOf(Pair) = 2 * SizeOf(Text): TRUE
SizeOf(TLog) = 16 + SizeOf(Text): TRUE
*)
