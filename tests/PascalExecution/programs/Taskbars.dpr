program Taskbars;
{ System.Win.Taskbar and System.Win.TaskbarCore (TO-DO-PAS "Compile VCL: System.Win.TaskbarCore and
  System.Win.Taskbar"), as Vcl.Forms and Vcl.Taskbar use them, through a fake of Windows' taskbar list that the program
  registers for CLSID_TaskbarList (TaskbarsFake): TWinTaskbar without CoInitialize (EOleSysError naming the class), the
  interfaces it asks for, HrInit, each method's call and arguments (MainWindow's window where none is given, the
  progress routines leaving their tab's window aside), its result and LastError for S_OK, S_FALSE and E_FAIL,
  ThumbBarAddButtons of no buttons, HrInit failing and the interfaces missing (ETaskbarException). TTaskbarBase derived
  as Vcl.Taskbar's TCustomTaskbar is: its properties before Initialize, the changes it shows at once or keeps for
  CheckApplyChanges (no taskbar yet, a form without a window, an owner designed), ApplyChanges' order, the progress
  value kept from 0 to the maximum, the progress states' and the tab properties' flags (one of each pair of choices),
  the tab registered once (its failure), the clip region's sides, its OnChange and Assign, Initialize twice and after a
  failure. TThumbBarButtonBase and TThumbBarButtonListBase as Vcl.Taskbar's buttons: the THUMBBUTTON (mask, icon, the
  state's flags, the hint as its tooltip cut to 259 characters), the list's OnChange, at most seven buttons (Add and
  Insert), the IDs of GetButtonArray, the name path, an action's states through TThumbButtonActionLink, its execution
  (DoButtonClickEvent) and its removal. Winapi.DwmApi's DwmSetIconicThumbnail and DwmSetIconicLivePreviewBitmap, both
  overloads, which Vcl.Taskbar calls, refusing a window that has not asked for iconic previews, and Winapi.ActiveX's
  REGCLS_ constants (TO-DO-PAS "Compile VCL: The Taskbar's Windows Declarations as Delphi's"). The fake's registration
  revoked at the end (TO-DO-PAS "Compile VCL: Winapi.ActiveX's CoRevokeClassObject"). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.Types, System.Actions, Winapi.Windows, Winapi.ActiveX, System.Win.ComObj,
  Winapi.ShlObj, Winapi.DwmApi, System.Win.Taskbar, System.Win.TaskbarCore, TaskbarsFake;

type
  { An owner that can be designed (TComponent.SetDesigning is protected). }
  TDesignOwner = class(TComponent)
  public
    procedure Design(Value: Boolean);
  end;

  TMyTaskbar = class(TTaskbarBase)
  protected
    function GetFormHandle: HWND; override;
  public
    Form: HWND;
    procedure DoWindowPreviewRequest; override;
    procedure DoThumbPreviewRequest(APreviewHeight, APreviewWidth: Word); override;
    procedure DoThumbButtonNotify(ItemID: Word); override;
    function ActivateTab: Boolean; override;
    procedure ApplyButtonsChanges; override;
    function GetMainWindowHwnd: HWND; override;
    function GetOverlayHIcon: HICON; override;
    function OwnerGiven: TPersistent;
  end;

  TMyButton = class(TThumbBarButtonBase)
  protected
    procedure OnActionChange(Sender: TObject); override;
    procedure SetActionImageIndex(Value: Integer); override;
    procedure SetActionVisible(Value: Boolean); override;
    procedure SetActionEnabled(Value: Boolean); override;
    procedure SetActionHint(const Value: string); override;
  public
    function GetHIcon: HICON; override;
    procedure ImageIndexGiven(Value: Integer);
    procedure VisibleGiven(Value: Boolean);
    procedure EnabledGiven(Value: Boolean);
    procedure HintGiven(const Value: string);
  end;

  THolder = class(TComponent)
  private
    FButtons: TThumbBarButtonListBase;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
  published
    property Buttons: TThumbBarButtonListBase read FButtons;
  end;

  TWatch = class
    Name: string;
    procedure Changed(Sender: TObject);
    procedure Execute(Sender: TObject);
  end;

procedure TDesignOwner.Design(Value: Boolean);
begin
  SetDesigning(Value);
end;

function TMyTaskbar.GetFormHandle: HWND;
begin
  Log('[GetFormHandle]');
  Result := Form;
end;

procedure TMyTaskbar.DoWindowPreviewRequest;
begin
  Log('[DoWindowPreviewRequest]');
end;

procedure TMyTaskbar.DoThumbPreviewRequest(APreviewHeight, APreviewWidth: Word);
begin
  Log('[DoThumbPreviewRequest]');
end;

procedure TMyTaskbar.DoThumbButtonNotify(ItemID: Word);
begin
  Log('[DoThumbButtonNotify]');
end;

function TMyTaskbar.ActivateTab: Boolean;
begin
  Log('[ActivateTab]');
  Result := True;
end;

procedure TMyTaskbar.ApplyButtonsChanges;
begin
  Log('[ApplyButtonsChanges]');
end;

function TMyTaskbar.GetMainWindowHwnd: HWND;
begin
  Log('[GetMainWindowHwnd]');
  Result := 300;
end;

function TMyTaskbar.GetOverlayHIcon: HICON;
begin
  Log('[GetOverlayHIcon]');
  Result := 400;
end;

function TMyTaskbar.OwnerGiven: TPersistent;
begin
  Result := GetOwner;
end;

function TMyButton.GetHIcon: HICON;
begin
  Log('[GetHIcon ' + IntToStr(Index) + ']');
  Result := 500 + Index;
end;

procedure TMyButton.OnActionChange(Sender: TObject);
begin
  if Sender = nil then
    Log('[OnActionChange nil]')
  else
    Log('[OnActionChange ' + Sender.ClassName + ']');
end;

procedure TMyButton.SetActionImageIndex(Value: Integer);
begin
  Log('[SetActionImageIndex ' + IntToStr(Value) + ']');
  inherited;
end;

procedure TMyButton.SetActionVisible(Value: Boolean);
begin
  Log('[SetActionVisible ' + BoolToStr(Value, True) + ']');
  inherited;
end;

procedure TMyButton.SetActionEnabled(Value: Boolean);
begin
  Log('[SetActionEnabled ' + BoolToStr(Value, True) + ']');
  inherited;
end;

procedure TMyButton.SetActionHint(const Value: string);
begin
  Log('[SetActionHint ' + Value + ']');
  inherited;
end;

procedure TMyButton.ImageIndexGiven(Value: Integer);
begin
  SetActionImageIndex(Value);
end;

procedure TMyButton.VisibleGiven(Value: Boolean);
begin
  SetActionVisible(Value);
end;

procedure TMyButton.EnabledGiven(Value: Boolean);
begin
  SetActionEnabled(Value);
end;

procedure TMyButton.HintGiven(const Value: string);
begin
  SetActionHint(Value);
end;

constructor THolder.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FButtons := TThumbBarButtonListBase.Create(Self, TMyButton);
end;

destructor THolder.Destroy;
begin
  FButtons.Free;
  inherited Destroy;
end;

procedure TWatch.Changed(Sender: TObject);
begin
  Log('[OnChange ' + Name + ' ' + Sender.ClassName + ']');
end;

procedure TWatch.Execute(Sender: TObject);
begin
  Log('[OnExecute ' + Sender.ClassName + ', component nil: ' + BoolToStr(TBasicAction(Sender).ActionComponent = nil, True) + ']');
end;

procedure Step(const S: string);
begin
  WriteLn(S);
end;

procedure Shown(const S: string; B: Boolean; T: TWinTaskbar);
begin
  WriteLn(S, ' = ', B, ', LastError ', T.LastError);
end;

procedure WinTaskbarWithoutCom;
begin
  Step('TWinTaskbar without CoInitialize');
  try
    TWinTaskbar.Create.Free;
  except
    on E: EOleSysError do
      WriteLn('  ', E.ClassName, ': ', E.Message, ' (', E.ErrorCode, ')');
  end;
end;

procedure WinTaskbarCalls;
var
  T: TWinTaskbar;
  B: array[0..1] of THUMBBUTTON;
  None: array of THUMBBUTTON;
begin
  Step('TWinTaskbar.Create');
  T := TWinTaskbar.Create;
  WriteLn('created, LastError ', T.LastError, ', MainWindow ', T.MainWindow);
  Shown('ActivateTab(5)', T.ActivateTab(5), T);
  Shown('AddTab(5)', T.AddTab(5), T);
  Shown('DeleteTab(5)', T.DeleteTab(5), T);
  Shown('SetActiveAlt(5)', T.SetActiveAlt(5), T);
  Shown('MarkFullscreenWindow(5, True)', T.MarkFullscreenWindow(5, True), T);
  Shown('MarkFullscreenWindow(5, False)', T.MarkFullscreenWindow(5, False), T);
  Shown('RegisterTab(6)', T.RegisterTab(6), T);
  Shown('SetOverlayIcon(7, d)', T.SetOverlayIcon(7, 'd'), T);
  Shown('SetOverlayIcon(7, empty)', T.SetOverlayIcon(7, ''), T);
  Shown('SetProgressState(2)', T.SetProgressState(2), T);
  Shown('SetProgressValue(1, 2)', T.SetProgressValue(1, 2), T);
  Shown('SetProgressState(6, 4)', T.SetProgressState(6, 4), T);
  Shown('SetProgressValue(6, 3, 9)', T.SetProgressValue(6, 3, 9), T);
  Shown('SetTabActive(6)', T.SetTabActive(6), T);
  Shown('SetTabOrder(6)', T.SetTabOrder(6), T);
  Shown('SetTabOrder(6, 8)', T.SetTabOrder(6, 8), T);
  Shown('SetThumbnailClip(rect)', T.SetThumbnailClip(Rect(1, 2, 3, 4)), T);
  Shown('SetThumbnailClip(6, rect)', T.SetThumbnailClip(6, Rect(1, 2, 3, 4)), T);
  Shown('ClearThumbnailClip', T.ClearThumbnailClip, T);
  Shown('ClearThumbnailClip(6)', T.ClearThumbnailClip(6), T);
  Shown('SetThumbnailTooltip(t)', T.SetThumbnailTooltip('t'), T);
  Shown('SetThumbnailTooltip(6, t)', T.SetThumbnailTooltip(6, 't'), T);
  Shown('SetThumbnailTooltip(empty)', T.SetThumbnailTooltip(''), T);
  Shown('ClearThumbnailTooltip', T.ClearThumbnailTooltip, T);
  FillChar(B, SizeOf(B), 0);
  B[0].dwMask := THB_FLAGS;
  B[0].szTip[0] := 'a';
  B[1].dwMask := THB_TOOLTIP;
  B[1].iId := 1;
  B[1].dwFlags := THBF_HIDDEN;
  Shown('ThumbBarAddButtons(B)', T.ThumbBarAddButtons(B), T);
  Shown('ThumbBarAddButtons(B, 6)', T.ThumbBarAddButtons(B, 6), T);
  Shown('ThumbBarUpdateButtons(B)', T.ThumbBarUpdateButtons(B), T);
  Shown('ThumbBarUpdateButtons(B, 6)', T.ThumbBarUpdateButtons(B, 6), T);
  None := nil;
  Shown('ThumbBarAddButtons(none)', T.ThumbBarAddButtons(None), T);
  Shown('ThumbBarUpdateButtons(none, 6)', T.ThumbBarUpdateButtons(None, 6), T);
  Shown('ThumbBarSetImageList(6, 9)', T.ThumbBarSetImageList(6, 9), T);
  Shown('UnregisterTab(6)', T.UnregisterTab(6), T);
  Shown('SetTabProperties(6, 3)', T.SetTabProperties(6, 3), T);
  T.MainWindow := 1234;
  WriteLn('MainWindow ', T.MainWindow);
  Shown('SetProgressState(2)', T.SetProgressState(2), T);
  Shown('SetProgressValue(6, 3, 9)', T.SetProgressValue(6, 3, 9), T);
  Shown('SetOverlayIcon(7, d)', T.SetOverlayIcon(7, 'd'), T);
  Shown('RegisterTab(6)', T.RegisterTab(6), T);
  Shown('SetTabActive(6)', T.SetTabActive(6), T);
  Shown('ThumbBarAddButtons(B)', T.ThumbBarAddButtons(B), T);
  Shown('SetThumbnailClip(rect)', T.SetThumbnailClip(Rect(1, 2, 3, 4)), T);
  Shown('ClearThumbnailTooltip', T.ClearThumbnailTooltip, T);
  Answer := S_FALSE;
  Shown('S_FALSE: AddTab(5)', T.AddTab(5), T);
  Shown('S_FALSE: SetProgressState(2)', T.SetProgressState(2), T);
  Answer := E_FAIL;
  Shown('E_FAIL: AddTab(5)', T.AddTab(5), T);
  Shown('E_FAIL: SetTabProperties(6, 1)', T.SetTabProperties(6, 1), T);
  Shown('E_FAIL: ThumbBarAddButtons(none)', T.ThumbBarAddButtons(None), T);
  Answer := S_OK;
  Shown('AddTab(5)', T.AddTab(5), T);
  Step('Free');
  T.Free;
end;

procedure WinTaskbarFailures;
var
  T: TWinTaskbar;
begin
  Step('HrInit fails');
  FailOn := 'HrInit';
  try
    TWinTaskbar.Create.Free;
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  FailOn := '';
  Step('without ITaskbarList4');
  Level := 3;
  T := TWinTaskbar.Create;
  Shown('SetProgressState(1)', T.SetProgressState(1), T);
  try
    T.SetTabProperties(1, 1);
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  T.Free;
  Step('without ITaskbarList2, 3 and 4');
  Level := 1;
  T := TWinTaskbar.Create;
  Shown('AddTab(1)', T.AddTab(1), T);
  try
    T.MarkFullscreenWindow(1, False);
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    T.SetProgressState(1);
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  T.Free;
  Level := 4;
end;

procedure State(T: TMyTaskbar);
begin
  WriteLn('  state: available ', T.TaskbarIsAvailable, ', taskbar ', T.TaskBar <> nil, ', progress ', Ord(T.ProgressState), ' ',
    T.ProgressValue, '/', T.ProgressMaxValue, ', hint "', T.OverlayHint, '", tabs ', Byte(T.TabProperties), ', tip "', T.ToolTip,
    '", clip ', T.PreviewClipRegion.Left, ',', T.PreviewClipRegion.Top, ',', T.PreviewClipRegion.Width, ',',
    T.PreviewClipRegion.Height);
end;

procedure Clip(T: TMyTaskbar);
var
  R: TRect;
begin
  R := T.PreviewClipRegion.Bounds;
  WriteLn('  clip left ', T.PreviewClipRegion.Left, ', top ', T.PreviewClipRegion.Top, ', width ', T.PreviewClipRegion.Width,
    ', height ', T.PreviewClipRegion.Height, ', bounds ', R.Left, ',', R.Top, ',', R.Right, ',', R.Bottom);
end;

var
  TheOwner: TDesignOwner;

function Made(Form: HWND): TMyTaskbar;
begin
  TheOwner := TDesignOwner.Create(nil);
  Result := TMyTaskbar.Create(TheOwner);
  Result.Form := Form;
end;

procedure Init(T: TMyTaskbar);
begin
  Step(' Initialize');
  T.Initialize;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
end;

procedure TaskbarFlow;
var
  T: TMyTaskbar;
begin
  Step('TTaskbarBase.Create(nil)');
  T := TMyTaskbar.Create(nil);
  State(T);
  WriteLn('  owner nil: ', T.OwnerGiven = nil);
  T.Free;
  Step('TTaskbarBase.Create(Owner)');
  T := Made(0);
  WriteLn('  owner given: ', T.OwnerGiven = TheOwner);
  Step('ProgressState := Normal, ProgressMaxValue := 100, ProgressValue := 30, ProgressValue := 300');
  T.ProgressState := TTaskBarProgressState.Normal;
  T.ProgressMaxValue := 100;
  T.ProgressValue := 30;
  T.ProgressValue := 300;
  Step('OverlayHint, TabProperties, ToolTip, PreviewClipRegion');
  T.OverlayHint := 'hint';
  T.TabProperties := [TThumbTabProperty.AppThumbAlways];
  T.ToolTip := 'tip';
  T.PreviewClipRegion.Left := 5;
  T.PreviewClipRegion.Width := 50;
  State(T);
  Step('Initialize (no window)');
  T.Initialize;
  State(T);
  WriteLn('  MainWindow ', T.TaskBar.MainWindow);
  Step('form 0: CheckApplyChanges');
  T.CheckApplyChanges;
  Step('form 0: ApplyOverlayChanges');
  T.ApplyOverlayChanges;
  Step('form 0: ApplyProgressChanges');
  T.ApplyProgressChanges;
  Step('form 0: ApplyTabsChanges');
  T.ApplyTabsChanges;
  Step('form 0: ApplyClipAreaChanges');
  T.ApplyClipAreaChanges;
  Step('form 0: ClearClipArea');
  T.ClearClipArea;
  Step('form 0: InvalidateThumbPreview');
  T.InvalidateThumbPreview;
  Step('form 0: UpdateClipRegion');
  T.UpdateClipRegion(T.TaskBar);
  T.UnregisterTab;
  T.Form := 222;
  Step('Initialize again');
  T.Initialize;
  Step('CheckApplyChanges');
  T.CheckApplyChanges;
  Step('CheckApplyChanges again');
  T.CheckApplyChanges;
  Step('ApplyChanges');
  T.ApplyChanges;
  Step('ApplyOverlayChanges');
  T.ApplyOverlayChanges;
  Step('ApplyProgressChanges');
  T.ApplyProgressChanges;
  Step('ApplyTabsChanges');
  T.ApplyTabsChanges;
  Step('ApplyClipAreaChanges');
  T.ApplyClipAreaChanges;
  Step('ClearClipArea');
  T.ClearClipArea;
  Step('UpdateTab');
  T.UpdateTab;
  Step('UnregisterTab, then UpdateTab twice');
  T.UnregisterTab;
  T.UpdateTab;
  T.UpdateTab;
  Step('InvalidateThumbPreview');
  T.InvalidateThumbPreview;
  Step('ProgressState := Paused');
  T.ProgressState := TTaskBarProgressState.Paused;
  Step('ProgressState := Paused again');
  T.ProgressState := TTaskBarProgressState.Paused;
  Step('ProgressValue := 40');
  T.ProgressValue := 40;
  Step('ProgressValue := 40 again');
  T.ProgressValue := 40;
  Step('ProgressMaxValue := 200');
  T.ProgressMaxValue := 200;
  Step('ProgressMaxValue := 200 again');
  T.ProgressMaxValue := 200;
  Step('ProgressMaxValue := 5');
  T.ProgressMaxValue := 5;
  Step('ProgressValue := 150, twice');
  T.ProgressValue := 150;
  T.ProgressValue := 150;
  Step('ProgressValue := -1, ProgressMaxValue := -1');
  T.ProgressValue := -1;
  T.ProgressMaxValue := -1;
  State(T);
  Step('ProgressState: each');
  T.ProgressState := TTaskBarProgressState.None;
  T.ProgressState := TTaskBarProgressState.Indeterminate;
  T.ProgressState := TTaskBarProgressState.Normal;
  T.ProgressState := TTaskBarProgressState.Error;
  Step('OverlayHint := h2, then again');
  T.OverlayHint := 'h2';
  T.OverlayHint := 'h2';
  Step('ToolTip := t2, then again');
  T.ToolTip := 't2';
  T.ToolTip := 't2';
  TheOwner.Free;
end;

procedure TaskbarTabs;
var
  T: TMyTaskbar;
  P: TThumbTabProperty;
begin
  Step('tab properties');
  T := Made(222);
  Init(T);
  for P := Low(TThumbTabProperty) to High(TThumbTabProperty) do
  begin
    Step(' TabProperties := [' + IntToStr(Ord(P)) + ']');
    T.TabProperties := [P];
  end;
  Step(' TabProperties := [AppThumbAlways, AppThumbWhenActive]');
  T.TabProperties := [TThumbTabProperty.AppThumbAlways, TThumbTabProperty.AppThumbWhenActive];
  WriteLn('  ', Byte(T.TabProperties));
  Step(' the same again');
  T.TabProperties := [TThumbTabProperty.AppThumbAlways, TThumbTabProperty.AppThumbWhenActive];
  WriteLn('  ', Byte(T.TabProperties));
  Step(' TabProperties := [AppThumbAlways, AppPeekWhenActive]');
  T.TabProperties := [TThumbTabProperty.AppThumbAlways, TThumbTabProperty.AppPeekWhenActive];
  Step(' TabProperties := all but CustomizedPreview');
  T.TabProperties := [TThumbTabProperty.AppThumbAlways, TThumbTabProperty.AppThumbWhenActive, TThumbTabProperty.AppPeekAlways,
    TThumbTabProperty.AppPeekWhenActive];
  WriteLn('  ', Byte(T.TabProperties));
  Step(' TabProperties := [CustomizedPreview, AppThumbAlways]');
  T.TabProperties := [TThumbTabProperty.CustomizedPreview, TThumbTabProperty.AppThumbAlways];
  WriteLn('  ', Byte(T.TabProperties));
  Step(' TabProperties := []');
  T.TabProperties := [];
  TheOwner.Free;
  Step(' before Initialize');
  T := Made(222);
  T.TabProperties := [TThumbTabProperty.AppPeekAlways, TThumbTabProperty.AppPeekWhenActive];
  WriteLn('  ', Byte(T.TabProperties));
  TheOwner.Free;
end;

procedure TaskbarWaiting;
var
  T: TMyTaskbar;
begin
  Step('nothing set before Initialize');
  T := Made(222);
  Init(T);
  TheOwner.Free;
  Step('set, then CheckApplyChanges, before Initialize');
  T := Made(222);
  T.ToolTip := 'a';
  T.CheckApplyChanges;
  Init(T);
  TheOwner.Free;
  Step('set, then ApplyChanges and ApplyProgressChanges, before Initialize');
  T := Made(222);
  T.ToolTip := 'a';
  T.ApplyChanges;
  T.ApplyProgressChanges;
  T.UpdateTab;
  T.ClearClipArea;
  T.UnregisterTab;
  Step(' InvalidateThumbPreview');
  T.InvalidateThumbPreview;
  Init(T);
  TheOwner.Free;
  Step('set without a window, after Initialize');
  T := Made(222);
  Init(T);
  T.Form := 0;
  T.ProgressValue := 0;
  T.ProgressState := TTaskBarProgressState.Error;
  T.Form := 222;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  TheOwner.Free;
  Step('ApplyChanges without a window');
  T := Made(0);
  T.Initialize;
  T.ApplyChanges;
  T.Form := 222;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  Step(' ApplyOverlayChanges without a window, then ToolTip set with one');
  T.Form := 0;
  T.ApplyOverlayChanges;
  T.Form := 222;
  T.ToolTip := 'q';
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  Step(' ApplyOverlayChanges without a window, then ApplyProgressChanges with one');
  T.Form := 0;
  T.ApplyOverlayChanges;
  T.Form := 222;
  T.ApplyProgressChanges;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  TheOwner.Free;
  Step('set, then ApplyChanges, after Initialize');
  T := Made(222);
  T.ToolTip := 'a';
  T.Initialize;
  T.ApplyChanges;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  TheOwner.Free;
end;

procedure TaskbarDesigned;
var
  T: TMyTaskbar;
begin
  Step('designed before Initialize');
  T := Made(222);
  TheOwner.Design(True);
  T.Initialize;
  State(T);
  TheOwner.Free;
  Step('designed after Initialize');
  T := Made(222);
  Init(T);
  TheOwner.Design(True);
  Step(' ApplyOverlayChanges, ApplyProgressChanges, ApplyTabsChanges, ApplyClipAreaChanges, ClearClipArea');
  T.ApplyOverlayChanges;
  T.ApplyProgressChanges;
  T.ApplyTabsChanges;
  T.ApplyClipAreaChanges;
  T.ClearClipArea;
  Step(' UpdateTab');
  T.UpdateTab;
  Step(' InvalidateThumbPreview');
  T.InvalidateThumbPreview;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  Step(' ProgressValue, OverlayHint, ToolTip set');
  T.ProgressMaxValue := 9;
  T.OverlayHint := 'x';
  T.ToolTip := 'y';
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  Step(' ApplyChanges');
  T.ApplyChanges;
  Step(' ToolTip set, then not designed');
  T.ToolTip := 'z';
  TheOwner.Design(False);
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  TheOwner.Free;
end;

procedure TaskbarFailures;
var
  T: TMyTaskbar;
begin
  Step('Initialize twice');
  T := Made(222);
  T.Initialize;
  Step(' again');
  T.Initialize;
  TheOwner.Free;
  Step('Initialize fails, then again');
  T := Made(222);
  FailOn := 'HrInit';
  try
    T.Initialize;
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('  available ', T.TaskbarIsAvailable, ', taskbar ', T.TaskBar <> nil);
  FailOn := '';
  T.Initialize;
  WriteLn('  available ', T.TaskbarIsAvailable, ', taskbar ', T.TaskBar <> nil);
  TheOwner.Free;
  Step('RegisterTab fails');
  T := Made(222);
  T.Initialize;
  FailOn := 'RegisterTab';
  try
    T.UpdateTab;
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    T.UpdateTab;
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  Step('SetTabOrder fails');
  FailOn := 'SetTabOrder';
  T.UpdateTab;
  T.UpdateTab;
  Step('SetTabActive fails');
  T.UnregisterTab;
  FailOn := 'SetTabActive';
  T.UpdateTab;
  T.UpdateTab;
  Step('SetProgressValue, SetOverlayIcon and SetThumbnailTooltip fail');
  FailOn := 'SetProgressValue';
  T.ApplyProgressChanges;
  FailOn := 'SetOverlayIcon';
  T.ApplyOverlayChanges;
  FailOn := 'SetThumbnailTooltip';
  T.ApplyTabsChanges;
  FailOn := '';
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  TheOwner.Free;
end;

procedure TaskbarClip;
var
  T: TMyTaskbar;
  W1, W2: TWatch;
  C: TPreviewClipRegion;
begin
  Step('clip region');
  T := Made(222);
  Init(T);
  W1 := TWatch.Create;
  W1.Name := 'T';
  W2 := TWatch.Create;
  W2.Name := 'C';
  WriteLn('  OnChange assigned: ', Assigned(T.PreviewClipRegion.OnChange));
  T.PreviewClipRegion.OnChange := W1.Changed;
  Step(' Width := 40, Left := 10, Height := 30, Top := 5');
  T.PreviewClipRegion.Width := 40;
  Clip(T);
  T.PreviewClipRegion.Left := 10;
  Clip(T);
  T.PreviewClipRegion.Height := 30;
  Clip(T);
  T.PreviewClipRegion.Top := 5;
  Clip(T);
  Step(' Top := 5 again');
  T.PreviewClipRegion.Top := 5;
  Step(' ApplyClipAreaChanges');
  T.ApplyClipAreaChanges;
  Step(' CheckApplyChanges');
  T.CheckApplyChanges;
  Step(' Height := 0');
  T.PreviewClipRegion.Height := 0;
  T.ApplyClipAreaChanges;
  Step(' Top := 31');
  T.PreviewClipRegion.Top := 31;
  Clip(T);
  T.ApplyClipAreaChanges;
  Step(' Width := 0');
  T.PreviewClipRegion.Width := 0;
  T.ApplyClipAreaChanges;
  Step(' Width := -3');
  T.PreviewClipRegion.Width := -3;
  Clip(T);
  T.UpdateClipRegion(T.TaskBar);
  C := TPreviewClipRegion.Create;
  C.OnChange := W2.Changed;
  Step(' C.Left := 1, C.Top := 2, C.Width := 3, C.Height := 4');
  C.Left := 1;
  C.Top := 2;
  C.Width := 3;
  C.Height := 4;
  Step(' PreviewClipRegion := C');
  T.PreviewClipRegion := C;
  Clip(T);
  WriteLn('  the same object: ', T.PreviewClipRegion = C);
  Step(' C.Assign(PreviewClipRegion)');
  C.Assign(T.PreviewClipRegion);
  Step(' PreviewClipRegion.Assign(C)');
  T.PreviewClipRegion.Assign(C);
  Step(' Assign to and from a component');
  try
    T.PreviewClipRegion.Assign(TheOwner);
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  try
    TheOwner.Assign(T.PreviewClipRegion);
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  C.Free;
  TheOwner.Free;
  W1.Free;
  W2.Free;
end;

procedure ShownButton(B: TThumbBarButtonBase);
var
  T: THUMBBUTTON;
begin
  T := B.GetButton;
  WriteLn('  button mask ', T.dwMask, ', id ', T.iId, ', bitmap ', T.iBitmap, ', icon ', T.hIcon, ', tip "',
    string(PWideChar(@T.szTip[0])), '", flags ', T.dwFlags, ', state ', Byte(B.ButtonState), ', hint "', B.Hint, '"');
end;

procedure ShownAll(L: TThumbBarButtonListBase);
var
  A: TThumButtonArray;
  I: Integer;
begin
  A := L.GetButtonArray;
  WriteLn('  array of ', Length(A));
  for I := 0 to High(A) do
    WriteLn('    mask ', A[I].dwMask, ', id ', A[I].iId, ', icon ', A[I].hIcon, ', tip "', string(PWideChar(@A[I].szTip[0])),
      '", flags ', A[I].dwFlags);
end;

procedure Buttons;
var
  H: THolder;
  L: TThumbBarButtonListBase;
  B, B1: TThumbBarButtonBase;
  W: TWatch;
  S: TThumbButtonState;
  I: Integer;
  Hint: string;
begin
  W := TWatch.Create;
  W.Name := 'list';
  H := THolder.Create(nil);
  H.Name := 'Bar';
  L := H.Buttons;
  L.OnChange := W.Changed;
  WriteLn('buttons: owner item nil ', L.OwnerItem = nil, ', added ', L.ButtonsAdded, ', count ', L.Count);
  Step('Add');
  B := L.Add;
  WriteLn('  ', B.ClassName, ', index ', B.Index, ', ID ', B.ID, ', name path ', B.GetNamePath, ', display name ', B.DisplayName);
  ShownButton(B);
  Step('Add another');
  B1 := L.Add;
  ShownButton(B1);
  ShownAll(L);
  ShownButton(B1);
  for S := Low(TThumbButtonState) to High(TThumbButtonState) do
  begin
    Step('ButtonState := [' + IntToStr(Ord(S)) + ']');
    B.ButtonState := [S];
    ShownButton(B);
  end;
  Step('ButtonState := []');
  B.ButtonState := [];
  ShownButton(B);
  Step('ButtonState := [] again');
  B.ButtonState := [];
  Step('ButtonState := all');
  B.ButtonState := [TThumbButtonState.Enabled, TThumbButtonState.DismissOnClick, TThumbButtonState.NoBackground,
    TThumbButtonState.Hidden, TThumbButtonState.NonInteractive];
  ShownButton(B);
  B.ButtonState := [TThumbButtonState.Enabled];
  Step('Hint := empty, hello, hello again');
  B1.Hint := '';
  ShownButton(B1);
  B.Hint := 'hello';
  B.Hint := 'hello';
  ShownButton(B);
  Step('a hint of 263 characters, one with a #0');
  B.Hint := StringOfChar('x', 258) + 'yz' + 'abc';
  Hint := B.Hint;
  WriteLn('  length ', Length(Hint), ', last ', Copy(Hint, Length(Hint) - 2, 3));
  B.Hint := 'a'#0'b';
  WriteLn('  length ', Length(B.Hint));
  B.Hint := 'h';
  ShownAll(L);
  Step('action-less ExecuteButtonAction, DoButtonClickEvent(0)');
  WriteLn('  ', B.ExecuteButtonAction(B));
  L.DoButtonClickEvent(0);
  Step('BeginUpdate, changes, EndUpdate');
  L.BeginUpdate;
  B.Hint := 'u';
  B1.ButtonState := [];
  L.EndUpdate;
  L.ButtonsAdded := True;
  WriteLn('  added ', L.ButtonsAdded);
  Step('Add up to seven');
  for I := 3 to 7 do
    L.Add;
  WriteLn('  count ', L.Count);
  Step('Add an eighth');
  try
    L.Add;
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('  count ', L.Count);
  Step('Insert an eighth');
  try
    L.Insert(0);
  except
    on E: Exception do
      WriteLn('  ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('  count ', L.Count);
  Step('Delete 0 and 2, Insert(0)');
  L.Delete(0);
  L.Delete(2);
  WriteLn('  count ', L.Count, ', IDs ', L.Items[0].ID, ' ', L.Items[1].ID);
  L.Insert(0);
  ShownAll(L);
  Step('owner item');
  with TThumbBarButtonListBase.Create(H, TMyButton, B1) do
  begin
    WriteLn('  ', OwnerItem = B1);
    Free;
  end;
  L.OnChange := nil;
  H.Free;
  W.Free;
end;

procedure ButtonActions;
var
  H: THolder;
  B: TMyButton;
  W: TWatch;
  A: TContainedAction;
  Executed: Boolean;
begin
  W := TWatch.Create;
  W.Name := 'list';
  H := THolder.Create(nil);
  H.Buttons.Add;
  B := TMyButton(H.Buttons.Add);
  H.Buttons.OnChange := W.Changed;
  Step('the action''s states given directly');
  B.ImageIndexGiven(7);
  ShownButton(B);
  B.EnabledGiven(False);
  ShownButton(B);
  B.EnabledGiven(True);
  B.VisibleGiven(False);
  ShownButton(B);
  B.VisibleGiven(True);
  ShownButton(B);
  B.HintGiven('hh');
  ShownButton(B);
  Step('Action := A');
  A := TContainedAction.Create(nil);
  A.OnExecute := W.Execute;
  A.Hint := 'ahint';
  A.Enabled := False;
  A.ImageIndex := 3;
  B.Action := A;
  WriteLn('  action given: ', B.Action = A);
  ShownButton(B);
  Step('Action := A again');
  B.Action := A;
  Step('A.Enabled := True');
  A.Enabled := True;
  Step('A.Visible := False');
  A.Visible := False;
  ShownButton(B);
  Step('A.Hint := h2');
  A.Hint := 'h2';
  ShownButton(B);
  Step('A.ImageIndex := 4, A.Caption := c, A.Checked := True');
  A.ImageIndex := 4;
  A.Caption := 'c';
  A.Checked := True;
  ShownButton(B);
  Step('A.Enabled := False, A.Visible := True');
  A.Enabled := False;
  ShownButton(B);
  A.Visible := True;
  ShownButton(B);
  Step('ExecuteButtonAction');
  Executed := B.ExecuteButtonAction(H);
  WriteLn('  ', Executed);
  Step('DoButtonClickEvent(1)');
  H.Buttons.DoButtonClickEvent(1);
  A.OnExecute := nil;
  WriteLn('  without OnExecute: ', B.ExecuteButtonAction(B));
  Step('Action := nil');
  B.Action := nil;
  WriteLn('  action nil: ', B.Action = nil);
  Step('Action := A, A freed');
  B.Action := A;
  A.Free;
  WriteLn('  action nil: ', B.Action = nil);
  Step('a button with an action freed');
  A := TContainedAction.Create(nil);
  B.Action := A;
  B.Free;
  A.Hint := 'z';
  A.Free;
  H.Buttons.OnChange := nil;
  H.Free;
  W.Free;
end;

procedure DwmPreviews;
var
  Pt: TPoint;
begin
  WriteLn('DWM previews');
  Pt := Point(0, 0);
  WriteLn('  thumbnail refused: ', Failed(DwmSetIconicThumbnail(0, 0, DWM_SIT_DISPLAYFRAME)));
  WriteLn('  live preview refused: ', Failed(DwmSetIconicLivePreviewBitmap(0, 0, Pt, 0)), ' ',
    Failed(DwmSetIconicLivePreviewBitmap(0, 0, nil, DWM_SIT_DISPLAYFRAME)));
  WriteLn('  REGCLS ', REGCLS_SINGLEUSE, ' ', REGCLS_MULTIPLEUSE, ' ', REGCLS_MULTI_SEPARATE, ' ', REGCLS_SUSPENDED);
end;

begin
  WinTaskbarWithoutCom;
  CoInitialize(nil);
  RegisterFake;
  WinTaskbarCalls;
  WinTaskbarFailures;
  TaskbarFlow;
  TaskbarTabs;
  TaskbarWaiting;
  TaskbarDesigned;
  TaskbarFailures;
  TaskbarClip;
  Buttons;
  ButtonActions;
  DwmPreviews;
  RevokeFake;
  WriteLn('done');
end.

(* Output:
TWinTaskbar without CoInitialize
  EOleSysError: CoInitialize has not been called, ClassID: {56FDF344-FD6D-11D0-958A-006097C9A090} (-2147221008)
registered: TRUE
TWinTaskbar.Create
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
created, LastError 0, MainWindow 0
  ActivateTab 5
ActivateTab(5) = TRUE, LastError 0
  AddTab 5
AddTab(5) = TRUE, LastError 0
  DeleteTab 5
DeleteTab(5) = TRUE, LastError 0
  SetActiveAlt 5
SetActiveAlt(5) = TRUE, LastError 0
  MarkFullscreenWindow 5 -1
MarkFullscreenWindow(5, True) = TRUE, LastError 0
  MarkFullscreenWindow 5 0
MarkFullscreenWindow(5, False) = TRUE, LastError 0
  RegisterTab 6 0
RegisterTab(6) = TRUE, LastError 0
  SetOverlayIcon 0 7 "d"
SetOverlayIcon(7, d) = TRUE, LastError 0
  SetOverlayIcon 0 7 ""
SetOverlayIcon(7, empty) = TRUE, LastError 0
  SetProgressState 0 2
SetProgressState(2) = TRUE, LastError 0
  SetProgressValue 0 1 2
SetProgressValue(1, 2) = TRUE, LastError 0
  SetProgressState 0 4
SetProgressState(6, 4) = TRUE, LastError 0
  SetProgressValue 0 3 9
SetProgressValue(6, 3, 9) = TRUE, LastError 0
  SetTabActive 6 0 0
SetTabActive(6) = TRUE, LastError 0
  SetTabOrder 6 0
SetTabOrder(6) = TRUE, LastError 0
  SetTabOrder 6 8
SetTabOrder(6, 8) = TRUE, LastError 0
  SetThumbnailClip 0 (1,2,3,4)
SetThumbnailClip(rect) = TRUE, LastError 0
  SetThumbnailClip 6 (1,2,3,4)
SetThumbnailClip(6, rect) = TRUE, LastError 0
  SetThumbnailClip 0 nil
ClearThumbnailClip = TRUE, LastError 0
  SetThumbnailClip 6 nil
ClearThumbnailClip(6) = TRUE, LastError 0
  SetThumbnailTooltip 0 "t"
SetThumbnailTooltip(t) = TRUE, LastError 0
  SetThumbnailTooltip 6 "t"
SetThumbnailTooltip(6, t) = TRUE, LastError 0
  SetThumbnailTooltip 0 ""
SetThumbnailTooltip(empty) = TRUE, LastError 0
  SetThumbnailTooltip 0 nil
ClearThumbnailTooltip = TRUE, LastError 0
  ThumbBarAddButtons 0 2
      mask=8 id=0 bitmap=0 icon=0 tip=a flags=0
      mask=4 id=1 bitmap=0 icon=0 tip= flags=8
ThumbBarAddButtons(B) = TRUE, LastError 0
  ThumbBarAddButtons 6 2
      mask=8 id=0 bitmap=0 icon=0 tip=a flags=0
      mask=4 id=1 bitmap=0 icon=0 tip= flags=8
ThumbBarAddButtons(B, 6) = TRUE, LastError 0
  ThumbBarUpdateButtons 0 2
      mask=8 id=0 bitmap=0 icon=0 tip=a flags=0
      mask=4 id=1 bitmap=0 icon=0 tip= flags=8
ThumbBarUpdateButtons(B) = TRUE, LastError 0
  ThumbBarUpdateButtons 6 2
      mask=8 id=0 bitmap=0 icon=0 tip=a flags=0
      mask=4 id=1 bitmap=0 icon=0 tip= flags=8
ThumbBarUpdateButtons(B, 6) = TRUE, LastError 0
ThumbBarAddButtons(none) = TRUE, LastError 0
  ThumbBarUpdateButtons 6 0
ThumbBarUpdateButtons(none, 6) = TRUE, LastError 0
  ThumbBarSetImageList 6 9
ThumbBarSetImageList(6, 9) = TRUE, LastError 0
  UnregisterTab 6
UnregisterTab(6) = TRUE, LastError 0
  SetTabProperties 6 3
SetTabProperties(6, 3) = TRUE, LastError 0
MainWindow 1234
  SetProgressState 1234 2
SetProgressState(2) = TRUE, LastError 0
  SetProgressValue 1234 3 9
SetProgressValue(6, 3, 9) = TRUE, LastError 0
  SetOverlayIcon 1234 7 "d"
SetOverlayIcon(7, d) = TRUE, LastError 0
  RegisterTab 6 1234
RegisterTab(6) = TRUE, LastError 0
  SetTabActive 6 1234 0
SetTabActive(6) = TRUE, LastError 0
  ThumbBarAddButtons 1234 2
      mask=8 id=0 bitmap=0 icon=0 tip=a flags=0
      mask=4 id=1 bitmap=0 icon=0 tip= flags=8
ThumbBarAddButtons(B) = TRUE, LastError 0
  SetThumbnailClip 1234 (1,2,3,4)
SetThumbnailClip(rect) = TRUE, LastError 0
  SetThumbnailTooltip 1234 nil
ClearThumbnailTooltip = TRUE, LastError 0
  AddTab 5
S_FALSE: AddTab(5) = TRUE, LastError 1
  SetProgressState 1234 2
S_FALSE: SetProgressState(2) = TRUE, LastError 1
  AddTab 5
E_FAIL: AddTab(5) = FALSE, LastError -2147467259
  SetTabProperties 6 1
E_FAIL: SetTabProperties(6, 1) = FALSE, LastError -2147467259
E_FAIL: ThumbBarAddButtons(none) = TRUE, LastError -2147467259
  AddTab 5
AddTab(5) = TRUE, LastError 0
Free
HrInit fails
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  ETaskbarException: Could not initialize taskbar. Error: -2147467259
without ITaskbarList4
  CreateInstance {00000000-0000-0000-C000-000000000046} level 3
  HrInit
  SetProgressState 0 1
SetProgressState(1) = TRUE, LastError 0
  ETaskbarException: ITaskbarList4 interface is not supported on this OS version
without ITaskbarList2, 3 and 4
  CreateInstance {00000000-0000-0000-C000-000000000046} level 1
  HrInit
  AddTab 1
AddTab(1) = TRUE, LastError 0
  ETaskbarException: ITaskbarList2 interface is not supported on this OS version
  ETaskbarException: ITaskbarList3 interface is not supported on this OS version
TTaskbarBase.Create(nil)
  state: available FALSE, taskbar FALSE, progress 0 0/0, hint "", tabs 0, tip "", clip 0,0,0,0
  owner nil: TRUE
TTaskbarBase.Create(Owner)
  owner given: TRUE
ProgressState := Normal, ProgressMaxValue := 100, ProgressValue := 30, ProgressValue := 300
OverlayHint, TabProperties, ToolTip, PreviewClipRegion
  state: available FALSE, taskbar FALSE, progress 2 100/100, hint "hint", tabs 1, tip "tip", clip 5,0,50,0
Initialize (no window)
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  state: available TRUE, taskbar TRUE, progress 2 100/100, hint "hint", tabs 1, tip "tip", clip 5,0,50,0
  MainWindow 0
form 0: CheckApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  [GetFormHandle]
form 0: ApplyOverlayChanges
  [GetFormHandle]
form 0: ApplyProgressChanges
  [GetFormHandle]
form 0: ApplyTabsChanges
  [GetFormHandle]
form 0: ApplyClipAreaChanges
  [GetFormHandle]
form 0: ClearClipArea
  [GetFormHandle]
  SetThumbnailClip 0 nil
form 0: InvalidateThumbPreview
  [GetFormHandle]
form 0: UpdateClipRegion
  [GetFormHandle]
  SetThumbnailClip 0 nil
Initialize again
CheckApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 "hint"
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  RegisterTab 222 300
  SetTabOrder 222 0
  SetTabActive 222 300 0
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "tip"
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 100 100
  SetProgressState 300 2
CheckApplyChanges again
ApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 "hint"
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "tip"
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 100 100
  SetProgressState 300 2
ApplyOverlayChanges
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 "hint"
ApplyProgressChanges
  [GetFormHandle]
  SetProgressValue 300 100 100
  SetProgressState 300 2
ApplyTabsChanges
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "tip"
ApplyClipAreaChanges
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
ClearClipArea
  [GetFormHandle]
  SetThumbnailClip 222 nil
UpdateTab
  [GetFormHandle]
  SetTabProperties 222 1
UnregisterTab, then UpdateTab twice
  [GetFormHandle]
  RegisterTab 222 300
  SetTabOrder 222 0
  SetTabActive 222 300 0
  SetTabProperties 222 1
  [GetFormHandle]
  SetTabProperties 222 1
InvalidateThumbPreview
  [GetFormHandle]
ProgressState := Paused
  [GetFormHandle]
  SetProgressValue 300 100 100
  SetProgressState 300 8
ProgressState := Paused again
ProgressValue := 40
  [GetFormHandle]
  SetProgressValue 300 40 100
  SetProgressState 300 8
ProgressValue := 40 again
ProgressMaxValue := 200
  [GetFormHandle]
  SetProgressValue 300 40 200
  SetProgressState 300 8
ProgressMaxValue := 200 again
ProgressMaxValue := 5
  [GetFormHandle]
  SetProgressValue 300 5 5
  SetProgressState 300 8
  [GetFormHandle]
  SetProgressValue 300 5 5
  SetProgressState 300 8
ProgressValue := 150, twice
  [GetFormHandle]
  SetProgressValue 300 5 5
  SetProgressState 300 8
  [GetFormHandle]
  SetProgressValue 300 5 5
  SetProgressState 300 8
ProgressValue := -1, ProgressMaxValue := -1
  [GetFormHandle]
  SetProgressValue 300 0 5
  SetProgressState 300 8
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 8
  state: available TRUE, taskbar TRUE, progress 4 0/0, hint "hint", tabs 1, tip "tip", clip 5,0,50,0
ProgressState: each
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 0
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 1
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 2
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 4
OverlayHint := h2, then again
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 "h2"
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 "h2"
ToolTip := t2, then again
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "t2"
tab properties
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
 TabProperties := [0]
  [GetFormHandle]
  [GetFormHandle]
  RegisterTab 222 0
  SetTabOrder 222 0
  SetTabActive 222 0 0
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 TabProperties := [1]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 2
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 TabProperties := [2]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 4
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 TabProperties := [3]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 8
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 TabProperties := [4]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 TabProperties := [AppThumbAlways, AppThumbWhenActive]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
  1
 the same again
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 2
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
  2
 TabProperties := [AppThumbAlways, AppPeekWhenActive]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 9
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 TabProperties := all but CustomizedPreview
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 6
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
  6
 TabProperties := [CustomizedPreview, AppThumbAlways]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 1
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
  17
 TabProperties := []
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 before Initialize
  4
nothing set before Initialize
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
set, then CheckApplyChanges, before Initialize
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
set, then ApplyChanges and ApplyProgressChanges, before Initialize
 InvalidateThumbPreview
  [GetFormHandle]
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 ""
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  RegisterTab 222 300
  SetTabOrder 222 0
  SetTabActive 222 300 0
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "a"
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 0
set without a window, after Initialize
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
  [GetFormHandle]
 CheckApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 ""
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  RegisterTab 222 300
  SetTabOrder 222 0
  SetTabActive 222 300 0
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 4
ApplyChanges without a window
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  [GetMainWindowHwnd]
  [GetFormHandle]
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  [GetFormHandle]
 CheckApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 ""
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  RegisterTab 222 300
  SetTabOrder 222 0
  SetTabActive 222 300 0
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 0
 ApplyOverlayChanges without a window, then ToolTip set with one
  [GetFormHandle]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "q"
 CheckApplyChanges
 ApplyOverlayChanges without a window, then ApplyProgressChanges with one
  [GetFormHandle]
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 0
 CheckApplyChanges
set, then ApplyChanges, after Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 ""
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  RegisterTab 222 300
  SetTabOrder 222 0
  SetTabActive 222 300 0
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "a"
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 0 0
  SetProgressState 300 0
 CheckApplyChanges
designed before Initialize
  state: available TRUE, taskbar FALSE, progress 0 0/0, hint "", tabs 0, tip "", clip 0,0,0,0
designed after Initialize
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
 ApplyOverlayChanges, ApplyProgressChanges, ApplyTabsChanges, ApplyClipAreaChanges, ClearClipArea
 UpdateTab
  [GetFormHandle]
  RegisterTab 222 0
  SetTabOrder 222 0
  SetTabActive 222 0 0
  SetTabProperties 222 0
 InvalidateThumbPreview
  [GetFormHandle]
 CheckApplyChanges
 ProgressValue, OverlayHint, ToolTip set
 CheckApplyChanges
  [GetMainWindowHwnd]
  [ApplyButtonsChanges]
 ApplyChanges
  [GetMainWindowHwnd]
  [ApplyButtonsChanges]
 ToolTip set, then not designed
 CheckApplyChanges
  [GetMainWindowHwnd]
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 300 400 "x"
  [ApplyButtonsChanges]
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 "z"
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetProgressValue 300 0 9
  SetProgressState 300 0
Initialize twice
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 again
Initialize fails, then again
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  ETaskbarException: Could not initialize taskbar. Error: -2147467259
  available TRUE, taskbar FALSE
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  available TRUE, taskbar TRUE
RegisterTab fails
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
  [GetFormHandle]
  RegisterTab 222 0
  ETaskbarException: Could not register tab. Error -2147467259
  [GetFormHandle]
  RegisterTab 222 0
  ETaskbarException: Could not register tab. Error -2147467259
SetTabOrder fails
  [GetFormHandle]
  RegisterTab 222 0
  SetTabOrder 222 0
  SetTabActive 222 0 0
  SetTabProperties 222 0
  [GetFormHandle]
  SetTabProperties 222 0
SetTabActive fails
  [GetFormHandle]
  RegisterTab 222 0
  SetTabOrder 222 0
  SetTabActive 222 0 0
  SetTabProperties 222 0
  [GetFormHandle]
  SetTabProperties 222 0
SetProgressValue, SetOverlayIcon and SetThumbnailTooltip fail
  [GetFormHandle]
  SetProgressValue 0 0 0
  SetProgressState 0 0
  [GetFormHandle]
  [GetOverlayHIcon]
  SetOverlayIcon 0 400 ""
  [GetFormHandle]
  [GetFormHandle]
  SetTabProperties 222 0
  [GetFormHandle]
  SetThumbnailClip 222 nil
  [GetFormHandle]
  SetThumbnailTooltip 222 ""
 CheckApplyChanges
clip region
 Initialize
  CreateInstance {00000000-0000-0000-C000-000000000046} level 4
  HrInit
 CheckApplyChanges
  OnChange assigned: FALSE
 Width := 40, Left := 10, Height := 30, Top := 5
  [OnChange T TPreviewClipRegion]
  clip left 0, top 0, width 40, height 0, bounds 0,0,40,0
  [OnChange T TPreviewClipRegion]
  clip left 10, top 0, width 30, height 0, bounds 10,0,40,0
  [OnChange T TPreviewClipRegion]
  clip left 10, top 0, width 30, height 30, bounds 10,0,40,30
  [OnChange T TPreviewClipRegion]
  clip left 10, top 5, width 30, height 25, bounds 10,5,40,30
 Top := 5 again
 ApplyClipAreaChanges
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 (10,5,40,30)
 CheckApplyChanges
 Height := 0
  [OnChange T TPreviewClipRegion]
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
 Top := 31
  [OnChange T TPreviewClipRegion]
  clip left 10, top 31, width 30, height -26, bounds 10,31,40,5
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 (10,31,40,5)
 Width := 0
  [OnChange T TPreviewClipRegion]
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 nil
 Width := -3
  [OnChange T TPreviewClipRegion]
  clip left 10, top 31, width -3, height -26, bounds 10,31,7,5
  [GetFormHandle]
  SetThumbnailClip 222 nil
 C.Left := 1, C.Top := 2, C.Width := 3, C.Height := 4
  [OnChange C TPreviewClipRegion]
  [OnChange C TPreviewClipRegion]
  [OnChange C TPreviewClipRegion]
  [OnChange C TPreviewClipRegion]
 PreviewClipRegion := C
  [OnChange C TPreviewClipRegion]
  [GetFormHandle]
  [GetFormHandle]
  SetThumbnailClip 222 (1,2,4,6)
  clip left 1, top 2, width 3, height 4, bounds 1,2,4,6
  the same object: FALSE
 C.Assign(PreviewClipRegion)
  [OnChange T TPreviewClipRegion]
 PreviewClipRegion.Assign(C)
  [OnChange C TPreviewClipRegion]
 Assign to and from a component
  EConvertError: Cannot assign a TDesignOwner to a TPreviewClipRegion
  EConvertError: Cannot assign a TPreviewClipRegion to a TDesignOwner
buttons: owner item nil TRUE, added FALSE, count 0
Add
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  TMyButton, index 0, ID 0, name path Bar.Buttons[0], display name TMyButton
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 0, state 1, hint ""
Add another
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 1]
  button mask 10, id 0, bitmap 0, icon 501, tip "", flags 0, state 1, hint ""
  [GetHIcon 0]
  [GetHIcon 1]
  array of 2
    mask 10, id 0, icon 500, tip "", flags 0
    mask 10, id 1, icon 501, tip "", flags 0
  [GetHIcon 1]
  button mask 10, id 0, bitmap 0, icon 501, tip "", flags 0, state 1, hint ""
ButtonState := [0]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 0, state 1, hint ""
ButtonState := [1]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 3, state 2, hint ""
ButtonState := [2]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 5, state 4, hint ""
ButtonState := [3]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 9, state 8, hint ""
ButtonState := [4]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 17, state 16, hint ""
ButtonState := []
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 1, state 0, hint ""
ButtonState := [] again
  [OnChange list TThumbBarButtonListBase]
ButtonState := all
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 10, id 0, bitmap 0, icon 500, tip "", flags 30, state 31, hint ""
  [OnChange list TThumbBarButtonListBase]
Hint := empty, hello, hello again
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "", flags 0, state 1, hint ""
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  button mask 14, id 0, bitmap 0, icon 500, tip "hello", flags 0, state 1, hint "hello"
a hint of 263 characters, one with a #0
  [OnChange list TThumbBarButtonListBase]
  length 259, last xxy
  [OnChange list TThumbBarButtonListBase]
  length 1
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  [GetHIcon 1]
  array of 2
    mask 14, id 0, icon 500, tip "h", flags 0
    mask 14, id 1, icon 501, tip "", flags 0
action-less ExecuteButtonAction, DoButtonClickEvent(0)
  FALSE
BeginUpdate, changes, EndUpdate
  [OnChange list TThumbBarButtonListBase]
  added TRUE
Add up to seven
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  count 7
Add an eighth
  ETaskbarException: Windows taskbar only supports 7 buttons on preview tabs
  count 7
Insert an eighth
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  ETaskbarException: Windows taskbar only supports 7 buttons on preview tabs
  count 7
Delete 0 and 2, Insert(0)
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  count 5, IDs 1 2
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 0]
  [GetHIcon 1]
  [GetHIcon 2]
  [GetHIcon 3]
  [GetHIcon 4]
  [GetHIcon 5]
  array of 6
    mask 10, id 0, icon 500, tip "", flags 0
    mask 14, id 1, icon 501, tip "", flags 1
    mask 10, id 2, icon 502, tip "", flags 0
    mask 10, id 3, icon 503, tip "", flags 0
    mask 10, id 4, icon 504, tip "", flags 0
    mask 10, id 5, icon 505, tip "", flags 0
owner item
  TRUE
the action's states given directly
  [SetActionImageIndex 7]
  [GetHIcon 1]
  button mask 10, id 0, bitmap 0, icon 501, tip "", flags 0, state 1, hint ""
  [SetActionEnabled False]
  [GetHIcon 1]
  button mask 10, id 0, bitmap 0, icon 501, tip "", flags 0, state 0, hint ""
  [SetActionEnabled True]
  [SetActionVisible False]
  [GetHIcon 1]
  button mask 10, id 0, bitmap 0, icon 501, tip "", flags 8, state 9, hint ""
  [SetActionVisible True]
  [GetHIcon 1]
  button mask 10, id 0, bitmap 0, icon 501, tip "", flags 0, state 1, hint ""
  [SetActionHint hh]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "hh", flags 0, state 1, hint "hh"
Action := A
  [OnActionChange TContainedAction]
  [OnChange list TThumbBarButtonListBase]
  action given: TRUE
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "hh", flags 0, state 1, hint "hh"
Action := A again
A.Enabled := True
  [SetActionEnabled True]
A.Visible := False
  [SetActionVisible False]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "hh", flags 8, state 9, hint "hh"
A.Hint := h2
  [SetActionHint h2]
  [OnChange list TThumbBarButtonListBase]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "h2", flags 8, state 9, hint "h2"
A.ImageIndex := 4, A.Caption := c, A.Checked := True
  [SetActionImageIndex 4]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "h2", flags 8, state 9, hint "h2"
A.Enabled := False, A.Visible := True
  [SetActionEnabled False]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "h2", flags 8, state 8, hint "h2"
  [SetActionVisible True]
  [GetHIcon 1]
  button mask 14, id 0, bitmap 0, icon 501, tip "h2", flags 1, state 0, hint "h2"
ExecuteButtonAction
  [OnExecute TContainedAction, component nil: True]
  TRUE
DoButtonClickEvent(1)
  [OnExecute TContainedAction, component nil: True]
  without OnExecute: FALSE
Action := nil
  [OnActionChange nil]
  [OnChange list TThumbBarButtonListBase]
  action nil: TRUE
Action := A, A freed
  [OnActionChange TContainedAction]
  [OnChange list TThumbBarButtonListBase]
  action nil: TRUE
a button with an action freed
  [OnActionChange TContainedAction]
  [OnChange list TThumbBarButtonListBase]
  [OnChange list TThumbBarButtonListBase]
DWM previews
  thumbnail refused: TRUE
  live preview refused: TRUE TRUE
  REGCLS 0 1 2 4
revoked: TRUE
done
*)
