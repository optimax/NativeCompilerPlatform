unit Tools;
{ A unit whose interface declares a routine it never implements (E2065), and one implemented in Delphi's short form, the
  heading without its parameters; routines bound to a library in the implementation, as Delphi's Windows units bind theirs:
  by the name alone (Scaled), by a heading of other parameters (Differs, E2267, a routine of its own, the interface's E2065),
  and a routine bound twice (Scaled again, E2023 for a function's new declaration without its result). Written for these checks. }

interface

procedure Helper;
function Twice(X: Integer): Integer;
function Scaled(Number, Numerator, Denominator: Integer): Integer; stdcall;
function Differs(X: Integer): Integer; stdcall;

implementation

function Twice;
begin
  Result := X * 2;
end;

function Scaled; external 'kernel32.dll' name 'MulDiv';
function Differs(X: string): Integer; external 'kernel32.dll' name 'lstrlenW';
function Scaled; external 'kernel32.dll' name 'MulDiv';

end.
