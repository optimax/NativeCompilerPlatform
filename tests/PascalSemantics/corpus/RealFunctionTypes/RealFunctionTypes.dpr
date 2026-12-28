program RealFunctionTypes;

{ System's real functions that dcc64 37.0 calls (Sqrt, Sin, Cos, ArcTan, Ln, Exp, Int, Frac) give a Double, whatever their
  argument's type, as it types them (TO-DO-PAS "Native Pascal: Sqrt of a Double as a Double"): a typecast of one to Double
  as a statement is its call, one to Single, Extended or Currency E2014; Pi, which dcc64 makes inline, is no call; each
  named Double in E2010. }
{$APPTYPE CONSOLE}
type
  TRec = record X: Integer; end;
var
  D: Double; SG: Single; E: Extended; I: Integer; CU: Currency; CO: Comp; R: TRec; V: Variant; I64: Int64; RL: Real;
begin
  Double(Sqrt(D));
  Single(Sqrt(SG));
  Extended(Sqrt(E));
  Double(Sqrt(I));
  Extended(Sqrt(I));
  Double(Sqrt(SG));
  Extended(Sqrt(D));
  Double(Sqrt(E));
  Double(Sin(D));
  Double(Cos(D));
  Double(ArcTan(D));
  Double(Ln(D));
  Double(Exp(D));
  Double(Int(D));
  Double(Frac(D));
  Single(Sin(SG));
  Single(Int(SG));
  Single(Frac(SG));
  Double(Sqrt(CU));
  Currency(Sqrt(CU));
  Double(Sqrt(CO));
  Double(Sqrt(2));
  Double(Sqrt(2.5));
  Extended(Sqrt(2.5));
  Double(Sqrt(V));
  Double(Sqrt(I64));
  Double(Sqrt(RL));
  Double(Pi);
  R := Sqrt(D);
  R := Sqrt(SG);
  R := Sqrt(E);
  R := Sqrt(I);
  R := Sqrt(CU);
  R := Sqrt(CO);
  R := Sqrt(2.5);
  R := Sqrt(V);
  R := Sin(SG);
  R := Int(SG);
  R := Frac(E);
  R := Exp(I);
  R := Pi;
  R := Sqrt(RL);
end.
