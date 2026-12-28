program TruncRoundConstantRange;

{ Trunc and Round of a real constant beyond Int64's range, of NaN and of an infinity, as dcc64 37.0 folds them (TO-DO-PAS
  "Native Pascal: Trunc and Round of a Real Beyond Int64, NaN or Infinity"): Low(Int64), no error, and W1012 where an
  Integer, a Cardinal, a Byte or a typed constant of one takes it. }

{$APPTYPE CONSOLE}

uses
  System.Math;

const
  Big = 1e30;
  CT = Trunc(1e19);
  CR = Round(-1e19);
  CN = Trunc(NaN);
  CI = Round(Infinity);
  CB = Trunc(Big) + 1;
  TI: Integer = Trunc(1e30);
  TL: Int64 = Round(NegInfinity);

var
  I: Integer;
  C: Cardinal;
  B: Byte;
  L: Int64;
begin
  L := Trunc(1e30);
  I := Trunc(1e30);
  I := Round(NaN);
  C := Trunc(-1e25);
  B := Round(Infinity);
  I := CT;
  L := CB;
  WriteLn(L, I, C, B, CR, CN, CI, TI, TL);
end.
