program RealTypeNames;

{ Real values' types as dcc64 37.0 names them in E2010 (TO-DO-PAS "Native Pascal: Real Types Named as dcc64 Names Them in
  E2010"): a real literal, a sign before a real, an operation of reals and System's real functions Double; an untyped
  constant declared as a currency literal (four decimals or fewer, no exponent, within a Currency's range), signed,
  parenthesized, or a sum or a difference of two such, Comp, as are a sign before it, Abs of it, and + or - of it and an
  integer or another such constant; a variable, a field, a typed constant, a function's result and a typecast their
  declared type. }

{$APPTYPE CONSOLE}

const
  KR = 2.5;
  K2 = 2.0;
  K3 = 1e10;
  K4 = 2.5 + 1;
  K5 = 5 / 2;
  K6 = -2.5;
  K7 = 0.12345;
  K8 = 12.3456;
  K9 = 2.5e0;
  KA = 1.5 + 2.5;
  KB = 10.0 - KR;
  KC = KR + 1;
  KD = Abs(KR);
  KE = KR * 2;
  KF = Pi;
  KG = 922337203685477.5807;
  KH = 922337203685477.5808;
  KT: Extended = 1.5;

type
  TRec = record
    F: Extended;
  end;

function FE: Extended;
begin
  Result := 0;
end;

procedure P(const A: array of Integer; D: array of Integer);
var
  S: string;
  E: Extended;
  Dbl: Double;
  Si: Single;
  Cu: Currency;
  Co: Comp;
  I: Integer;
  R: TRec;
begin
  S := 2.5;
  S := KR;
  I := A[1.5];
  S := K2;
  I := A[KR];
  S := K3;
  S := K4;
  S := K5;
  S := K6;
  S := K7;
  S := K8;
  S := K9;
  S := KA;
  S := KB;
  S := KC;
  S := KD;
  S := KE;
  S := KF;
  S := KG;
  S := KH;
  S := KT;
  S := E;
  S := -E;
  S := +E;
  S := (E);
  S := E + 1;
  S := E / E;
  S := Dbl;
  S := Dbl * Dbl;
  S := Si;
  S := -Si;
  S := Si + Si;
  S := Cu;
  S := Cu * 2;
  S := Co;
  S := Co + 1;
  S := Cu + 1;
  S := -Co;
  S := Co + Co;
  S := Co + 1.5;
  S := Co / 2;
  S := Cu / 2;
  S := I / 2;
  S := 5 / 2;
  S := 2.5 + 1;
  S := 2.5 + 2.5;
  S := -2.5;
  S := (2.5);
  S := 1e10;
  S := Pi;
  S := Abs(E);
  S := Abs(KR);
  S := Abs(-2.5);
  S := Sqr(E);
  S := Int(Si);
  S := Frac(2.5);
  S := Sqrt(2);
  S := (KR);
  S := -KR;
  S := +KR;
  S := KR + KR;
  S := KR - 1;
  S := KR + I;
  S := 1 + KR;
  S := KR + 2.5;
  S := KR * KR;
  S := KR / 2;
  S := Abs(KR) + KR;
  S := FE;
  S := R.F;
  S := Extended(I);
  S := Double(2.5);
  D[2.5] := 0;
end;

begin
end.
