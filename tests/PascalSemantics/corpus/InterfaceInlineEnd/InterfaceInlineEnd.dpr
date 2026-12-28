program InterfaceInlineEnd;

{$APPTYPE CONSOLE}

// inline on an interface's method, which dcc64 37.0 takes for the interface's end (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as
// dcc64", its probes): "'END' expected
// but 'INLINE' found", inline skipped, the methods after it read as the program's routines, the interface's end the
// first one's block, without its begin; a type's declaration then "Declaration expected", the program's block ended at
// its end, "'.' expected" after it, nothing read after that. dcc64's lines. Written for these checks.

type
  I1 = interface
    procedure A; overload; inline;
    procedure B;
  end;
  T1 = class
  end;

procedure P;
begin
end;

begin
  P;
end.
