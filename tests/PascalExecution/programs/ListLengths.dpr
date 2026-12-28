program ListLengths;

{ Length, High and Low of a bracketed list and of a join of lists, constants of the lists' elements' count, as dcc64 37.0
  folds them (TO-DO-PAS "Native Pascal: Length of a Bracketed List or a List Join", its probes): an Int64 (a variant's
  varInt64, SizeOf 8) ranked among overloads by its value; High one less, -1 of an empty list, Low 0; every element of
  every joined list counted, a repeated value too, the elements' types not checked, a list that is an element counted as
  one, and no element computed (F not called); in a constant's declaration and an array type's bound too. Written for
  these checks. }

{$APPTYPE CONSOLE}

uses System.Variants;

const
  K = Length([1, 2, 3]);
  KH = High([4, 5]);

type
  TA = array[0..High([1, 2])] of Integer;

var
  Calls: Integer;
  I: Integer;
  S: string;
  V: Variant;
  A: TA;

function F: Integer;
begin
  Inc(Calls);
  Result := Calls;
end;

procedure ShowType(X: ShortInt); overload;
begin
  Writeln('ShortInt ', X);
end;

procedure ShowType(X: Integer); overload;
begin
  Writeln('Integer ', X);
end;

procedure ShowType(X: Int64); overload;
begin
  Writeln('Int64 ', X);
end;

begin
  Writeln(Length([1, 2]), ' ', High([1, 2]), ' ', Low([1, 2]));
  Writeln(Length([]), ' ', High([]), ' ', Low([]));
  Writeln(Length([1] + [2, 3]), ' ', Length([1, 2] + [3] + [4]), ' ', Length([1, 1] + [1]));
  Writeln(Length([[1], [2]]), ' ', Length([[1], ['a', 'bc']]));
  S := 'x';
  Writeln(Length([1, 'a']), ' ', Length([nil, 1]), ' ', Length([S, 1]), ' ', Length(['a', 1.5]));
  Writeln(Length([F, F]), ' ', Calls);
  Writeln(K, ' ', KH, ' ', Length(A));
  V := Length([1, 2]);
  Writeln(VarType(V));
  Writeln(SizeOf(Length([1, 2])), ' ', SizeOf(High([1, 2])), ' ', SizeOf(Low([1, 2])));
  ShowType(Length([1, 2]));
  ShowType(High([]));
  ShowType(Low([1]));
  for I := Low([7, 8, 9]) to High([7, 8, 9]) do Write(' ', I);
  Writeln;
end.

(* Output:
2 1 0
0 -1 0
3 4 3
2 2
2 2 2 2
2 0
3 1 2
20
8 8 8
ShortInt 2
ShortInt -1
ShortInt 0
 0 1 2
*)
