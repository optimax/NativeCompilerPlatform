program CurrencyCompValues;

{ Currency and Comp values and operations named in E2010 and E2014 as dcc64 37.0 names them (TO-DO-PAS "Native
  Pascal: Currency and Comp Operations Named as dcc64 in E2010"): a currency constant's or literal's sum or product with
  a Comp carrying a Currency's scale, 'Double' times an integer; a Comp typecast's constant 'Double', a Currency
  typecast's 'Comp', a typecast's value its type's; a function's result and a typed constant as a variable; a sign and
  parentheses before a declared value its type's; given to a value, to a parameter and as a statement. Written for these
  checks. }

{$APPTYPE CONSOLE}

const
  KR = 2.5;
  KR2 = KR + 1;
  KR3 = KR * 2;
  KCo = Comp(5);
  KCuT = Currency(5);
  KCu: Currency = 1.5;

type
  TRec = record X: Integer; end;

function FCu: Currency; begin Result := 0; end;
function FCo: Comp; begin Result := 0; end;
procedure TakeRec(R: TRec); begin end;

var
  S: string;
  Cu: Currency;
  Co: Comp;
  D: Double;
  E: Extended;
  SG: Single;
  I: Integer;
  R: TRec;
begin
  S := Cu * -1.5;
  S := Co * Co * 2;
  S := (Co * 1.5) * 2;
  S := (1.5 * Co) * 2;
  S := (KR + Co) * 2;
  S := (Co + KR) * 2;
  S := (Cu * Cu + 1) * 2;
  S := Abs(Cu) * 2;
  S := Abs(-Cu) * 2;
  S := (KR * Cu) * 2;
  S := -1.5 * Cu;
  S := Cu + -1.5;
  S := Cu * -KR;
  S := -KR * Cu;
  S := (KR + KR) * Cu;
  S := (KR + KR) * 2;
  S := (KR + 1) * 2;
  S := (KR + 1) * Co;
  S := (-KR) * 2;
  S := Abs(KR) * Cu;
  S := Currency(5);
  S := Comp(5);
  S := Currency(Cu);
  S := Comp(Co);
  S := Cu * Currency(5);
  S := Currency(5) * 2;
  S := Currency(5) + Currency(5);
  S := Comp(5) + Comp(5);
  S := KR2;
  S := KR3;
  S := KR2 * Cu;
  S := KR3 * Cu;
  S := FCu;
  S := FCu + FCu;
  S := FCo * 2;
  S := FCu * 2;
  S := KCu * 2;
  S := KCu * KCu;
  S := +E;
  S := (E);
  S := -E;
  S := E + Cu;
  S := SG;
  S := -SG;
  S := Abs(SG);
  S := Abs(E);
  S := Abs(Cu * 2);
  S := Abs(1.5);
  S := Abs(KR);
  S := Abs(KCo);
  S := Abs(KCuT);
  S := -KCo;
  S := KCuT;
  S := -KCuT;
  S := Sqr(Co);
  S := Int(Co);
  S := Cu / 1;
  S := Co + 1.5e0;
  S := Co * 1.5e0;
  S := Cu * 100.0;
  S := Cu * 922337203685477.5807;
  S := Cu * 1000000000000000.0;
  R := Cu + Cu;
  R := -Cu;
  R := Co * Co;
  R := Cu * Cu;
  TakeRec(Cu + Cu);
  TakeRec(-Cu);
  TakeRec(Co * Co);
  TakeRec(Cu * Cu);
  TakeRec(Cu);
  TakeRec(KCuT);
  TakeRec(KCo);
  Cu;
  KCuT;
  KCo;
  -KCo;
end.
