program SizeOfProceduralCalls;
{ SizeOf of a procedural value or a routine's name, which dcc64 37.0 reads as its call (TO-DO-PAS "Native Pascal: SizeOf
  of a Procedural Variable Read as a Call, as dcc64"): E2035 where the call needs arguments, of a variable, a parameter, a
  field and a method pointer of parameters, of a reference to a routine named bare, of a routine's name, its own in its
  body too; none for a reference named through a value, nor for default parameters; E2250 for overloads none of which is
  called without arguments, E2251 for two that are, E2076 for an instance method named through its type. A class var and
  a class property named through their type, and a default array property's value, are not called, there nor elsewhere:
  E2010 assigned, E2008 beside an operator, E2014 as a statement. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TFuncX = function(X: Integer): Byte;
  TProcX = procedure(X: Integer);
  TMethX = procedure(X: Integer) of object;
  TRefX = reference to function(X: Integer): Word;
  TFuncD = function(X: Integer = 1): Byte;
  TFuncW = function: Word;
  TProc0 = procedure;

  THolder = class
  private
    FW: TFuncW;
    class var FCP: TProc0;
    function GetItem(I: Integer): TFuncW;
  public
    FX: TFuncX;
    RX: TRefX;
    class var CW: TFuncW;
    class var CP: TProc0;
    property Items[I: Integer]: TFuncW read GetItem; default;
    class property CPP: TProc0 read FCP;
    function M(X: Integer): Byte;
    procedure Q(X: Integer);
    function Two: Word;
    procedure Nothing;
    function Own(X: Integer): Byte;
  end;

  TRec = record
    FX: TFuncX;
    RX: TRefX;
    class var CP: TProc0;
  end;

function THolder.GetItem(I: Integer): TFuncW; begin Result := FW; end;
function THolder.M(X: Integer): Byte; begin Result := X; end;
procedure THolder.Q(X: Integer); begin end;
function THolder.Two: Word; begin Result := 2; end;
procedure THolder.Nothing; begin end;

function THolder.Own(X: Integer): Byte;
begin
  Result := SizeOf(Own);
end;

function FX(X: Integer): Byte; begin Result := X; end;
procedure PX(X: Integer); begin end;
function Ov(X: Integer): Byte; overload; begin Result := X; end;
function Ov(X, Y: Integer): Word; overload; begin Result := X + Y; end;
function G: Byte; overload; begin Result := 1; end;
function G(N: Integer = 1): Word; overload; begin Result := N; end;
function Lone(N: Integer): Byte; overload; begin Result := N; end;

function Recurse(X: Integer): Byte;
begin
  Result := SizeOf(Recurse);
end;

var
  VFX: TFuncX;
  VPX: TProcX;
  VMX: TMethX;
  VRX: TRefX;
  VFD: TFuncD;
  H: THolder;
  R: TRec;
  I: Integer;
  W: Word;

begin
  H := THolder.Create;
  VFX := FX;
  VPX := PX;
  VMX := H.Q;
  VRX := nil;
  VFD := nil;
  R.FX := FX;
  I := SizeOf(VFX);
  I := SizeOf(VPX);
  I := SizeOf(VMX);
  I := SizeOf(VRX);
  I := SizeOf(VFD);
  I := SizeOf(H.FX);
  I := SizeOf(H.RX);
  I := SizeOf(R.FX);
  I := SizeOf(R.RX);
  I := SizeOf(FX);
  I := SizeOf(PX);
  I := SizeOf(Ov);
  I := SizeOf(H.M);
  I := SizeOf(H.Q);
  I := SizeOf(VFX());
  I := SizeOf((VFX));
  I := SizeOf(G);
  I := SizeOf(Lone);
  I := SizeOf(THolder.Two);
  I := SizeOf(THolder.Nothing);
  W := THolder.CW;
  W := H[0];
  W := H.Items[0];
  WriteLn(THolder.CW + 1, ' ', H[0] + 1, ' ', H.Items[0] + 1);
  THolder.CP;
  TRec.CP;
  THolder.CPP;
  H.CP;
  H[0];
  WriteLn(I, W, Recurse(1), H.Own(1), VFX(1));
  VPX(1);
  VMX(1);
end.
