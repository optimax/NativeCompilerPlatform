program ReferenceFromObject;

{ An object of a class that lists a reference to type given to the type (TO-DO-PAS "Native Pascal: A Class Implementing
  a Reference-to Type Given to It"), as dcc64 37.0 takes it: R := O, R := TRI(O), a descendant's object, a function's
  result of the type, a value parameter and a const one; calling the reference calls the class's Invoke, an ancestor's
  or the method a resolution clause names, with its arguments and result. The reference holds the object, one count of
  it, until it lets go, which the object's own _AddRef and _Release show; a const parameter holds none. Copies of the
  reference and an interface cast of it keep the object until the last of them lets go, which the object shows when it is
  freed; one object given to two reference types is counted once by each. A nil object gives a nil reference. Of
  overloads of the type and another type the class gives, the other one takes the object. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRP = reference to procedure(N: Integer);
  TRS = reference to function(const S: string; var N: Integer): string;
  IFoo = interface
    ['{4C8E2A71-9B3D-4F05-A6E2-1D7B8C9F0A34}']
    function Get: Integer;
  end;

  TLogged = class(TObject, IInterface, TRI, IFoo)
    FName: string;
    FCount: Integer;
    FValue: Integer;
    constructor Create(const AName: string; AValue: Integer);
    destructor Destroy; override;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Invoke: Integer;
    function Get: Integer;
  end;

  TLoggedChild = class(TLogged)
  end;

  TFreed = class(TInterfacedObject, TRI, IFoo)
    FName: string;
    FValue: Integer;
    constructor Create(const AName: string; AValue: Integer);
    destructor Destroy; override;
    function Invoke: Integer;
    function Get: Integer;
  end;

  TCounted = class(TInterfacedObject, TRI, TRS)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Invoke: Integer; overload;
    function Invoke(const S: string; var N: Integer): string; overload;
  end;

  TRun = class(TInterfacedObject, TRP)
    procedure TRP.Invoke = Run;
    procedure Run(N: Integer);
    destructor Destroy; override;
  end;

  TBase = class(TInterfacedObject)
    function Invoke: Integer;
    destructor Destroy; override;
  end;

  TInherited = class(TBase, TRI)
  end;

  TBoth = class(TInterfacedObject, TRI, IFoo)
    function Invoke: Integer;
    function Get: Integer;
  end;

constructor TLogged.Create(const AName: string; AValue: Integer);
begin
  inherited Create;
  FName := AName;
  FValue := AValue;
end;

destructor TLogged.Destroy;
begin
  WriteLn('  ', FName, ' freed');
  inherited;
end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TLogged._AddRef: Integer;
begin
  Inc(FCount);
  WriteLn('  ', FName, ' addref ', FCount);
  Result := FCount;
end;

function TLogged._Release: Integer;
begin
  Dec(FCount);
  WriteLn('  ', FName, ' release ', FCount);
  Result := FCount;
  if FCount = 0 then
    Destroy;
end;

function TLogged.Invoke: Integer;
begin
  Result := FValue;
end;

function TLogged.Get: Integer;
begin
  Result := 9;
end;

constructor TFreed.Create(const AName: string; AValue: Integer);
begin
  inherited Create;
  FName := AName;
  FValue := AValue;
end;

destructor TFreed.Destroy;
begin
  WriteLn('  ', FName, ' freed');
  inherited;
end;

function TFreed.Invoke: Integer;
begin
  Result := FValue;
end;

function TFreed.Get: Integer;
begin
  Result := 9;
end;

constructor TCounted.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TCounted.Destroy;
begin
  WriteLn('  ', FName, ' freed');
  inherited;
end;

function TCounted.Invoke: Integer;
begin
  Result := 11;
end;

function TCounted.Invoke(const S: string; var N: Integer): string;
begin
  Inc(N);
  Result := S + '!';
end;

procedure TRun.Run(N: Integer);
begin
  WriteLn('Run ', N);
end;

destructor TRun.Destroy;
begin
  WriteLn('  TRun freed');
  inherited;
end;

function TBase.Invoke: Integer;
begin
  Result := 12;
end;

destructor TBase.Destroy;
begin
  WriteLn('  ', ClassName, ' freed');
  inherited;
end;

function TBoth.Invoke: Integer;
begin
  Result := 1;
end;

function TBoth.Get: Integer;
begin
  Result := 2;
end;

procedure Take(const R: TRI);
begin
  WriteLn('Take ', R());
end;

procedure TakeValue(R: TRI);
begin
  WriteLn('TakeValue ', R());
end;

function Make(N: Integer): TRI;
begin
  Result := TLogged.Create('m', N);
end;

procedure A(const R: TRI); overload;
begin
  WriteLn('A TRI ', R());
end;

procedure A(const O: TObject); overload;
begin
  WriteLn('A TObject');
end;

procedure B(const R: TRI); overload;
begin
  WriteLn('B TRI ', R());
end;

procedure B(const I: IInterface); overload;
begin
  WriteLn('B IInterface');
end;

procedure C(const R: TRI); overload;
begin
  WriteLn('C TRI ', R());
end;

procedure C(const P: Pointer); overload;
begin
  WriteLn('C Pointer');
end;

procedure D(const R: TRI); overload;
begin
  WriteLn('D TRI ', R());
end;

procedure D(const F: IFoo); overload;
begin
  WriteLn('D IFoo');
end;

procedure Counted;
var
  O: TLogged;
  C: TLoggedChild;
  R: TRI;
begin
  O := TLogged.Create('a', 3);
  WriteLn('R := O');
  R := O;
  WriteLn('call ', R());
  WriteLn('R := nil');
  R := nil;
  O := TLogged.Create('c', 5);
  WriteLn('Take(O)');
  Take(O);
  WriteLn('TakeValue(O)');
  TakeValue(O);
  O := TLogged.Create('e', 8);
  WriteLn('R := TRI(O)');
  R := TRI(O);
  WriteLn('call ', R());
  WriteLn('R := nil');
  R := nil;
  C := TLoggedChild.Create('d', 7);
  WriteLn('R := C');
  R := C;
  WriteLn('call ', R());
  WriteLn('R := nil');
  R := nil;
  WriteLn('R := Make');
  R := Make(6);
  WriteLn('call ', R());
  WriteLn('R := nil');
  R := nil;
  WriteLn('counted end');
end;

procedure Held;
var
  R, R2: TRI;
  PR: PRI;
  F: IFoo;
  I: IInterface;
begin
  WriteLn('R := f');
  R := TFreed.Create('f', 3);
  WriteLn('R2 := R');
  R2 := R;
  WriteLn('R := nil');
  R := nil;
  WriteLn('call ', R2());
  WriteLn('R2 := nil');
  R2 := nil;
  WriteLn('R := g');
  R := TFreed.Create('g', 4);
  PR := @R;
  WriteLn('F := IFoo(PR^)');
  F := IFoo(PR^);
  WriteLn('F.Get ', F.Get);
  WriteLn('I := PR^');
  I := PR^;
  WriteLn('R := nil');
  R := nil;
  WriteLn('TRI(I) ', TRI(I)());
  WriteLn('I := nil');
  I := nil;
  WriteLn('F := nil');
  F := nil;
  WriteLn('held end');
end;

procedure Others;
var
  T: TCounted;
  O: TLogged;
  Bo: TBoth;
  Keep: IInterface;
  R: TRI;
  P: TRP;
  S: TRS;
  N: Integer;
begin
  WriteLn('P := TRun');
  P := TRun.Create();
  P(8);
  WriteLn('P := nil');
  P := nil;
  WriteLn('R := TInherited');
  R := TInherited.Create();
  WriteLn('call ', R());
  WriteLn('R := nil');
  R := nil;
  T := TCounted.Create('t');
  WriteLn('R := T');
  R := T;
  WriteLn('count ', T.RefCount, ' call ', R());
  S := T;
  WriteLn('count ', T.RefCount);
  N := 1;
  WriteLn('S ', S('x', N), ' ', N);
  WriteLn('R := nil');
  R := nil;
  WriteLn('count ', T.RefCount);
  WriteLn('S := nil');
  S := nil;
  O := nil;
  WriteLn('R := nil object');
  R := O;
  WriteLn('nil ', not Assigned(R));
  Bo := TBoth.Create;
  Keep := Bo;
  A(Bo);
  B(Bo);
  C(Bo);
  D(Bo);
  WriteLn('others end');
end;

begin
  Counted;
  Held;
  Others;
  WriteLn('done');
end.

(* Output:
R := O
  a addref 1
call 3
R := nil
  a release 0
  a freed
Take(O)
Take 5
TakeValue(O)
  c addref 1
TakeValue 5
  c release 0
  c freed
R := TRI(O)
  e addref 1
call 8
R := nil
  e release 0
  e freed
R := C
  d addref 1
call 7
R := nil
  d release 0
  d freed
R := Make
  m addref 1
call 6
R := nil
  m release 0
  m freed
counted end
R := f
R2 := R
R := nil
call 3
R2 := nil
  f freed
R := g
F := IFoo(PR^)
F.Get 4
I := PR^
R := nil
TRI(I) 4
I := nil
F := nil
  g freed
held end
P := TRun
Run 8
P := nil
  TRun freed
R := TInherited
call 12
R := nil
  TInherited freed
R := T
count 1 call 11
count 2
S x! 2
R := nil
count 1
S := nil
  t freed
R := nil object
nil TRUE
A TObject
B IInterface
C Pointer
D IFoo
others end
done
*)
