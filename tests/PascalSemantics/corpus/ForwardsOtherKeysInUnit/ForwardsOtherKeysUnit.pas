unit ForwardsOtherKeysUnit;

{ Routines of the interface and the headings of the implementation after them: one of another key declares a routine of
  its own (E2267, E2254), which the unit calls, the interface's E2065 on the line of its heading's semicolon unless a later
  heading implements it; a function of the interface without its result (E2023), implemented in the short form; an
  external heading of another key (E2267). Written for these checks. }

interface

function G1: Integer;
function G2(X: Integer): Integer;
procedure G3(X: Integer); overload;
procedure G4(X: Integer);
procedure G5(X: Integer);
  stdcall;
function G6
  (X: Integer)
  : Integer;
function G7;
function G8(X: Integer): Cardinal; stdcall;

implementation

function G1: Integer; begin Result := 0; end;
function G2(X: string): Integer; begin Result := 0; end;
procedure G3(X: string); begin end;
procedure G3(X: Integer); begin end;
procedure G4(X: Char); begin end;

procedure Use;
begin
  G2('a');
  G4('a');
end;

function G7; begin end;
function G8(X: Pointer): Cardinal; stdcall; external 'kernel32.dll' name 'GetTickCount';

end.
