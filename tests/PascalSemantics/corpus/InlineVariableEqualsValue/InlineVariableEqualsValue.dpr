program InlineVariableEqualsValue;

{ An inline variable among statements given its value after = with a type or without, and one given a name no scope
  declares, which dcc64 37.0 types Integer (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a
  Bare New, as dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P1;
begin
  var V1: Integer = 5;
  V1 := 'a';
end;

procedure P2;
begin
  var V2: Integer          =               5                ;
  V2 := 'a';
end;

procedure P3;
begin
  var V3 := Lost3;
  V3 := 'a';
end;

procedure P4;
begin
  var V4 := Lost4 + 1;
  V4 := 'a';
end;

procedure P5;
begin
  var V5 := Lost5(1);
  V5 := 'a';
end;

procedure P6;
begin
  var V6 := -Lost6;
  V6 := 'a';
end;

procedure P7;
begin
  var V7 := 'x' + Lost7;
  V7 := 1;
end;

procedure P8;
begin
  var V8: string          =               'x'              ;
  V8 := 1;
end;

procedure P9;
begin
  var V9          =               5                ;
  V9 := 'a';
end;

procedure P10;
begin
  const C10 := Lost10;
  WriteLn(C10);
end;

procedure P11;
begin
  var V11, W11 := Lost11;
  V11 := 'a';
  W11 := 'b';
end;

begin
end.
