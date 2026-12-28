unit UnitStepsExiting;
{ UnitStepsExit.dpr's second unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7):
  Exit in its initialization and in its finalization section, each of which then ends, and a managed record global, whose
  finalization at the finalization section's end Exit skips, as dcc64 37.0's does. }

interface

uses
  UnitStepsFirst;

type
  TExitingRecord = record
    Tag: Integer;
    class operator Initialize(out R: TExitingRecord);
    class operator Finalize(var R: TExitingRecord);
  end;

var
  G: TExitingRecord;

implementation

class operator TExitingRecord.Initialize(out R: TExitingRecord);
begin
  R.Tag := 0;
  WriteLn('exiting G initialized');
end;

class operator TExitingRecord.Finalize(var R: TExitingRecord);
begin
  WriteLn('exiting G finalized, ', R.Tag);
end;

initialization
  G.Tag := 1;
  WriteLn('exiting initialization');
  if G.Tag = 1 then
    Exit;
  WriteLn('not reached');

finalization
  WriteLn('exiting finalization');
  if G.Tag = 2 then
    Exit;
  WriteLn('not reached');
end.
