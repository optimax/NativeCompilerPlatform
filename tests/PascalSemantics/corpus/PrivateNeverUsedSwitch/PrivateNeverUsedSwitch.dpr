program PrivateNeverUsedSwitch;

{$APPTYPE CONSOLE}

// H2219 under {$HINTS}, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: W1002 for external's index and delayed, H2219 for
// Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It"): a member's where {$HINTS ON} is in force at its name
// and at the unit's end, whatever the state at its other tokens; an interface's field's too. dcc64's lines. Written for
// these checks.

type
  TC = class
  private
    {$HINTS OFF} F1 {$HINTS ON}: Integer;
    {$HINTS OFF} F2: {$HINTS ON} Integer;
    {$HINTS OFF} F3: Integer {$HINTS ON};
    {$HINTS OFF} F4: Integer; {$HINTS ON}
    F5 {$HINTS OFF}: Integer; {$HINTS ON}
    F6: Integer; {$HINTS OFF}
    F7: Integer; {$HINTS ON}
    {$HINTS OFF} procedure M1 {$HINTS ON};
    {$HINTS OFF} procedure M2; {$HINTS ON}
    procedure {$HINTS OFF} M3; {$HINTS ON}
    procedure M4; {$HINTS OFF}
    procedure M5; {$HINTS ON}
    procedure {$HINTS OFF} M6 {$HINTS ON};
    {$HINTS OFF} property P1: Integer read F1; {$HINTS ON}
    property P2: Integer {$HINTS OFF} read F1; {$HINTS ON}
    property P3: Integer read F1; {$HINTS OFF}
    property P4: Integer read F1; {$HINTS ON}
  end;

  IFoo = interface
    {$HINTS OFF} X1: Integer; {$HINTS ON}
    X2: Integer;
  end;

procedure TC.M1; begin end;
procedure TC.M2; begin end;
procedure TC.M3; begin end;
procedure TC.M4; begin end;
procedure TC.M5; begin end;
procedure TC.M6; begin end;

begin
end.
