program StaticMethodBodies;

{$APPTYPE CONSOLE}

// The implementation of a class's method marked static that is no class method, as dcc64 37.0 takes it (TO-DO-PAS "Native
// Pascal: E2037 for a static Method That Is No Class Method, E2398 for a Record's Class Method Without static"): after its
// E2376, static makes it a class method, whose implementation is written with class; one without class is E2037 at its
// name, where dcc64 has read the heading to its semicolon (on that line, which dcc64's rule for errors close together counts
// from), and implements nothing, the declaration E2065. A class method marked static, a virtual one marked static, a
// function, a short heading and a long one alike. dcc64's lines. Written for these checks.

type
  TC = class
  public
    procedure S1; static;
    procedure S2; static;
    procedure S3(A: Integer); static;
    function S4: Integer; static;
    class procedure CS; static;
    procedure VS; virtual; static;
    procedure S5; static;
    procedure S6; static;
    procedure S7; static;
  end;

procedure TC.S1; begin end;
class procedure TC.S2; begin end;
procedure TC.S3; begin end;
function TC.S4: Integer;
begin
  Result := 1;
end;
procedure TC.CS; begin end;
procedure TC.VS; begin end;
procedure
  TC.
  S5
  ;
begin end;
procedure TC.S6; begin Missing1; end;
procedure TC.S7;           begin Missing2; end;

begin
  TC.S2;
end.
