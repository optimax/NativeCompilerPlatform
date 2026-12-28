program PropertyFieldPlaces;

{ A property that reads a field, taken as the field where dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Property That
  Reads a Field Taken as the Field Beyond @"): a method called on it (a record's, an object's, a helper's of an Integer),
  in a class, a record and an old-style object, through a pointer, a function's object, a const and a value parameter,
  a chain of properties, an element of a static array property and a bare name in a method; a with statement's object, a
  writer method of its own property and a for-in loop's GetEnumerator; a static array given to an open array; a const
  record, an untyped const and a const [ref] argument, each by the field's address, a small record's const by value. A
  property a method reads gives a copy. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

type
  TEnum = record
    Owner: ^Integer;
    I: Integer;
    function MoveNext: Boolean;
    function GetCurrent: Integer;
    property Current: Integer read GetCurrent;
  end;
  TBig = record
    X, Y, Z, W: Integer;
    procedure Bump;
    function Twice: Integer;
    procedure SetY(Value: Integer);
    function GetEnumerator: TEnum;
    property PY: Integer read Y write SetY;
  end;
  TSmall = record
    X: Integer;
    procedure Bump;
  end;
  TObj = object
    N: Integer;
    procedure Bump;
  end;
  TBigArr = array[1..2] of TBig;
  TArr = array[0..3] of Integer;
  TIntHelper = record helper for Integer
    procedure Bump;
  end;
  TC = class
    FB: TBig;
    FS: TSmall;
    FO: TObj;
    FArr: TBigArr;
    FA: TArr;
    FI: Integer;
    function GetB: TBig;
    procedure Run;
    property B: TBig read FB write FB;
    property S: TSmall read FS write FS;
    property O: TObj read FO;
    property Arr: TBigArr read FArr;
    property A: TArr read FA;
    property I: Integer read FI;
    property GB: TBig read GetB;
  end;
  TD = class
    FC: TC;
    property C: TC read FC;
  end;
  TR = record
    FB: TBig;
    FS: TSmall;
    property B: TBig read FB write FB;
    property S: TSmall read FS write FS;
    procedure Run;
  end;
  TOb = object
    FB: TBig;
    property B: TBig read FB;
    procedure Run;
  end;
  PR = ^TR;

var
  C: TC;
  D: TD;
  R: TR;
  O: TOb;
  P: PR;
  N: Integer;

procedure TBig.Bump;
begin
  Inc(X);
end;

function TBig.Twice: Integer;
begin
  Inc(Y);
  Result := X * 2;
end;

procedure TBig.SetY(Value: Integer);
begin
  Y := Value;
end;

function TBig.GetEnumerator: TEnum;
begin
  Inc(W);
  Result.Owner := @X;
  Result.I := 0;
end;

function TEnum.MoveNext: Boolean;
begin
  Inc(I);
  Result := I <= 2;
end;

function TEnum.GetCurrent: Integer;
begin
  Inc(Owner^);
  Result := I;
end;

procedure TSmall.Bump;
begin
  Inc(X);
end;

procedure TObj.Bump;
begin
  Inc(N);
end;

procedure TIntHelper.Bump;
begin
  Self := Self + 1;
end;

function TC.GetB: TBig;
begin
  Result := FB;
end;

procedure TC.Run;
begin
  B.Bump;
  WriteLn('bare name in a class method ', FB.X);
  with B do Bump;
  WriteLn('with of a bare name in a class method ', FB.X);
end;

procedure TR.Run;
begin
  B.Bump;
  WriteLn('bare name in a record method ', FB.X);
end;

procedure TOb.Run;
begin
  B.Bump;
  WriteLn('bare name in an object method ', FB.X);
end;

procedure ConstR(const Q: TR);
begin
  Q.B.Bump;
  WriteLn('const parameter''s property ', Q.FB.X);
end;

procedure ValueR(Q: TR);
begin
  Q.B.Bump;
  WriteLn('value parameter''s property ', Q.FB.X);
end;

procedure ConstBig(const X: TBig; Which: Integer);
begin
  case Which of
    1: C.FB.X := 100;
    2: R.FB.X := 200;
  end;
  WriteLn(' const record ', X.X);
end;

procedure ConstSmall(const X: TSmall);
begin
  C.FS.X := 101;
  WriteLn(' const small record ', X.X);
end;

procedure ConstRefSmall(const [ref] X: TSmall);
begin
  C.FS.X := 102;
  WriteLn(' const [ref] small record ', X.X);
end;

procedure Untyped(const X);
begin
  C.FB.X := 104;
  WriteLn(' untyped const ', TBig(X).X);
end;

procedure Open(const X: array of Integer);
begin
  C.FA[1] := 105;
  WriteLn(' open array ', Length(X), ' ', X[1]);
end;

function MakeC: TC;
begin
  Result := C;
end;

begin
  C := TC.Create;
  D := TD.Create;
  D.FC := C;
  P := @R;
  WriteLn('arguments:');
  ConstBig(C.B, 1);
  ConstSmall(C.S);
  ConstRefSmall(C.S);
  Untyped(C.B);
  Open(C.A);
  ConstBig(R.B, 2);
  ConstBig(MakeC.B, 1);
  C.FB.X := 1; C.FS.X := 1; R.FB.X := 1; R.FS.X := 1; O.FB.X := 1;
  WriteLn('methods:');
  C.B.Bump; WriteLn('class B.Bump ', C.FB.X);
  C.S.Bump; WriteLn('class S.Bump ', C.FS.X);
  WriteLn('class B.Twice ', C.B.Twice, ' ', C.FB.Y);
  C.GB.Bump; WriteLn('getter ', C.FB.X);
  C.O.Bump; WriteLn('object property ', C.FO.N);
  C.Arr[2].Bump; WriteLn('array property element ', C.FArr[2].X);
  C.I.Bump; WriteLn('helper on an Integer property ', C.FI);
  D.C.B.Bump; WriteLn('chain ', C.FB.X);
  R.B.Bump; WriteLn('record B.Bump ', R.FB.X);
  R.S.Bump; WriteLn('record S.Bump ', R.FS.X);
  O.B.Bump; WriteLn('object B.Bump ', O.FB.X);
  P^.B.Bump; WriteLn('pointer B.Bump ', R.FB.X);
  P.S.Bump; WriteLn('pointer S.Bump ', R.FS.X);
  MakeC.B.Bump; WriteLn('function B.Bump ', C.FB.X);
  C.Run;
  R.Run;
  O.Run;
  ConstR(R);
  ValueR(R);
  WriteLn('after the value parameter ', R.FB.X);
  with C.B do Bump;
  WriteLn('with class B ', C.FB.X);
  with R.S do Bump;
  WriteLn('with record S ', R.FS.X);
  with C do B.Bump;
  WriteLn('with object, bare property ', C.FB.X);
  C.B.PY := 5;
  WriteLn('writer through the property ', C.FB.Y);
  for N in C.B do Write(N, ' ');
  WriteLn('for-in ', C.FB.W, ' ', C.FB.X);
  C.Free;
  D.Free;
end.

(* Output:
arguments:
 const record 100
 const small record 0
 const [ref] small record 102
 untyped const 104
 open array 4 105
 const record 200
 const record 100
methods:
class B.Bump 2
class S.Bump 2
class B.Twice 4 1
getter 2
object property 1
array property element 1
helper on an Integer property 1
chain 3
record B.Bump 2
record S.Bump 2
object B.Bump 2
pointer B.Bump 3
pointer S.Bump 3
function B.Bump 4
bare name in a class method 5
with of a bare name in a class method 6
bare name in a record method 4
bare name in an object method 3
const parameter's property 5
value parameter's property 6
after the value parameter 5
with class B 7
with record S 4
with object, bare property 8
writer through the property 5
1 2 for-in 1 10
*)
