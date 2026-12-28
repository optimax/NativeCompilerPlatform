program PropertyAccessorOutOfStep;

{$APPTYPE CONSOLE}

// A property's accessor followed by a dot, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Parser Out of Step After
// E2356 and E2008 in a Property's Reader, as dcc64"): after a class var (E2356 in an instance property), a method (E2008
// where it does not fit), a name of no member (E2168), it takes the dot for the property's semicolon and reads what follows
// as the next member: X a field's name, the names going on as without their colon ("',' or ':' expected" at each token after
// a name, "Type expected" at a property or the end after a semicolon, its colon "';' expected"). Here what comes after:
// another property, a field, a method, write, a second dot, a directive, the dot apart. dcc64's lines. Written for these
// checks; the others in PropertyAccessorOutOfStepAfter, PropertyAccessorOutOfStepClass, PropertyAccessorOutOfStepClose.

type
  TR2 = record Z: Integer; end;
  TR = record
    X: Integer;
    Y: TR2;
  end;
  TBase = class
  public
    FR: TR;
    FI: Integer;
    class var CV: TR;
    class var CI: Integer;
    function GetR: TR;
    class function CGetR: TR; static;
    function GetS: string;
    class function CGetS: string; static;
    procedure SetI(V: Integer);
    function GetItem(I: Integer): Integer;
  end;
  T1 = class(TBase)
    property P1: Integer read CV.X;
    property P2: Integer read FI;
    property P3: Integer read FI;
  end;
  T2 = class(TBase)
    property P1: Integer read GetR.X;
    property P2: Integer read FI;
  end;
  T3 = class(TBase)
    property P1: Integer read Missing.X;
  end;
  T4 = class(TBase)
    property P1: Integer read CV.X;
    F: Integer;
  end;
  T5 = class(TBase)
    property P1: Integer read GetR.X;
    procedure M;
  end;
  T6 = class(TBase)
    property P1: Integer read CV.X write CV.X;
  end;
  T7 = class(TBase)
    property P1: Integer read CV.Y.Z;
  end;
  T8 = class(TBase)
    property P1: Integer read CV.X; default;
  end;
  T9 = class(TBase)
    property P1: Integer read CV . X ;
  end;

function TBase.GetR: TR; begin end;
class function TBase.CGetR: TR; begin end;
function TBase.GetS: string; begin end;
class function TBase.CGetS: string; begin end;
procedure TBase.SetI(V: Integer); begin end;
function TBase.GetItem(I: Integer): Integer; begin Result := 0; end;
procedure T5.M; begin end;

var
  A: T1;
begin
  WriteLn(A.P2);
end.
