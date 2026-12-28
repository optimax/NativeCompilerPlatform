program LocalClassTypes;

{ A class, an old-style object type, an interface, a dispinterface or a helper a routine declares, a method or a nested
  routine too, is E2059 at the token after its keyword, a forward one and its completion each, and a generic type a
  routine declares E2594 at its name, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2059 for a Local Class");
  each is declared all the same: a local class is made and its field read without more errors, and its method never
  implemented is E2065. A class reference type is no such type. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TC = class
    procedure Meth;
  end;

procedure TC.Meth;
type
  TMC = class
  end;
begin
end;

procedure A;
type
  TLocal = class
    X: Integer;
  end;
var
  L: TLocal;
begin
  L := TLocal.Create;
  WriteLn(L.X);
end;

procedure B;
type
  TFwd = class;
  TLocalObj = object
    X: Integer;
  end;
  TLocalIntf = interface
    procedure M;
  end;
  TLocalCR = class of TObject;
  TLocalHelper = class helper for TObject
  end;
  TLocalRecHelper = record helper for Integer
  end;
  TLocalDer = class(TObject)
  end;
  TLocalSealed = class sealed
  end;
  TLocalAbstract = class abstract
  end;
  TLocalDisp = dispinterface
  end;
  TFwd = class
  end;
  TPC = packed class
  end;
begin
end;

procedure C;
type
  TGen<T> = class
  end;
  TGR<T> = record
    X: T;
  end;
  TGA<T> = array of T;
  TGP<T> = procedure(A: T);
begin
end;

procedure E;

  procedure Nested;
  type
    TNC = class
    end;
  begin
  end;

begin
end;

function D: Integer;
type
  TX = class
    procedure M;
  end;
  TY = class(TX)
  end;
begin
  Result := 0;
end;

begin
end.
