program NamedWarnSwitches;

{ The named switches of the warnings npas reports, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Named $WARN
  Switches"): $WARN with a warning's name and OFF leaves the warning out from there, ON and DEFAULT report it, ERROR
  reports it as an error of its number (E1012 for W1012), in any case of letters; $WARNINGS OFF leaves out every
  warning, one turned ON or ERROR too, until $WARNINGS ON; $WARN without ON, OFF, ERROR or DEFAULT is E1030. Each warning
  npas reports, turned off: W1012 BOUNDS_ERROR, W1015 FOR_LOOP_VAR_VARPAR, W1018 CASE_LABEL_RANGE, W1021
  COMPARISON_FALSE, W1022 COMPARISON_TRUE, W1023 COMPARING_SIGNED_UNSIGNED, W1024 COMBINING_SIGNED_UNSIGNED, W1050
  WIDECHAR_REDUCED, W1057 IMPLICIT_STRING_CAST, W1058 IMPLICIT_STRING_CAST_LOSS, W1061 CVT_WCHAR_TO_ACHAR, W1062
  CVT_NARROWING_STRING_LOST, W1073 COMBINING_SIGNED_UNSIGNED64 and W1074 UNKNOWN_CUSTOM_ATTRIBUTE, an unknown attribute
  then W1025 UNSUPPORTED_CONSTRUCT. Written for these checks. }

{$APPTYPE CONSOLE}
{$WARN BOUNDS_ERROR}
{$WARN BOUNDS_ERROR MAYBE}

type
  TUnknownAttribute = class
  end;
  TSmall = 1..10;

procedure Bump(var X: Integer);
begin
end;

{$WARN UNKNOWN_CUSTOM_ATTRIBUTE OFF}
[Unknown]
procedure P;
begin
end;

{$WARN UNSUPPORTED_CONSTRUCT OFF}
[Unknown]
procedure Q;
begin
end;

{$WARN UNKNOWN_CUSTOM_ATTRIBUTE ERROR}
[Unknown]
procedure R;
begin
end;

procedure Run(B: Byte; Sm: TSmall; C: Cardinal; I: Integer; WC: WideChar; U: UInt64);
var
  K: Integer;
  X: Int64;
  AC: AnsiChar;
  S: string;
  A: AnsiString;
  F1: array[1..4] of Char;
  A1: array[1..4] of AnsiChar;
begin
  {$WARN BOUNDS_ERROR OFF}
  B := 300;
  {$WARN BOUNDS_ERROR ON}
  B := 301;
  {$WARN BOUNDS_ERROR ERROR}
  B := 302;
  {$WARN BOUNDS_ERROR DEFAULT}
  B := 303;
  {$warn bounds_error off}
  B := 304;
  {$WARN BOUNDS_ERROR ON}
  {$WARNINGS OFF}
  B := 305;
  {$WARN BOUNDS_ERROR ERROR}
  B := 306;
  {$WARNINGS ON}
  {$WARN BOUNDS_ERROR ON}
  {$WARN FOR_LOOP_VAR_VARPAR OFF}
  for K := 1 to 2 do Bump(K);
  {$WARN CASE_LABEL_RANGE OFF}
  case Sm of 0: ; end;
  {$WARN COMPARISON_FALSE OFF}
  if B > 255 then ;
  {$WARN COMPARISON_TRUE OFF}
  if B >= 0 then ;
  {$WARN COMPARING_SIGNED_UNSIGNED OFF}
  if C > I then ;
  {$WARN COMBINING_SIGNED_UNSIGNED OFF}
  X := C + I;
  {$WARN WIDECHAR_REDUCED OFF}
  if WC in ['a'..'z'] then ;
  {$WARN IMPLICIT_STRING_CAST OFF}
  S := A1;
  {$WARN IMPLICIT_STRING_CAST_LOSS OFF}
  A := F1;
  {$WARN CVT_WCHAR_TO_ACHAR OFF}
  AC := #$0100;
  {$WARN CVT_NARROWING_STRING_LOST OFF}
  A := 'x'#$0100;
  {$WARN COMBINING_SIGNED_UNSIGNED64 OFF}
  U := U + I;
  {$WARN IMPLICIT_STRING_CAST_LOSS ON}
  A := F1;
  {$WARN CASE_LABEL_RANGE ERROR}
  case Sm of 0: ; end;
end;

begin
end.
