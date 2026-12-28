program WindowsPointers;
{ What the binder refused in Delphi's Windows units and the VCL (TO-DO-PAS "Native Pascal: Delphi's Windows Units'
  Assignments, Pointers and Lookups"): an untyped pointer given to a procedural variable (Winapi.CommCtrl's
  _ImageList_ReadEx := GetProcAddress(…)); pointer arithmetic on System's PByte and on a pointer type declared where
  POINTERMATH is on, outside the directive (Delphi's PPointer(PByte(@GSSegBase) + $20)^); resource strings as an
  initialized array's elements (Vcl.Menus' MenuKeyCaps), and their addresses, which LoadResString reads as PResStringRecs
  (Vcl.Buttons' BitBtnCaptions); an interface type as a constant, its GUID (Winapi.ShlObj's IDefViewID = IUnknown); the
  unit ResourceShapes' resource strings, from its .nlib too. Delphi's dcc64 37.0 prints the same. }
uses
  Winapi.Windows, System.SysUtils, ResourceShapes;

type
  TStrLen = function(Text: PChar): Integer; stdcall;
{$POINTERMATH ON}
  PCounts = ^Word;
{$POINTERMATH OFF}
  TKeyCap = (kcBack, kcTab, kcEnter);
  TPair = record
    Low, High: Integer;
  end;

  IShape = interface
    ['{12345678-9ABC-4DEF-8123-456789ABCDEF}']
  end;

resourcestring
  SBack = 'BkSp';
  STab = 'Tab';
  SEnter = 'Enter';
  SOK = 'OK';

const
  KeyCaps: array[TKeyCap] of string = (SBack, STab, SEnter);
  Captions: array[0..1] of Pointer = (nil, @SOK);
  IShapeID = IShape;

var
  Address: Pointer;
  StrLength: TStrLen;
  Bytes: array[0..7] of Byte;
  Counts: array[0..3] of Word;
  Pair: TPair;
  Cap: TKeyCap;
  Caption: PResStringRec;
  Guid: TGUID;
  I: Integer;

begin
  Address := GetProcAddress(GetModuleHandle('kernel32.dll'), 'lstrlenW');
  StrLength := Address;
  WriteLn('lstrlenW: ', StrLength('Native Pascal'));
  StrLength := GetProcAddress(GetModuleHandle('kernel32.dll'), 'lstrlenW');
  WriteLn('lstrlenW again: ', StrLength('Pascal'));

  for I := 0 to 7 do
    Bytes[I] := I * 3;
  WriteLn('PByte + 5: ', (PByte(@Bytes) + 5)^, ', PByte - 2: ', (PByte(@Bytes[7]) - 2)^);
  for I := 0 to 3 do
    Counts[I] := 100 + I;
  WriteLn('PCounts + 2: ', (PCounts(@Counts) + 2)^, ', PCounts[3]: ', PCounts(@Counts)[3]);
  Pair.Low := 7;
  Pair.High := 11;
  WriteLn('high: ', PInteger(PByte(@Pair) + SizeOf(Integer))^);

  for Cap := Low(TKeyCap) to High(TKeyCap) do
    Write(KeyCaps[Cap], Copy(' ', 1, Ord(Cap < High(TKeyCap))));
  WriteLn;
  WriteLn('captions: ', LoadResString(Captions[1]), ', nil: ''', LoadResString(Captions[0]), '''');
  Caption := @SEnter;
  WriteLn('caption: ', LoadResString(Caption), ', ', SOK);

  Guid := IShapeID;
  WriteLn('guid: ', IntToHex(Guid.D1, 8), ' ', IntToHex(Guid.D4[7], 2), ', equal: ', IsEqualGUID(IShapeID, Guid));

  WriteLn('answers: ', Answer(True), ' ', Answer(False), ', ', LoadResString(@SYes), ' ', SNo, ' ', LoadResString(Answers[False]));
end.

(* Output:
lstrlenW: 13
lstrlenW again: 6
PByte + 5: 15, PByte - 2: 15
PCounts + 2: 102, PCounts[3]: 103
high: 11
BkSp Tab Enter
captions: OK, nil: ''
caption: Enter, OK
guid: 12345678 EF, equal: TRUE
answers: Yes No, Yes No No
*)

(* Libraries: ResourceShapes *)
