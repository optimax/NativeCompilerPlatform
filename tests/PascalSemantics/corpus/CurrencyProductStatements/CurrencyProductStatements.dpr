program CurrencyProductStatements;

{ Products and quotients as statements, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Currency Product as a
  Statement"): a product of Currency values, currency literals and Comp constants, a Currency operation among them, is
  computed by a call and is a statement; one with a Comp, an integer or another real, a sum, a sign and a constant are
  E2014; a quotient is a statement but of an integer by an integer, a currency literal or a Comp, of a Currency by an
  integer, with another real, or a constant; an integer by a Comp is named Comp. Written for these checks. }

{$APPTYPE CONSOLE}

const
  KR = 3.5;
  KCuT = Currency(2.5);
  KCu: Currency = 1.5;

var
  Cu, Cv: Currency;
  Co: Comp;
  I: Integer;
  D: Double;
  E: Extended;
  S: string;

function F: Currency;
begin
  Result := Cu;
end;

begin
  Cu := 2;
  Cv := 3;
  Co := 4;
  I := 5;
  D := 6;
  E := 7;
  Cu * Cu;
  Cu * Cv * Cu;
  (Cu * Cv);
  Cu * 2.5;
  2.5 * Cu;
  Cu * KR;
  KCuT * Cu;
  KCu * F;
  Cu * (Cv + Cu);
  (Cu + Cv) * Cu;
  -Cu * Cv;
  (Cu * Co) * Cu;
  Cu * Co;
  Co * Cu;
  Co * Co;
  Cu * 2;
  2 * Cu;
  Cu * D;
  E * Cu;
  Cu * 1.23456;
  Cu * Cv + Cu;
  -(Cu * Cv);
  Cu + Cv;
  -Cu;
  Currency(2.5) * Currency(1.5);
  KCuT * KCuT;
  Cu / Cv;
  Cu / Co;
  Cu / 2.5;
  2.5 / Cu;
  Cu * Cu / Cv;
  Co / Co;
  Co / 2;
  Co / I;
  I / Cu;
  I / KR;
  Cu / 2;
  Cu / I;
  Cu / D;
  Cu / Cv / Cu;
  I / I;
  I / 2.5;
  I / Co;
  2 / KR;
  2.5 / 1.5;
  S := I / Co;
  S := 2 / KR;
  S := Currency(2.5) * Currency(1.5);
  S := 2.5 * Currency(2.5);
  Writeln(Cu);
end.
