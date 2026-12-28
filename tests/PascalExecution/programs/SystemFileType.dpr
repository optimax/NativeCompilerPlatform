program SystemFileType;
{ System.file, the reserved word file after the unit System's name, as a type: the untyped file type, as dcc64 37.0 takes
  it (TO-DO-PAS "Native Pascal: System.file as the Untyped File Type"): a variable written and read back with AssignFile,
  Rewrite and Reset of a record size, BlockWrite and BlockRead, FileSize, FilePos, Seek and Eof, and erased; an alias of it,
  &file, a record's field, a static array's and a dynamic array's element and a pointer's target; one type with file and
  with TF = file wherever they are written, so that a var parameter of each takes a variable of each, and a const one too;
  SizeOf of each that of file. Its errors (an assignment, a comparison, TypeInfo) are tests\PascalSemantics' corpus
  SystemFileErrors. }
{$APPTYPE CONSOLE}

type
  TF = System.file;
  TPlain = file;
  PF = ^System.file;
  THolder = record
    Tag: Integer;
    F: System.file;
  end;
  TFiles = array of System.file;

var
  F: System.file;
  K: file;
  T: TF;
  L: TPlain;
  E: &file;
  H: THolder;
  A: array[0..1] of System.file;
  D: TFiles;
  Q: PF;
  Name: string;
  Buffer: array[0..15] of Byte;
  I, Done: Integer;

procedure TakeFile(var X: file);
begin
  Write(' file ', FileSize(X));
end;

procedure TakeSystem(var X: System.file);
begin
  Write(' System.file ', FileSize(X));
end;

procedure TakeAlias(var X: TF);
begin
  Write(' TF ', FileSize(X));
end;

procedure TakePlain(var X: TPlain);
begin
  Write(' TPlain ', FileSize(X));
end;

procedure TakeConst(const X: System.file);
begin
  WriteLn(' const');
end;

procedure TakeAll(var X: System.file);
begin
  TakeFile(X);
  TakeSystem(X);
  TakeAlias(X);
  TakePlain(X);
  TakeConst(X);
end;

begin
  Name := ParamStr(0) + '.dat';
  WriteLn(SizeOf(System.file) = SizeOf(K), ' ', SizeOf(TF) = SizeOf(K), ' ', SizeOf(E) = SizeOf(K), ' ',
    SizeOf(THolder) = 8 + SizeOf(K), ' ', SizeOf(A) = 2 * SizeOf(K), ' ', SizeOf(Q^) = SizeOf(K), ' ', SizeOf(PF));
  AssignFile(F, Name);
  Rewrite(F, 1);
  for I := 0 to 15 do
    Buffer[I] := I * 3;
  BlockWrite(F, Buffer, 16);
  WriteLn('Wrote ', FileSize(F), ' at ', FilePos(F));
  CloseFile(F);
  Reset(F, 4);
  BlockRead(F, Buffer, 2, Done);
  WriteLn('Read ', Done, ' records of 4: ', Buffer[0], ' ', Buffer[7], ' at ', FilePos(F));
  Seek(F, 3);
  BlockRead(F, Buffer, 1);
  WriteLn('The fourth: ', Buffer[0], ' ', Buffer[3], ' ', Eof(F));
  Write('F:');
  TakeAll(F);
  CloseFile(F);

  AssignFile(K, Name);
  Reset(K, 2);
  Write('K:');
  TakeAll(K);
  CloseFile(K);
  AssignFile(T, Name);
  Reset(T, 8);
  Write('T:');
  TakeAll(T);
  CloseFile(T);
  AssignFile(L, Name);
  Reset(L, 16);
  Write('L:');
  TakeAll(L);
  CloseFile(L);
  AssignFile(E, Name);
  Reset(E, 1);
  Write('E:');
  TakeAll(E);
  CloseFile(E);

  AssignFile(H.F, Name);
  Reset(H.F, 1);
  BlockRead(H.F, Buffer, 5);
  Write('H.F:');
  TakeAll(H.F);
  CloseFile(H.F);
  AssignFile(A[1], Name);
  Reset(A[1]);
  Write('A[1]:');
  TakeAll(A[1]);
  CloseFile(A[1]);
  SetLength(D, 2);
  AssignFile(D[0], Name);
  Reset(D[0], 4);
  Write('D[0]:');
  TakeAll(D[0]);
  CloseFile(D[0]);
  New(Q);
  AssignFile(Q^, Name);
  Reset(Q^, 1);
  Write('Q^:');
  TakeAll(Q^);
  CloseFile(Q^);
  Dispose(Q);
  Erase(F);
end.

(* Output:
TRUE TRUE TRUE TRUE TRUE TRUE 8
Wrote 16 at 16
Read 2 records of 4: 0 21 at 2
The fourth: 36 45 TRUE
F: file 4 System.file 4 TF 4 TPlain 4 const
K: file 8 System.file 8 TF 8 TPlain 8 const
T: file 2 System.file 2 TF 2 TPlain 2 const
L: file 1 System.file 1 TF 1 TPlain 1 const
E: file 16 System.file 16 TF 16 TPlain 16 const
H.F: file 16 System.file 16 TF 16 TPlain 16 const
A[1]: file 0 System.file 0 TF 0 TPlain 0 const
D[0]: file 4 System.file 4 TF 4 TPlain 4 const
Q^: file 16 System.file 16 TF 16 TPlain 16 const
*)
