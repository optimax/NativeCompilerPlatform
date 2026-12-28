unit UnitStepsClassHalting;
{ UnitStepsClassHalt.dpr's second unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
  5.7): a class constructor that halts, before the unit's managed global is initialized and its initialization section
  runs. }

interface

uses
  UnitStepsFirst;

type
  TClassHaltingRecord = record
    Tag: Integer;
    class operator Initialize(out R: TClassHaltingRecord);
    class operator Finalize(var R: TClassHaltingRecord);
  end;

  TClassHalting = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

var
  G: TClassHaltingRecord;

implementation

class operator TClassHaltingRecord.Initialize(out R: TClassHaltingRecord);
begin
  R.Tag := 0;
  WriteLn('class halting G initialized');
end;

class operator TClassHaltingRecord.Finalize(var R: TClassHaltingRecord);
begin
  WriteLn('class halting G finalized');
end;

class constructor TClassHalting.Create;
begin
  WriteLn('class constructor halts with 9');
  Halt(9);
end;

class destructor TClassHalting.Destroy;
begin
  WriteLn('class destructor');
end;

class procedure TClassHalting.Touch;
begin
end;

initialization
  TClassHalting.Touch;
  WriteLn('not reached');

finalization
  WriteLn('not reached either');
end.
