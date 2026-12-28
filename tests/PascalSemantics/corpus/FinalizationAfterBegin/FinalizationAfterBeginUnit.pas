unit FinalizationAfterBeginUnit;
{ Its begin, then finalization (FinalizationAfterBegin.dpr). }

interface

procedure Note;

implementation

var
  Count: Integer;

procedure Note;
begin
  Inc(Count);
end;

begin
  Note;
finalization
  WriteLn(Count);
  Note;
  WriteLn(Count);
  WriteLn('finalized');
end.
