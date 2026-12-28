program IndexByFunctionValue;

{ A function's procedural value as the index of a dynamic array, a string, a short string and a PChar is its call's result,
  as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2010 for an Index of Another Type Into a Dynamic Array or a String"),
  read and written. Each call made once. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TIndex = function: Integer;

var
  Calls: Integer;

function Two: Integer;
begin
  Inc(Calls);
  Result := 2;
end;

var
  Index: TIndex;
  D: array of Integer;
  S: string;
  SS: ShortString;
  PC: PChar;

begin
  Index := Two;
  D := [10, 20, 30, 40];
  S := 'abcd';
  SS := 'wxyz';
  PC := PChar(S);
  WriteLn(D[Index]);
  WriteLn(S[Index]);
  WriteLn(SS[Index]);
  WriteLn(PC[Index]);
  D[Index] := 99;
  S[Index] := 'Q';
  WriteLn(D[2], ' ', S);
  WriteLn('calls: ', Calls);
end.

(* Output:
30
b
x
c
99 aQcd
calls: 6
*)
