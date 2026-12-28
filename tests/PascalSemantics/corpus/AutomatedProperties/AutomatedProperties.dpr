program AutomatedProperties;

{$APPTYPE CONSOLE}

// A class's automated section's properties, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: An Automated
// Section's Errors, and a dispid Read as a Field's Name, as dcc64", its probes): a field as the reader or the writer
// E2096 at the token after it, which takes no dispid; a type the section does not take E2176 at the token after it;
// neither reader nor writer E2128 at the semicolon and again at the token after it, or at a specifier; a dispid a member
// before it has E2180 at the token after the dispid's value. dcc64's rule for errors close together leaves out an error
// at most 10 columns after the last reported on its line. dcc64's lines. Written for these checks.

type
  TBase = class
  private
    FI: Integer;
    function GetI: Integer;
    procedure SetI(V: Integer);
    function GetB: Boolean;
  end;
  T1 = class(TBase)
  automated
    procedure A;
    property P: Integer read FI dispid 1;
    property Q: Integer read FI write SetI;
    property R: Integer read GetI write FI;
    procedure B; dispid 2;
  end;
  T2 = class(TBase)
  automated
    property
    P
    :
    Boolean
    read
    GetB
    ;
    property Q: Integer read GetI;
    property S: Integer read GetI dispid 1;
  end;
  T3 = class(TBase)
  automated
    property P: Integer;
    procedure A;
  end;
  T4 = class(TBase)
  automated
    property P: Integer;
    function F: Integer;
  end;
  T5 = class(TBase)
  automated
    property P: Integer;
  end;
  T6 = class(TBase)
  automated
    property P: Integer default 1;
    procedure A;
    property R: Integer; procedure C;
  end;

function TBase.GetI: Integer; begin Result := FI; end;
procedure TBase.SetI(V: Integer); begin FI := V; end;
function TBase.GetB: Boolean; begin Result := FI <> 0; end;
procedure T1.A; begin end;
procedure T1.B; begin end;
procedure T3.A; begin end;
function T4.F: Integer; begin Result := 0; end;
procedure T6.A; begin end;
procedure T6.C; begin end;

begin
end.
