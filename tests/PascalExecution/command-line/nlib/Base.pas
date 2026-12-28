unit Base;
{ npas's command lines of .nlib files (TO-DO-PAS "Native Pascal: Units as .nlib"): Base.nlib, which Middle.nlib is built
  against; changed\Base.pas is another version of it. }

interface

function Greeting: string;

implementation

function Greeting: string;
begin
  Result := 'hello from Base';
end;

end.
