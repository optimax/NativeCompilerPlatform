program ParameterlessOverloadValues;

{ A routine's name of two overloads called without arguments where its call's value is wanted (TO-DO-PAS "Native
  Pascal: E2251 for Parameterless Overloads in a Bracketed List or a Procedure's Name as a Value"), as dcc64 37.0
  reports it: a function's as an element of a bracketed list, assigned, given to a set's, a dynamic array's or an open
  array's parameter, a range's bound, beside in, E2251; a procedure's given a value, E2251 before the error of a
  procedure's call there (E2010, E2089, E2054, E2008, E2012, E2001), a method's too. An E2251 leaves no line behind for
  dcc64's flood control (Amb(I, I);I := 'a' E2251 and E2010). A routine's name as an element of a list that none of
  its overloads calls without arguments is E2250, of a routine that is not overloaded E2035. }

{$APPTYPE CONSOLE}

type
  TSet = set of Byte;

  TC = class
    function F: Integer; overload;
    function F(N: Integer = 1): Integer; overload;
    procedure Q; overload;
    procedure Q(N: Integer = 1); overload;
  end;

function G: Integer; overload; begin Result := 1; end;
function G(N: Integer = 1): Integer; overload; begin Result := N; end;
procedure P; overload; begin end;
procedure P(N: Integer = 1); overload; begin end;
function H(N: Integer): Integer; overload; begin Result := N end;
function H3(N: Integer): Integer; begin Result := N end;
procedure Amb(A: Integer; B: Double); overload; begin end;
procedure Amb(A: Double; B: Integer); overload; begin end;
procedure TakeA(const A: array of Integer); begin end;
procedure TakeS(S: TSet); begin end;
procedure TakeD(A: TArray<Integer>); begin end;
procedure TakeI(I: Integer); begin end;

function TC.F: Integer; begin Result := 0; end;
function TC.F(N: Integer): Integer; begin Result := N; end;
procedure TC.Q; begin end;
procedure TC.Q(N: Integer); begin end;

procedure Lists;
var
  A: TArray<Integer>;
  S: TSet;
  C: TC;
begin
  C := TC.Create;
  A := [G];
  S := [G];
  TakeS([G]);
  TakeD([G]);
  TakeA([G]);
  A := [1, G];
  S := [1..G];
  TakeS([2..G]);
  A := [C.F];
  if 1 in [G] then WriteLn;
  A := [H];
  S := [H];
  TakeS([H]);
  TakeD([H]);
  TakeA([H]);
  A := [H3];
  S := [H3];
end;

procedure Values;
var
  I: Integer;
  D: Double;
  C: TC;
begin
  C := TC.Create;
  I := P;
  I := Integer(P);
  WriteLn(P);
  TakeI(P);
  I := P + 1;
  if P then WriteLn;
  case P of
    1: WriteLn;
  end;
  I := C.Q;
  D := P;
  Amb(I, I);I := 'a';
  P;I := 'b';
  WriteLn(D);
end;

begin
  Lists;
  Values;
end.
