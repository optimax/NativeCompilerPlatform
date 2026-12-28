program InterfaceNamedTwice;

{$APPTYPE CONSOLE}

// An interface a class's heritage names again, as dcc64 37.0 reports it: E2208 at each later name of it, through an
// alias or a generic instance too, the error's place the token after it, so that an error within 10 columns of that is
// left out (Q, Q1); none for an interface another one of the heritage descends from, or one an ancestor implements.

type
  IX = interface
    procedure M;
  end;
  IY = interface(IX)
    procedure N;
  end;
  IX2 = IX;
  IG<T> = interface
  end;
  T1 = class(TInterfacedObject, IX, IX)
    procedure M;
  end;
  T2 = class(TInterfacedObject, IInterface, IInterface)
  end;
  T3 = class(TInterfacedObject, IY, IX, IY)
    procedure M;
    procedure N;
  end;
  T4 = class(TInterfacedObject, IX, IY, IX, IX)
    procedure M;
    procedure N;
  end;
  T5 = class(TInterfacedObject, IInterface)
  end;
  T6 = class(T1, IX)
  end;
  T7 = class(TInterfacedObject, IX,
    IX,
    IX)
    procedure M;
  end;
  T8 = class(TInterfacedObject, IX, IX2)
    procedure M;
  end;
  T9 = class(TInterfacedObject, IG<Integer>, IG<string>, IG<Integer>)
  end;
  T10 = class(TInterfacedObject, IX, IX, Q1)
    procedure M;
  end;
  T11 = class(TInterfacedObject, IX, IX,      Q)
    procedure M;
  end;
  T12 = class(TInterfacedObject, IX, IX,          Q2)
    procedure M;
  end;
  T13 = class(TInterfacedObject, IX, IX) procedure M; X: Q3; end;

procedure T1.M; begin end;
procedure T3.M; begin end;
procedure T3.N; begin end;
procedure T4.M; begin end;
procedure T4.N; begin end;
procedure T7.M; begin end;
procedure T8.M; begin end;
procedure T10.M; begin end;
procedure T11.M; begin end;
procedure T12.M; begin end;
procedure T13.M; begin end;

var
  I: Integer;

begin
  I := 'a';
end.
