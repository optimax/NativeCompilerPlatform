program AnonymousFunctionName;

{ E2555 for the Result of a function that is no method, whose name an anonymous method assigns, as dcc64 37.0 reports
  it (TO-DO-PAS "Native Pascal: E2555 Only in the First Anonymous Method That Has One"): at the function's end, where no
  error has been reported; a later function's, after that error, is not reported. A method's name assigned is reported
  at the name (the corpus's AnonymousCaptureKinds). Written for these checks. }

uses
  SysUtils;

function Outer(N: Integer): Integer;
var
  P: TProc;
begin
  Outer := N;
  P := procedure
    begin
      Outer := N + 1;
    end;
  P;
end;

function Outer2(N: Integer): Integer;
var
  P: TProc;
begin
  Outer2 := N;
  P := procedure
    begin
      Outer2 := N + 1;
    end;
end;

begin
  Writeln(Outer(4));
end.
