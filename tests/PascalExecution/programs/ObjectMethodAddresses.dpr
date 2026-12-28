program ObjectMethodAddresses;

{ An old-style object type's method's address beside its method pointers' code, as dcc64 37.0 gives them (TO-DO-PAS
  "Native Pascal: @TObj.M Beside an Object's Method Pointer's Code"; the output is dcc64's): TMethod(MP).Code of O.M is
  @TObj.M, a virtual method's the address of the method the object's type has, an inherited one's the ancestor's; a method
  pointer made of a TMethod of @TObj.M and O's address is one with O.M, calls it, and lets an exception go to its caller;
  @TObj.M stays code native code calls with the object's address first, TMethod(MP).Code too; in a unit
  (ObjectMethodAddressesUnit) as in the program. }

{$APPTYPE CONSOLE}

uses
  ObjectMethodAddressesUnit;

type
  TFunc1 = function(A: Integer): Integer of object;
  TGrow = procedure(By: Integer) of object;
  TSelfProc = procedure(Self: Pointer);
  TSelfFunc = function(Self: Pointer; A: Integer): Integer;

  PBase = ^TBase;
  TBase = object
    X: Integer;
    constructor Init(AX: Integer);
    procedure Show;
    function Add(A: Integer): Integer;
    procedure V; virtual;
  end;

  TDer = object(TBase)
    procedure V; virtual;
  end;

  TPlain = object
    S: string;
    procedure Say;
  end;

constructor TBase.Init(AX: Integer);
begin
  X := AX;
end;

procedure TBase.Show;
begin
  Writeln('Show ', X);
end;

function TBase.Add(A: Integer): Integer;
begin
  Result := X + A;
end;

procedure TBase.V;
begin
  Writeln('TBase.V ', X);
end;

procedure TDer.V;
begin
  Writeln('TDer.V ', X);
end;

procedure TPlain.Say;
begin
  Writeln('Say ', S);
end;

var
  B: TBase;
  D: TDer;
  PB: PBase;
  L: TPlain;
  P, Q: TProc0;
  F, G: TFunc1;
  M: TMethod;
  C: Pointer;
  S: TShape;
  Sq: TSquare;
  Gr: TGrow;
begin
  B.Init(1);
  D.Init(2);
  P := B.Show;
  Writeln('code = @TBase.Show ', TMethod(P).Code = @TBase.Show);
  Writeln('data = @B ', TMethod(P).Data = @B);
  M.Code := @TBase.Show;
  M.Data := @B;
  Q := TProc0(M);
  Writeln('made = B.Show ', TMethod(Q).Code = TMethod(P).Code, ' ', TMethod(Q).Data = TMethod(P).Data);
  Writeln('@P = @Q ', @P = @Q);
  Q;
  B.X := 3;
  Q;
  F := B.Add;
  Writeln('add code ', TMethod(F).Code = @TBase.Add, ' ', F(10));
  M.Code := @TBase.Add;
  G := TFunc1(M);
  Writeln('add made ', G(20), ' ', TMethod(G).Code = TMethod(F).Code);
  P := D.V;
  Writeln('D.V code = @TDer.V ', TMethod(P).Code = @TDer.V, ' = @TBase.V ', TMethod(P).Code = @TBase.V);
  PB := @D;
  P := PB^.V;
  Writeln('PB^.V code = @TDer.V ', TMethod(P).Code = @TDer.V);
  P := B.V;
  Writeln('B.V code = @TBase.V ', TMethod(P).Code = @TBase.V);
  M.Code := @TDer.V;
  M.Data := @D;
  Q := TProc0(M);
  Q;
  P := PB^.V;
  Writeln('virtual made ', TMethod(Q).Code = TMethod(P).Code, ' ', TMethod(Q).Data = TMethod(P).Data);
  P := D.Show;
  Writeln('D.Show code = @TBase.Show ', TMethod(P).Code = @TBase.Show, ' = @TDer.Show ', TMethod(P).Code = @TDer.Show);
  L.S := 'hi';
  P := L.Say;
  C := @TPlain.Say;
  Writeln('say ', TMethod(P).Code = C, ' ', C = @TPlain.Say);
  TSelfProc(@TBase.Show)(@B);
  Writeln(TSelfFunc(@TBase.Add)(@B, 100));
  TSelfProc(@TPlain.Say)(@L);
  TSelfProc(TMethod(P).Code)(TMethod(P).Data);
  P := B.Show;
  TSelfProc(TMethod(P).Code)(@D);
  Writeln('@P = @TBase.Show ', @P = @TBase.Show);

  { In a unit. }
  S.Init(5);
  Sq.Init(6);
  P := S.Show;
  Writeln('unit code ', TMethod(P).Code = @TShape.Show, ' ', ShowCode(S) = @TShape.Show, ' ', ShowAddress = @TShape.Show,
    ' ', ShowCode(S) = TMethod(P).Code);
  Writeln('unit virtual ', NameCode(@Sq) = @TSquare.Name, ' ', NameCode(@S) = @TShape.Name, ' ', NameCode(@Sq) = @TShape.Name);
  M.Code := ShowAddress;
  M.Data := @Sq;
  Q := TProc0(M);
  Q;
  Writeln('unit made ', @Q = @P);
  M.Code := @TShape.Grow;
  M.Data := @S;
  Gr := TGrow(M);
  Gr(10);
  S.Show;
  try
    Gr(1000);
    Writeln('not raised');
  except
    Writeln('raised to the caller');
  end;
  S.Show;
end.

(* Output:
code = @TBase.Show TRUE
data = @B TRUE
made = B.Show TRUE TRUE
@P = @Q TRUE
Show 1
Show 3
add code TRUE 13
add made 23 TRUE
D.V code = @TDer.V TRUE = @TBase.V FALSE
PB^.V code = @TDer.V TRUE
B.V code = @TBase.V TRUE
TDer.V 2
virtual made TRUE TRUE
D.Show code = @TBase.Show TRUE = @TDer.Show TRUE
say TRUE TRUE
Show 3
103
Say hi
Say hi
Show 2
@P = @TBase.Show TRUE
unit code TRUE TRUE TRUE TRUE
unit virtual TRUE TRUE FALSE
shape 6
unit made TRUE
shape 15
raised to the caller
shape 1015
*)
