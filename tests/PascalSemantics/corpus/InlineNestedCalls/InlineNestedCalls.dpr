program InlineNestedCalls;

{ An inline routine's call of a routine nested in it, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2439 and E2501
  for an Inline Routine With an Open Array Parameter or a Nested Routine's Call"): E2501 Inline function cannot call
  nested routine 'Inner', at each line of the routine's own statements that names one, a call or its address, once a
  line; not a call in a nested routine, nor an inline routine's call of its own sibling, nor a routine without inline.
  dcc64 compiles no routine's code after its first error, so only the first such routine's are reported, and the errors
  of the statements after it are. }

procedure Siblings;
  procedure Sib;
  begin
    Writeln('sib');
  end;
  procedure Inl; inline;
  begin
    Sib;
  end;
begin
  Inl;
end;

function NotInline(N: Integer): Integer;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
  Result := Inner(N);
end;

function OuterNoCall(N: Integer): Integer; inline;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
  procedure Caller;
  begin
    Writeln(Inner(1));
  end;
begin
  Result := N + 1;
end;

procedure OuterProc; inline;
var
  P: Pointer;
  procedure Inner;
  begin
    Writeln('inner');
  end;
begin
  Inner;
  Inner; Inner;
  P := @Inner;
  Writeln(P <> nil);
end;

function Later(N: Integer): Integer; inline;
  function Inner(K: Integer): Integer;
  begin
    Result := K * 2;
  end;
begin
  Result := Inner(N);
end;

begin
  Siblings;
  Writeln(NotInline(3), OuterNoCall(3), Later(3));
  OuterProc;
  Missing := 1;
end.
