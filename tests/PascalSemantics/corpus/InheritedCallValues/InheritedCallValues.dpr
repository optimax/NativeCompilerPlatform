program InheritedCallValues;

{$APPTYPE CONSOLE}

// inherited M of a method used as a value: its call, as dcc64 37.0 takes it, never the method's value (TO-DO-PAS "Native
// Pascal: inherited M of a Procedure as Its Call Without a Value"); a procedure's call given to a procedural type.

type
  TProc0 = procedure of object;
  TFunc0 = function: Integer of object;
  TProc1 = procedure(X: Integer) of object;

  TBase = class
    procedure M; virtual;
    function F: Integer; virtual;
    procedure M1(X: Integer); virtual;
    function GetHandler: TProc0; virtual;
    procedure M0;
    class procedure CM; virtual;
    constructor Create; virtual;
  end;

  TChild = class(TBase)
    procedure M; override;
    function F: Integer; override;
    procedure M1(X: Integer); override;
    function GetHandler: TProc0; override;
    class procedure CM; override;
    constructor Create; override;
  end;

procedure Take(P: TProc0); begin end;
procedure TakeF(P: TFunc0); begin end;
procedure TakeI(I: Integer); begin end;
procedure TakePtr(P: Pointer); begin end;
procedure Either(P: TProc0); overload; begin end;
procedure Either(I: Integer); overload; begin end;
procedure EitherF(P: TFunc0); overload; begin end;
procedure EitherF(I: Integer); overload; begin end;

procedure TBase.M; begin end;
function TBase.F: Integer; begin Result := 1; end;
procedure TBase.M1(X: Integer); begin end;
function TBase.GetHandler: TProc0; begin Result := nil; end;
procedure TBase.M0; begin end;
class procedure TBase.CM; begin end;
constructor TBase.Create; begin end;

procedure TChild.M;
var
  P: TProc0;
  Q: Pointer;
  FP: TFunc0;
  I: Integer;
  P1: TProc1;
  B: Boolean;
  O: TObject;
begin
  // A procedure's call, no value
  P := inherited M;
  Take(inherited M);
  P := (inherited M);
  P := inherited M0;
  P := inherited CM;
  I := inherited M;
  TakeI(inherited M);
  TakePtr(inherited M);
  Q := inherited M;
  Either(inherited M);
  if inherited M then;
  WriteLn(inherited M);
  B := inherited M = nil;
  B := Assigned(inherited M);
  P := TProc0(inherited M);
  // Its address: none
  Q := @inherited M;
  Q := @(inherited M);
  P := @inherited M;
  Q := @inherited F;
  FP := @inherited F;
  // A function's call, its result
  FP := inherited F;
  TakeF(inherited F);
  EitherF(inherited F);
  I := inherited F;
  P := inherited GetHandler;
  Take(inherited GetHandler);
  // Without its arguments
  P1 := inherited M1;
  Q := @inherited M1;
  // Calls, and a constructor's
  inherited M;
  inherited;
  (inherited M);
  (inherited F);
  O := inherited Create;
  // A procedure's call named
  P := M();
  Take(M());
  P := (M());
  Q := @M();
  // A method's value
  P := M;
  Take(M);
  Q := @M;
end;

function TChild.F: Integer;
begin
  Result := inherited F;
  Result := inherited F + 1;
end;

procedure TChild.M1(X: Integer);
begin
  inherited M1(X);
  inherited;
end;

function TChild.GetHandler: TProc0;
begin
  Result := inherited GetHandler;
  Result := inherited M;
end;

class procedure TChild.CM;
var
  P: TProc0;
begin
  P := inherited M0;
  inherited CM;
end;

constructor TChild.Create;
var
  O: TObject;
begin
  O := inherited Create;
end;

begin
end.
