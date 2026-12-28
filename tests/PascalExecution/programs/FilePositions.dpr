program FilePositions;
{ FilePos and FileSize, which the compiler compiles itself, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: FilePos and
  FileSize of a const File Parameter"): of a file of any kind given as a var or a const parameter, a typed file's and an
  untyped file's, in records, also in a nested expression and of a record's field; of a file that is not open -1, the
  I/O error 103 left for IOResult under $I- and raised as EInOutError under $I+. Their errors (E2008 for what is no
  file) are tests\PascalSemantics' corpus FilePositionErrors. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TInts = file of Integer;
  TF = file;
  THolder = record
    Tag: Integer;
    F: TInts;
  end;

var
  N: TInts;
  F: TF;
  H: THolder;
  Name: string;
  I, J: Integer;
  L: Int64;

procedure ShowInts(const X: TInts);
begin
  WriteLn('const ints ', FilePos(X), ' of ', FileSize(X), ' ', Eof(X));
end;

procedure ShowVarInts(var X: TInts);
begin
  WriteLn('var ints ', FilePos(X), ' of ', FileSize(X), ' ', Eof(X));
end;

procedure ShowFile(const X: file);
begin
  WriteLn('const file ', FilePos(X), ' of ', FileSize(X), ', left ', FileSize(X) - FilePos(X));
end;

procedure ShowAlias(const X: TF);
begin
  ShowFile(X);
end;

begin
  Name := ParamStr(0) + '.dat';
  AssignFile(N, Name);
  Rewrite(N);
  for I := 1 to 6 do
  begin
    J := I * 11;
    Write(N, J);
  end;
  ShowInts(N);
  Seek(N, 2);
  ShowInts(N);
  ShowVarInts(N);
  Read(N, I);
  WriteLn('read ', I, ' at ', FilePos(N));
  CloseFile(N);

  AssignFile(F, Name);
  Reset(F, 8);
  ShowFile(F);
  Seek(F, 1);
  ShowAlias(F);
  CloseFile(F);

  AssignFile(H.F, Name);
  Reset(H.F);
  Seek(H.F, FileSize(H.F) - 1);
  Read(H.F, I);
  WriteLn('H.F last ', I, ' at ', FilePos(H.F), ' of ', FileSize(H.F));
  CloseFile(H.F);

  {$I-}
  L := FilePos(F);
  WriteLn('closed ', L, ' ', IOResult);
  L := FileSize(N);
  WriteLn('closed ', L, ' ', IOResult);
  {$I+}
  try
    WriteLn(FilePos(F));
  except
    on E: EInOutError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    ShowInts(N);
  except
    on E: EInOutError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  Erase(F);
end.

(* Output:
const ints 6 of 6 TRUE
const ints 2 of 6 FALSE
var ints 2 of 6 FALSE
read 33 at 3
const file 0 of 3, left 3
const file 1 of 3, left 2
H.F last 66 at 6 of 6
closed -1 103
closed -1 103
EInOutError: I/O error 103
const ints EInOutError: I/O error 103
*)
