program DispinterfaceDirectives;

{$APPTYPE CONSOLE}

// A dispinterface's method directives and its ancestor, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: Interface
// Method Directives Ranked, H2219 and E2228, as dcc64"): dispid taken, twice too; any other directive, and any identifier
// after a method, E2230 at it, deprecated's message read, any other's value "';' expected", the tokens up to the semicolon
// or the next identifier skipped, as in an interface (the corpus's InterfaceMethodDirectives). An ancestor is E2228 at its
// open parenthesis; a GUID missing after it E2229 at the token after it. dcc64's lines. Written for these checks.

type
  IDisp = dispinterface
    ['{00000000-0000-0000-0000-000000000001}']
    procedure D1; dispid 1;
    procedure D2; dispid 2;          dispid 3;
    function D3: Integer; dispid 4;
    procedure D4; dispid 5;          overload;
    procedure D5; overload;          dispid 6;
    procedure D6; deprecated;
    procedure D7; deprecated          'x';
    function D8: Integer; safecall;
    procedure D9; virtual;
    procedure D10; overload;          Missing;
    procedure D11; overload;           Missing;
  end;

  IDispSkipped = dispinterface
    ['{00000000-0000-0000-0000-000000000002}']
    procedure S1; virtual 5;          overload;
    procedure S2; Foo 1          2;
    procedure S3; message          5;
    procedure S4; Foo          Bar;
    procedure S5; Foo          :          Integer;
    procedure S6; overload          stdcall;
    procedure S7; external          'a.dll';
    procedure S8; dispid 9          stdcall;
    procedure S9(A: Missing1);          overload;
  end;

  IDispAncestor = dispinterface(IDispatch) ['{00000000-0000-0000-0000-000000000003}'] procedure E1(A: Missing2); end;
  IDispAncestor2 = dispinterface(IDispatch)   ['{00000000-0000-0000-0000-000000000004}']
    procedure E2(A: Missing3);
  end;
  IDispAncestor3 =
    dispinterface
    (
    IDispatch
    )
    ['{00000000-0000-0000-0000-000000000005}']
  end;
  IDispNoGuid = dispinterface(IDispatch)
  end;
  IDispUndeclared = dispinterface(Missing4)      ['{00000000-0000-0000-0000-000000000006}']
  end;

begin
end.
