program MathArgumentOthers;

{ Abs, Sqr, Round, Trunc, Sqrt, Int and Frac of a value they do not take, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: Abs, Sqr, Round, Trunc, Sqrt, Int and Frac Arguments Checked as dcc64's"), past MathArgumentErrors and
  MathRealArgumentErrors: of constants, in a constant's declaration too (E2008, no E2026), on the line of the closing
  parenthesis where the call goes on over several lines, left out within 10 columns after the last error on a line, as
  a statement (E2008 or E2250, no E2014), as Write's argument; and of records of operators that do not give what the
  routine needs (an Implicit operator to a string, a Trunc operator for Round). }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);
  TRI = record
    X: Integer;
    class operator Implicit(const A: TRI): Integer;
  end;
  TRS = record
    X: string;
    class operator Implicit(const A: TRS): string;
  end;
  TRT = record
    X: Double;
    class operator Trunc(const A: TRT): Int64;
  end;

class operator TRI.Implicit(const A: TRI): Integer; begin Result := A.X; end;
class operator TRS.Implicit(const A: TRS): string; begin Result := A.X; end;
class operator TRT.Trunc(const A: TRT): Int64; begin Result := 2; end;

const
  K1 = Abs('a');
  K2 = Round(5000000000);
  K3 = Round(True);
  K4 = Sqr('a');
  K5 = Trunc(5000000000);
  K6 = Abs(-5);
  K7 = Round(2.5);

var
  I: Integer; S: string; L: Int64; D: Double; SSSSSSSSSSSSSSSS: string; RI: TRI; RS: TRS; RT: TRT;

begin
  // Constants.
  I := Abs('a');
  I := Abs('abc');
  I := Abs(True);
  I := Abs(eA);
  L := Round('a');
  L := Round(True);
  L := Round('abc');
  L := Trunc('a');
  D := Sqrt('a');
  D := Sqrt(True);
  D := Int('a');
  D := Frac(True);
  I := Sqr('a');
  I := Sqr(True);
  L := Round(eA);
  D := Sqrt(eA);
  // Over several lines.
  I := Abs(
    S
    );
  I := Abs(S
    );
  L := Round(RS
    );
  L := Round(
    RS);
  D := Sqrt(S
    );
  D := Sqrt(
    S);
  I := Abs(S) +
    1;
  // Within 10 columns after the last error on a line.
  I := Abs(S)+Abs(S);
  I := Abs(S) +  Abs(S);
  I := Abs(S) +   Abs(S);
  I := Abs(S) + Abs(S) + Abs(S) + Abs(S) + Abs(S);
  I := Abs(SSSSSSSSSSSSSSSS) + Abs(S);
  L := Round(S) + Round(S);
  D := Sqrt(S) + Sqrt(S) + Sqrt(S) + Sqrt(S);
  // As a statement.
  Abs(S);
  Round(S);
  Sqrt(S);
  WriteLn(Abs(S));
  WriteLn(Round(High(Int64)));
  // Records' operators.
  D := Abs(RS);
  D := Sqrt(RS);
  L := Round(RI);
  L := Round(RT);
  L := Trunc(RT);
  D := Sqrt(RI);
  I := K6 + K7;
end.
