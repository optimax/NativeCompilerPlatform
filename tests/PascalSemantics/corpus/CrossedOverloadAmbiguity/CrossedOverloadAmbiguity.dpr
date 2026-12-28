program CrossedOverloadAmbiguity;

{ Overloads neither of which is as good on every argument, as dcc64 37.0 ranks them (TO-DO-PAS "Native Pascal: E2251 for
  Overloads Neither of Which Wins on Every Argument"): by their conversions' classes first (none lost, to a Variant, values
  lost), one of a better class on an argument and of no worse one on any winning, whatever the conversions themselves
  ((Integer, Variant) and (Int64, Integer) given two Integers: the second; (Integer, Integer) and (Int64, Int64) given an
  Integer and an Int64: the second); where the classes are alike on every argument, by the conversions so, else E2251
  ((Integer, Double) and (Double, Integer), (Integer, WideString) and (Int64, string) given an Integer and a string,
  (Variant, Double) and (Currency, Variant) given two Extendeds, (Single, Single) and (Double, Currency) given two
  Integers, a Currency ranking with a Single as with no other); a parameter left to its default ranks nothing (P(I) of
  (Integer) and (Integer, Integer = 0) E2251; (Integer, Integer = 0) and (Int64): the first). }

{$APPTYPE CONSOLE}

procedure IntDouble(X: Integer; Y: Double); overload; begin end;
procedure IntDouble(X: Double; Y: Integer); overload; begin end;
procedure VarCurr(const X: Variant; Y: Double); overload; begin end;
procedure VarCurr(X: Currency; const Y: Variant); overload; begin end;
procedure IntInt64(X: Integer; Y: Int64); overload; begin end;
procedure IntInt64(X: Int64; Y: Integer); overload; begin end;
procedure ByteInt(X: Byte; Y: Integer); overload; begin end;
procedure ByteInt(X: Integer; Y: Byte); overload; begin end;
procedure SingleCurr(X: Single; Y: Single); overload; begin end;
procedure SingleCurr(X: Double; Y: Currency); overload; begin end;
procedure IntStr(X: Integer; const Y: WideString); overload; begin end;
procedure IntStr(X: Int64; const Y: string); overload; begin end;
procedure IntVar(X: Integer; const Y: Variant); overload; begin end;
procedure IntVar(X: Int64; Y: Integer); overload; begin end;
procedure Pairs(X: Integer; Y: Integer); overload; begin end;
procedure Pairs(X: Int64; Y: Int64); overload; begin end;
procedure Three(X: Integer; Y: Double); overload; begin end;
procedure Three(X: Double; Y: Integer); overload; begin end;
procedure Three(X: Int64; Y: Int64); overload; begin end;
procedure Defaulted(X: Integer); overload; begin end;
procedure Defaulted(X: Integer; Y: Integer = 0); overload; begin end;
procedure DefaultedWider(X: Integer; Y: Integer = 0); overload; begin end;
procedure DefaultedWider(X: Int64); overload; begin end;
procedure DefaultedLossy(X: Integer; Y: Byte = 0); overload; begin end;
procedure DefaultedLossy(X: Byte); overload; begin end;
procedure TwoDefaults(X: Integer; Y: Integer = 0; Z: Integer = 0); overload; begin end;
procedure TwoDefaults(X: Integer; Y: Integer = 0); overload; begin end;

var
  I: Integer;
  B: Byte;
  L: Int64;
  D: Double;
  E: Extended;
  C: Currency;
  S: string;
  W: WideString;
begin
  IntDouble(I, I);
  VarCurr(E, E);
  VarCurr(D, D);
  VarCurr(C, D);
  IntInt64(I, I);
  ByteInt(B, B);
  SingleCurr(I, I);
  SingleCurr(D, D);
  IntStr(I, W);
  IntStr(L, S);
  IntStr(I, S);
  IntVar(I, I);
  IntVar(L, L);
  Pairs(I, L);
  Pairs(L, I);
  Three(I, I);
  Defaulted(I);
  Defaulted(I, I);
  DefaultedWider(I);
  DefaultedLossy(I);
  TwoDefaults(I);
  TwoDefaults(I, I);
end.
