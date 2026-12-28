program InlineShortStringVariables;

{ string[N] as an inline variable's type (TO-DO-PAS "Native Pascal: E2016 for an Inline string[N] Variable"): E2016, with
  a value or without, String[N] and string[255] too, two names, in a routine and in the program's block; the variable a
  string after it ('string' and 'Integer' in E2010), its value checked as a string's and what dcc64 37.0's flood control
  leaves out near the E2016 left out (an undeclared name, an Integer value), an error in the length reported instead of
  it; a named short string type, ShortString, a static array, a set and a record are taken. }

{$APPTYPE CONSOLE}

type
  TS3 = string[3];

procedure Test;
begin
  var A: string[3];
  var B: string[3] := 'ab';
  var C: String[5] := 'abcdef';
  var D: TS3 := 'xyz';
  var E: ShortString := 'e';
  var F: array[0..2] of Integer;
  var G: string[3] := Missing1;
  var H, I: string[4];
  var J: string[255];
  var K: set of Byte;
  var L: record X: Integer; end;
  var M: string[3] := 7;
  var N: string[Missing2];
  var O: string[3] := 'x' + 1;
  A := 5;
  B := 6;
  Writeln(A, B, C, D, E, F[0], G, H, I, J, M, N, O, L.X, 1 in K);
end;

begin
  var Q: string[2] := 'q';
  Q := 8;
  Writeln(Q);
  Test;
end.
