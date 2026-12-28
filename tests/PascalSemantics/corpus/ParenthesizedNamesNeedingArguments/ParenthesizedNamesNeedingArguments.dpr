program ParenthesizedNamesNeedingArguments;

{ A routine's name in parentheses none of whose overloads is called without arguments (TO-DO-PAS "Native Pascal: A
  Routine's Name in Parentheses That Needs Arguments"), as dcc64 37.0 reports it: its call without them wherever it is,
  E2250 for overloads, one declared overload alone too, E2035 for a routine that is not overloaded; assigned, beside an
  operator, written, given to a parameter of a value, of overloads, of a procedural type, of an open array or untyped,
  in a condition, a typecast, a case selector, a bracketed list, after @, called, a helper's method named through it,
  given to System's routines, a method's and a procedure's, a function's own name in its body. Exit's value in a
  procedure is E2025 alone, its own errors left out. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TF = function(N: Integer): Integer;

  TC = class
    function M(N: Integer): Integer; overload;
    function M(S: string): Integer; overload;
    function M3(N: Integer): Integer;
  end;

function TC.M(N: Integer): Integer; begin Result := N; end;
function TC.M(S: string): Integer; begin Result := 0; end;

function TC.M3(N: Integer): Integer;
begin
  M3 := N;
  Result := (M3) + 1;
end;

function H(N: Integer): Integer; overload; begin Result := N end;
function H(S: string): Integer; overload; begin Result := 0 end;
function H1(N: Integer): Integer; overload; begin Result := N end;
function H3(N: Integer): Integer; begin Result := N end;
procedure P(N: Integer); overload; begin end;
procedure P(S: string); overload; begin end;
procedure P3(N: Integer); begin end;
procedure TakeI(I: Integer); begin end;
procedure TakeO(I: Integer); overload; begin end;
procedure TakeO(S: string); overload; begin end;
procedure TakeF(F: TF); begin end;
procedure TakeV(const V: Variant); begin end;
procedure TakeA(const A: array of Integer); begin end;
procedure TakeU(const U); begin end;

function G(N: Integer): Integer; overload;
begin
  G := N;
  Result := (G) + 2;
end;

function G(S: string): Integer; overload;
begin
  Result := 0;
end;

procedure Q;
begin
  Exit((H));
end;

procedure Q2;
begin
  Exit(Missing);
end;

procedure Values;
var
  I: Integer;
  C: TC;
  F: TF;
  Ptr: Pointer;
  V: Variant;
  S: set of Byte;
  A: TArray<Integer>;
  Str: string;
begin
  C := TC.Create;
  I := (H);
  I := (H1);
  I := (H3);
  I := ((H));
  I := ((H3));
  I := (H) + 1;
  I := (H3) + 1;
  WriteLn((H));
  WriteLn((H3));
  TakeI((H));
  TakeI((H3));
  TakeO((H));
  TakeO((H3));
  if (H) = 0 then WriteLn;
  if (H3) = 0 then WriteLn;
  I := (C.M);
  I := (C.M3);
  I := (P);
  I := (P3);
  I := Integer((H));
  I := Integer((H3));
  case (H) of 1: WriteLn; end;
  case (H3) of 1: WriteLn; end;
  F := (H);
  F := (H3);
  TakeF((H));
  TakeF((H3));
  Ptr := @(H);
  Ptr := @(H3);
  Ptr := (H);
  Ptr := (H3);
  V := (H);
  TakeV((H3));
  TakeA([(H)]);
  A := [(H3)];
  S := [(H)];
  TakeU((H));
  I := (H)(5);
  I := (H3)(5);
  Str := (H).ToString;
  Str := (H3).ToString;
  I := Ord((H));
  I := Length((H3));
  I := High((H));
  Inc(I, (H));
  WriteLn(I, Str, F <> nil, Ptr <> nil, V, A[0], 1 in S);
end;

begin
  Values;
  Q;
  Q2;
end.
