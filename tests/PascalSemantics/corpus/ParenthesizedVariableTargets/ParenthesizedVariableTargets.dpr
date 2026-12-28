program ParenthesizedVariableTargets;
{ A variable in parentheses where a variable is wanted, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Variable in
  Parentheses Where dcc64 Wants a Variable"): (I) is a value, so (I) := 3, Inc((I)), Dec((I)), Read((I)), Str(5, (S)) and
  a write of its record's field, its static array's element or its string's character ((R).X := 1, (A)[1] := 1,
  (S)[1] := 'x', with (R) do X := 1) are E2064 "Left side cannot be assigned to", and (I) given to a var, an out or an
  untyped var parameter, FillChar's too, E2197 "Constant object cannot be passed as var parameter"; a global's, a local's,
  a parameter's and a field's alike, in the main block, a routine and a method. What a value in parentheses reaches may be
  written: its object's field ((O).F := 1, SetI((O).F)), its dynamic array's element ((D)[0] := 1) and its pointer's
  target ((P)^.X := 1, (PI)^ := 1); and (I) is given to a value, a const and an untyped const parameter. On dcc64's lines
  and messages. }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
    S: string;
  end;
  PRec = ^TRec;
  TObj = class
    F: Integer;
    procedure M;
  end;

procedure SetI(var X: Integer);
begin
end;

procedure GetI(out X: Integer);
begin
end;

procedure SetC(var C: Char);
begin
end;

procedure Untyped(var X);
begin
end;

procedure UntypedConst(const X);
begin
end;

procedure ValueI(X: Integer);
begin
end;

procedure ConstI(const X: Integer);
begin
end;

procedure Routine(var V: Integer; W: Integer);
var
  L: Integer;
begin
  L := 0;
  (V) := 1;
  Inc((V));
  (L) := L + 1;
  (W) := 1;
  SetI((V));
  SetI((W));
end;

procedure TObj.M;
begin
  (F) := 1;
  (Self.F) := 1;
  SetI((F));
end;

var
  I: Integer;
  S: string;
  R: TRec;
  P: PRec;
  PI: PInteger;
  O: TObj;
  A: array[1..3] of Integer;
  D: TArray<Integer>;
begin
  (I) := 3;
  ((I)) := 3;
  Inc((I));
  Dec((I), 2);
  SetI((I));
  GetI((I));
  Untyped((I));
  ValueI((I));
  ConstI((I));
  UntypedConst((I));
  (S)[1] := 'x';
  Inc((S[1]));
  SetC((S[1]));
  (S[1]) := 'y';
  (R).X := 1;
  (R.X) := 1;
  SetI((R).X);
  SetI((R.X));
  (P)^.X := 1;
  (P^).X := 1;
  (P^.X) := 1;
  (PI)^ := 1;
  (PI^) := 1;
  (O).F := 1;
  (O.F) := 1;
  SetI((O).F);
  (O) := nil;
  (A)[1] := 1;
  (A[1]) := 1;
  SetI((A)[1]);
  (D)[0] := 1;
  (D[0]) := 1;
  Str(5, (S));
  FillChar((A), SizeOf(A), 0);
  Read((I));
  with (R) do X := 1;
  with (O) do F := 1;
  Routine(I, I);
end.
