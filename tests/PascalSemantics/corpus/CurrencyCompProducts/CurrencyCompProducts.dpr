program CurrencyCompProducts;

{ Currency and Comp products named in E2010 as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: Currency and Comp
  Operations Named as dcc64 in E2010"): a Currency times a Currency, a Currency operation or a currency literal or
  constant 'Currency', times a Comp 'Comp', times an integer or another real 'Double'; a Comp times a Comp, a Currency,
  an integer or a currency literal 'Comp'; a Currency operation times an integer 'Double', else 'Comp'; an integer times
  a Comp 'Comp', times a Currency 'Double'; a currency literal or constant times a Currency or a Comp 'Comp'; a Comp
  typecast's constant as a Double, a Currency typecast's as a currency constant, a typed constant as a variable. Written
  for these checks. }

{$APPTYPE CONSOLE}

const
  KR = 2.5;
  KD = 1e10;
  KI = 3;
  KCu: Currency = 1.5;
  KCo = Comp(5);
  KCuT = Currency(5);

var
  S: string;
  Cu, Cu2: Currency;
  Co, Co2: Comp;
  D: Double;
  E: Extended;
  I: Integer;
  B: Byte;
  I64: Int64;
begin
  S := Co * Cu;
  S := Cu * Co;
  S := Cu * KD;
  S := Co * KD;
  S := Cu * (Cu + Cu);
  S := Co * (Cu + Cu);
  S := Cu * Abs(Cu);
  S := Cu * -Cu;
  S := (Cu + Cu) * Cu;
  S := (Cu + Cu) * (Cu + Cu);
  S := (Cu + Cu) * 2;
  S := (Cu + Cu) * 1.5;
  S := Cu * KI;
  S := Co * KI;
  S := Cu * B;
  S := Cu * I64;
  S := Co * I64;
  S := Co * B;
  S := I * Co;
  S := 2 * Co;
  S := 1.5 * Co;
  S := 1.5 * Cu;
  S := KR * Cu;
  S := Cu * 0.5;
  S := Cu * 1e3;
  S := Cu * 1.23456;
  S := Co * 1e3;
  S := Co * 1.23456;
  S := Cu * KCu;
  S := Cu * KCo;
  S := Co * KCo;
  S := Cu * KCuT;
  S := KCo + KCo;
  S := KCuT + KCuT;
  S := KCo * 2;
  S := KCuT * 2;
  S := -KCo;
  S := -KCuT;
  S := KCu + KCu;
  S := -KCu;
  S := Cu + KCo;
  S := Cu - 1.5;
  S := Cu + 2.5;
  S := Co + 2.5;
  S := Co + 1.5;
  S := Co - KR;
  S := Cu * 2 + Cu;
  S := Cu * Cu + Cu;
  S := Cu * Cu + 1;
  S := Co * Co + 1;
  S := Co * 1.5 + Co;
  S := Cu * 1.5 + Cu;
  S := -(Cu * Cu);
  S := -(Cu * 2);
  S := Abs(Cu * Cu);
  S := Abs(Cu * 2);
  S := Abs(Co + 1);
  S := Abs(Cu + 1.5);
  S := Abs(Cu) + Cu;
  S := Abs(Cu) * Cu;
  S := +Cu + Cu;
  S := +(Cu + Cu);
  S := (Cu) * (Cu);
  S := -Cu * Cu;
  S := -Co * Co;
  S := -Cu * 2;
  S := Cu / Co;
  S := (Cu + Cu) / 2;
  S := Cu * Cu - Cu * Cu;
  S := Cu * Cu * 2;
  S := Co * Co * Co;
  S := Co * Co * 1.5;
  S := Cu * Cu * 1.5;
end.
