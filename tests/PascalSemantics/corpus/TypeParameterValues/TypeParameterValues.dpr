program TypeParameterValues;

{$APPTYPE CONSOLE}

{ Values given in a generic body to a value of its own type parameter, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal:
  Values Given to a Type Parameter in a Generic Body, as dcc64", its probes), each on dcc64's line: assigned, a function's
  Result, a field, a method's argument, an explicit instance's argument. An unconstrained T takes none, E2010 'T' and the
  value's type as dcc64 names it ('Procedure' for a procedure's name, a procedural value's type, a function's call's result,
  'procedure, untyped pointer or untyped parameter' for a bracketed list and a procedure's call; as an argument a list is
  'Set' and a procedure's name 'procedure, untyped pointer or untyped parameter'); one of the class, a class's or an
  interface's constraint an untyped Pointer alone; one of the record constraint an ordinal's, a real's, a set's and a
  record's value; one of the constructor constraint alone any but a record's and an interface's, a procedure's name too
  where assigned. Comparisons are E2015 but = and <> of two values of T, and of one of the class, a class's or an
  interface's constraint with nil. TObject, a sealed class, a record, an ordinal type and a class reference are no
  constraint (E2510), the type parameter then unconstrained. A procedure's name given to a generic method's parameter of
  its type parameter itself is E2010, a method's of parameters E2035 (the corpus TypeParameterValuesInUnit: a unit's
  generic bodies). }

type
  IFoo = interface end;
  IBar = interface(IFoo) end;
  TBase = class end;
  TDer = class(TBase) end;
  TSealed = class sealed end;
  TRec = record X: Integer; end;
  TEnum = (eA, eB);
  TSet = set of TEnum;
  TArr = array[0..1] of Integer;
  TProcV = procedure;
  TFuncV = function: Integer;
  PInt = ^Integer;
  TK = class of TObject;
  TObj = class
    procedure M;
    procedure MP(X: Integer);
    function MF: Integer;
  end;
  TBox<T> = class
    F: T;
    function Get: T;
    procedure Put(X: T);
    procedure Test;
  end;
  TCls<T: class> = class
    procedure Put(X: T);
    procedure Test;
  end;
  TRecC<T: record> = class
    procedure Put(X: T);
    procedure Test;
  end;
  TCtor<T: constructor> = class
    procedure Put(X: T);
    procedure Test;
  end;
  TIntf<T: IFoo> = class
    procedure Test;
  end;
  TBaseC<T: TBase> = class
    procedure Test;
  end;
  TObjC<T: TObject> = class
    procedure Test;
  end;
  TIntC<T: Integer> = class end;
  TRecT<T: TRec> = class end;
  TEnumC<T: TEnum> = class end;
  TSealedC<T: TSealed> = class end;
  TKC<T: TK> = class end;
  TU = class
    class procedure One<T>(X: T); static;
    class procedure Arr<T>(const A: array of T); static;
    class procedure Body<T>; static;
  end;
  TR = record
    procedure Body<T>;
  end;

procedure Proc; begin end;
function Func: Integer; begin Result := 0; end;
procedure TObj.M; begin end;
procedure TObj.MP(X: Integer); begin end;
function TObj.MF: Integer; begin Result := 0; end;

function TBox<T>.Get: T;
begin
  Result := 0;
end;

procedure TBox<T>.Put(X: T); begin end;

procedure TBox<T>.Test;
var
  L, L2: T;
  I: Integer;
  S: string;
  O: TObject;
  B: TBase;
  Foo: IFoo;
  R: TRec;
  D: Double;
  P: Pointer;
  PV: TProcV;
  FV: TFuncV;
  Ob: TObj;
begin
  L := 0;
  L := I;
  L := 'a';
  L := S;
  L := 1.5;
  L := D;
  L := True;
  L := O;
  L := B;
  L := Foo;
  L := R;
  L := P;
  L := Proc;
  L := Func;
  L := Ob.M;
  L := PV;
  L := FV;
  L := Proc();
  L := TBase;
  L := [eA];
  L := L2;
  L := Default(T);
  F := 0;
  Put(0);
  Put('');
  Put(Proc);
  Put(PV);
  Put(FV);
  Put([1]);
  Put(L);
  if L = nil then;
  if L = 0 then;
  if L <> L2 then;
  if L < L2 then;
  if nil <> L then;
end;

procedure TCls<T>.Put(X: T); begin end;

procedure TCls<T>.Test;
var
  L, L2: T;
  I: Integer;
  O: TObject;
  B: TBase;
  P: Pointer;
  PI: PInt;
  K: TClass;
begin
  L := I;
  L := O;
  L := B;
  L := P;
  L := PI;
  L := K;
  L := nil;
  L := Proc;
  Put(O);
  Put(P);
  if L = nil then;
  if L = O then;
  if L = L2 then;
  if L < L2 then;
end;

procedure TRecC<T>.Put(X: T); begin end;

procedure TRecC<T>.Test;
var
  L: T;
  I: Integer;
  S: string;
  O: TObject;
  R: TRec;
  P: Pointer;
  C: Char;
  E: TEnum;
  St: TSet;
  A: TArr;
  V: Variant;
  PV: TProcV;
  FV: TFuncV;
  SS: ShortString;
  Cu: Currency;
begin
  L := 0;
  L := I;
  L := S;
  L := O;
  L := R;
  L := P;
  L := 1.5;
  L := C;
  L := E;
  L := St;
  L := A;
  L := V;
  L := PV;
  L := FV;
  L := SS;
  L := Cu;
  L := [];
  Put(I);
  Put([eA]);
  Put(PV);
  if L = nil then;
  if L = 0 then;
end;

procedure TCtor<T>.Put(X: T); begin end;

procedure TCtor<T>.Test;
var
  L: T;
  I: Integer;
  S: string;
  O: TObject;
  R: TRec;
  P: Pointer;
  Foo: IFoo;
  A: TArr;
  V: Variant;
  PV: TProcV;
  Ob: TObj;
begin
  L := I;
  L := S;
  L := O;
  L := R;
  L := P;
  L := Foo;
  L := A;
  L := V;
  L := PV;
  L := nil;
  L := Proc;
  L := Ob.M;
  L := TBase;
  L := Proc();
  L := [eA];
  Put(0);
  Put([1]);
  Put(Proc);
  Put(R);
  if L = nil then;
end;

procedure TIntf<T>.Test;
var
  L: T;
  I: Integer;
  O: TObject;
  P: Pointer;
  Foo: IFoo;
  Bar: IBar;
  II: IInterface;
begin
  L := I;
  L := O;
  L := P;
  L := Foo;
  L := Bar;
  L := II;
  L := nil;
  if L = nil then;
  if L = Foo then;
end;

procedure TBaseC<T>.Test;
var
  L: T;
  O: TObject;
  B: TBase;
  D: TDer;
  P: Pointer;
begin
  L := O;
  L := B;
  L := D;
  L := P;
  L := nil;
  if L = nil then;
  if L = B then;
end;

procedure TObjC<T>.Test;
var
  L: T;
  O: TObject;
begin
  L := O;
  L := nil;
  if L = nil then;
end;

class procedure TU.One<T>(X: T); begin end;
class procedure TU.Arr<T>(const A: array of T); begin end;

class procedure TU.Body<T>;
var
  L: T;
begin
  L := 0;
  L := Proc;
  One<T>(0);
  One<T>(L);
end;

procedure TR.Body<T>;
var
  L: T;
begin
  L := 'a';
end;

var
  Ob: TObj;
begin
  TU.One(Proc);
  TU.Arr([Proc]);
  TU.One(Ob.M);
  TU.One(Ob.MP);
  TU.One(Ob.MF);
  TU.One(Func);
end.
