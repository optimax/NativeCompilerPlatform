program ExternalPlatformSpecifiers;

{$APPTYPE CONSOLE}

// external's index and delayed, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: W1002 for external's index and
// delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It"): W1002 'INDEX' and 'DELAYED' at
// their words, before the errors of index's value (an integer constant); none under {$WARN SYMBOL_PLATFORM OFF}; index or
// delayed right after external is the library's name (E2003, a number after it E2066); a specifier given again E1030
// 'EXTERNAL' at the token that ends the directive, after its other diagnostics. dcc64's lines. Written for these checks.

procedure A; external 'k.dll' index 5;
procedure B; external 'k.dll' delayed;
procedure C; external 'k.dll' name 'X' index 5;
procedure D; external 'k.dll' name 'X' delayed;
procedure E; external 'k.dll' index 5 delayed;
function F: Integer; stdcall; external 'k.dll' index 3;
procedure G; external 'k.dll'
  index
  6;
procedure H; external 'k.dll' name 'Y'
  delayed;
{$WARN SYMBOL_PLATFORM OFF}
procedure I; external 'k.dll' index 7;
{$WARN SYMBOL_PLATFORM ON}
procedure J; external 'k.dll' index 8 delayed; deprecated;
procedure K; stdcall; external 'k.dll' delayed; platform;
procedure L1; external 'k.dll' index 1
  name
  'Z';
procedure L2; external 'k.dll' delayed
  name
  'Z';
procedure M; external 'k.dll' index Missing;
procedure N; external 'k.dll' index 'a';
procedure P1; external 'k.dll' name 'Q'
  name
  'R';
procedure P2; external 'k.dll' index 1
  index
  2;
procedure P3; external
  index
  4;
procedure P5; external delayed;
procedure P6; external 'k.dll' delayed
  delayed;
procedure P7; external 'k.dll' index 1      delayed
  index
  2;
procedure P8; external 'k.dll' name 'Q' name
  'R'
  ;
procedure P9; external 'k.dll' name 'Q' name 'R'
  index 3;
procedure P10; external 'k.dll' name 'Q' name 'R'; stdcall;
procedure P11; external 'k.dll' index 5 delayed;

begin
end.
