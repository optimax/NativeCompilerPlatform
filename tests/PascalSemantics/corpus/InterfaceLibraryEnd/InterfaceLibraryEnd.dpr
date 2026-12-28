program InterfaceLibraryEnd;

{$APPTYPE CONSOLE}

// library among an interface's method directives, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Interface Method
// Directives Ranked, H2219 and E2228, as dcc64"): taken right after the heading; after another directive the interface's
// end, "'END' expected but 'LIBRARY' found", library then skipped, the interface's end the program block's, "'.'
// expected" after it, nothing read after that. dcc64's lines. Written for these checks.

type
  IFoo = interface
    procedure M1; library;
    procedure M2; library; overload;
    procedure M3; overload; library;
  end;

begin
end.
