program HintedNameBeforeDot;

{ A hinted variable's, typed constant's or function's name before a dot, as dcc64 37.0 warns of it (TO-DO-PAS "Native
  Pascal: The Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint Directives, as dcc64"): twice
  (a record's field read or written, a class's field and method, a field through a pointer without ^, a string's helper,
  a function's result's field), each name on the line; once alone, indexed, after ^, in parentheses, after the unit's
  name and in a with statement. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TIn = record X: Integer; end;
  TP = record A, B: Integer; R: TIn; end;
  PP = ^TP;
  TC = class F: Integer; end;
  TArr = array[0..1] of Integer;

var
  V: TP platform;
  O: TC platform;
  P: PP platform;
  S: string platform;
  AR: TArr deprecated;
  I: Integer platform;
  T: TC;

const
  C: TP = (A: 1; B: 2) platform;

function G: TP; platform;
begin
  Result.A := 1;
end;

begin
  V.A := 0;
  V.B := 1;
  Writeln(V.A);
  Writeln(C.A);
  Writeln(V.A, V.B);
  O := TC.Create;
  Writeln(O.F);
  O.Free;
  Writeln(V.R.X);
  New(P);
  P^.A := 2;
  Writeln(P.A);
  S := 'x';
  Writeln(S.Length);
  Writeln(G.A);
  Writeln(HintedNameBeforeDot.V.A);
  T := TC.Create;
  T.Free;
  Writeln((V).A);
  AR[0] := 1;
  Writeln(AR[0]);
  I := 3;
  Writeln(I);
  with V do Writeln(A);
  Writeln(V.A + C.B);
end.
