unit System.UITypes;

{ Delphi's System.UITypes, as far as programs without a user interface use it (TO-DO-PAS "Native Pascal:
  System.UITypes and System.ConvUtils"): TColor, Windows' colour of red, green and blue in its low three bytes
  (the system's colours with $FF in the high one), TColorRec over it with its bytes and the named colours; TAlphaColor,
  a colour of blue, green, red and alpha from the low byte up, TAlphaColorRec with its bytes and the named colours
  (the cl constants are Vcl.Graphics', the cla constants System.UIConsts', as in Delphi: TO-DO-PAS "Native Pascal:
  System.UITypes' TColorRec c Colours as Indexes"); the message dialogs' types and buttons, TModalResult and the mr
  constants, the mouse's buttons, TCursor and the cr constants, and the fonts' styles. The named colours are CSS's
  and X11's (both spellings of grey) and Windows' classic ones. Written for Native Pascal: nothing in it is copied
  from Delphi's run-time library. }

interface

type
  { A colour as Windows' COLORREF: red in the low byte, then green, then blue; a system colour has $FF in the high
    byte and GetSysColor's index in the low one. }
  TColor = -$7FFFFFFF - 1..$7FFFFFFF;
  PColor = ^TColor;

type
  { A TColor's bytes, and the named colours: CSS's and X11's, and Windows' classic ones; the c colours are GetSysColor's
    indexes (cBtnFace 15) and the Sys colours the system colours (SysBtnFace $FF00000F), as Delphi's. }
  TColorRec = record
  const
    SystemColor = $FF000000;
    cScrollBar = 0;
    cBackground = 1;
    cActiveCaption = 2;
    cInactiveCaption = 3;
    cMenu = 4;
    cWindow = 5;
    cWindowFrame = 6;
    cMenuText = 7;
    cWindowText = 8;
    cCaptionText = 9;
    cActiveBorder = 10;
    cInactiveBorder = 11;
    cAppWorkSpace = 12;
    cHighlight = 13;
    cHighlightText = 14;
    cBtnFace = 15;
    cBtnShadow = 16;
    cGrayText = 17;
    cBtnText = 18;
    cInactiveCaptionText = 19;
    cBtnHighlight = 20;
    c3DDkShadow = 21;
    c3DLight = 22;
    cInfoText = 23;
    cInfoBk = 24;
    cHotLight = 26;
    cGradientActiveCaption = 27;
    cGradientInactiveCaption = 28;
    cMenuHilight = 29;
    cMenuBar = 30;
    AliceBlue = TColor($FFF8F0);
    AntiqueWhite = TColor($D7EBFA);
    Aqua = TColor($FFFF00);
    Aquamarine = TColor($D4FF7F);
    Azure = TColor($FFFFF0);
    Beige = TColor($DCF5F5);
    Bisque = TColor($C4E4FF);
    Black = TColor($000000);
    BlanchedAlmond = TColor($CDEBFF);
    Blue = TColor($FF0000);
    BlueViolet = TColor($E22B8A);
    Brown = TColor($2A2AA5);
    BurlyWood = TColor($87B8DE);
    CadetBlue = TColor($A09E5F);
    Chartreuse = TColor($00FF7F);
    Chocolate = TColor($1E69D2);
    Coral = TColor($507FFF);
    CornflowerBlue = TColor($ED9564);
    Cornsilk = TColor($DCF8FF);
    Crimson = TColor($3C14DC);
    Cyan = TColor($FFFF00);
    DarkBlue = TColor($8B0000);
    DarkCyan = TColor($8B8B00);
    DarkGoldenrod = TColor($0B86B8);
    DarkGray = TColor($A9A9A9);
    DarkGreen = TColor($006400);
    DarkGrey = TColor($A9A9A9);
    DarkKhaki = TColor($6BB7BD);
    DarkMagenta = TColor($8B008B);
    DarkOliveGreen = TColor($2F6B55);
    DarkOrange = TColor($008CFF);
    DarkOrchid = TColor($CC3299);
    DarkRed = TColor($00008B);
    DarkSalmon = TColor($7A96E9);
    DarkSeaGreen = TColor($8FBC8F);
    DarkSlateBlue = TColor($8B3D48);
    DarkSlateGray = TColor($4F4F2F);
    DarkSlateGrey = TColor($4F4F2F);
    DarkTurquoise = TColor($D1CE00);
    DarkViolet = TColor($D30094);
    DeepPink = TColor($9314FF);
    DeepSkyBlue = TColor($FFBF00);
    DimGray = TColor($696969);
    DimGrey = TColor($696969);
    DodgerBlue = TColor($FF901E);
    FireBrick = TColor($2222B2);
    FloralWhite = TColor($F0FAFF);
    ForestGreen = TColor($228B22);
    Fuchsia = TColor($FF00FF);
    Gainsboro = TColor($DCDCDC);
    GhostWhite = TColor($FFF8F8);
    Gold = TColor($00D7FF);
    Goldenrod = TColor($20A5DA);
    Gray = TColor($808080);
    Green = TColor($008000);
    GreenYellow = TColor($2FFFAD);
    Grey = TColor($808080);
    Honeydew = TColor($F0FFF0);
    HotPink = TColor($B469FF);
    IndianRed = TColor($5C5CCD);
    Indigo = TColor($82004B);
    Ivory = TColor($F0FFFF);
    Khaki = TColor($8CE6F0);
    Lavender = TColor($FAE6E6);
    LavenderBlush = TColor($F5F0FF);
    LawnGreen = TColor($00FC7C);
    LemonChiffon = TColor($CDFAFF);
    LightBlue = TColor($E6D8AD);
    LightCoral = TColor($8080F0);
    LightCyan = TColor($FFFFE0);
    LightGoldenrodYellow = TColor($D2FAFA);
    LightGray = TColor($D3D3D3);
    LightGreen = TColor($90EE90);
    LightGrey = TColor($D3D3D3);
    LightPink = TColor($C1B6FF);
    LightSalmon = TColor($7AA0FF);
    LightSeaGreen = TColor($AAB220);
    LightSkyBlue = TColor($FACE87);
    LightSlateGray = TColor($998877);
    LightSlateGrey = TColor($998877);
    LightSteelBlue = TColor($DEC4B0);
    LightYellow = TColor($E0FFFF);
    Lime = TColor($00FF00);
    LimeGreen = TColor($32CD32);
    Linen = TColor($E6F0FA);
    Magenta = TColor($FF00FF);
    Maroon = TColor($000080);
    MediumAquamarine = TColor($AACD66);
    MediumBlue = TColor($CD0000);
    MediumOrchid = TColor($D355BA);
    MediumPurple = TColor($DB7093);
    MediumSeaGreen = TColor($71B33C);
    MediumSlateBlue = TColor($EE687B);
    MediumSpringGreen = TColor($9AFA00);
    MediumTurquoise = TColor($CCD148);
    MediumVioletRed = TColor($8515C7);
    MidnightBlue = TColor($701919);
    MintCream = TColor($FAFFF5);
    MistyRose = TColor($E1E4FF);
    Moccasin = TColor($B5E4FF);
    NavajoWhite = TColor($ADDEFF);
    Navy = TColor($800000);
    OldLace = TColor($E6F5FD);
    Olive = TColor($008080);
    OliveDrab = TColor($238E6B);
    Orange = TColor($00A5FF);
    OrangeRed = TColor($0045FF);
    Orchid = TColor($D670DA);
    PaleGoldenrod = TColor($AAE8EE);
    PaleGreen = TColor($98FB98);
    PaleTurquoise = TColor($EEEEAF);
    PaleVioletRed = TColor($9370DB);
    PapayaWhip = TColor($D5EFFF);
    PeachPuff = TColor($B9DAFF);
    Peru = TColor($3F85CD);
    Pink = TColor($CBC0FF);
    Plum = TColor($DDA0DD);
    PowderBlue = TColor($E6E0B0);
    Purple = TColor($800080);
    Red = TColor($0000FF);
    RosyBrown = TColor($8F8FBC);
    RoyalBlue = TColor($E16941);
    SaddleBrown = TColor($13458B);
    Salmon = TColor($7280FA);
    SandyBrown = TColor($60A4F4);
    SeaGreen = TColor($578B2E);
    Seashell = TColor($EEF5FF);
    Sienna = TColor($2D52A0);
    Silver = TColor($C0C0C0);
    SkyBlue = TColor($EBCE87);
    SlateBlue = TColor($CD5A6A);
    SlateGray = TColor($908070);
    SlateGrey = TColor($908070);
    Snow = TColor($FAFAFF);
    SpringGreen = TColor($7FFF00);
    SteelBlue = TColor($B48246);
    Tan = TColor($8CB4D2);
    Teal = TColor($808000);
    Thistle = TColor($D8BFD8);
    Tomato = TColor($4763FF);
    Turquoise = TColor($D0E040);
    Violet = TColor($EE82EE);
    Wheat = TColor($B3DEF5);
    White = TColor($FFFFFF);
    WhiteSmoke = TColor($F5F5F5);
    Yellow = TColor($00FFFF);
    YellowGreen = TColor($32CD9A);
    MoneyGreen = TColor($C0DCC0);
    LegacySkyBlue = TColor($F0CAA6);
    Cream = TColor($F0FBFF);
    MedGray = TColor($A4A0A0);
    LtGray = TColor($C0C0C0);
    DkGray = TColor($808080);
    { No colour's record value, 0 as Delphi's (System.UIConsts' clNull), not clNone. }
    Null = TColor($00000000);
    { The system's colours by the names the VCL gives them through TColors (TColors.SysBtnFace), with no colour and
      the default (TO-DO-PAS "Native Pascal: System.UITypes for the VCL"). }
    SysScrollBar = TColor(SystemColor or 0);
    SysBackground = TColor(SystemColor or 1);
    SysActiveCaption = TColor(SystemColor or 2);
    SysInactiveCaption = TColor(SystemColor or 3);
    SysMenu = TColor(SystemColor or 4);
    SysWindow = TColor(SystemColor or 5);
    SysWindowFrame = TColor(SystemColor or 6);
    SysMenuText = TColor(SystemColor or 7);
    SysWindowText = TColor(SystemColor or 8);
    SysCaptionText = TColor(SystemColor or 9);
    SysActiveBorder = TColor(SystemColor or 10);
    SysInactiveBorder = TColor(SystemColor or 11);
    SysAppWorkSpace = TColor(SystemColor or 12);
    SysHighlight = TColor(SystemColor or 13);
    SysHighlightText = TColor(SystemColor or 14);
    SysBtnFace = TColor(SystemColor or 15);
    SysBtnShadow = TColor(SystemColor or 16);
    SysGrayText = TColor(SystemColor or 17);
    SysBtnText = TColor(SystemColor or 18);
    SysInactiveCaptionText = TColor(SystemColor or 19);
    SysBtnHighlight = TColor(SystemColor or 20);
    Sys3DDkShadow = TColor(SystemColor or 21);
    Sys3DLight = TColor(SystemColor or 22);
    SysInfoText = TColor(SystemColor or 23);
    SysInfoBk = TColor(SystemColor or 24);
    SysHotLight = TColor(SystemColor or 26);
    SysGradientActiveCaption = TColor(SystemColor or 27);
    SysGradientInactiveCaption = TColor(SystemColor or 28);
    SysMenuHighlight = TColor(SystemColor or 29);
    SysMenuBar = TColor(SystemColor or 30);
    SysNone = TColor($1FFFFFFF);
    SysDefault = TColor($20000000);
  class var
    { A colour's red, green and blue, the colour itself until a unit sets another (the VCL's Vcl.Graphics sets its
      ColorToRGB, which gives a system colour's; TO-DO-PAS "Compile VCL: System.UIConsts"). }
    ColorToRGB: function(Color: TColor): Longint;
  public
    case Integer of
      0: (Color: TColor);
      1: (R, G, B, A: Byte);
  end;
  PColorRec = ^TColorRec;
  { TColorRec by the name the VCL names its colours through (TColors.Black). }
  TColors = TColorRec;
  { Windows' COLORREF, a TColor that is never a system colour. }
  TColorRef = UInt32;

  { A colour as blue, green, red and alpha from the low byte up: $AARRGGBB written as a number. }
  TAlphaColor = type Cardinal;
  PAlphaColor = ^TAlphaColor;

  { A TAlphaColor's bytes, and the named colours, opaque; Null is none, transparent black. }
  TAlphaColorRec = record
  const
    Alpha = TAlphaColor($FF000000);
    Null = TAlphaColor($00000000);
    AliceBlue = TAlphaColor($FFF0F8FF);
    AntiqueWhite = TAlphaColor($FFFAEBD7);
    Aqua = TAlphaColor($FF00FFFF);
    Aquamarine = TAlphaColor($FF7FFFD4);
    Azure = TAlphaColor($FFF0FFFF);
    Beige = TAlphaColor($FFF5F5DC);
    Bisque = TAlphaColor($FFFFE4C4);
    Black = TAlphaColor($FF000000);
    BlanchedAlmond = TAlphaColor($FFFFEBCD);
    Blue = TAlphaColor($FF0000FF);
    BlueViolet = TAlphaColor($FF8A2BE2);
    Brown = TAlphaColor($FFA52A2A);
    BurlyWood = TAlphaColor($FFDEB887);
    CadetBlue = TAlphaColor($FF5F9EA0);
    Chartreuse = TAlphaColor($FF7FFF00);
    Chocolate = TAlphaColor($FFD2691E);
    Coral = TAlphaColor($FFFF7F50);
    CornflowerBlue = TAlphaColor($FF6495ED);
    Cornsilk = TAlphaColor($FFFFF8DC);
    Crimson = TAlphaColor($FFDC143C);
    Cyan = TAlphaColor($FF00FFFF);
    DarkBlue = TAlphaColor($FF00008B);
    DarkCyan = TAlphaColor($FF008B8B);
    DarkGoldenrod = TAlphaColor($FFB8860B);
    DarkGray = TAlphaColor($FFA9A9A9);
    DarkGreen = TAlphaColor($FF006400);
    DarkGrey = TAlphaColor($FFA9A9A9);
    DarkKhaki = TAlphaColor($FFBDB76B);
    DarkMagenta = TAlphaColor($FF8B008B);
    DarkOliveGreen = TAlphaColor($FF556B2F);
    DarkOrange = TAlphaColor($FFFF8C00);
    DarkOrchid = TAlphaColor($FF9932CC);
    DarkRed = TAlphaColor($FF8B0000);
    DarkSalmon = TAlphaColor($FFE9967A);
    DarkSeaGreen = TAlphaColor($FF8FBC8F);
    DarkSlateBlue = TAlphaColor($FF483D8B);
    DarkSlateGray = TAlphaColor($FF2F4F4F);
    DarkSlateGrey = TAlphaColor($FF2F4F4F);
    DarkTurquoise = TAlphaColor($FF00CED1);
    DarkViolet = TAlphaColor($FF9400D3);
    DeepPink = TAlphaColor($FFFF1493);
    DeepSkyBlue = TAlphaColor($FF00BFFF);
    DimGray = TAlphaColor($FF696969);
    DimGrey = TAlphaColor($FF696969);
    DodgerBlue = TAlphaColor($FF1E90FF);
    FireBrick = TAlphaColor($FFB22222);
    FloralWhite = TAlphaColor($FFFFFAF0);
    ForestGreen = TAlphaColor($FF228B22);
    Fuchsia = TAlphaColor($FFFF00FF);
    Gainsboro = TAlphaColor($FFDCDCDC);
    GhostWhite = TAlphaColor($FFF8F8FF);
    Gold = TAlphaColor($FFFFD700);
    Goldenrod = TAlphaColor($FFDAA520);
    Gray = TAlphaColor($FF808080);
    Green = TAlphaColor($FF008000);
    GreenYellow = TAlphaColor($FFADFF2F);
    Grey = TAlphaColor($FF808080);
    Honeydew = TAlphaColor($FFF0FFF0);
    HotPink = TAlphaColor($FFFF69B4);
    IndianRed = TAlphaColor($FFCD5C5C);
    Indigo = TAlphaColor($FF4B0082);
    Ivory = TAlphaColor($FFFFFFF0);
    Khaki = TAlphaColor($FFF0E68C);
    Lavender = TAlphaColor($FFE6E6FA);
    LavenderBlush = TAlphaColor($FFFFF0F5);
    LawnGreen = TAlphaColor($FF7CFC00);
    LemonChiffon = TAlphaColor($FFFFFACD);
    LightBlue = TAlphaColor($FFADD8E6);
    LightCoral = TAlphaColor($FFF08080);
    LightCyan = TAlphaColor($FFE0FFFF);
    LightGoldenrodYellow = TAlphaColor($FFFAFAD2);
    LightGray = TAlphaColor($FFD3D3D3);
    LightGreen = TAlphaColor($FF90EE90);
    LightGrey = TAlphaColor($FFD3D3D3);
    LightPink = TAlphaColor($FFFFB6C1);
    LightSalmon = TAlphaColor($FFFFA07A);
    LightSeaGreen = TAlphaColor($FF20B2AA);
    LightSkyBlue = TAlphaColor($FF87CEFA);
    LightSlateGray = TAlphaColor($FF778899);
    LightSlateGrey = TAlphaColor($FF778899);
    LightSteelBlue = TAlphaColor($FFB0C4DE);
    LightYellow = TAlphaColor($FFFFFFE0);
    Lime = TAlphaColor($FF00FF00);
    LimeGreen = TAlphaColor($FF32CD32);
    Linen = TAlphaColor($FFFAF0E6);
    Magenta = TAlphaColor($FFFF00FF);
    Maroon = TAlphaColor($FF800000);
    MediumAquamarine = TAlphaColor($FF66CDAA);
    MediumBlue = TAlphaColor($FF0000CD);
    MediumOrchid = TAlphaColor($FFBA55D3);
    MediumPurple = TAlphaColor($FF9370DB);
    MediumSeaGreen = TAlphaColor($FF3CB371);
    MediumSlateBlue = TAlphaColor($FF7B68EE);
    MediumSpringGreen = TAlphaColor($FF00FA9A);
    MediumTurquoise = TAlphaColor($FF48D1CC);
    MediumVioletRed = TAlphaColor($FFC71585);
    MidnightBlue = TAlphaColor($FF191970);
    MintCream = TAlphaColor($FFF5FFFA);
    MistyRose = TAlphaColor($FFFFE4E1);
    Moccasin = TAlphaColor($FFFFE4B5);
    NavajoWhite = TAlphaColor($FFFFDEAD);
    Navy = TAlphaColor($FF000080);
    OldLace = TAlphaColor($FFFDF5E6);
    Olive = TAlphaColor($FF808000);
    OliveDrab = TAlphaColor($FF6B8E23);
    Orange = TAlphaColor($FFFFA500);
    OrangeRed = TAlphaColor($FFFF4500);
    Orchid = TAlphaColor($FFDA70D6);
    PaleGoldenrod = TAlphaColor($FFEEE8AA);
    PaleGreen = TAlphaColor($FF98FB98);
    PaleTurquoise = TAlphaColor($FFAFEEEE);
    PaleVioletRed = TAlphaColor($FFDB7093);
    PapayaWhip = TAlphaColor($FFFFEFD5);
    PeachPuff = TAlphaColor($FFFFDAB9);
    Peru = TAlphaColor($FFCD853F);
    Pink = TAlphaColor($FFFFC0CB);
    Plum = TAlphaColor($FFDDA0DD);
    PowderBlue = TAlphaColor($FFB0E0E6);
    Purple = TAlphaColor($FF800080);
    Red = TAlphaColor($FFFF0000);
    RosyBrown = TAlphaColor($FFBC8F8F);
    RoyalBlue = TAlphaColor($FF4169E1);
    SaddleBrown = TAlphaColor($FF8B4513);
    Salmon = TAlphaColor($FFFA8072);
    SandyBrown = TAlphaColor($FFF4A460);
    SeaGreen = TAlphaColor($FF2E8B57);
    Seashell = TAlphaColor($FFFFF5EE);
    Sienna = TAlphaColor($FFA0522D);
    Silver = TAlphaColor($FFC0C0C0);
    SkyBlue = TAlphaColor($FF87CEEB);
    SlateBlue = TAlphaColor($FF6A5ACD);
    SlateGray = TAlphaColor($FF708090);
    SlateGrey = TAlphaColor($FF708090);
    Snow = TAlphaColor($FFFFFAFA);
    SpringGreen = TAlphaColor($FF00FF7F);
    SteelBlue = TAlphaColor($FF4682B4);
    Tan = TAlphaColor($FFD2B48C);
    Teal = TAlphaColor($FF008080);
    Thistle = TAlphaColor($FFD8BFD8);
    Tomato = TAlphaColor($FFFF6347);
    Turquoise = TAlphaColor($FF40E0D0);
    Violet = TAlphaColor($FFEE82EE);
    Wheat = TAlphaColor($FFF5DEB3);
    White = TAlphaColor($FFFFFFFF);
    WhiteSmoke = TAlphaColor($FFF5F5F5);
    Yellow = TAlphaColor($FFFFFF00);
    YellowGreen = TAlphaColor($FF9ACD32);
    MoneyGreen = TAlphaColor($FFC0DCC0);
    LegacySkyBlue = TAlphaColor($FFA6CAF0);
    Cream = TAlphaColor($FFFFFBF0);
    MedGray = TAlphaColor($FFA0A0A0);
    LtGray = TAlphaColor($FFC0C0C0);
    DkGray = TAlphaColor($FF808080);
  class var
    { An alpha colour's TColor, nil until System.UIConsts sets it (TO-DO-PAS "Compile VCL: System.UIConsts"). }
    ColorToRGB: function(Color: TAlphaColor): Longint;
  public
    { The colour's record, Delphi 13's only constructor of it. }
    constructor Create(const Color: TAlphaColor);
    case Integer of
      0: (Color: TAlphaColor);
      1: (B, G, R, A: Byte);
  end;
  PAlphaColorRec = ^TAlphaColorRec;
  { TAlphaColorRec by the name the VCL names its colours through (TAlphaColors.Black). }
  TAlphaColors = TAlphaColorRec;

type
{$SCOPEDENUMS ON}
  TMsgDlgType = (mtWarning, mtError, mtInformation, mtConfirmation, mtCustom);
  TMsgDlgBtn = (mbYes, mbNo, mbOK, mbCancel, mbAbort, mbRetry, mbIgnore, mbAll, mbNoToAll, mbYesToAll, mbHelp, mbClose);
{$SCOPEDENUMS OFF}
  { The sets of buttons, mbYesNo and the others, are Vcl.Dialogs', as in Delphi 13. }
  TMsgDlgButtons = set of TMsgDlgBtn;

type
  { A modal dialog's result: the button that closed it, Windows' IDOK and the others. }
  TModalResult = Low(Integer)..High(Integer);

const
  { Windows' dialog box command identifiers (IDOK and the others), which the mr constants are. }
  idOK = 1;
  idCancel = 2;
  idAbort = 3;
  idRetry = 4;
  idIgnore = 5;
  idYes = 6;
  idNo = 7;
  idClose = 8;
  idHelp = 9;
  idTryAgain = 10;
  idContinue = 11;

  mrNone = 0;
  mrOk = 1;
  mrCancel = 2;
  mrAbort = 3;
  mrRetry = 4;
  mrIgnore = 5;
  mrYes = 6;
  mrNo = 7;
  mrClose = 8;
  mrHelp = 9;
  mrTryAgain = 10;
  mrContinue = 11;
  mrAll = 12;
  mrNoToAll = 13;
  mrYesToAll = 14;

{ What a modal result says, as Delphi 13's (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses That npas's
  Units Lack", from dcc64 37.0's probes): positive for mrOk, mrYes, mrContinue, mrAll and mrYesToAll; negative for mrNo,
  mrTryAgain and mrNoToAll; an abort for mrCancel and mrAbort; one for all for mrAll, mrNoToAll and mrYesToAll, which
  StripAllFromResult makes mrOk, mrNo and mrYes, any other result staying as it is. }
function IsPositiveResult(const AModalResult: TModalResult): Boolean;
function IsNegativeResult(const AModalResult: TModalResult): Boolean;
function IsAbortResult(const AModalResult: TModalResult): Boolean;
function IsAnAllResult(const AModalResult: TModalResult): Boolean;
function StripAllFromResult(const AModalResult: TModalResult): TModalResult;

type
{$SCOPEDENUMS ON}
  TMouseButton = (mbLeft, mbRight, mbMiddle);
{$SCOPEDENUMS OFF}

  { A cursor: one of the cr constants, or a program's own from 1 up. }
  TCursor = -32768..32767;

const
  crDefault = TCursor(0);
  crNone = TCursor(-1);
  crArrow = TCursor(-2);
  crCross = TCursor(-3);
  crIBeam = TCursor(-4);
  crSize = TCursor(-22);
  crSizeNESW = TCursor(-6);
  crSizeNS = TCursor(-7);
  crSizeNWSE = TCursor(-8);
  crSizeWE = TCursor(-9);
  crUpArrow = TCursor(-10);
  crHourGlass = TCursor(-11);
  crDrag = TCursor(-12);
  crNoDrop = TCursor(-13);
  crHSplit = TCursor(-14);
  crVSplit = TCursor(-15);
  crMultiDrag = TCursor(-16);
  crSQLWait = TCursor(-17);
  crNo = TCursor(-18);
  crAppStart = TCursor(-19);
  crHelp = TCursor(-20);
  crHandPoint = TCursor(-21);
  crSizeAll = TCursor(-22);

type
{$SCOPEDENUMS ON}
  TFontStyle = (fsBold, fsItalic, fsUnderline, fsStrikeOut);
{$SCOPEDENUMS OFF}
  TFontStyles = set of TFontStyle;

{ What the VCL takes of the unit besides (TO-DO-PAS "Native Pascal: System.UITypes for the VCL"): its enumerations are
  scoped, as all of Delphi's in the unit are, the VCL's units declaring constants of their members (wsNormal =
  System.UITypes.TWindowState.wsNormal in Vcl.Forms); the four above are not, as they were before. }

const
  { The longest name of a font Windows gives, its terminating zero included. }
  LF_FACESIZE = 32;

type
  { An image's index in an image list, -1 for none; an image's name in a collection of images. }
  TImageIndex = type Integer;
  TImageName = type string;

  { A font's character set (Windows' ANSI_CHARSET and the others), its name, its name as a font's data holds it in
    Windows' bytes, and its styles' set as that data holds it. }
  TFontCharset = 0..255;
  TFontName = type string;
  TFontDataName = string[(LF_FACESIZE - 1) * 4];
  TFontStylesBase = set of TFontStyle;

  { A control's place in its parent's tab order, -1 for none. }
  TTabOrder = -1..32767;

{$SCOPEDENUMS ON}
  TFontPitch = (fpDefault, fpVariable, fpFixed);
  TFontQuality = (fqDefault, fqDraft, fqProof, fqNonAntialiased, fqAntialiased, fqClearType, fqClearTypeNatural);

  TWindowState = (wsNormal, wsMinimized, wsMaximized);
  TBorderIcon = (biSystemMenu, biMinimize, biMaximize, biHelp);
  TBorderIcons = set of TBorderIcon;
  TCloseAction = (caNone, caHide, caFree, caMinimize);
  TEditCharCase = (ecNormal, ecUpperCase, ecLowerCase);
  TMouseActivate = (maDefault, maActivate, maActivateAndEat, maNoActivate, maNoActivateAndEat);
  TScrollStyle = (ssNone, ssHorizontal, ssVertical, ssBoth);
  TScrollCode = (scLineUp, scLineDown, scPageUp, scPageDown, scPosition, scTrack, scTop, scBottom, scEndScroll);

  TDragMode = (dmManual, dmAutomatic);
  TDragState = (dsDragEnter, dsDragLeave, dsDragMove);
  TDragKind = (dkDrag, dkDock);
  TAnchorKind = (akLeft, akTop, akRight, akBottom);
  TAnchors = set of TAnchorKind;

  { The common dialogs' options: opening and saving files, printing, and a page's setup. }
  TOpenOption = (ofReadOnly, ofOverwritePrompt, ofHideReadOnly, ofNoChangeDir, ofShowHelp, ofNoValidate,
    ofAllowMultiSelect, ofExtensionDifferent, ofPathMustExist, ofFileMustExist, ofCreatePrompt, ofShareAware,
    ofNoReadOnlyReturn, ofNoTestFileCreate, ofNoNetworkButton, ofNoLongNames, ofOldStyleDialog, ofNoDereferenceLinks,
    ofEnableIncludeNotify, ofEnableSizing, ofDontAddToRecent, ofForceShowHidden);
  TOpenOptions = set of TOpenOption;
  TOpenOptionEx = (ofExNoPlacesBar);
  TOpenOptionsEx = set of TOpenOptionEx;
  TPrintRange = (prAllPages, prSelection, prPageNums);
  TPrintDialogOption = (poPrintToFile, poPageNums, poSelection, poWarning, poHelp, poDisablePrintToFile);
  TPrintDialogOptions = set of TPrintDialogOption;
  TPageSetupDialogOption = (psoDefaultMinMargins, psoDisableMargins, psoDisableOrientation, psoDisablePagePainting,
    psoDisablePaper, psoDisablePrinter, psoMargins, psoMinMargins, psoShowHelp, psoWarning, psoNoNetworkButton);
  TPageSetupDialogOptions = set of TPageSetupDialogOption;
  TPrinterKind = (pkDotMatrix, pkHPPCL);
  TPageType = (ptEnvelope, ptPaper);
  TPageMeasureUnits = (pmDefault, pmMillimeters, pmInches);

  { A printer's state, its paper's orientation, and what it can do. }
  TPrinterState = (psNoHandle, psHandleIC, psHandleDC);
  TPrinterOrientation = (poPortrait, poLandscape);
  TPrinterCapability = (pcCopies, pcOrientation, pcCollation);
  TPrinterCapabilities = set of TPrinterCapability;

  { A calendar's first day of the week, the locale's by default; a message dialog's icon. }
  TCalDayOfWeek = (dowMonday, dowTuesday, dowWednesday, dowThursday, dowFriday, dowSaturday, dowSunday,
    dowLocaleDefault);
  TMsgDlgIcon = (mdiNone, mdiWarning, mdiError, mdiInformation, mdiShield);
{$SCOPEDENUMS OFF}

const
  { Windows' virtual-key codes (VK_LBUTTON and the others), by Delphi's names; vkLCommand, vkRCommand and vkFunction
    are the Mac's, vkCamera and vkHardwareBack Android's, and vkNone no key. }
  vkLButton = $01;
  vkRButton = $02;
  vkCancel = $03;
  vkMButton = $04;
  vkXButton1 = $05;
  vkXButton2 = $06;
  vkBack = $08;
  vkTab = $09;
  vkLineFeed = $0A;
  vkClear = $0C;
  vkReturn = $0D;
  vkShift = $10;
  vkControl = $11;
  vkMenu = $12;
  vkPause = $13;
  vkCapital = $14;
  vkKana = $15;
  vkHangul = $15;
  vkJunja = $17;
  vkFinal = $18;
  vkHanja = $19;
  vkKanji = $19;
  vkEscape = $1B;
  vkConvert = $1C;
  vkNonConvert = $1D;
  vkAccept = $1E;
  vkModeChange = $1F;
  vkSpace = $20;
  vkPrior = $21;
  vkNext = $22;
  vkEnd = $23;
  vkHome = $24;
  vkLeft = $25;
  vkUp = $26;
  vkRight = $27;
  vkDown = $28;
  vkSelect = $29;
  vkPrint = $2A;
  vkExecute = $2B;
  vkSnapshot = $2C;
  vkInsert = $2D;
  vkDelete = $2E;
  vkHelp = $2F;
  vk0 = $30;
  vk1 = $31;
  vk2 = $32;
  vk3 = $33;
  vk4 = $34;
  vk5 = $35;
  vk6 = $36;
  vk7 = $37;
  vk8 = $38;
  vk9 = $39;
  vkLCommand = $3D;
  vkRCommand = $3E;
  vkFunction = $3F;
  vkA = $41;
  vkB = $42;
  vkC = $43;
  vkD = $44;
  vkE = $45;
  vkF = $46;
  vkG = $47;
  vkH = $48;
  vkI = $49;
  vkJ = $4A;
  vkK = $4B;
  vkL = $4C;
  vkM = $4D;
  vkN = $4E;
  vkO = $4F;
  vkP = $50;
  vkQ = $51;
  vkR = $52;
  vkS = $53;
  vkT = $54;
  vkU = $55;
  vkV = $56;
  vkW = $57;
  vkX = $58;
  vkY = $59;
  vkZ = $5A;
  vkLWin = $5B;
  vkRWin = $5C;
  vkApps = $5D;
  vkSleep = $5F;
  vkNumpad0 = $60;
  vkNumpad1 = $61;
  vkNumpad2 = $62;
  vkNumpad3 = $63;
  vkNumpad4 = $64;
  vkNumpad5 = $65;
  vkNumpad6 = $66;
  vkNumpad7 = $67;
  vkNumpad8 = $68;
  vkNumpad9 = $69;
  vkMultiply = $6A;
  vkAdd = $6B;
  vkSeparator = $6C;
  vkSubtract = $6D;
  vkDecimal = $6E;
  vkDivide = $6F;
  vkF1 = $70;
  vkF2 = $71;
  vkF3 = $72;
  vkF4 = $73;
  vkF5 = $74;
  vkF6 = $75;
  vkF7 = $76;
  vkF8 = $77;
  vkF9 = $78;
  vkF10 = $79;
  vkF11 = $7A;
  vkF12 = $7B;
  vkF13 = $7C;
  vkF14 = $7D;
  vkF15 = $7E;
  vkF16 = $7F;
  vkF17 = $80;
  vkF18 = $81;
  vkF19 = $82;
  vkF20 = $83;
  vkF21 = $84;
  vkF22 = $85;
  vkF23 = $86;
  vkF24 = $87;
  vkCamera = $88;
  vkHardwareBack = $89;
  vkNumLock = $90;
  vkScroll = $91;
  vkLShift = $A0;
  vkRShift = $A1;
  vkLControl = $A2;
  vkRControl = $A3;
  vkLMenu = $A4;
  vkRMenu = $A5;
  vkBrowserBack = $A6;
  vkBrowserForward = $A7;
  vkBrowserRefresh = $A8;
  vkBrowserStop = $A9;
  vkBrowserSearch = $AA;
  vkBrowserFavorites = $AB;
  vkBrowserHome = $AC;
  vkVolumeMute = $AD;
  vkVolumeDown = $AE;
  vkVolumeUp = $AF;
  vkMediaNextTrack = $B0;
  vkMediaPrevTrack = $B1;
  vkMediaStop = $B2;
  vkMediaPlayPause = $B3;
  vkLaunchMail = $B4;
  vkLaunchMediaSelect = $B5;
  vkLaunchApp1 = $B6;
  vkLaunchApp2 = $B7;
  vkSemicolon = $BA;
  vkEqual = $BB;
  vkComma = $BC;
  vkMinus = $BD;
  vkPeriod = $BE;
  vkSlash = $BF;
  vkTilde = $C0;
  vkLeftBracket = $DB;
  vkBackslash = $DC;
  vkRightBracket = $DD;
  vkQuote = $DE;
  vkPara = $DF;
  vkOem102 = $E2;
  vkIcoHelp = $E3;
  vkIco00 = $E4;
  vkProcessKey = $E5;
  vkIcoClear = $E6;
  vkPacket = $E7;
  vkAttn = $F6;
  vkCrsel = $F7;
  vkExsel = $F8;
  vkErEof = $F9;
  vkPlay = $FA;
  vkZoom = $FB;
  vkNoname = $FC;
  vkPA1 = $FD;
  vkOemClear = $FE;
  vkNone = $FF;

implementation

constructor TAlphaColorRec.Create(const Color: TAlphaColor);
begin
  Self.Color := Color;
end;

{ TColorRec.ColorToRGB's first function: the colour as it is. }
function ColorAsRGB(Color: TColor): Longint;
begin
  Result := Color;
end;

function IsPositiveResult(const AModalResult: TModalResult): Boolean;
begin
  case AModalResult of
    mrOk, mrYes, mrContinue, mrAll, mrYesToAll: Result := True;
  else
    Result := False;
  end;
end;

function IsNegativeResult(const AModalResult: TModalResult): Boolean;
begin
  case AModalResult of
    mrNo, mrTryAgain, mrNoToAll: Result := True;
  else
    Result := False;
  end;
end;

function IsAbortResult(const AModalResult: TModalResult): Boolean;
begin
  Result := (AModalResult = mrCancel) or (AModalResult = mrAbort);
end;

function IsAnAllResult(const AModalResult: TModalResult): Boolean;
begin
  Result := (AModalResult >= mrAll) and (AModalResult <= mrYesToAll);
end;

function StripAllFromResult(const AModalResult: TModalResult): TModalResult;
begin
  case AModalResult of
    mrAll: Result := mrOk;
    mrNoToAll: Result := mrNo;
    mrYesToAll: Result := mrYes;
  else
    Result := AModalResult;
  end;
end;

initialization
  TColorRec.ColorToRGB := ColorAsRGB;

end.
