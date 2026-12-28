program StaticMethodBodiesRecord;

{$APPTYPE CONSOLE}

// A method's implementation written with class where its declaration is neither a class method nor static, or without
// class where it is either, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2037 for a static Method That Is No Class
// Method, E2398 for a Record's Class Method Without static"): E2037 at its name, where dcc64 has read the heading to its
// semicolon, and the declaration E2065; a class's class method and instance method, a record's class method (after its
// E2398), its static method that is no class method and its class method marked static, a class helper's and a record
// helper's. dcc64's lines. Written for these checks.

type
  TC = class
  public
    class procedure CM;
    procedure IM;
  end;
  TR = record
  public
    class procedure R1;
    procedure RS; static;
    class procedure RC; static;
  end;
  THelper = class helper for TC
  public
    procedure HS; static;
    class procedure HC;
  end;
  TRHelper = record helper for TR
  public
    procedure RHS; static;
    class procedure RH; static;
  end;

procedure TC.CM; begin end;
class procedure TC.IM; begin end;
procedure TR.R1; begin end;
class procedure TR.RS; begin end;
procedure TR.RC; begin end;
procedure THelper.HS; begin end;
class procedure THelper.HC; begin end;
procedure TRHelper.RHS; begin end;
class procedure TRHelper.RH; begin end;

begin
end.
