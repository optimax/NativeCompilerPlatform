program StaticMethodBodyScope;

{$APPTYPE CONSOLE}

// The body of a method's implementation whose class differs from its declaration's (E2037), as dcc64 37.0 binds it
// (TO-DO-PAS "Native Pascal: E2037 for a static Method That Is No Class Method, E2398 for a Record's Class Method Without
// static"): as the declaration's, its parameters and Self (none for a static method, the class for a class method, the
// object for an instance method), but without the type's members in scope, each E2003. dcc64's lines. Written for these
// checks.

type
  TC = class
  public
    F: Integer;
    class var CV: Integer;
    procedure S1; static;
    procedure S2(A: Integer); static;
    class procedure C1;
    procedure I1;
    procedure Other;
    class procedure COther;
  end;

var
  G: Integer;

procedure TC.S1;
begin
  G := 1;
  CV := 1;
  COther;
  F := 1;
  Other;
  Self.F := 1;
end;
procedure TC.S2;
begin
  G := A;
end;
procedure TC.C1;
begin
  G := 2;
  CV := 2;
  COther;
  F := 2;
  Other;
  Self.F := 2;
end;
class procedure TC.I1;
begin
  G := 3;
  CV := 3;
  COther;
  F := 3;
  Other;
  Self.F := 3;
end;
procedure TC.Other; begin end;
class procedure TC.COther; begin end;

begin
end.
