unit Tools;
{ A unit whose interface declares a routine implemented in Delphi's short form, the heading without its parameters, and
  routines bound to a library in the implementation by the name alone, as Delphi's Windows units bind theirs. Without
  errors, so that dcc64 37.0 compiles the program after it (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"):
  ForwardsInUnit gives a routine of the interface never implemented (E2065), one bound by a heading that differs from the
  interface's and one bound twice. Written for these checks. }

interface

function Twice(X: Integer): Integer;
function Scaled(Number, Numerator, Denominator: Integer): Integer; stdcall;
function Differs(X: Integer): Integer; stdcall;

implementation

function Twice;
begin
  Result := X * 2;
end;

function Scaled; external 'kernel32.dll' name 'MulDiv';
function Differs; external 'kernel32.dll' name 'lstrlenW';

end.
