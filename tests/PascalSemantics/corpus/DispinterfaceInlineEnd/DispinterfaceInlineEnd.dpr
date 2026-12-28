program DispinterfaceInlineEnd;

{$APPTYPE CONSOLE}

// inline on a dispinterface's method, which dcc64 37.0 takes for the dispinterface's end (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as
// dcc64", its probes): "'END'
// expected but 'INLINE' found", the method after it the program's routine, its dispid E2070, the dispinterface's end its
// block, without its begin; the program read on after it. dcc64's lines. Written for these checks.

type
  D1 = dispinterface
    ['{11111111-1111-1111-1111-111111111111}']
    procedure A; dispid 1; inline;
    procedure B; dispid 2;
  end;

var
  X: Integer;

begin
  X := Gone;
end.
