program ReferenceVariantIdentity;

// The interface a variant of a reference to a routine holds, the reference's own, as dcc64 37.0 holds it (TO-DO-PAS
// "Native Pascal: A Reference-to Value's Variant Holding the Reference Itself"): two variants of one reference, or of a
// copy of it, hold one interface, an OleVariant's too, and two references two; TRef(I) of such an interface is the
// reference, which a call calls, nil of a nil one; the interface keeps the reference until the last variant lets go of it.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TRP = reference to procedure(X: Integer);
  PRP = ^TRP;
  TNote = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

constructor TNote.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNote.Destroy;
begin
  WriteLn(FName, ' freed');
  inherited;
end;

function GetRI(N: Integer): TRI;
begin
  Result := function: Integer begin Result := N; end;
end;

procedure SetNoted(var R: TRI; const Name: string; N: Integer);
var
  Note: IInterface;
begin
  Note := TNote.Create(Name);
  R := function: Integer begin if Note <> nil then Result := N else Result := -1; end;
end;

function GetRP: TRP;
begin
  Result := procedure(X: Integer) begin WriteLn('called with ', X); end;
end;

function Call(const V: Variant): Integer;
var
  I: IInterface;
begin
  I := V;
  Result := TRI(I)();
end;

function Same(const A, B: Variant): Boolean;
var
  I, J: IInterface;
begin
  I := A;
  J := B;
  Result := I = J;
end;

procedure Identity;
var
  R, R2, R3, RR: TRI;
  PR, PR2, PR3: PRI;
  P: TRP;
  PP: PRP;
  V1, V2, V3: Variant;
  O: OleVariant;
  I1, I2, I3: IInterface;
begin
  R := GetRI(42);
  PR := @R;
  V1 := PR^;
  V2 := PR^;
  I1 := V1;
  I2 := V2;
  WriteLn('two variants of one reference: ', I1 = I2);
  R2 := R;
  PR2 := @R2;
  V3 := PR2^;
  I3 := V3;
  WriteLn('a copy''s: ', I1 = I3);
  O := PR^;
  WriteLn('an OleVariant''s: ', Same(V1, O));
  R3 := GetRI(42);
  PR3 := @R3;
  V3 := PR3^;
  I3 := V3;
  WriteLn('another reference''s: ', I1 = I3);
  RR := TRI(I1);
  WriteLn('TRI(I1): ', RR());
  WriteLn('TRI(I2)(): ', TRI(I2)());
  WriteLn('TRI(I3)(): ', TRI(I3)());
  WriteLn('IInterface(V2) = I2: ', IInterface(V2) = I2);
  P := GetRP();
  PP := @P;
  V1 := PP^;
  I1 := V1;
  TRP(I1)(7);
  R := nil;
  V1 := PR^;
  I1 := V1;
  RR := TRI(I1);
  WriteLn('of a nil reference: ', Assigned(RR), ' ', I1 = nil);
end;

procedure Many;
var
  Refs: array[0..4] of TRI;
  Vs, Ws: array[0..4] of Variant;
  P: PRI;
  K, L: Integer;
begin
  for K := 0 to 4 do
  begin
    Refs[K] := GetRI(K * 10);
    P := @Refs[K];
    Vs[K] := P^;
  end;
  Vs[1] := Unassigned;
  Vs[3] := Unassigned;
  for K := 0 to 4 do
  begin
    P := @Refs[K];
    Ws[K] := P^;
  end;
  for K := 0 to 4 do
  begin
    Write(K, ':');
    for L := 0 to 4 do
      Write(' ', Same(Ws[K], Ws[L]));
    WriteLn(' calls ', Call(Ws[K]));
  end;
  WriteLn(Same(Vs[0], Ws[0]), ' ', Same(Vs[2], Ws[2]), ' ', Same(Vs[4], Ws[4]), ' ', Same(Vs[0], Ws[4]));
  Vs[4] := Unassigned;
  Ws[4] := Unassigned;
  P := @Refs[4];
  Vs[4] := P^;
  WriteLn(Same(Vs[4], Ws[0]), ' ', Call(Vs[4]));
end;

procedure Lifetimes;
var
  R: TRI;
  PR: PRI;
  V, W: Variant;
begin
  SetNoted(R, 'a', 42);
  PR := @R;
  V := PR^;
  W := V;
  R := nil;
  WriteLn('R cleared');
  WriteLn(Call(V));
  V := Unassigned;
  WriteLn('V cleared');
  WriteLn(Call(W));
  W := Unassigned;
  WriteLn('W cleared');
  SetNoted(R, 'b', 7);
  PR := @R;
  V := PR^;
  V := Unassigned;
  WriteLn('V cleared, R holds');
  V := PR^;
  W := PR^;
  WriteLn(Call(V), ' ', Same(V, W));
  R := nil;
  WriteLn('R cleared');
  V := Unassigned;
  WriteLn('V cleared');
  W := Unassigned;
  WriteLn('end');
end;

begin
  Identity;
  Many;
  Lifetimes;
end.

(* Output:
two variants of one reference: TRUE
a copy's: TRUE
an OleVariant's: TRUE
another reference's: FALSE
TRI(I1): 42
TRI(I2)(): 42
TRI(I3)(): 42
IInterface(V2) = I2: TRUE
called with 7
of a nil reference: FALSE TRUE
0: TRUE FALSE FALSE FALSE FALSE calls 0
1: FALSE TRUE FALSE FALSE FALSE calls 10
2: FALSE FALSE TRUE FALSE FALSE calls 20
3: FALSE FALSE FALSE TRUE FALSE calls 30
4: FALSE FALSE FALSE FALSE TRUE calls 40
TRUE TRUE TRUE FALSE
FALSE 40
R cleared
42
V cleared
42
a freed
W cleared
V cleared, R holds
7 TRUE
R cleared
V cleared
b freed
end
*)
