program ProcedureCallsInLists;

{ A procedure's call as an element of a bracketed list (TO-DO-PAS "Native Pascal: E2010 After E2251 of a Procedure's Name
  in a Bracketed List"), as dcc64 37.0 reports it: a procedure's name of two overloads called without arguments, after its
  E2251, and a call written so, P(), are no value there: E2010 naming a dynamic or an open array's element type, a
  procedural one too, and 'procedure, untyped pointer or untyped parameter'; a set's list's after an element of an ordinal
  type the same, naming that type as the list's; as a set's first, the set's type and 'Set', beside in the value's type;
  in an array of const E2150. An open array of a procedural type takes the name of the overloads as its value. }

{$APPTYPE CONSOLE}

type
  TSet = set of Byte;
  TPP = procedure;
  TPN = procedure(N: Integer);

  TC = class
    procedure Q; overload;
    procedure Q(N: Integer = 1); overload;
  end;

procedure TC.Q; begin end;
procedure TC.Q(N: Integer); begin end;

procedure P; overload; begin end;
procedure P(N: Integer = 1); overload; begin end;
procedure P0; begin end;
procedure TakeA(const A: array of Integer); begin end;
procedure TakeS(S: TSet); begin end;
procedure TakeD(A: TArray<Integer>); begin end;
procedure TakeAP(A: TArray<TPP>); begin end;
procedure TakeOP(const A: array of TPP); begin end;
procedure TakeC(const A: array of const); begin end;

procedure Overloads;
var
  A: TArray<Integer>;
  S: TSet;
  AP: TArray<TPP>;
  AN: TArray<TPN>;
  C: TC;
begin
  S := [P];
  A := [P];
  AP := [P];
  AN := [P];
  TakeS([P]);
  TakeD([P]);
  TakeA([P]);
  TakeAP([P]);
  TakeOP([P]);
  TakeC([P]);
  A := [1, P];
  S := [1, P];
  A := [C.Q];
  S := [C.Q];
  if 1 in [P] then WriteLn;
  S := [1..P];
  A := A + [P];
end;

procedure Calls;
var
  A: TArray<Integer>;
  S: TSet;
  AP: TArray<TPP>;
begin
  S := [P0()];
  A := [P0()];
  AP := [P0()];
  TakeS([P0()]);
  TakeD([P0()]);
  TakeA([P0()]);
  TakeAP([P0()]);
  TakeOP([P0()]);
  TakeC([P0()]);
  A := [1, P0()];
  S := [1, P0()];
  if 1 in [P0()] then WriteLn;
  S := [1..P0()];
end;

begin
  Overloads;
  Calls;
end.
