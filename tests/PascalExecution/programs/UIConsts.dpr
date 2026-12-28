program UIConsts;
{ System.UIConsts as the VCL uses it (TO-DO-PAS "Compile VCL: System.UIConsts"): TColor's names and text
  (ColorToIdent, IdentToColor, ColorToString, ColorToStringExt, TryStringToColor, StringToColor) for Windows' palette,
  the classic colours, the system colours, clNone, clDefault, the named colours and colours without a name, Delphi's
  $ and Web's # hexadecimal, and EConvertError's messages; TCursor's (CursorToIdent, IdentToCursor, CursorToString,
  StringToCursor), crSize's cursor named crSizeAll; TAlphaColor's (AlphaColorToIdent, IdentToAlphaColor,
  AlphaColorToString, StringToAlphaColor, AlphaColorToColor); MakeColor of bytes and of an opacity; the functions
  registered for System.Classes' streaming (RegisterColorIntegerConsts, RegisterCursorIntegerConsts and
  RegisterAlphaColorIntegerConsts, each only where none is); System.UITypes' ColorToRGB hooks and TColorRec.Null; and
  every name listed (GetCursorValues, GetColorValues, GetAlphaColorValues) with its value. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.UITypes, System.UIConsts;

type
  TListKind = (lkCursor, lkColor, lkAlpha);

  TLister = class
    Names: TStringList;
    constructor Create;
    destructor Destroy; override;
    procedure Add(const S: string);
    procedure Show(const Title: string; Kind: TListKind);
  end;

constructor TLister.Create;
begin
  Names := TStringList.Create;
end;

destructor TLister.Destroy;
begin
  Names.Free;
  inherited;
end;

procedure TLister.Add(const S: string);
begin
  Names.Add(S);
end;

procedure TLister.Show(const Title: string; Kind: TListKind);
var
  I, Value: Integer;
  Line, Item: string;
begin
  WriteLn(Title, ': ', Names.Count);
  Line := '';
  for I := 0 to Names.Count - 1 do
  begin
    Value := 0;
    case Kind of
      lkCursor:
        begin
          IdentToCursor(Names[I], Value);
          Item := Names[I] + '=' + IntToStr(Value);
        end;
      lkColor:
        begin
          IdentToColor(Names[I], Value);
          Item := Names[I] + '=' + IntToHex(Value, 8);
        end;
    else
      Item := Names[I] + '=' + IntToHex(StringToAlphaColor(Names[I]), 8);
    end;
    if Line <> '' then
      Line := Line + ' ';
    Line := Line + Item;
    if (I mod 5 = 4) or (I = Names.Count - 1) then
    begin
      WriteLn('  ', Line);
      Line := '';
    end;
  end;
  Names.Clear;
end;

procedure ColorText(C: Integer);
var
  S: string;
  B: Boolean;
begin
  S := 'unchanged';
  B := ColorToIdent(C, S);
  WriteLn('color ', IntToHex(C, 8), ': ', ColorToString(C), ', ident ', B, ' ', S);
end;

procedure ColorExt(C: Integer);
begin
  WriteLn('ext ', IntToHex(C, 8), ': ', ColorToStringExt(C, csfIdent), ' | ', ColorToStringExt(C, csfDelphiHex), ' | ',
    ColorToStringExt(C, csfWebHex), ' | ', ColorToStringExt(C, csfWebHexTryShort));
end;

procedure IdentColor(const S: string);
var
  C: Integer;
  B: Boolean;
begin
  C := 12345;
  B := IdentToColor(S, C);
  WriteLn('IdentToColor ''', S, ''': ', B, ' ', IntToHex(C, 8));
end;

procedure TryColor(const S: string);
var
  C: TColor;
  B: Boolean;
begin
  C := 12345;
  B := TryStringToColor(S, C);
  WriteLn('TryStringToColor ''', S, ''': ', B, ' ', IntToHex(C, 8));
end;

procedure StrColor(const S: string);
begin
  try
    WriteLn('StringToColor ''', S, ''': ', IntToHex(StringToColor(S), 8));
  except
    on E: Exception do
      WriteLn('StringToColor ''', S, ''': ', E.ClassName, ': ', E.Message);
  end;
end;

procedure CursorText(C: Integer);
var
  S: string;
  B: Boolean;
begin
  S := 'unchanged';
  B := CursorToIdent(C, S);
  WriteLn('cursor ', C, ': ', CursorToString(C), ', ident ', B, ' ', S);
end;

procedure IdentCursor(const S: string);
var
  C: Integer;
  B: Boolean;
begin
  C := 12345;
  B := IdentToCursor(S, C);
  WriteLn('IdentToCursor ''', S, ''': ', B, ' ', C);
end;

procedure StrCursor(const S: string);
begin
  try
    WriteLn('StringToCursor ''', S, ''': ', StringToCursor(S));
  except
    on E: Exception do
      WriteLn('StringToCursor ''', S, ''': ', E.ClassName, ': ', E.Message);
  end;
end;

procedure AlphaText(C: TAlphaColor);
var
  S: string;
  B: Boolean;
begin
  S := 'unchanged';
  B := AlphaColorToIdent(Integer(C), S);
  WriteLn('alpha ', IntToHex(C, 8), ': ', AlphaColorToString(C), ', ident ', B, ' ', S, ', color ',
    IntToHex(AlphaColorToColor(C), 8));
end;

procedure IdentAlpha(const S: string);
var
  C: Integer;
  B: Boolean;
begin
  C := 12345;
  try
    B := IdentToAlphaColor(S, C);
    WriteLn('IdentToAlphaColor ''', S, ''': ', B, ' ', IntToHex(C, 8));
  except
    on E: Exception do
      WriteLn('IdentToAlphaColor ''', S, ''': ', E.ClassName, ': ', E.Message, ' ', IntToHex(C, 8));
  end;
end;

procedure StrAlpha(const S: string);
begin
  try
    WriteLn('StringToAlphaColor ''', S, ''': ', IntToHex(StringToAlphaColor(S), 8));
  except
    on E: Exception do
      WriteLn('StringToAlphaColor ''', S, ''': ', E.ClassName, ': ', E.Message);
  end;
end;

procedure Registered(const Title: string; Info: Pointer; Value: Integer; const Name: string);
var
  ToIdent: TIntToIdent;
  ToInt: TIdentToInt;
  S: string;
  I: Integer;
begin
  ToIdent := FindIntToIdent(Info);
  ToInt := FindIdentToInt(Info);
  Write(Title, ': ', Assigned(ToIdent), ' ', Assigned(ToInt));
  if Assigned(ToIdent) then
  begin
    S := '-';
    Write(' ', ToIdent(Value, S), ' ', S);
  end;
  if Assigned(ToInt) then
  begin
    I := 0;
    try
      Write(' ', ToInt(Name, I), ' ', IntToHex(I, 8));
    except
      on E: Exception do
        Write(' ', E.ClassName, ': ', E.Message);
    end;
  end;
  WriteLn;
end;

function MyIdentToInt(const Ident: string; var Int: Integer): Boolean;
begin
  Int := 1;
  Result := True;
end;

function MyIntToIdent(Int: Integer; var Ident: string): Boolean;
begin
  Ident := 'mine';
  Result := True;
end;

procedure Hooks;
begin
  WriteLn('TColorRec.Null ', IntToHex(TColorRec.Null, 8), ', TAlphaColorRec.Null ', IntToHex(TAlphaColorRec.Null, 8));
  WriteLn('ColorToRGB assigned ', Assigned(TColorRec.ColorToRGB), ' ', Assigned(TAlphaColorRec.ColorToRGB));
  WriteLn('TColorRec.ColorToRGB ', IntToHex(TColorRec.ColorToRGB(TColors.SysBtnFace), 8), ' ',
    IntToHex(TColorRec.ColorToRGB(TColors.Red), 8), ' ', IntToHex(TColorRec.ColorToRGB(TColors.SysNone), 8));
  WriteLn('TAlphaColorRec.ColorToRGB ', IntToHex(TAlphaColorRec.ColorToRGB(claRed), 8), ' ',
    IntToHex(TAlphaColorRec.ColorToRGB($80123456), 8));
end;

procedure Colors;
begin
  ColorText(TColors.Black);
  ColorText(TColors.Red);
  ColorText(TColors.Maroon);
  ColorText($FFFF00);
  ColorText($FF00FF);
  ColorText($808080);
  ColorText(TColors.Silver);
  ColorText(TColors.LegacySkyBlue);
  ColorText(TColors.SkyBlue);
  ColorText(TColors.MoneyGreen);
  ColorText(TColors.Cream);
  ColorText(TColors.MedGray);
  ColorText(TColors.SysNone);
  ColorText(TColors.SysDefault);
  ColorText(TColors.SysBtnFace);
  ColorText(TColors.SysMenuBar);
  ColorText(TColors.SysScrollBar);
  ColorText(TColors.Sys3DDkShadow);
  ColorText(TColors.SysHotLight);
  ColorText(TColor(TColors.SystemColor or 25));
  ColorText($123456);
  ColorText(TColors.Darkgray);
  ColorText(TColors.Aliceblue);
  ColorText(TColors.Yellowgreen);
  ColorText(TColors.Orange);
  ColorText(TColors.Lightgray);
  ColorText(-1);
  ColorText(5);
  ColorText(Integer($80000000));

  ColorExt(TColors.Red);
  ColorExt($123456);
  ColorExt($112233);
  ColorExt($FFFFFF);
  ColorExt(TColors.SysBtnFace);
  ColorExt(TColors.SysNone);
  ColorExt(TColors.SysDefault);
  ColorExt(TColors.Aliceblue);
  ColorExt($00AABB);
  ColorExt($0000FF00);
  ColorExt(-1);
  ColorExt($01000000);
  ColorExt($12345678);
  ColorExt(Integer($FF123456));
  ColorExt($01123456);

  IdentColor('clRed');
  IdentColor('CLRED');
  IdentColor('clCyan');
  IdentColor('clAqua');
  IdentColor('clNull');
  IdentColor('clNone');
  IdentColor('clDefault');
  IdentColor('clBtnFace');
  IdentColor('clSkyBlue');
  IdentColor('clLegacySkyBlue');
  IdentColor('clLtGray');
  IdentColor('clDkGray');
  IdentColor('clGrey');
  IdentColor('clYellowgreen');
  IdentColor('clWebRed');
  IdentColor(' clRed');
  IdentColor('clRed ');
  IdentColor('Red');
  IdentColor('');

  TryColor('clRed');
  TryColor('clMenuBar');
  TryColor('$FF');
  TryColor('$00123456');
  TryColor('255');
  TryColor('-1');
  TryColor(' 12');
  TryColor('0x10');
  TryColor('$FFFFFFFF');
  TryColor('#FF0000');
  TryColor('#ff8000');
  TryColor('#abcdef');
  TryColor('#F00');
  TryColor('#1A2');
  TryColor('#FFFF');
  TryColor('#');
  TryColor('#1234567');
  TryColor(' #123');
  TryColor('#123 ');
  TryColor('#GGHHII');
  TryColor('#1G3456');
  TryColor('#121G56');
  TryColor('#12341G');
  TryColor('#12345 ');
  TryColor('#12-345');
  TryColor('#12G');
  TryColor('#0x1234');
  TryColor('xyz');
  TryColor('');
  TryColor('clWebRed');
  TryColor('12x');
  TryColor('$1G');
  TryColor('99999999999');
  TryColor('$100000000');

  StrColor('clBlue');
  StrColor('$00FF00');
  StrColor('#00FF00');
  StrColor('#ABC');
  StrColor('1234');
  StrColor('xyz');
  StrColor('');
  StrColor('clWebRed');
  StrColor(' clRed');
  StrColor('$100000000');
  StrColor('#FFFF');
  StrColor('#GG0000');
  StrColor('#');
end;

procedure Cursors;
begin
  CursorText(crDefault);
  CursorText(crNone);
  CursorText(crArrow);
  CursorText(crSize);
  CursorText(crSizeAll);
  CursorText(crHandPoint);
  CursorText(crSQLWait);
  CursorText(crHourGlass);
  CursorText(-23);
  CursorText(1);
  CursorText(100);
  CursorText(-32768);

  IdentCursor('crHandPoint');
  IdentCursor('CRHANDPOINT');
  IdentCursor('crSize');
  IdentCursor('crSizeAll');
  IdentCursor('crNone');
  IdentCursor('crDefault');
  IdentCursor('crhourglass');
  IdentCursor('xyz');
  IdentCursor('');

  StrCursor('crArrow');
  StrCursor('crSize');
  StrCursor('-21');
  StrCursor('5');
  StrCursor('$10');
  StrCursor('crNone');
  StrCursor('xyz');
  StrCursor('');
end;

procedure AlphaColors;
begin
  AlphaText(claRed);
  AlphaText(claNull);
  AlphaText(claBlack);
  AlphaText(claAqua);
  AlphaText(claGray);
  AlphaText(claAliceBlue);
  AlphaText(claYellowGreen);
  AlphaText($80FF0000);
  AlphaText($FF123456);
  AlphaText($00FF0000);
  AlphaText(TAlphaColorRec.LegacySkyBlue);

  IdentAlpha('claRed');
  IdentAlpha('CLARED');
  IdentAlpha('claCyan');
  IdentAlpha('claNull');
  IdentAlpha('Red');
  IdentAlpha('Null');
  IdentAlpha('clRed');
  IdentAlpha('CLBlue');
  IdentAlpha('clNull');
  IdentAlpha('cl');
  IdentAlpha('cla');
  IdentAlpha('clxRed');
  IdentAlpha('abRed');
  IdentAlpha('claXyz');
  IdentAlpha('claLegacySkyBlue');
  IdentAlpha('clLegacySkyBlue');
  IdentAlpha('x80FF0000');
  IdentAlpha('X80FF0000');
  IdentAlpha('x12');
  IdentAlpha('xFFFFFFFF');
  IdentAlpha('x100000000');
  IdentAlpha('xFFFFFFFFFFFFFFFF');
  IdentAlpha('x');
  IdentAlpha('x1G');
  IdentAlpha('x-1');
  IdentAlpha('x 12');
  IdentAlpha('x10000000000000000');
  IdentAlpha('xyz');
  IdentAlpha('Xa');
  IdentAlpha('#FF0000');
  IdentAlpha('$FF00FF00');
  IdentAlpha('');

  StrAlpha('claRed');
  StrAlpha('Red');
  StrAlpha('red');
  StrAlpha('Null');
  StrAlpha('CLARED');
  StrAlpha('clRed');
  StrAlpha('#FF0000');
  StrAlpha('#80FF0000');
  StrAlpha('#FFFFFFFF');
  StrAlpha('$FF00FF00');
  StrAlpha('16711680');
  StrAlpha('-1');
  StrAlpha('0x10');
  StrAlpha('x80FF0000');
  StrAlpha('x100000000');
  StrAlpha('$100000000');
  StrAlpha('#100000000');
  StrAlpha('xyz');
  StrAlpha('xx');
  StrAlpha('aRed');
  StrAlpha('claXyz');
  StrAlpha('Xyz');
  StrAlpha('#xyz');
  StrAlpha(' Red');
  StrAlpha('LegacySkyBlue');
  StrAlpha('');

  WriteLn('MakeColor ', IntToHex(MakeColor(1, 2, 3), 8), ' ', IntToHex(MakeColor($10, $20, $30, $40), 8), ' ',
    IntToHex(MakeColor(255, 0, 0, 0), 8));
  WriteLn('MakeColor with an opacity ', IntToHex(MakeColor(claRed, 0.5), 8), ' ', IntToHex(MakeColor(claRed, 0.3), 8), ' ',
    IntToHex(MakeColor(claRed, 0), 8), ' ', IntToHex(MakeColor(claRed, 1), 8), ' ', IntToHex(MakeColor($80123456, 0.5), 8),
    ' ', IntToHex(MakeColor($FF123456, 0.25), 8), ' ', IntToHex(MakeColor($01123456, 0.5), 8), ' ',
    IntToHex(MakeColor($03123456, 0.5), 8), ' ', IntToHex(MakeColor($C9123456, 0.5), 8), ' ',
    IntToHex(MakeColor($CB123456, 0.5), 8));
  WriteLn('MakeColor beyond 0 and 1 ', IntToHex(MakeColor($80123456, 1.5), 8), ' ', IntToHex(MakeColor($FF123456, 2), 8), ' ',
    IntToHex(MakeColor($FF123456, -0.5), 8), ' ', IntToHex(MakeColor($80123456, -2), 8));
end;

procedure Registration;
begin
  Registered('color before', TypeInfo(TColor), TColors.Red, 'clBlue');
  Registered('cursor before', TypeInfo(TCursor), crHandPoint, 'crArrow');
  Registered('alpha before', TypeInfo(TAlphaColor), Integer(claRed), 'claBlue');
  RegisterColorIntegerConsts;
  RegisterCursorIntegerConsts;
  RegisterAlphaColorIntegerConsts;
  Registered('color', TypeInfo(TColor), TColors.Red, 'clBlue');
  Registered('color without a name', TypeInfo(TColor), $123456, 'xyz');
  Registered('cursor', TypeInfo(TCursor), crHandPoint, 'crArrow');
  Registered('cursor without a name', TypeInfo(TCursor), 7, 'xyz');
  Registered('alpha', TypeInfo(TAlphaColor), Integer(claRed), 'claBlue');
  Registered('alpha by a short name', TypeInfo(TAlphaColor), Integer(claRed), 'Blue');
  Registered('alpha without a name', TypeInfo(TAlphaColor), $12345678, 'xyz');
  UnregisterIntegerConsts(TypeInfo(TColor), IdentToColor, ColorToIdent);
  Registered('color unregistered', TypeInfo(TColor), TColors.Red, 'clBlue');
  UnregisterIntegerConsts(TypeInfo(TCursor), IdentToCursor, CursorToIdent);
  Registered('cursor unregistered', TypeInfo(TCursor), crHandPoint, 'crArrow');
  UnregisterIntegerConsts(TypeInfo(TAlphaColor), IdentToAlphaColor, AlphaColorToIdent);
  Registered('alpha unregistered', TypeInfo(TAlphaColor), Integer(claRed), 'claBlue');
  RegisterIntegerConsts(TypeInfo(TColor), MyIdentToInt, MyIntToIdent);
  RegisterColorIntegerConsts;
  Registered('color after the program''s', TypeInfo(TColor), TColors.Red, 'clBlue');
  RegisterCursorIntegerConsts;
  RegisterIntegerConsts(TypeInfo(TCursor), MyIdentToInt, MyIntToIdent);
  RegisterCursorIntegerConsts;
  Registered('cursor, the program''s, cursor', TypeInfo(TCursor), crHandPoint, 'crArrow');
end;

procedure Lists;
var
  L: TLister;
begin
  L := TLister.Create;
  GetCursorValues(L.Add);
  L.Show('cursors', lkCursor);
  GetColorValues(L.Add);
  L.Show('colours', lkColor);
  GetAlphaColorValues(L.Add);
  L.Show('alpha colours', lkAlpha);
  L.Free;
end;

begin
  Hooks;
  Colors;
  Cursors;
  AlphaColors;
  Registration;
  Lists;
end.

(* Output:
TColorRec.Null 00000000, TAlphaColorRec.Null 00000000
ColorToRGB assigned TRUE TRUE
TColorRec.ColorToRGB FF00000F 000000FF 1FFFFFFF
TAlphaColorRec.ColorToRGB 000000FF 00563412
color 00000000: clBlack, ident TRUE clBlack
color 000000FF: clRed, ident TRUE clRed
color 00000080: clMaroon, ident TRUE clMaroon
color 00FFFF00: clAqua, ident TRUE clAqua
color 00FF00FF: clFuchsia, ident TRUE clFuchsia
color 00808080: clGray, ident TRUE clGray
color 00C0C0C0: clSilver, ident TRUE clSilver
color 00F0CAA6: clSkyBlue, ident TRUE clSkyBlue
color 00EBCE87: $00EBCE87, ident FALSE unchanged
color 00C0DCC0: clMoneyGreen, ident TRUE clMoneyGreen
color 00F0FBFF: clCream, ident TRUE clCream
color 00A4A0A0: clMedGray, ident TRUE clMedGray
color 1FFFFFFF: clNone, ident TRUE clNone
color 20000000: clDefault, ident TRUE clDefault
color FF00000F: clBtnFace, ident TRUE clBtnFace
color FF00001E: clMenuBar, ident TRUE clMenuBar
color FF000000: clScrollBar, ident TRUE clScrollBar
color FF000015: cl3DDkShadow, ident TRUE cl3DDkShadow
color FF00001A: clHotLight, ident TRUE clHotLight
color FF000019: $FF000019, ident FALSE unchanged
color 00123456: $00123456, ident FALSE unchanged
color 00A9A9A9: clDarkgray, ident TRUE clDarkgray
color 00FFF8F0: clAliceblue, ident TRUE clAliceblue
color 0032CD9A: clYellowgreen, ident TRUE clYellowgreen
color 0000A5FF: clOrange, ident TRUE clOrange
color 00D3D3D3: clLightgray, ident TRUE clLightgray
color FFFFFFFF: $FFFFFFFF, ident FALSE unchanged
color 00000005: $00000005, ident FALSE unchanged
color 80000000: $80000000, ident FALSE unchanged
ext 000000FF: clRed | $000000FF | #FF0000 | #F00
ext 00123456: $00123456 | $00123456 | #563412 | #563412
ext 00112233: $00112233 | $00112233 | #332211 | #321
ext 00FFFFFF: clWhite | $00FFFFFF | #FFFFFF | #FFF
ext FF00000F: clBtnFace | $FF00000F | #0000FF | #00F
ext 1FFFFFFF: clNone | $1FFFFFFF | #FFFF1F | #FFFF1F
ext 20000000: clDefault | $20000000 | #000020 | #000020
ext 00FFF8F0: clAliceblue | $00FFF8F0 | #F0F8FF | #F0F8FF
ext 0000AABB: $0000AABB | $0000AABB | #BBAA00 | #BA0
ext 0000FF00: clLime | $0000FF00 | #00FF00 | #0F0
ext FFFFFFFF: $FFFFFFFF | $FFFFFFFF | #FFFFFF | #FFF
ext 01000000: $01000000 | $01000000 | #000010 | #000010
ext 12345678: $12345678 | $12345678 | #563412 | #563412
ext FF123456: $FF123456 | $FF123456 | #3412FF | #3412FF
ext 01123456: $01123456 | $01123456 | #452311 | #452311
IdentToColor 'clRed': TRUE 000000FF
IdentToColor 'CLRED': TRUE 000000FF
IdentToColor 'clCyan': TRUE 00FFFF00
IdentToColor 'clAqua': TRUE 00FFFF00
IdentToColor 'clNull': TRUE 00000000
IdentToColor 'clNone': TRUE 1FFFFFFF
IdentToColor 'clDefault': TRUE 20000000
IdentToColor 'clBtnFace': TRUE FF00000F
IdentToColor 'clSkyBlue': TRUE 00F0CAA6
IdentToColor 'clLegacySkyBlue': TRUE 00F0CAA6
IdentToColor 'clLtGray': TRUE 00C0C0C0
IdentToColor 'clDkGray': TRUE 00808080
IdentToColor 'clGrey': TRUE 00808080
IdentToColor 'clYellowgreen': TRUE 0032CD9A
IdentToColor 'clWebRed': FALSE 00003039
IdentToColor ' clRed': FALSE 00003039
IdentToColor 'clRed ': FALSE 00003039
IdentToColor 'Red': FALSE 00003039
IdentToColor '': FALSE 00003039
TryStringToColor 'clRed': TRUE 000000FF
TryStringToColor 'clMenuBar': TRUE FF00001E
TryStringToColor '$FF': TRUE 000000FF
TryStringToColor '$00123456': TRUE 00123456
TryStringToColor '255': TRUE 000000FF
TryStringToColor '-1': TRUE FFFFFFFF
TryStringToColor ' 12': TRUE 0000000C
TryStringToColor '0x10': TRUE 00000010
TryStringToColor '$FFFFFFFF': TRUE FFFFFFFF
TryStringToColor '#FF0000': TRUE 000000FF
TryStringToColor '#ff8000': TRUE 000080FF
TryStringToColor '#abcdef': TRUE 00EFCDAB
TryStringToColor '#F00': TRUE 000000FF
TryStringToColor '#1A2': TRUE 0022AA11
TryStringToColor '#FFFF': FALSE 00000000
TryStringToColor '#': FALSE 00000000
TryStringToColor '#1234567': FALSE 00000000
TryStringToColor ' #123': FALSE 00000000
TryStringToColor '#123 ': FALSE 00000000
TryStringToColor '#GGHHII': FALSE 00000000
TryStringToColor '#1G3456': FALSE 00000000
TryStringToColor '#121G56': FALSE 00000012
TryStringToColor '#12341G': FALSE 00003412
TryStringToColor '#12345 ': FALSE 00003412
TryStringToColor '#12-345': FALSE 00000012
TryStringToColor '#12G': FALSE 00002211
TryStringToColor '#0x1234': FALSE 00000000
TryStringToColor 'xyz': FALSE 00000000
TryStringToColor '': FALSE 00000000
TryStringToColor 'clWebRed': FALSE 00000000
TryStringToColor '12x': FALSE 0000000C
TryStringToColor '$1G': FALSE 00000001
TryStringToColor '99999999999': FALSE 3B9AC9FF
TryStringToColor '$100000000': FALSE 10000000
StringToColor 'clBlue': 00FF0000
StringToColor '$00FF00': 0000FF00
StringToColor '#00FF00': 0000FF00
StringToColor '#ABC': 00CCBBAA
StringToColor '1234': 000004D2
StringToColor 'xyz': StringToColor 'xyz': EConvertError: 'xyz' is not a valid Delphi color value
StringToColor '': StringToColor '': EConvertError: '' is not a valid Delphi color value
StringToColor 'clWebRed': StringToColor 'clWebRed': EConvertError: 'clWebRed' is not a valid Delphi color value
StringToColor ' clRed': StringToColor ' clRed': EConvertError: ' clRed' is not a valid Delphi color value
StringToColor '$100000000': StringToColor '$100000000': EConvertError: '$100000000' is not a valid Delphi color value
StringToColor '#FFFF': StringToColor '#FFFF': EConvertError: '#FFFF' is not a valid Web color value
StringToColor '#GG0000': StringToColor '#GG0000': EConvertError: '#GG0000' is not a valid Web color value
StringToColor '#': StringToColor '#': EConvertError: '#' is not a valid Web color value
cursor 0: crDefault, ident TRUE crDefault
cursor -1: -1, ident FALSE unchanged
cursor -2: crArrow, ident TRUE crArrow
cursor -22: crSizeAll, ident TRUE crSizeAll
cursor -22: crSizeAll, ident TRUE crSizeAll
cursor -21: crHandPoint, ident TRUE crHandPoint
cursor -17: crSQLWait, ident TRUE crSQLWait
cursor -11: crHourGlass, ident TRUE crHourGlass
cursor -23: -23, ident FALSE unchanged
cursor 1: 1, ident FALSE unchanged
cursor 100: 100, ident FALSE unchanged
cursor -32768: -32768, ident FALSE unchanged
IdentToCursor 'crHandPoint': TRUE -21
IdentToCursor 'CRHANDPOINT': TRUE -21
IdentToCursor 'crSize': TRUE -22
IdentToCursor 'crSizeAll': TRUE -22
IdentToCursor 'crNone': FALSE 12345
IdentToCursor 'crDefault': TRUE 0
IdentToCursor 'crhourglass': TRUE -11
IdentToCursor 'xyz': FALSE 12345
IdentToCursor '': FALSE 12345
StringToCursor 'crArrow': -2
StringToCursor 'crSize': -22
StringToCursor '-21': -21
StringToCursor '5': 5
StringToCursor '$10': 16
StringToCursor 'crNone': StringToCursor 'crNone': EConvertError: 'crNone' is not a valid integer value
StringToCursor 'xyz': StringToCursor 'xyz': EConvertError: 'xyz' is not a valid integer value
StringToCursor '': StringToCursor '': EConvertError: '' is not a valid integer value
alpha FFFF0000: Red, ident TRUE claRed, color 000000FF
alpha 00000000: Null, ident TRUE claNull, color 00000000
alpha FF000000: Black, ident TRUE claBlack, color 00000000
alpha FF00FFFF: Aqua, ident TRUE claAqua, color 00FFFF00
alpha FF808080: Gray, ident TRUE claGray, color 00808080
alpha FFF0F8FF: Aliceblue, ident TRUE claAliceblue, color 00FFF8F0
alpha FF9ACD32: Yellowgreen, ident TRUE claYellowgreen, color 0032CD9A
alpha 80FF0000: #80FF0000, ident TRUE x80FF0000, color 000000FF
alpha FF123456: #FF123456, ident TRUE xFF123456, color 00563412
alpha 00FF0000: #00FF0000, ident TRUE x00FF0000, color 000000FF
alpha FFA6CAF0: #FFA6CAF0, ident TRUE xFFA6CAF0, color 00F0CAA6
IdentToAlphaColor 'claRed': TRUE FFFF0000
IdentToAlphaColor 'CLARED': TRUE FFFF0000
IdentToAlphaColor 'claCyan': TRUE FF00FFFF
IdentToAlphaColor 'claNull': TRUE 00000000
IdentToAlphaColor 'Red': FALSE 00003039
IdentToAlphaColor 'Null': FALSE 00003039
IdentToAlphaColor 'clRed': TRUE FFFF0000
IdentToAlphaColor 'CLBlue': TRUE FF0000FF
IdentToAlphaColor 'clNull': TRUE 00000000
IdentToAlphaColor 'cl': FALSE 00003039
IdentToAlphaColor 'cla': FALSE 00003039
IdentToAlphaColor 'clxRed': FALSE 00003039
IdentToAlphaColor 'abRed': FALSE 00003039
IdentToAlphaColor 'claXyz': FALSE 00003039
IdentToAlphaColor 'claLegacySkyBlue': FALSE 00003039
IdentToAlphaColor 'clLegacySkyBlue': FALSE 00003039
IdentToAlphaColor 'x80FF0000': TRUE 80FF0000
IdentToAlphaColor 'X80FF0000': FALSE 00003039
IdentToAlphaColor 'x12': TRUE 00000012
IdentToAlphaColor 'xFFFFFFFF': TRUE FFFFFFFF
IdentToAlphaColor 'x100000000': TRUE 00000000
IdentToAlphaColor 'xFFFFFFFFFFFFFFFF': TRUE FFFFFFFF
IdentToAlphaColor 'x': EConvertError: '$' is not a valid integer value 00003039
IdentToAlphaColor 'x1G': EConvertError: '$1G' is not a valid integer value 00003039
IdentToAlphaColor 'x-1': EConvertError: '$-1' is not a valid integer value 00003039
IdentToAlphaColor 'x 12': EConvertError: '$ 12' is not a valid integer value 00003039
IdentToAlphaColor 'x10000000000000000': EConvertError: '$10000000000000000' is not a valid integer value 00003039
IdentToAlphaColor 'xyz': EConvertError: '$yz' is not a valid integer value 00003039
IdentToAlphaColor 'Xa': FALSE 00003039
IdentToAlphaColor '#FF0000': FALSE 00003039
IdentToAlphaColor '$FF00FF00': FALSE 00003039
IdentToAlphaColor '': FALSE 00003039
StringToAlphaColor 'claRed': FFFF0000
StringToAlphaColor 'Red': FFFF0000
StringToAlphaColor 'red': FFFF0000
StringToAlphaColor 'Null': 00000000
StringToAlphaColor 'CLARED': FFFF0000
StringToAlphaColor 'clRed': FFFF0000
StringToAlphaColor '#FF0000': 00FF0000
StringToAlphaColor '#80FF0000': 80FF0000
StringToAlphaColor '#FFFFFFFF': FFFFFFFF
StringToAlphaColor '$FF00FF00': FF00FF00
StringToAlphaColor '16711680': 00FF0000
StringToAlphaColor '-1': FFFFFFFF
StringToAlphaColor '0x10': 00000010
StringToAlphaColor 'x80FF0000': 80FF0000
StringToAlphaColor 'x100000000': 00000000
StringToAlphaColor '$100000000': 00000000
StringToAlphaColor '#100000000': 00000000
StringToAlphaColor 'xyz': StringToAlphaColor 'xyz': EConvertError: '$yz' is not a valid integer value
StringToAlphaColor 'xx': StringToAlphaColor 'xx': EConvertError: '$x' is not a valid integer value
StringToAlphaColor 'aRed': StringToAlphaColor 'aRed': EConvertError: 'aRed' is not a valid integer value
StringToAlphaColor 'claXyz': StringToAlphaColor 'claXyz': EConvertError: 'claXyz' is not a valid integer value
StringToAlphaColor 'Xyz': StringToAlphaColor 'Xyz': EConvertError: 'Xyz' is not a valid integer value
StringToAlphaColor '#xyz': StringToAlphaColor '#xyz': EConvertError: '$xyz' is not a valid integer value
StringToAlphaColor ' Red': StringToAlphaColor ' Red': EConvertError: ' Red' is not a valid integer value
StringToAlphaColor 'LegacySkyBlue': StringToAlphaColor 'LegacySkyBlue': EConvertError: 'LegacySkyBlue' is not a valid integer value
StringToAlphaColor '': StringToAlphaColor '': EConvertError: '' is not a valid integer value
MakeColor FF010203 40102030 00FF0000
MakeColor with an opacity 7FFF0000 4CFF0000 00FF0000 FFFF0000 40123456 3F123456 00123456 01123456 64123456 65123456
MakeColor beyond 0 and 1 80123456 FF123456 81123456 00123456
color before: FALSE FALSE
cursor before: FALSE FALSE
alpha before: FALSE FALSE
color: TRUE TRUE TRUE clRed TRUE 00FF0000
color without a name: TRUE TRUE FALSE - FALSE 00000000
cursor: TRUE TRUE TRUE crHandPoint TRUE FFFFFFFE
cursor without a name: TRUE TRUE FALSE - FALSE 00000000
alpha: TRUE TRUE TRUE claRed TRUE FF0000FF
alpha by a short name: TRUE TRUE TRUE claRed FALSE 00000000
alpha without a name: TRUE TRUE TRUE x12345678  EConvertError: '$yz' is not a valid integer value
color unregistered: FALSE FALSE
cursor unregistered: FALSE FALSE
alpha unregistered: FALSE FALSE
color after the program's: TRUE TRUE TRUE mine TRUE 00000001
cursor, the program's, cursor: TRUE TRUE TRUE mine TRUE 00000001
cursors: 21
  crDefault=0 crArrow=-2 crCross=-3 crIBeam=-4 crSizeNESW=-6
  crSizeNS=-7 crSizeNWSE=-8 crSizeWE=-9 crUpArrow=-10 crHourGlass=-11
  crDrag=-12 crNoDrop=-13 crHSplit=-14 crVSplit=-15 crMultiDrag=-16
  crSQLWait=-17 crNo=-18 crAppStart=-19 crHelp=-20 crHandPoint=-21
  crSizeAll=-22
colours: 186
  clBlack=00000000 clMaroon=00000080 clGreen=00008000 clOlive=00008080 clNavy=00800000
  clPurple=00800080 clTeal=00808000 clGray=00808080 clSilver=00C0C0C0 clRed=000000FF
  clLime=0000FF00 clYellow=0000FFFF clBlue=00FF0000 clFuchsia=00FF00FF clAqua=00FFFF00
  clWhite=00FFFFFF clMoneyGreen=00C0DCC0 clSkyBlue=00F0CAA6 clCream=00F0FBFF clMedGray=00A4A0A0
  clActiveBorder=FF00000A clActiveCaption=FF000002 clAppWorkSpace=FF00000C clBackground=FF000001 clBtnFace=FF00000F
  clBtnHighlight=FF000014 clBtnShadow=FF000010 clBtnText=FF000012 clCaptionText=FF000009 clDefault=20000000
  clGradientActiveCaption=FF00001B clGradientInactiveCaption=FF00001C clGrayText=FF000011 clHighlight=FF00000D clHighlightText=FF00000E
  clHotLight=FF00001A clInactiveBorder=FF00000B clInactiveCaption=FF000003 clInactiveCaptionText=FF000013 clInfoBk=FF000018
  clInfoText=FF000017 clMenu=FF000004 clMenuBar=FF00001E clMenuHighlight=FF00001D clMenuText=FF000007
  clNone=1FFFFFFF clScrollBar=FF000000 cl3DDkShadow=FF000015 cl3DLight=FF000016 clWindow=FF000005
  clWindowFrame=FF000006 clWindowText=FF000008 clAliceblue=00FFF8F0 clAntiquewhite=00D7EBFA clAquamarine=00D4FF7F
  clAzure=00FFFFF0 clBeige=00DCF5F5 clBisque=00C4E4FF clBlanchedalmond=00CDEBFF clBlueviolet=00E22B8A
  clBrown=002A2AA5 clBurlywood=0087B8DE clCadetblue=00A09E5F clChartreuse=0000FF7F clChocolate=001E69D2
  clCoral=00507FFF clCornflowerblue=00ED9564 clCornsilk=00DCF8FF clCrimson=003C14DC clCyan=00FFFF00
  clDarkblue=008B0000 clDarkcyan=008B8B00 clDarkgoldenrod=000B86B8 clDarkgray=00A9A9A9 clDarkgreen=00006400
  clDarkgrey=00A9A9A9 clDarkkhaki=006BB7BD clDarkmagenta=008B008B clDarkolivegreen=002F6B55 clDarkorange=00008CFF
  clDarkorchid=00CC3299 clDarkred=0000008B clDarksalmon=007A96E9 clDarkseagreen=008FBC8F clDarkslateblue=008B3D48
  clDarkslategray=004F4F2F clDarkslategrey=004F4F2F clDarkturquoise=00D1CE00 clDarkviolet=00D30094 clDeeppink=009314FF
  clDeepskyblue=00FFBF00 clDimgray=00696969 clDimgrey=00696969 clDodgerblue=00FF901E clFirebrick=002222B2
  clFloralwhite=00F0FAFF clForestgreen=00228B22 clGainsboro=00DCDCDC clGhostwhite=00FFF8F8 clGold=0000D7FF
  clGoldenrod=0020A5DA clGreenyellow=002FFFAD clGrey=00808080 clHoneydew=00F0FFF0 clHotpink=00B469FF
  clIndianred=005C5CCD clIndigo=0082004B clIvory=00F0FFFF clKhaki=008CE6F0 clLavender=00FAE6E6
  clLavenderblush=00F5F0FF clLawngreen=0000FC7C clLemonchiffon=00CDFAFF clLightblue=00E6D8AD clLightcoral=008080F0
  clLightcyan=00FFFFE0 clLightgoldenrodyellow=00D2FAFA clLightgray=00D3D3D3 clLightgreen=0090EE90 clLightgrey=00D3D3D3
  clLightpink=00C1B6FF clLightsalmon=007AA0FF clLightseagreen=00AAB220 clLightskyblue=00FACE87 clLightslategray=00998877
  clLightslategrey=00998877 clLightsteelblue=00DEC4B0 clLightyellow=00E0FFFF clLtGray=00C0C0C0 clDkGray=00808080
  clLegacySkyBlue=00F0CAA6 clLimegreen=0032CD32 clLinen=00E6F0FA clMagenta=00FF00FF clMediumaquamarine=00AACD66
  clMediumblue=00CD0000 clMediumorchid=00D355BA clMediumpurple=00DB7093 clMediumseagreen=0071B33C clMediumslateblue=00EE687B
  clMediumspringgreen=009AFA00 clMediumturquoise=00CCD148 clMediumvioletred=008515C7 clMidnightblue=00701919 clMintcream=00FAFFF5
  clMistyrose=00E1E4FF clMoccasin=00B5E4FF clNavajowhite=00ADDEFF clOldlace=00E6F5FD clOlivedrab=00238E6B
  clOrange=0000A5FF clOrangered=000045FF clOrchid=00D670DA clPalegoldenrod=00AAE8EE clPalegreen=0098FB98
  clPaleturquoise=00EEEEAF clPalevioletred=009370DB clPapayawhip=00D5EFFF clPeachpuff=00B9DAFF clPeru=003F85CD
  clPink=00CBC0FF clPlum=00DDA0DD clPowderblue=00E6E0B0 clRosybrown=008F8FBC clRoyalblue=00E16941
  clSaddlebrown=0013458B clSalmon=007280FA clSandybrown=0060A4F4 clSeagreen=00578B2E clSeashell=00EEF5FF
  clSienna=002D52A0 clSlateblue=00CD5A6A clSlategray=00908070 clSlategrey=00908070 clSnow=00FAFAFF
  clSpringgreen=007FFF00 clSteelblue=00B48246 clTan=008CB4D2 clThistle=00D8BFD8 clTomato=004763FF
  clTurquoise=00D0E040 clViolet=00EE82EE clWheat=00B3DEF5 clWhitesmoke=00F5F5F5 clYellowgreen=0032CD9A
  clNull=00000000
alpha colours: 148
  Aliceblue=FFF0F8FF Antiquewhite=FFFAEBD7 Aqua=FF00FFFF Aquamarine=FF7FFFD4 Azure=FFF0FFFF
  Beige=FFF5F5DC Bisque=FFFFE4C4 Black=FF000000 Blanchedalmond=FFFFEBCD Blue=FF0000FF
  Blueviolet=FF8A2BE2 Brown=FFA52A2A Burlywood=FFDEB887 Cadetblue=FF5F9EA0 Chartreuse=FF7FFF00
  Chocolate=FFD2691E Coral=FFFF7F50 Cornflowerblue=FF6495ED Cornsilk=FFFFF8DC Crimson=FFDC143C
  Cyan=FF00FFFF Darkblue=FF00008B Darkcyan=FF008B8B Darkgoldenrod=FFB8860B Darkgray=FFA9A9A9
  Darkgreen=FF006400 Darkgrey=FFA9A9A9 Darkkhaki=FFBDB76B Darkmagenta=FF8B008B Darkolivegreen=FF556B2F
  Darkorange=FFFF8C00 Darkorchid=FF9932CC Darkred=FF8B0000 Darksalmon=FFE9967A Darkseagreen=FF8FBC8F
  Darkslateblue=FF483D8B Darkslategray=FF2F4F4F Darkslategrey=FF2F4F4F Darkturquoise=FF00CED1 Darkviolet=FF9400D3
  Deeppink=FFFF1493 Deepskyblue=FF00BFFF Dimgray=FF696969 Dimgrey=FF696969 Dodgerblue=FF1E90FF
  Firebrick=FFB22222 Floralwhite=FFFFFAF0 Forestgreen=FF228B22 Fuchsia=FFFF00FF Gainsboro=FFDCDCDC
  Ghostwhite=FFF8F8FF Gold=FFFFD700 Goldenrod=FFDAA520 Gray=FF808080 Green=FF008000
  Greenyellow=FFADFF2F Grey=FF808080 Honeydew=FFF0FFF0 Hotpink=FFFF69B4 Indianred=FFCD5C5C
  Indigo=FF4B0082 Ivory=FFFFFFF0 Khaki=FFF0E68C Lavender=FFE6E6FA Lavenderblush=FFFFF0F5
  Lawngreen=FF7CFC00 Lemonchiffon=FFFFFACD Lightblue=FFADD8E6 Lightcoral=FFF08080 Lightcyan=FFE0FFFF
  Lightgoldenrodyellow=FFFAFAD2 Lightgray=FFD3D3D3 Lightgreen=FF90EE90 Lightgrey=FFD3D3D3 Lightpink=FFFFB6C1
  Lightsalmon=FFFFA07A Lightseagreen=FF20B2AA Lightskyblue=FF87CEFA Lightslategray=FF778899 Lightslategrey=FF778899
  Lightsteelblue=FFB0C4DE Lightyellow=FFFFFFE0 Lime=FF00FF00 Limegreen=FF32CD32 Linen=FFFAF0E6
  Magenta=FFFF00FF Maroon=FF800000 Mediumaquamarine=FF66CDAA Mediumblue=FF0000CD Mediumorchid=FFBA55D3
  Mediumpurple=FF9370DB Mediumseagreen=FF3CB371 Mediumslateblue=FF7B68EE Mediumspringgreen=FF00FA9A Mediumturquoise=FF48D1CC
  Mediumvioletred=FFC71585 Midnightblue=FF191970 Mintcream=FFF5FFFA Mistyrose=FFFFE4E1 Moccasin=FFFFE4B5
  Navajowhite=FFFFDEAD Navy=FF000080 Oldlace=FFFDF5E6 Olive=FF808000 Olivedrab=FF6B8E23
  Orange=FFFFA500 Orangered=FFFF4500 Orchid=FFDA70D6 Palegoldenrod=FFEEE8AA Palegreen=FF98FB98
  Paleturquoise=FFAFEEEE Palevioletred=FFDB7093 Papayawhip=FFFFEFD5 Peachpuff=FFFFDAB9 Peru=FFCD853F
  Pink=FFFFC0CB Plum=FFDDA0DD Powderblue=FFB0E0E6 Purple=FF800080 Red=FFFF0000
  Rosybrown=FFBC8F8F Royalblue=FF4169E1 Saddlebrown=FF8B4513 Salmon=FFFA8072 Sandybrown=FFF4A460
  Seagreen=FF2E8B57 Seashell=FFFFF5EE Sienna=FFA0522D Silver=FFC0C0C0 Skyblue=FF87CEEB
  Slateblue=FF6A5ACD Slategray=FF708090 Slategrey=FF708090 Snow=FFFFFAFA Springgreen=FF00FF7F
  Steelblue=FF4682B4 Tan=FFD2B48C Teal=FF008080 Thistle=FFD8BFD8 Tomato=FFFF6347
  Turquoise=FF40E0D0 Violet=FFEE82EE Wheat=FFF5DEB3 White=FFFFFFFF Whitesmoke=FFF5F5F5
  Yellow=FFFFFF00 Yellowgreen=FF9ACD32 Null=00000000
*)
