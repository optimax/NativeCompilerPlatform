program InterfaceVarSection;

{$APPTYPE CONSOLE}

// A var section in an interface, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Interface Method Directives Ranked,
// H2219 and E2228, as dcc64"): the interface's end, "'END' expected but 'VAR' found", as a helper's; the var section the
// program's, the interface's end its block's, "'.' expected" after it, nothing read after that. dcc64's lines. Written
// for these checks.

type
  IFoo = interface
    procedure M;
  var V: Integer;
  end;

begin
end.
