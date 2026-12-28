program NestedRoutineReferenceAssigned;

{ A method's nested routine assigned to a variable of a reference to type, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: E2555 for a Nested Routine Given to a reference to Type"): E2555 naming it at the method's end, once though
  given twice, the variable set to nil after it too. }

{$APPTYPE CONSOLE}

type
  TR = reference to function: Integer;

  TThing = class
    Count: Integer;
    procedure Run;
  end;

procedure TThing.Run;

  function Counted: Integer;
  begin
    Result := Count;
  end;

var
  R: TR;
begin
  R := Counted;
  R := Counted;
  R := nil;
  if Assigned(R) then
    WriteLn(R());
end;

begin
  TThing.Create.Run;
end.
