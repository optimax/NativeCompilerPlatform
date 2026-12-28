unit UIConstsColorArithmeticUnit;
{ A unit's class whose method mixes two alpha colours through System.UIConsts' routines, and a routine that hashes
  every alpha and byte premultiplied and back (UIConstsColorArithmetic). }

interface

uses
  System.UITypes, System.UIConsts;

type
  TMixer = class
    Base: TAlphaColor;
    function Mix(C: TAlphaColor): TAlphaColor;
  end;

function PremultipliedHash: Cardinal;

implementation

function TMixer.Mix(C: TAlphaColor): TAlphaColor;
begin
  Result := ChangeHSL(AppendColor(Base, PremultiplyAlpha(C)), 0.25, -0.1, 0.05);
end;

function PremultipliedHash: Cardinal;
var
  A, V: Cardinal;
  C: TAlphaColor;
begin
  Result := 0;
  for A := 0 to 255 do
    for V := 0 to 255 do
    begin
      C := (A shl 24) or (V shl 16) or ((255 - V) shl 8) or ((V * 7) and $FF);
      Result := Result * 31 + PremultiplyAlpha(C);
      Result := Result * 31 + UnpremultiplyAlpha(C);
    end;
end;

end.
