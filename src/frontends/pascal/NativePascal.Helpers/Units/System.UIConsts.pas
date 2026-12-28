unit System.UIConsts;

{ Delphi's System.UIConsts, as far as the VCL uses it (TO-DO-PAS "Compile VCL: System.UIConsts"): the names of
  System.UITypes' colours (TColor's cl names, TAlphaColor's cla names) and cursors (TCursor's cr names) as a form's
  text gives them, each name turned into its integer and back, a value turned into text and back (a name, or else the
  number, Delphi's $ hexadecimal or Web's #RRGGBB), the names listed, and their functions registered with
  System.Classes' RegisterIntegerConsts for the streaming of components; an alpha colour made of its bytes, or of
  another's with an opacity; two alpha colours' sum and difference, an alpha colour's bytes exchanged, premultiplied
  by its alpha and back, and its hue, saturation and lightness and back (TO-DO-PAS "Native Pascal: System.UIConsts' Alpha Colour Arithmetic and HSL"); the cla
  constants. The names, their order and their values are Delphi's, since forms and
  programs name them, and the routines do what Delphi's do, as dcc64 37.0 showed them. Written for Native Pascal:
  nothing in it is copied from Delphi's run-time library. }

interface

uses
  System.UITypes, System.Classes;

const
  { The named alpha colours, as Delphi declares them here (System.UITypes declares none). }
  claAliceblue = $FFF0F8FF; claAntiquewhite = $FFFAEBD7;
  claAqua = $FF00FFFF; claAquamarine = $FF7FFFD4; claAzure = $FFF0FFFF;
  claBeige = $FFF5F5DC; claBisque = $FFFFE4C4; claBlack = $FF000000;
  claBlanchedalmond = $FFFFEBCD; claBlue = $FF0000FF;
  claBlueviolet = $FF8A2BE2; claBrown = $FFA52A2A;
  claBurlywood = $FFDEB887; claCadetblue = $FF5F9EA0;
  claChartreuse = $FF7FFF00; claChocolate = $FFD2691E;
  claCoral = $FFFF7F50; claCornflowerblue = $FF6495ED;
  claCornsilk = $FFFFF8DC; claCrimson = $FFDC143C; claCyan = $FF00FFFF;
  claDarkblue = $FF00008B; claDarkcyan = $FF008B8B;
  claDarkgoldenrod = $FFB8860B; claDarkgray = $FFA9A9A9;
  claDarkgreen = $FF006400; claDarkgrey = $FFA9A9A9;
  claDarkkhaki = $FFBDB76B; claDarkmagenta = $FF8B008B;
  claDarkolivegreen = $FF556B2F; claDarkorange = $FFFF8C00;
  claDarkorchid = $FF9932CC; claDarkred = $FF8B0000;
  claDarksalmon = $FFE9967A; claDarkseagreen = $FF8FBC8F;
  claDarkslateblue = $FF483D8B; claDarkslategray = $FF2F4F4F;
  claDarkslategrey = $FF2F4F4F; claDarkturquoise = $FF00CED1;
  claDarkviolet = $FF9400D3; claDeeppink = $FFFF1493;
  claDeepskyblue = $FF00BFFF; claDimgray = $FF696969;
  claDimgrey = $FF696969; claDodgerblue = $FF1E90FF;
  claFirebrick = $FFB22222; claFloralwhite = $FFFFFAF0;
  claForestgreen = $FF228B22; claFuchsia = $FFFF00FF;
  claGainsboro = $FFDCDCDC; claGhostwhite = $FFF8F8FF;
  claGold = $FFFFD700; claGoldenrod = $FFDAA520; claGray = $FF808080;
  claGreen = $FF008000; claGreenyellow = $FFADFF2F;
  claGrey = $FF808080; claHoneydew = $FFF0FFF0; claHotpink = $FFFF69B4;
  claIndianred = $FFCD5C5C; claIndigo = $FF4B0082;
  claIvory = $FFFFFFF0; claKhaki = $FFF0E68C; claLavender = $FFE6E6FA;
  claLavenderblush = $FFFFF0F5; claLawngreen = $FF7CFC00;
  claLemonchiffon = $FFFFFACD; claLightblue = $FFADD8E6;
  claLightcoral = $FFF08080; claLightcyan = $FFE0FFFF;
  claLightgoldenrodyellow = $FFFAFAD2; claLightgray = $FFD3D3D3;
  claLightgreen = $FF90EE90; claLightgrey = $FFD3D3D3;
  claLightpink = $FFFFB6C1; claLightsalmon = $FFFFA07A;
  claLightseagreen = $FF20B2AA; claLightskyblue = $FF87CEFA;
  claLightslategray = $FF778899; claLightslategrey = $FF778899;
  claLightsteelblue = $FFB0C4DE; claLightyellow = $FFFFFFE0;
  claLime = $FF00FF00; claLimegreen = $FF32CD32; claLinen = $FFFAF0E6;
  claMagenta = $FFFF00FF; claMaroon = $FF800000;
  claMediumaquamarine = $FF66CDAA; claMediumblue = $FF0000CD;
  claMediumorchid = $FFBA55D3; claMediumpurple = $FF9370DB;
  claMediumseagreen = $FF3CB371; claMediumslateblue = $FF7B68EE;
  claMediumspringgreen = $FF00FA9A; claMediumturquoise = $FF48D1CC;
  claMediumvioletred = $FFC71585; claMidnightblue = $FF191970;
  claMintcream = $FFF5FFFA; claMistyrose = $FFFFE4E1;
  claMoccasin = $FFFFE4B5; claNavajowhite = $FFFFDEAD;
  claNavy = $FF000080; claOldlace = $FFFDF5E6; claOlive = $FF808000;
  claOlivedrab = $FF6B8E23; claOrange = $FFFFA500;
  claOrangered = $FFFF4500; claOrchid = $FFDA70D6;
  claPalegoldenrod = $FFEEE8AA; claPalegreen = $FF98FB98;
  claPaleturquoise = $FFAFEEEE; claPalevioletred = $FFDB7093;
  claPapayawhip = $FFFFEFD5; claPeachpuff = $FFFFDAB9;
  claPeru = $FFCD853F; claPink = $FFFFC0CB; claPlum = $FFDDA0DD;
  claPowderblue = $FFB0E0E6; claPurple = $FF800080; claRed = $FFFF0000;
  claRosybrown = $FFBC8F8F; claRoyalblue = $FF4169E1;
  claSaddlebrown = $FF8B4513; claSalmon = $FFFA8072;
  claSandybrown = $FFF4A460; claSeagreen = $FF2E8B57;
  claSeashell = $FFFFF5EE; claSienna = $FFA0522D;
  claSilver = $FFC0C0C0; claSkyblue = $FF87CEEB;
  claSlateblue = $FF6A5ACD; claSlategray = $FF708090;
  claSlategrey = $FF708090; claSnow = $FFFFFAFA;
  claSpringgreen = $FF00FF7F; claSteelblue = $FF4682B4;
  claTan = $FFD2B48C; claTeal = $FF008080; claThistle = $FFD8BFD8;
  claTomato = $FFFF6347; claTurquoise = $FF40E0D0;
  claViolet = $FFEE82EE; claWheat = $FFF5DEB3; claWhite = $FFFFFFFF;
  claWhitesmoke = $FFF5F5F5; claYellow = $FFFFFF00;
  claYellowgreen = $FF9ACD32; claNull = TAlphaColor(0);

{ A cursor's name (crHandPoint) and back, its name or else its number as text and back (EConvertError for text that
  is neither), the names listed, and the two functions registered for TCursor where none is. }
function CursorToIdent(Cursor: Integer; var Ident: string): Boolean;
function IdentToCursor(const Ident: string; var Cursor: Integer): Boolean;
function CursorToString(Cursor: TCursor): string;
function StringToCursor(const S: string): TCursor;
procedure GetCursorValues(const Proc: TGetStrProc);
procedure RegisterCursorIntegerConsts;

type
  { A colour's text: its name or else Delphi's $ and eight hexadecimal digits; Delphi's form always; Web's #RRGGBB;
    Web's #RGB where each pair is one digit twice, else #RRGGBB. }
  TColorStringFormat = (csfIdent, csfDelphiHex, csfWebHex, csfWebHexTryShort);

{ A colour's name (clBtnFace) and back, its text and back (a name, a number, Delphi's $ hexadecimal or Web's #RRGGBB
  or #RGB; EConvertError for text that is none, StringToColor), the names listed, and the two functions registered for
  TColor where none is. }
function ColorToIdent(Color: Integer; var Ident: string): Boolean;
function IdentToColor(const Ident: string; var Color: Integer): Boolean;
function ColorToString(Color: TColor): string;
function ColorToStringExt(Color: TColor; Format: TColorStringFormat): string;
function TryStringToColor(const S: string; var Color: TColor): Boolean;
function StringToColor(const S: string): TColor;
procedure GetColorValues(Proc: TGetStrProc);
procedure RegisterColorIntegerConsts;

{ An alpha colour's name (claRed; x and its eight hexadecimal digits for one without a name) and back (a cl name too,
  claRed's for clRed), its text and back (the name without cla, Red, or # and its digits), the names listed without
  cla, and the two functions registered for TAlphaColor where none is. }
function AlphaColorToIdent(Color: Integer; var Ident: string): Boolean;
function IdentToAlphaColor(const Ident: string; var Color: Integer): Boolean;
function AlphaColorToString(Value: TAlphaColor): string;
function StringToAlphaColor(const Value: string): TAlphaColor;
procedure GetAlphaColorValues(Proc: TGetStrProc);
procedure RegisterAlphaColorIntegerConsts;

{ An alpha colour as a TColor, its red and blue bytes exchanged and its alpha dropped; an alpha colour of its bytes;
  and an alpha colour with its alpha scaled by an opacity below 1 (the product's integer part, kept to a byte). }
function AlphaColorToColor(const Color: TAlphaColor): TColor;
function MakeColor(R, G, B: Byte; A: Byte = $FF): TAlphaColor; overload;
function MakeColor(const C: TAlphaColor; const AOpacity: Single): TAlphaColor; overload;

{ Two alpha colours' sum, each byte's kept to $FF, and difference, each byte's kept to its low 8 bits ($00 less $01
  is $FF), alpha among them; an alpha colour with its red and blue bytes exchanged; the colour as Windows takes it,
  the colour itself; its red, green and blue multiplied by its alpha over 255, and divided by it, each the quotient's
  integer part kept to its low 8 bits (0 for an alpha of 0); as Delphi's do, as dcc64 37.0 showed them
  (TO-DO-PAS "Native Pascal: System.UIConsts' Alpha Colour Arithmetic and HSL"). }
function AppendColor(Start, Stop: TAlphaColor): TAlphaColor;
function SubtractColor(Start, Stop: TAlphaColor): TAlphaColor;
function RGBtoBGR(const C: TAlphaColor): TAlphaColor;
function CorrectColor(const C: TAlphaColor): TAlphaColor;
function PremultiplyAlpha(const C: TAlphaColor): TAlphaColor;
function UnpremultiplyAlpha(const C: TAlphaColor): TAlphaColor;

{ An opaque alpha colour of a hue, a saturation and a lightness (each 0 to 1, CSS Color 3's HSL), and an alpha
  colour's three; and an alpha colour's three changed by the deltas, the hue taken back into 0 to 1 once and the
  other two kept to it, its alpha kept. Outside 0 to 1, as dcc64 37.0 showed Delphi's: each hue of a colour's red,
  green and blue goes back into 0 to 1 once, the lightness of no saturation and a byte at the hue's far side are
  kept to 0 and 1, and every other byte keeps the low 8 bits of its rounded value (TO-DO-PAS "Native Pascal: System.UIConsts' Alpha Colour Arithmetic and HSL"). }
function HSLtoRGB(H, S, L: Single): TAlphaColor;
procedure RGBtoHSL(RGB: TAlphaColor; out H, S, L: Single);
function ChangeHSL(const C: TAlphaColor; dH, dS, dL: Single): TAlphaColor;

implementation

uses
  System.SysUtils, System.SysConst;

const
  { TColor's cl names, which Delphi declares in Vcl.Graphics (System.UITypes declares none), for the tables of names. }
  clSystemColor = $FF000000;
  clScrollBar = TColor(clSystemColor or 0);
  clBackground = TColor(clSystemColor or 1);
  clActiveCaption = TColor(clSystemColor or 2);
  clInactiveCaption = TColor(clSystemColor or 3);
  clMenu = TColor(clSystemColor or 4);
  clWindow = TColor(clSystemColor or 5);
  clWindowFrame = TColor(clSystemColor or 6);
  clMenuText = TColor(clSystemColor or 7);
  clWindowText = TColor(clSystemColor or 8);
  clCaptionText = TColor(clSystemColor or 9);
  clActiveBorder = TColor(clSystemColor or 10);
  clInactiveBorder = TColor(clSystemColor or 11);
  clAppWorkSpace = TColor(clSystemColor or 12);
  clHighlight = TColor(clSystemColor or 13);
  clHighlightText = TColor(clSystemColor or 14);
  clBtnFace = TColor(clSystemColor or 15);
  clBtnShadow = TColor(clSystemColor or 16);
  clGrayText = TColor(clSystemColor or 17);
  clBtnText = TColor(clSystemColor or 18);
  clInactiveCaptionText = TColor(clSystemColor or 19);
  clBtnHighlight = TColor(clSystemColor or 20);
  cl3DDkShadow = TColor(clSystemColor or 21);
  cl3DLight = TColor(clSystemColor or 22);
  clInfoText = TColor(clSystemColor or 23);
  clInfoBk = TColor(clSystemColor or 24);
  clHotLight = TColor(clSystemColor or 26);
  clGradientActiveCaption = TColor(clSystemColor or 27);
  clGradientInactiveCaption = TColor(clSystemColor or 28);
  clMenuHighlight = TColor(clSystemColor or 29);
  clMenuBar = TColor(clSystemColor or 30);

  clBlack = TColor($000000);
  clMaroon = TColor($000080);
  clGreen = TColor($008000);
  clOlive = TColor($008080);
  clNavy = TColor($800000);
  clPurple = TColor($800080);
  clTeal = TColor($808000);
  clGray = TColor($808080);
  clSilver = TColor($C0C0C0);
  clRed = TColor($0000FF);
  clLime = TColor($00FF00);
  clYellow = TColor($00FFFF);
  clBlue = TColor($FF0000);
  clFuchsia = TColor($FF00FF);
  clAqua = TColor($FFFF00);
  clLtGray = TColor($C0C0C0);
  clDkGray = TColor($808080);
  clWhite = TColor($FFFFFF);
  clMoneyGreen = TColor($C0DCC0);
  clSkyBlue = TColor($F0CAA6);
  clCream = TColor($F0FBFF);
  clMedGray = TColor($A4A0A0);
  clNone = TColor($1FFFFFFF);
  clDefault = TColor($20000000);

const
  { TCursor's names. crSize, the older name of crSizeAll's cursor, is last: crSizeAll is a cursor's name, and the
    names listed are those before it. }
  CursorNames: array[0..21] of TIdentMapEntry = (
    (Value: crDefault; Name: 'crDefault'), (Value: crArrow; Name: 'crArrow'), (Value: crCross; Name: 'crCross'),
    (Value: crIBeam; Name: 'crIBeam'), (Value: crSizeNESW; Name: 'crSizeNESW'), (Value: crSizeNS; Name: 'crSizeNS'),
    (Value: crSizeNWSE; Name: 'crSizeNWSE'), (Value: crSizeWE; Name: 'crSizeWE'), (Value: crUpArrow; Name: 'crUpArrow'),
    (Value: crHourGlass; Name: 'crHourGlass'), (Value: crDrag; Name: 'crDrag'), (Value: crNoDrop; Name: 'crNoDrop'),
    (Value: crHSplit; Name: 'crHSplit'), (Value: crVSplit; Name: 'crVSplit'), (Value: crMultiDrag; Name: 'crMultiDrag'),
    (Value: crSQLWait; Name: 'crSQLWait'), (Value: crNo; Name: 'crNo'), (Value: crAppStart; Name: 'crAppStart'),
    (Value: crHelp; Name: 'crHelp'), (Value: crHandPoint; Name: 'crHandPoint'), (Value: crSizeAll; Name: 'crSizeAll'),
    (Value: crSize; Name: 'crSize')
  );
  ListedCursors = 21;

  { TColor's names and TAlphaColor's. The first name of a value is the value's (clAqua's before clCyan's), and the
    names are listed in this order, as forms and colour boxes show them. }
  ColorNames: array[0..185] of TIdentMapEntry = (
    { Windows' sixteen colours of the VGA palette }
    (Value: clBlack; Name: 'clBlack'), (Value: clMaroon; Name: 'clMaroon'), (Value: clGreen; Name: 'clGreen'),
    (Value: clOlive; Name: 'clOlive'), (Value: clNavy; Name: 'clNavy'), (Value: clPurple; Name: 'clPurple'),
    (Value: clTeal; Name: 'clTeal'), (Value: clGray; Name: 'clGray'), (Value: clSilver; Name: 'clSilver'),
    (Value: clRed; Name: 'clRed'), (Value: clLime; Name: 'clLime'), (Value: clYellow; Name: 'clYellow'),
    (Value: clBlue; Name: 'clBlue'), (Value: clFuchsia; Name: 'clFuchsia'), (Value: clAqua; Name: 'clAqua'),
    (Value: clWhite; Name: 'clWhite'),
    { Windows' four classic colours beside them (clSkyBlue is LegacySkyBlue, not CSS's SkyBlue) }
    (Value: clMoneyGreen; Name: 'clMoneyGreen'), (Value: clSkyBlue; Name: 'clSkyBlue'),
    (Value: clCream; Name: 'clCream'), (Value: clMedGray; Name: 'clMedGray'),
    { the system's colours, GetSysColor's, with no colour (clNone) and the default (clDefault) }
    (Value: clActiveBorder; Name: 'clActiveBorder'), (Value: clActiveCaption; Name: 'clActiveCaption'),
    (Value: clAppWorkSpace; Name: 'clAppWorkSpace'), (Value: clBackground; Name: 'clBackground'),
    (Value: clBtnFace; Name: 'clBtnFace'), (Value: clBtnHighlight; Name: 'clBtnHighlight'),
    (Value: clBtnShadow; Name: 'clBtnShadow'), (Value: clBtnText; Name: 'clBtnText'),
    (Value: clCaptionText; Name: 'clCaptionText'), (Value: clDefault; Name: 'clDefault'),
    (Value: clGradientActiveCaption; Name: 'clGradientActiveCaption'),
    (Value: clGradientInactiveCaption; Name: 'clGradientInactiveCaption'), (Value: clGrayText; Name: 'clGrayText'),
    (Value: clHighlight; Name: 'clHighlight'), (Value: clHighlightText; Name: 'clHighlightText'),
    (Value: clHotLight; Name: 'clHotLight'), (Value: clInactiveBorder; Name: 'clInactiveBorder'),
    (Value: clInactiveCaption; Name: 'clInactiveCaption'),
    (Value: clInactiveCaptionText; Name: 'clInactiveCaptionText'), (Value: clInfoBk; Name: 'clInfoBk'),
    (Value: clInfoText; Name: 'clInfoText'), (Value: clMenu; Name: 'clMenu'), (Value: clMenuBar; Name: 'clMenuBar'),
    (Value: clMenuHighlight; Name: 'clMenuHighlight'), (Value: clMenuText; Name: 'clMenuText'),
    (Value: clNone; Name: 'clNone'), (Value: clScrollBar; Name: 'clScrollBar'),
    (Value: cl3DDkShadow; Name: 'cl3DDkShadow'), (Value: cl3DLight; Name: 'cl3DLight'),
    (Value: clWindow; Name: 'clWindow'), (Value: clWindowFrame; Name: 'clWindowFrame'),
    (Value: clWindowText; Name: 'clWindowText'),
    { CSS's and X11's named colours, by TColorRec's names, with Windows' classic grey ones and Null among them }
    (Value: TColorRec.Aliceblue; Name: 'clAliceblue'), (Value: TColorRec.Antiquewhite; Name: 'clAntiquewhite'),
    (Value: TColorRec.Aquamarine; Name: 'clAquamarine'), (Value: TColorRec.Azure; Name: 'clAzure'),
    (Value: TColorRec.Beige; Name: 'clBeige'), (Value: TColorRec.Bisque; Name: 'clBisque'),
    (Value: TColorRec.Blanchedalmond; Name: 'clBlanchedalmond'), (Value: TColorRec.Blueviolet; Name: 'clBlueviolet'),
    (Value: TColorRec.Brown; Name: 'clBrown'), (Value: TColorRec.Burlywood; Name: 'clBurlywood'),
    (Value: TColorRec.Cadetblue; Name: 'clCadetblue'), (Value: TColorRec.Chartreuse; Name: 'clChartreuse'),
    (Value: TColorRec.Chocolate; Name: 'clChocolate'), (Value: TColorRec.Coral; Name: 'clCoral'),
    (Value: TColorRec.Cornflowerblue; Name: 'clCornflowerblue'), (Value: TColorRec.Cornsilk; Name: 'clCornsilk'),
    (Value: TColorRec.Crimson; Name: 'clCrimson'), (Value: TColorRec.Cyan; Name: 'clCyan'),
    (Value: TColorRec.Darkblue; Name: 'clDarkblue'), (Value: TColorRec.Darkcyan; Name: 'clDarkcyan'),
    (Value: TColorRec.Darkgoldenrod; Name: 'clDarkgoldenrod'), (Value: TColorRec.Darkgray; Name: 'clDarkgray'),
    (Value: TColorRec.Darkgreen; Name: 'clDarkgreen'), (Value: TColorRec.Darkgrey; Name: 'clDarkgrey'),
    (Value: TColorRec.Darkkhaki; Name: 'clDarkkhaki'), (Value: TColorRec.Darkmagenta; Name: 'clDarkmagenta'),
    (Value: TColorRec.Darkolivegreen; Name: 'clDarkolivegreen'), (Value: TColorRec.Darkorange; Name: 'clDarkorange'),
    (Value: TColorRec.Darkorchid; Name: 'clDarkorchid'), (Value: TColorRec.Darkred; Name: 'clDarkred'),
    (Value: TColorRec.Darksalmon; Name: 'clDarksalmon'), (Value: TColorRec.Darkseagreen; Name: 'clDarkseagreen'),
    (Value: TColorRec.Darkslateblue; Name: 'clDarkslateblue'),
    (Value: TColorRec.Darkslategray; Name: 'clDarkslategray'),
    (Value: TColorRec.Darkslategrey; Name: 'clDarkslategrey'),
    (Value: TColorRec.Darkturquoise; Name: 'clDarkturquoise'), (Value: TColorRec.Darkviolet; Name: 'clDarkviolet'),
    (Value: TColorRec.Deeppink; Name: 'clDeeppink'), (Value: TColorRec.Deepskyblue; Name: 'clDeepskyblue'),
    (Value: TColorRec.Dimgray; Name: 'clDimgray'), (Value: TColorRec.Dimgrey; Name: 'clDimgrey'),
    (Value: TColorRec.Dodgerblue; Name: 'clDodgerblue'), (Value: TColorRec.Firebrick; Name: 'clFirebrick'),
    (Value: TColorRec.Floralwhite; Name: 'clFloralwhite'), (Value: TColorRec.Forestgreen; Name: 'clForestgreen'),
    (Value: TColorRec.Gainsboro; Name: 'clGainsboro'), (Value: TColorRec.Ghostwhite; Name: 'clGhostwhite'),
    (Value: TColorRec.Gold; Name: 'clGold'), (Value: TColorRec.Goldenrod; Name: 'clGoldenrod'),
    (Value: TColorRec.Greenyellow; Name: 'clGreenyellow'), (Value: TColorRec.Grey; Name: 'clGrey'),
    (Value: TColorRec.Honeydew; Name: 'clHoneydew'), (Value: TColorRec.Hotpink; Name: 'clHotpink'),
    (Value: TColorRec.Indianred; Name: 'clIndianred'), (Value: TColorRec.Indigo; Name: 'clIndigo'),
    (Value: TColorRec.Ivory; Name: 'clIvory'), (Value: TColorRec.Khaki; Name: 'clKhaki'),
    (Value: TColorRec.Lavender; Name: 'clLavender'), (Value: TColorRec.Lavenderblush; Name: 'clLavenderblush'),
    (Value: TColorRec.Lawngreen; Name: 'clLawngreen'), (Value: TColorRec.Lemonchiffon; Name: 'clLemonchiffon'),
    (Value: TColorRec.Lightblue; Name: 'clLightblue'), (Value: TColorRec.Lightcoral; Name: 'clLightcoral'),
    (Value: TColorRec.Lightcyan; Name: 'clLightcyan'),
    (Value: TColorRec.Lightgoldenrodyellow; Name: 'clLightgoldenrodyellow'),
    (Value: TColorRec.Lightgray; Name: 'clLightgray'), (Value: TColorRec.Lightgreen; Name: 'clLightgreen'),
    (Value: TColorRec.Lightgrey; Name: 'clLightgrey'), (Value: TColorRec.Lightpink; Name: 'clLightpink'),
    (Value: TColorRec.Lightsalmon; Name: 'clLightsalmon'), (Value: TColorRec.Lightseagreen; Name: 'clLightseagreen'),
    (Value: TColorRec.Lightskyblue; Name: 'clLightskyblue'),
    (Value: TColorRec.Lightslategray; Name: 'clLightslategray'),
    (Value: TColorRec.Lightslategrey; Name: 'clLightslategrey'),
    (Value: TColorRec.Lightsteelblue; Name: 'clLightsteelblue'),
    (Value: TColorRec.Lightyellow; Name: 'clLightyellow'), (Value: clLtGray; Name: 'clLtGray'),
    (Value: clDkGray; Name: 'clDkGray'), (Value: TColorRec.LegacySkyBlue; Name: 'clLegacySkyBlue'),
    (Value: TColorRec.Limegreen; Name: 'clLimegreen'), (Value: TColorRec.Linen; Name: 'clLinen'),
    (Value: TColorRec.Magenta; Name: 'clMagenta'), (Value: TColorRec.Mediumaquamarine; Name: 'clMediumaquamarine'),
    (Value: TColorRec.Mediumblue; Name: 'clMediumblue'), (Value: TColorRec.Mediumorchid; Name: 'clMediumorchid'),
    (Value: TColorRec.Mediumpurple; Name: 'clMediumpurple'),
    (Value: TColorRec.Mediumseagreen; Name: 'clMediumseagreen'),
    (Value: TColorRec.Mediumslateblue; Name: 'clMediumslateblue'),
    (Value: TColorRec.Mediumspringgreen; Name: 'clMediumspringgreen'),
    (Value: TColorRec.Mediumturquoise; Name: 'clMediumturquoise'),
    (Value: TColorRec.Mediumvioletred; Name: 'clMediumvioletred'),
    (Value: TColorRec.Midnightblue; Name: 'clMidnightblue'), (Value: TColorRec.Mintcream; Name: 'clMintcream'),
    (Value: TColorRec.Mistyrose; Name: 'clMistyrose'), (Value: TColorRec.Moccasin; Name: 'clMoccasin'),
    (Value: TColorRec.Navajowhite; Name: 'clNavajowhite'), (Value: TColorRec.Oldlace; Name: 'clOldlace'),
    (Value: TColorRec.Olivedrab; Name: 'clOlivedrab'), (Value: TColorRec.Orange; Name: 'clOrange'),
    (Value: TColorRec.Orangered; Name: 'clOrangered'), (Value: TColorRec.Orchid; Name: 'clOrchid'),
    (Value: TColorRec.Palegoldenrod; Name: 'clPalegoldenrod'), (Value: TColorRec.Palegreen; Name: 'clPalegreen'),
    (Value: TColorRec.Paleturquoise; Name: 'clPaleturquoise'),
    (Value: TColorRec.Palevioletred; Name: 'clPalevioletred'), (Value: TColorRec.Papayawhip; Name: 'clPapayawhip'),
    (Value: TColorRec.Peachpuff; Name: 'clPeachpuff'), (Value: TColorRec.Peru; Name: 'clPeru'),
    (Value: TColorRec.Pink; Name: 'clPink'), (Value: TColorRec.Plum; Name: 'clPlum'),
    (Value: TColorRec.Powderblue; Name: 'clPowderblue'), (Value: TColorRec.Rosybrown; Name: 'clRosybrown'),
    (Value: TColorRec.Royalblue; Name: 'clRoyalblue'), (Value: TColorRec.Saddlebrown; Name: 'clSaddlebrown'),
    (Value: TColorRec.Salmon; Name: 'clSalmon'), (Value: TColorRec.Sandybrown; Name: 'clSandybrown'),
    (Value: TColorRec.Seagreen; Name: 'clSeagreen'), (Value: TColorRec.Seashell; Name: 'clSeashell'),
    (Value: TColorRec.Sienna; Name: 'clSienna'), (Value: TColorRec.Slateblue; Name: 'clSlateblue'),
    (Value: TColorRec.Slategray; Name: 'clSlategray'), (Value: TColorRec.Slategrey; Name: 'clSlategrey'),
    (Value: TColorRec.Snow; Name: 'clSnow'), (Value: TColorRec.Springgreen; Name: 'clSpringgreen'),
    (Value: TColorRec.Steelblue; Name: 'clSteelblue'), (Value: TColorRec.Tan; Name: 'clTan'),
    (Value: TColorRec.Thistle; Name: 'clThistle'), (Value: TColorRec.Tomato; Name: 'clTomato'),
    (Value: TColorRec.Turquoise; Name: 'clTurquoise'), (Value: TColorRec.Violet; Name: 'clViolet'),
    (Value: TColorRec.Wheat; Name: 'clWheat'), (Value: TColorRec.Whitesmoke; Name: 'clWhitesmoke'),
    (Value: TColorRec.Yellowgreen; Name: 'clYellowgreen'), (Value: TColorRec.Null; Name: 'clNull')
  );

  AlphaColorNames: array[0..147] of TIdentMapEntry = (
    (Value: Integer(claAliceblue); Name: 'claAliceblue'), (Value: Integer(claAntiquewhite); Name: 'claAntiquewhite'),
    (Value: Integer(claAqua); Name: 'claAqua'), (Value: Integer(claAquamarine); Name: 'claAquamarine'),
    (Value: Integer(claAzure); Name: 'claAzure'), (Value: Integer(claBeige); Name: 'claBeige'),
    (Value: Integer(claBisque); Name: 'claBisque'), (Value: Integer(claBlack); Name: 'claBlack'),
    (Value: Integer(claBlanchedalmond); Name: 'claBlanchedalmond'), (Value: Integer(claBlue); Name: 'claBlue'),
    (Value: Integer(claBlueviolet); Name: 'claBlueviolet'), (Value: Integer(claBrown); Name: 'claBrown'),
    (Value: Integer(claBurlywood); Name: 'claBurlywood'), (Value: Integer(claCadetblue); Name: 'claCadetblue'),
    (Value: Integer(claChartreuse); Name: 'claChartreuse'), (Value: Integer(claChocolate); Name: 'claChocolate'),
    (Value: Integer(claCoral); Name: 'claCoral'), (Value: Integer(claCornflowerblue); Name: 'claCornflowerblue'),
    (Value: Integer(claCornsilk); Name: 'claCornsilk'), (Value: Integer(claCrimson); Name: 'claCrimson'),
    (Value: Integer(claCyan); Name: 'claCyan'), (Value: Integer(claDarkblue); Name: 'claDarkblue'),
    (Value: Integer(claDarkcyan); Name: 'claDarkcyan'), (Value: Integer(claDarkgoldenrod); Name: 'claDarkgoldenrod'),
    (Value: Integer(claDarkgray); Name: 'claDarkgray'), (Value: Integer(claDarkgreen); Name: 'claDarkgreen'),
    (Value: Integer(claDarkgrey); Name: 'claDarkgrey'), (Value: Integer(claDarkkhaki); Name: 'claDarkkhaki'),
    (Value: Integer(claDarkmagenta); Name: 'claDarkmagenta'),
    (Value: Integer(claDarkolivegreen); Name: 'claDarkolivegreen'),
    (Value: Integer(claDarkorange); Name: 'claDarkorange'), (Value: Integer(claDarkorchid); Name: 'claDarkorchid'),
    (Value: Integer(claDarkred); Name: 'claDarkred'), (Value: Integer(claDarksalmon); Name: 'claDarksalmon'),
    (Value: Integer(claDarkseagreen); Name: 'claDarkseagreen'),
    (Value: Integer(claDarkslateblue); Name: 'claDarkslateblue'),
    (Value: Integer(claDarkslategray); Name: 'claDarkslategray'),
    (Value: Integer(claDarkslategrey); Name: 'claDarkslategrey'),
    (Value: Integer(claDarkturquoise); Name: 'claDarkturquoise'),
    (Value: Integer(claDarkviolet); Name: 'claDarkviolet'), (Value: Integer(claDeeppink); Name: 'claDeeppink'),
    (Value: Integer(claDeepskyblue); Name: 'claDeepskyblue'), (Value: Integer(claDimgray); Name: 'claDimgray'),
    (Value: Integer(claDimgrey); Name: 'claDimgrey'), (Value: Integer(claDodgerblue); Name: 'claDodgerblue'),
    (Value: Integer(claFirebrick); Name: 'claFirebrick'), (Value: Integer(claFloralwhite); Name: 'claFloralwhite'),
    (Value: Integer(claForestgreen); Name: 'claForestgreen'), (Value: Integer(claFuchsia); Name: 'claFuchsia'),
    (Value: Integer(claGainsboro); Name: 'claGainsboro'), (Value: Integer(claGhostwhite); Name: 'claGhostwhite'),
    (Value: Integer(claGold); Name: 'claGold'), (Value: Integer(claGoldenrod); Name: 'claGoldenrod'),
    (Value: Integer(claGray); Name: 'claGray'), (Value: Integer(claGreen); Name: 'claGreen'),
    (Value: Integer(claGreenyellow); Name: 'claGreenyellow'), (Value: Integer(claGrey); Name: 'claGrey'),
    (Value: Integer(claHoneydew); Name: 'claHoneydew'), (Value: Integer(claHotpink); Name: 'claHotpink'),
    (Value: Integer(claIndianred); Name: 'claIndianred'), (Value: Integer(claIndigo); Name: 'claIndigo'),
    (Value: Integer(claIvory); Name: 'claIvory'), (Value: Integer(claKhaki); Name: 'claKhaki'),
    (Value: Integer(claLavender); Name: 'claLavender'), (Value: Integer(claLavenderblush); Name: 'claLavenderblush'),
    (Value: Integer(claLawngreen); Name: 'claLawngreen'), (Value: Integer(claLemonchiffon); Name: 'claLemonchiffon'),
    (Value: Integer(claLightblue); Name: 'claLightblue'), (Value: Integer(claLightcoral); Name: 'claLightcoral'),
    (Value: Integer(claLightcyan); Name: 'claLightcyan'),
    (Value: Integer(claLightgoldenrodyellow); Name: 'claLightgoldenrodyellow'),
    (Value: Integer(claLightgray); Name: 'claLightgray'), (Value: Integer(claLightgreen); Name: 'claLightgreen'),
    (Value: Integer(claLightgrey); Name: 'claLightgrey'), (Value: Integer(claLightpink); Name: 'claLightpink'),
    (Value: Integer(claLightsalmon); Name: 'claLightsalmon'),
    (Value: Integer(claLightseagreen); Name: 'claLightseagreen'),
    (Value: Integer(claLightskyblue); Name: 'claLightskyblue'),
    (Value: Integer(claLightslategray); Name: 'claLightslategray'),
    (Value: Integer(claLightslategrey); Name: 'claLightslategrey'),
    (Value: Integer(claLightsteelblue); Name: 'claLightsteelblue'),
    (Value: Integer(claLightyellow); Name: 'claLightyellow'), (Value: Integer(claLime); Name: 'claLime'),
    (Value: Integer(claLimegreen); Name: 'claLimegreen'), (Value: Integer(claLinen); Name: 'claLinen'),
    (Value: Integer(claMagenta); Name: 'claMagenta'), (Value: Integer(claMaroon); Name: 'claMaroon'),
    (Value: Integer(claMediumaquamarine); Name: 'claMediumaquamarine'),
    (Value: Integer(claMediumblue); Name: 'claMediumblue'),
    (Value: Integer(claMediumorchid); Name: 'claMediumorchid'),
    (Value: Integer(claMediumpurple); Name: 'claMediumpurple'),
    (Value: Integer(claMediumseagreen); Name: 'claMediumseagreen'),
    (Value: Integer(claMediumslateblue); Name: 'claMediumslateblue'),
    (Value: Integer(claMediumspringgreen); Name: 'claMediumspringgreen'),
    (Value: Integer(claMediumturquoise); Name: 'claMediumturquoise'),
    (Value: Integer(claMediumvioletred); Name: 'claMediumvioletred'),
    (Value: Integer(claMidnightblue); Name: 'claMidnightblue'), (Value: Integer(claMintcream); Name: 'claMintcream'),
    (Value: Integer(claMistyrose); Name: 'claMistyrose'), (Value: Integer(claMoccasin); Name: 'claMoccasin'),
    (Value: Integer(claNavajowhite); Name: 'claNavajowhite'), (Value: Integer(claNavy); Name: 'claNavy'),
    (Value: Integer(claOldlace); Name: 'claOldlace'), (Value: Integer(claOlive); Name: 'claOlive'),
    (Value: Integer(claOlivedrab); Name: 'claOlivedrab'), (Value: Integer(claOrange); Name: 'claOrange'),
    (Value: Integer(claOrangered); Name: 'claOrangered'), (Value: Integer(claOrchid); Name: 'claOrchid'),
    (Value: Integer(claPalegoldenrod); Name: 'claPalegoldenrod'),
    (Value: Integer(claPalegreen); Name: 'claPalegreen'),
    (Value: Integer(claPaleturquoise); Name: 'claPaleturquoise'),
    (Value: Integer(claPalevioletred); Name: 'claPalevioletred'),
    (Value: Integer(claPapayawhip); Name: 'claPapayawhip'), (Value: Integer(claPeachpuff); Name: 'claPeachpuff'),
    (Value: Integer(claPeru); Name: 'claPeru'), (Value: Integer(claPink); Name: 'claPink'),
    (Value: Integer(claPlum); Name: 'claPlum'), (Value: Integer(claPowderblue); Name: 'claPowderblue'),
    (Value: Integer(claPurple); Name: 'claPurple'), (Value: Integer(claRed); Name: 'claRed'),
    (Value: Integer(claRosybrown); Name: 'claRosybrown'), (Value: Integer(claRoyalblue); Name: 'claRoyalblue'),
    (Value: Integer(claSaddlebrown); Name: 'claSaddlebrown'), (Value: Integer(claSalmon); Name: 'claSalmon'),
    (Value: Integer(claSandybrown); Name: 'claSandybrown'), (Value: Integer(claSeagreen); Name: 'claSeagreen'),
    (Value: Integer(claSeashell); Name: 'claSeashell'), (Value: Integer(claSienna); Name: 'claSienna'),
    (Value: Integer(claSilver); Name: 'claSilver'), (Value: Integer(claSkyblue); Name: 'claSkyblue'),
    (Value: Integer(claSlateblue); Name: 'claSlateblue'), (Value: Integer(claSlategray); Name: 'claSlategray'),
    (Value: Integer(claSlategrey); Name: 'claSlategrey'), (Value: Integer(claSnow); Name: 'claSnow'),
    (Value: Integer(claSpringgreen); Name: 'claSpringgreen'), (Value: Integer(claSteelblue); Name: 'claSteelblue'),
    (Value: Integer(claTan); Name: 'claTan'), (Value: Integer(claTeal); Name: 'claTeal'),
    (Value: Integer(claThistle); Name: 'claThistle'), (Value: Integer(claTomato); Name: 'claTomato'),
    (Value: Integer(claTurquoise); Name: 'claTurquoise'), (Value: Integer(claViolet); Name: 'claViolet'),
    (Value: Integer(claWheat); Name: 'claWheat'), (Value: Integer(claWhite); Name: 'claWhite'),
    (Value: Integer(claWhitesmoke); Name: 'claWhitesmoke'), (Value: Integer(claYellow); Name: 'claYellow'),
    (Value: Integer(claYellowgreen); Name: 'claYellowgreen'), (Value: Integer(claNull); Name: 'claNull')
  );

{ Cursors }

function CursorToIdent(Cursor: Integer; var Ident: string): Boolean;
begin
  Result := IntToIdent(Cursor, Ident, CursorNames);
end;

function IdentToCursor(const Ident: string; var Cursor: Integer): Boolean;
begin
  Result := IdentToInt(Ident, Cursor, CursorNames);
end;

function CursorToString(Cursor: TCursor): string;
begin
  if not CursorToIdent(Cursor, Result) then
    Result := IntToStr(Cursor);
end;

function StringToCursor(const S: string): TCursor;
var
  Cursor: Integer;
begin
  if not IdentToCursor(S, Cursor) then
    Cursor := StrToInt(S);
  Result := Cursor;
end;

procedure GetCursorValues(const Proc: TGetStrProc);
var
  I: Integer;
begin
  for I := 0 to ListedCursors - 1 do
    Proc(CursorNames[I].Name);
end;

procedure RegisterCursorIntegerConsts;
begin
  if not Assigned(FindIntToIdent(TypeInfo(TCursor))) then
    RegisterIntegerConsts(TypeInfo(TCursor), IdentToCursor, CursorToIdent);
end;

{ Colours }

function ColorToIdent(Color: Integer; var Ident: string): Boolean;
begin
  Result := IntToIdent(Color, Ident, ColorNames);
end;

function IdentToColor(const Ident: string; var Color: Integer): Boolean;
begin
  Result := IdentToInt(Ident, Color, ColorNames);
end;

function ColorToString(Color: TColor): string;
begin
  if not ColorToIdent(Color, Result) then
    Result := '$' + IntToHex(Color, 8);
end;

function ColorToStringExt(Color: TColor; Format: TColorStringFormat): string;
var
  Digits: string;
begin
  case Format of
    csfIdent:
      Result := ColorToString(Color);
    csfDelphiHex:
      Result := '$' + IntToHex(Color, 8);
  else
    { The colour's hexadecimal digits, six or more, read as pairs from the first, the third pair first: red, green
      and blue of a plain colour; a system colour's, or another's with bits above blue, are its first three pairs so
      reversed too, as Delphi's. }
    Digits := IntToHex(Color, 6);
    Result := Copy(Digits, 5, 2) + Copy(Digits, 3, 2) + Copy(Digits, 1, 2);
    if (Format = csfWebHexTryShort) and (Result[1] = Result[2]) and (Result[3] = Result[4]) and (Result[5] = Result[6]) then
      Result := Result[1] + Result[3] + Result[5];
    Result := '#' + Result;
  end;
end;

{ A hexadecimal digit's value, -1 for another character. }
function HexDigit(C: Char): Integer;
begin
  case C of
    '0'..'9': Result := Ord(C) - Ord('0');
    'A'..'F': Result := Ord(C) - Ord('A') + 10;
    'a'..'f': Result := Ord(C) - Ord('a') + 10;
  else
    Result := -1;
  end;
end;

{ Web's #RRGGBB, or #RGB of each digit twice, as a TColor of red in its low byte: the pairs taken in order, each into
  its byte, so that where one is not two hexadecimal digits the colour holds those before it and the result is False. }
function TryWebColor(const S: string; var Color: Integer): Boolean;
var
  Part, First, Second, Index, Step: Integer;
begin
  Color := 0;
  if Length(S) = 4 then
    Step := 1
  else
    Step := 2;
  Index := 2;
  for Part := 0 to 2 do
  begin
    First := HexDigit(S[Index]);
    Second := HexDigit(S[Index + Step - 1]);
    if (First < 0) or (Second < 0) then
      Exit(False);
    Color := Color or ((First * 16 + Second) shl (8 * Part));
    Inc(Index, Step);
  end;
  Result := True;
end;

function TryStringToColor(const S: string; var Color: TColor): Boolean;
var
  Value, Code: Integer;
begin
  if IdentToColor(S, Value) then
    Result := True
  else if (S <> '') and (S[1] = '#') and ((Length(S) = 4) or (Length(S) = 7)) then
    Result := TryWebColor(S, Value)
  else
  begin
    { A number as Val reads it, the value it read before an error kept, as Delphi's. }
    Val(S, Value, Code);
    Result := Code = 0;
  end;
  Color := Value;
end;

function StringToColor(const S: string): TColor;
const
  WebColor = 'Web';
  DelphiColor = 'Delphi';
begin
  if not TryStringToColor(S, Result) then
    if (S <> '') and (S[1] = '#') then
      raise EConvertError.CreateFmt(SInvalidColor, [S, WebColor])
    else
      raise EConvertError.CreateFmt(SInvalidColor, [S, DelphiColor]);
end;

procedure GetColorValues(Proc: TGetStrProc);
var
  I: Integer;
begin
  for I := Low(ColorNames) to High(ColorNames) do
    Proc(ColorNames[I].Name);
end;

procedure RegisterColorIntegerConsts;
begin
  if not Assigned(FindIntToIdent(TypeInfo(TColor))) then
    RegisterIntegerConsts(TypeInfo(TColor), IdentToColor, ColorToIdent);
end;

{ Alpha colours }

const
  { The prefix of an alpha colour's name, which its text leaves out. }
  AlphaPrefix = 'cla';

function AlphaColorToIdent(Color: Integer; var Ident: string): Boolean;
begin
  if not IntToIdent(Color, Ident, AlphaColorNames) then
    Ident := 'x' + IntToHex(Color, 8);
  Result := True;
end;

function IdentToAlphaColor(const Ident: string; var Color: Integer): Boolean;
begin
  Result := IdentToInt(Ident, Color, AlphaColorNames);
  if Result then
    Exit;
  { A TColor's name, clRed, names the alpha colour of the name, claRed. }
  if SameText(Copy(Ident, 1, 2), 'cl') then
    Exit(IdentToInt(AlphaPrefix + Copy(Ident, 3, MaxInt), Color, AlphaColorNames));
  { x and hexadecimal digits, AlphaColorToIdent's name of a colour without one: its low 32 bits, EConvertError for
    what is no 64-bit number. }
  if (Ident <> '') and (Ident[1] = 'x') then
  begin
    Color := Integer(StrToInt64('$' + Copy(Ident, 2, MaxInt)));
    Result := True;
  end;
end;

function AlphaColorToString(Value: TAlphaColor): string;
begin
  if IntToIdent(Integer(Value), Result, AlphaColorNames) then
    Result := Copy(Result, Length(AlphaPrefix) + 1, MaxInt)
  else
    Result := '#' + IntToHex(Value, 8);
end;

function StringToAlphaColor(const Value: string): TAlphaColor;
var
  Color: Integer;
  Text: string;
begin
  if IdentToAlphaColor(AlphaPrefix + Value, Color) or IdentToAlphaColor(Value, Color) then
    Exit(TAlphaColor(Color));
  { A number, # for $, its low 32 bits; EConvertError for what is no 64-bit number. }
  Text := Value;
  if (Text <> '') and (Text[1] = '#') then
    Text[1] := '$';
  Result := TAlphaColor(StrToInt64(Text));
end;

procedure GetAlphaColorValues(Proc: TGetStrProc);
var
  I: Integer;
begin
  for I := Low(AlphaColorNames) to High(AlphaColorNames) do
    Proc(Copy(AlphaColorNames[I].Name, Length(AlphaPrefix) + 1, MaxInt));
end;

procedure RegisterAlphaColorIntegerConsts;
begin
  if not Assigned(FindIntToIdent(TypeInfo(TAlphaColor))) then
    RegisterIntegerConsts(TypeInfo(TAlphaColor), IdentToAlphaColor, AlphaColorToIdent);
end;

function AlphaColorToColor(const Color: TAlphaColor): TColor;
begin
  Result := TColor(((Color shr 16) and $FF) or (Color and $FF00) or ((Color and $FF) shl 16));
end;

function MakeColor(R, G, B: Byte; A: Byte): TAlphaColor;
begin
  Result := (TAlphaColor(A) shl 24) or (TAlphaColor(R) shl 16) or (TAlphaColor(G) shl 8) or B;
end;

function MakeColor(const C: TAlphaColor; const AOpacity: Single): TAlphaColor;
begin
  Result := C;
  if AOpacity < 1 then
    Result := (C and $00FFFFFF) or (TAlphaColor(Byte(Trunc((C shr 24) * AOpacity))) shl 24);
end;

function AppendColor(Start, Stop: TAlphaColor): TAlphaColor;
var
  Shift: Integer;
  Sum: Cardinal;
begin
  Result := 0;
  Shift := 0;
  while Shift < 32 do
  begin
    Sum := ((Start shr Shift) and $FF) + ((Stop shr Shift) and $FF);
    if Sum > $FF then
      Sum := $FF;
    Result := Result or (Sum shl Shift);
    Inc(Shift, 8);
  end;
end;

function SubtractColor(Start, Stop: TAlphaColor): TAlphaColor;
var
  Shift: Integer;
begin
  Result := 0;
  Shift := 0;
  while Shift < 32 do
  begin
    Result := Result or (((((Start shr Shift) and $FF) - ((Stop shr Shift) and $FF)) and $FF) shl Shift);
    Inc(Shift, 8);
  end;
end;

function RGBtoBGR(const C: TAlphaColor): TAlphaColor;
begin
  Result := (C and $FF00FF00) or ((C shr 16) and $FF) or ((C and $FF) shl 16);
end;

function CorrectColor(const C: TAlphaColor): TAlphaColor;
begin
  Result := C;
end;

{ The opacity is a Double, alpha over 255, and each byte's product or quotient a Double, as dcc64 37.0's are: the
  same integer parts at every alpha and byte. }
function PremultiplyAlpha(const C: TAlphaColor): TAlphaColor;
var
  Opacity: Double;
  Shift: Integer;
begin
  Opacity := (C shr 24) / $FF;
  Result := C and $FF000000;
  Shift := 0;
  while Shift < 24 do
  begin
    Result := Result or ((Cardinal(Trunc(((C shr Shift) and $FF) * Opacity)) and $FF) shl Shift);
    Inc(Shift, 8);
  end;
end;

function UnpremultiplyAlpha(const C: TAlphaColor): TAlphaColor;
var
  Opacity: Double;
  Shift: Integer;
begin
  if C shr 24 = 0 then
    Exit(0);
  Opacity := (C shr 24) / $FF;
  Result := C and $FF000000;
  Shift := 0;
  while Shift < 24 do
  begin
    Result := Result or ((Cardinal(Trunc(((C shr Shift) and $FF) / Opacity)) and $FF) shl Shift);
    Inc(Shift, 8);
  end;
end;

{ A value kept to 0 to 1. }
function KeptToUnit(V: Single): Single;
begin
  if V < 0 then
    Result := 0
  else if V > 1 then
    Result := 1
  else
    Result := V;
end;

{ One of a colour's red, green and blue of its hue H, between the two values M1 and M2 that its saturation and
  lightness give, as CSS Color 3 computes it; the far side's M1 kept to 0 to 1. }
function HueChannel(M1, M2, H: Single): Single;
begin
  if H < 0 then
    H := H + 1;
  if H > 1 then
    H := H - 1;
  if H * 6 < 1 then
    Result := M1 + (M2 - M1) * H * 6
  else if H * 2 < 1 then
    Result := M2
  else if H * 3 < 2 then
    Result := M1 + (M2 - M1) * (2 / 3 - H) * 6
  else
    Result := KeptToUnit(M1);
end;

{ A colour's byte of a value of 0 to 1: its rounded product with 255, the low 8 bits. }
function ChannelByte(V: Single): Cardinal;
begin
  Result := Cardinal(Round(V * $FF)) and $FF;
end;

function HSLtoRGB(H, S, L: Single): TAlphaColor;
var
  M1, M2, R, G, B: Single;
begin
  if S = 0 then
  begin
    R := KeptToUnit(L);
    G := R;
    B := R;
  end
  else
  begin
    if L <= 0.5 then
      M2 := L * (1 + S)
    else
      M2 := L + S - L * S;
    M1 := 2 * L - M2;
    R := HueChannel(M1, M2, H + 1 / 3);
    G := HueChannel(M1, M2, H);
    B := HueChannel(M1, M2, H - 1 / 3);
  end;
  Result := $FF000000 or (ChannelByte(R) shl 16) or (ChannelByte(G) shl 8) or ChannelByte(B);
end;

procedure RGBtoHSL(RGB: TAlphaColor; out H, S, L: Single);
var
  R, G, B, Max, Min, D: Single;
begin
  R := ((RGB shr 16) and $FF) / $FF;
  G := ((RGB shr 8) and $FF) / $FF;
  B := (RGB and $FF) / $FF;
  Max := R;
  if G > Max then
    Max := G;
  if B > Max then
    Max := B;
  Min := R;
  if G < Min then
    Min := G;
  if B < Min then
    Min := B;
  L := (Max + Min) / 2;
  if Max = Min then
  begin
    H := 0;
    S := 0;
    Exit;
  end;
  D := Max - Min;
  if L > 0.5 then
    S := D / (2 - Max - Min)
  else
    S := D / (Max + Min);
  if R = Max then
    H := (G - B) / D
  else if G = Max then
    H := 2 + (B - R) / D
  else
    H := 4 + (R - G) / D;
  H := H / 6;
  if H < 0 then
    H := H + 1;
end;

function ChangeHSL(const C: TAlphaColor; dH, dS, dL: Single): TAlphaColor;
var
  H, S, L: Single;
begin
  RGBtoHSL(C, H, S, L);
  H := H + dH;
  if H < 0 then
    H := H + 1
  else if H > 1 then
    H := H - 1;
  S := KeptToUnit(S + dS);
  L := KeptToUnit(L + dL);
  Result := (C and $FF000000) or (HSLtoRGB(H, S, L) and $00FFFFFF);
end;

{ System.UITypes' TAlphaColorRec.ColorToRGB, which Delphi's unit sets here: the TColor of an alpha colour. }
function AlphaColorAsRGB(Color: TAlphaColor): Longint;
begin
  Result := AlphaColorToColor(Color);
end;

initialization
  TAlphaColorRec.ColorToRGB := AlphaColorAsRGB;

end.
