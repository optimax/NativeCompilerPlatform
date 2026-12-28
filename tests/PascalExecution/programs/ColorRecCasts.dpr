program ColorRecCasts;

{$APPTYPE CONSOLE}

{ System.UITypes' TColorRec and TAlphaColorRec without Implicit operators, as Delphi 13's (TO-DO-PAS "Native
  Pascal: System.UITypes' TColorRec and TAlphaColorRec Without Implicit Operators"): a TColor typecast to a TColorRec
  and back, a part of a function's Result written through a typecast (TColorRec(Result).R := ..., as Delphi's
  System.UIConsts writes), a TAlphaColor alike. The output is dcc64's. }

uses
  System.SysUtils, System.UITypes;

function Shade(Color: TColor): TColor;
begin
  Result := Color;
  TColorRec(Result).R := $11;
  TColorRec(Result).B := TColorRec(Color).G;
end;

function Fade(Color: TAlphaColor): TAlphaColor;
begin
  Result := Color;
  TAlphaColorRec(Result).A := $40;
end;

var
  Color: TColor;
  Rec: TColorRec;
  Alpha: TAlphaColor;
  ARec: TAlphaColorRec;
begin
  Color := TColor($00563412);
  Rec := TColorRec(Color);
  Writeln(Rec.R, ' ', Rec.G, ' ', Rec.B, ' ', IntToHex(TColorRec(Color).Color, 8));
  Rec.G := $FF;
  Color := TColor(Rec);
  Writeln(IntToHex(Color, 8), ' ', IntToHex(Shade($00ABCDEF), 8), ' ', IntToHex(TColor(TColorRec.Red), 8));
  Alpha := TAlphaColor($FF112233);
  ARec := TAlphaColorRec(Alpha);
  Writeln(ARec.A, ' ', ARec.R, ' ', ARec.G, ' ', ARec.B, ' ', IntToHex(Fade(Alpha), 8), ' ', IntToHex(TAlphaColor(ARec), 8));
  Writeln(SizeOf(TColorRec), ' ', SizeOf(TAlphaColorRec));
end.

(* Output:
18 52 86 00563412
0056FF12 00CDCD11 000000FF
255 17 34 51 40112233 FF112233
4 4
*)
