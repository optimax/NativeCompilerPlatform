program RedeclaredClasses;

{ A class declared after a class of its name, an interface after an interface: E2004 at the token after its keyword, on
  that token's line, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A Redeclaration After E2004, as dcc64"). The
  later class takes the name, the earlier one keeping it for its methods' E2065 ('TA.M'), a method implemented after it
  one of the later class's; the later interface's members join the earlier's, a method of an earlier one's name E2252.
  A record, an object type and an interface after a class are refused, E2004 at their names, the earlier declaration
  kept. Written for these checks. }

type
  TA = class
    F: Integer;
    procedure M;
  end;
  TA = class
    G: string;
    procedure N;
  end;

  TB = class(TObject)
    F: Integer;
  end;
  TB = class(TObject)
    G: string;
  end;

  TC =
    class
    F: Integer;
  end;
  TC =
    class
  end;

  TD = class;
  TD = class
    F: Integer;
  end;
  TD = class
    G: string;
  end;

  TI = interface
    procedure M;
  end;
  TI = interface
    procedure N;
  end;

  TJ = interface
    procedure M;
  end;
  TJ = interface
    procedure M;
    procedure Q;
  end;

  TR = record
    F: Integer;
  end;
  TR = record
    G: string;
  end;

  TObj = object
    F: Integer;
  end;
  TObj = object
    G: string;
  end;

  TK = class
    F: Integer;
  end;
  TK = interface
    procedure M;
  end;

procedure TA.M;
begin
  F := 'a';
end;

procedure TA.N;
begin
  G := 1;
end;

var
  A: TA;
  B: TB;
  C: TC;
  D: TD;
  X: TI;
  Y: TJ;
  R: TR;
  Ob: TObj;
  K: TK;

begin
  A.F := 1;
  A.G := 'b';
  B.F := 2;
  C.F := 3;
  D.F := 4;
  D.G := 5;
  X.M;
  X.N;
  X.P;
  Y.Q;
  R.G := 'c';
  Ob.G := 'd';
  K.M;
end.
