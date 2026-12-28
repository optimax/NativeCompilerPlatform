program FlowByReference;

{ A variable given to a var or an out parameter: nothing hinted or warned of it after.
  (TO-DO-PAS "Native Pascal: W1036 for a Variable That Might Not Have Been Initialized", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

procedure ByVar(var X: Integer); begin X := 1; end;
procedure ByOut(out X: Integer); begin X := 1; end;

procedure V1;
var X: Integer;
begin
  X := 1;
  X := 2;
  ByVar(X);
end;

procedure V2;
var X: Integer;
begin
  WriteLn(X);
  ByVar(X);
end;

procedure V3;
var X: Integer;
begin
  X := 1;
  X := 2;
  ByOut(X);
  WriteLn(X);
end;

procedure V4;
var X: Integer;
begin
  WriteLn(X);
  ByOut(X);
end;

procedure V5;
var X: Integer;
begin
  X := 1;
  X := 2;
  Inc(X);
  WriteLn(X);
end;

procedure V6;
var X: Integer; S: string;
begin
  X := 1;
  X := 2;
  Str(X, S);
  WriteLn(S);
  Val(S, X, X);
end;

procedure V7;
var X, Y: Integer;
begin
  Y := X;
  WriteLn(Y);
end;

procedure V8;
var X, Y: Integer;
begin
  Y := X;
  Y := Y + 1;
  WriteLn(Y);
end;

procedure V9(C: Boolean);
var X, Y: Integer;
begin
  if C then X := 1;
  Y := X;
  WriteLn(Y);
end;

begin
  V1; V2; V3; V4; V5; V6; V7; V8; V9(True);
end.
