unit RestAsmRoutineUnit;
{ Its end; then a routine with an asm statement (UnitRestAsmRoutine.dpr). }

interface

implementation

end;

procedure Q;
begin
  asm
    nop
  end;
end;

procedure R;
begin
  X := 1;
end;

end.
