program InheritedObjectCallValues;

{$APPTYPE CONSOLE}

// inherited M in an old-style object type's method and a class helper's: its call, as dcc64 37.0 takes it, never the
// method's value (TO-DO-PAS "Native Pascal: inherited M of a Procedure as Its Call Without a Value").

type
  TProc0 = procedure of object;
  TFunc0 = function: Integer of object;
  TProc1 = procedure(X: Integer) of object;

  TObj = object
    N: Integer;
    procedure M; virtual;
    procedure S;
    function F: Integer; virtual;
    procedure M1(X: Integer);
    constructor Init;
  end;

  TDesc = object(TObj)
    procedure M; virtual;
    procedure S;
    function F: Integer; virtual;
    constructor Init;
  end;

  TCls = class
    procedure M;
  end;

  TClsHelper = class helper for TCls
    procedure H;
  end;

procedure Take(P: TProc0); begin end;
procedure TakeF(P: TFunc0); begin end;
procedure TakeI(I: Integer); begin end;

procedure TObj.M; begin end;
procedure TObj.S; begin end;
function TObj.F: Integer; begin Result := 2; end;
procedure TObj.M1(X: Integer); begin end;
constructor TObj.Init; begin end;

procedure TDesc.M;
var
  P: TProc0;
  Q: Pointer;
  FP: TFunc0;
  I: Integer;
  P1: TProc1;
  B: Boolean;
begin
  P := inherited M;
  Take(inherited M);
  P := (inherited M);
  Q := @inherited M;
  inherited M;
  inherited;
  (inherited M);
  P := inherited S;
  Q := @inherited S;
  FP := inherited F;
  TakeF(inherited F);
  Q := @inherited F;
  I := inherited F;
  I := inherited M;
  TakeI(inherited M);
  Q := inherited M;
  P1 := inherited M1;
  Q := @inherited M1;
  P := @inherited M;
  if inherited M then;
  B := inherited M = nil;
  P := M;
  P := S;
  P := TObj.M;
end;

procedure TDesc.S;
begin
  inherited S;
end;

function TDesc.F: Integer;
begin
  Result := inherited F + 1;
end;

constructor TDesc.Init;
var
  B: Boolean;
begin
  inherited Init;
  B := inherited Init;
end;

procedure TCls.M; begin end;

procedure TClsHelper.H;
var
  P: TProc0;
begin
  P := inherited M;
  inherited M;
end;

begin
end.
