program ConstructorValues;
{ A constructor called on an object as a value, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Constructor Called on an
  Object as a Value, as dcc64"): the object itself, after its AfterConstruction, of the type of what it is called on, so that
  D.Create of a TDerived D whose Create TBase declares is a TDerived; P := O.Create, WriteLn(O.Create.Tag), with O do
  P := Create, TBase(D).Create, a function's result's, a virtual constructor's through a base's variable; where the
  constructor raises, the variable keeps its value. And where AfterConstruction and BeforeDestruction both raise for a
  constructor called on an object, BeforeDestruction's exception goes on and Destroy still runs. Written for these checks;
  dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TBase = class
    Tag: Integer;
    constructor Create; overload;
    constructor Create(ATag: Integer); overload;
    constructor Make; virtual;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;
  TDerived = class(TBase)
    Extra: Integer;
    constructor Make; override;
  end;
  TFails = class
    constructor Create;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;

var
  Fail, FailAfter: Boolean;

constructor TBase.Create;
begin
  Inc(Tag);
  WriteLn('TBase.Create ', ClassName, ' ', Tag);
end;

constructor TBase.Create(ATag: Integer);
begin
  Tag := ATag;
  WriteLn('TBase.Create(', ATag, ') ', ClassName);
end;

constructor TBase.Make;
begin
  WriteLn('TBase.Make ', ClassName);
end;

procedure TBase.AfterConstruction;
begin
  WriteLn('AfterConstruction ', ClassName, ' ', Tag);
end;

procedure TBase.BeforeDestruction;
begin
  WriteLn('BeforeDestruction ', ClassName);
end;

destructor TBase.Destroy;
begin
  WriteLn('Destroy ', ClassName);
  inherited;
end;

constructor TDerived.Make;
begin
  Extra := 7;
  WriteLn('TDerived.Make ', ClassName);
end;

constructor TFails.Create;
begin
  WriteLn('TFails.Create');
  if Fail then raise Exception.Create('ctor');
end;

procedure TFails.AfterConstruction;
begin
  WriteLn('TFails.AfterConstruction');
  if FailAfter then raise Exception.Create('after');
end;

procedure TFails.BeforeDestruction;
begin
  WriteLn('TFails.BeforeDestruction');
  if FailAfter then raise Exception.Create('before');
end;

destructor TFails.Destroy;
begin
  WriteLn('TFails.Destroy');
  inherited;
end;

function Given(O: TBase): TBase;
begin
  WriteLn('Given');
  Result := O;
end;

var
  O, P: TBase;
  D, X: TDerived;
  F, G: TFails;
begin
  O := TBase.Create;
  WriteLn('-- P := O.Create');
  P := O.Create;
  WriteLn(P = O, ' ', P.Tag);
  WriteLn('-- WriteLn(O.Create.Tag)');
  WriteLn(O.Create.Tag);
  WriteLn('-- O.Create(5).Tag');
  WriteLn(O.Create(5).Tag);
  WriteLn('-- with O do P := Create');
  with O do P := Create;
  WriteLn(P.Tag);
  WriteLn('-- TBase(D).Create');
  D := TDerived.Create;
  P := TBase(D).Create;
  WriteLn(P.ClassName, ' ', P = D);
  WriteLn('-- X := D.Create');
  X := D.Create;
  WriteLn(X.ClassName, ' ', X.Extra, ' ', X = D);
  WriteLn('-- D.Create.Extra');
  WriteLn(D.Create.Extra);
  WriteLn('-- Given(O).Create.Tag');
  WriteLn(Given(O).Create.Tag);
  WriteLn('-- P := O.Make, virtual, O a TDerived');
  P := O;
  O := D;
  X := TDerived(O.Make);
  WriteLn(X.ClassName, ' ', X = D);
  WriteLn('-- X := D.Make');
  X := D.Make;
  WriteLn(X.Extra);
  WriteLn('-- G := F.Create, raising');
  F := TFails.Create;
  G := nil;
  Fail := True;
  try
    G := F.Create;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn(G = nil);
  Fail := False;
  WriteLn('-- F.Create, AfterConstruction and BeforeDestruction raising');
  F := TFails.Create;
  FailAfter := True;
  try
    G := F.Create;
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn(G = nil);
  FailAfter := False;
  P.Free;
  D.Free;
  WriteLn('-- end');
end.

(* Output:
TBase.Create TBase 1
AfterConstruction TBase 1
-- P := O.Create
TBase.Create TBase 2
AfterConstruction TBase 2
TRUE 2
-- WriteLn(O.Create.Tag)
TBase.Create TBase 3
AfterConstruction TBase 3
3
-- O.Create(5).Tag
TBase.Create(5) TBase
AfterConstruction TBase 5
5
-- with O do P := Create
TBase.Create TBase 6
AfterConstruction TBase 6
6
-- TBase(D).Create
TBase.Create TDerived 1
AfterConstruction TDerived 1
TBase.Create TDerived 2
AfterConstruction TDerived 2
TDerived TRUE
-- X := D.Create
TBase.Create TDerived 3
AfterConstruction TDerived 3
TDerived 0 TRUE
-- D.Create.Extra
TBase.Create TDerived 4
AfterConstruction TDerived 4
0
-- Given(O).Create.Tag
Given
TBase.Create TBase 7
AfterConstruction TBase 7
7
-- P := O.Make, virtual, O a TDerived
TDerived.Make TDerived
AfterConstruction TDerived 4
TDerived TRUE
-- X := D.Make
TDerived.Make TDerived
AfterConstruction TDerived 4
7
-- G := F.Create, raising
TFails.Create
TFails.AfterConstruction
TFails.Create
TFails.Destroy
caught ctor
TRUE
-- F.Create, AfterConstruction and BeforeDestruction raising
TFails.Create
TFails.AfterConstruction
TFails.Create
TFails.AfterConstruction
TFails.BeforeDestruction
TFails.Destroy
caught before
TRUE
BeforeDestruction TBase
Destroy TBase
BeforeDestruction TDerived
Destroy TDerived
-- end
*)
