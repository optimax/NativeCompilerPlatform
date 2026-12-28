program RedeclaredValues;

{ A variable, a constant, a field or an enumeration's member declared again (E2004 at its name) takes the name from what
  it names, a variable, a constant, a type or a routine, a parameter by a local, as dcc64 37.0 takes it (TO-DO-PAS "Native
  Pascal: A Redeclaration After E2004, as dcc64"): the uses after it are checked as its. A type or a routine declared
  again is refused, the earlier declaration kept. Written for these checks. }

const
  K = 1;
  K = 'a';

var
  V: Integer;
  V: string;

var
  W: Integer;

const
  W = 'b';

const
  C = 1;

var
  C: string;

type
  T = string;

var
  T: Integer;
  S: T;

procedure P;
begin
end;

var
  P: Integer;

type
  TE = (ea, eb);
  TF = (eb, ec);

  TA = class
    F: Integer;
    F: string;
  end;

  TT = Integer;
  TT = string;

var
  VT: Integer;

type
  VT = string;

procedure Locals(A: Integer);
var
  A: string;
  L: Integer;
  L: string;
begin
  A := 'c';
  A := 1;
  L := 'd';
  L := 2;
end;

var
  I: Integer;
  Z: string;
  E: TE;
  G: TF;
  O: TA;
  XT: TT;

begin
  I := K;
  V := 'e';
  V := 3;
  W := 4;
  Z := W;
  C := 'f';
  C := 5;
  T := 6;
  P := 7;
  P;
  E := eb;
  G := eb;
  O.F := 'g';
  O.F := 8;
  XT := 'h';
  VT := 9;
end.
