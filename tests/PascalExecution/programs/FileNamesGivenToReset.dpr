program FileNamesGivenToReset;
{ Reset and Rewrite given a file's name, and an untyped file's record size and a value after it, and FilePos and FileSize
  of the Integer type, as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: FilePos's and FileSize's Type and Reset's
  Extra Arguments, as dcc64"): Reset(F, Name) and Rewrite(F, Name) of an untyped or a typed file assign it the name
  first, a string's, a PChar's or a Variant's, an untyped file's record size after it; Reset(F, Size, X) of an untyped
  file opens it of that record size, X not read (Side not called); FilePos and FileSize choose an Integer's overload.
  Their errors are tests\PascalSemantics' corpus ResetArgumentErrors. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  F: file;
  N: file of Integer;
  Name, Other: string;
  V: Variant;
  I, K: Integer;

function Side: Integer;
begin
  WriteLn('side');
  Result := 3;
end;

procedure Show(X: Integer); overload;
begin
  WriteLn('Integer ', X);
end;

procedure Show(X: Int64); overload;
begin
  WriteLn('Int64 ', X);
end;

begin
  Name := ParamStr(0) + '.dat';
  Other := ParamStr(0) + '.two';
  AssignFile(N, Name);
  Rewrite(N);
  for I := 1 to 10 do
    Write(N, I);
  CloseFile(N);

  AssignFile(F, Other);
  Reset(F, Name, 4);
  WriteLn('named, 4: ', FileSize(F), ' at ', FilePos(F));
  CloseFile(F);
  Reset(F);
  WriteLn('again: ', FileSize(F));
  CloseFile(F);
  Reset(F, 8, 99);
  WriteLn('8 then 99: ', FileSize(F));
  CloseFile(F);
  Reset(F, 4, Side);
  Seek(F, 2);
  BlockRead(F, K, 1);
  WriteLn('4 then Side: ', FileSize(F), ', read ', K);
  CloseFile(F);
  Reset(F, PChar(Name), 20);
  WriteLn('PChar, 20: ', FileSize(F));
  CloseFile(F);
  V := Name;
  Reset(F, V, 2);
  WriteLn('Variant, 2: ', FileSize(F));
  Show(FilePos(F));
  Show(FileSize(F));
  CloseFile(F);

  AssignFile(N, Other);
  Reset(N, Name);
  Seek(N, 9);
  Read(N, K);
  WriteLn('typed: ', FileSize(N), ', last ', K);
  CloseFile(N);

  Rewrite(F, Other, 2);
  K := 7;
  BlockWrite(F, K, 2);
  WriteLn('rewritten: ', FileSize(F));
  CloseFile(F);
  Erase(F);
  AssignFile(F, Name);
  Erase(F);
end.

(* Output:
named, 4: 10 at 0
again: 0
8 then 99: 5
4 then Side: 10, read 3
PChar, 20: 2
Variant, 2: 20
Integer 0
Integer 20
typed: 10, last 10
rewritten: 2
*)
