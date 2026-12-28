unit UnitStepsHalting;
{ UnitStepsHalt.dpr's second unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7):
  a managed record global and a class with a class constructor and destructor, and a finalization section that halts. }

interface

uses
  UnitStepsFirst;

type
  TStepsRecord = record
    Tag: Integer;
    class operator Initialize(out R: TStepsRecord);
    class operator Finalize(var R: TStepsRecord);
  end;

  TStepsClass = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

var
  G: TStepsRecord;

implementation

class operator TStepsRecord.Initialize(out R: TStepsRecord);
begin
  R.Tag := 0;
  WriteLn('halting G initialized');
end;

class operator TStepsRecord.Finalize(var R: TStepsRecord);
begin
  WriteLn('halting G finalized, ', R.Tag);
end;

class constructor TStepsClass.Create;
begin
  WriteLn('halting class constructor');
end;

class destructor TStepsClass.Destroy;
begin
  WriteLn('halting class destructor');
end;

class procedure TStepsClass.Touch;
begin
end;

initialization
  TStepsClass.Touch;
  G.Tag := 1;
  WriteLn('halting initialization');

finalization
  WriteLn('halting finalization, ExitCode ', ExitCode);
  Halt(7);
  WriteLn('not reached');
end.
