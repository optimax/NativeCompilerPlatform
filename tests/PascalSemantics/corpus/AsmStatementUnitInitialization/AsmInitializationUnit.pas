unit AsmInitializationUnit;
{ AsmStatementUnitInitialization's unit: an asm statement in its initialization section. }

interface

procedure P;

implementation

procedure P;
begin
  WriteLn(1);
end;

initialization
  WriteLn(3);
  asm
    nop
  end;
  WriteLn(4);
  X := 2;
end.
