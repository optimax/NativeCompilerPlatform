unit FinalizationOnly;
{ Its finalization without an initialization (FinalizationWithoutInitialization.dpr). }

interface

procedure Note;

implementation

var
  Count: Integer;

procedure Note;
begin
  Inc(Count);
end;

finalization
  WriteLn(Count);
  Note;
  WriteLn(Count);
  WriteLn('finalized');
end.
