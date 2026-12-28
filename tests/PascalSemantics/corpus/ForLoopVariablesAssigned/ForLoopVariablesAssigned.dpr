program ForLoopVariablesAssigned;
{ The variable of a for-in loop, and of a for loop, assigned in the loop's body, which dcc64 37.0 refuses (TO-DO-PAS "Native
  Pascal: E2081 for an Assignment to a For-In Loop's Variable"): an assignment, Inc and Dec, a record element's field, of an
  inline variable or one declared before, an array's, a string's and an enumerator's, E2081; given to a var or an out
  parameter W1015, to a const one nothing; assigned in an anonymous method inside the loop E2064; another loop's variable
  assigned from it, or a variable after the loop, nothing. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.SysUtils, System.Generics.Collections;

type
  TRec = record
    F: Integer;
  end;

procedure TakeVar(var X: Integer);
begin
end;

procedure Test;
var
  B: TArray<Integer>;
  Y: Integer;
  S: string;
  C: Char;
  L: TList<Integer>;
  I: Integer;
begin
  B := [1, 2];
  for var X in B do
    X := X + 1;
  for Y in B do
    Y := 0;
  for var X in B do
  begin
    Inc(X);
    TakeVar(X);
  end;
  for C in S do
    C := 'a';
  L := TList<Integer>.Create;
  for var Z in L do
    Z := 1;
  for I := 1 to 2 do
    I := 3;
  for var X in B do
    WriteLn(X);
  Y := 5;
end;

procedure TakeOut(out X: Integer);
begin
  X := 0;
end;

procedure TakeConst(const X: Integer);
begin
end;

procedure Test2;
var
  B: TArray<Integer>;
  R: TArray<TRec>;
  Y: Integer;
  P: TProc;
begin
  B := [1, 2];
  for var X in B do
  begin
    Dec(X, 2);
    TakeOut(X);
    TakeConst(X);
  end;
  for var Q in R do
    Q.F := 1;
  for var X in B do
    for var W in B do
      W := X;
  for Y in B do
    P := procedure begin Y := 1; end;
  for var X in B do
    Y := X;
  Y := 0;
end;

begin
  Test;
  Test2;
end.
