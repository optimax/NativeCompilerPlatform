unit ProceduralInitializersUnit;

{ ProceduralInitializers' unit (TO-DO-PAS "Native Pascal: A Procedural Global or Typed Constant Initialized With a
  Routine"): its interface's global, typed constant, table of handlers and method pointer, each initialized with a
  routine or a class method of the unit, which its initialization section calls, and the program after it. }

interface

type
  TIntFn = function(X: Integer): Integer;
  TShow = procedure(const Text: string) of object;

  TReporter = class
    class procedure Report(const Text: string);
  end;

function Twice(X: Integer): Integer;
function Square(X: Integer): Integer;

var
  UnitFn: TIntFn = Twice;
  UnitSaw: Integer;

const
  UnitConst: TIntFn = Square;
  UnitTable: array[0..2] of TIntFn = (Twice, Square, nil);
  UnitShow: TShow = TReporter.Report;

implementation

class procedure TReporter.Report(const Text: string);
begin
  WriteLn(ClassName, ' reports ', Text);
end;

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function Square(X: Integer): Integer;
begin
  Result := X * X;
end;

initialization
  if Assigned(UnitFn) then UnitSaw := UnitFn(21) else UnitSaw := -1;
  WriteLn('unit initialization: ', UnitSaw, ' ', UnitConst(5), ' ', UnitTable[0](4), ' ', UnitTable[1](4), ' ', Assigned(UnitTable[2]));
  UnitShow('from the unit');
end.
