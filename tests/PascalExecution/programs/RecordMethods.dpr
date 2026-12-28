program RecordMethods;
{ Records' methods: instance methods with Self (the record they are called on changes, a copy of it does not), overloads,
  methods calling methods, a static class method, class vars, constructors called on the type and on a record,
  properties read and written through fields and methods, an array property and a default one, and class operators:
  Add, Subtract, Multiply, Equal, NotEqual, LessThan, Negative, Implicit (to and from the record) and Explicit. }
type
  TVector = record
    X, Y: Integer;
    constructor Create(AX, AY: Integer);
    function Length2: Integer;
    procedure Scale(Factor: Integer); overload;
    procedure Scale(FX, FY: Integer); overload;
    function ToString: string;
    class function Zero: TVector; static;
    class operator Add(const A, B: TVector): TVector;
    class operator Subtract(const A, B: TVector): TVector;
    class operator Multiply(const A: TVector; K: Integer): TVector;
    class operator Equal(const A, B: TVector): Boolean;
    class operator NotEqual(const A, B: TVector): Boolean;
    class operator LessThan(const A, B: TVector): Boolean;
    class operator Negative(const A: TVector): TVector;
    class operator Implicit(N: Integer): TVector;
    class operator Implicit(const A: TVector): string;
    class operator Explicit(const A: TVector): Integer;
  end;

  TCounter = record
  private
    FCount: Integer;
    FNames: array of string;
    function GetName(Index: Integer): string;
    procedure SetName(Index: Integer; const Value: string);
    procedure SetCount(Value: Integer);
  public
    class var Created: Integer;
    property Count: Integer read FCount write SetCount;
    property Names[Index: Integer]: string read GetName write SetName; default;
    property Raw: Integer read FCount;
    procedure Add(const Name: string);
  end;

function Digits(N: Integer): string;
begin
  if N < 0 then
    Exit('-' + Digits(-N));
  if N >= 10 then
    Result := Digits(N div 10) + Chr(Ord('0') + N mod 10)
  else
    Result := Chr(Ord('0') + N);
end;

constructor TVector.Create(AX, AY: Integer);
begin
  X := AX;
  Y := AY;
end;

function TVector.Length2: Integer;
begin
  Result := X * X + Self.Y * Self.Y;
end;

procedure TVector.Scale(Factor: Integer);
begin
  Scale(Factor, Factor);
end;

procedure TVector.Scale(FX, FY: Integer);
begin
  X := X * FX;
  Y := Y * FY;
end;

function TVector.ToString: string;
begin
  Result := '(' + Digits(X) + ',' + Digits(Y) + ')';
end;

class function TVector.Zero: TVector;
begin
  Result.X := 0;
  Result.Y := 0;
end;

class operator TVector.Add(const A, B: TVector): TVector;
begin
  Result := TVector.Create(A.X + B.X, A.Y + B.Y);
end;

class operator TVector.Subtract(const A, B: TVector): TVector;
begin
  Result.X := A.X - B.X;
  Result.Y := A.Y - B.Y;
end;

class operator TVector.Multiply(const A: TVector; K: Integer): TVector;
begin
  Result := A;
  Result.Scale(K);
end;

class operator TVector.Equal(const A, B: TVector): Boolean;
begin
  Result := (A.X = B.X) and (A.Y = B.Y);
end;

class operator TVector.NotEqual(const A, B: TVector): Boolean;
begin
  Result := not (A = B);
end;

class operator TVector.LessThan(const A, B: TVector): Boolean;
begin
  Result := A.Length2 < B.Length2;
end;

class operator TVector.Negative(const A: TVector): TVector;
begin
  Result := TVector.Create(-A.X, -A.Y);
end;

class operator TVector.Implicit(N: Integer): TVector;
begin
  Result := TVector.Create(N, N);
end;

class operator TVector.Implicit(const A: TVector): string;
begin
  Result := A.ToString;
end;

class operator TVector.Explicit(const A: TVector): Integer;
begin
  Result := A.X + A.Y;
end;

function TCounter.GetName(Index: Integer): string;
begin
  Result := FNames[Index];
end;

procedure TCounter.SetName(Index: Integer; const Value: string);
begin
  FNames[Index] := Value;
end;

procedure TCounter.SetCount(Value: Integer);
begin
  FCount := Value;
  SetLength(FNames, Value);
end;

procedure TCounter.Add(const Name: string);
begin
  Count := Count + 1;
  Names[Count - 1] := Name;
  Inc(Created);
end;

var
  A, B, C: TVector;
  S: string;
  Counter: TCounter;

begin
  A := TVector.Create(1, 2);
  B.Create(3, 4);
  WriteLn(A.X, ' ', A.Y, ' ', B.X, ' ', B.Y, ' ', A.Length2, ' ', B.Length2);
  C := A;
  C.Scale(10);
  WriteLn(A.X, ' ', C.X, ' ', C.Y);
  C.Scale(2, 3);
  WriteLn(C.ToString, ' ', TVector.Zero.ToString);
  C := A + B;
  WriteLn(C.ToString, ' ', (B - A).ToString, ' ', (A * 3).ToString, ' ', (-A).ToString);
  WriteLn(A = B, ' ', A <> B, ' ', A = TVector.Create(1, 2), ' ', A < B, ' ', B < A);
  C := 7;
  S := C;
  WriteLn(S, ' ', Integer(C), ' ', Integer(A + B));
  Counter.Count := 0;
  Counter.Add('one');
  Counter.Add('two');
  Counter[0] := 'uno';
  WriteLn(Counter.Count, ' ', Counter[0], ' ', Counter.Names[1], ' ', Counter.Raw, ' ', TCounter.Created);
end.

(* Output:
1 2 3 4 5 25
1 10 20
(20,60) (0,0)
(4,6) (2,2) (3,6) (-1,-2)
FALSE TRUE TRUE TRUE FALSE
(7,7) 14 10
2 uno two 2 2
*)
