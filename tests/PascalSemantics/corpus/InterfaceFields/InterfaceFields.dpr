program InterfaceFields;

{$APPTYPE CONSOLE}

// Fields in interfaces and dispinterfaces, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Interface Method
// Directives Ranked, H2219 and E2228, as dcc64"): E2209 at a field's first name, a property's hint after its semicolon
// one (as in a class, where it is E2169), the names joined to it after its error too; each name then H2219 at the
// program's end, after its E2065s, in their order. An identifier after a method is a directive (the corpus's
// InterfaceMethodDirectives). dcc64's lines. Written for these checks.

type
  IFirst = interface
    X: Integer;
    procedure M;
  end;

  IHint = interface
    function GetP: Integer;
    property P: Integer read GetP; deprecated;
    procedure M;
  end;

  IHint2 = interface
    function GetP: Integer;
    property P: Integer read GetP; platform;
  end;

  IHint3 = interface
    function GetP: Integer;
    property P: Integer read GetP; experimental;
  public
    procedure N;
  end;

  IDispHint = dispinterface
    ['{00000000-0000-0000-0000-000000000001}']
    property DP: Integer dispid 4;    deprecated;
  end;

  TC = class
    function GetP: Integer;
    property P: Integer read GetP; deprecated;
    procedure M;
    procedure Q;
  end;

function TC.GetP: Integer;
begin
  Result := 0;
end;

procedure Forwarded; forward;

begin
end.
