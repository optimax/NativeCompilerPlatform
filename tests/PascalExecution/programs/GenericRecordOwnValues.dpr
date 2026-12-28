program GenericRecordOwnValues;
{ Generic records whose methods use values of the record's own type and whose class operators npas lowers once as templates
  (TO-DO-PAS "Native Pascal: Generic Records' Own Type's Values, Other Operators and Other Kinds as Templates";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3): Self as a value and assigned, a value and a const
  parameter, a local, an out parameter and Result of the record's own type, TDuo<T>.Create and a class method called on the type
  in a body, a static method of a const parameter of it; class operators (Negative, Add, Multiply by a value of the type
  parameter, Implicit from it, Explicit to it, LogicalNot of a value parameter, Equal of a record of two fields) called from code
  that is not generic and from the record's own methods; at an Integer, a Byte, a Word, an Int64, a Cardinal, a Double, a class,
  a string and a record of a string, which the templates take, and at a managed record, which the frontend's instances take; a
  const parameter's and a value parameter's address beside the caller's variable at each size, as dcc64 passes them; through a
  generic class's methods; static methods given as procedural values and a method's address, which the templates make too, and
  a generic method, which the frontend's instances make. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TLogged = record
    N: Integer;
    class operator Initialize(out Dest: TLogged);
    class operator Finalize(var Dest: TLogged);
    class operator Assign(var Dest: TLogged; const [Ref] Src: TLogged);
  end;

  TNamed = record
    Name: string;
    Age: Integer;
  end;

  TDuo<T> = record
    A, B: T;
    constructor Create(const AA, AB: T);
    procedure Swap;
    function Copied: TDuo<T>;
    function Swapped: TDuo<T>;
    function Rotated: TDuo<T>;
    function Made(const X: T): TDuo<T>;
    procedure Take(Other: TDuo<T>);
    procedure TakeConst(const Other: TDuo<T>);
    function ConstAt(const Other: TDuo<T>; P: Pointer): Boolean;
    function ValueAt(Other: TDuo<T>; P: Pointer): Boolean;
    procedure Assigned(const Other: TDuo<T>);
    procedure Given(out D: TDuo<T>);
    function Passed: TDuo<T>;
    function Summed(const Other: TDuo<T>): TDuo<T>;
    function Negated: TDuo<T>;
    function Filled(const X: T): TDuo<T>;
    class function Pair(const X, Y: T): TDuo<T>; static;
    class function Twice(const D: TDuo<T>): TDuo<T>; static;
    class function Count: Integer; static;
    function Mapped<U>(const X: U): U;
    class operator Negative(const D: TDuo<T>): TDuo<T>;
    class operator Add(const L, R: TDuo<T>): TDuo<T>;
    class operator Multiply(const D: TDuo<T>; const K: T): TDuo<T>;
    class operator Implicit(const X: T): TDuo<T>;
    class operator Explicit(const D: TDuo<T>): T;
    class operator LogicalNot(D: TDuo<T>): TDuo<T>;
  end;

  TCell<T> = record
    Value: T;
    Count: Integer;
    class operator Implicit(const X: T): TCell<T>;
    class operator Equal(const L, R: TCell<T>): Boolean;
    function Again: TCell<T>;
  end;

  TKeeper<T> = class
    Item: TDuo<T>;
    procedure Keep(const A, B: T);
    function Turned: TDuo<T>;
  end;

  TPairFunc = function(const X, Y: Integer): TDuo<Integer>;
  TStringPairFunc = function(const X, Y: string): TDuo<string>;
  TCountFunc = function: Integer;

var
  Log: string;

class operator TLogged.Initialize(out Dest: TLogged);
begin
  Dest.N := 0;
  Log := Log + 'i';
end;

class operator TLogged.Finalize(var Dest: TLogged);
begin
  Log := Log + 'f' + IntToStr(Dest.N);
end;

class operator TLogged.Assign(var Dest: TLogged; const [Ref] Src: TLogged);
begin
  Dest.N := Src.N;
  Log := Log + 'a' + IntToStr(Src.N);
end;

constructor TDuo<T>.Create(const AA, AB: T);
begin
  A := AA;
  B := AB;
end;

procedure TDuo<T>.Swap;
var
  X: T;
begin
  X := A;
  A := B;
  B := X;
end;

function TDuo<T>.Copied: TDuo<T>;
begin
  Result := Self;
end;

function TDuo<T>.Swapped: TDuo<T>;
begin
  Result.A := B;
  Result.B := A;
end;

function TDuo<T>.Rotated: TDuo<T>;
var
  L: TDuo<T>;
begin
  L := Self;
  L.Swap;
  Result := L;
end;

function TDuo<T>.Made(const X: T): TDuo<T>;
begin
  Result := TDuo<T>.Create(X, A);
end;

procedure TDuo<T>.Take(Other: TDuo<T>);
begin
  A := Other.B;
  B := Other.A;
end;

procedure TDuo<T>.TakeConst(const Other: TDuo<T>);
begin
  A := Other.A;
end;

function TDuo<T>.ConstAt(const Other: TDuo<T>; P: Pointer): Boolean;
begin
  Result := @Other = P;
end;

function TDuo<T>.ValueAt(Other: TDuo<T>; P: Pointer): Boolean;
begin
  Result := @Other = P;
end;

procedure TDuo<T>.Assigned(const Other: TDuo<T>);
begin
  Self := Other;
end;

procedure TDuo<T>.Given(out D: TDuo<T>);
begin
  D.A := B;
  D.B := A;
end;

function TDuo<T>.Passed: TDuo<T>;
var
  L: TDuo<T>;
begin
  Given(L);
  Result := TDuo<T>.Twice(L);
end;

function TDuo<T>.Summed(const Other: TDuo<T>): TDuo<T>;
begin
  Result := Self + Other;
end;

function TDuo<T>.Negated: TDuo<T>;
begin
  Result := -Self;
end;

function TDuo<T>.Filled(const X: T): TDuo<T>;
begin
  Result := X;
  Result := Result * B;
end;

class function TDuo<T>.Pair(const X, Y: T): TDuo<T>;
begin
  Result.A := X;
  Result.B := Y;
end;

class function TDuo<T>.Twice(const D: TDuo<T>): TDuo<T>;
begin
  Result := D;
  Result.Swap;
end;

class function TDuo<T>.Count: Integer;
begin
  Result := SizeOf(T);
end;

function TDuo<T>.Mapped<U>(const X: U): U;
begin
  Result := X;
end;

class operator TDuo<T>.Negative(const D: TDuo<T>): TDuo<T>;
begin
  Result.A := D.B;
  Result.B := D.A;
end;

class operator TDuo<T>.Add(const L, R: TDuo<T>): TDuo<T>;
begin
  Result := TDuo<T>.Create(L.A, R.B);
end;

class operator TDuo<T>.Multiply(const D: TDuo<T>; const K: T): TDuo<T>;
begin
  Result.A := K;
  Result.B := D.A;
end;

class operator TDuo<T>.Implicit(const X: T): TDuo<T>;
begin
  Result.A := X;
  Result.B := X;
end;

class operator TDuo<T>.Explicit(const D: TDuo<T>): T;
begin
  Result := D.B;
end;

class operator TDuo<T>.LogicalNot(D: TDuo<T>): TDuo<T>;
begin
  D.Swap;
  Result := D;
end;

class operator TCell<T>.Implicit(const X: T): TCell<T>;
begin
  Result.Value := X;
  Result.Count := 1;
end;

class operator TCell<T>.Equal(const L, R: TCell<T>): Boolean;
begin
  Result := L.Count = R.Count;
end;

function TCell<T>.Again: TCell<T>;
begin
  Result := Self;
  Inc(Result.Count);
end;

procedure TKeeper<T>.Keep(const A, B: T);
begin
  Item := TDuo<T>.Pair(A, B).Rotated;
end;

function TKeeper<T>.Turned: TDuo<T>;
begin
  Result := -Item.Copied;
end;

procedure Ints;
var
  D, E: TDuo<Integer>;
begin
  D := TDuo<Integer>.Create(1, 2);
  E := D.Copied;
  WriteLn('copied ', E.A, ' ', E.B);
  E := D.Swapped;
  WriteLn('swapped ', E.A, ' ', E.B);
  E := D.Rotated;
  WriteLn('rotated ', E.A, ' ', E.B);
  E := D.Made(7);
  WriteLn('made ', E.A, ' ', E.B);
  E.Take(D);
  WriteLn('take ', E.A, ' ', E.B);
  E.TakeConst(TDuo<Integer>.Pair(5, 6));
  WriteLn('take const ', E.A, ' ', E.B);
  E.Assigned(D);
  WriteLn('assigned ', E.A, ' ', E.B);
  E := TDuo<Integer>.Twice(D);
  WriteLn('twice ', E.A, ' ', E.B);
  E := D.Passed;
  WriteLn('passed ', E.A, ' ', E.B);
  WriteLn('const at ', D.ConstAt(D, @D), ' value at ', D.ValueAt(D, @D));
  E := -D;
  WriteLn('negative ', E.A, ' ', E.B);
  E := D + TDuo<Integer>.Pair(3, 4);
  WriteLn('add ', E.A, ' ', E.B);
  E := D * 9;
  WriteLn('multiply ', E.A, ' ', E.B);
  E := 5;
  WriteLn('implicit ', E.A, ' ', E.B, ' explicit ', Integer(D));
  E := not D;
  WriteLn('not ', E.A, ' ', E.B, ' ', D.A);
  E := D.Summed(TDuo<Integer>.Pair(8, 9));
  WriteLn('summed ', E.A, ' ', E.B);
  E := D.Negated;
  WriteLn('negated ', E.A, ' ', E.B);
  E := D.Filled(6);
  WriteLn('filled ', E.A, ' ', E.B);
end;

procedure Sizes;
var
  B: TDuo<Byte>;
  W: TDuo<Word>;
  L: TDuo<Int64>;
  C: TDuo<Cardinal>;
  F: TDuo<Double>;
  O: TDuo<TObject>;
begin
  B := TDuo<Byte>.Pair(1, 2);
  W := TDuo<Word>.Pair(3, 4);
  L := TDuo<Int64>.Pair(5, 6);
  C := TDuo<Cardinal>.Pair(7, 8);
  WriteLn('byte ', B.ConstAt(B, @B), ' ', B.ValueAt(B, @B), ' ', B.Swapped.A, ' ', (B + B).B, ' ', B.Summed(-B).B);
  WriteLn('word ', W.ConstAt(W, @W), ' ', W.ValueAt(W, @W), ' ', W.Rotated.A, ' ', (not W).A, ' ', W.Passed.B);
  WriteLn('int64 ', L.ConstAt(L, @L), ' ', L.ValueAt(L, @L), ' ', L.Made(9).A, ' ', (L * 4).A);
  WriteLn('cardinal ', C.ConstAt(C, @C), ' ', C.ValueAt(C, @C), ' ', TDuo<Cardinal>.Twice(C).A, ' ', C.Negated.A);
  F := TDuo<Double>.Create(1.5, 2.5);
  WriteLn('double ', F.ConstAt(F, @F), ' ', F.Rotated.A:0:1, ' ', (F + F.Swapped).B:0:1, ' ', Double(F.Filled(0.5)):0:1);
  O := TDuo<TObject>.Pair(nil, TObject.Create);
  WriteLn('class ', O.Swapped.A.ClassName, ' ', O.Rotated.B = nil, ' ', (-O).A.ClassName);
  O.B.Free;
end;

procedure Strings;
var
  D, E: TDuo<string>;
  N: TDuo<TNamed>;
  C: TCell<Double>;
  K: TKeeper<string>;
begin
  D := TDuo<string>.Create('x', 'y');
  E := D.Rotated;
  WriteLn('string rotated ', E.A, E.B, ' ', D.ConstAt(D, @D), ' ', D.ValueAt(D, @D));
  E := D.Made('z');
  E.Take(D);
  WriteLn('string take ', E.A, E.B);
  E := TDuo<string>.Twice(E);
  E.Assigned(E.Swapped);
  WriteLn('string twice ', E.A, E.B, ' ', D.Passed.A);
  E := 'w';
  E := D + E;
  WriteLn('string add ', E.A, E.B, ' ', string(D * 'v'), ' ', (not D).A, ' ', D.Summed('u').B, ' ', D.Filled('t').A);
  N.A.Name := 'ann';
  N.B.Name := 'bob';
  N := N.Copied.Swapped;
  WriteLn('named ', N.A.Name, N.B.Name, ' ', (-N).A.Name, ' ', N.Rotated.B.Name);
  C := 1.5;
  WriteLn('cell ', C.Value:0:1, ' ', C.Again.Count, ' ', C = C.Again, ' ', C = C);
  K := TKeeper<string>.Create;
  K.Keep('p', 'q');
  WriteLn('keeper ', K.Item.A, K.Item.B, ' ', K.Turned.A);
  K.Free;
end;

procedure Managed;
var
  D, E: TDuo<TLogged>;
begin
  D.A.N := 1;
  D.B.N := 2;
  E.A.N := 3;
  E.B.N := 4;
  Log := '';
  E.Take(D);
  WriteLn('take ', Log, ' ', E.A.N, E.B.N);
  Log := '';
  E.TakeConst(D);
  WriteLn('take const ', Log, ' ', E.A.N, E.B.N);
  Log := '';
  E.Assigned(D);
  WriteLn('assigned ', Log, ' ', E.A.N, E.B.N);
  Log := '';
  WriteLn('at ', D.ConstAt(D, @D), ' ', D.ValueAt(D, @D), ' ', Log);
  Log := '';
end;

procedure Named;
var
  D: TDuo<Integer>;
  F: TPairFunc;
  G: TStringPairFunc;
  C: TCountFunc;
  P: Pointer;
begin
  F := TDuo<Integer>.Pair;
  D := F(5, 6);
  WriteLn('pair func ', D.A, ' ', D.B, ' ', @F = @TDuo<Integer>.Pair);
  G := TDuo<string>.Pair;
  WriteLn('string pair func ', G('g', 'h').B);
  C := TDuo<Int64>.Count;
  WriteLn('count func ', C(), ' ', TDuo<Byte>.Count);
  P := @TDuo<Integer>.Swap;
  WriteLn('address ', P <> nil, ' ', P = @TDuo<Integer>.Swap);
  WriteLn('mapped ', D.Mapped<string>('m'), ' ', D.Mapped<Integer>(4));
end;

begin
  try
    Ints;
    Sizes;
    Strings;
    Managed;
    Named;
    WriteLn('end ', Log);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
copied 1 2
swapped 2 1
rotated 2 1
made 7 1
take 2 1
take const 5 1
assigned 1 2
twice 2 1
passed 1 2
const at TRUE value at FALSE
negative 2 1
add 1 4
multiply 9 1
implicit 5 5 explicit 2
not 2 1 1
summed 1 9
negated 2 1
filled 2 6
byte FALSE FALSE 2 2 1
word FALSE FALSE 4 4 4
int64 TRUE FALSE 9 4
cardinal TRUE FALSE 8 8
double TRUE 2.5 1.5 0.5
class TObject TRUE TObject
string rotated yx TRUE FALSE
string take yx
string twice yx x
string add xw x y u y
named bobann ann bob
cell 1.5 2 FALSE TRUE
keeper qp p
take iia1a2a2a1f2f1 21
take const a1 11
assigned a1a2 12
at TRUE FALSE iia1a2f2f1
pair func 5 6 TRUE
string pair func h
count func 8 1
address TRUE TRUE
mapped m 4
end f2f1f2f1
*)
