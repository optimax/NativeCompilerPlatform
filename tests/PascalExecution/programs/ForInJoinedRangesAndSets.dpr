program ForInJoinedRangesAndSets;

{$APPTYPE CONSOLE}

{ for-in loops over bracketed lists joined by + with a list that holds a range of a variable, or with a set's variable, as
  dcc64 37.0 goes over them (TO-DO-PAS "Native Pascal: A for-in Over a Bracketed List Joined With a Range or a Set, as
  dcc64"): one set, each value once in ascending order, whichever comes first, of integers, of a Byte variable and of an
  enumeration. The output is dcc64's. }

uses
  System.SysUtils;

type
  TColor = (Red, Green, Blue, Black);
  TColors = set of TColor;

var
  I, V: Integer;
  B: Byte;
  S: set of Byte;
  C: TColor;
  CS: TColors;

begin
  try
    V := 4;
    S := [7, 1];
    CS := [Blue];
    Write('[3] + [V..5]:'); for I in [3] + [V..5] do Write(' ', I); Writeln;
    Write('[2] + S:'); for I in [2] + S do Write(' ', I); Writeln;
    Write('[9, 3] + [V..5] + [1]:'); for I in [9, 3] + [V..5] + [1] do Write(' ', I); Writeln;
    Write('Byte [2] + S:'); for B in [2] + S do Write(' ', B); Writeln;
    Write('[Red] + CS:'); for C in [Red] + CS do Write(' ', Ord(C)); Writeln;
    Write('S + [2]:'); for I in S + [2] do Write(' ', I); Writeln;
    Write('[V] + [V..5]:'); for I in [V] + [V..5] do Write(' ', I); Writeln;
    Write('[2] + [3] + S:'); for I in [2] + [3] + S do Write(' ', I); Writeln;
    Write('[V..6] + [3]:'); for I in [V..6] + [3] do Write(' ', I); Writeln;
    Write('[Green..Black] + [Red]:'); for C in [Green..Black] + [Red] do Write(' ', Ord(C)); Writeln;
    Write('var [3] + [V..5]:'); for var X in [3] + [V..5] do Write(' ', X); Writeln;
    Write('var [2] + S:'); for var Y in [2] + S do Write(' ', Y); Writeln;
  except
    on E: Exception do Writeln('Exception ', E.Message);
  end;
end.

(* Output:
[3] + [V..5]: 3 4 5
[2] + S: 1 2 7
[9, 3] + [V..5] + [1]: 1 3 4 5 9
Byte [2] + S: 1 2 7
[Red] + CS: 0 2
S + [2]: 1 2 7
[V] + [V..5]: 4 5
[2] + [3] + S: 1 2 3 7
[V..6] + [3]: 3 4 5 6
[Green..Black] + [Red]: 0 1 2 3
var [3] + [V..5]: 3 4 5
var [2] + S: 1 2 7
*)
