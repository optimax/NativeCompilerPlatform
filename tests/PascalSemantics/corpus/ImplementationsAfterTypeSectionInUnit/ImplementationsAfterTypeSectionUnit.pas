unit ImplementationsAfterTypeSectionUnit;

interface

type
  IX = interface
    procedure M;
  end;
  T1 = class(TInterfacedObject, IX)
  end;
  T2 = class(TInterfacedObject, IX)
    procedure M;
  end;

var
  I: Integer = 'a';

implementation

type
  T3 = class(TInterfacedObject, IX)
  end;

procedure P;
type
  TL = record
    X: Integer;
  end;
begin
  I := 'b';
end;

type
  T4 = class(T3, IX)
  end;
  T5 = class(TInterfacedObject, IX)
    procedure IY.M = M;
    procedure M;
  end;

procedure T2.M; begin end;
procedure T5.M; begin end;

initialization
  I := 'c';
end.
