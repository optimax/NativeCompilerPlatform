program OperatorRecordTypes;

{$APPTYPE CONSOLE}

// Records' class operators without their record's type, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2518 for a
// Class Operator Without Its Record's Type"): an operator none of whose parameters is of the record's type (its result's
// aside; a var or const parameter's taken) E2518; a conversion operator (Implicit, Explicit) whose parameter and result are
// not exactly one of them of the record's type, none or both, E2521; each at the heading's semicolon, the record named as
// E2010 names it (a nested record's after its outer one's, a generic one's with its type parameters, a record of no name's
// ':1'), after E2435 in a record of no name and in a routine's. The operators are declared all the same (E2065 for those
// not implemented). dcc64's lines. Written for these checks.

type
  TR = record
    X: Integer;
    class operator Add(A, B: Integer): Integer;
    class operator Subtract(A: TR; B: Integer): TR;
    class operator Implicit(A: Integer): TR;
    class operator Negative(
      A: Integer)
      : Integer;
    class operator Equal(A, B: Integer): Boolean;
    class operator Multiply(A: Integer; B: TR): Integer;
    class operator Explicit(A: Double): Integer;
    class operator IntDivide(A, B: Integer): TR;
    class operator Modulus(var A: TR; B: Integer): Integer;
    class operator BitwiseAnd(const A: TR; B: Integer): Integer;
    class operator Inc(A: Integer): Integer
      ;
    class operator LogicalNot(A: Integer): Integer; overload;
    class operator LogicalNot(A: TR): TR; overload;
    class operator In(A: Integer; B: TR): Boolean;
  end;
  TC = record
    class operator Implicit(A: TC): TC;
    class operator Explicit(A: TC): Double;
  end;
  TG<T> = record
    class operator Add(A, B: T): T;
    class operator Subtract(A: TG<T>; B: T): T;
  end;
  TOuter = record
    type TIn = record
      class operator Add(A, B: Integer): Integer;
    end;
  end;

class operator TR.Add(A, B: Integer): Integer;
begin
  Result := A + B;
end;

class operator TR.Subtract(A: TR; B: Integer): TR;
begin
  Result := A;
end;

class operator TR.Implicit(A: Integer): TR;
begin
  Result.X := A;
end;

class operator TR.Negative(A: Integer): Integer;
begin
  Result := -A;
end;

class operator TR.Equal(A, B: Integer): Boolean;
begin
  Result := A = B;
end;

class operator TR.Multiply(A: Integer; B: TR): Integer;
begin
  Result := A;
end;

class operator TR.Explicit(A: Double): Integer;
begin
  Result := 0;
end;

class operator TR.IntDivide(A, B: Integer): TR;
begin
  Result.X := A div B;
end;

class operator TR.Modulus(var A: TR; B: Integer): Integer;
begin
  Result := B;
end;

class operator TR.BitwiseAnd(const A: TR; B: Integer): Integer;
begin
  Result := B;
end;

class operator TR.Inc(A: Integer): Integer;
begin
  Result := A + 1;
end;

class operator TR.LogicalNot(A: Integer): Integer;
begin
  Result := A;
end;

class operator TR.LogicalNot(A: TR): TR;
begin
  Result := A;
end;

class operator TR.In(A: Integer; B: TR): Boolean;
begin
  Result := A = B.X;
end;

class operator TC.Implicit(A: TC): TC;
begin
  Result := A;
end;

class operator TC.Explicit(A: TC): Double;
begin
  Result := 0;
end;

class operator TG<T>.Add(A, B: T): T;
begin
  Result := A;
end;

class operator TG<T>.Subtract(A: TG<T>; B: T): T;
begin
  Result := B;
end;

class operator TOuter.TIn.Add(A, B: Integer): Integer;
begin
  Result := A + B;
end;

procedure P;
type
  TL = record
    class operator Add(A, B: Integer): Integer;
  end;
begin
end;

var
  V: record
    X: Integer;
    class operator Add(A, B: Integer): Integer;
    class operator Negative(A: Integer): Integer;
  end;

begin
  V.X := 1;
  P;
  WriteLn(V.X);
end.
