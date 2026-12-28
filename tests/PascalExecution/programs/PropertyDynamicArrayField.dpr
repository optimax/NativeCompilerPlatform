program PropertyDynamicArrayField;

{ A TArray<Integer> property that reads and writes a field of another dynamic array type dcc64 37.0 takes as it (TO-DO-PAS
  "Native Pascal: A TArray<Integer> Property Reading an array of Integer Field, and a ShortString Property Reading a
  string[20] Field, as dcc64"): an array of Integer, a generic TMy<Integer>, an array of NativeInt for a TArray<Int64>, an
  array of TInts for a TArray<TInts>, a reader and a writer of a TMy<Integer>, in a class and a record; the property read,
  written, indexed, given to Length and High and to for-in, its array shared with the field. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

type
  TMy<T> = array of T;
  TInts = array of Integer;

  TBox = class
    FItems: array of Integer;
    FMy: TMy<Integer>;
    FWide: array of NativeInt;
    FNested: array of TInts;
    function GetMy: TMy<Integer>;
    procedure SetMy(const Value: TMy<Integer>);
    property Items: TArray<Integer> read FItems write FItems;
    property My: TArray<Integer> read FMy write FMy;
    property Wide: TArray<Int64> read FWide write FWide;
    property Nested: TArray<TInts> read FNested write FNested;
    property ByMethod: TArray<Integer> read GetMy write SetMy;
  end;

  TRec = record
    FList: array of Integer;
    property List: TArray<Integer> read FList write FList;
  end;

function TBox.GetMy: TMy<Integer>;
begin
  Result := FMy;
end;

procedure TBox.SetMy(const Value: TMy<Integer>);
begin
  FMy := Value;
end;

var
  B: TBox;
  A: TArray<Integer>;
  W: TArray<Int64>;
  R: TRec;
  I: Integer;
begin
  B := TBox.Create;
  SetLength(B.FItems, 3);
  B.FItems[0] := 7;
  B.FItems[1] := 8;
  B.FItems[2] := 9;
  A := B.Items;
  WriteLn(Length(A), ' ', A[0], ' ', A[2]);
  A[1] := 80;
  WriteLn(B.FItems[1]);
  B.Items := [1, 2];
  WriteLn(Length(B.FItems), ' ', B.FItems[1]);
  for I in B.Items do
    Write(I, ' ');
  WriteLn;
  WriteLn(Length(B.Items), ' ', B.Items[0], ' ', High(B.Items));
  B.Items[1] := 22;
  WriteLn(B.FItems[1]);
  B.My := [4, 5, 6];
  WriteLn(Length(B.FMy), ' ', B.My[2]);
  B.ByMethod := [10, 11];
  WriteLn(B.ByMethod[1], ' ', Length(B.FMy));
  B.Wide := [Int64(1) shl 40, -3];
  W := B.Wide;
  WriteLn(W[0], ' ', B.FWide[1], ' ', Length(B.Wide));
  B.Nested := [[1, 2], [3]];
  WriteLn(Length(B.Nested), ' ', B.Nested[0][1], ' ', B.FNested[1][0]);
  R.List := [4, 5, 6];
  WriteLn(R.List[2], ' ', Length(R.List), ' ', R.FList[0]);
  B.Free;
end.
(* Output:
3 7 9
80
2 2
1 2 
2 1 1
22
3 6
11 2
1099511627776 -3 2
2 2 3
6 3 4
*)
