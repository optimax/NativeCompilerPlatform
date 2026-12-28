program ForwardsOtherKeys;

{$APPTYPE CONSOLE}

// Forward routines and the headings after them, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: E2267, E2023 and
// E2065 for Forward Declarations as dcc64's"): a heading that gives its parameters implements only a forward routine of
// their key (E2037 where its result, names or modifiers differ); of another key it declares a routine of its own, E2267
// or E2254 where they are not all overload, which calls take, the forward one E2065 unless a later heading implements
// it; E2023 for a function declared forward or external without its result; E2065 on the line of the forward directive.
// dcc64's lines. Written for these checks.

procedure L1(X: Integer); forward;
procedure L1(X: string); begin end;
procedure L2(X: Integer); forward;
procedure L2(X: string); overload; begin end;
procedure L3(X: Integer); overload; forward;
procedure L3(X: string); begin end;
procedure L4(X: Integer); forward;
function L4(X: Integer): Integer; begin Result := 0; end;
procedure L5(X: Integer); forward;
procedure L5(Y: Integer); begin end;
procedure L6(X: Integer); forward;
procedure L6(X, Y: Integer); begin end;
procedure L6(X: Integer); begin end;
procedure L7(X: Integer); forward;
procedure L7; begin end;
procedure L8(X: Integer); forward;
procedure L8; begin end;
procedure L8(X: Integer); begin end;

procedure Q1(X: Integer); forward;
procedure
  Q1(X: string);
  begin end;
procedure Q1(X: Integer); begin end;
procedure Q2(X: Integer); overload; forward;
procedure
  Q2(X: string);
  begin end;
procedure Q2(X: Integer); begin end;
procedure Q3(X: Integer);
  forward;
procedure
  Q4(X: Integer)
  ;
  forward;

function F1; forward;
function F2(X: Integer); forward;
function F3; external 'kernel32.dll' name 'GetTickCount';
function F4(X: Integer): Integer; begin Result := 0; end;
function F4(X: Integer); external 'kernel32.dll' name 'GetTickCount';
function
  F5
  (X: Integer)
  ; forward;
function F1; begin end;
procedure F6(X: Integer); begin end;
function F6(AAAAAAAA: string); begin end;

function E1(X: Integer): Cardinal; stdcall; forward;
function E1(X: Pointer): Cardinal; stdcall; external 'kernel32.dll' name 'GetTickCount';
function E2(X: Integer): Cardinal; stdcall; forward;
function E2(X: Integer): Cardinal; stdcall; external 'kernel32.dll' name 'GetTickCount';

begin
  L1('a');
  L1(1);
  L2('a');
  L6(1, 2);
  L7;
  Q1('a');
  E1(nil);
end.
