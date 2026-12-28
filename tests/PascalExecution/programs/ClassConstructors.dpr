program ClassConstructors;
{ Class constructors and class destructors (TO-DO-PAS "Native Pascal: Class Constructors and Class Destructors"), as dcc64
  runs them: each unit's types' before its initialization section, those it declares in their order, then the instances
  of generic types its code names first; the program's before its block; the class destructors in the reverse order, each
  unit's after its finalization section, the program's first. Only the types the program uses: ClassConstructorsA's
  TUnused and ClassConstructorsB's TFirstChild never run theirs. The units' types' run in the program's build from their
  sources; a unit given as a .nlib runs all its types' (Lowerer.ClassConstructors.cs), so this program is not built against
  .nlib files of its units. }

{$APPTYPE CONSOLE}

uses
  ClassConstructorsB, ClassConstructorsA;

type
  TLocal = class
    class constructor Create;
    class destructor Destroy;
  end;

class constructor TLocal.Create;
begin
  WriteLn('TLocal''s class constructor');
end;

class destructor TLocal.Destroy;
begin
  WriteLn('TLocal''s class destructor');
end;

var
  O: TObject;
begin
  WriteLn('main: ', TFirst.Count, ' ', TCounter.Value, ' ', TSized<Integer>.Size, ' ', TSized<Byte>.Size);
  O := TLocal.Create;
  O.Free;
  O := TSecond.Create;
  O.Free;
  ShowWordSize;
  WriteLn('main ends');
end.

(* Output:
TFirst's class constructor
TSecond's class constructor
TCounter's class constructor
ClassConstructorsA initialized: 10 5
TSized's class constructor, Size 2
ClassConstructorsB initialized
TLocal's class constructor
TSized's class constructor, Size 4
TSized's class constructor, Size 1
main: 10 5 4 1
ShowWordSize 2
main ends
TSized's class destructor, Size 1
TSized's class destructor, Size 4
TLocal's class destructor
ClassConstructorsB finalized
TSized's class destructor, Size 2
ClassConstructorsA finalized
TCounter's class destructor
TSecond's class destructor
TFirst's class destructor, Count 10
*)
