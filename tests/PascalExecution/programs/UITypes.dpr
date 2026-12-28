program UITypes;
{ System.UITypes (TO-DO-PAS "Native Pascal: System.UITypes and System.ConvUtils"): TColorRec's named colours (Windows'
  palette, the classic ones, the system colours with $FF in their high byte, SysNone, SysDefault), its c colours as
  GetSysColor's indexes, as Delphi 13's, which declares no cl or cla constants (TO-DO-PAS "Native Pascal:
  System.UITypes' TColorRec c Colours as Indexes"), TColorRec's bytes of a colour, a TColor typecast to it and back, as
  Delphi 13's has no Implicit operators (TO-DO-PAS "Native Pascal: System.UITypes' TColorRec and TAlphaColorRec Without
  Implicit Operators"); TAlphaColor, TAlphaColorRec's bytes, Create and its named colours, alike; the message dialogs'
  types and buttons, the mr constants, the mouse's buttons, the cr constants and the fonts' styles, their members named
  through their types, as all of the unit's enumerations are scoped (TO-DO-PAS "Native Pascal: System.UITypes' Older
  Enumerations Scoped"). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.UITypes;

procedure ShowColor(const Name: string; Color: TColor);
var
  Rec: TColorRec;
begin
  Rec := TColorRec(Color);
  WriteLn(Name, ' ', IntToHex(Color, 6), ' R ', Rec.R, ' G ', Rec.G, ' B ', Rec.B);
end;

procedure ShowAlpha(const Name: string; Color: TAlphaColor);
var
  Rec: TAlphaColorRec;
begin
  Rec := TAlphaColorRec(Color);
  WriteLn(Name, ' ', IntToHex(Color, 8), ' A ', Rec.A, ' R ', Rec.R, ' G ', Rec.G, ' B ', Rec.B);
end;

procedure Colors;
var
  Rec: TColorRec;
  Color: TColor;
begin
  WriteLn('palette ', IntToHex(TColorRec.Black, 6), ' ', IntToHex(TColorRec.Maroon, 6), ' ',
    IntToHex(TColorRec.Green, 6), ' ', IntToHex(TColorRec.Olive, 6), ' ', IntToHex(TColorRec.Navy, 6), ' ',
    IntToHex(TColorRec.Purple, 6), ' ', IntToHex(TColorRec.Teal, 6), ' ', IntToHex(TColorRec.Gray, 6), ' ',
    IntToHex(TColorRec.Silver, 6), ' ', IntToHex(TColorRec.Red, 6), ' ', IntToHex(TColorRec.Lime, 6), ' ',
    IntToHex(TColorRec.Yellow, 6), ' ', IntToHex(TColorRec.Blue, 6), ' ', IntToHex(TColorRec.Fuchsia, 6), ' ',
    IntToHex(TColorRec.Aqua, 6), ' ', IntToHex(TColorRec.White, 6));
  WriteLn('classic ', IntToHex(TColorRec.LtGray, 6), ' ', IntToHex(TColorRec.DkGray, 6), ' ',
    IntToHex(TColorRec.MoneyGreen, 6), ' ', IntToHex(TColorRec.LegacySkyBlue, 6), ' ', IntToHex(TColorRec.Cream, 6), ' ',
    IntToHex(TColorRec.MedGray, 6), ', none ', IntToHex(TColorRec.SysNone, 8), ', default ',
    IntToHex(TColorRec.SysDefault, 8));
  WriteLn('system ', TColorRec.SysScrollBar, ' ', IntToHex(TColorRec.SysScrollBar, 8), ' ',
    IntToHex(TColorRec.SysBtnFace, 8), ' ', IntToHex(TColorRec.SysWindow, 8), ' ',
    IntToHex(TColorRec.SysHighlight, 8), ' ', IntToHex(TColorRec.SysMenuBar, 8), ' ', IntToHex(TColorRec.SysHotLight, 8),
    ' ', IntToHex(TColorRec.SystemColor, 8));
  WriteLn('indexes ', TColorRec.cScrollBar, ' ', TColorRec.cBtnFace, ' ', TColorRec.cHotLight, ' ',
    TColorRec.cMenuHilight, ' ', TColorRec.cMenuBar, ' ',
    TColorRec.SystemColor or TColorRec.cBtnFace = Cardinal(TColorRec.SysBtnFace), ' ', SizeOf(TColorRec.cBtnFace), ' ',
    SizeOf(TColorRec.SysBtnFace));
  ShowColor('AliceBlue', TColorRec.AliceBlue);
  ShowColor('CornflowerBlue', TColorRec.CornflowerBlue);
  ShowColor('DarkSlateGrey', TColorRec.DarkSlateGrey);
  ShowColor('LightGoldenrodYellow', TColorRec.LightGoldenrodYellow);
  ShowColor('MediumSpringGreen', TColorRec.MediumSpringGreen);
  ShowColor('PapayaWhip', TColorRec.PapayaWhip);
  ShowColor('YellowGreen', TColorRec.YellowGreen);
  ShowColor('MoneyGreen', TColorRec.MoneyGreen);
  ShowColor('LegacySkyBlue', TColorRec.LegacySkyBlue);
  WriteLn('same colours: ', TColorRec.Red = TColors.Red, ' ', TColorRec.SkyBlue = TColorRec.LegacySkyBlue, ' ',
    TColorRec.Gray = TColorRec.Grey, ' ', TColorRec.Aqua = TColorRec.Cyan, ' ', TColorRec.Null = TColorRec.Black);
  Rec.Color := 0;
  Rec.R := $12;
  Rec.G := $34;
  Rec.B := $56;
  Color := TColor(Rec);
  WriteLn('from bytes ', IntToHex(Color, 8), ' ', Color = $563412);
end;

procedure AlphaColors;
var
  Rec: TAlphaColorRec;
begin
  ShowAlpha('Coral', TAlphaColorRec.Coral);
  ShowAlpha('TAlphaColors.Coral', TAlphaColors.Coral);
  ShowAlpha('SeaGreen', TAlphaColorRec.SeaGreen);
  ShowAlpha('White', TAlphaColorRec.White);
  ShowAlpha('Null', TAlphaColorRec.Null);
  ShowAlpha('MedGray', TAlphaColorRec.MedGray);
  WriteLn('Alpha ', IntToHex(TAlphaColorRec.Alpha, 8), ', Null ', TAlphaColorRec.Null, ', the same ',
    TAlphaColors.Tomato = TAlphaColorRec.Tomato, ' ', TAlphaColorRec.Fuchsia = TAlphaColorRec.Magenta, ' ',
    SizeOf(TAlphaColorRec.Red), ' ', SizeOf(TAlphaColorRec.Null));
  Rec := TAlphaColorRec.Create(TAlphaColorRec.Gold);
  WriteLn('Create ', IntToHex(Rec.Color, 8), ' ', IntToHex(TAlphaColorRec.Create($80112233).Color, 8), ' R ', Rec.R,
    ' A ', Rec.A);
  Rec.R := $11;
  Rec.G := $22;
  Rec.B := $33;
  Rec.A := 0;
  WriteLn('transparent ', IntToHex(TAlphaColor(Rec), 8), ' ', SizeOf(TAlphaColorRec), ' ', SizeOf(TColorRec));
end;

procedure Dialogs;
var
  Style: TFontStyles;
begin
  WriteLn('types ', Ord(TMsgDlgType.mtWarning), ' ', Ord(TMsgDlgType.mtError), ' ', Ord(TMsgDlgType.mtInformation), ' ',
    Ord(TMsgDlgType.mtConfirmation), ' ', Ord(TMsgDlgType.mtCustom));
  WriteLn('buttons ', Ord(TMsgDlgBtn.mbYes), ' ', Ord(TMsgDlgBtn.mbOK), ' ', Ord(TMsgDlgBtn.mbAll), ' ', Ord(TMsgDlgBtn.mbYesToAll), ' ',
    Ord(TMsgDlgBtn.mbClose));
  WriteLn('results ', mrNone, ' ', mrOk, ' ', mrCancel, ' ', mrAbort, ' ', mrRetry, ' ', mrIgnore, ' ', mrYes, ' ', mrNo, ' ',
    mrClose, ' ', mrHelp, ' ', mrTryAgain, ' ', mrContinue, ' ', mrAll, ' ', mrNoToAll, ' ', mrYesToAll);
  WriteLn('mouse ', Ord(TMouseButton.mbLeft), ' ', Ord(TMouseButton.mbRight), ' ', Ord(TMouseButton.mbMiddle));
  WriteLn('cursors ', crDefault, ' ', crNone, ' ', crArrow, ' ', crCross, ' ', crIBeam, ' ', crSize, ' ', crSizeNESW, ' ',
    crSizeNS, ' ', crSizeNWSE, ' ', crSizeWE, ' ', crUpArrow, ' ', crHourGlass, ' ', crDrag, ' ', crNoDrop, ' ', crHSplit, ' ',
    crVSplit, ' ', crMultiDrag, ' ', crSQLWait, ' ', crNo, ' ', crAppStart, ' ', crHelp, ' ', crHandPoint, ' ', crSizeAll, ' ',
    Low(TCursor), ' ', High(TCursor));
  Style := [TFontStyle.fsBold, TFontStyle.fsUnderline];
  Include(Style, TFontStyle.fsStrikeOut);
  WriteLn('styles ', TFontStyle.fsBold in Style, ' ', TFontStyle.fsItalic in Style, ' ', Ord(TFontStyle.fsStrikeOut), ' ',
    Style = [TFontStyle.fsBold, TFontStyle.fsUnderline, TFontStyle.fsStrikeOut]);
end;

begin
  Colors;
  AlphaColors;
  Dialogs;
end.

(* Output:
palette 000000 000080 008000 008080 800000 800080 808000 808080 C0C0C0 0000FF 00FF00 00FFFF FF0000 FF00FF FFFF00 FFFFFF
classic C0C0C0 808080 C0DCC0 F0CAA6 F0FBFF A4A0A0, none 1FFFFFFF, default 20000000
system -16777216 FF000000 FF00000F FF000005 FF00000D FF00001E FF00001A FF000000
indexes 0 15 26 29 30 TRUE 1 4
AliceBlue FFF8F0 R 240 G 248 B 255
CornflowerBlue ED9564 R 100 G 149 B 237
DarkSlateGrey 4F4F2F R 47 G 79 B 79
LightGoldenrodYellow D2FAFA R 250 G 250 B 210
MediumSpringGreen 9AFA00 R 0 G 250 B 154
PapayaWhip D5EFFF R 255 G 239 B 213
YellowGreen 32CD9A R 154 G 205 B 50
MoneyGreen C0DCC0 R 192 G 220 B 192
LegacySkyBlue F0CAA6 R 166 G 202 B 240
same colours: TRUE FALSE TRUE TRUE TRUE
from bytes 00563412 TRUE
Coral FFFF7F50 A 255 R 255 G 127 B 80
TAlphaColors.Coral FFFF7F50 A 255 R 255 G 127 B 80
SeaGreen FF2E8B57 A 255 R 46 G 139 B 87
White FFFFFFFF A 255 R 255 G 255 B 255
Null 00000000 A 0 R 0 G 0 B 0
MedGray FFA0A0A0 A 255 R 160 G 160 B 160
Alpha FF000000, Null 0, the same TRUE TRUE 4 4
Create FFFFD700 80112233 R 255 A 255
transparent 00112233 4 4
types 0 1 2 3 4
buttons 0 2 7 9 11
results 0 1 2 3 4 5 6 7 8 9 10 11 12 13 14
mouse 0 1 2
cursors 0 -1 -2 -3 -4 -22 -6 -7 -8 -9 -10 -11 -12 -13 -14 -15 -16 -17 -18 -19 -20 -21 -22 -32768 32767
styles TRUE FALSE 3 TRUE
*)
