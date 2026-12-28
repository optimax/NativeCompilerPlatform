program PropertyAccessorOutOfStepAfter;

{$APPTYPE CONSOLE}

// A property's accessor followed by a dot, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Parser Out of Step After
// E2356 and E2008 in a Property's Reader, as dcc64"): a class var's dot in a writer, before stored, on the next line, after
// a static class method (E2356, its E2008 after it); after an instance field dcc64 reads the fields named (read FR.X, E2003
// for no field of that name, E2467 after a field of no record, in a class property too after its E2355); the dot apart from
// the accessor and the name after it, write or a colon after it, for dcc64's rule for errors close together, which leaves
// out an error at most 10 columns after the last reported on its line. dcc64's lines. Written for these checks.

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
  T10 = class(TBase)
    property P1: Integer read FI write CV.X;
  end;
  T11 = class(TBase)
    property P1: Integer read CV.X stored True;
  end;
  T12 = class(TBase)
    property P1: Integer
      read CV.X;
    property P2: Integer read FI;
  end;
  T13 = class(TBase)
    property P1: Integer read CGetR.X;
  end;
  T14 = class(TBase)
    property P1: Integer read FI.X;
    property P2: Integer read FR.Missing;
    property P3: Integer read FR.X;
    class property C1: Integer read FR.X;
  end;
  T15 = class(TBase)
    property P1: Integer read CV          .X;
    property P2: Integer read FI;
  end;
  T16 = class(TBase)
    property P1: Integer read CV.X          ;
  end;
  T17 = class(TBase)
    property P1: Integer read CV.          X;
  end;
  T18 = class(TBase)
    property P1: Integer read CV.X           write FI;
  end;
  T19 = class(TBase)
    property P1: Integer read CV.X           : Integer;
  end;

function TBase.GetR: TR; begin end;
class function TBase.CGetR: TR; begin end;
function TBase.GetS: string; begin end;
class function TBase.CGetS: string; begin end;
procedure TBase.SetI(V: Integer); begin end;
function TBase.GetItem(I: Integer): Integer; begin Result := 0; end;

begin
end.
