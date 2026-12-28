program CurrencyProductStatements;
{ A product or a quotient that dcc64 37.0 computes by a call, as a statement (TO-DO-PAS "Native Pascal: A Currency Product
  as a Statement"): its operands evaluated, left first, and its value dropped. Currency times Currency, a currency literal,
  a Comp constant and a Currency sum; Currency, Comp and integer quotients; nested ones. Each operand's function writes
  its name. Written for these checks. }

{$APPTYPE CONSOLE}

const
  KR = 3.5;

var
  N: Integer;

function Cu(const Name: string; V: Currency): Currency;
begin
  Inc(N);
  Write(' ', Name);
  Result := V;
end;

function Co(const Name: string; V: Comp): Comp;
begin
  Inc(N);
  Write(' ', Name);
  Result := V;
end;

function I(const Name: string; V: Integer): Integer;
begin
  Inc(N);
  Write(' ', Name);
  Result := V;
end;

procedure Done(const What: string);
begin
  Writeln(' : ', What, ' ', N);
end;

begin
  N := 0;
  Cu('a', 2) * Cu('b', 3);
  Done('Cu * Cu');
  Cu('a', 2) * 2.5;
  Done('Cu * 2.5');
  2.5 * Cu('b', 3);
  Done('2.5 * Cu');
  Cu('a', 2) * KR;
  Done('Cu * KR');
  (Cu('a', 2) + Cu('b', 3)) * Cu('c', 4);
  Done('(Cu + Cu) * Cu');
  Cu('a', 2) * Cu('b', 3) * Cu('c', 4);
  Done('Cu * Cu * Cu');
  (Cu('a', 2) * Co('b', 3)) * Cu('c', 4);
  Done('(Cu * Co) * Cu');
  Cu('a', 2) / Cu('b', 4);
  Done('Cu / Cu');
  Cu('a', 2) / Co('b', 4);
  Done('Cu / Co');
  Co('a', 2) / Co('b', 4);
  Done('Co / Co');
  Co('a', 2) / I('b', 4);
  Done('Co / I');
  I('a', 2) / Cu('b', 4);
  Done('I / Cu');
  I('a', 2) / KR;
  Done('I / KR');
  Cu('a', 2) * Cu('b', 3) / Cu('c', 4);
  Done('Cu * Cu / Cu');
  (Cu('a', 2));
  Done('none');
end.

(* Output:
 a b : Cu * Cu 2
 a : Cu * 2.5 3
 b : 2.5 * Cu 4
 a : Cu * KR 5
 a b c : (Cu + Cu) * Cu 8
 a b c : Cu * Cu * Cu 11
 a b c : (Cu * Co) * Cu 14
 a b : Cu / Cu 16
 a b : Cu / Co 18
 a b : Co / Co 20
 a b : Co / I 22
 a b : I / Cu 24
 a : I / KR 25
 a b c : Cu * Cu / Cu 28
 a : none 29
*)
