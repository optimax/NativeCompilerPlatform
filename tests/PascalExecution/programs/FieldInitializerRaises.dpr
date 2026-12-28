program FieldInitializerRaises;
{ A field's value initializer (a custom managed record's Initialize) that raises while its object is made, as dcc64 37.0
  leaves the object (TO-DO-PAS "Native Pascal: A Field's Value Initializer That Raises While Its Object Is Made, as dcc64";
  the object model draft, section 4.4, "Fields"): the fields of the class whose field raised that come before it are ended,
  from the last, a record's with Finalize alone too, a record's holding one and a static array's of them; the fields of its
  ancestors stay begun; no constructor, AfterConstruction, BeforeDestruction or destructor runs, the variable is not assigned,
  and the exception reaches the caller; through a class reference too, and for a TInterfacedObject. The object itself is
  not freed, by dcc64 37.0 as by npas, which a program here does not see. Init and Fin are the operators, with the record's
  serial number. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Serial: Integer;

type
  TA = record
    X: Integer;
    class operator Initialize(out D: TA);
    class operator Finalize(var D: TA);
  end;

  TB = record
    Y: Integer;
    class operator Initialize(out D: TB);
    class operator Finalize(var D: TB);
  end;

  TF = record
    W: Integer;
    class operator Finalize(var D: TF);
  end;

  TN = record
    K: Integer;
    A: TA;
  end;

  TS = record
    A: TA;
    B: TB;
    class operator Initialize(out D: TS);
    class operator Finalize(var D: TS);
  end;

class operator TA.Initialize(out D: TA);
begin
  Inc(Serial);
  D.X := Serial;
  WriteLn('Init ', D.X);
end;

class operator TA.Finalize(var D: TA);
begin
  WriteLn('Fin ', D.X);
end;

class operator TB.Initialize(out D: TB);
begin
  WriteLn('TB.Initialize raises');
  raise Exception.Create('boom');
end;

class operator TB.Finalize(var D: TB);
begin
  WriteLn('TB.Finalize');
end;

class operator TF.Finalize(var D: TF);
begin
  WriteLn('TF.Finalize ', D.W);
end;

class operator TS.Initialize(out D: TS);
begin
  WriteLn('TS.Initialize');
end;

class operator TS.Finalize(var D: TS);
begin
  WriteLn('TS.Finalize');
end;

type
  TPlain = class
    A: TA;
    S: string;
    B: TB;
    C: TA;
    constructor Create;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
  end;

  TDestroyed = class
    A: TA;
    B: TB;
    constructor Create;
    destructor Destroy; override;
    procedure BeforeDestruction; override;
  end;

  TTwo = class
    A1: TA;
    A2: TA;
    B: TB;
    D: TA;
  end;

  TFinalizeOnly = class
    F: TF;
    B: TB;
  end;

  TNested = class
    N: TN;
    B: TB;
  end;

  TArray2 = class
    Arr: array[0..1] of TA;
    B: TB;
  end;

  TOwnOperators = class
    A: TA;
    S: TS;
  end;

  TOne = class
    A: TA;
  end;

  TMid = class(TOne)
    C: TA;
  end;

  TThree = class(TMid)
    F: TF;
    B: TB;
    D: TA;
    constructor Create;
    destructor Destroy; override;
  end;

  TVBase = class
    A: TA;
    constructor Create; virtual;
    destructor Destroy; override;
  end;
  TVBaseClass = class of TVBase;

  TVDerived = class(TVBase)
    C: TA;
    B: TB;
    constructor Create; override;
  end;

  TCounted = class(TInterfacedObject)
    A: TA;
    B: TB;
  end;

constructor TPlain.Create;
begin
  WriteLn('TPlain.Create');
end;

procedure TPlain.AfterConstruction;
begin
  WriteLn('TPlain.AfterConstruction');
end;

procedure TPlain.BeforeDestruction;
begin
  WriteLn('TPlain.BeforeDestruction');
end;

constructor TDestroyed.Create;
begin
  WriteLn('TDestroyed.Create');
end;

destructor TDestroyed.Destroy;
begin
  WriteLn('TDestroyed.Destroy');
  inherited;
end;

procedure TDestroyed.BeforeDestruction;
begin
  WriteLn('TDestroyed.BeforeDestruction');
end;

constructor TThree.Create;
begin
  WriteLn('TThree.Create');
end;

destructor TThree.Destroy;
begin
  WriteLn('TThree.Destroy');
  inherited;
end;

constructor TVBase.Create;
begin
  WriteLn('TVBase.Create');
end;

destructor TVBase.Destroy;
begin
  WriteLn('TVBase.Destroy');
  inherited;
end;

constructor TVDerived.Create;
begin
  WriteLn('TVDerived.Create');
  inherited;
end;

procedure Make(const Name: string; K: Integer);
var
  O: TObject;
  R: TVBaseClass;
  I: IInterface;
begin
  WriteLn('-- ', Name);
  O := nil;
  I := nil;
  try
    case K of
      0: O := TPlain.Create;
      1: O := TDestroyed.Create;
      2: O := TTwo.Create;
      3: O := TFinalizeOnly.Create;
      4: O := TNested.Create;
      5: O := TArray2.Create;
      6: O := TOwnOperators.Create;
      7: O := TThree.Create;
      8:
        begin
          R := TVDerived;
          O := R.Create;
        end;
      9: I := TCounted.Create;
    end;
    WriteLn('made');
  except
    on E: Exception do
      WriteLn('caught ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('assigned ', (O <> nil) or (I <> nil));
end;

begin
  Make('TPlain', 0);
  Make('TDestroyed', 1);
  Make('TTwo', 2);
  Make('TFinalizeOnly', 3);
  Make('TNested', 4);
  Make('TArray2', 5);
  Make('TOwnOperators', 6);
  Make('TThree', 7);
  Make('TVDerived through a class reference', 8);
  Make('TCounted', 9);
  WriteLn('-- end');
end.

(* Output:
-- TPlain
Init 1
TB.Initialize raises
Fin 1
caught Exception: boom
assigned FALSE
-- TDestroyed
Init 2
TB.Initialize raises
Fin 2
caught Exception: boom
assigned FALSE
-- TTwo
Init 3
Init 4
TB.Initialize raises
Fin 4
Fin 3
caught Exception: boom
assigned FALSE
-- TFinalizeOnly
TB.Initialize raises
TF.Finalize 0
caught Exception: boom
assigned FALSE
-- TNested
Init 5
TB.Initialize raises
Fin 5
caught Exception: boom
assigned FALSE
-- TArray2
Init 6
Init 7
TB.Initialize raises
Fin 6
Fin 7
caught Exception: boom
assigned FALSE
-- TOwnOperators
Init 8
Init 9
TB.Initialize raises
Fin 8
caught Exception: boom
assigned FALSE
-- TThree
Init 10
Init 11
TB.Initialize raises
TF.Finalize 0
caught Exception: boom
assigned FALSE
-- TVDerived through a class reference
Init 12
Init 13
TB.Initialize raises
Fin 13
caught Exception: boom
assigned FALSE
-- TCounted
Init 14
TB.Initialize raises
Fin 14
caught Exception: boom
assigned FALSE
-- end
*)
