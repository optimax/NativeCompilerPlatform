program PlainProcedureNamesInLists;

{ A procedure's name that is not overloaded, alone as an element of a bracketed list (TO-DO-PAS "Native Pascal: A Plain
  Procedure's Name Alone in a Bracketed List"), as dcc64 37.0 takes it: a procedural element type's value, E2009 or E2010
  where the type does not take it; a dynamic array's other element type E2010 naming it 'Procedure' ('Procedure of
  object' for a method), a for-in list's without a range the same, naming the loop's variable's type; an open array's
  its call, E2010 'procedure, untyped pointer or untyped parameter', E2035 for one of parameters; a set's its call, the
  set's type and 'Set' as the first, the list's type after an ordinal, E2001 beside in; an array of const's E2150. }

{$APPTYPE CONSOLE}

type
  TSet = set of Byte;
  TPP = procedure;
  TPN = procedure(N: Integer);
  TFI = function: Integer;
  TMP = procedure of object;

  TC = class
    procedure M0;
    procedure M1(N: Integer);
    class procedure CM0;
    class procedure SM0; static;
  end;

procedure TC.M0; begin end;
procedure TC.M1(N: Integer); begin end;
class procedure TC.CM0; begin end;
class procedure TC.SM0; begin end;

procedure P0; begin end;
procedure P1(N: Integer); begin end;
function F0: Integer; begin Result := 0 end;
procedure TakeA(const A: array of Integer); begin end;
procedure TakeS(S: TSet); begin end;
procedure TakeD(A: TArray<Integer>); begin end;
procedure TakeAP(A: TArray<TPP>); begin end;
procedure TakeAN(A: TArray<TPN>); begin end;
procedure TakeOP(const A: array of TPP); begin end;
procedure TakeON(const A: array of TPN); begin end;
procedure TakeC(const A: array of const); begin end;

procedure Lists;
var
  A: TArray<Integer>;
  S: TSet;
  AP: TArray<TPP>;
  AN: TArray<TPN>;
  AM: TArray<TMP>;
  AF: TArray<TFI>;
  C: TC;
begin
  A := [P0];
  A := [1, P0];
  S := [P0];
  S := [1, P0];
  AP := [P0];
  AN := [P0];
  AM := [P0];
  TakeS([P0]);
  TakeD([P0]);
  TakeA([P0]);
  TakeA([1, P0]);
  TakeAP([P0]);
  TakeOP([P0]);
  TakeC([P0]);
  if 1 in [P0] then WriteLn;
  S := [1..P0];
  A := A + [P0];
  A := [P0] + A;
  A := [C.M0];
  S := [C.M0];
  AM := [C.M0];
  AP := [C.M0];
  A := [TC.CM0];
  A := [TC.SM0];
  AP := [TC.SM0];
  A := [F0];
  S := [F0];
  AF := [P0];
  AF := [F0];
  AN := [P1];
  TakeAN([P0]);
  TakeON([P0]);
  TakeAP([C.M0]);
  TakeD([1, P0]);
  TakeS([1, P0]);
  A := [F0, P0];
  S := [P0, P0];
end;

procedure WithParameters;
var
  A: TArray<Integer>;
  S: TSet;
  C: TC;
begin
  A := [P1];
  S := [P1];
  S := [1, P1];
  TakeA([P1]);
  TakeD([P1]);
  TakeS([P1]);
  A := [C.M1];
end;

procedure Loops;
var
  X: Integer;
  B: Byte;
  T: string;
  C: Char;
begin
  for X in [P0] do WriteLn(X);
  for B in [P0] do WriteLn(B);
  for T in [P0] do WriteLn(T);
  for C in [P0] do WriteLn(C);
  for X in [1, P0] do WriteLn(X);
  for C in ['a', P0] do WriteLn(C);
  for T in ['ab', P0] do WriteLn(T);
end;

begin
  Lists;
  WithParameters;
  Loops;
end.
