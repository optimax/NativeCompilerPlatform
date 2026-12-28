unit HelperScopeUser;

{ A class, and a routine that uses the helpers HelperScopeHelpers gives it and Integer (TO-DO-PAS "Native Pascal: Helpers"). }

interface

uses
  HelperScopeHelpers;

type
  TCounter = HelperScopeHelpers.TCounter;

function Counted(Counter: TCounter): Integer;

implementation

function Counted(Counter: TCounter): Integer;
begin
  Result := Counter.Doubled.Twice;
end;

end.
