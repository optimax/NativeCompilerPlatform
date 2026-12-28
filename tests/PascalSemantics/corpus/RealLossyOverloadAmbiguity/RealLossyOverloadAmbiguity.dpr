program RealLossyOverloadAmbiguity;

{ Overloads of two reals, as dcc64 37.0 ranks them (TO-DO-PAS "Native Pascal: E2251 for Two Real Overloads That Lose
  Values"): a Currency or a Comp ranks alike with a Single, a Real48, a Double or an Extended where both lose values
  (a Double, an Extended, a Currency, a Comp, an Int64 or a Variant given to them: E2251), and where neither does (an
  integer of 4 bytes at most given to them: E2251); a conversion that loses no values ranks first (a Single given to
  overloads of Double and Currency, an Int64 to overloads of Real48 and Comp), and of two floats that both lose values
  the larger (a Double or a Currency given to overloads of Single and Real48 takes the Real48). }

{$APPTYPE CONSOLE}

procedure SingleCurrency(X: Single); overload; begin end;
procedure SingleCurrency(X: Currency); overload; begin end;
procedure Real48Comp(X: Real48); overload; begin end;
procedure Real48Comp(X: Comp); overload; begin end;
procedure DoubleCurrency(X: Double); overload; begin end;
procedure DoubleCurrency(X: Currency); overload; begin end;
procedure ExtendedComp(X: Extended); overload; begin end;
procedure ExtendedComp(X: Comp); overload; begin end;
procedure CurrencyComp(X: Currency); overload; begin end;
procedure CurrencyComp(X: Comp); overload; begin end;
procedure SingleReal48(X: Single); overload; begin end;
procedure SingleReal48(X: Real48); overload; begin end;
procedure ExtendedCurrency(X: Extended); overload; begin end;
procedure ExtendedCurrency(X: Currency); overload; begin end;

var
  S: Single;
  R: Real48;
  D: Double;
  E: Extended;
  C: Currency;
  K: Comp;
  I: Integer;
  B: Byte;
  L: Int64;
  V: Variant;
begin
  SingleCurrency(D);
  SingleCurrency(E);
  SingleCurrency(S);
  SingleCurrency(K);
  SingleCurrency(I);
  SingleCurrency(V);
  Real48Comp(D);
  Real48Comp(C);
  Real48Comp(L);
  DoubleCurrency(E);
  DoubleCurrency(C);
  DoubleCurrency(K);
  DoubleCurrency(S);
  DoubleCurrency(R);
  ExtendedComp(C);
  ExtendedComp(I);
  ExtendedComp(L);
  ExtendedComp(D);
  CurrencyComp(D);
  CurrencyComp(B);
  CurrencyComp(L);
  SingleReal48(D);
  SingleReal48(C);
  SingleReal48(V);
  ExtendedCurrency(K);
  ExtendedCurrency(L);
  ExtendedCurrency(R);
end.
