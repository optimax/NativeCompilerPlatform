program PropertyAccessorOutOfStepClose;

{$APPTYPE CONSOLE}

// Errors of a property's accessor, followed by a dot or not, and dcc64 37.0's rule for errors close together, which leaves
// out an error at most 10 columns after the last reported on its line (TO-DO-PAS "Native Pascal: The Parser Out of Step After
// E2356 and E2008 in a Property's Reader, as dcc64"): E2168, E2008 and E2010 at the token after the accessor; after E2355
// and E2356 the accessor's other checks go on (E2008, E2010). dcc64's lines. Written for these checks.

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
  T28 = class(TBase)
    property P1: Integer read Missing          .X          ;
    property P2: Integer read FI;
  end;
  T29 = class(TBase)
    property P1: Integer read GetR          .X          ;
  end;
  T30 = class(TBase)
    property P1: Integer read CGetR          .X;
  end;
  T31 = class(TBase)
    property P1: Integer read GetR          .          X          ;
  end;
  T32 = class(TBase)
    property P1: Integer read Missing        write M2          ;
    property P2: Integer read Missing    write    FI;
    property P3: Integer read Missing        write M3;
    property P4: Integer read GetS        write M4;
  end;
  T33 = class(TBase)
    class property C8: Integer read GetS          ;
    class property C9: string read FI          ;
    property P3: Integer read CGetS          ;
    class property C10: Integer read FR          ;
    property P4: Integer read CI;
    property P5: Integer read CV;
    property P6: Integer read CV          ;
  end;

function TBase.GetR: TR; begin end;
class function TBase.CGetR: TR; begin end;
function TBase.GetS: string; begin end;
class function TBase.CGetS: string; begin end;
procedure TBase.SetI(V: Integer); begin end;
function TBase.GetItem(I: Integer): Integer; begin Result := 0; end;

begin
end.
