program FileKeyword;
{ The reserved word file in an expression, the untyped file type, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: The
  file Keyword in an Expression"): SizeOf(file), in a constant and an array's bound too, the size of every file type and
  of TFileRec; IsManagedType, HasWeakRef and GetTypeKind of it; and file(X), a typecast of a file of any type or of a
  TFileRec to the untyped file, a place AssignFile, Rewrite, Reset, BlockWrite, BlockRead and a var parameter take, and a
  const parameter's value. TypeInfo(file) is E2134, tests\PascalSemantics' corpus SystemFileErrors. }
{$APPTYPE CONSOLE}

const
  FileSize2 = 2 * SizeOf(file);

type
  TF = file;
  TInts = file of Integer;
  TBytes = array[0..SizeOf(file) - 1] of Byte;
  THolder = record
    Tag: Integer;
    F: TInts;
  end;

var
  F: file;
  T: TF;
  N: TInts;
  H: THolder;
  R: TFileRec;
  Name: string;
  Buffer: array[0..7] of Byte;
  I, Done: Integer;

procedure Open(var X: file; Size: Integer);
begin
  Reset(X, Size);
  Write(' records of ', Size, ': ', FileSize(X));
end;

procedure Show(const X: file);
begin
  WriteLn(' const ', SizeOf(X) = SizeOf(file));
end;

begin
  Name := ParamStr(0) + '.dat';
  WriteLn(SizeOf(file) = SizeOf(F), ' ', SizeOf(file) = SizeOf(TF), ' ', SizeOf(file) = SizeOf(System.file), ' ',
    SizeOf(file) = SizeOf(&file), ' ', SizeOf(file) = SizeOf(TInts), ' ', SizeOf(FILE) = SizeOf(TFileRec));
  WriteLn(FileSize2 = 2 * SizeOf(TFileRec), ' ', SizeOf(TBytes) = SizeOf(file), ' ', SizeOf(THolder) = 8 + SizeOf(file),
    ' ', SizeOf( file ) + 1 = SizeOf(F) + 1);
  WriteLn(IsManagedType(file), ' ', HasWeakRef(file), ' ', Ord(GetTypeKind(file)));

  AssignFile(file(N), Name);
  Rewrite(file(N), 1);
  for I := 0 to 7 do
    Buffer[I] := I + 10;
  BlockWrite(file(N), Buffer, 8);
  Write('Written:');
  Show(file(N));
  CloseFile(N);

  AssignFile(file(H.F), Name);
  Write('H.F');
  Open(file(H.F), 2);
  BlockRead(file(H.F), Buffer, 1, Done);
  WriteLn(', read ', Done, ': ', Buffer[0], ' ', Buffer[1]);
  CloseFile(H.F);

  AssignFile(T, Name);
  Write('T');
  Open(file(T), 4);
  Show(file(T));
  CloseFile(T);

  AssignFile(file(R), Name);
  Write('R');
  Open(file(R), 1);
  Show(file(R));
  CloseFile(file(R));
  AssignFile(F, Name);
  Erase(file(F));
end.

(* Output:
TRUE TRUE TRUE TRUE TRUE TRUE
TRUE TRUE TRUE TRUE
FALSE FALSE 0
Written: const TRUE
H.F records of 2: 4, read 1: 10 11
T records of 4: 2 const TRUE
R records of 1: 8 const TRUE
*)
