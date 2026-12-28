program UIConstsColorArithmetic;
{ System.UIConsts' arithmetic of alpha colours and HSL, as dcc64 37.0 computes Delphi's (TO-DO-PAS "Native Pascal:
  System.UIConsts' Alpha Colour Arithmetic and HSL"): AppendColor's bytes kept to $FF and SubtractColor's to their
  low 8 bits, alpha among them; RGBtoBGR and CorrectColor; PremultiplyAlpha and UnpremultiplyAlpha, each byte's
  product or quotient by alpha over 255 cut to its integer part and its low 8 bits, 0 for an alpha of 0, every alpha
  and byte hashed; HSLtoRGB of hues, saturations and lightnesses in and outside 0 to 1, RGBtoHSL's Singles by their
  bits, and ChangeHSL's hue taken back once and the rest kept to 0 to 1, alpha kept; from the main block, a routine,
  and a unit's routine and method. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.UITypes, System.UIConsts, UIConstsColorArithmeticUnit;

var
  Seed: Cardinal = 4242;

function Next: Cardinal;
begin
  Seed := Seed * 1103515245 + 12345;
  Result := (Seed shr 16) and $FFFF;
  Seed := Seed * 1103515245 + 12345;
  Result := Result or (((Seed shr 16) and $FFFF) shl 16);
end;

function Bits(S: Single): string;
begin
  Result := IntToHex(PCardinal(@S)^, 8);
end;

procedure Sums;
const
  Colors: array[0..5] of TAlphaColor = ($00000000, $FFFFFFFF, $80808080, $7F01FE40, $FF000000, $000000FF);
var
  I, J: Integer;
  T: string;
begin
  for I := 0 to High(Colors) do
  begin
    T := IntToHex(Colors[I], 8);
    for J := 0 to High(Colors) do
      T := T + ' ' + IntToHex(AppendColor(Colors[I], Colors[J]), 8) + '/' +
        IntToHex(SubtractColor(Colors[I], Colors[J]), 8);
    WriteLn(T);
  end;
  WriteLn('bgr ', IntToHex(RGBtoBGR($A704D3DC), 8), ' correct ', IntToHex(CorrectColor($A704D3DC), 8));
end;

procedure Premultiplied;
begin
  WriteLn('pm ', IntToHex(PremultiplyAlpha($A704D3DC), 8), ' ', IntToHex(PremultiplyAlpha($3EADC21F), 8), ' ',
    IntToHex(PremultiplyAlpha($007963F4), 8), ' ', IntToHex(PremultiplyAlpha($FF123456), 8));
  WriteLn('um ', IntToHex(UnpremultiplyAlpha($A704D3DC), 8), ' ', IntToHex(UnpremultiplyAlpha($258C804A), 8), ' ',
    IntToHex(UnpremultiplyAlpha($007963F4), 8), ' ', IntToHex(UnpremultiplyAlpha($D1D21EE7), 8));
  WriteLn('every alpha and byte ', IntToHex(PremultipliedHash, 8));
end;

procedure HSL;
const
  Hs: array[0..6] of Single = (-0.5, 0, 0.2, 0.5, 2 / 3, 1, 2.5);
  Ss: array[0..3] of Single = (0, 0.25, 1, 1.5);
  Ls: array[0..4] of Single = (-0.2, 0.25, 0.5, 0.75, 1.5);
var
  I, J, K: Integer;
  H, S, L: Single;
  T: string;
begin
  for I := 0 to High(Hs) do
    for J := 0 to High(Ss) do
    begin
      T := 'hsl ' + IntToStr(I) + ' ' + IntToStr(J);
      for K := 0 to High(Ls) do
        T := T + ' ' + IntToHex(HSLtoRGB(Hs[I], Ss[J], Ls[K]), 8);
      WriteLn(T);
    end;
  RGBtoHSL($00123456, H, S, L);
  WriteLn('rgb ', Bits(H), ' ', Bits(S), ' ', Bits(L), ' ', IntToHex(HSLtoRGB(H, S, L), 8));
  RGBtoHSL($FFFF0001, H, S, L);
  WriteLn('rgb ', Bits(H), ' ', Bits(S), ' ', Bits(L), ' ', Round(H * 1000000));
  WriteLn('change ', IntToHex(ChangeHSL($FF336699, 0.5, 0, 0), 8), ' ', IntToHex(ChangeHSL($FF336699, 2.5, 0, 0), 8),
    ' ', IntToHex(ChangeHSL($FF336699, 0, 1.5, 0), 8), ' ', IntToHex(ChangeHSL($80FF0000, 0, -1, 0), 8), ' ',
    IntToHex(ChangeHSL($00808080, 0, 0, -0.5), 8), ' ', IntToHex(ChangeHSL($C8E63A2E, 0.3, -0.2, 0.1), 8));
end;

var
  I: Integer;
  C, Hash: TAlphaColor;
  H, S, L, X, Y, Z: Single;
  Mixer: TMixer;
begin
  Sums;
  Premultiplied;
  HSL;
  Hash := 0;
  for I := 1 to 3000 do
  begin
    C := Next;
    RGBtoHSL(C, H, S, L);
    X := (Integer(Next mod 4001) - 2000) / 1000;
    Y := (Integer(Next mod 4001) - 2000) / 1000;
    Z := (Integer(Next mod 4001) - 2000) / 1000;
    Hash := Hash * 31 + PCardinal(@H)^;
    Hash := Hash * 31 + PCardinal(@S)^;
    Hash := Hash * 31 + PCardinal(@L)^;
    Hash := Hash * 31 + HSLtoRGB(H, S, L);
    Hash := Hash * 31 + ChangeHSL(C, X, Y, Z);
    Hash := Hash * 31 + HSLtoRGB(X, Y, Z);
  end;
  WriteLn('random ', IntToHex(Hash, 8));
  Mixer := TMixer.Create;
  try
    Mixer.Base := $40102030;
    WriteLn('method ', IntToHex(Mixer.Mix($A704D3DC), 8), ' ', IntToHex(Mixer.Mix($3EADC21F), 8));
  finally
    Mixer.Free;
  end;
end.

(* Output:
00000000 00000000/00000000 FFFFFFFF/01010101 80808080/80808080 7F01FE40/81FF02C0 FF000000/01000000 000000FF/00000001
FFFFFFFF FFFFFFFF/FFFFFFFF FFFFFFFF/00000000 FFFFFFFF/7F7F7F7F FFFFFFFF/80FE01BF FFFFFFFF/00FFFFFF FFFFFFFF/FFFFFF00
80808080 80808080/80808080 FFFFFFFF/81818181 FFFFFFFF/00000000 FF81FFC0/017F8240 FF808080/81808080 808080FF/80808081
7F01FE40 7F01FE40/7F01FE40 FFFFFFFF/8002FF41 FF81FFC0/FF817EC0 FE02FF80/00000000 FF01FE40/8001FE40 7F01FEFF/7F01FE41
FF000000 FF000000/FF000000 FFFFFFFF/00010101 FF808080/7F808080 FF01FE40/80FF02C0 FF000000/00000000 FF0000FF/FF000001
000000FF 000000FF/000000FF FFFFFFFF/01010100 808080FF/8080807F 7F01FEFF/81FF02BF FF0000FF/010000FF 000000FF/00000000
bgr A7DCD304 correct A704D3DC
pm A7028A90 3E2A2F07 00000000 FF123456
um A706424F 25C472FD 00000000 D1002419
every alpha and byte 10697CDD
hsl 0 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 0 1 FF00C0C0 FF305050 FF609F9F FFAFCFCF FFFF5F5F
hsl 0 2 FF009A9A FF008080 FF00FFFF FF80FFFF FFFFFFFF
hsl 0 3 FF198080 FF009F9F FF003F3F FF601F1F FFFFBFBF
hsl 1 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 1 1 FFC0DADA FF503030 FF9F6060 FFCFAFAF FF5F9E9E
hsl 1 2 FF9A0000 FF800000 FFFF0000 FFFF8080 FFFFFEFE
hsl 1 3 FF801919 FF9FE0E0 FF3FC0C0 FF1F6060 FFBF3E3E
hsl 2 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 2 1 FFC5C000 FF495030 FF939F60 FFC9CFAF FF6B5FFF
hsl 2 2 FFAE9A00 FF668000 FFCCFF00 FFE5FF80 FF32FFFF
hsl 2 3 FF9F8019 FF799F00 FFF23F00 FFF91F60 FF0CBFFF
hsl 3 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 3 1 FF00C0C0 FF305050 FF609F9F FFAFCFCF FFFF5F5F
hsl 3 2 FF009A9A FF008080 FF00FFFF FF80FFFF FFFFFFFF
hsl 3 3 FF198080 FF009F9F FF003F3F FF601F1F FFFFBFBF
hsl 4 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 4 1 FF0000C0 FF303050 FF60609F FFAFAFCF FFFFFF5F
hsl 4 2 FF00009A FF000080 FF0000FF FF8080FF FFFFFFFF
hsl 4 3 FF191980 FF00009F FF00003F FF60601F FFFFFFBF
hsl 5 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 5 1 FFC00000 FF503030 FF9F6060 FFCFAFAF FF5FFFFF
hsl 5 2 FF9A0000 FF800000 FFFF0000 FFFF8080 FFFFFFFF
hsl 5 3 FF801919 FF9F0000 FF3F0000 FF1F6060 FFBFFFFF
hsl 6 0 FF000000 FF404040 FF808080 FFBFBFBF FFFFFFFF
hsl 6 1 FF000000 FF303030 FF606060 FFAFAFAF FFFFFFFF
hsl 6 2 FF000000 FF000000 FF000000 FF808080 FFFFFFFF
hsl 6 3 FF191919 FF000000 FF000000 FF606060 FFFFFFFF
rgb 3F155555 3F276276 3E50D0D1 FF123456
rgb 3F7FD52A 3F800000 3F000000 999346
change FF996633 FF333333 FF0066CC 80808080 00010101 C87CD96E
random 5B668631
method E78B20CC 7E495156
*)
