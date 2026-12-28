program WindowsDeclarations;
{ What Delphi's Windows units and the VCL take from System, System.Types and SysUtils (TO-DO-PAS "Native Pascal: System's
  and System.Types' Declarations for Delphi's Windows Units"): the types' sizes; the program's module (MainInstance,
  LibModuleList, EnumModules, FindResourceHInstance, IsConsole, CmdShow, InitProc); a resource string's record of Native
  Pascal's layout and LoadResString; AllocMem, GetMemory, ReallocMemory and FreeMemory; characters of a code page
  (UnicodeFromLocaleChars, LocaleCharsFromUnicode, UTF8EncodeToShortString empty past 255 bytes, UTF8ToWideString);
  the pointers' names (PPChar, MarshaledString, PByteArray); TSmallPoint and SmallPoint; TRect's corners as variables,
  Empty, IntersectsWith, SetLocation and its width and height set; the routines of rectangles; TPointF and TRectF;
  RT_RCDATA and DWORD. }
uses
  System.Types, SysUtils;

const
  Hello: array[0..5] of Char = 'hello'#0;

var
  Modules: Integer;
  Rec: TResStringRec;
  Memory: PByte;
  I, Count: Integer;
  Zeros: Boolean;
  Wide: string;
  Bytes: RawByteString;
  Short: ShortString;
  Text: PChar;
  Texts: PPChar;
  Marshaled: MarshaledString;
  Buffer: array[0..3] of Byte;
  Elements: PByteArray;
  Small: TSmallPoint;
  R, S: TRect;
  F: TRectF;
  Day: TDate;
  Moment: TTime;

function CountModule(Instance: NativeInt; Data: Pointer): Boolean;
begin
  Inc(PInteger(Data)^);
  Result := Instance = NativeInt(HInstance);
end;

procedure Shift(var P: TPoint; DX: Integer);
begin
  Inc(P.X, DX);
end;

function Show(const R: TRect): string;
begin
  Result := Format('(%d,%d,%d,%d)', [R.Left, R.Top, R.Right, R.Bottom]);
end;

begin
  WriteLn('sizes: ', SizeOf(DWORD), ' ', SizeOf(IntPtr), ' ', SizeOf(UIntPtr), ' ', SizeOf(HMODULE), ' ', SizeOf(HRSRC), ' ',
    SizeOf(TSmallPoint), ' ', SizeOf(TPointF), ' ', SizeOf(TSizeF), ' ', SizeOf(TRectF), ' ', SizeOf(TRect), ' ',
    SizeOf(TResStringRec), ' ', SizeOf(TLibModule));

  Modules := 0;
  EnumModules(CountModule, @Modules);
  WriteLn('module: ', MainInstance = HInstance, ' ', LibModuleList^.Instance = HInstance, ' ', LibModuleList^.Next = nil, ' ',
    Modules, ' ', FindResourceHInstance(HInstance) = HInstance, ' ', IsConsole, ' ', CmdShow >= 0, ' ', InitProc = nil);

  Rec.Module := nil;
  Rec.Identifier := NativeUInt(@Hello[0]);
  WriteLn('resource: ', LoadResString(@Rec), ' ', LoadResString(nil) = '');

  Memory := AllocMem(64);
  Zeros := True;
  for I := 0 to 63 do
    if PByte(NativeUInt(Memory) + NativeUInt(I))^ <> 0 then Zeros := False;
  Memory := ReallocMemory(Memory, 128);
  WriteLn('memory: ', Zeros, ' ', Memory <> nil, ' ', FreeMemory(Memory), ' ', FreeMemory(nil), ' ', FreeMemory(GetMemory(8)));

  Wide := 'h' + #$E9 + 'llo';
  Bytes := UTF8Encode(Wide);
  Count := UnicodeFromLocaleChars(65001, 0, PAnsiChar(Bytes), Length(Bytes), nil, 0);
  Write('code pages: ', Length(Bytes), ' ', Count, ' ', LocaleCharsFromUnicode(65001, 0, PChar(Wide), Length(Wide), nil, 0, nil, nil));
  Short := UTF8EncodeToShortString(Wide);
  Write(' ', Length(Short), ' ', Ord(Short[2]), ' ', Ord(Short[3]));
  Short := UTF8EncodeToShortString(StringOfChar(#$E9, 200));
  WriteLn(' ', Length(Short), ' ', UTF8ToWideString(Bytes) = Wide, ' ', Ord(DefaultTextLineBreakStyle));

  Text := 'abc';
  Texts := @Text;
  Marshaled := 'xyz';
  Elements := @Buffer;
  Elements^[2] := 7;
  Day := 2.5;
  Moment := Day;
  WriteLn('pointers: ', string(Texts^), ' ', string(Marshaled), ' ', Buffer[2], ' ', Moment:0:1);

  Small := SmallPoint($00050003);
  Write('small points: ', Small.x, ' ', Small.y);
  Small := SmallPoint(70000, -1);
  WriteLn(' ', Small.x, ' ', Small.y, ' ', SmallPoint(3, 5) = TSmallPoint.Create(3, 5), ' ', SmallPoint(0, 0).IsZero);

  R := Rect(10, 20, 110, 70);
  Shift(R.TopLeft, 5);
  Write('rects: ', R.TopLeft.X, ' ', R.Left, ' ', R.BottomRight.Y);
  R.Width := 50;
  R.Height := 40;
  Write(' ', Show(R));
  R.SetLocation(0, 0);
  Write(' ', Show(R), ' ', R.IntersectsWith(Rect(49, 39, 60, 60)), ' ', R.IntersectsWith(Rect(50, 0, 60, 10)));
  WriteLn(' ', TRect.Empty.IsEmpty, ' ', RectWidth(R), ' ', RectHeight(R), ' ', CenterPoint(R).X, ' ', CenterPoint(R).Y);

  S := Rect(0, 0, 100, 100);
  Write('routines: ', Show(SplitRect(S, srLeft, 10)), ' ', Show(SplitRect(S, srBottom, 0.25)), ' ',
    Show(CenteredRect(S, Rect(0, 0, 11, 21))));
  R := Rect(0, 0, 20, 10);
  WriteLn(' ', Show(RectCenter(R, S)), ' ', Show(R));

  F := TRectF.Create(Rect(1, 2, 5, 10));
  Write('reals: ', F.Width:0:1, ' ', F.Height:0:1, ' ', F.CenterPoint.X:0:1, ' ', F.TopLeft.Y:0:1);
  F := TRectF.Create(0.25, 0.75, 10.4, 20.6);
  WriteLn(' ', Show(F.Round), ' ', Show(F.Truncate), ' ', TPointF.Create(Point(3, 4)).Round.Y, ' ', TRectF.Empty.IsEmpty);

  WriteLn('constants: ', NativeUInt(RT_RCDATA), ' ', DWORD(-1), ' ', System.Types.PByte(@Buffer[2])^);
end.

(* Output:
sizes: 4 8 8 8 8 4 8 8 16 16 16 56
module: TRUE TRUE TRUE 1 TRUE TRUE TRUE TRUE
resource: hello TRUE
memory: TRUE TRUE 0 0 0
code pages: 6 5 6 6 195 169 0 TRUE 1
pointers: abc xyz 7 2.5
small points: 3 5 4464 -1 TRUE TRUE
rects: 15 15 70 (15,20,65,60) (0,0,50,40) TRUE FALSE TRUE 50 40 25 20
routines: (0,0,10,100) (0,75,100,100) (45,40,56,61) (40,45,60,55) (40,45,60,55)
reals: 4.0 8.0 3.0 2.0 (0,1,10,21) (0,0,10,20) 4 TRUE
constants: 10 4294967295 7
*)
