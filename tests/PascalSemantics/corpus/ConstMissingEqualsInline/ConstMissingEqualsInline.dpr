program ConstMissingEqualsInline;

{ Inline declarations read for a constant's value after its missing =, their own syntax broken: a name missing before
  the semicolon, a colon missing, = for a type (TO-DO-PAS "Native Pascal: What Is Left of a Constant's Missing = and a
  Bare New, as dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

const
  N1 var
    ;
  A1 = 1;
  B1 = 'a';

  N2 const
    ;
  A2 = 2;
  B2 = 'b';

  N3 var
    V3;
  A3 = 3;
  B3 = 'c';

  N4 var
    V4
    =
    5;
  B4 = 'd';

var
  X: Integer;

procedure P;
begin
  X := A1;
  X := B1;
  X := A2;
  X := B2;
  X := A3;
  X := B3;
  X := V4;
  X := B4;
end;

begin
end.
