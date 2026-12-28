unit RedeclaredInUnit;

{ A unit's implementation declaring its interface's names again: a variable and a constant take the name there, a class
  too (E2004 at the token after its keyword), as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Redeclaration After
  E2004, as dcc64"). Written for these checks. }

interface

var
  V: Integer;

const
  K = 1;

type
  TA = class
    F: Integer;
  end;

implementation

var
  V: string;
  K: string;

type
  TA = class
    G: string;
  end;

var
  O: TA;

initialization
  V := 1;
  K := 2;
  O.F := 3;
  O.G := 'a';
end.
