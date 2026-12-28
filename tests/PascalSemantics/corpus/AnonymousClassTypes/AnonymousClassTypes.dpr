program AnonymousClassTypes;

{ A class, an old-style object type or an interface as a variable's or a field's type of no name of its own, E2058 at its
  keyword, and in a routine E2059 at the token after it too, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2058
  for a Class or Interface as an Anonymous Variable Type"). Each is made all the same, numbered as E2010 names a record of
  no name: a class or an object type takes its own number, then another among the program's, a record's field's and a
  routine's too (C ':2', I ':4', O ':5', CD ':7', A ':11', A2 ':31'; in P, LC ':1', LA ':3'); its methods are E2065 by
  that name (':5.OM', ':7.M', ':1.LM' at P's end). }

{$APPTYPE CONSOLE}
{$HINTS OFF}

type
  TR = record
    RC: class
      X: Integer;
    end;
  end;

var
  C: class
    X: Integer;
  end;
  I: interface
    procedure IM;
  end;
  O: object
    procedure OM;
  end;
  CD: class(TObject)
    procedure M;
  end;
  C1, C2: class end;
  N: Integer;
  A: record X: Integer; end;

procedure P;
var
  LC: class
    procedure LM;
  end;
  LI: interface
  end;
  LA: record X: Integer; end;
begin
  N := LA;
  N := LC;
  N := LI;
end;

var
  A2: record X: Integer; end;

begin
  N := A;
  N := A2;
  N := C;
  N := CD;
  N := I;
  N := O;
  N := C1;
end.
