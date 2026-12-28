program FailedConstructors;
{ An object whose making fails destroyed as dcc64 37.0 destroys it (TO-DO-PAS "Native Pascal: A Failed Constructor's
  Object Destroyed Without BeforeDestruction, as dcc64"): where its constructor raises, through inherited Create too, made
  by a class or through a class reference, its Destroy alone runs, a TInterfacedObject's RefCount still 1 there; where its
  AfterConstruction raises, its BeforeDestruction, then its Destroy; where BeforeDestruction raises then, its exception goes
  on in the other's place and Destroy still runs. A TInterfacedObject whose AfterConstruction raises before its inherited
  one, and one freed while an interface holds it, raise EInvalidPointer from its BeforeDestruction, as dcc64's; Free then
  runs no Destroy. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TBoth = class
    Tag: Integer;
    constructor Create(Fail: Boolean);
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;
  TDerived = class(TBoth)
    constructor Create(Fail, FailAfter: Boolean);
  end;
  TBothClass = class of TBoth;
  TOnlyDestroy = class
    constructor Create;
    destructor Destroy; override;
  end;
  TOnlyBefore = class
    constructor Create;
    procedure BeforeDestruction; override;
  end;
  TBeforeRaises = class
    constructor Create;
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;
  TCounted = class(TInterfacedObject)
    constructor Create(Fail: Boolean);
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;
  TCountedAfter = class(TInterfacedObject)
    Early: Boolean;
    constructor Create(AEarly: Boolean);
    procedure AfterConstruction; override;
    procedure BeforeDestruction; override;
    destructor Destroy; override;
  end;

var
  FailAfter: Boolean;

constructor TBoth.Create(Fail: Boolean);
begin
  WriteLn('TBoth.Create');
  if Fail then raise Exception.Create('ctor');
end;

procedure TBoth.AfterConstruction;
begin
  WriteLn('TBoth.AfterConstruction');
  if FailAfter then raise Exception.Create('after');
end;

procedure TBoth.BeforeDestruction;
begin
  WriteLn('TBoth.BeforeDestruction');
end;

destructor TBoth.Destroy;
begin
  WriteLn('TBoth.Destroy');
  inherited;
end;

constructor TDerived.Create(Fail, FailAfter: Boolean);
begin
  WriteLn('TDerived.Create');
  inherited Create(Fail);
  WriteLn('TDerived.Create after inherited');
  if FailAfter then raise Exception.Create('derived');
end;

constructor TOnlyDestroy.Create;
begin
  WriteLn('TOnlyDestroy.Create');
  raise Exception.Create('only destroy');
end;

destructor TOnlyDestroy.Destroy;
begin
  WriteLn('TOnlyDestroy.Destroy');
  inherited;
end;

constructor TOnlyBefore.Create;
begin
  WriteLn('TOnlyBefore.Create');
  raise Exception.Create('only before');
end;

procedure TOnlyBefore.BeforeDestruction;
begin
  WriteLn('TOnlyBefore.BeforeDestruction');
end;

constructor TBeforeRaises.Create;
begin
  WriteLn('TBeforeRaises.Create');
end;

procedure TBeforeRaises.AfterConstruction;
begin
  WriteLn('TBeforeRaises.AfterConstruction');
  raise Exception.Create('after');
end;

procedure TBeforeRaises.BeforeDestruction;
begin
  WriteLn('TBeforeRaises.BeforeDestruction');
  raise Exception.Create('before');
end;

destructor TBeforeRaises.Destroy;
begin
  WriteLn('TBeforeRaises.Destroy');
  inherited;
end;

constructor TCounted.Create(Fail: Boolean);
begin
  WriteLn('TCounted.Create ', RefCount);
  if Fail then raise Exception.Create('counted');
end;

procedure TCounted.AfterConstruction;
begin
  WriteLn('TCounted.AfterConstruction ', RefCount);
  inherited;
  WriteLn('TCounted.AfterConstruction after inherited ', RefCount);
end;

procedure TCounted.BeforeDestruction;
begin
  WriteLn('TCounted.BeforeDestruction ', RefCount);
  inherited;
  WriteLn('TCounted.BeforeDestruction after inherited ', RefCount);
end;

destructor TCounted.Destroy;
begin
  WriteLn('TCounted.Destroy ', RefCount);
  inherited;
end;

constructor TCountedAfter.Create(AEarly: Boolean);
begin
  Early := AEarly;
  WriteLn('TCountedAfter.Create ', RefCount);
end;

procedure TCountedAfter.AfterConstruction;
begin
  WriteLn('TCountedAfter.AfterConstruction ', RefCount);
  if Early then raise Exception.Create('before inherited');
  inherited;
  WriteLn('TCountedAfter.AfterConstruction after inherited ', RefCount);
  raise Exception.Create('after inherited');
end;

procedure TCountedAfter.BeforeDestruction;
begin
  WriteLn('TCountedAfter.BeforeDestruction ', RefCount);
  inherited;
  WriteLn('TCountedAfter.BeforeDestruction after inherited ', RefCount);
end;

destructor TCountedAfter.Destroy;
begin
  WriteLn('TCountedAfter.Destroy ', RefCount);
  inherited;
end;

procedure Make(Kind: Integer);
var
  K: TBothClass;
  I: IInterface;
begin
  case Kind of
    1: TBoth.Create(True);
    2:
      begin
        FailAfter := True;
        try
          TBoth.Create(False);
        finally
          FailAfter := False;
        end;
      end;
    3: TDerived.Create(True, False);
    4: TDerived.Create(False, True);
    5:
      begin
        K := TDerived;
        K.Create(True);
      end;
    6: TOnlyDestroy.Create;
    7: TOnlyBefore.Create;
    8: TBeforeRaises.Create;
    9: TCounted.Create(True);
    10:
      begin
        I := TCounted.Create(False);
        I := nil;
      end;
    11: TCountedAfter.Create(True);
    12: TCountedAfter.Create(False);
  end;
end;

const
  Names: array[1..12] of string = ('a constructor raises', 'AfterConstruction raises', 'inherited Create raises',
    'a constructor raises after inherited Create', 'a constructor raises through a class reference',
    'only Destroy overridden', 'only BeforeDestruction overridden', 'AfterConstruction and BeforeDestruction raise',
    'a TInterfacedObject''s constructor raises', 'a TInterfacedObject made and released',
    'a TInterfacedObject''s AfterConstruction raises before its inherited one',
    'a TInterfacedObject''s AfterConstruction raises after its inherited one');

var
  Kind: Integer;
  C: TCounted;
  I: IInterface;
begin
  for Kind := 1 to 12 do
  begin
    WriteLn('-- ', Names[Kind]);
    try
      Make(Kind);
    except
      on E: Exception do WriteLn('caught ', E.ClassName, ' ', E.Message);
    end;
  end;
  WriteLn('-- a TInterfacedObject freed while an interface holds it');
  C := TCounted.Create(False);
  I := C;
  try
    C.Free;
  except
    on E: Exception do WriteLn('caught ', E.ClassName, ' ', E.Message);
  end;
  I := nil;
  WriteLn('-- end');
end.

(* Output:
-- a constructor raises
TBoth.Create
TBoth.Destroy
caught Exception ctor
-- AfterConstruction raises
TBoth.Create
TBoth.AfterConstruction
TBoth.BeforeDestruction
TBoth.Destroy
caught Exception after
-- inherited Create raises
TDerived.Create
TBoth.Create
TBoth.Destroy
caught Exception ctor
-- a constructor raises after inherited Create
TDerived.Create
TBoth.Create
TDerived.Create after inherited
TBoth.Destroy
caught Exception derived
-- a constructor raises through a class reference
TBoth.Create
TBoth.Destroy
caught Exception ctor
-- only Destroy overridden
TOnlyDestroy.Create
TOnlyDestroy.Destroy
caught Exception only destroy
-- only BeforeDestruction overridden
TOnlyBefore.Create
caught Exception only before
-- AfterConstruction and BeforeDestruction raise
TBeforeRaises.Create
TBeforeRaises.AfterConstruction
TBeforeRaises.BeforeDestruction
TBeforeRaises.Destroy
caught Exception before
-- a TInterfacedObject's constructor raises
TCounted.Create 1
TCounted.Destroy 1
caught Exception counted
-- a TInterfacedObject made and released
TCounted.Create 1
TCounted.AfterConstruction 1
TCounted.AfterConstruction after inherited 0
TCounted.BeforeDestruction 0
TCounted.BeforeDestruction after inherited 0
TCounted.Destroy 0
-- a TInterfacedObject's AfterConstruction raises before its inherited one
TCountedAfter.Create 1
TCountedAfter.AfterConstruction 1
TCountedAfter.BeforeDestruction 1
TCountedAfter.Destroy 1
caught EInvalidPointer Invalid pointer operation
-- a TInterfacedObject's AfterConstruction raises after its inherited one
TCountedAfter.Create 1
TCountedAfter.AfterConstruction 1
TCountedAfter.AfterConstruction after inherited 0
TCountedAfter.BeforeDestruction 0
TCountedAfter.BeforeDestruction after inherited 0
TCountedAfter.Destroy 0
caught Exception after inherited
-- a TInterfacedObject freed while an interface holds it
TCounted.Create 1
TCounted.AfterConstruction 1
TCounted.AfterConstruction after inherited 0
TCounted.BeforeDestruction 1
caught EInvalidPointer Invalid pointer operation
TCounted.BeforeDestruction 0
TCounted.BeforeDestruction after inherited 0
TCounted.Destroy 0
-- end
*)
