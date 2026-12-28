program ObjectConstructorValues;

{ An old-style object type's constructor's call as a value and Fail, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: An
  Object Constructor's Call as a Value and Fail"): the call a Pointer, the object's address, nil after Fail (O.Init, P^.Init,
  with O do Init, inherited Init, bare and with arguments); New(P, Init) and New(PT, Init) nil where the constructor fails,
  P assigned after the constructor returns (unchanged in it and where it raises); a failed stack object's fields kept. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  PBase = ^TBase;
  TBase = object
    X: Integer;
    constructor Init(AX: Integer);
    procedure Show; virtual;
  end;

  PDer = ^TDer;
  TDer = object(TBase)
    Y: Integer;
    constructor Init(AX, AY: Integer);
    procedure Show; virtual;
  end;

  PPlain = ^TPlain;
  TPlain = object
    A: Integer;
    constructor Init(AA: Integer);
    constructor Make;
  end;

  TNote = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  THeld = object
    I: IInterface;
    S: string;
    constructor Init(const AName: string; Bad: Boolean);
  end;

  PRaiser = ^TRaiser;
  TRaiser = object
    N: Integer;
    constructor Init(AN: Integer);
  end;

var
  G: PRaiser;
  Old: PRaiser;

constructor TBase.Init(AX: Integer);
begin
  Writeln('TBase.Init ', AX);
  X := AX;
  if AX < 0 then Fail;
  Writeln('TBase.Init done');
end;

procedure TBase.Show;
begin
  Writeln('TBase ', X);
end;

constructor TDer.Init(AX, AY: Integer);
begin
  Writeln('TDer.Init ', AX, ' ', AY);
  if inherited Init(AX) = nil then
  begin
    Writeln('inherited failed');
    Fail;
  end;
  Y := AY;
  if AY < 0 then Fail;
  Writeln('TDer.Init done');
end;

procedure TDer.Show;
begin
  Writeln('TDer ', X, ' ', Y);
end;

constructor TPlain.Init(AA: Integer);
begin
  A := AA;
  if AA = 0 then Fail;
  Writeln('TPlain.Init done ', AA);
end;

constructor TPlain.Make;
begin
  A := 42;
end;

constructor TNote.Create(const AName: string);
begin
  Name := AName;
end;

destructor TNote.Destroy;
begin
  Writeln('destroy ', Name);
  inherited;
end;

constructor THeld.Init(const AName: string; Bad: Boolean);
begin
  I := TNote.Create(AName);
  S := AName;
  if Bad then Fail;
  Writeln('held done ', AName);
end;

constructor TRaiser.Init(AN: Integer);
begin
  N := AN;
  Writeln('in Init ', AN, ' G = Self ', G = @Self, ' G = Old ', G = Old);
  if AN = 0 then raise Exception.Create('raised');
end;

procedure Values;
var
  B: TBase;
  D: TDer;
  L: TPlain;
  P: Pointer;
  PI: PInteger;
begin
  P := B.Init(1); Writeln('a ', P = @B);
  P := B.Init(-1); Writeln('b ', P = nil, ' ', B.X);
  P := D.Init(2, 3); Writeln('c ', P = @D);
  P := D.Init(-2, 3); Writeln('d ', P = nil, ' ', D.X);
  P := D.Init(2, -3); Writeln('e ', P = nil, ' ', D.Y);
  P := L.Init(5); Writeln('f ', P = @L);
  P := L.Init(0); Writeln('g ', P = nil, ' ', L.A);
  if L.Init(7) <> nil then Writeln('h ', L.A);
  with L do P := Init(8);
  Writeln('i ', P = @L);
  P := L.Make; Writeln('j ', P = @L, ' ', L.A);
  Writeln('k ', L.Make = nil, ' ', L.Make = @L);
  PI := L.Make; Writeln('l ', PI^);
  Writeln('m ', NativeInt(L.Make) = NativeInt(@L));
  B.Show;
  D.Show;
end;

procedure Heap;
var
  PB: PBase;
  PD: PDer;
  PL: PPlain;
  P: Pointer;
begin
  New(PB, Init(4)); Writeln('n ', PB <> nil); PB^.Show; Dispose(PB);
  New(PB, Init(-4)); Writeln('o ', PB = nil);
  PB := New(PBase, Init(6)); PB^.Show; Dispose(PB);
  PB := New(PBase, Init(-6)); Writeln('p ', PB = nil);
  PB := New(PDer, Init(7, 8)); PB^.Show; Dispose(PB);
  PB := New(PDer, Init(7, -8)); Writeln('q ', PB = nil);
  New(PD, Init(-1, 1)); Writeln('r ', PD = nil);
  New(PL, Init(0)); Writeln('s ', PL = nil);
  New(PL, Init(9)); Writeln('t ', PL^.A);
  P := PL^.Init(10); Writeln('u ', P = PL, ' ', PL^.A);
  P := PL^.Init(0); Writeln('v ', P = nil, ' ', PL <> nil, ' ', PL^.A);
  Dispose(PL);
end;

procedure Held;
var
  H: THeld;
begin
  Writeln('w ', H.Init('stack-ok', False) <> nil);
  Writeln('x ', H.Init('stack-bad', True) = nil, ' ', H.S);
  Writeln('end of Held');
end;

procedure Assigned;
begin
  New(G, Init(1));
  Old := G;
  New(G, Init(2));
  Writeln('y ', G <> Old, ' ', G^.N);
  Old := G;
  try
    New(G, Init(0));
  except
    on E: Exception do Writeln('z ', E.Message, ' G = Old ', G = Old);
  end;
end;

begin
  Values;
  Heap;
  Held;
  Assigned;
  Writeln('end');
end.
(* Output:
TBase.Init 1
TBase.Init done
a TRUE
TBase.Init -1
b TRUE -1
TDer.Init 2 3
TBase.Init 2
TBase.Init done
TDer.Init done
c TRUE
TDer.Init -2 3
TBase.Init -2
inherited failed
d TRUE -2
TDer.Init 2 -3
TBase.Init 2
TBase.Init done
e TRUE -3
TPlain.Init done 5
f TRUE
g TRUE 0
TPlain.Init done 7
h 7
TPlain.Init done 8
i TRUE
j TRUE 42
k FALSE TRUE
l 42
m TRUE
TBase -1
TDer 2 -3
TBase.Init 4
TBase.Init done
n TRUE
TBase 4
TBase.Init -4
o TRUE
TBase.Init 6
TBase.Init done
TBase 6
TBase.Init -6
p TRUE
TDer.Init 7 8
TBase.Init 7
TBase.Init done
TDer.Init done
TDer 7 8
TDer.Init 7 -8
TBase.Init 7
TBase.Init done
q TRUE
TDer.Init -1 1
TBase.Init -1
inherited failed
r TRUE
s TRUE
TPlain.Init done 9
t 9
TPlain.Init done 10
u TRUE 10
v TRUE TRUE 0
w held done stack-ok
TRUE
x destroy stack-ok
TRUE stack-bad
end of Held
destroy stack-bad
in Init 1 G = Self FALSE G = Old TRUE
in Init 2 G = Self FALSE G = Old TRUE
y TRUE 2
in Init 0 G = Self FALSE G = Old TRUE
z raised G = Old TRUE
end
*)
