program InlineNestedCallsSettings;

{ An inline routine's call of a routine nested in it under INLINE OFF and INLINE AUTO, as dcc64 37.0 reports it
  (TO-DO-PAS "Native Pascal: E2439 and E2501 for an Inline Routine With an Open Array Parameter or a Nested Routine's
  Call"): the setting at the routine's end decides, INLINE ON there E2501, OFF or AUTO none, whatever the setting at
  its heading or at its call; a method's call E2501 too. }

type
  TObj = class
    function Twice(N: Integer): Integer; inline;
  end;

{$INLINE OFF}
function OffAtEnd(N: Integer): Integer; inline;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
  Result := Inner(N);
end;
{$INLINE ON}

function OffInBody(N: Integer): Integer; inline;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
{$INLINE OFF}
  Result := Inner(N);
end;
{$INLINE ON}

{$INLINE AUTO}
function AutoAtEnd(N: Integer): Integer; inline;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
  Result := Inner(N);
end;
{$INLINE ON}

function TObj.Twice(N: Integer): Integer;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
{$INLINE OFF}
begin
  Result := Inner(N);
{$INLINE ON}
end;

begin
{$INLINE OFF}
  Writeln(OffAtEnd(2), OffInBody(2), AutoAtEnd(2), TObj.Create.Twice(2));
end.
