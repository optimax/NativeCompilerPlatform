program WindowsParameterModes;

{$APPTYPE CONSOLE}

{ Windows routines called with Delphi's parameter modes and overloads (TO-DO-PAS "Compile VCL: Delphi's Parameter Modes
  and String Overloads in the Windows Units"), as the VCL calls them: a const TRect beside a PRect, a var record beside its
  pointer, a var Integer or TRect for SystemParametersInfo's Pointer, untyped var and const arrays, var Cardinals and
  Integers where the metadata gives pointers, pointers where it gives records, a string where the routine takes a PChar,
  and the common controls' macros' overloads. The output is dcc64's, built with Delphi's units. }

uses
  Winapi.Windows, Winapi.Messages, Winapi.CommCtrl, Winapi.MultiMon, Winapi.Imm, Winapi.ActiveX, Winapi.ShlObj,
  Winapi.Wincodec, Winapi.UxTheme, System.Types, System.SysUtils;

function ThreadMain(Parameter: Pointer): DWORD; stdcall;
begin
  Result := 7;
end;

var
  FontCount: Integer;

function CountFont(var LogFont: TLogFont; var Metric: TTextMetric; FontType: DWORD; Data: LPARAM): Integer; stdcall;
begin
  Inc(PInteger(Data)^);
  Result := Ord(PInteger(Data)^ < 3);
end;

var
  Wnd, Tree, Picker: HWND;
  DC, MemDC: HDC;
  R, R2: TRect;
  Size1, Size2: TSize;
  S: string;
  Lines, CX, CY: Integer;
  Placement: TWindowPlacement;
  Pid, ThreadId, Conversion, Sentence, Code, Eaten, Attributes: Cardinal;
  Images: HIMAGELIST;
  HotSpot, Position: TPoint;
  KeyState: TKeyboardState;
  Pal: HPALETTE;
  LogPal: record
    Header: TLogPalette;
    More: array[0..1] of TPaletteEntry;
  end;
  Entries: array[0..2] of TPaletteEntry;
  Header: TBitmapInfoHeader;
  Info: TBitmapInfo;
  Bitmap: HBITMAP;
  Monitor: HMONITOR;
  MonInfo: TMonitorInfo;
  Track: TTrackMouseEvent;
  Layouts: array[0..31] of HKL;
  Event, Thread: THandle;
  Points: array[0..2] of TPoint;
  Counts: array[0..0] of DWORD;
  Controls: TInitCommonControlsEx;
  Insert: TTVInsertStruct;
  Item: TTVItemEx;
  Root: HTREEITEM;
  Buffer: array[0..63] of Char;
  Desktop: IShellFolder;
  Pidl: PItemIDList;
  Factory: IWICImagingFactory;
  WicBitmap: IWICBitmap;
  Pixels: array[0..15] of Byte;
  Options: TDTTOpts;
  Updated: BOOL;
begin
  Wnd := CreateWindowEx(0, 'STATIC', 'Before', WS_POPUP, 0, 0, 200, 100, 0, 0, HInstance, nil);
  R := Rect(10, 10, 50, 40);
  Writeln('rects ', InvalidateRect(Wnd, R, False), ' ', InvalidateRect(Wnd, @R, False), ' ', InvalidateRect(Wnd, nil, True), ' ',
    ValidateRect(Wnd, R), ' ', ValidateRect(Wnd, nil), ' ', RedrawWindow(Wnd, R, 0, RDW_INVALIDATE), ' ',
    RedrawWindow(Wnd, nil, 0, RDW_VALIDATE));
  R2 := Rect(0, 0, 200, 100);
  ScrollWindowEx(Wnd, 0, 5, R2, R2, 0, nil, 0);
  ScrollWindowEx(Wnd, 0, -5, nil, nil, 0, nil, 0);
  Writeln('scroll');
  Updated := GetUpdateRect(Wnd, nil, False);
  Writeln('update ', Updated = GetUpdateRect(Wnd, R, False));
  Placement.length := SizeOf(Placement);
  Writeln('placement ', GetWindowPlacement(Wnd, Placement), ' ', GetWindowPlacement(Wnd, @Placement), ' ',
    SetWindowPlacement(Wnd, Placement), ' ', SetWindowPlacement(Wnd, @Placement), ' ', Placement.rcNormalPosition.Right);
  Writeln('parameters ', SystemParametersInfo(SPI_GETWHEELSCROLLLINES, 0, Lines, 0), ' ',
    SystemParametersInfo(SPI_GETWORKAREA, 0, R, 0), ' ', R.Right > R.Left, ' ', SystemParametersInfo(SPI_GETWORKAREA, 0, @R2, 0),
    ' ', R2.Right = R.Right);
  Writeln('process ', GetWindowThreadProcessId(Wnd, Pid) = GetCurrentThreadId, ' ', Pid = GetCurrentProcessId, ' ',
    GetWindowThreadProcessId(Wnd, nil) = GetCurrentThreadId);
  S := 'Delphi';
  DC := GetDC(Wnd);
  R := Rect(0, 0, 0, 0);
  R2 := R;
  Writeln('text ', DrawText(DC, S, Length(S), R, DT_CALCRECT) = DrawText(DC, PChar(S), -1, R2, DT_CALCRECT), ' ',
    R.Right = R2.Right, ' ', DrawText(DC, 'Delphi', -1, R2, DT_CALCRECT) > 0, ' ', R.Right = R2.Right);
  Writeln('extent ', GetTextExtentPoint32(DC, S, Length(S), Size1), ' ', GetTextExtentPoint32(DC, PChar(S), Length(S), Size2), ' ',
    (Size1.cx = Size2.cx) and (Size1.cx = R.Right));
  FontCount := 0;
  EnumFonts(DC, nil, @CountFont, Pointer(@FontCount));
  Writeln('fonts ', FontCount);
  Options.dwSize := SizeOf(Options);
  Writeln('theme ', DrawThemeTextEx(0, DC, 0, 0, S, -1, DT_CALCRECT, R, Options) =
    DrawThemeTextEx(0, DC, 0, 0, PChar(S), -1, DT_CALCRECT, @R, Options));
  ReleaseDC(Wnd, DC);
  Writeln('window text ', SetWindowText(Wnd, S), ' ', GetWindowText(Wnd, Buffer, Length(Buffer)), ' ', PChar(@Buffer[0]));
  Images := ImageList_Create(16, 24, ILC_COLOR32, 1, 1);
  Writeln('images ', ImageList_GetIconSize(Images, CX, CY), ' ', CX, ' ', CY, ' ', ImageList_GetDragImage(nil, HotSpot) = 0, ' ',
    ImageList_GetDragImage(nil, nil) = 0);
  ImageList_Destroy(Images);
  Writeln('keyboard ', GetKeyboardState(KeyState), ' ', SetKeyboardState(KeyState), ' ',
    GetKeyboardLayoutList(Length(Layouts), Layouts) > 0);
  LogPal.Header.palVersion := $300;
  LogPal.Header.palNumEntries := 3;
  LogPal.Header.palPalEntry[0].peRed := 10;
  LogPal.More[0].peGreen := 20;
  LogPal.More[1].peBlue := 30;
  Pal := CreatePalette(LogPal.Header);
  Writeln('palette ', Pal <> 0, ' ', GetPaletteEntries(Pal, 0, 3, Entries), ' ', Entries[0].peRed, ' ', Entries[1].peGreen, ' ',
    Entries[2].peBlue);
  DeleteObject(Pal);
  Pal := CreatePalette(PLogPalette(@LogPal));
  Writeln('palette pointer ', Pal <> 0, ' ', GetPaletteEntries(Pal, 1, 2, Entries), ' ', Entries[0].peGreen);
  DeleteObject(Pal);
  MemDC := CreateCompatibleDC(0);
  FillChar(Header, SizeOf(Header), 0);
  Header.biSize := SizeOf(Header);
  Header.biWidth := 4;
  Header.biHeight := 4;
  Header.biPlanes := 1;
  Header.biBitCount := 32;
  Info.bmiHeader := Header;
  Bitmap := CreateDIBitmap(MemDC, Header, 0, nil, Info, DIB_RGB_COLORS);
  Writeln('bitmap ', Bitmap <> 0, ' ', GetCurrentPositionEx(MemDC, @Position), ' ', Position.X, ' ', Position.Y);
  Points[0] := Point(0, 0);
  Points[1] := Point(3, 3);
  Points[2] := Point(0, 3);
  Counts[0] := 3;
  Writeln('poly ', PolyPolyline(MemDC, Points, Counts, 1));
  DeleteObject(Bitmap);
  DeleteDC(MemDC);
  R := Rect(0, 0, 10, 10);
  Monitor := MonitorFromRect(@R, MONITOR_DEFAULTTONEAREST);
  MonInfo.cbSize := SizeOf(MonInfo);
  Writeln('monitor ', Monitor <> 0, ' ', GetMonitorInfo(Monitor, @MonInfo), ' ', MonInfo.rcMonitor.Right > MonInfo.rcMonitor.Left);
  Track.cbSize := SizeOf(Track);
  Track.dwFlags := TME_QUERY;
  Writeln('track ', _TrackMouseEvent(@Track));
  Writeln('imm ', ImmGetConversionStatus(0, Conversion, Sentence), ' ', ImmSetCompositionWindow(0, nil), ' ',
    ImmSetCompositionFont(0, nil));
  Event := CreateEvent(nil, True, True, nil);
  Writeln('wait ', MsgWaitForMultipleObjects(1, Event, False, 0, 0));
  CloseHandle(Event);
  Thread := CreateThread(nil, 0, @ThreadMain, nil, 0, ThreadId);
  Code := WaitForSingleObject(Thread, INFINITE);
  Writeln('thread ', ThreadId <> 0, ' ', Code);
  CloseHandle(Thread);
  Controls.dwSize := SizeOf(Controls);
  Controls.dwICC := ICC_TREEVIEW_CLASSES or ICC_DATE_CLASSES;
  InitCommonControlsEx(Controls);
  Tree := CreateWindowEx(0, WC_TREEVIEW, '', WS_CHILD, 0, 0, 100, 100, Wnd, 0, HInstance, nil);
  FillChar(Insert, SizeOf(Insert), 0);
  Insert.hParent := TVI_ROOT;
  Insert.hInsertAfter := TVI_LAST;
  Insert.item.mask := TVIF_TEXT;
  Insert.item.pszText := 'Root';
  Root := TreeView_InsertItem(Tree, Insert);
  FillChar(Item, SizeOf(Item), 0);
  Item.mask := TVIF_TEXT or TVIF_HANDLE;
  Item.hItem := Root;
  Item.pszText := 'Renamed';
  Writeln('tree ', TreeView_SetItem(Tree, Item));
  Picker := CreateWindowEx(0, DATETIMEPICK_CLASS, '', WS_CHILD, 0, 0, 100, 20, Wnd, 0, HInstance, nil);
  S := 'yyyy';
  Writeln('picker ', DateTime_SetFormat(Picker, S), ' ', DateTime_SetFormat(Picker, PChar(S)));
  DestroyWindow(Wnd);
  CoInitialize(nil);
  SHGetDesktopFolder(Desktop);
  S := 'C:\';
  Attributes := 0;
  Writeln('shell ', Desktop.ParseDisplayName(0, nil, PChar(S), Eaten, Pidl, Attributes), ' ', Eaten, ' ',
    SHGetPathFromIDList(Pidl, Buffer), ' ', PChar(@Buffer[0]));
  CoTaskMemFree(Pidl);
  Desktop := nil;
  if Succeeded(CoCreateInstance(CLSID_WICImagingFactory, nil, CLSCTX_INPROC_SERVER, IWICImagingFactory, Factory)) then
  begin
    Bitmap := CreateBitmap(2, 2, 1, 32, nil);
    Factory.CreateBitmapFromHBITMAP(Bitmap, 0, WICBitmapUseAlpha, WicBitmap);
    Writeln('pixels ', WicBitmap.CopyPixels(nil, 8, Length(Pixels), @Pixels[0]));
    DeleteObject(Bitmap);
  end;
  WicBitmap := nil;
  Factory := nil;
  CoUninitialize;
end.

(* Output:
rects TRUE TRUE TRUE TRUE TRUE TRUE TRUE
scroll
update TRUE
placement TRUE TRUE TRUE TRUE 200
parameters TRUE TRUE TRUE TRUE TRUE
process TRUE TRUE TRUE
text TRUE TRUE TRUE TRUE
extent TRUE TRUE TRUE
fonts 3
theme TRUE
window text TRUE 6 Delphi
images TRUE 16 24 TRUE TRUE
keyboard TRUE TRUE TRUE
palette TRUE 3 10 20 30
palette pointer TRUE 2 20
bitmap TRUE TRUE 0 0
poly TRUE
monitor TRUE TRUE TRUE
track TRUE
imm FALSE FALSE FALSE
wait 0
thread TRUE 0
tree TRUE
picker TRUE TRUE
shell 0 0 TRUE C:\
pixels 0
*)
