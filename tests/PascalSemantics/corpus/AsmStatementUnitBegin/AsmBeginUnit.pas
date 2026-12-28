unit AsmBeginUnit;
{ AsmStatementUnitBegin's unit: an asm statement in its begin section, after a global assigned. }

interface

implementation

var
  G: Integer;

begin
  G := 3;
  asm
    nop
  end;
  X := 2;
end.
