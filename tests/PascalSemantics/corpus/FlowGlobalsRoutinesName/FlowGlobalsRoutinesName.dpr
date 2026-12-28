program FlowGlobalsRoutinesName;
{ A global variable that a routine or an anonymous method names, given a value twice in the main block before it is
  read, a branch's values too: no H2077, as dcc64 37.0 hints none of it; a global no routine names H2077 (TO-DO-PAS
  "Native Pascal: H2077 for a Global Variable a Routine Names, as dcc64", its probes). Written for these checks; the
  lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TProc = reference to procedure;

var
  G: ^Integer;
  N: Integer;
  H: Integer;
  K: Integer;
  M: Integer;
  F: TProc;
  C: Boolean;

procedure P;
begin
  WriteLn(G^);
  M := 5;
end;

begin
  G := nil;
  G := @N;
  G := nil;
  New(G);
  H := 1;
  H := 2;
  WriteLn(H);
  F := procedure begin WriteLn(K) end;
  K := 1;
  K := 2;
  F();
  M := 1;
  if C then
    M := 2
  else
    M := 3;
  M := 4;
  WriteLn(M);
  P;
end.
