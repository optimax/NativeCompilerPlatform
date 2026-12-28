unit FinalizationCallsA;
{ FinalizationCalls' first unit (TO-DO-PAS "Native Pascal: A Unit's Finalization and Initialization Called as
  Procedures"): a finalization section, which names the unit's finalization again, a string it finalizes, and a class
  destructor, which the finalization named as a procedure does not run. }

interface

type
  TTracked = class
    class constructor Create;
    class destructor Destroy;
  end;

var
  Count: Integer;
  Text: string;

implementation

class constructor TTracked.Create;
begin
  WriteLn('A class constructor');
end;

class destructor TTracked.Destroy;
begin
  WriteLn('A class destructor');
end;

initialization
  Count := 10;
  Text := 'abc';
  Text := Text + 'def';
  TTracked.ClassName;
finalization
  Inc(Count);
  WriteLn('A finalization ', Count, ' [', Text, ']');
  FinalizationCallsA.finalization;
  WriteLn('A finalization named again');
end.
