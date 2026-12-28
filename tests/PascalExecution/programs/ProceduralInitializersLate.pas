unit ProceduralInitializersLate;

{ ProceduralInitializersOrder's unit initialized after ProceduralInitializersEarly, whose initialization section calls
  this unit's procedural global and typed constant before this unit's own runs (TO-DO-PAS "Native Pascal: A Procedural
  Global or Typed Constant Initialized With a Routine"). }

interface

uses
  ProceduralInitializersEarly;

type
  TIntFn = function(X: Integer): Integer;

function Triple(X: Integer): Integer;

var
  LateFn: TIntFn = Triple;

const
  LateTable: array[0..1] of TIntFn = (Triple, nil);

implementation

function Triple(X: Integer): Integer;
begin
  Result := X * 3;
end;

initialization
  WriteLn('Late initialization: ', LateFn(5), ' ', Assigned(LateTable[1]));
end.
