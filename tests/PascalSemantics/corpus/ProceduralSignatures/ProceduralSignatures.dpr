program ProceduralSignatures;

{ A procedural value given to a procedural type of another signature, as dcc64 37.0 reports it: the first difference,
  in its order: the calling convention E2009, the result E2010, a method pointer against a regular procedure E2009, the
  parameters' count or modifiers E2009, the parameters' types E2010; where neither type has a name, E2010 names the
  results or the parameters' types that differ, where either has one, the two types; a reference to type E2010 naming
  the two. In an assignment, to a field, an element and a result, and as an argument. (TO-DO-PAS "Native Pascal: A
  Procedural Value of Another Signature, E2010 Naming Its Parameter Types or E2009, as dcc64", its probes.) }

{$APPTYPE CONSOLE}

type
  TPI = procedure(X: Integer);
  TPB = procedure(X: Byte);
  TPS = procedure(X: Integer); stdcall;
  TM = procedure(X: Integer) of object;
  TR = reference to procedure(X: Integer);
  TRec = record F: procedure(X: Integer); end;

var
  PI: procedure(X: Integer); PB: procedure(X: Byte); PI2: procedure(X: Integer); P0: procedure;
  PIB: procedure(X: Integer; Y: Byte); PII: procedure(X: Integer; Y: Integer); PV: procedure(var X: Integer);
  PC: procedure(const X: Integer); FI: function: Integer; FB: function: Byte; FM: function: Integer of object;
  MI: procedure(X: Integer) of object; MB: procedure(X: Byte) of object; PS: procedure(X: Integer); stdcall;
  PCd: procedure(X: Integer); cdecl; POA: procedure(const A: array of Integer); POB: procedure(const A: array of Byte);
  PU: procedure(var X); PStr: procedure(const S: string); PAS: procedure(const S: AnsiString);
  PN: procedure(X: NativeInt); P64: procedure(X: Int64);
  NPI: TPI; NPB: TPB; NPS: TPS; NM: TM; NR: TR; R: TRec; Arr: array[0..1] of TPI;

procedure TakePI(P: TPI); begin end;
procedure TakeM(P: TM); begin end;
procedure TakeR(P: TR); begin end;

function Get: TPI;
begin
  Result := PB;
  Result := PS;
end;

procedure Anonymous;
begin
  PI := PB;
  PB := PI;
  PI := PI2;
  PIB := PII;
  PI := PV;
  PI := PC;
  PI := P0;
  FI := FB;
  P0 := FM;
  FI := MI;
  MI := MB;
  PI := MI;
  MI := PI;
  PI := PS;
  PS := PCd;
  POA := POB;
  PU := PV;
  PStr := PAS;
  PN := P64;
  PI := FI;
end;

procedure Named;
begin
  NPI := NPB;
  NPI := PB;
  PB := NPI;
  NPI := P0;
  NPI := PV;
  NPI := FI;
  NPI := MI;
  NPI := NPS;
  NM := PI;
  NR := PB;
  NR := PS;
  NR := MB;
  R.F := PB;
  Arr[0] := PB;
  Arr[0] := PS;
end;

begin
  Anonymous;
  Named;
  TakePI(PB);
  TakePI(PS);
  TakePI(MI);
  TakeM(PI);
  TakeR(PB);
  PB := PS;
end.
