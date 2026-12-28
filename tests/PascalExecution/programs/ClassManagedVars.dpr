program ClassManagedVars;
{ Class variables of custom managed records begun and ended with their types' class steps, as dcc64 37.0 runs them (TO-DO-PAS
  "Native Pascal: A Managed Record's Class Variable Finalized, as dcc64"; Lowerer.ClassConstructors.cs' ClassStep): in each
  unit, before its globals and its initialization section, the types without a class constructor first, then those with
  one, each its class variables begun in their order before its class constructor, then the generic types' instances as
  the code names them; at the end, after the unit's finalization section and its globals, in the reverse order, each its
  class destructor, then its class variables ended from the last, an interface's released among them. A field after a class
  var in its section is a class variable too; an ancestor's class variables are begun for its descendant's object; a type
  that nothing uses begins nothing; a record's class variable and a generic class's instances' are begun so too. Init and
  Fin are the operators, with the record's serial number. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  ClassManagedVarsUnit;

type
  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TPlain = class
    class var P1: TR;
  end;
  TSection = class
    class var S1, S2: TR;
    S3: TR;
  public
    Own: TR;
    class var S4: TR;
  end;
  TMade = class
    class var M1: TR;
    class constructor Make;
    class destructor Unmake;
  end;
  TOnlyEnd = class
    class var Keep: IInterface;
    class var E1: TR;
    class destructor Unmake;
  end;
  TAncestor = class
    class var A1: TR;
  end;
  TDescendant = class(TAncestor)
  end;
  TNever = class
    class var N1: TR;
  end;
  TBox<T> = class
    class var B1: TR;
  end;
  TMadeBox<T> = class
    class var MB: TR;
    class constructor Make;
    class destructor Unmake;
  end;
  TRec = record
    X: Integer;
    class var Q1: TR;
  end;
  TLast = class
    class var L1: TR;
    class constructor Make;
  end;

constructor TNoisy.Create(const AName: string);
begin
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  WriteLn('TNoisy.Destroy ', Name);
  inherited;
end;

class constructor TMade.Make;
begin
  WriteLn('TMade.Make ', M1.N);
end;

class destructor TMade.Unmake;
begin
  WriteLn('TMade.Unmake ', M1.N);
end;

class destructor TOnlyEnd.Unmake;
begin
  WriteLn('TOnlyEnd.Unmake ', E1.N);
end;

class constructor TMadeBox<T>.Make;
begin
  WriteLn('TMadeBox.Make ', SizeOf(T), ' ', MB.N);
end;

class destructor TMadeBox<T>.Unmake;
begin
  WriteLn('TMadeBox.Unmake ', SizeOf(T), ' ', MB.N);
end;

class constructor TLast.Make;
begin
  WriteLn('TLast.Make ', L1.N);
end;

var
  G: TR;
  O: TObject;
begin
  WriteLn('-- begin ', G.N);
  WriteLn('P1=', TPlain.P1.N, ' S1=', TSection.S1.N, ' S2=', TSection.S2.N, ' S3=', TSection.S3.N, ' S4=', TSection.S4.N);
  WriteLn('M1=', TMade.M1.N, ' E1=', TOnlyEnd.E1.N, ' Q1=', TRec.Q1.N, ' L1=', TLast.L1.N);
  WriteLn('B8=', TBox<Int64>.B1.N, ' MB2=', TMadeBox<Word>.MB.N, ' B1=', TBox<Byte>.B1.N, ' MB1=', TMadeBox<Byte>.MB.N);
  O := TDescendant.Create;
  O.Free;
  TOnlyEnd.Keep := TNoisy.Create('kept');
  TUnitPlain.Held := TNoisy.Create('held');
  WriteLn('U1=', TUnitMade.U1.N, ' UP=', TUnitPlain.UP.N, ' Before=', Before.N, ' After=', After.N);
  WriteLn('-- end');
end.

(* Output:
Init 1
Init 2
Init 3
TUnitMade.Make 2 3
Init 4
Init 5
unit initialization 4 5 2 3 1
Init 6
Init 7
Init 8
Init 9
Init 10
Init 11
Init 12
Init 13
Init 14
TMade.Make 14
Init 15
TLast.Make 15
Init 16
Init 17
TMadeBox.Make 2 17
Init 18
Init 19
TMadeBox.Make 1 19
Init 20
-- begin 20
P1=6 S1=7 S2=8 S3=9 S4=10
M1=14 E1=11 Q1=13 L1=15
B8=16 MB2=17 B1=18 MB1=19
U1=2 UP=1 Before=4 After=5
-- end
Fin 20
TMadeBox.Unmake 1 19
Fin 19
Fin 18
TMadeBox.Unmake 2 17
Fin 17
Fin 16
Fin 15
TMade.Unmake 14
Fin 14
Fin 13
Fin 12
TOnlyEnd.Unmake 11
Fin 11
TNoisy.Destroy kept
Fin 10
Fin 9
Fin 8
Fin 7
Fin 6
unit finalization
Fin 4
Fin 5
TUnitMade.Unmake 2 3
Fin 3
Fin 2
Fin 1
TNoisy.Destroy held
*)

(* Libraries: ClassManagedVarsUnit *)
