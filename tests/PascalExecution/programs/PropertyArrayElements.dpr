program PropertyArrayElements;
{ An element assigned through a property of a dynamic array type, the array the property's value shares, as dcc64 37.0 takes
  it (TO-DO-PAS "Native Pascal: An Element Assigned Through a Dynamic Array Property"): C.A[1] := 20 of a property a field
  reads and writes, seen through the field and through another variable of the array; a reader's (called once, its result
  the field's array); a property a writer writes, whose writer is not called; Inc of an element; a field of a record element;
  an element of an inner array, C.T[1][0] and C.T[1, 1]; a class property's element, through the class and an object; a
  record's property; a property named bare in a with statement. The output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TPoint2 = record
    X, Y: Integer;
  end;

  TC = class
    FA: TArray<Integer>;
    FR: TArray<TPoint2>;
    FT: TArray<TArray<Integer>>;
    class var CA: TArray<Integer>;
    function GetA: TArray<Integer>;
    procedure SetA(const V: TArray<Integer>);
    property A: TArray<Integer> read FA write FA;
    property B: TArray<Integer> read GetA;
    property W: TArray<Integer> read FA write SetA;
    property R: TArray<TPoint2> read FR;
    property T: TArray<TArray<Integer>> read FT;
    class property K: TArray<Integer> read CA;
  end;

  TRecA = record
    FA: TArray<Integer>;
    property A: TArray<Integer> read FA;
  end;

function TC.GetA: TArray<Integer>;
begin
  WriteLn('GetA');
  Result := FA;
end;

procedure TC.SetA(const V: TArray<Integer>);
begin
  WriteLn('SetA');
  FA := V;
end;

procedure Show(const Title: string; const A: TArray<Integer>);
var
  I: Integer;
begin
  Write(Title, ' ', Length(A), ':');
  for I := 0 to High(A) do Write(' ', A[I]);
  WriteLn;
end;

var
  C: TC;
  D: TArray<Integer>;
  RA: TRecA;
begin
  C := TC.Create;
  C.FA := [1, 2, 3];
  D := C.FA;
  C.A[1] := 20;
  Show('A', C.FA);
  Show('D', D);
  C.B[2] := 30;
  Show('B', C.FA);
  C.W[0] := 40;
  Show('W', C.FA);
  Inc(C.A[0]);
  Show('Inc', C.FA);
  C.FR := [Default(TPoint2)];
  C.R[0].X := 5;
  WriteLn(C.FR[0].X);
  SetLength(C.FT, 2);
  C.FT[0] := [1];
  C.FT[1] := [2, 3];
  C.T[1][0] := 6;
  C.T[1, 1] := 7;
  WriteLn(C.FT[1][0], ' ', C.FT[1][1]);
  TC.CA := [0];
  TC.K[0] := 9;
  C.K[0] := C.K[0] + 1;
  WriteLn(TC.CA[0]);
  RA.FA := [0, 0];
  RA.A[1] := 11;
  WriteLn(RA.FA[1]);
  with C do A[2] := 50;
  Show('with', C.FA);
end.

(* Output:
A 3: 1 20 3
D 3: 1 20 3
GetA
B 3: 1 20 30
W 3: 40 20 30
Inc 3: 41 20 30
5
6 7
10
11
with 3: 41 20 50
*)
