program FlowSharedExpressions;

{ An operation computed again with nothing it names given a value between: dcc64 reads
  its value again, the variables it names read (no H2077 of C after B := C + 1; B := C + 1).
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

var
  S: set of AnsiChar;
  G: Integer;

procedure K1; var C, B: Integer;
begin C := 1; B := C + 1; B := C + 1; B := 0; WriteLn(B); end;

procedure K2; var C, B: Integer;
begin C := 1; B := (C + 1) * 2; B := C + 1; B := 0; WriteLn(B); end;

procedure K3; var C, B, D: Integer;
begin C := 1; B := C + 1; D := 5; B := C + 1; B := D; WriteLn(B); end;

procedure K4; var C, B: Integer;
begin C := 1; B := C; B := C; B := 0; WriteLn(B); end;

procedure K5; var C, B: Integer;
begin C := 1; B := C + 1; C := 2; B := C + 1; B := 0; WriteLn(B); end;

procedure K6; var C, B: Integer; X: Boolean;
begin C := 1; X := C > 1; X := not (C > 1); B := 0; WriteLn(B, X); end;

procedure K7; var C: AnsiChar; X: Boolean;
begin C := 'a'; X := C in S; X := not (C in S); X := True; WriteLn(X); end;

procedure K8; var C, B: Integer;
begin C := 1; B := C + 1; WriteLn(G); B := C + 1; B := 0; WriteLn(B); end;

procedure K9; var C, B: Integer;
begin
  C := 1;
  if G > 0 then B := C + 1;
  B := C + 1;
  B := 0;
  WriteLn(B);
end;

procedure K10; var C, B: Integer;
begin C := 1; B := C + 1; B := 1 + C; B := 0; WriteLn(B); end;

procedure K11; var C, B, E: Integer;
begin C := 1; E := 2; B := C + E; B := C + E; B := 0; WriteLn(B); end;

procedure K12; var C, B, E: Integer;
begin C := 1; E := 2; B := C * E; B := (C * E) + 1; B := 0; WriteLn(B); end;

begin
end.
