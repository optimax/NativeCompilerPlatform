program UITypesForVcl;
{ What the VCL takes of System.UITypes (TO-DO-PAS "Native Pascal: System.UITypes for the VCL"): its scoped enumerations,
  named through their types and through constants declared as the VCL's units declare them; the sets' sizes; a font's
  name as a font's data holds it; TColors and TAlphaColors, the system's colours by their Sys names; TColorRef; the id
  and vk constants. Delphi's dcc64 37.0 prints the same. }

uses
  System.UITypes;

const
  { As Vcl.Forms and Vcl.Controls declare them. }
  wsNormal = System.UITypes.TWindowState.wsNormal;
  wsMaximized = System.UITypes.TWindowState.wsMaximized;
  akLeft = System.UITypes.TAnchorKind.akLeft;
  akBottom = System.UITypes.TAnchorKind.akBottom;

type
  TFontDataLike = record
    Height: Integer;
    Pitch: TFontPitch;
    Style: TFontStylesBase;
    Charset: TFontCharset;
    Name: TFontDataName;
  end;

var
  State: TWindowState;
  Anchors: TAnchors;
  Options: TOpenOptions;
  Icons: TBorderIcons;
  Index: TImageIndex;
  ImageName: TImageName;
  FontName: TFontName;
  Data: TFontDataLike;
  Ref: TColorRef;
  Order: TTabOrder;
begin
  State := wsMaximized;
  Writeln('state: ', Ord(State), ' ', State = TWindowState.wsMaximized, ' ', Ord(wsNormal));
  Anchors := [akLeft, TAnchorKind.akTop];
  Writeln('anchors: ', akLeft in Anchors, ' ', akBottom in Anchors, ' ', SizeOf(Anchors));
  Options := [TOpenOption.ofReadOnly, TOpenOption.ofForceShowHidden];
  Writeln('options: ', Ord(High(TOpenOption)), ' ', SizeOf(Options), ' ', TOpenOption.ofForceShowHidden in Options);
  Icons := [TBorderIcon.biSystemMenu, TBorderIcon.biHelp];
  Writeln('icons: ', SizeOf(Icons), ' ', TBorderIcon.biMinimize in Icons);
  Writeln('sizes: ', SizeOf(TPageSetupDialogOptions), ' ', SizeOf(TPrintDialogOptions), ' ', SizeOf(TFontQuality), ' ',
    SizeOf(TFontCharset), ' ', SizeOf(TFontDataName), ' ', SizeOf(TFontDataLike));
  Writeln('ordinals: ', Ord(TScrollCode.scEndScroll), ' ', Ord(TCalDayOfWeek.dowLocaleDefault), ' ',
    Ord(TMsgDlgIcon.mdiShield), ' ', Ord(TMouseActivate.maNoActivateAndEat), ' ', Ord(TFontQuality.fqClearTypeNatural));
  Order := Low(TTabOrder);
  Writeln('tab order: ', Order, ' ', High(TTabOrder));
  Index := -1;
  ImageName := 'open';
  FontName := 'Segoe UI';
  Data.Name := FontName;
  Data.Pitch := TFontPitch.fpFixed;
  Data.Style := [TFontStyle.fsBold];
  Data.Charset := 1;
  Writeln('font: ', Data.Name, ' ', Length(Data.Name), ' ', Ord(Data.Pitch), ' ', TFontStyle.fsBold in Data.Style, ' ',
    Index, ' ', ImageName);
  Writeln('colors: ', TColors.Red, ' ', TColors.SysBtnFace, ' ', TColors.SysMenuHighlight, ' ', TColors.SysNone, ' ',
    TColors.SysDefault);
  Ref := TColorRef(TColors.Teal);
  Writeln('alpha: ', TAlphaColors.Red, ' ', Ref, ' ', SizeOf(Ref));
  Writeln('ids: ', idOK, ' ', idTryAgain, ' ', mrTryAgain = idTryAgain, ' ', idContinue);
  Writeln('keys: ', vkBack, ' ', vkReturn, ' ', vkEscape, ' ', vkA, ' ', vkF12, ' ', vkNumpad5, ' ', vkLShift, ' ',
    vkOem102, ' ', vkNone);
end.

(* Output:
state: 2 TRUE 0
anchors: TRUE FALSE 1
options: 21 4 TRUE
icons: 1 FALSE
sizes: 2 1 1 1 125 132
ordinals: 8 7 4 4 6
tab order: -1 32767
font: Segoe UI 8 2 TRUE -1 open
colors: 255 -16777201 -16777187 536870911 536870912
alpha: 4294901760 8421376 4
ids: 1 10 TRUE 11
keys: 8 13 27 65 123 101 160 226 255
*)
