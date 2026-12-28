program RecordNumberArguments;

{ Abs, Sqr and the real functions of a record through its class operator Implicit, as dcc64 37.0 types and checks them
  (TO-DO-PAS "Native Pascal: Abs, Sqr and the Real Functions of a Record Through Its Implicit Operator"): Abs and Sqr an
  Integer where an operator's result converts to one (E2010 names it), else an Extended (E2010 'Double'); the real
  functions a Double; a record no operator converts, or whose operators rank alike (to Byte and to Word for a Double),
  E2008 for Abs and Sqr and E2250 for the real functions, Sin, Cos, ArcTan, Ln and Exp of a value they do not take too. }

{$APPTYPE CONSOLE}

type
  TRD = record X: Double; class operator Implicit(const A: TRD): Double; end;
  TRI = record X: Integer; class operator Implicit(const A: TRI): Integer; end;
  TRL = record X: Int64; class operator Implicit(const A: TRL): Int64; end;
  TRS = record X: Single; class operator Implicit(const A: TRS): Single; end;
  TRC = record X: Currency; class operator Implicit(const A: TRC): Currency; end;
  TRV = record X: Variant; class operator Implicit(const A: TRV): Variant; end;
  TRT = record X: string; class operator Implicit(const A: TRT): string; end;
  TRB = record X: Boolean; class operator Implicit(const A: TRB): Boolean; end;
  TRX = record X: Double; class operator Explicit(const A: TRX): Double; end;
  TRP = record X: Integer; end;
  TBW = record
    X: Integer;
    class operator Implicit(const A: TBW): Byte;
    class operator Implicit(const A: TBW): Word;
  end;

class operator TRD.Implicit(const A: TRD): Double; begin Result := A.X; end;
class operator TRI.Implicit(const A: TRI): Integer; begin Result := A.X; end;
class operator TRL.Implicit(const A: TRL): Int64; begin Result := A.X; end;
class operator TRS.Implicit(const A: TRS): Single; begin Result := A.X; end;
class operator TRC.Implicit(const A: TRC): Currency; begin Result := A.X; end;
class operator TRV.Implicit(const A: TRV): Variant; begin Result := A.X; end;
class operator TRT.Implicit(const A: TRT): string; begin Result := A.X; end;
class operator TRB.Implicit(const A: TRB): Boolean; begin Result := A.X; end;
class operator TRX.Explicit(const A: TRX): Double; begin Result := A.X; end;
class operator TBW.Implicit(const A: TBW): Byte; begin Result := A.X; end;
class operator TBW.Implicit(const A: TBW): Word; begin Result := A.X; end;

var
  RD: TRD; RI: TRI; RL: TRL; RS: TRS; RC: TRC; RV: TRV; RT: TRT; RB: TRB; RX: TRX; RP: TRP; BW: TBW;
  I: Integer; D: Double; S: string; B: Boolean; P: Pointer;
begin
  // Taken.
  D := Abs(RD);
  I := Abs(RI);
  I := Sqr(RL);
  I := Abs(RV);
  I := Abs(BW);
  D := Sqrt(RI);
  D := Sin(RD);
  D := Frac(RC);
  // Their types.
  I := Abs(RD);
  I := Abs(RS);
  I := Sqr(RC);
  S := Abs(RL);
  S := Sqr(RV);
  I := Sqrt(RL);
  I := Int(RV);
  I := Sin(RD);
  I := Exp(RI);
  // Refused.
  I := Abs(RT);
  I := Abs(RB);
  I := Sqr(RX);
  I := Abs(RP);
  D := Sqrt(BW);
  D := Frac(RB);
  D := Sin(RX);
  D := Cos(S);
  D := ArcTan(B);
  D := Ln(RT);
  D := Exp(P);
end.
