program PrivateNeverUsedLocal;

{$APPTYPE CONSOLE}

// H2219 for a local class's private members (E2059) at its routine's end, before the routine's E2065s, under {$HINTS ON}
// there; none for the unit's types where {$HINTS OFF} is in force at its end, as dcc64 37.0 hints them (TO-DO-PAS "Native
// Pascal: W1002 for external's index and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes
// It"). dcc64's lines. Written for these checks.

type
  TA = class
  private
    A1: Integer;
  end;

procedure Local;
type
  TL = class
  private
    L1: Integer;
    procedure L2;
    procedure L3;
  end;
var
  Z: Integer;
begin
  Z := 'a';
end;

procedure Quiet;
type
  TQ = class
  private
    Q1: Integer;
  end;
begin
{$HINTS OFF}
end;
{$HINTS ON}

begin
  Local;
  Quiet;
{$HINTS OFF}
end.
