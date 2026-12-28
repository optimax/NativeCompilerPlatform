program WriteWidths;

{ Write's widths, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Write Width of -1"): a width of -1, given as a
  constant or a variable, is 0, as any negative width, not the 23 characters of a real written without a width
  (123.456:-1 1.2E+0002), NaN's and the infinities' too; a real's, a Currency's and a Comp's without one are those of
  :23; a negative width pads no other value; negative decimals are scientific notation; an Int64 width is cut to its 32
  bits, a Cardinal's $FFFFFFFF is -1; to the console, a string and a text file. }

{$APPTYPE CONSOLE}

uses
  Math;

var
  X, Z: Double;
  F: Single;
  C: Currency;
  P: Comp;
  W, M, D: Integer;
  S: string;
  I: Integer;
  B: Boolean;
  Ch: Char;
  U: UInt64;
  A: AnsiString;
  Big: Int64;
  Card: Cardinal;
  T: TextFile;
  Name, Line: string;

begin
  W := -1;
  M := -5;
  D := -1;
  Z := 0;
  X := 123.456;
  WriteLn('[', X, '][', X:23, '][', X:W, '][', X:-1, '][', X:M, '][', X:0, '][', X:W:2, '][', X:W:D, '][', X:12:D, '][', X:-1:-1, ']');
  X := -1 / 3;
  WriteLn('[', X, '][', X:23, '][', X:W, '][', X:-1, '][', X:W:3, ']');
  WriteLn('[', NaN, '][', NaN:23, '][', NaN:W, '][', NaN:-1, '][', NaN:M, '][', NaN:0, '][', NaN:W:2, '][', NaN:2:1, ']');
  WriteLn('[', Infinity, '][', Infinity:W, '][', NegInfinity:-1, '][', NegInfinity:M:2, ']');
  WriteLn('[', -Z, '][', -Z:23, '][', -Z:W, '][', Z:W:1, ']');
  F := 0.1;
  WriteLn('[', F, '][', F:23, '][', F:W, '][', F:W:2, ']');
  C := 12.5;
  WriteLn('[', C, '][', C:23, '][', C:W, '][', C:-1, '][', C:M, '][', C:W:2, '][', C:0, ']');
  P := 125;
  WriteLn('[', P, '][', P:23, '][', P:W, '][', P:-1, '][', P:M, '][', P:W:2, '][', P:0, ']');
  I := 42;
  U := 7;
  B := True;
  Ch := 'q';
  A := 'ansi';
  WriteLn('[', I:W, '][', I:-1, '][', I:M, '][', U:W, '][', B:W, '][', B:M, '][', Ch:W, '][', Ch:-3, '][', 'str':W, '][', 'str':M, '][', A:W, ']');
  Str(X:W, S);
  WriteLn('Str [', S, ']');
  Str(X, S);
  WriteLn('Str [', S, ']');
  Str(X:W:2, S);
  WriteLn('Str [', S, ']');
  Str(I:W, S);
  WriteLn('Str [', S, ']');
  Str(C:W, S);
  WriteLn('Str [', S, ']');
  X := 2.5;
  Big := Int64($FFFFFFFF0000000C);
  Card := $FFFFFFFF;
  WriteLn('[', X:Big, '][', I:Big, '][', X:Card, '][', I:Card, '][', X:Big:Big, ']');
  Name := 'WriteWidths.txt';
  AssignFile(T, Name);
  Rewrite(T);
  WriteLn(T, '[', X, '][', X:W, '][', NaN:W, '][', C:W, '][', P, '][', I:W, ']');
  CloseFile(T);
  Reset(T);
  ReadLn(T, Line);
  CloseFile(T);
  Erase(T);
  WriteLn('File ', Line);
end.

(* Output:
[ 1.23456000000000E+0002][ 1.23456000000000E+0002][ 1.2E+0002][ 1.2E+0002][ 1.2E+0002][ 1.2E+0002][123.46][ 1.2E+0002][ 1.235E+0002][ 1.2E+0002]
[-3.33333333333333E-0001][-3.33333333333333E-0001][-3.3E-0001][-3.3E-0001][-0.333]
[                    Nan][                    Nan][Nan][Nan][Nan][Nan][Nan][Nan]
[                   +Inf][+Inf][-Inf][-Inf]
[ 0.00000000000000E+0000][ 0.00000000000000E+0000][ 0.0E+0000][0.0]
[ 1.00000001490116E-0001][ 1.00000001490116E-0001][ 1.0E-0001][0.10]
[ 1.25000000000000E+0001][ 1.25000000000000E+0001][ 1.2E+0001][ 1.2E+0001][ 1.2E+0001][12.50][ 1.2E+0001]
[ 1.25000000000000E+0002][ 1.25000000000000E+0002][ 1.2E+0002][ 1.2E+0002][ 1.2E+0002][125.00][ 1.2E+0002]
[42][42][42][7][TRUE][TRUE][q][q][str][str][ansi]
Str [-3.3E-0001]
Str [-3.33333333333333E-0001]
Str [-0.33]
Str [42]
Str [ 1.2E+0001]
[ 2.500E+0000][          42][ 2.5E+0000][42][2.500000000000]
File [ 2.50000000000000E+0000][ 2.5E+0000][Nan][ 1.2E+0001][ 1.25000000000000E+0002][42]
*)
