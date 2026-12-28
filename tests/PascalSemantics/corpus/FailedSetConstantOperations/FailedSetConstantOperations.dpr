program FailedSetConstantOperations;

{ A set constant whose element is refused, in an operation of a constant's value (SR = [1] + [1.5], [1.5] * [1],
  [1] + [300], [1.5] = [1], [1.5] + 1, [1.5..2]), as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: A Failed Set
  Constant's Type After Its Error, as dcc64", its probes): the set's operations a set, its comparison a Boolean, which
  their uses check (E2010 'string' and 'Set', 'string' and 'Boolean'), a set and an integer added no constant, its
  uses reporting nothing more. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  SR = [1] + [1.5];
  ST = [1.5] * [1];
  SU = [1] + [300];
  SV = [1.5] = [1];
  SW = [1.5] + 1;
  SX = [1.5..2];
var
  S: string;
begin
  S := SR;
  S := ST;
  S := SU;
  S := SV;
  S := SW;
  S := SX;
end.
