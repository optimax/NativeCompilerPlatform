unit RestAsmEndUnit;
{ An asm statement in a routine (UnitRestAsmEnd.dpr). }

interface

procedure P;

implementation

procedure P;
begin
  asm
    nop
  end;
end;

procedure Q;
begin
  X := 1;
end;

end.
