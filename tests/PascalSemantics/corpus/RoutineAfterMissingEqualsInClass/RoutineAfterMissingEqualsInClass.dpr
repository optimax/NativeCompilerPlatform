program RoutineAfterMissingEqualsInClass;
{ A class's constant whose = is missing, as dcc64 37.0 reads on in its probes: a member's word after it is skipped
  (property, class). After property, P is the value, undeclared; Integer the next constant's name, "'=' expected" at
  read; F the next, redeclared, E2004 after its value, then "';' expected" at end. class procedure is read as an
  anonymous method: E2070 for its name, then "Declaration expected" at the class's end and E2226, where dcc64 stops.
  Written for these checks (TO-DO-PAS "Native Pascal: A Routine's Word After a Constant's Missing =,
  as dcc64", its probes); the lines are dcc64 37.0's. }
{$APPTYPE CONSOLE}

type
  TC1 = class
    F: Integer;
  const
    X;
    property P: Integer read F;
  end;

  TC2 = class
  const
    X;
    class procedure M;
  end;

class procedure TC2.M;
begin
end;

begin
end.
