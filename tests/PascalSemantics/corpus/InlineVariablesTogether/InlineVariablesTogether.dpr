program InlineVariablesTogether;

{ Variables given one value together (TO-DO-PAS "Native Pascal: E2196 for Inline Variables Initialized Together"): an
  inline variable statement of two or more names with a value, its type given or not, is E2196, and so is a var
  section's declaration of two or more global variables with a value; a routine's var section's variable with a value is
  E2195, one or more; the value's own errors are not reported, and the variables are of its type where none is given, as
  dcc64 37.0 reports them; one global variable with a value is checked as ever. }

{$APPTYPE CONSOLE}

var
  GA, GB: Integer = 5;
  GC, GD: Integer = 'x';
  GE, GF: string = Missing1;
  GG: Integer = 'y';
  GH: Integer = 4;

procedure Locals;
var
  L: Integer = 6;
  M: Integer = 'z';
  N, O: Integer = 3;
  P: string = Missing2;
begin
  Writeln(L, M, N, O, P);
end;

procedure Inlines;
begin
  var A, B := 5;
  var C, D: Integer := 6;
  var E, F: Integer := 'q';
  var G, H := Missing3;
  var I, J, K := 1.5;
  var S1, S2: string := 'x';
  var X := 7;
  var Y: Integer := 8;
  A := 'r';
  C := 's';
  Writeln(A, B, C, D, E, F, G, H, I, J, K, S1, S2, X, Y);
end;

begin
  var M1, M2 := 2;
  var P1, P2: string := 'p';
  Writeln(M1, M2, P1, P2, GA, GB, GC, GD, GE, GF, GG, GH);
  Locals;
  Inlines;
end.
