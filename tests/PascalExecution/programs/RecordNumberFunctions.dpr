program RecordNumberFunctions;

// Abs, Sqr and the real functions of a record through its class operator Implicit, as dcc64 37.0 computes them (TO-DO-PAS
// "Native Pascal: Abs, Sqr and the Real Functions of a Record Through Its Implicit Operator"): Abs and Sqr take the record
// as an Integer where an operator's result converts to one (an Int64's and a UInt64's cut to 32 bits, a Variant's
// converted, Null EVariantTypeCastError naming Integer), else as an Extended; Sqrt, Int, Frac, Sin, Cos, ArcTan, Ln and Exp
// as a Double; of several operators the one that ranks first for that type; the operator called once.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRD = record X: Double; class operator Implicit(const A: TRD): Double; end;
  TRI = record X: Integer; class operator Implicit(const A: TRI): Integer; end;
  TRL = record X: Int64; class operator Implicit(const A: TRL): Int64; end;
  TRS = record X: Single; class operator Implicit(const A: TRS): Single; end;
  TRC = record X: Currency; class operator Implicit(const A: TRC): Currency; end;
  TRV = record X: Variant; class operator Implicit(const A: TRV): Variant; end;
  TRW = record X: Word; class operator Implicit(const A: TRW): Word; end;
  TRQ = record X: UInt64; class operator Implicit(const A: TRQ): UInt64; end;
  TRU = record X: Cardinal; class operator Implicit(const A: TRU): Cardinal; end;
  TID = record
    X: Double;
    class operator Implicit(const A: TID): Integer;
    class operator Implicit(const A: TID): Double;
  end;
  TDL = record
    X: Double;
    class operator Implicit(const A: TDL): Double;
    class operator Implicit(const A: TDL): Int64;
  end;
  TIS = record
    X: Integer;
    class operator Implicit(const A: TIS): Integer;
    class operator Implicit(const A: TIS): Single;
  end;
  TBW = record
    X: Integer;
    class operator Implicit(const A: TBW): Byte;
    class operator Implicit(const A: TBW): Word;
  end;
  TVD = record
    X: Double;
    class operator Implicit(const A: TVD): Variant;
    class operator Implicit(const A: TVD): Double;
  end;
  TCL = record
    X: Integer;
    class operator Implicit(const A: TCL): Cardinal;
    class operator Implicit(const A: TCL): Int64;
  end;
  TSD = record
    X: Double;
    class operator Implicit(const A: TSD): Single;
    class operator Implicit(const A: TSD): Double;
  end;
  TCD = record
    X: Double;
    class operator Implicit(const A: TCD): Currency;
    class operator Implicit(const A: TCD): Double;
  end;
  TLQ = record
    X: Integer;
    class operator Implicit(const A: TLQ): Int64;
    class operator Implicit(const A: TLQ): UInt64;
  end;

class operator TRD.Implicit(const A: TRD): Double; begin Write('[Double] '); Result := A.X; end;
class operator TRI.Implicit(const A: TRI): Integer; begin Write('[Integer] '); Result := A.X; end;
class operator TRL.Implicit(const A: TRL): Int64; begin Write('[Int64] '); Result := A.X; end;
class operator TRS.Implicit(const A: TRS): Single; begin Write('[Single] '); Result := A.X; end;
class operator TRC.Implicit(const A: TRC): Currency; begin Write('[Currency] '); Result := A.X; end;
class operator TRV.Implicit(const A: TRV): Variant; begin Write('[Variant] '); Result := A.X; end;
class operator TRW.Implicit(const A: TRW): Word; begin Write('[Word] '); Result := A.X; end;
class operator TRQ.Implicit(const A: TRQ): UInt64; begin Write('[UInt64] '); Result := A.X; end;
class operator TRU.Implicit(const A: TRU): Cardinal; begin Write('[Cardinal] '); Result := A.X; end;
class operator TID.Implicit(const A: TID): Integer; begin Write('[Integer] '); Result := Trunc(A.X); end;
class operator TID.Implicit(const A: TID): Double; begin Write('[Double] '); Result := A.X; end;
class operator TDL.Implicit(const A: TDL): Double; begin Write('[Double] '); Result := A.X; end;
class operator TDL.Implicit(const A: TDL): Int64; begin Write('[Int64] '); Result := Trunc(A.X); end;
class operator TIS.Implicit(const A: TIS): Integer; begin Write('[Integer] '); Result := A.X; end;
class operator TIS.Implicit(const A: TIS): Single; begin Write('[Single] '); Result := A.X; end;
class operator TBW.Implicit(const A: TBW): Byte; begin Write('[Byte] '); Result := A.X; end;
class operator TBW.Implicit(const A: TBW): Word; begin Write('[Word] '); Result := A.X; end;
class operator TVD.Implicit(const A: TVD): Variant; begin Write('[Variant] '); Result := A.X; end;
class operator TVD.Implicit(const A: TVD): Double; begin Write('[Double] '); Result := A.X; end;
class operator TCL.Implicit(const A: TCL): Cardinal; begin Write('[Cardinal] '); Result := A.X; end;
class operator TCL.Implicit(const A: TCL): Int64; begin Write('[Int64] '); Result := A.X; end;
class operator TSD.Implicit(const A: TSD): Single; begin Write('[Single] '); Result := A.X; end;
class operator TSD.Implicit(const A: TSD): Double; begin Write('[Double] '); Result := A.X; end;
class operator TCD.Implicit(const A: TCD): Currency; begin Write('[Currency] '); Result := A.X; end;
class operator TCD.Implicit(const A: TCD): Double; begin Write('[Double] '); Result := A.X; end;
class operator TLQ.Implicit(const A: TLQ): Int64; begin Write('[Int64] '); Result := A.X; end;
class operator TLQ.Implicit(const A: TLQ): UInt64; begin Write('[UInt64] '); Result := A.X; end;

procedure Which(X: Integer); overload; begin WriteLn('Integer ', X); end;
procedure Which(X: Int64); overload; begin WriteLn('Int64 ', X); end;
procedure Which(X: Cardinal); overload; begin WriteLn('Cardinal ', X); end;
procedure Which(X: Single); overload; begin WriteLn('Single ', X:0:4); end;
procedure Which(X: Double); overload; begin WriteLn('Double ', X:0:4); end;
procedure Which(X: Extended); overload; begin WriteLn('Extended ', X:0:4); end;
procedure Which(X: Currency); overload; begin WriteLn('Currency ', X:0:4); end;
procedure Which(const X: Variant); overload; begin WriteLn('Variant ', VarToStr(X)); end;

var
  Made: Integer;

function MakeRD(X: Double): TRD;
begin
  Inc(Made);
  Result.X := X;
end;

var
  RD: TRD; RI: TRI; RL: TRL; RS: TRS; RC: TRC; RV: TRV; RW: TRW; RQ: TRQ; RU: TRU;
  ID: TID; DL: TDL; IS_: TIS; BW: TBW; VD: TVD; CL: TCL; SD: TSD; CD: TCD; LQ: TLQ;
  I: Integer; D: Double; E: Extended;
begin
  RD.X := -2.5; RI.X := -7; RL.X := -5000000000; RS.X := -1.5; RC.X := -4.5; RV.X := -6;
  RW.X := 65535; RQ.X := High(UInt64); RU.X := 3000000000;
  WriteLn('Abs');
  Which(Abs(RD)); Which(Abs(RI)); Which(Abs(RL)); Which(Abs(RS)); Which(Abs(RC));
  Which(Abs(RV)); Which(Abs(RW)); Which(Abs(RQ)); Which(Abs(RU));
  WriteLn('Sqr');
  Which(Sqr(RD)); Which(Sqr(RI)); Which(Sqr(RL)); Which(Sqr(RS)); Which(Sqr(RC));
  Which(Sqr(RV)); Which(Sqr(RW)); Which(Sqr(RQ)); Which(Sqr(RU));
  WriteLn('Sizes ', SizeOf(Abs(RD)), ' ', SizeOf(Abs(RI)), ' ', SizeOf(Sqr(RL)), ' ', SizeOf(Sqr(RC)));
  WriteLn('Real functions');
  RD.X := 2.25; RI.X := 9; RL.X := 5000000000; RC.X := 6.25; RV.X := 0.5; RW.X := 300;
  Which(Sqrt(RD)); Which(Sqrt(RI)); Which(Sqrt(RL)); Which(Sqrt(RC)); Which(Sqrt(RV)); Which(Sqrt(RW)); Which(Sqrt(RQ));
  Which(Int(RD)); Which(Int(RL)); Which(Frac(RD)); Which(Frac(RC)); Which(Frac(RV));
  Which(Sin(RV)); Which(Cos(RI)); Which(ArcTan(RD)); Which(Ln(RW)); Which(Exp(RI));
  WriteLn('Variants');
  RV.X := 2.5; Which(Abs(RV)); Which(Sqr(RV)); Which(Frac(RV));
  RV.X := -3.5; Which(Abs(RV)); Which(Sqr(RV));
  RV.X := '-12'; Which(Abs(RV)); Which(Sqrt(RV));
  RV.X := True; Which(Abs(RV)); Which(Sqrt(RV));
  RV.X := Unassigned; Which(Abs(RV)); Which(Sqr(RV)); Which(Exp(RV));
  try RV.X := Null; Which(Abs(RV)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  try RV.X := 'abc'; Which(Sqr(RV)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  try RV.X := Null; Which(Sqrt(RV)); except on X: Exception do WriteLn(X.ClassName, ': ', X.Message); end;
  WriteLn('Two operators');
  ID.X := -2.75; DL.X := -2.75; IS_.X := -4; BW.X := 300; VD.X := -2.5; CL.X := -5; SD.X := -1.25; CD.X := -1.5; LQ.X := -6;
  Which(Abs(ID)); Which(Sqr(ID)); Which(Frac(ID));
  Which(Abs(DL)); Which(Sqr(DL)); Which(Frac(DL));
  Which(Abs(IS_)); Which(Frac(IS_));
  Which(Abs(BW)); Which(Sqr(BW));
  Which(Abs(VD)); Which(Frac(VD));
  Which(Abs(CL)); Which(Sqr(CL)); Which(Sqrt(CL));
  Which(Abs(SD)); Which(Frac(SD));
  Which(Abs(CD)); Which(Sqr(CD)); Which(Frac(CD));
  Which(Abs(LQ)); Which(Sqr(LQ));
  WriteLn('Values');
  RI.X := -7;
  I := Abs(RI) + Sqr(RI);
  WriteLn(I);
  D := Sqrt(MakeRD(16)) + Abs(MakeRD(-0.5));
  WriteLn(D:0:4, ' ', Made);
  E := Sqr(MakeRD(1.5));
  WriteLn(E:0:4, ' ', Made);
  WriteLn(Abs(RI):4, Frac(MakeRD(2.125)):8:3);
end.

(* Output:
Abs
[Double] Extended 2.5000
[Integer] Integer 7
[Int64] Integer 705032704
[Single] Extended 1.5000
[Currency] Extended 4.5000
[Variant] Integer 6
[Word] Integer 65535
[UInt64] Integer 1
[Cardinal] Integer 1294967296
Sqr
[Double] Extended 6.2500
[Integer] Integer 49
[Int64] Integer 1489240064
[Single] Extended 2.2500
[Currency] Extended 20.2500
[Variant] Integer 36
[Word] Integer -131071
[UInt64] Integer 1
[Cardinal] Integer -494665728
Sizes 8 4 4 8
Real functions
[Double] Double 1.5000
[Integer] Double 3.0000
[Int64] Double 70710.6781
[Currency] Double 2.5000
[Variant] Double 0.7071
[Word] Double 17.3205
[UInt64] Double 4294967296.0000
[Double] Double 2.0000
[Int64] Double 5000000000.0000
[Double] Double 0.2500
[Currency] Double 0.2500
[Variant] Double 0.5000
[Variant] Double 0.4794
[Integer] Double -0.9111
[Double] Double 1.1526
[Word] Double 5.7038
[Integer] Double 8103.0839
Variants
[Variant] Integer 2
[Variant] Integer 4
[Variant] Double 0.5000
[Variant] Integer 4
[Variant] Integer 16
[Variant] Integer 12
[Variant] Double Nan
[Variant] Integer 1
[Variant] Double Nan
[Variant] Integer 0
[Variant] Integer 0
[Variant] Double 1.0000
[Variant] EVariantTypeCastError: Could not convert variant of type (Null) into type (Integer)
[Variant] EVariantTypeCastError: Could not convert variant of type (UnicodeString) into type (Integer)
[Variant] EVariantTypeCastError: Could not convert variant of type (Null) into type (Double)
Two operators
[Integer] Integer 2
[Integer] Integer 4
[Double] Double -0.7500
[Int64] Integer 2
[Int64] Integer 4
[Double] Double -0.7500
[Integer] Integer 4
[Single] Double 0.0000
[Word] Integer 300
[Word] Integer 90000
[Variant] Integer 2
[Double] Double -0.5000
[Int64] Integer 5
[Int64] Integer 25
[Cardinal] Double 65536.0000
[Double] Extended 1.2500
[Double] Double -0.2500
[Double] Extended 1.5000
[Double] Extended 2.2500
[Double] Double -0.5000
[UInt64] Integer 6
[UInt64] Integer 36
Values
[Integer] [Integer] 56
[Double] [Double] 4.5000 2
[Double] 2.2500 3
[Integer]    7[Double]    0.125
*)
