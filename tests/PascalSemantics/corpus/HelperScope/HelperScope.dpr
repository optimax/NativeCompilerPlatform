program HelperScope;

{ A helper is in scope where its unit is (TO-DO-PAS "Native Pascal: Helpers"): HelperScopeHelpers' helpers serve
  HelperScopeUser, which uses that unit, and not this program, which uses HelperScopeUser only. }

uses
  HelperScopeUser;

var
  Counter: TCounter;
  N: Integer;

begin
  Counter := TCounter.Create;
  N := Counter.Doubled;
  N := N.Twice;
  N := Counted(Counter);
end.
