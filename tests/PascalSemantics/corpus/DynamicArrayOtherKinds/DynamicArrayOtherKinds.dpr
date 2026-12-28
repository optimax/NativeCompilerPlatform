program DynamicArrayOtherKinds;

{ A dynamic array beside a value of another kind (TO-DO-PAS "Native Pascal: A Dynamic Array Beside a Value of Another
  Kind"), as dcc64 37.0 reports it: + and the comparisons E2008 ("Incompatible types") beside an integer, a real, a
  character, a Boolean, an enumeration, a set, a static array, an open array, an array of const, an interface, a
  pointer, a class reference, a short string, nil and the constants of those, a function's call too; E2015 beside an
  object and a record; every other operator E2015; a procedure or a procedural variable compared with one E2015, beside
  + E2008. A dynamic array compared with an untyped pointer or nil, joined to a bracketed list, and beside a variant is
  legal. Each error on dcc64's line. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSet = set of Byte;
  TArr = array of Integer;
  TStat = array[0..2] of Integer;
  TRec = record X: Integer; end;
  TCls = class end;
  TClsRef = class of TCls;
  IFoo = interface end;
  PInt = ^Integer;
  TProc = procedure;
  TFunc = function: Integer;
  TMeth = procedure of object;
  TRef = reference to procedure;

var
  DA: TArr;
  I: Integer;
  R: Double;
  AC: AnsiChar;
  E: TColor;
  ST: TSet;
  SA: TStat;
  N: IFoo;
  BO: Boolean;
  SS: ShortString;
  P: Pointer;
  PI: PInt;
  O: TCls;
  CR: TClsRef;
  RC: TRec;
  V: Variant;
  B: Boolean;
  PR: TProc;
  FU: TFunc;
  ME: TMeth;
  RF: TRef;

procedure Q;
begin
end;

procedure Open(const A: array of Integer; const C: array of const);
begin
  DA := DA + A;
  B := A = DA;
  B := DA = A;
  B := DA = C;
end;

begin
  DA := DA + I;
  DA := DA + R;
  DA := DA + AC;
  DA := DA + E;
  DA := DA + ST;
  DA := DA + SA;
  DA := DA + N;
  DA := DA + BO;
  DA := DA + SS;
  DA := DA + P;
  DA := DA + PI;
  DA := DA + O;
  DA := DA + CR;
  DA := DA + RC;
  DA := DA + nil;
  DA := I + DA;
  DA := R + DA;
  DA := ST + DA;
  DA := SA + DA;
  DA := N + DA;
  DA := P + DA;
  DA := O + DA;
  DA := DA + 1;
  DA := 1 + DA;
  DA := DA + 'a';
  DA := DA + 1.5;
  DA := DA + Red;
  DA := DA + PR;
  DA := DA + FU;
  DA := DA - I;
  DA := DA - N;
  DA := DA - P;
  DA := DA - O;
  DA := I - DA;
  DA := DA * ST;
  DA := DA / I;
  DA := DA div I;
  DA := DA and I;
  DA := DA or BO;
  DA := DA shl I;
  DA := DA - 1;
  DA := DA - PR;
  B := DA = I;
  B := DA = R;
  B := DA = AC;
  B := DA = E;
  B := DA = ST;
  B := DA = SA;
  B := DA = N;
  B := DA = BO;
  B := DA = SS;
  B := DA = O;
  B := DA = CR;
  B := I = DA;
  B := N = DA;
  B := O = DA;
  B := DA <> I;
  B := DA < I;
  B := DA >= E;
  B := DA < N;
  B := DA < P;
  B := DA < O;
  B := DA = 1;
  B := 1 = DA;
  B := DA = 1.5;
  B := DA = 'a';
  B := DA = Red;
  B := DA = [1];
  B := DA = True;
  B := DA = FU;
  B := DA = PR;
  B := PR = DA;
  B := DA < PR;
  B := DA = ME;
  B := DA = RF;
  B := DA = Q;
  B := DA = P;
  B := P = DA;
  B := DA = nil;
  B := DA = @I;
  DA := DA + [1];
  V := DA + V;
  B := DA = V;
end.
