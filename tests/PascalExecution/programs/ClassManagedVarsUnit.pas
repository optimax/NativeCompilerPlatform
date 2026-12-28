unit ClassManagedVarsUnit;
{ The unit of programs\ClassManagedVars: a custom managed record that writes what its operators do, globals of it around two
  classes with class variables of it, one of them with a class constructor and a class destructor, a class variable of an
  interface, and the unit's sections, so that the unit's class steps run before its globals and its initialization section
  and after its finalization section, as dcc64 37.0 runs them, built from its source or as a .nlib. Written for these
  checks. }

interface

type
  TR = record
    N: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;

var
  Before: TR;

type
  TUnitMade = class
    Own: TR;
    class var U1: TR;
    class var U2: TR;
    class constructor Make;
    class destructor Unmake;
  end;
  TUnitPlain = class
    class var Held: IInterface;
    class var UP: TR;
  end;

var
  After: TR;
  Counter: Integer;

implementation

class operator TR.Initialize(out R: TR);
begin
  Inc(Counter);
  R.N := Counter;
  WriteLn('Init ', R.N);
end;

class operator TR.Finalize(var R: TR);
begin
  WriteLn('Fin ', R.N);
end;

class constructor TUnitMade.Make;
begin
  WriteLn('TUnitMade.Make ', U1.N, ' ', U2.N);
end;

class destructor TUnitMade.Unmake;
begin
  WriteLn('TUnitMade.Unmake ', U1.N, ' ', U2.N);
end;

initialization
  WriteLn('unit initialization ', Before.N, ' ', After.N, ' ', TUnitMade.U1.N, ' ', TUnitMade.U2.N, ' ', TUnitPlain.UP.N);
finalization
  WriteLn('unit finalization');
end.
