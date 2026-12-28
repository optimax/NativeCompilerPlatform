program RealConstantInfinityNames;

{ A real constant expression beyond a Double's range is no error, as dcc64 37.0 folds it to an infinity (TO-DO-PAS "Native
  Pascal: A Real Constant Beyond Double's Range Folded to an Infinity"): declared, typed of any real type, given to a
  Currency, compared, or in a statement; given to a string or an Integer it is E2010 naming it 'Double', as another
  product of real literals is, where a currency literal's constant is named 'Comp'. }

{$APPTYPE CONSOLE}

const
  K1 = 1e300 * 1e300;
  K2 = 1.5;
  K3 = 1e308 * 10;
  KN = K1 - K1;
  KB = KN = KN;
  KS: Single = 1e300 * 1e300;
  KC: Currency = 1e300 * 1e300;
  KL = 1e400;

var
  S: string;
  I: Integer;
  C: Currency;
  D: Double;
begin
  S := K1;
  S := K2;
  S := K3;
  S := 1e300 * 1e300;
  I := K1;
  C := K1;
  D := 1e300 * 1e300 - 1e308 * 10;
  S := KN;
  S := KL;
end.
