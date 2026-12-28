unit System.Win.Taskbar;

{ Delphi's System.Win.Taskbar (TO-DO-PAS "Compile VCL: System.Win.TaskbarCore and System.Win.Taskbar"): TWinTaskbar,
  Windows' taskbar list (CLSID_TaskbarList) through ITaskbarList, ITaskbarList2, ITaskbarList3 and ITaskbarList4, on
  which System.Win.TaskbarCore's TTaskbarBase shows a window's progress, overlay icon, thumbnail buttons, clip and tabs.
  Create makes the object (CreateComObject: EOleSysError where COM refuses, without CoInitialize among others), asks it
  for the other three interfaces and calls HrInit (ETaskbarException with its error where it fails). Each method calls
  its interface's method of the name, keeps the HRESULT in LastError and is True where it succeeded (S_FALSE too); one
  whose interface the object lacks raises ETaskbarException naming it. The routines without a window give MainWindow's,
  which is the thread's active window (GetActiveWindow) where none was given, kept once found; so do the progress
  routines with a tab's window, which they leave aside, as Delphi 13's do. ThumbBarAddButtons of no buttons calls
  nothing and is True. Written for Native Pascal from the unit's interface and dcc64 37.0's behaviour: nothing in it is
  copied from Delphi's run-time library. }

interface

uses
  System.Classes, System.SysUtils, Winapi.Windows, Winapi.ShlObj, System.Generics.Collections;

type
  TWinTaskbar = class
  private
    TaskbarList: ITaskbarList;
    TaskbarList2: ITaskbarList2;
    TaskbarList3: ITaskbarList3;
    TaskbarList4: ITaskBarList4;
    FLastError: HResult;
    FMainWindow: HWND;
    procedure CheckITB;
    procedure CheckITB2;
    procedure CheckITB3;
    procedure CheckITB4;
    function ReadMainWindow: HWND;
    function Outcome(Code: HResult): Boolean;
  protected
    procedure InitTaskbarSupport;
    function HrInit: Boolean;
  public
    constructor Create;

    function ActivateTab(AHwnd: HWND): Boolean;
    function AddTab(AHwnd: HWND): Boolean;
    function DeleteTab(AHwnd: HWND): Boolean;
    function SetActiveAlt(AHwnd: HWND): Boolean;

    function MarkFullscreenWindow(AHwnd: HWND; AFullscreen: BOOL): Boolean;

    function RegisterTab(ATabHandle: HWND): boolean;
    function SetOverlayIcon(AIcon: HICON; ADescription: String): Boolean;
    function SetProgressState(AState: Integer): Boolean; overload;
    function SetProgressValue(ACompleted, ATotal: UInt64): Boolean; overload;
    function SetProgressState(AHwndTab: HWND; AState: Integer): Boolean; overload;
    function SetProgressValue(AHwndTab: HWND; ACompleted, ATotal: UInt64): Boolean; overload;
    function SetTabActive(AHwndTab: HWND): Boolean;
    function SetTabOrder(AHwndTab: HWND; AHwndInsertBefore: HWND = 0): Boolean;
    function SetThumbnailClip(AClipRect: TRect): Boolean; overload;
    function SetThumbnailClip(AWindow:HWND; AClipRect: TRect): Boolean; overload;
    function ClearThumbnailClip: Boolean; overload;
    function ClearThumbnailClip(AWindow:HWND): Boolean; overload;
    function SetThumbnailTooltip(ATip: string): Boolean; overload;
    function SetThumbnailTooltip(AWindow:HWND; ATip: string): Boolean; overload;
    function ClearThumbnailTooltip: Boolean;
    function ThumbBarAddButtons(AButtonList: array of THUMBBUTTON; ATabHandle: HWND = 0): Boolean;
    function ThumbBarSetImageList(AHwnd: HWND; AImageList: THandle): Boolean;
    function ThumbBarUpdateButtons(AButtonList: array of THUMBBUTTON; ATabHandle: HWND = 0): Boolean;
    function UnregisterTab(AHwndTab: HWND): Boolean;

    function SetTabProperties(AHwndTab: HWND; AStpFlags: STPFLAG): boolean;

    property LastError: HResult read FLastError;
    property MainWindow: HWND read ReadMainWindow write FMainWindow;
  end;

  ETaskbarException = class(Exception);

implementation

uses
  System.Win.ComObj, System.RTLConsts;

{ An interface the taskbar's object does not have, ETaskbarException naming it. }
procedure Unsupported(const Name: string);
begin
  raise ETaskbarException.CreateFmt(SItaskbarInterfaceException, [Name]);
end;

constructor TWinTaskbar.Create;
begin
  inherited Create;
  InitTaskbarSupport;
  if not HrInit then
    raise ETaskbarException.CreateFmt(SInitializeException, [FLastError]);
end;

procedure TWinTaskbar.InitTaskbarSupport;
var
  Unknown: IUnknown;
begin
  Unknown := CreateComObject(CLSID_TaskbarList);
  Supports(Unknown, ITaskbarList, TaskbarList);
  Supports(Unknown, ITaskbarList2, TaskbarList2);
  Supports(Unknown, ITaskbarList3, TaskbarList3);
  Supports(Unknown, ITaskbarList4, TaskbarList4);
end;

function TWinTaskbar.HrInit: Boolean;
begin
  CheckITB;
  Result := Outcome(TaskbarList.HrInit);
end;

function TWinTaskbar.Outcome(Code: HResult): Boolean;
begin
  FLastError := Code;
  Result := Succeeded(Code);
end;

procedure TWinTaskbar.CheckITB;
begin
  if TaskbarList = nil then
    Unsupported('ITaskbarList');
end;

procedure TWinTaskbar.CheckITB2;
begin
  if TaskbarList2 = nil then
    Unsupported('ITaskbarList2');
end;

procedure TWinTaskbar.CheckITB3;
begin
  if TaskbarList3 = nil then
    Unsupported('ITaskbarList3');
end;

procedure TWinTaskbar.CheckITB4;
begin
  if TaskbarList4 = nil then
    Unsupported('ITaskbarList4');
end;

function TWinTaskbar.ReadMainWindow: HWND;
begin
  if FMainWindow = 0 then
    FMainWindow := GetActiveWindow;
  Result := FMainWindow;
end;

function TWinTaskbar.ActivateTab(AHwnd: HWND): Boolean;
begin
  CheckITB;
  Result := Outcome(TaskbarList.ActivateTab(AHwnd));
end;

function TWinTaskbar.AddTab(AHwnd: HWND): Boolean;
begin
  CheckITB;
  Result := Outcome(TaskbarList.AddTab(AHwnd));
end;

function TWinTaskbar.DeleteTab(AHwnd: HWND): Boolean;
begin
  CheckITB;
  Result := Outcome(TaskbarList.DeleteTab(AHwnd));
end;

function TWinTaskbar.SetActiveAlt(AHwnd: HWND): Boolean;
begin
  CheckITB;
  Result := Outcome(TaskbarList.SetActiveAlt(AHwnd));
end;

function TWinTaskbar.MarkFullscreenWindow(AHwnd: HWND; AFullscreen: BOOL): Boolean;
begin
  CheckITB2;
  Result := Outcome(TaskbarList2.MarkFullscreenWindow(AHwnd, AFullscreen));
end;

function TWinTaskbar.RegisterTab(ATabHandle: HWND): boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.RegisterTab(ATabHandle, MainWindow));
end;

function TWinTaskbar.SetOverlayIcon(AIcon: HICON; ADescription: String): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetOverlayIcon(MainWindow, AIcon, PWideChar(ADescription)));
end;

function TWinTaskbar.SetProgressState(AState: Integer): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetProgressState(MainWindow, AState));
end;

function TWinTaskbar.SetProgressValue(ACompleted, ATotal: UInt64): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetProgressValue(MainWindow, ACompleted, ATotal));
end;

function TWinTaskbar.SetProgressState(AHwndTab: HWND; AState: Integer): Boolean;
begin
  Result := SetProgressState(AState);
end;

function TWinTaskbar.SetProgressValue(AHwndTab: HWND; ACompleted, ATotal: UInt64): Boolean;
begin
  Result := SetProgressValue(ACompleted, ATotal);
end;

function TWinTaskbar.SetTabActive(AHwndTab: HWND): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetTabActive(AHwndTab, MainWindow, 0));
end;

function TWinTaskbar.SetTabOrder(AHwndTab: HWND; AHwndInsertBefore: HWND = 0): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetTabOrder(AHwndTab, AHwndInsertBefore));
end;

function TWinTaskbar.SetThumbnailClip(AClipRect: TRect): Boolean;
begin
  Result := SetThumbnailClip(MainWindow, AClipRect);
end;

function TWinTaskbar.SetThumbnailClip(AWindow: HWND; AClipRect: TRect): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetThumbnailClip(AWindow, @AClipRect));
end;

function TWinTaskbar.ClearThumbnailClip: Boolean;
begin
  Result := ClearThumbnailClip(MainWindow);
end;

function TWinTaskbar.ClearThumbnailClip(AWindow: HWND): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetThumbnailClip(AWindow, nil));
end;

function TWinTaskbar.SetThumbnailTooltip(ATip: string): Boolean;
begin
  Result := SetThumbnailTooltip(MainWindow, ATip);
end;

function TWinTaskbar.SetThumbnailTooltip(AWindow: HWND; ATip: string): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetThumbnailTooltip(AWindow, PWideChar(ATip)));
end;

function TWinTaskbar.ClearThumbnailTooltip: Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.SetThumbnailTooltip(MainWindow, nil));
end;

function TWinTaskbar.ThumbBarAddButtons(AButtonList: array of THUMBBUTTON; ATabHandle: HWND = 0): Boolean;
begin
  CheckITB3;
  if Length(AButtonList) = 0 then
    Exit(True);
  if ATabHandle = 0 then
    ATabHandle := MainWindow;
  Result := Outcome(TaskbarList3.ThumbBarAddButtons(ATabHandle, Length(AButtonList), @AButtonList[0]));
end;

function TWinTaskbar.ThumbBarUpdateButtons(AButtonList: array of THUMBBUTTON; ATabHandle: HWND = 0): Boolean;
begin
  CheckITB3;
  if ATabHandle = 0 then
    ATabHandle := MainWindow;
  if Length(AButtonList) = 0 then
    Result := Outcome(TaskbarList3.ThumbBarUpdateButtons(ATabHandle, 0, nil))
  else
    Result := Outcome(TaskbarList3.ThumbBarUpdateButtons(ATabHandle, Length(AButtonList), @AButtonList[0]));
end;

function TWinTaskbar.ThumbBarSetImageList(AHwnd: HWND; AImageList: THandle): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.ThumbBarSetImageList(AHwnd, AImageList));
end;

function TWinTaskbar.UnregisterTab(AHwndTab: HWND): Boolean;
begin
  CheckITB3;
  Result := Outcome(TaskbarList3.UnregisterTab(AHwndTab));
end;

function TWinTaskbar.SetTabProperties(AHwndTab: HWND; AStpFlags: STPFLAG): boolean;
begin
  CheckITB4;
  Result := Outcome(TaskbarList4.SetTabProperties(AHwndTab, AStpFlags));
end;

end.
