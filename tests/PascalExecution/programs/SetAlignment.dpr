program SetAlignment;
{ Sets aligned as bytes (TO-DO-PAS "Native Pascal: Sets Aligned as Bytes"), as dcc64 37.0 lays them out: a set of 1, 2, 3,
  4, 5, 8, 16 or 32 bytes, of an enumeration and of characters, after a Byte in a record, with the A switch 2, 4, 8 and
  16, packed, in a static array, in a record that holds only a set and in a variant part; and the sets so placed, and a
  class's, written, read, joined and given as var and const parameters. A class's sets' offsets are ClassFieldOffsets'
  (TO-DO-PAS "Native Pascal: A Class's Fields at Delphi's Offsets"). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TE = (e0, e1, e2, e3, e4, e5, e6, e7, e8, e9);
  S1 = set of 0..7;
  S2 = set of 0..15;
  S3 = set of 0..23;
  S4 = set of 0..31;
  S5 = set of 0..39;
  S8 = set of 0..63;
  SHigh = set of 64..127;
  S16 = set of 0..127;
  S32 = set of Byte;
  SE = set of TE;
  SC = set of AnsiChar;

  R1 = record A: Byte; S: S1; end;
  R2 = record A: Byte; S: S2; end;
  R3 = record A: Byte; S: S3; end;
  R4 = record A: Byte; S: S4; end;
  R5 = record A: Byte; S: S5; end;
  R8 = record A: Byte; S: S8; end;
  RHigh = record A: Byte; S: SHigh; end;
  R16 = record A: Byte; S: S16; end;
  R32 = record A: Byte; S: S32; end;
  RE = record A: Byte; S: SE; end;
  RC = record A: Byte; S: SC; end;
  RWord = record W: Word; B: Byte; S: S8; I: Integer; end;
  RArray = record A: Byte; Arr: array[0..1] of S4; end;
  TInner = record S: S4; end;
  TOuter = record A: Byte; Inner: TInner; end;
  RVariant = record case Integer of 0: (A: Byte; S: S4); 1: (I: Int64); end;
  RTagless = record A: Byte; case Integer of 0: (S: S8); 1: (B: Byte); end;
  PR1 = packed record A: Byte; S: S8; end;

{$A2}
  RA2 = record A: Byte; S4: S4; B: Byte; S8: S8; end;
{$A4}
  RA4 = record A: Byte; S4: S4; B: Byte; S8: S8; end;
{$A16}
  RA16 = record A: Byte; S4: S4; B: Byte; S8: S8; end;
{$A8}

  TKeeper = class
    A: Byte;
    S: S4;
    B: Byte;
    S8: S8;
  end;

var
  Rec4: R4;
  Rec8: R8;
  RecW: RWord;
  Recs: array[0..2] of R4;
  RecArr: RArray;
  RecA16: RA16;
  K: TKeeper;

function Offset(Base, Field: Pointer): NativeInt;
begin
  Result := NativeInt(Field) - NativeInt(Base);
end;

procedure Show(const Name: string; Size, At: NativeInt);
begin
  WriteLn(Name, ' ', Size, ' at ', At);
end;

procedure AddTo(var S: S4; E: Integer);
begin
  Include(S, E);
end;

function Count8(const S: S8): Integer;
var
  I: Integer;
begin
  Result := 0;
  for I := 0 to 63 do
    if I in S then Inc(Result);
end;

procedure Sizes;
var
  V1: R1; V2: R2; V3: R3; V5: R5; VHigh: RHigh; V16: R16; V32: R32; VE: RE; VC: RC; VO: TOuter; VV: RVariant;
  VT: RTagless; VP: PR1; VA2: RA2; VA4: RA4;
begin
  WriteLn('sets ', SizeOf(S1), ' ', SizeOf(S2), ' ', SizeOf(S3), ' ', SizeOf(S4), ' ', SizeOf(S5), ' ', SizeOf(S8), ' ',
    SizeOf(SHigh), ' ', SizeOf(S16), ' ', SizeOf(S32), ' ', SizeOf(SE), ' ', SizeOf(SC));
  Show('R1', SizeOf(R1), Offset(@V1, @V1.S));
  Show('R2', SizeOf(R2), Offset(@V2, @V2.S));
  Show('R3', SizeOf(R3), Offset(@V3, @V3.S));
  Show('R4', SizeOf(R4), Offset(@Rec4, @Rec4.S));
  Show('R5', SizeOf(R5), Offset(@V5, @V5.S));
  Show('R8', SizeOf(R8), Offset(@Rec8, @Rec8.S));
  Show('RHigh', SizeOf(RHigh), Offset(@VHigh, @VHigh.S));
  Show('R16', SizeOf(R16), Offset(@V16, @V16.S));
  Show('R32', SizeOf(R32), Offset(@V32, @V32.S));
  Show('RE', SizeOf(RE), Offset(@VE, @VE.S));
  Show('RC', SizeOf(RC), Offset(@VC, @VC.S));
  WriteLn('RWord ', SizeOf(RWord), ' S at ', Offset(@RecW, @RecW.S), ' I at ', Offset(@RecW, @RecW.I));
  WriteLn('RArray ', SizeOf(RArray), ' at ', Offset(@RecArr, @RecArr.Arr), ', array ', SizeOf(RecArr.Arr), ', of three R4 ', SizeOf(Recs));
  WriteLn('TOuter ', SizeOf(TOuter), ' at ', Offset(@VO, @VO.Inner), ', TInner ', SizeOf(TInner));
  WriteLn('RVariant ', SizeOf(RVariant), ' at ', Offset(@VV, @VV.S), ', RTagless ', SizeOf(RTagless), ' at ', Offset(@VT, @VT.S));
  Show('packed', SizeOf(PR1), Offset(@VP, @VP.S));
  WriteLn('A2 ', SizeOf(RA2), ' ', Offset(@VA2, @VA2.S4), ' ', Offset(@VA2, @VA2.S8), ', A4 ', SizeOf(RA4), ' ', Offset(@VA4, @VA4.S4), ' ',
    Offset(@VA4, @VA4.S8), ', A16 ', SizeOf(RA16), ' ', Offset(@RecA16, @RecA16.S4), ' ', Offset(@RecA16, @RecA16.S8));
end;

procedure Values;
var
  I: Integer;
  Line: string;
begin
  Rec4.A := 7;
  Rec4.S := [3, 17, 31];
  AddTo(Rec4.S, 9);
  Rec4.S := Rec4.S + [1] - [17];
  WriteLn('R4 ', Rec4.A, ' ', 3 in Rec4.S, ' ', 17 in Rec4.S, ' ', 9 in Rec4.S, ' ', Rec4.S = [1, 3, 9, 31]);
  Rec8.A := 1;
  Rec8.S := [0, 32, 63];
  WriteLn('R8 ', Count8(Rec8.S), ' ', 63 in Rec8.S, ' ', Rec8.S * [32, 40] = [32]);
  RecW.W := 513;
  RecW.B := 2;
  RecW.S := [5, 60];
  RecW.I := -1;
  WriteLn('RWord ', RecW.W, ' ', RecW.B, ' ', 60 in RecW.S, ' ', RecW.I);
  for I := 0 to 2 do
  begin
    Recs[I].A := I;
    Recs[I].S := [I, I + 20];
  end;
  Line := '';
  for I := 0 to 2 do
    if (I + 20 in Recs[I].S) and not (I + 1 in Recs[I].S) then Line := Line + Chr(Ord('0') + Recs[I].A);
  WriteLn('array of R4 ', Line);
  RecArr.Arr[0] := [1];
  RecArr.Arr[1] := [2, 30];
  AddTo(RecArr.Arr[1], 4);
  WriteLn('RArray ', RecArr.Arr[0] = [1], ' ', RecArr.Arr[1] = [2, 4, 30]);
  RecA16.S4 := [8];
  RecA16.S8 := [48];
  WriteLn('A16 ', 8 in RecA16.S4, ' ', 48 in RecA16.S8);
  K := TKeeper.Create;
  K.S := [11];
  K.S8 := [44];
  AddTo(K.S, 12);
  WriteLn('class ', K.S = [11, 12], ' ', Count8(K.S8));
  K.Free;
end;

begin
  Sizes;
  Values;
end.

(* Output:
sets 1 2 4 4 8 8 8 16 32 2 32
R1 2 at 1
R2 3 at 1
R3 5 at 1
R4 5 at 1
R5 9 at 1
R8 9 at 1
RHigh 9 at 1
R16 17 at 1
R32 33 at 1
RE 3 at 1
RC 33 at 1
RWord 16 S at 3 I at 12
RArray 9 at 1, array 8, of three R4 15
TOuter 5 at 1, TInner 4
RVariant 8 at 1, RTagless 9 at 1
packed 9 at 1
A2 14 1 6, A4 14 1 6, A16 14 1 6
R4 7 TRUE FALSE TRUE TRUE
R8 3 TRUE TRUE
RWord 513 2 TRUE -1
array of R4 012
RArray TRUE TRUE
A16 TRUE TRUE
class TRUE 1
*)
