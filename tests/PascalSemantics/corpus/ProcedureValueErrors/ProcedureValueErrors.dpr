program ProcedureValueErrors;

{ A procedure's call used as a value (TO-DO-PAS "Native Pascal: E2010 for a Procedure's Call Used as a Value"), as dcc64
  37.0 reports it: a procedure's call, with or without parentheses (Randomize, Q, Q(), a method's, a class method's, an
  interface's), and a procedural value of a procedure without parameters, which Delphi calls there, give no value:
  E2010 naming it 'procedure, untyped pointer or untyped parameter' where a type takes a value (an assignment, a
  variant, an untyped pointer, Result and Exit, an argument, a for loop's bound, an array's index), E2250 given to
  overloads, E2012 as a condition, E2008, E2015 or E2010 beside an operator, E2054 written, E2008 or E2250 given to a
  System routine, E2089 cast, E2001 as a case's selector. A routine's name none of whose overloads is called without
  arguments, and a procedural value of parameters, are E2035 there. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    procedure M;
    procedure MA(X: Integer);
    class procedure CM;
  end;

  IBar = interface
    procedure M;
  end;

  TProc0 = procedure;
  TProc1 = procedure(X: Integer);
  TFunc1 = function(X: Integer): Integer;

procedure TFoo.M; begin end;
procedure TFoo.MA(X: Integer); begin end;
class procedure TFoo.CM; begin end;

procedure Q; begin end;
procedure QA(X: Integer); begin end;
procedure Take(X: Integer); begin end;
procedure TakeV(const V: Variant); begin end;
procedure Ov(X: Integer); overload; begin end;
procedure Ov(const S: string); overload; begin end;

function F: Integer;
begin
  Result := Q;
end;

function G: Integer;
begin
  Exit(Q);
end;

var
  X: Integer;
  S: string;
  B: Boolean;
  V: Variant;
  D: Double;
  E: Extended;
  O: TFoo;
  I: IBar;
  P: Pointer;
  PV: TProc0;
  P1: TProc1;
  F1: TFunc1;
  A: array[0..3] of Integer;
  T: set of Byte;

begin
  X := Randomize;
  X := Q;
  X := Q();
  X := (Q);
  S := Q;
  B := Q;
  V := Q;
  D := Q;
  P := Q;
  X := O.M;
  X := O.MA(1);
  X := TFoo.CM;
  X := I.M;
  X := PV;
  X := PV();
  V := PV;
  P := PV;
  Take(Q);
  Take(Q());
  TakeV(Q);
  TakeV(PV);
  Ov(Q);
  X := Q + 1;
  X := 1 + Q;
  X := Q * 2;
  S := Q + S;
  B := X = Q;
  B := Q = Q;
  B := Q in T;
  X := -Q;
  B := not Q;
  if Q then;
  while Q() do;
  repeat until Q;
  WriteLn(Q);
  X := Ord(Q);
  X := Length(Q);
  E := Sin(Q);
  S := ParamStr(Q);
  X := Integer(Q);
  P := Pointer(Q());
  case Q of
    1: ;
  end;
  for X := Q to 5 do;
  X := A[Q];
  X := QA;
  X := F1;
  P := P1;
  Take(P1);
  Take(QA);
  if QA then;
  X := QA + 1;
  X := -QA;
  X := Integer(QA);
  WriteLn(QA);
  WriteLn(X, F, G, B, S, D, E, V, A[0]);
  T := [];
end.
