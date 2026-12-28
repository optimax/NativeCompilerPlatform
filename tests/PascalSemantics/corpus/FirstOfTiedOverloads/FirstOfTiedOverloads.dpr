program FirstOfTiedOverloads;

{ A call of overloads that tie (TO-DO-PAS "Native Pascal: E2010 After E2251 of a Parenthesized Call in a Bracketed
  List"), as dcc64 37.0 goes on after its E2251: the first of those that tie is the call's, its result checked where it
  goes. A procedure's call written with parentheses in a bracketed list is no value there, as its name is: E2010 naming
  a dynamic or an open array's element type and 'procedure, untyped pointer or untyped parameter', a set's list's after
  an element of an ordinal type, as a set's first the set's type and 'Set', beside in the value's type; E2150 in an
  array of const. A function's result goes where its type goes: T := G() of functions of an Integer E2010, I := OXF(I, I)
  of a first that gives a string E2010. }

{$APPTYPE CONSOLE}

type
  TSet = set of Byte;
  TPP = procedure;

  TC = class
    procedure Q; overload;
    procedure Q(N: Integer = 1); overload;
  end;

procedure TC.Q; begin end;
procedure TC.Q(N: Integer); begin end;

procedure P; overload; begin end;
procedure P(N: Integer = 1); overload; begin end;
function G: Integer; overload; begin Result := 0 end;
function G(N: Integer = 1): Integer; overload; begin Result := 0 end;
function H(N: Integer = 1): string; overload; begin Result := '' end;
function H: Integer; overload; begin Result := 0 end;
function OXF(A: Integer; B: Double): string; overload; begin Result := '' end;
function OXF(A: Double; B: Integer): Integer; overload; begin Result := 0 end;
function OYF(A: Double; B: Integer): Integer; overload; begin Result := 0 end;
function OYF(A: Integer; B: Double): string; overload; begin Result := '' end;
function O3(A: Integer): string; overload; begin Result := '' end;
function O3(A: Int64; B: Integer = 0): Integer; overload; begin Result := 0 end;
function O3(A: Integer; B: string = ''): Double; overload; begin Result := 0 end;
procedure PX(A: Integer; B: Double); overload; begin end;
procedure PX(A: Double; B: Integer); overload; begin end;
function OTie(A: Double): TSet; overload; begin Result := [] end;
function OTie(A: Currency): Integer; overload; begin Result := 0 end;
procedure TakeA(const A: array of Integer); begin end;
procedure TakeS(S: TSet); begin end;
procedure TakeD(A: TArray<Integer>); begin end;
procedure TakeAP(A: TArray<TPP>); begin end;
procedure TakeOP(const A: array of TPP); begin end;
procedure TakeC(const A: array of const); begin end;
procedure TakeI(I: Integer); begin end;

procedure Lists;
var
  A: TArray<Integer>;
  S: TSet;
  AP: TArray<TPP>;
  C: TC;
begin
  A := [1, C.Q()];
  A := [C.Q()];
  S := [1, C.Q()];
  S := [C.Q()];
  A := [P()];
  A := [1, P()];
  S := [P()];
  S := [1, P()];
  AP := [P()];
  TakeS([P()]);
  TakeD([P()]);
  TakeA([P()]);
  TakeA([1, P()]);
  TakeAP([P()]);
  TakeOP([P()]);
  TakeC([P()]);
  if 1 in [P()] then WriteLn;
  S := [1..P()];
  A := A + [P()];
  A := [G()];
  S := [1, G()];
end;

procedure Values;
var
  I: Integer;
  T: string;
  D: Double;
  C: TC;
begin
  I := P();
  TakeI(P());
  WriteLn(P());
  T := G();
  T := C.Q();
  I := OXF(I, I);
  T := OXF(I, I);
  I := OYF(I, I);
  T := OYF(I, I);
  T := G;
  T := H;
  I := H;
  T := H();
  I := H();
  T := O3(1);
  I := O3(1);
  I := PX(I, I);
  T := OTie(I);
  I := OTie(I);
  D := OXF(I, I) + 1;
end;

begin
  Lists;
  Values;
end.
