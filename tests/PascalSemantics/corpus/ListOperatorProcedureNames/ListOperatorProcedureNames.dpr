program ListOperatorProcedureNames;

{ A procedure's name in a bracketed list beside a set operator or in's (TO-DO-PAS "Native Pascal: A Procedure in a
  Bracketed List Beside Another List's Operator"), as dcc64 37.0 takes it: uncalled. As the right operand of + - * of
  sets, a first element (or a range's low bound) E2001, a later one E2010 naming the first's type and 'Procedure', a method
  and one of parameters too, the run-time library's by its name; a range's high bound its call. As in's right operand, and
  in a sum of lists that is in's right operand, read as one list, the same; a procedure's call later there E2010 naming
  the call. As the right operand of - or * of a list that is itself the right operand of in or of + -, E2015. A dynamic
  array's join E2010 naming the element type and 'Procedure'. }

{$APPTYPE CONSOLE}

type
  TSet = set of Byte;
  TColor = (Red, Green, Blue);
  TColors = set of TColor;

  TC = class
    procedure M0;
    procedure M1(N: Integer);
  end;

procedure TC.M0; begin end;
procedure TC.M1(N: Integer); begin end;

procedure P0; begin end;
procedure P1(N: Integer); begin end;
function F0: Integer; begin Result := 0 end;
procedure TakeS(S: TSet); begin end;

procedure Joined;
var
  S: TSet;
  CS: TColors;
  C: TC;
begin
  S := [1] + [P0];
  S := [1] - [P0];
  S := [1] * [P0];
  S := [1] + [2, P0];
  S := [1] + [P0, 2];
  S := [1, 2] + [P0];
  S := S + [P0];
  S := S - [P0];
  S := S * [P0];
  S := [1] + [P0] + [2];
  S := [1] + [2] + [P0];
  S := [1] + [2] + [3, P0];
  S := [1] + [P0] - [2];
  S := ([1] + [P0]);
  S := [1] + [C.M0];
  S := [1] + [2, C.M0];
  S := [1] + [P1];
  S := [1] + [2, P1];
  S := [1] + [TC.M0];
  S := [1] + [Randomize];
  S := [1] + [2, Randomize];
  S := [1] + [P0..2];
  S := [1] + [2, P0..3];
  S := [1] + [2..P0];
  S := [1] + [2, P0()];
  S := [1] + [P0, P0];
  S := [1] + [F0];
  S := [1] - ([2] * [P0]);
  CS := [Red] + [P0];
  CS := [Red] + [Green, P0];
  TakeS([1] + [P0]);
  TakeS([1] + [2, P0]);
end;

procedure Compared;
var
  S: TSet;
  B: Boolean;
begin
  if [1] + [P0] = S then WriteLn;
  if S = [1] + [P0] then WriteLn;
  if S <= [1] + [P0] then WriteLn;
  B := [1] + [P0] <> [];
end;

procedure InSets;
var
  S: TSet;
begin
  if 1 in [P0, 2] then WriteLn;
  if 1 in [2, P0] then WriteLn;
  if 1 in [2, Randomize] then WriteLn;
  if 1 in [1] + [P0] then WriteLn;
  if 1 in [1] + [P0, 2] then WriteLn;
  if 1 in [1] + [2, P0] then WriteLn;
  if 1 in [1] + [P1] then WriteLn;
  if 1 in [1] + [P0] + [2] then WriteLn;
  if 1 in [P0] + [1] then WriteLn;
  if 1 in [] + [P0] then WriteLn;
  if 1 in [1] + [P0()] then WriteLn;
  if 1 in [1] + [P0(), 2] then WriteLn;
  if 1 in S + [P0] then WriteLn;
  if 1 in S - [P0] then WriteLn;
  if 1 in ([1] + [P0]) then WriteLn;
  if 1 in ([1] - [P0]) then WriteLn;
  if Red in [Green, P0] then WriteLn;
  WriteLn(1 in [1] + [P0]);
end;

procedure Untyped;
var
  S: TSet;
begin
  if 1 in [1] - [P0] then WriteLn;
  if 1 in [1] * [P0] then WriteLn;
  S := [1] + [2] * [P0];
  S := [1] - [2] * [P0];
end;

procedure Arrays;
var
  A: TArray<Integer>;
  C: TC;
begin
  A := [1, 2] + [P0];
  A := [P0] + [1, 2];
  A := [1] + [P0()];
  A := [1, 2] + [C.M0];
  A := [1] + [P0, 2];
  A := [1] + [2, P0];
end;

begin
  Joined;
  Compared;
  InSets;
  Untyped;
  Arrays;
end.
