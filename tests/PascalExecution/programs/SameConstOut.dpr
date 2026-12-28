program SameConstOut;

{ One variable given as an out argument and as another argument, as dcc64 37.0 passes them (TO-DO-PAS "Native Pascal:
  The Same Variable as const and out, Noted"): the caller clears the out argument before it reads the others, so the
  routine's const or value parameter reads nil, and the object the variable held is released first. Delphi's
  Supports(X, IFoo, X) returns False and leaves X nil, whatever X held; Supports(I, IFoo, Z) with a variable of its own
  for the out argument returns True. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{6F1C2A3B-1111-4222-8333-944455556666}']
    function N: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
  end;

constructor TFoo.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
end;

destructor TFoo.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TFoo.N: Integer;
begin
  Result := FN;
end;

function Sup(const Instance: IInterface; const IID: TGUID; out Intf): Boolean;
begin
  WriteLn('Sup: Instance assigned ', Instance <> nil);
  Result := (Instance <> nil) and (Instance.QueryInterface(IID, Intf) = 0);
end;

procedure Typed(const A: IFoo; out B: IFoo);
begin
  WriteLn('Typed: A assigned ', A <> nil);
  B := TFoo.Create(30);
end;

procedure ByValue(A: IFoo; out B: IFoo);
begin
  WriteLn('ByValue: A assigned ', A <> nil);
  B := TFoo.Create(40);
end;

procedure Run;
var
  X, Y, Z: IFoo;
  I: IInterface;
begin
  X := TFoo.Create(1);
  WriteLn('Supports same: ', Supports(X, IFoo, X));
  WriteLn('X assigned ', X <> nil);
  X := TFoo.Create(2);
  WriteLn('Sup same: ', Sup(X, IFoo, X));
  WriteLn('X assigned ', X <> nil);
  X := TFoo.Create(3);
  Typed(X, X);
  WriteLn('X ', X.N);
  X := TFoo.Create(4);
  ByValue(X, X);
  WriteLn('X ', X.N);
  X := TFoo.Create(5);
  Y := X;
  WriteLn('Supports same, held elsewhere: ', Supports(X, IFoo, X));
  WriteLn('X assigned ', X <> nil);
  X := nil;
  Y := nil;
  I := TFoo.Create(6);
  WriteLn('Supports other: ', Supports(I, IFoo, Z));
  WriteLn('Z ', Z.N);
  I := nil;
  Z := nil;
  WriteLn('end');
end;

begin
  Run;
end.

(* Output:
Supports same: destroy 1
FALSE
X assigned FALSE
Sup same: destroy 2
Sup: Instance assigned FALSE
FALSE
X assigned FALSE
destroy 3
Typed: A assigned FALSE
X 30
destroy 30
destroy 4
ByValue: A assigned FALSE
X 40
destroy 40
Supports same, held elsewhere: FALSE
X assigned FALSE
destroy 5
Supports other: TRUE
Z 6
destroy 6
end
*)
