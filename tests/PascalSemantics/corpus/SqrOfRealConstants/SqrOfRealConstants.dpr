program SqrOfRealConstants;

{ Sqr of a real constant, which dcc64 37.0 does not fold (TO-DO-PAS "Native Pascal: E2026 for Sqr of a Real Constant in a
  Const Declaration"): E2026 where a constant is wanted, a true constant's, a typed constant's, an initialized
  variable's, a default parameter's value, an array's bound, a case label; Sqr of an integer constant, Abs, Round and
  Trunc of a real one fold. In a statement Sqr of a real constant is a value. }

{$APPTYPE CONSOLE}

const
  KR = 2.0;
  K1 = Sqr(2.5);
  K2: Double = Sqr(1.5);
  K3 = Sqr(3);
  K4 = Abs(-2.5);
  K5 = Round(2.5);
  K6 = Sqr(K4);
  K7 = Sqr(KR) + 1;
  K8 = Trunc(Sqr(KR));
  K9 = Trunc(KR * KR);

var
  V: Double = Sqr(2.0);
  A: array[0..Trunc(Sqr(KR))] of Integer;
  X: Double;
  I: Integer;

procedure P(Y: Double = Sqr(2.0));
begin
end;

begin
  X := Sqr(2.5);
  X := Sqr(KR) + K4;
  I := 4;
  case I of
    Trunc(Sqr(2.0)): WriteLn(X);
  end;
  WriteLn(K3, K5, K9, X, Sqr(KR));
end.
