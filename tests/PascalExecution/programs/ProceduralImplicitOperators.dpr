program ProceduralImplicitOperators;

{ A record's class operator Implicit from a procedural type (TO-DO-PAS "Native Pascal: A Record's Implicit Operator From a
  Procedural Type"), as dcc64 37.0 converts by it in an assignment: a procedural variable (R := PA), a procedure's name, of
  the overloads the one whose procedural type takes it (R := Q, R := Q1), its address (R := @Q), a method of an object (MR :=
  O.M), a class method (MR := TFoo.CM, RR := TFoo.CM), a procedure to a reference to procedure (RR := Q) and an anonymous
  method, assigned or given to a record's parameter; assigned to a field, an element, a function's Result, an inline
  variable; a typecast too (TRec(Q)). Of operators from a procedural type and from Integer a procedure's name takes the
  first, a function's name its call's (FR := F7, FR := FV). dcc64's output. }

{$APPTYPE CONSOLE}

type
  TProc = procedure;
  TProc1 = procedure(N: Integer);
  TFunc = function: Integer;
  TMeth = procedure of object;
  TRef = reference to procedure;

  TRec = record
    Name: string;
    P: TProc;
    class operator Implicit(P: TProc): TRec;
    class operator Implicit(N: Integer): TRec;
  end;

  TRec1 = record
    Name: string;
    P: TProc1;
    class operator Implicit(P: TProc): TRec1;
    class operator Implicit(P: TProc1): TRec1;
  end;

  TFRec = record
    Name: string;
    class operator Implicit(F: TFunc): TFRec;
    class operator Implicit(N: Integer): TFRec;
  end;

  TMRec = record
    M: TMeth;
    class operator Implicit(M: TMeth): TMRec;
  end;

  TRRec = record
    R: TRef;
    class operator Implicit(R: TRef): TRRec;
  end;

  THolder = record
    R: TRec;
  end;

  TFoo = class
    Tag: Integer;
    procedure M;
    class procedure CM;
  end;

class operator TRec.Implicit(P: TProc): TRec;
begin
  Result.Name := 'TProc';
  Result.P := P;
end;

class operator TRec.Implicit(N: Integer): TRec;
begin
  Result.Name := 'Integer';
  Result.P := nil;
end;

class operator TRec1.Implicit(P: TProc): TRec1;
begin
  Result.Name := 'TProc';
  Result.P := nil;
end;

class operator TRec1.Implicit(P: TProc1): TRec1;
begin
  Result.Name := 'TProc1';
  Result.P := P;
end;

class operator TFRec.Implicit(F: TFunc): TFRec;
begin
  Result.Name := 'TFunc';
end;

class operator TFRec.Implicit(N: Integer): TFRec;
begin
  Result.Name := 'Integer';
end;

class operator TMRec.Implicit(M: TMeth): TMRec;
begin
  Result.M := M;
end;

class operator TRRec.Implicit(R: TRef): TRRec;
begin
  Result.R := R;
end;

procedure TFoo.M;
begin
  WriteLn('TFoo.M of ', Tag);
end;

class procedure TFoo.CM;
begin
  WriteLn('TFoo.CM');
end;

procedure Q;
begin
  WriteLn('Q');
end;

procedure Q1(N: Integer);
begin
  WriteLn('Q1 ', N);
end;

function F7: Integer;
begin
  Result := 7;
end;

function MakeRec: TRec;
begin
  Result := Q;
end;

procedure TakeRR(const R: TRRec);
begin
  R.R();
end;

var
  R: TRec;
  R1: TRec1;
  FR: TFRec;
  MR: TMRec;
  RR: TRRec;
  H: THolder;
  A: array[0..1] of TRec;
  PA: TProc;
  FV: TFunc;
  O: TFoo;
  Count: Integer;
begin
  PA := Q;
  R := PA;
  WriteLn(R.Name);
  R.P;
  R := Q;
  WriteLn(R.Name);
  R.P;
  R := @Q;
  R.P;
  R := 5;
  WriteLn(R.Name);
  R1 := Q1;
  WriteLn(R1.Name);
  R1.P(3);
  R1 := Q;
  WriteLn(R1.Name);
  FR := F7;
  WriteLn(FR.Name);
  FV := F7;
  FR := FV;
  WriteLn(FR.Name);
  O := TFoo.Create;
  O.Tag := 42;
  MR := O.M;
  MR.M;
  MR := TFoo.CM;
  MR.M;
  RR := Q;
  RR.R();
  RR := TFoo.CM;
  RR.R();
  Count := 0;
  RR := procedure begin Inc(Count); WriteLn('anonymous ', Count) end;
  RR.R();
  RR.R();
  TakeRR(procedure begin WriteLn('anonymous argument') end);
  R := MakeRec;
  WriteLn(R.Name);
  H.R := Q;
  WriteLn(H.R.Name);
  A[1] := Q;
  WriteLn(A[1].Name);
  A[1].P;
  var X: TRec := Q;
  WriteLn(X.Name);
  R := TRec(Q);
  WriteLn(R.Name);
  O.Free;
end.

(* Output:
TProc
Q
TProc
Q
Q
Integer
TProc1
Q1 3
TProc
Integer
Integer
TFoo.M of 42
TFoo.CM
Q
TFoo.CM
anonymous 1
anonymous 2
anonymous argument
TProc
TProc
TProc
Q
TProc
TProc
*)
