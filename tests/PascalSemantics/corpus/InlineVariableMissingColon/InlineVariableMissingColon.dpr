program InlineVariableMissingColon;

{ An inline variable among statements without its colon, and given its value after = without a type, which dcc64 37.0
  reads as its names' comma (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a Bare New, as
  dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

procedure P1;
begin
  var V1;
  V1 := 'a';
end;


procedure P3;
begin
  var V3          =               5                ;
  V3 := 'a';
end;

procedure P4;
begin
  var V4, W4      =               'x'              ;
  V4 := 'a';
  W4 := 'b';
end;

begin
end.
