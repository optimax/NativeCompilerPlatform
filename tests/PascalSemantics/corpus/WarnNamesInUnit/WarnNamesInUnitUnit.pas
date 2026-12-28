unit WarnNamesInUnitUnit;

{ A used unit's E1030 in the source's order among its binding's errors, then F2063 (TO-DO-PAS "Native Pascal: E1030 for
  a $WARN Name dcc64 Does Not Know", its probes). }

interface

{$WARN BOGUS1 OFF}

procedure P;

implementation

procedure P;
begin
  X1 := 1;
  {$WARN BOGUS2 OFF}
  X2 := 1;
  {$WARN SYMBOL_PLATFORM}
end;

end.
