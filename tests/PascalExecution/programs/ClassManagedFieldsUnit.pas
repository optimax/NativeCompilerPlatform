unit ClassManagedFieldsUnit;
{ The unit of programs\ClassManagedFields: a custom managed record that writes what its operators do, and a class with
  fields of it, which the program derives from, so that a class of a unit built as a .nlib begins its fields as its unit's
  code does. Written for these checks. }

interface

type
  TR = record
    N: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;

  TUnitBase = class
    First: TR;
    Plain: Integer;
    Pair: array[0..1] of TR;
    constructor Create;
  end;

var
  Counter: Integer;
  Quiet: Boolean;
  Finals: Integer;

implementation

class operator TR.Initialize(out R: TR);
begin
  Inc(Counter);
  R.N := Counter;
  if not Quiet then WriteLn('Init ', R.N);
end;

class operator TR.Finalize(var R: TR);
begin
  Inc(Finals);
  if not Quiet then WriteLn('Fin ', R.N);
end;

constructor TUnitBase.Create;
begin
  WriteLn('TUnitBase.Create ', First.N, ' ', Pair[0].N, ' ', Pair[1].N);
end;

end.
