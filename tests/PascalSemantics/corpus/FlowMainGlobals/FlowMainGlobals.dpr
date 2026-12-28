program FlowMainGlobals;

{ A program's globals in its main block: followed there; those a routine or an anonymous method names are read and
  given values by every call, read after the block's end, and never W1036; those nothing names H2164, but one
  declared with a value; an inline variable of the block H2164 at its end, but one of a type that needs finalization.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64" and "Native Pascal: W1036 for a
  Variable That Might Not Have Been Initialized", their probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  G, H, A, Unused: Integer;
  Given: Integer = 5;
  R: TProc;

procedure P;
begin
  G := 2;
end;

begin
  WriteLn(G);
  WriteLn(H);
  WriteLn(A);
  R := procedure begin A := 1; end;
  P;
  G := 6;
  H := 7;
  A := 8;
  var S: string;
  var I: Integer;
end.
