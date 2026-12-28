program ClassManagedFields;
{ A class's fields of custom managed records begun when its object is made, before its constructor runs, as dcc64 37.0
  begins them (TO-DO-PAS "Native Pascal: A Class's Managed Record Fields Initialized When Its Object Is Made, as dcc64"),
  by the platform when New and NewThrough make the object (TO-DO-PAS "Platform: A Class's Managed Fields Initialized by the
  Platform When Its Object Is Made"): a record's, a static array's of them, one of more than 4096, a record's
  holding one, the ancestors' first, each class's in their declaration order; an object made through a class reference,
  by a virtual constructor and by one that is not, of a generic class, of a TInterfacedObject, of a class of a unit given as
  a .nlib, and one whose constructor raises; a constructor called on an object begins nothing; Free ends them, each class's
  fields from the last, the class's before its ancestors'. Init and Fin are the operators, with the record's serial
  number. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, ClassManagedFieldsUnit;

type
  TOnlyAssign = record
    N: Integer;
    class operator Assign(var L: TOnlyAssign; const [Ref] R: TOnlyAssign);
  end;
  TOuter = record
    S: string;
    Inner: TR;
    K: Integer;
  end;

  TBase = class
    A: TR;
    X: Integer;
    constructor Create;
    destructor Destroy; override;
  end;
  TDerived = class(TBase)
    B: TR;
    C: array[0..1] of TR;
    O: TOuter;
    constructor Create;
  end;
  TPlain = class(TDerived)
  end;
  TBaseClass = class of TBase;

  TA = class
    A: TR;
    constructor Create; virtual;
  end;
  TB = class(TA)
    Plain: Integer;
    Q: TOnlyAssign;
  end;
  TC = class(TB)
    C: TR;
    constructor Create; override;
  end;
  TAClass = class of TA;

  TBox<T> = class
    Item: T;
    Other: T;
  end;
  TCounted = class(TInterfacedObject, IInterface)
    R: TR;
  end;
  TRaises = class
    R1: TR;
    R2: TR;
    constructor Create;
    destructor Destroy; override;
  end;
  TBig = class
    Many: array[1..5000] of TR;
  end;
  TUnitDerived = class(TUnitBase)
    Last: TR;
  end;

class operator TOnlyAssign.Assign(var L: TOnlyAssign; const [Ref] R: TOnlyAssign);
begin
  WriteLn('Assign');
  L.N := R.N;
end;

constructor TBase.Create;
begin
  WriteLn('TBase.Create A=', A.N);
end;

destructor TBase.Destroy;
begin
  WriteLn('TBase.Destroy');
  inherited;
end;

constructor TDerived.Create;
begin
  WriteLn('TDerived.Create B=', B.N, ' C0=', C[0].N, ' C1=', C[1].N, ' O=', O.Inner.N);
  inherited Create;
  WriteLn('after inherited');
end;

constructor TA.Create;
begin
  WriteLn('TA.Create ', A.N);
end;

constructor TC.Create;
begin
  WriteLn('TC.Create ', C.N);
  inherited;
end;

constructor TRaises.Create;
begin
  WriteLn('TRaises.Create ', R1.N, ' ', R2.N);
  raise Exception.Create('boom');
end;

destructor TRaises.Destroy;
begin
  WriteLn('TRaises.Destroy');
  inherited;
end;

var
  T: TBase;
  D: TDerived;
  K: TBaseClass;
  KA: TAClass;
  O: TA;
  Box: TBox<TR>;
  I: IInterface;
  Big: TBig;
  U: TUnitBase;
begin
  WriteLn('-- TBase');
  T := TBase.Create;
  T.Free;
  WriteLn('-- TDerived');
  D := TDerived.Create;
  WriteLn('-- Create on the object');
  D.Create;
  WriteLn('-- Free');
  D.Free;
  WriteLn('-- TPlain through TBaseClass');
  K := TPlain;
  T := K.Create;
  T.Free;
  WriteLn('-- TC through TAClass');
  KA := TC;
  O := KA.Create;
  O.Free;
  WriteLn('-- TB through TAClass');
  KA := TB;
  O := KA.Create;
  O.Free;
  WriteLn('-- TBox<TR>');
  Box := TBox<TR>.Create;
  WriteLn('made ', Box.Item.N, ' ', Box.Other.N);
  Box.Free;
  WriteLn('-- TCounted');
  I := TCounted.Create;
  I := nil;
  WriteLn('-- TRaises');
  try
    TRaises.Create;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('-- TUnitDerived');
  U := TUnitDerived.Create;
  U.Free;
  WriteLn('-- TBig');
  Counter := 0;
  Quiet := True;
  Big := TBig.Create;
  WriteLn('counter ', Counter, ' first ', Big.Many[1].N, ' last ', Big.Many[5000].N);
  Finals := 0;
  Big.Free;
  Quiet := False;
  WriteLn('finals ', Finals);
  WriteLn('-- end');
end.

(* Output:
-- TBase
Init 1
TBase.Create A=1
TBase.Destroy
Fin 1
-- TDerived
Init 2
Init 3
Init 4
Init 5
Init 6
TDerived.Create B=3 C0=4 C1=5 O=6
TBase.Create A=2
after inherited
-- Create on the object
TDerived.Create B=3 C0=4 C1=5 O=6
TBase.Create A=2
after inherited
-- Free
TBase.Destroy
Fin 6
Fin 4
Fin 5
Fin 3
Fin 2
-- TPlain through TBaseClass
Init 7
Init 8
Init 9
Init 10
Init 11
TBase.Create A=7
TBase.Destroy
Fin 11
Fin 9
Fin 10
Fin 8
Fin 7
-- TC through TAClass
Init 12
Init 13
TC.Create 13
TA.Create 12
Fin 13
Fin 12
-- TB through TAClass
Init 14
TA.Create 14
Fin 14
-- TBox<TR>
Init 15
Init 16
made 15 16
Fin 16
Fin 15
-- TCounted
Init 17
Fin 17
-- TRaises
Init 18
Init 19
TRaises.Create 18 19
TRaises.Destroy
Fin 19
Fin 18
caught boom
-- TUnitDerived
Init 20
Init 21
Init 22
Init 23
TUnitBase.Create 20 21 22
Fin 23
Fin 21
Fin 22
Fin 20
-- TBig
counter 5000 first 1 last 5000
finals 5000
-- end
*)

(* Libraries: ClassManagedFieldsUnit *)
