program CurrencyCompNames;

{ Currency and Comp operations named in E2010 and E2014 as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: Currency
  and Comp Operations Named as dcc64 in E2010"): + and - of Currency, Comp and integer values 'Comp' (Cu + Cu, Co + 1),
  beside a real literal or a Double's value 'Double'; a sign before a Currency or a Comp 'Comp', +Cu 'Currency'; Cu * Cu
  and Cu * 1.5 'Currency', Co * Co, Co * 2 and Cu * Co 'Comp', Cu * 2 and Cu * D 'Double'; / 'Double'; Abs of a Currency
  'Currency', of a Comp 'Comp'; Sqr, Int and Frac 'Double'. Given to a value, as an operand and as a statement. Written
  for these checks. }

{$APPTYPE CONSOLE}

const
  KR = 2.5;
  KD = 1e10;

var
  S: string;
  Cu, Cu2: Currency;
  Co, Co2: Comp;
  D: Double;
  E: Extended;
  SG: Single;
  I: Integer;
  I64: Int64;
  C: Cardinal;
begin
  S := Cu + Cu;
  S := -Cu;
  S := Co * Co;
  S := Cu - Cu;
  S := Cu * Cu;
  S := Cu / Cu;
  S := Cu + 1;
  S := Cu + 1.5;
  S := Cu + D;
  S := Cu * 2;
  S := Co + Co;
  S := Co - Co;
  S := -Co;
  S := Co / Co;
  S := Co + 1;
  S := Co + D;
  S := Co + Cu;
  S := Cu + Co;
  S := Abs(Cu);
  S := Abs(Co);
  S := Sqr(Cu);
  S := Sqr(Co);
  S := Cu + I;
  S := Co + I64;
  S := +Cu;
  S := +Co;
  S := Cu;
  S := Co;
  S := (Cu);
  S := Cu + Cu + Cu;
  S := Cu * Cu * Cu;
  S := Int(Cu);
  S := Frac(Cu);
  S := Cu + KR;
  S := Cu * KR;
  S := Co * KR;
  S := Cu + KD;
  S := D + Cu;
  S := E + Co;
  S := SG * Co;
  S := Co * 2;
  S := Co * I;
  S := Cu * I;
  S := 2 * Cu;
  S := Co * D;
  S := Cu * D;
  S := Co * 1.5;
  S := Cu * 1.5;
  S := Cu2 - -Cu;
  S := -(Cu + Cu);
  S := -(Co * Co);
  S := Abs(Cu + Cu);
  S := Abs(Co * Co);
  S := Abs(-Cu);
  S := Cu + C;
  S := Co + C;
  S := Co * C;
  S := Co / 2;
  S := Cu / 2;
  S := Round(Cu);
  S := Trunc(Co);
  S := Co * Co2 + D;
  S := D * D;
  S := -D;
  S := D + D;
  S := E * E;
  S := -E;
  S := SG * SG;
  S := -SG;
  S := Abs(D);
  S := I / I;
  S := I * 1.5;
  S := Cu + Cu = S;
  if Cu + Cu = S then;
  if -Cu = S then;
  if Co * Co = S then;
  Cu + Cu;
  -Cu;
  Co * Co;
end.
