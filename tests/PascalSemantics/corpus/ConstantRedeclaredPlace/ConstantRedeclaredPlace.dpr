program ConstantRedeclaredPlace;
{ Where dcc64 37.0 gives a constant's E2004, as its probes show: a typed constant's at its name, before its type and its
  value are read, as it declares it there (P: Pointer = @P its own address, SizeOf(S) its own size, T: Integer = T
  E2026); a true constant's after its value, on its name's line, its rule for errors close together counting it at the
  token after the value: J1 = Lost1; K1 =5; both errors, J2 = Lost2;K2=5; E2003 alone, K3 = 5; then X3 = Lost3 11
  columns after the semicolon both; after a value read on the next line, K7; then 5;, within 10 columns of its
  "'=' expected" counted there, left out, K8; then 5 and ) far along given, then "';' expected"; and before begin
  after "Expression expected" given, then "';' expected but 'BEGIN' found" too. A class's constant's counted at its
  name for that rule: M = 5 10 columns after Lost7 left out, M = 2; then J2 = Lost8 15 columns after M both. N; then
  X: Integer = 5; twice, a constant Integer declared and then redeclared. Written for these checks (TO-DO-PAS "Native Pascal: An Untyped
  Constant's Name Followed by a Comma or a Word, and E2004's Place, as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  K1 = 1;
  K2 = 2;
  K3 = 3;
  K4 = 4;
  K5 = 5;
  K6 = 6;
  K7 = 7;
  K8 = 8;
  K9 = 9;

  J1 = Lost1; K1 =5;

  J2 = Lost2;K2=5;

  K3 = 5;     X3 = Lost3;

  J4 = Lost4; K4: Byte = 5;

  K5: Lost5 = 5;

  K6: Integer           = Lost6;

  K7;
  5;

  K8;
  5            ) ;

  P: Pointer = @P;

  S: Integer = SizeOf(S);

  T: Integer = T;

type
  TC = class
  const
    M = 1;
    J = Lost7;    M = 5;
    M = 2;    J2 = Lost8;
  end;

procedure Q;
const
  N;
  X: Integer = 5;
  N;
  X: Integer = 5;
begin
end;

const
  K9
  ;

begin
  Q;
  WriteLn(S, P <> nil);
end.
