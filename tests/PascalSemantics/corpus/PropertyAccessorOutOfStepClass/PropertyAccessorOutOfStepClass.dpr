program PropertyAccessorOutOfStepClass;

{$APPTYPE CONSOLE}

// A property's accessor followed by a dot, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: The Parser Out of Step After
// E2356 and E2008 in a Property's Reader, as dcc64"): a method's dot before a visibility, a field or a constant section; a
// class property's class var or static class method and its dot (E2459 at a class var's dot, "';' expected but '.' found"
// where no error of the accessor's is at the dot); a method of the wrong type, an indexed property's method, a writer's
// method. E2008 and E2010 at the token after the accessor, for dcc64's rule for errors close together, which leaves out an
// error at most 10 columns after the last reported on its line. dcc64's lines. Written for these checks.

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
  T20 = class(TBase)
    property P1: Integer read GetR.X;
  public
    G: Integer;
  end;
  T21 = class(TBase)
    property P1: Integer read GetR.X;
    const C = 1;
  end;
  T22 = class(TBase)
    class property C1: Integer read CV.X;
  end;
  T23 = class(TBase)
    class property C1: Integer read CV          .Y.Z;
    property P2: Integer read FI;
  end;
  T24 = class(TBase)
    class property C1: Integer read CGetR          .X;
  end;
  T25 = class(TBase)
    property P1: TR read GetR          .X;
    property P2: Integer read FI;
  end;
  T26 = class(TBase)
    property P1[I: Integer]: Integer read GetItem          .X;
  end;
  T27 = class(TBase)
    property P1: Integer read FI write SetI          .X;
  end;

function TBase.GetR: TR; begin end;
class function TBase.CGetR: TR; begin end;
function TBase.GetS: string; begin end;
class function TBase.CGetS: string; begin end;
procedure TBase.SetI(V: Integer); begin end;
function TBase.GetItem(I: Integer): Integer; begin Result := 0; end;

begin
end.
