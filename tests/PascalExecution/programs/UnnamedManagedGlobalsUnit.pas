unit UnnamedManagedGlobalsUnit;

{ Globals of UnnamedManagedGlobals' unit: of its interface, one named by the program; of its implementation, one named
  only in a routine nothing calls, a static array and one never named. Each is initialized before the unit's
  initialization section and finalized after its finalization section, in the order they are declared. }

interface

uses
  UnnamedManagedGlobalsLog;

var
  UA, UB: TR;
  UH: THolder;

procedure UseUC;

implementation

var
  UC: TR;
  UArr: TArr;
  UD: TR;

procedure UseUC;
begin
  UC.V := UC.V + 3;
end;

initialization
  Note('init Unit');

finalization
  Note('fin Unit');
end.
