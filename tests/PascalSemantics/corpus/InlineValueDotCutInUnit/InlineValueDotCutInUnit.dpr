unit InlineValueDotCutInUnit;
{ A dot after a name no scope declares in an inline variable's or constant's value in a unit's routine and its
  initialization, as dcc64 37.0 reads it, as in a program (InlineValueDotCut). Written for these checks (TO-DO-PAS "Native
  Pascal: A Dot After an Undeclared Name in an Inline Variable's or Constant's Value, as dcc64", its probes); the lines are
  dcc64 37.0's. }

interface

procedure U1;

implementation

var
  J: Integer;

procedure U1;
begin
  var V1: Integer := Lost1.                J :=                 'b';
  V1 := 'a';
end;

initialization
  const C2 = Lost2.                        J;
  var V3: Integer := Lost3.                J + 1;
end.
