program ListJoins;
{ Bracketed lists joined by + into a dynamic array, as dcc64 37.0 joins them (TO-DO-PAS "Native Pascal: Two Bracketed
  Lists Joined Into a Dynamic Array"): [1, 2] + [2, 3] an array of four, given to TArray<Integer>, to a declared array
  type, to an array of no name, of strings, reals and bytes, elements of another type converted to the array's; as a
  parameter's argument, a function's Result, an initialized global, a typed constant, an inline variable and a
  property's value; three lists, empty lists, variables in them, and lists beside an array on either side. Written for
  these checks. }
{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TStrs = array of string;
  TReals = array of Double;
  TBytes2 = array of Byte;
  THolder = class
  private
    FItems: TInts;
  public
    property Items: TInts read FItems write FItems;
  end;

const
  Typed: TInts = [1] + [2, 3];

var
  Initialized: TInts = [4] + [5];
  A: TArray<Integer>;
  B: TInts;
  D: array of Integer;
  S: TStrs;
  R: TReals;
  Y: TBytes2;
  H: THolder;
  I: Integer;

procedure Show(const Title: string; const X: TInts);
var
  E: Integer;
begin
  Write(Title, ' (', Length(X), '):');
  for E in X do Write(' ', E);
  WriteLn;
end;

function Get: TInts;
begin
  Result := [5, 6] + [7];
end;

begin
  A := [1, 2] + [2, 3];
  Show('TArray<Integer>', TInts(A));
  B := [1, 2] + [2, 3];
  Show('TInts', B);
  D := [1] + [2];
  Show('array of Integer', TInts(D));
  S := ['a', 'b'] + ['c'];
  WriteLn('strings (', Length(S), '): ', S[0], S[1], S[2]);
  S := ['ab'] + ['cd', 'e'];
  WriteLn('strings (', Length(S), '): ', S[0], S[1], S[2]);
  R := [1.5] + [2];
  WriteLn('reals (', Length(R), '): ', R[0]:0:1, ' ', R[1]:0:1);
  Y := [1, 2] + [255];
  WriteLn('bytes (', Length(Y), '): ', Y[2]);
  Show('argument', [1, 2] + [3]);
  Show('Result', Get);
  Show('typed constant', Typed);
  Show('initialized', Initialized);
  var V: TInts := [8] + [9, 10];
  Show('inline', V);
  H := THolder.Create;
  H.Items := [7] + [8];
  Show('property', H.Items);
  H.Free;
  I := 4;
  B := [I, I + 1] + [I * 2];
  Show('variables', B);
  B := [1] + [2] + [3];
  Show('three', B);
  B := [] + [1];
  Show('[] + [1]', B);
  B := [1] + [];
  Show('[1] + []', B);
  B := [] + [];
  Show('[] + []', B);
  B := [1, 2] + [3] + B;
  Show('lists + B', B);
  B := B + [4] + [5];
  Show('B + lists', B);
  B := [3] + [4] + B + [5] + [6];
  Show('around B', B);
  WriteLn('Length: ', Length([1] + [2] + B));
end.

(* Output:
TArray<Integer> (4): 1 2 2 3
TInts (4): 1 2 2 3
array of Integer (2): 1 2
strings (3): abc
strings (3): abcde
reals (2): 1.5 2.0
bytes (3): 255
argument (3): 1 2 3
Result (3): 5 6 7
typed constant (3): 1 2 3
initialized (2): 4 5
inline (3): 8 9 10
property (2): 7 8
variables (3): 4 5 8
three (3): 1 2 3
[] + [1] (1): 1
[1] + [] (1): 1
[] + [] (0):
lists + B (3): 1 2 3
B + lists (5): 1 2 3 4 5
around B (9): 3 4 1 2 3 4 5 5 6
Length: 11
*)
