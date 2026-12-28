unit Middle;
{ Built as a .nlib against Base.nlib, which it names by its declarations' hash. }

interface

function Twice: string;

implementation

uses
  Base;

function Twice: string;
begin
  Result := Greeting + ', ' + Greeting;
end;

end.
