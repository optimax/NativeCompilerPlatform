program FailedSetConstantType;

{ A set constant whose element is refused (SR = [1.5], [1, 300], ['ab'], [nil]) is of a set type all the same after
  its error, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: A Failed Set Constant's Type After Its Error, as dcc64",
  its probes): a set of Integer after E2001 at its first element, which its uses check: E2010 'string' and 'Set' or
  'Integer' and 'Set', E2008 given to a set of AnsiChar or of an enumeration, E2054 in WriteLn, E2008 for Ord, E2089
  for a typecast; a set of Byte, in, +, = and <= take it, as a typed constant's value too, and a constant of it is one.
  Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TS = set of Byte;
  TE = (eA, eB);
const
  SR = [1.5];
  SB = [1, 300];
  SC = ['ab'];
  SN = [nil];
  SQ = SR + [2];
  SM = [1.5] - [1];
  SP = ([1.5]);
  SE = [1.5, eA];
  K = 1 in SR;
  L = SR <= [1, 2];
  TC: TS = SR;
var
  S: string;
  I: Integer;
  X: TS;
  Y: set of AnsiChar;
  Z: set of TE;
  B: Boolean;

procedure P(Value: string);
begin
end;

procedure Q;
const
  SL = [1.5];
begin
  S := SL;
end;

begin
  S := SR;
  I := SR;
  P(SR);
  X := SR;
  X := SR + [1];
  B := I in SR;
  B := SR = [1];
  Y := SR;
  Z := SR;
  S := SB;
  X := SB;
  Y := SB;
  S := SC;
  Y := SC;
  S := SN;
  S := SQ;
  S := SM;
  S := SP;
  S := SE;
  Z := SE;
  S := K;
  S := L;
  WriteLn(SR);
  I := Ord(SR);
  X := TS(SR);
  case I of
    1: I := SR;
  end;
end.
