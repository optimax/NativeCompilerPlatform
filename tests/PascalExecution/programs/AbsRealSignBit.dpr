program AbsRealSignBit;
{ Abs of a real as dcc64 37.0 computes it (TO-DO-PAS "Native Pascal: System.Math's NaN Arguments and ArcTanh(-0), as
  dcc64"): at run time its bits with the sign bit cleared, so that Abs(-0.0) is 0 and a NaN whose sign is set comes back
  positive with its payload, of a Single, a Double, an Extended and a Variant alike; of a constant folded as dcc64 folds
  it, the constant where it is not below 0 and else its negation, so that Abs(-0.0) is -0 and Abs(NaN) a positive NaN;
  System.Math's Hypot, through Abs, at -0 and a negative NaN; SinCos of Extended variables. Each value is written as its
  bits. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Math, System.Variants;

type
  TBits32 = record
    case Integer of
      0: (F: Single);
      1: (U: Cardinal);
  end;
  TBits64 = record
    case Integer of
      0: (F: Double);
      1: (U: UInt64);
  end;
  TBitsE = record
    case Integer of
      0: (F: Extended);
      1: (U: UInt64);
  end;

const
  InS: array[0..5] of Cardinal = ($80000000, $00000000, $FFC54321, $7FC12345, $FF800000, $BF800000);
  InD: array[0..5] of UInt64 = ($8000000000000000, $0000000000000000, $FFF8000000054321, $7FF8000000012345,
    $FFF0000000000000, $BFF0000000000000);
  MZ = -0.0;
  AMZ = Abs(-0.0);
  AMZ2 = Abs(MZ);
  ANaN = Abs(NaN);
  AMNaN = Abs(-NaN);
  AMInf = Abs(NegInfinity);
  AMZS: Single = Abs(-0.0);
  MinusZero: Double = -0.0;

function Hex(V: UInt64; Digits: Integer): string;
const
  Chars = '0123456789ABCDEF';
var
  I: Integer;
begin
  Result := '';
  for I := Digits - 1 downto 0 do
    Result := Result + Chars[Integer((V shr (I * 4)) and 15) + 1];
end;

procedure Show(const Name: string; const V: Double);
var
  B: TBits64;
begin
  B.F := V;
  WriteLn(Name, ' ', Hex(B.U, 16));
end;

var
  I: Integer;
  XS, RS, YS: TBits32;
  XD, RD, YD, CD: TBits64;
  XE, RE, CE: TBitsE;
  V: Variant;
begin
  try
    for I := 0 to High(InS) do
    begin
      XS.U := InS[I];
      RS.F := Abs(XS.F);
      RD.F := Abs(XS.F);
      WriteLn('Abs Single ', Hex(XS.U, 8), ' ', Hex(RS.U, 8), ' ', Hex(RD.U, 16));
    end;
    for I := 0 to High(InD) do
    begin
      XD.U := InD[I];
      RD.F := Abs(XD.F);
      XE.U := InD[I];
      RE.F := Abs(XE.F);
      V := XD.F;
      YD.F := Abs(V);
      WriteLn('Abs ', Hex(XD.U, 16), ' ', Hex(RD.U, 16), ' ', Hex(RE.U, 16), ' ', Hex(YD.U, 16));
    end;
    Show('Abs(-0.0)', AMZ);
    Show('Abs(MZ)', AMZ2);
    Show('Abs(NaN)', ANaN);
    Show('Abs(-NaN)', AMNaN);
    Show('Abs(NegInfinity)', AMInf);
    RS.F := AMZS;
    WriteLn('Single Abs(-0.0) ', Hex(RS.U, 8));
    Show('Abs(-0.0) * 1', Abs(-0.0) * 1);
    Show('Abs(MinusZero)', Abs(MinusZero));
    for I := 0 to High(InD) - 1 do
    begin
      XD.U := InD[I];
      YD.F := 0;
      RD.F := Hypot(XD.F, YD.F);
      CD.F := Hypot(YD.F, XD.F);
      Write('Hypot ', Hex(XD.U, 16), ' ', Hex(RD.U, 16), ' ', Hex(CD.U, 16));
      YD.F := 2;
      RD.F := Hypot(XD.F, YD.F);
      CD.F := Hypot(YD.F, XD.F);
      WriteLn(' ', Hex(RD.U, 16), ' ', Hex(CD.U, 16));
    end;
    for I := 0 to High(InS) - 1 do
    begin
      XS.U := InS[I];
      YS.F := 1;
      RS.F := Hypot(XS.F, YS.F);
      WriteLn('Hypot Single ', Hex(XS.U, 8), ' ', Hex(RS.U, 8));
    end;
    XE.F := 0;
    SinCos(XE.F, RE.F, CE.F);
    WriteLn('SinCos Extended ', Hex(RE.U, 16), ' ', Hex(CE.U, 16));
  except
    on E: Exception do
      WriteLn('raises ', E.ClassName, ': ', E.Message);
  end;
end.
(* Output:
Abs Single 80000000 00000000 0000000000000000
Abs Single 00000000 00000000 0000000000000000
Abs Single FFC54321 7FC54321 7FF8A86420000000
Abs Single 7FC12345 7FC12345 7FF82468A0000000
Abs Single FF800000 7F800000 7FF0000000000000
Abs Single BF800000 3F800000 3FF0000000000000
Abs 8000000000000000 0000000000000000 0000000000000000 0000000000000000
Abs 0000000000000000 0000000000000000 0000000000000000 0000000000000000
Abs FFF8000000054321 7FF8000000054321 7FF8000000054321 7FF8000000054321
Abs 7FF8000000012345 7FF8000000012345 7FF8000000012345 7FF8000000012345
Abs FFF0000000000000 7FF0000000000000 7FF0000000000000 7FF0000000000000
Abs BFF0000000000000 3FF0000000000000 3FF0000000000000 3FF0000000000000
Abs(-0.0) 8000000000000000
Abs(MZ) 8000000000000000
Abs(NaN) 7FF8000000000000
Abs(-NaN) FFF8000000000000
Abs(NegInfinity) 7FF0000000000000
Single Abs(-0.0) 80000000
Abs(-0.0) * 1 8000000000000000
Abs(MinusZero) 0000000000000000
Hypot 8000000000000000 0000000000000000 0000000000000000 4000000000000000 4000000000000000
Hypot 0000000000000000 0000000000000000 0000000000000000 4000000000000000 4000000000000000
Hypot FFF8000000054321 7FF8000000054321 7FF8000000054321 7FF8000000054321 7FF8000000054321
Hypot 7FF8000000012345 7FF8000000012345 7FF8000000012345 7FF8000000012345 7FF8000000012345
Hypot FFF0000000000000 7FF0000000000000 7FF0000000000000 7FF0000000000000 7FF0000000000000
Hypot Single 80000000 3F800000
Hypot Single 00000000 3F800000
Hypot Single FFC54321 7FC54321
Hypot Single 7FC12345 7FC12345
Hypot Single FF800000 7F800000
SinCos Extended 0000000000000000 3FF0000000000000
*)
