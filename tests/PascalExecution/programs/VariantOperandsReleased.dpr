program VariantOperandsReleased;
{ The variant an operator beside a variant makes of an operand whose release runs code (a reference to a function that no
  name reads, PR^, an interface, a call's interface result, a typecast's), released as dcc64 37.0 releases it, which npas
  did not until TO-DO-PAS "Native Pascal: A Variant Made From a Reference for a Comparison Released as dcc64": kept until
  the routine's end among the calls' kept results, the last made first, where npas released it with the routine's locals
  after them, the first made first; a loop's next pass releases the last pass's; the program's block's at its end, where
  npas never released it. Each comparison raises EVariantInvalidOpError, the variant made all the same. Written for these
  checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TNote = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;
  INamed = interface
    ['{0B3F7B9E-6C61-4E0F-9E43-1F2E3D4C5B6A}']
    function Value: Integer;
  end;
  TNamed = class(TInterfacedObject, INamed)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
    function Value: Integer;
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

constructor TNamed.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNamed.Destroy;
begin
  WriteLn(FName, ' freed');
  inherited;
end;

function TNamed.Value: Integer;
begin
  Result := 1;
end;

function Noted(const Name: string): TRI;
var
  Note: IInterface;
begin
  Note := TNote.Create(Name);
  Result := function: Integer begin if Note <> nil then Result := 1 else Result := 0; end;
end;

function GetNamed(const Name: string): INamed;
begin
  Result := TNamed.Create(Name);
end;

procedure References;
var
  R1, R2, R3, R4: TRI;
  P1, P2, P3, P4: PRI;
  V, W: Variant;
  B: Boolean;
  X: Integer;
begin
  R1 := Noted('r1');
  R2 := Noted('r2');
  R3 := Noted('r3');
  R4 := Noted('r4');
  P1 := @R1;
  P2 := @R2;
  P3 := @R3;
  P4 := @R4;
  V := 1;
  try B := V = P1^; WriteLn(B); except on E: Exception do WriteLn('1 ', E.ClassName); end;
  X := GetNamed('k1').Value;
  try B := P2^ = V; WriteLn(B); except on E: Exception do WriteLn('2 ', E.ClassName); end;
  X := X + GetNamed('k2').Value;
  try W := V + P3^; except on E: Exception do WriteLn('3 ', E.ClassName); end;
  try B := V <> P4^; WriteLn(B); except on E: Exception do WriteLn('4 ', E.ClassName); end;
  R1 := nil;
  R2 := nil;
  R3 := nil;
  R4 := nil;
  WriteLn('end of References ', X);
end;

procedure Interfaces;
var
  I1, I2, I3: IInterface;
  N4: INamed;
  V, W: Variant;
  B: Boolean;
  X: Integer;
begin
  I1 := TNamed.Create('i1');
  I2 := TNamed.Create('i2');
  I3 := TNamed.Create('i3');
  N4 := TNamed.Create('n4');
  V := 1;
  try B := V = I1; WriteLn(B); except on E: Exception do WriteLn('1 ', E.ClassName); end;
  X := GetNamed('k1').Value;
  try B := I2 = V; WriteLn(B); except on E: Exception do WriteLn('2 ', E.ClassName); end;
  X := X + GetNamed('k2').Value;
  try W := V + I3; except on E: Exception do WriteLn('3 ', E.ClassName); end;
  try B := V <> N4; WriteLn(B); except on E: Exception do WriteLn('4 ', E.ClassName); end;
  I1 := nil;
  I2 := nil;
  I3 := nil;
  N4 := nil;
  WriteLn('end of Interfaces ', X);
end;

procedure Loop;
var
  I1: IInterface;
  V: Variant;
  O: OleVariant;
  B: Boolean;
  K: Integer;
begin
  V := Null;
  O := 3;
  for K := 1 to 3 do
  begin
    I1 := TNamed.Create('loop' + IntToStr(K));
    try if V = I1 then WriteLn('equal'); except on E: Exception do WriteLn(K, ' ', E.ClassName); end;
    I1 := nil;
    WriteLn('pass ', K);
  end;
  try B := O = GetNamed('call'); WriteLn(B); except on E: Exception do WriteLn('c ', E.ClassName); end;
  try B := (V = IInterface(TNamed.Create('cast'))) or (O <> GetNamed('call2')); WriteLn(B); except on E: Exception do WriteLn('d ', E.ClassName); end;
  WriteLn('end of Loop');
end;

var
  R5, R6: TRI;
  V5: Variant;
  B5: Boolean;
begin
  References;
  WriteLn('after References');
  Interfaces;
  WriteLn('after Interfaces');
  Loop;
  WriteLn('after Loop');
  R5 := Noted('r5');
  R6 := Noted('r6');
  V5 := 2;
  try B5 := V5 = PRI(@R5)^; WriteLn(B5); except on E: Exception do WriteLn('5 ', E.ClassName); end;
  try B5 := V5 = PRI(@R6)^; WriteLn(B5); except on E: Exception do WriteLn('6 ', E.ClassName); end;
  R5 := nil;
  R6 := nil;
  WriteLn('end of program');
end.

(* Output:
1 EVariantInvalidOpError
2 EVariantInvalidOpError
3 EVariantInvalidOpError
4 EVariantInvalidOpError
end of References 2
r4 freed
r3 freed
k2 freed
r2 freed
k1 freed
r1 freed
after References
1 EVariantInvalidOpError
2 EVariantInvalidOpError
3 EVariantInvalidOpError
4 EVariantInvalidOpError
end of Interfaces 2
n4 freed
i3 freed
k2 freed
i2 freed
k1 freed
i1 freed
after Interfaces
1 EVariantInvalidOpError
pass 1
loop1 freed
2 EVariantInvalidOpError
pass 2
loop2 freed
3 EVariantInvalidOpError
pass 3
c EVariantInvalidOpError
d EVariantInvalidOpError
end of Loop
cast freed
call freed
loop3 freed
after Loop
5 EVariantInvalidOpError
6 EVariantInvalidOpError
end of program
r6 freed
r5 freed
*)
