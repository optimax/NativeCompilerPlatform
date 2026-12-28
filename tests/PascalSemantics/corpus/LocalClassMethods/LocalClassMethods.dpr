program LocalClassMethods;

{ A local class's methods never implemented, E2065 at the end of the routine that declares the class, as dcc64 37.0
  reports them (TO-DO-PAS "Native Pascal: E2065 for an Anonymous Record's and a Local Class's Methods"): a nested routine's
  at its own end, before its routine's, in the order they are declared, each at its name, whatever error is on its line;
  the program's at its end. A class a routine declares, a method too, takes a number among the program's types of no name
  of their own (A2 ':6', A3 ':01', the tenth), not the routine's (L ':1', TC.M's L ':TC.:1'). }

{$APPTYPE CONSOLE}

type
  TG = class
    procedure GM;
  end;
  TC = class
    procedure M;
  end;

var
  I: Integer;
  A1: record X: Integer; end;

procedure P;
type
  TL = class
    procedure LM;
    function LF: Integer;
  end;
  TL2 = class
    procedure L2M;
  end;
var
  L: record X: Integer; end;
begin
  I := L;
end;

var
  A2: record X: Integer; end;

procedure TC.M;
type
  TML = class
    procedure MLM;
  end;
var
  L: record X: Integer; end;
begin
  I := L;
end;

procedure Q;
type
  TQ = class
    procedure QM;
  end;

  procedure Inner;
  type
    TI = class
      procedure IM;
    end;
  begin
  end;

begin
  Inner;
end;

procedure Fwd; forward;

var
  A3: record X: Integer; end;

begin
  I := A1;
  I := A2;
  I := A3;
end.
