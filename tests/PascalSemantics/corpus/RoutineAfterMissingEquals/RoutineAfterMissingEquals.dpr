program RoutineAfterMissingEquals;
{ procedure or function where a constant's value is read after its = is missing, as dcc64 37.0 reads it in its probes:
  an anonymous method, a name after its heading read as a directive, E2070 (a function's E2023 where it has no result),
  then "Declaration expected" at a token that starts no declaration nor its block, the tokens from there skipped up to
  one that does, each by its rule for errors close together (P1; the semicolon's left out, P3             ; given, P8(
  the parenthesis's left out); its declarations and block bound as an anonymous method's (E2010 in P8's, Lost9
  undeclared, F4's Result of no type), no E2026 for the constant; the routine named nowhere (P1 and F4 undeclared at
  their calls); after skipped tokens too (X2 ) procedure P2), in a routine's const section too, and the declarations
  after it read on (Y declared, Q a routine). Written for these checks (TO-DO-PAS "Native Pascal: A Routine's Word After
  a Constant's Missing =, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  X1;
procedure P1;
begin
end;
  X2 ) procedure P2;
begin
end;
  X3;
procedure P3             ;
begin
end;
  X4;
function F4: Integer;
begin
  Result := 'a';
end;
  X5;
function F5             : Integer;
begin
  Result := 1;
end;
  X6;
procedure;
begin
end;
  X7;
procedure(A: Integer);
begin
  A := 1;
end;
  X8;
procedure P8(A: Integer);
var
  I: Integer;
begin
  I := 'a';
end;
  X9;
procedure P9; stdcall;
begin
  Lost9 := 1;
end
;
  X10;
function: Integer;
begin
  Result := 1;
end;
  Y = 5;

procedure R;
const
  X11;
procedure P11;
begin
end;
begin
end;

procedure Q;
begin
end;

begin
  P1;
  F4;
  Q;
  R;
  WriteLn(Y);
end.
