program FieldAfterSection;
{ A field written after a const or a type section of a class, an old-style object type, a record or a helper (TO-DO-PAS
  "Native Pascal: A Field After a const or type Section in a Class"), on dcc64 37.0's lines and with its codes: the
  section goes on, so that X: T; after const is a typed constant without its value, E2029 "'=' expected but ';' found"
  at its semicolon, and Y: T; after type a type's declaration without its =, E2029 "'=' expected but ':' found" at the
  colon, Y a name of T, each line of them; the same at a program's level. A field after a var or class var section, or
  after a visibility section that follows the const or type section, is taken, as is a typed constant with its value. X,
  Y: T; after const or type is "'=' expected but ',' found" in both, then more errors in dcc64's reading on, which npas
  does not give, and is left out here. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TC = class
    const C = 1;
    X: Integer;
    X2: string;
    procedure M;
  end;

  TT = class
    type TI = Integer;
    Y: Integer;
    Y2: TI;
    procedure M;
  end;

  TObj = object
    const C = 2;
    X: Integer;
    type TI = Byte;
    Y: Integer;
  end;

  TRec = record
    const C = 3;
    X: Integer;
    type TI = Word;
    Y: Integer;
  end;

  THelper = class helper for TC
    const D = 4;
    X: Integer;
  end;

  TRecHelper = record helper for TRec
    type TJ = Integer;
    Y: Integer;
  end;

  TTaken = class
    const C = 5;
    T: Integer = 6;
  var
    F1: Integer;
    type TI = Integer;
  public
    F2: TI;
    const D = 7;
  protected
    F3: Integer;
  class var
    F4: Integer;
    F5: Integer;
  end;

type
  TTop: Integer;

const
  CTop: Integer;

procedure TC.M; begin end;
procedure TT.M; begin end;

var
  V: TTop;
begin
  V := 1;
  WriteLn(V, TTaken.C);
end.
