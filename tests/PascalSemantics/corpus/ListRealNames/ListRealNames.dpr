program ListRealNames;

{ A real value in a dynamic array's bracketed list that the array's elements do not take, E2010 naming it as dcc64 37.0
  names a real value given to a type (TO-DO-PAS "Native Pascal: A Real Constant in a Dynamic Array's List Named Double in
  E2010", its probes): a literal and an operation with one 'Double', an untyped real constant 'Comp', a variable or a
  typed constant its type's name, a Currency product with an integer 'Double', Comp's sum 'Comp', System's real functions
  'Double'; in an assignment's list, an argument's, a nested list's and a join's alike. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TInts = array of Integer;
  TStrs = array of string;
  TM = array of TInts;

const
  KR = 1.5;
  KD: Double = 2.5;

var
  A: TInts;
  SA: TStrs;
  M: TM;
  I: Integer;
  E: Extended;
  D: Double;
  X: Single;
  Cu: Currency;
  Co: Comp;

procedure Take(const P: TInts);
begin
end;

begin
  A := [1.5];
  A := [1, 2.5];
  A := [KR];
  A := [I + 1.5];
  A := [Pi];
  A := [E];
  A := [D];
  A := [X];
  SA := [1.5];
  Take([1.5]);
  M := [[1.5]];
  A := [1] + [2.5];
  A := A + [3.5];
  A := [KD];
  A := [I / 2];
  A := [Sqrt(2)];
  A := [-1.5];
  A := [KR + 1];
  A := [Cu];
  A := [Co];
  A := [Cu * 2];
  A := [Co + 1];
  SA := [KR * 2];
  A := [Abs(1.5)];
end.
