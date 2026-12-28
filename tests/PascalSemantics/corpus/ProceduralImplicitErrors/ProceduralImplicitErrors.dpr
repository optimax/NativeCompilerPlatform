program ProceduralImplicitErrors;

// A record's class operator Implicit from a procedural type, where dcc64 37.0 does not convert by it (TO-DO-PAS "Native
// Pascal: A Record's Implicit Operator From a Procedural Type"): a procedure's name or procedural value given to a record's
// parameter, to Exit, or in parentheses is its call, no value; a function's name is its call (its result's type named);
// a procedure no operator's procedural type takes, an instance method through its type, are named 'Procedure'; a
// routine's address that two operators take is a Pointer.

{$APPTYPE CONSOLE}

type
  TProc = procedure;
  TProc1 = procedure(N: Integer);
  TFunc = function: Integer;
  TRef = reference to procedure;

  TRec = record
    Name: string;
    class operator Implicit(P: TProc): TRec;
    class operator Implicit(P: TProc1): TRec;
  end;

  TFRec = record
    F: TFunc;
    class operator Implicit(F: TFunc): TFRec;
  end;

  TRRec = record
    R: TRef;
    class operator Implicit(R: TRef): TRRec;
  end;

  TFoo = class
    procedure M;
  end;

class operator TRec.Implicit(P: TProc): TRec;
begin
  Result.Name := 'TProc';
end;

class operator TRec.Implicit(P: TProc1): TRec;
begin
  Result.Name := 'TProc1';
end;

class operator TFRec.Implicit(F: TFunc): TFRec;
begin
  Result.F := F;
end;

class operator TRRec.Implicit(R: TRef): TRRec;
begin
  Result.R := R;
end;

procedure TFoo.M;
begin
end;

procedure Q;
begin
end;

procedure Q2(N, M: Integer);
begin
end;

function F7: Integer;
begin
  Result := 7;
end;

procedure TakeRec(const R: TRec);
begin
end;

function ExitRec: TRec;
begin
  Exit(Q);
end;

var
  R: TRec;
  FR: TFRec;
  RR: TRRec;
  PA: TProc;
begin
  PA := Q;
  TakeRec(Q);
  TakeRec(PA);
  TakeRec(@Q);
  R := (Q);
  R := (PA);
  FR := F7;
  R := Q2;
  R := TFoo.M;
  RR := TFoo.M;
  R := ExitRec;
end.
