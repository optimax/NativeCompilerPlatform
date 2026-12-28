program UITypesBareNames;
{ System.UITypes' enumerations are all scoped, as Delphi 13's are (TO-DO-PAS "Native Pascal: System.UITypes' Older
  Enumerations Scoped"): TMsgDlgType's, TMsgDlgBtn's, TMouseButton's and TFontStyle's members named bare are E2003 on
  dcc64 37.0's lines, named through their types they are the members; the sets of buttons, mbYesNo and the others,
  are Vcl.Dialogs', not the unit's (E2003). }

{$APPTYPE CONSOLE}

uses
  System.UITypes;

var
  T: TMsgDlgType;
  B: TMsgDlgBtn;
  Buttons: TMsgDlgButtons;
  M: TMouseButton;
  S: TFontStyles;
begin
  T := TMsgDlgType.mtError;
  B := TMsgDlgBtn.mbOK;
  Buttons := mbYesNoCancel + mbOKCancel;
  M := TMouseButton.mbLeft;
  S := [TFontStyle.fsBold];
  T := mtError;
  B := mbOK;
  M := mbLeft;
  S := [fsBold];
  B := mbNo;
  if TMsgDlgBtn.mbYes in mbYesNo then
    Writeln(Ord(T), Ord(B), Ord(M), Buttons = [], S = []);
end.
