program WindowsEndDragMonitorDpi;

{$APPTYPE CONSOLE}

{ Winapi.CommCtrl's ImageList_EndDrag and Winapi.ShellScaling's enumerations as Delphi's units declare them (TO-DO-PAS
  "Compile VCL: Winapi.CommCtrl's ImageList_EndDrag and Winapi.ShellScaling's TMonitorDpiType as Delphi Declares Them"),
  where Microsoft's metadata gives ImageList_EndDrag no result and MONITOR_DPI_TYPE and PROCESS_DPI_AWARENESS as integers
  with constants: ImageList_EndDrag a BOOL function, its result a Boolean's as the VCL's TDragImageList.EndDrag takes it,
  called as a statement and assigned to a procedural variable of Delphi's signature; MONITOR_DPI_TYPE (TMonitorDpiType)
  and PROCESS_DPI_AWARENESS (TProcessDpiAwareness) enumerations of four bytes, MDT_DEFAULT a member of the value of
  MDT_EFFECTIVE_DPI, each member named alone and by its type, as the VCL's TMonitor.GetPixelsPerInch names
  TMonitorDpiType.MDT_EFFECTIVE_DPI, in a case statement and by Succ, PROCESS_DPI_AWARENESS's members by their names in
  its type information; GetDpiForMonitor, GetProcessDpiAwareness and GetScaleFactorForMonitor called on the primary
  monitor and through procedural variables of Delphi's signatures, their results out parameters. The output is dcc64's. }

uses
  Winapi.Windows, Winapi.MultiMon, Winapi.CommCtrl, Winapi.ShlObj, Winapi.ShellScaling, System.Types, System.TypInfo;

type
  TEndDrag = function: BOOL stdcall;
  TGetDpiForMonitor = function(hmonitor: HMONITOR; dpiType: MONITOR_DPI_TYPE; out dpiX: UINT; out dpiY: UINT): HRESULT stdcall;
  TGetProcessDpiAwareness = function(hprocess: THandle; out value: PROCESS_DPI_AWARENESS): HRESULT stdcall;
  TGetScaleFactorForMonitor = function(hMon: HMONITOR; out pScale: DEVICE_SCALE_FACTOR): HRESULT stdcall;

function EndDrag: Boolean;
begin
  Result := ImageList_EndDrag;
end;

function TypeName(T: TMonitorDpiType): string;
begin
  case T of
    MDT_EFFECTIVE_DPI: Result := 'effective';
    MDT_ANGULAR_DPI: Result := 'angular';
    MDT_RAW_DPI: Result := 'raw';
  else
    Result := 'other';
  end;
end;

var
  Images: HIMAGELIST;
  Bitmap: HBITMAP;
  Ended: Boolean;
  EndDragOf: TEndDrag;
  T: TMonitorDpiType;
  M: MONITOR_DPI_TYPE;
  A: PROCESS_DPI_AWARENESS;
  P: TProcessDpiAwareness;
  Monitor: HMONITOR;
  X, Y, X2, Y2: UINT;
  Scale: DEVICE_SCALE_FACTOR;
  DpiOf: TGetDpiForMonitor;
  AwarenessOf: TGetProcessDpiAwareness;
  ScaleOf: TGetScaleFactorForMonitor;
begin
  Images := ImageList_Create(16, 16, ILC_COLOR32, 1, 1);
  Bitmap := CreateBitmap(16, 16, 1, 32, nil);
  WriteLn(ImageList_Add(Images, Bitmap, 0), ' ', ImageList_BeginDrag(Images, 0, 0, 0));
  Ended := EndDrag;
  WriteLn(Ended or not Ended);
  ImageList_BeginDrag(Images, 0, 0, 0);
  ImageList_EndDrag;
  EndDragOf := ImageList_EndDrag;
  WriteLn(Assigned(EndDragOf), ' ', @EndDragOf = @ImageList_EndDrag);
  ImageList_BeginDrag(Images, 0, 0, 0);
  EndDragOf;
  DeleteObject(Bitmap);
  WriteLn(ImageList_Destroy(Images));

  WriteLn(SizeOf(MONITOR_DPI_TYPE), ' ', SizeOf(TMonitorDpiType), ' ', SizeOf(PROCESS_DPI_AWARENESS), ' ',
    SizeOf(TProcessDpiAwareness));
  WriteLn(Ord(Low(TMonitorDpiType)), ' ', Ord(High(TMonitorDpiType)), ' ', Ord(Low(PROCESS_DPI_AWARENESS)), ' ',
    Ord(High(PROCESS_DPI_AWARENESS)));
  WriteLn(Ord(MDT_EFFECTIVE_DPI), ' ', Ord(MDT_ANGULAR_DPI), ' ', Ord(MDT_RAW_DPI), ' ', Ord(MDT_DEFAULT));
  WriteLn(Ord(TMonitorDpiType.MDT_EFFECTIVE_DPI), ' ', Ord(TMonitorDpiType.MDT_RAW_DPI), ' ',
    Ord(MONITOR_DPI_TYPE.MDT_ANGULAR_DPI), ' ', Ord(TMonitorDpiType.MDT_DEFAULT));
  T := TMonitorDpiType.MDT_DEFAULT;
  M := T;
  WriteLn(T = MDT_EFFECTIVE_DPI, ' ', M = MDT_DEFAULT, ' ', TypeName(T), ' ', TypeName(MDT_RAW_DPI), ' ',
    TypeName(Succ(MDT_DEFAULT)), ' ', Ord(Succ(MDT_DEFAULT)));
  WriteLn(Ord(PROCESS_DPI_UNAWARE), ' ', Ord(PROCESS_SYSTEM_DPI_AWARE), ' ', Ord(PROCESS_PER_MONITOR_DPI_AWARE), ' ',
    Ord(PROCESS_DPI_AWARENESS.PROCESS_SYSTEM_DPI_AWARE), ' ', Ord(TProcessDpiAwareness.PROCESS_PER_MONITOR_DPI_AWARE));
  WriteLn(GetEnumName(TypeInfo(PROCESS_DPI_AWARENESS), 0), ' ', GetEnumName(TypeInfo(TProcessDpiAwareness), 2));

  Monitor := MonitorFromPoint(Point(0, 0), MONITOR_DEFAULTTOPRIMARY);
  WriteLn(GetDpiForMonitor(Monitor, TMonitorDpiType.MDT_EFFECTIVE_DPI, X, Y) = S_OK, ' ', X >= 96, ' ', X = Y);
  WriteLn(GetDpiForMonitor(Monitor, MDT_DEFAULT, X2, Y2) = S_OK, ' ', X2 = X, ' ', Y2 = Y);
  DpiOf := GetDpiForMonitor;
  X2 := 0;
  WriteLn(DpiOf(Monitor, MDT_EFFECTIVE_DPI, X2, Y2) = S_OK, ' ', X2 = X, ' ', Y2 = Y);
  AwarenessOf := GetProcessDpiAwareness;
  WriteLn(GetProcessDpiAwareness(0, A) = S_OK, ' ', AwarenessOf(0, P) = S_OK, ' ', A = P, ' ',
    A in [PROCESS_DPI_UNAWARE..PROCESS_PER_MONITOR_DPI_AWARE]);
  ScaleOf := GetScaleFactorForMonitor;
  WriteLn(ScaleOf(Monitor, Scale) = S_OK, ' ', Integer(Scale) >= 100);
end.

(* Output:
0 TRUE
TRUE
TRUE TRUE
TRUE
4 4 4 4
0 2 0 2
0 1 2 0
0 2 1 0
TRUE TRUE effective raw angular 1
0 1 2 1 2
PROCESS_DPI_UNAWARE PROCESS_PER_MONITOR_DPI_AWARE
TRUE TRUE TRUE
TRUE TRUE TRUE
TRUE TRUE TRUE
TRUE TRUE TRUE TRUE
TRUE TRUE
*)
