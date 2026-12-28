program ListConcatSets;

{ Concat of bracketed lists alone given to other than a dynamic array, a set of the lists' elements, as dcc64 37.0 takes
  it (TO-DO-PAS "Native Pascal: Concat of Bracketed Lists Given to Other Than a Dynamic Array as a Set", its probes):
  given to a set and a set parameter, compared, in's right operand, an operand of +; one list alone, an empty one, a join
  of lists among them, lists of values that are no constants; Length, High and Low of such a Concat its lists' elements'
  count, a repeated value too, constants. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TByteSet = set of Byte;
  TCharSet = set of AnsiChar;

const
  K = Length(Concat([1], [2]));

var
  BS: TByteSet;
  CS: TCharSet;
  B: Byte;
  I: Integer;

procedure ShowSet(const X: TByteSet);
var
  E: Byte;
begin
  for E in X do Write(' ', E);
  Writeln;
end;

begin
  Writeln(K, ' ', Length(Concat([1], [2, 3], [1])), ' ', Length(Concat([1])), ' ', Length(Concat([], [])));
  Writeln(High(Concat([1], [2, 3])), ' ', Low(Concat([1], [2, 3])), ' ', Length(Concat([1] + [2], [3])));
  BS := Concat([1], [2]);
  ShowSet(BS);
  BS := Concat([3, 1], [2, 1]);
  ShowSet(BS);
  ShowSet(Concat([5], [4]));
  BS := Concat([1]);
  ShowSet(BS);
  BS := Concat([1, 2], [3], [4]);
  ShowSet(BS);
  if Concat([1], [2]) = [1, 2] then Writeln('eq') else Writeln('ne');
  if 1 in Concat([1], [2]) then Writeln('in') else Writeln('out');
  if 3 in Concat([1], [2]) then Writeln('in') else Writeln('out');
  CS := Concat(['a'], ['b']);
  Writeln(AnsiChar('b') in CS, ' ', AnsiChar('c') in CS);
  B := 7;
  I := 8;
  BS := Concat([B], [I]);
  ShowSet(BS);
  BS := Concat([], [9]);
  ShowSet(BS);
  BS := Concat([1] + [2], [3]);
  ShowSet(BS);
  BS := [1] + Concat([2], [3]);
  ShowSet(BS);
  BS := Concat([B, 1], [I]) + [2];
  ShowSet(BS);
end.

(* Output:
2 4 1 0
2 0 3
 1 2
 1 2 3
 4 5
 1
 1 2 3 4
eq
in
out
TRUE FALSE
 7 8
 9
 1 2 3
 1 2 3
 1 2 7 8
*)
