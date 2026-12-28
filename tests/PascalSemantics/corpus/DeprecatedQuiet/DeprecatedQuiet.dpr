program DeprecatedQuiet;

{$APPTYPE CONSOLE}

// Where dcc64 37.0 leaves hints' warnings out (TO-DO-PAS "Native Pascal: W1000 for a Deprecated Symbol"): a routine's
// body (a forward one's too) those of its own hints, not of another kind (a platform routine's body warns of a deprecated
// routine); a type's methods' bodies those of the type's hints, not their implementations' headings; a deprecated method's
// body not at all. {$WARN SYMBOL_DEPRECATED OFF}, {$WARNINGS OFF}, {$WARN SYMBOL_PLATFORM OFF} and {$WARN
// SYMBOL_EXPERIMENTAL OFF} leave each its warnings out, ON and DEFAULT give them, ERROR makes W1000 the error E1000.
// dcc64's lines. Written for these checks.

type
  TOld = Integer deprecated;
  TOldC = class
    procedure M;
    procedure M2(X: Integer);
    class function Make: TOldC;
  end deprecated;
  TC = class
    procedure M; deprecated;
    procedure N(X: TOldC);
  end;
  TPl = class
    procedure M;
  end platform;

var
  VP: Integer platform;
  VD: Integer deprecated;
  W: Integer platform;
  X: Integer experimental;
  Z: Integer deprecated platform experimental;

procedure R9; deprecated;
begin
end;

procedure R; deprecated;
var
  I: Integer;
  L: TOld;
begin
  R9;
  L := 0;
  I := VP + L;
  if I = 0 then
    WriteLn;
end;

procedure RP; platform;
var
  I: Integer;
begin
  R9;
  I := VP;
  if I = 0 then
    WriteLn;
end;

procedure RF; deprecated; forward;

procedure RF;
begin
  R9;
end;

procedure TOldC.M;
var
  I: Integer;
  L: TOldC;
begin
  R9;
  I := VP;
  L := nil;
  if (I = 0) and (L = nil) then
    WriteLn;
end;

procedure TOldC.M2(X: Integer);
begin
end;

class function TOldC.Make: TOldC;
begin
  Result := nil;
end;

procedure TC.M;
var
  L: TOld;
begin
  L := 0;
  if L = 0 then
    M;
end;

procedure TC.N(X: TOldC);
begin
end;

procedure TPl.M;
var
  I: Integer;
begin
  I := VP + VD;
  if I = 0 then
    WriteLn;
end;

var
  I: Integer;
begin
  I := 0;
  {$WARN SYMBOL_DEPRECATED OFF}
  R;
  {$WARN SYMBOL_DEPRECATED ON}
  R;
  {$WARN SYMBOL_DEPRECATED DEFAULT}
  R;
  {$WARNINGS OFF}
  R;
  {$WARNINGS ON}
  {$WARN SYMBOL_PLATFORM OFF}
  I := I + VP + Z;
  {$WARN SYMBOL_PLATFORM ON}
  {$WARN SYMBOL_EXPERIMENTAL OFF}
  I := I + X + Z;
  {$WARN SYMBOL_EXPERIMENTAL ON}
  I := I + W + X + Z + VD;
  WriteLn(I);
  {$WARN SYMBOL_DEPRECATED ERROR}
  R;
end.
