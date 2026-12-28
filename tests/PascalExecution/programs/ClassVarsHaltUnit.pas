unit ClassVarsHaltUnit;
{ The unit of programs\ClassVarsHalt: three classes with class variables of a custom managed record, the second's class
  constructor halting, so that only the classes begun are ended, the halting one included, as dcc64 37.0 ends them.
  Written for these checks. }

interface

type
  TR = record
    N: Integer;
    class operator Initialize(out R: TR);
    class operator Finalize(var R: TR);
  end;
  TFirst = class
    class var A: TR;
  end;
  THalting = class
    class var B: TR;
    class constructor Make;
    class destructor Unmake;
  end;
  TNotBegun = class
    class var C: TR;
    class constructor Make;
    class destructor Unmake;
  end;

var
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

class constructor THalting.Make;
begin
  WriteLn('THalting.Make ', B.N);
  Halt(3);
end;

class destructor THalting.Unmake;
begin
  WriteLn('THalting.Unmake ', B.N);
end;

class constructor TNotBegun.Make;
begin
  WriteLn('TNotBegun.Make ', C.N);
end;

class destructor TNotBegun.Unmake;
begin
  WriteLn('TNotBegun.Unmake ', C.N);
end;

initialization
  WriteLn('not reached');
finalization
  WriteLn('not reached either');
end.
