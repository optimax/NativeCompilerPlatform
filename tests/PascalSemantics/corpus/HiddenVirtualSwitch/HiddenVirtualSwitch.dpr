program HiddenVirtualSwitch;

{$APPTYPE CONSOLE}

// W1010 under {$WARN HIDDEN_VIRTUAL}, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: W1002 for external's index and
// delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It"): the state in force at the token
// after the method's heading and the directives reintroduce, overload, virtual, dynamic, message and override at its start
// (the first other directive, or the next member or the type's end). dcc64's lines. Written for these checks.

type
  TA = class
    procedure M1; virtual;
    procedure M2; virtual;
    procedure M3; virtual;
    procedure M4; virtual;
    procedure M5; virtual;
    procedure M6; virtual;
    procedure M7; virtual;
    procedure M8; virtual;
    procedure M9; virtual;
    procedure N1; virtual;
    procedure N2; virtual;
    procedure N3; virtual;
    procedure N4; virtual;
    procedure N5; virtual;
    function N6: Integer; virtual;
    procedure V1; virtual;
    procedure V2; virtual;
    procedure V3; virtual;
    procedure V4; virtual;
    procedure V5; virtual;
    procedure V6; virtual;
    procedure V7; virtual;
    procedure V8; virtual;
  end;

  TB = class(TA)
    {$WARN HIDDEN_VIRTUAL OFF} procedure M1; {$WARN HIDDEN_VIRTUAL ON}
    procedure {$WARN HIDDEN_VIRTUAL OFF} M2; {$WARN HIDDEN_VIRTUAL ON}
    procedure M3 {$WARN HIDDEN_VIRTUAL OFF}; {$WARN HIDDEN_VIRTUAL ON}
    procedure M4; {$WARN HIDDEN_VIRTUAL OFF} {$WARN HIDDEN_VIRTUAL ON}
    procedure M5; {$WARN HIDDEN_VIRTUAL OFF}
    procedure M6; {$WARN HIDDEN_VIRTUAL ON}
    procedure M7; stdcall; {$WARN HIDDEN_VIRTUAL OFF}
    procedure M8; {$WARN HIDDEN_VIRTUAL ON} stdcall; {$WARN HIDDEN_VIRTUAL OFF}
    procedure M9; {$WARN HIDDEN_VIRTUAL ON}
    procedure N1; {$WARN HIDDEN_VIRTUAL OFF} stdcall; {$WARN HIDDEN_VIRTUAL ON}
    procedure N2; {$WARN HIDDEN_VIRTUAL OFF} overload; {$WARN HIDDEN_VIRTUAL ON}
    procedure N3 stdcall; {$WARN HIDDEN_VIRTUAL OFF} {$WARN HIDDEN_VIRTUAL ON}
    procedure N4 {$WARN HIDDEN_VIRTUAL OFF} stdcall; {$WARN HIDDEN_VIRTUAL ON}
    {$WARN HIDDEN_VIRTUAL OFF}
    procedure N5;
    {$WARN HIDDEN_VIRTUAL ON}
    procedure V1; {$WARN HIDDEN_VIRTUAL OFF} virtual; {$WARN HIDDEN_VIRTUAL ON}
    procedure V2; {$WARN HIDDEN_VIRTUAL OFF} dynamic; {$WARN HIDDEN_VIRTUAL ON}
    procedure V3; {$WARN HIDDEN_VIRTUAL OFF} overload; stdcall; {$WARN HIDDEN_VIRTUAL ON}
    procedure V4; overload; {$WARN HIDDEN_VIRTUAL OFF} virtual; {$WARN HIDDEN_VIRTUAL ON}
    procedure V5; overload; {$WARN HIDDEN_VIRTUAL OFF} stdcall; {$WARN HIDDEN_VIRTUAL ON}
    procedure V6; {$WARN HIDDEN_VIRTUAL OFF} virtual; abstract; {$WARN HIDDEN_VIRTUAL ON}
    procedure V7; {$WARN HIDDEN_VIRTUAL OFF} deprecated; {$WARN HIDDEN_VIRTUAL ON}
    procedure V8; {$WARN HIDDEN_VIRTUAL OFF} virtual; stdcall; {$WARN HIDDEN_VIRTUAL ON}
    function N6: Integer; {$WARN HIDDEN_VIRTUAL OFF}
  end;
  {$WARN HIDDEN_VIRTUAL ON}

procedure TA.M1; begin end;
procedure TA.M2; begin end;
procedure TA.M3; begin end;
procedure TA.M4; begin end;
procedure TA.M5; begin end;
procedure TA.M6; begin end;
procedure TA.M7; begin end;
procedure TA.M8; begin end;
procedure TA.M9; begin end;
procedure TA.N1; begin end;
procedure TA.N2; begin end;
procedure TA.N3; begin end;
procedure TA.N4; begin end;
procedure TA.N5; begin end;
function TA.N6: Integer; begin Result := 0; end;
procedure TA.V1; begin end;
procedure TA.V2; begin end;
procedure TA.V3; begin end;
procedure TA.V4; begin end;
procedure TA.V5; begin end;
procedure TA.V6; begin end;
procedure TA.V7; begin end;
procedure TA.V8; begin end;
procedure TB.M1; begin end;
procedure TB.M2; begin end;
procedure TB.M3; begin end;
procedure TB.M4; begin end;
procedure TB.M5; begin end;
procedure TB.M6; begin end;
procedure TB.M7; begin end;
procedure TB.M8; begin end;
procedure TB.M9; begin end;
procedure TB.N1; begin end;
procedure TB.N2; begin end;
procedure TB.N3; begin end;
procedure TB.N4; begin end;
procedure TB.N5; begin end;
function TB.N6: Integer; begin Result := 0; end;
procedure TB.V1; begin end;
procedure TB.V2; begin end;
procedure TB.V3; begin end;
procedure TB.V4; begin end;
procedure TB.V5; begin end;
procedure TB.V7; begin end;
procedure TB.V8; begin end;

begin
end.
