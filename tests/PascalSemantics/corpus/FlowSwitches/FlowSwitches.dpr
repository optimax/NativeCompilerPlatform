program FlowSwitches;

{ The data flow's hints and warnings under {$HINTS} and {$WARNINGS} as they stand at the
  block's end, not where the variable is read or given its value.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses SysUtils;

procedure S1;
var X, Y: Integer;
begin
{$WARNINGS OFF}
  WriteLn(X);
{$WARNINGS ON}
  WriteLn(Y);
end;

procedure S2;
var X: Integer;
begin
  WriteLn(X);
{$WARNINGS OFF}
end;
{$WARNINGS ON}

procedure S3;
var X: Integer;
begin
{$HINTS OFF}
  X := 1;
{$HINTS ON}
end;

procedure S4;
var X: Integer;
begin
  X := 1;
{$HINTS OFF}
end;
{$HINTS ON}

procedure S5;
var I: Integer;
begin
  for I := 1 to 3 do ;
  WriteLn(I);
  WriteLn(I);
end;

procedure S6;
var X: Integer;
begin
  try
    WriteLn('a');
  except
    on E: Exception do WriteLn('b');
  end;
  X := 1;
  WriteLn(X);
end;

procedure S7;
var
{$HINTS OFF}
  U: Integer;
{$HINTS ON}
  V: Integer;
begin
end;

begin
  S1; S2; S3; S4; S5; S6; S7;
end.
