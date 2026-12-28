unit Base;
{ Another version of ..\Base.pas, its interface changed: Middle.nlib, built against the first, does not match it (F2051). }

interface

function Greeting: string;
function Farewell: string;

implementation

function Greeting: string;
begin
  Result := 'hello from the other Base';
end;

function Farewell: string;
begin
  Result := 'bye';
end;

end.
