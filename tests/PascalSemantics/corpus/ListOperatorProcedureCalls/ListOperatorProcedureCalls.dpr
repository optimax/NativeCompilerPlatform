program ListOperatorProcedureCalls;

{ A bracketed list whose first element is a procedure's call or its name, no value, beside another list's operator or alone
  (TO-DO-PAS "Native Pascal: A Procedure in a Bracketed List Beside Another List's Operator"), as dcc64 37.0 reports it:
  beside + - * or a comparison with a set or another list, E2010 naming the other's element type (a list's 'Integer', a set's
  'Byte', an enumeration's) and 'procedure, untyped pointer or untyped parameter', in the operands' order; a later element of
  an ordinal type in the list, E2010 naming the call and that element's type, wherever the list stands; a later procedure's
  call or name after an ordinal one E2010 naming that one's type and the call; a procedure of parameters E2035. }

{$APPTYPE CONSOLE}

type
  TSet = set of Byte;
  TColor = (Red, Green, Blue);
  TColors = set of TColor;

procedure P0; begin end;
procedure P1(N: Integer); begin end;
procedure TakeS(S: TSet); begin end;

procedure Compared;
var
  S: TSet;
  CS: TColors;
  B: Boolean;
begin
  if [1] = [P0()] then WriteLn;
  if [1] = [P0] then WriteLn;
  if [P0] = [1] then WriteLn;
  if [1] <> [P0] then WriteLn;
  if [1] <= [P0] then WriteLn;
  if [1] >= [P0] then WriteLn;
  B := [1] = [P0];
  B := [P0] <> S;
  if S = [P0] then WriteLn;
  if [P0] = S then WriteLn;
  if CS = [P0] then WriteLn;
  if [Red] = [P0] then WriteLn;
  if S * [P0()] = [] then WriteLn;
  if [1] = [2, P0] then WriteLn;
  if [2, P0] = [1] then WriteLn;
  if [P0, 2] = [1] then WriteLn;
  if [1] = [P0, 2] then WriteLn;
  if [P0, 2] = S then WriteLn;
  if [1] = [P1] then WriteLn;
  if [P1] = [1] then WriteLn;
end;

procedure Joined;
var
  S: TSet;
begin
  S := [P0] + [1];
  S := [P0()] + [1];
  S := [P0] - [1];
  S := [P0] + S;
  S := [1] + [P0()];
  S := S + [P0()];
  S := S - [P0()];
  S := [P0, 2] + [1];
  S := [1] + [P0(), 2];
end;

procedure Alone;
var
  S: TSet;
begin
  S := [P0, 2];
  S := [P0, 2, P0];
  S := [P0(), 2];
  S := [P0, Green];
  S := [P1, 2];
  S := [P0()];
  TakeS([P0, 2]);
  if 1 in [P0(), 2] then WriteLn;
end;

begin
  Compared;
  Joined;
  Alone;
end.
