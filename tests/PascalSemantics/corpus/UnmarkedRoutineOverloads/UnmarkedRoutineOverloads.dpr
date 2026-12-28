program UnmarkedRoutineOverloads;

{$APPTYPE CONSOLE}

// Routines outside types of one name not all declared overload, with their bodies, forward and nested, as dcc64 37.0
// reports them (TO-DO-PAS "Native Pascal: E2267 and E2254 for Routines of One Name Not All overload"): E2267 where the name
// has one routine, not overload, E2254 where it has more, or an overload, and the later one is not, at the later one's
// name on the line of its heading's semicolon; E2004 where an earlier one has its key, on the line of the last directive
// where the earlier one waits for its body and the later one is forward, else of the heading's semicolon. A routine of
// another key is declared all the same, an overload that calls take, and one declared forward waits for its body (E2065).
// dcc64's lines. Written for these checks.

procedure A1; begin end;
procedure A1(X: Integer); begin end;
procedure A2(X: Integer); overload; begin end;
procedure A2(X: string); begin end;
procedure A3(X: Integer); begin end;
procedure A3(X: string); overload; begin end;
procedure A4; begin end;
function A4: Integer; begin Result := 0; end;
procedure A5(X: Integer); begin end;
procedure A5(X: Integer); overload; begin end;
procedure A6; overload; begin end;
procedure A6(X: Integer); overload; begin end;
procedure A6(X: string); begin end;
procedure A7; begin end;
procedure A7; overload; begin end;
procedure A7(X: Integer); begin end;
function A8(X: Integer): Integer; begin Result := 0; end;
function A8(X: string): Integer; begin Result := 0; end;

procedure M1(X: Integer); overload; begin end;
procedure M1(X: string); begin end;
procedure M1(X: Char); begin end;
procedure M2(X: Integer); begin end;
procedure M2(X: string); overload; begin end;
procedure M2(X: Char); begin end;
procedure M3(X: Integer); begin end;
procedure M3(X: string); overload; begin end;
procedure M3(X: Char); overload; begin end;
procedure M4(X: Integer); begin end;
procedure M4(X: string); begin end;
procedure M4(X: Char); begin end;

procedure F1; forward;
procedure F1(X: Integer); forward;
procedure F2(X: Integer); overload; forward;
procedure F2(X: string); forward;
procedure F3(X: Integer); forward;
procedure F3(X: string); overload; forward;
procedure F4; forward;
procedure F4; forward;
procedure F1; begin end;
procedure F2(X: Integer); begin end;
procedure F3(X: Integer); begin end;
procedure F3(X: string); begin end;
procedure F4; begin end;

procedure L1(X: Integer); begin end;
procedure
  L1(X: string);
  overload;
  begin end;
procedure L2(X: Integer); overload; begin end;
procedure
  L2(X: string);
  stdcall;
  begin end;
procedure L3(X: Integer); begin end;
procedure
  L3(X: string)
  ;
  begin end;
procedure L4(X: Integer); begin end;
procedure
  L4
  (X: string);
  stdcall;
  begin end;

procedure R1(X: Integer); overload; begin end;
procedure R1(X: Integer);
  overload; begin end;
procedure R2(X: Integer); begin end;
procedure R2(X: Integer);
  inline; begin end;
procedure R3(X: Integer); overload; forward;
procedure R3(X: Integer);
  overload;
  inline; forward;
procedure R3(X: Integer); begin end;
procedure R4(X: Integer); forward;
procedure R4(X: Integer);
  inline;
  forward;
procedure R4(X: Integer); begin end;

procedure Outer;
  procedure N1; begin end;
  procedure N1(X: Integer); begin end;
  procedure N2(X: Integer); overload; begin end;
  procedure N2(X: string); begin end;
  procedure N3(X: Integer); begin end;
  procedure N3(X: Integer); overload; begin end;
begin
  N1(1);
  N2('a');
end;

procedure G1; begin end;

procedure Outer2;
  procedure G1(X: Integer); begin end;
  procedure G1(X: string); overload; begin end;
begin
  G1('a');
end;

procedure C1(X: Integer); begin end;
procedure C1(X: Int64); begin end;

var
  S: string;

begin
  A1;
  A1(1);
  A2('a');
  A3('a');
  A6('a');
  M1('a');
  M2('ab');
  F1(1);
  F2('a');
  C1(1);
  C1(1.5);
  S := A8('a');
end.
