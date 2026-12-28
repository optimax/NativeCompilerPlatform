program ImplementationsAfterTypeSection;

{$APPTYPE CONSOLE}

// A class's missing implementations of the interfaces it lists, as dcc64 37.0 reports them: E2291 at the end of the
// outermost type section that declares the class, after the section's E2086, before the errors of the declarations after
// it, the classes in the order of their first declarations (a class declared forward at its forward declaration, a nested
// class at its outer section's end); a resolution clause naming an interface the class does not list as the class is
// read, one naming a method not found at the section's end; a routine's local class after its E2059.

type
  IX = interface
    procedure M;
    procedure N;
  end;
  TF = class;
  T1 = class(TInterfacedObject, IX)
    procedure IX.M = Gone;
    procedure N;
  end;
  T2 = class(TInterfacedObject, IX)
    procedure M;
  end;
  TOuter = class
  type
    TIn = class(TInterfacedObject, IX)
    end;
  var
    F: Integer;
  end;
  TZ = 'a'..5;
  TF = class(TInterfacedObject, IX)
  end;
  TG = class;

const
  C: Integer = 'a';

type
  T3 = class(TObject, IX)
    procedure M;
    procedure N;
  end;
  T4 = class(TInterfacedObject, IX)
    procedure IY.M = M;
    procedure IX.Q = M;
    procedure M;
  end;
  TZ2 = 'b'..6;

var
  I: Integer = 'b';

procedure P;
type
  T5 = class(TInterfacedObject, IX)
  end;
var
  J: Integer;
begin
  J := 'c';
end;

procedure T1.N; begin end;
procedure T2.M; begin end;
procedure T3.M; begin end;
procedure T3.N; begin end;
procedure T4.M; begin end;

begin
  I := 'd';
end.
