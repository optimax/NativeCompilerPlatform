program Calls;
{ Calls and overloads (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"): overloads chosen by their
  arguments, default parameters, var and out arguments, open arrays and array of const, procedural parameters and
  values, methods, constructors, inherited calls, properties with their readers and writers, array and default
  properties, operators of records, typecasts, the System routines, Exit with a value, Break and Continue in loops.
  Every call is right: the program has no diagnostics. Written for these checks. }

type
  TPoint = record
    X, Y: Integer;
    class operator Add(const A, B: TPoint): TPoint;
    class operator Equal(const A, B: TPoint): Boolean;
  end;

  TCompare = function(A, B: Integer): Integer;

  TList = class
  private
    FItems: array of string;
    function GetCount: Integer;
    function GetItem(Index: Integer): string;
    procedure SetItem(Index: Integer; const Value: string);
  public
    constructor Create(Capacity: Integer = 4);
    procedure Add(const Item: string); overload;
    procedure Add(const Items: array of string); overload;
    property Count: Integer read GetCount;
    property Items[Index: Integer]: string read GetItem write SetItem; default;
  end;

  TCountedList = class(TList)
  public
    Added: Integer;
    constructor Create(Capacity: Integer = 4);
  end;

class operator TPoint.Add(const A, B: TPoint): TPoint;
begin
  Result.X := A.X + B.X;
  Result.Y := A.Y + B.Y;
end;

class operator TPoint.Equal(const A, B: TPoint): Boolean;
begin
  Result := (A.X = B.X) and (A.Y = B.Y);
end;

constructor TList.Create(Capacity: Integer);
begin
  SetLength(FItems, 0);
end;

function TList.GetCount: Integer;
begin
  Result := Length(FItems);
end;

function TList.GetItem(Index: Integer): string;
begin
  Result := FItems[Index];
end;

procedure TList.SetItem(Index: Integer; const Value: string);
begin
  FItems[Index] := Value;
end;

procedure TList.Add(const Item: string);
begin
  SetLength(FItems, Length(FItems) + 1);
  FItems[High(FItems)] := Item;
end;

procedure TList.Add(const Items: array of string);
var
  Item: string;
begin
  for Item in Items do
    Add(Item);
end;

constructor TCountedList.Create(Capacity: Integer);
begin
  inherited;
  inherited Create(Capacity * 2);
  Added := inherited Count;
end;

function Max(A, B: Integer): Integer; overload;
begin
  if A > B then Result := A else Result := B;
end;

function Max(A, B: Double): Double; overload;
begin
  if A > B then Result := A else Result := B;
end;

function Max(const S1, S2: string): string; overload;
begin
  if S1 > S2 then Exit(S1);
  Result := S2;
end;

procedure Swap(var A, B: Integer);
var
  T: Integer;
begin
  T := A;
  A := B;
  B := T;
end;

procedure Fill(out Value: Integer);
begin
  Value := 0;
end;

function Sum(const Values: array of Integer): Int64;
var
  I: Integer;
begin
  Result := 0;
  for I := Low(Values) to High(Values) do
    Inc(Result, Values[I]);
end;

function Describe(const Values: array of const): Integer;
begin
  Result := Length(Values);
end;

function Ascending(A, B: Integer): Integer;
begin
  Result := A - B;
end;

function Pick(Compare: TCompare; A, B: Integer): Integer;
begin
  if Compare(A, B) > 0 then Result := A else Result := B;
end;

var
  List: TList;
  P, Q: TPoint;
  I, J: Integer;
  D: Double;
  S: string;
  C: Char;
  B: Byte;
  Numbers: array[0..2] of Integer = (1, 2, 3);
  Compare: TCompare;
  Done: Boolean;

begin
  I := Max(1, 2);
  D := Max(1.5, 2);
  S := Max('a', 'b');
  J := 3;
  Swap(I, J);
  Fill(I);
  D := Sum(Numbers) + Sum([4, 5, 6]);
  I := Describe([1, 'two', 3.0, True]);
  I := Pick(Ascending, 1, 2);
  Compare := Ascending;
  I := Compare(3, 4);
  List := TList.Create;
  List.Add('one');
  List.Add(['two', 'three']);
  List[0] := List.Items[1] + List[2];
  I := List.Count;
  P.X := 1;
  P.Y := 2;
  Q := P + P;
  Done := P = Q;
  B := Byte(I);
  C := Chr(Ord('A') + 1);
  S := Copy(S, 1, 2) + UpCase(C);
  I := Pos('b', S);
  D := Sqrt(Abs(-2.0)) + Round(D) + Trunc(D);
  while not Done do
  begin
    Inc(I);
    if I > 10 then Break;
    if Odd(I) then Continue;
    Done := I >= 8;
  end;
  repeat
    Dec(I, 2);
  until I <= 0;
  case I of
    0: WriteLn('zero');
    1..9: WriteLn(I:4, D:8:2);
  else
    WriteLn(S, ' ', C);
  end;
  List.Free;
end.
