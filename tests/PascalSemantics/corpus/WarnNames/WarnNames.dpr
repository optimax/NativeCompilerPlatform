program WarnNames;

{$APPTYPE CONSOLE}

(* The WARN directive read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: E1030 for a $WARN Name dcc64 Does Not Know",
  its probes): the name and the switch each a run of letters, digits and underscores; a name dcc64 knows no warning of is
  E1030 naming it as written (a number, 'W1000', '_' too), none there E1030 '', a known name without ON, OFF, ERROR or
  DEFAULT E1030 'WARN'; anything after the switch ignored. The parser's E1030 comes in the source's order among the
  binding's diagnostics, through the same rule for errors close together, from the directive's name; the text after the
  program's end is not read. *)

{$WARN BOGUS ON}
{$WARN BOGUS2}
{$WARN 1012 OFF}
{$WARN SYMBOL_DEPRECATED}
{$WARN SYMBOL_DEPRECATED BOGUS}
{$WARN}
{$WARN SYMBOL_DEPRECATED ON EXTRA}
{$WARN symbol_deprecated off}
{$WARN W1000 OFF}
{$WARN BOGUS3 OFF EXTRA}
{$WARN BOUNDS_ERROR,COMPARISON_TRUE OFF}
{$WARN 1012}
{$WARN   BOGUS4   OFF  }
{$WARN bogus5 OFF}
{$WARN Bounds_Error Off}
{$WARN 12ab OFF}
{$WARN BOGUS-X OFF}
{$WARN -X OFF}
{$WARN 'X' OFF}
{$WARN BOUNDS_ERROR OFFX}
{$WARN BOUNDS_ERRORX OFF}
{$WARN BOUNDS_ERROR,OFF}
(*$WARN BOGUS6 OFF*)
{$IFDEF NOTDEFINED}
{$WARN BOGUS7 OFF}
{$ENDIF}
{$WARN Bogus8}
{$WARN _}
{$WARN BOUNDS_ERROR ON,}
{$WARN BOUNDS_ERROR O}
{$WARN BOUNDS_ERROR 1}
{$WARN BOUNDS_ERROR+}
{$WARN BOUNDS_ERROR OFF}{$WARN BOGUS9 OFF}
{$WARN UNSAFE_VOID_POINTER OFF}
{$WARN XML_NO_MATCHING_PARM OFF}
{$WARN HIDDEN_VIRTUAL ON}
{$WARN BOUNDS_ERROR DEFAULT}

var
  B: Byte;

begin
  X1 := 1;
  {$WARN BOGUS10 OFF}
  X2 := 2;
  X3:=1;{$WARN Z}
  {$WARN Y}X4:=1;
  X5 := 1; {$WARN BOGUS11 OFF}
  {$WARN BOGUS12 OFF} X6 := 1;
  B := 300;
  {$WARN BOGUS13 OFF}
  B := 301; {$WARN BOGUS14 OFF}
  X7 := 1; {$WARN BOGUS15 OFF} X8 := 1;
  {$WARN BOUNDS_ERROR ERROR}
  B := 302;
end.
{$WARN BOGUS16 OFF}
