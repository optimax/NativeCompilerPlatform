unit System.Win.TaskbarCore;

{ Delphi's System.Win.TaskbarCore (TO-DO-PAS "Compile VCL: System.Win.TaskbarCore and System.Win.Taskbar"): what
  Vcl.Forms (TTaskbarHandler, a form's TaskbarHandler) and Vcl.Taskbar (TTaskbar) derive from, over System.Win.Taskbar's
  TWinTaskbar. TTaskbarBase keeps a window's progress, overlay hint, tab properties, tooltip and clip region; Initialize
  makes its TWinTaskbar (TaskbarIsAvailable from Windows 7 on, none while its owner is designed), and each property set
  shows itself at once (ApplyProgressChanges, ApplyOverlayChanges, ApplyTabsChanges, ApplyClipAreaChanges) where the
  taskbar is there, the owner is not designed and the form has a window; otherwise the change waits for
  CheckApplyChanges, which applies them all once (ApplyChanges). The progress value stays from 0 to its maximum; of the
  tab properties' two thumbnails and two peeks only the one not set before stays where both are given. UpdateTab
  registers the form's tab once (ETaskbarException where Windows refuses), until UnregisterTab. The thumbnail buttons
  (TThumbBarButtonBase in a TThumbBarButtonListBase, at most MAX_BUTTON_COUNT) hold their THUMBBUTTON: the state's flags,
  the hint as its tooltip (259 characters), the icon of GetHIcon, an action's enabled, visible and hint states through
  TThumbButtonActionLink. Written for Native Pascal from the unit's interface and dcc64 37.0's behaviour: nothing in it
  is copied from Delphi's run-time library. }

interface

{$SCOPEDENUMS ON}

uses
  System.SysUtils, System.Classes, System.Actions, System.Win.Taskbar, Winapi.Windows, Winapi.ShlObj, System.Generics.Collections;

const
  MAX_BUTTON_COUNT = 7;

type
  TThumbButtonState = (Enabled, DismissOnClick, NoBackground, Hidden, NonInteractive);
  TThumbButtonStates = set of TThumbButtonState;

  TThumbTabProperty = (AppThumbAlways, AppThumbWhenActive, AppPeekAlways, AppPeekWhenActive, CustomizedPreview);
  TThumbTabProperties = set of TThumbTabProperty;

  TTaskBarProgressState = (None, Indeterminate, Normal, Error, Paused);

  TThumButtonArray = array of THUMBBUTTON;

  TProgressState = record
    State: TTaskBarProgressState;
    MaxValue: Int64;
    CurrentValue: Int64;
  end;

  TTaskbarHandler = class(TComponent)
  public
    procedure DoWindowPreviewRequest; virtual; abstract;
    procedure DoThumbPreviewRequest(APreviewHeight, APreviewWidth: Word); virtual; abstract;
    procedure DoThumbButtonNotify(ItemID: Word); virtual; abstract;
    procedure CheckApplyChanges; virtual; abstract;
    procedure Initialize; virtual; abstract;
    procedure UnregisterTab; virtual; abstract;
    function ActivateTab: Boolean; virtual; abstract;
  end;

  TPreviewClipRegion = class(TPersistent)
  private
    FBounds: TRect;
    FOnChange: TNotifyEvent;
    procedure SetConstraints(Index: Integer; Value: Integer);
    function GetConstraints(Index: Integer): Integer;
  protected
    procedure Change;
    procedure AssignTo(Dest: TPersistent); override;
  public
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
    property Bounds: TRect read FBounds;
  published
    property Left: Integer index 0 read GetConstraints write SetConstraints default 0;
    property Top: Integer index 1 read GetConstraints write SetConstraints default 0;
    property Height: Integer index 2 read GetConstraints write SetConstraints default 0;
    property Width: Integer index 3 read GetConstraints write SetConstraints default 0;
  end;

  TThumbBarButtonBase = class;

  TThumbButtonActionLink = class(TContainedActionLink)
  private
    FClient: TThumbBarButtonBase;
  protected
    procedure AssignClient(AClient: TObject); override;
    procedure SetVisible(Value: Boolean); override;
    procedure SetEnabled(Value: Boolean); override;
    procedure SetHint(const Value: string); override;
    procedure SetImageIndex(Value: Integer); override;
  end;

  TThumbBarButtonBase = class(TCollectionItem)
  private
    FButton: THUMBBUTTON;
    FButtonState: TThumbButtonStates;
    FActionLink: TContainedActionLink;
    procedure SetButtonState(const Value: TThumbButtonStates);
    procedure SetHint(const Value: string);
    function ReadHint: string;
    procedure UpdateButtonStatus;
  protected
    procedure OnActionChange(Sender: TObject); dynamic; abstract;
    procedure SetActionImageIndex(Value: Integer); dynamic;
    procedure SetActionVisible(Value: Boolean); dynamic;
    procedure SetActionEnabled(Value: Boolean); dynamic;
    procedure SetActionHint(const Value: string); dynamic;

    procedure SetAction(const Value: TBasicAction); virtual;
    function GetAction: TBasicAction; virtual;
  public
    constructor Create(Collection: TCollection); override;
    destructor Destroy; override;
    function ExecuteButtonAction(const ASender: TObject): Boolean; dynamic;
    function GetHIcon: HICON; virtual; abstract;
    function GetButton: THUMBBUTTON;
    function GetNamePath: string; override;
    property ButtonState: TThumbButtonStates read FButtonState write SetButtonState default [TThumbButtonState.Enabled];
    property Action: TBasicAction read GetAction write SetAction;
    property Hint: string read ReadHint write SetHint;
  end;

  TThumbBarButtonListBase = class(TOwnedCollection)
  private
    [Weak] FOwnerItem: TCollectionItem;
    FButtonsAdded: Boolean;
    FOnChange: TNotifyEvent;
  protected
    procedure Update(Item: TCollectionItem); override;
  public
    constructor Create(const AOwner: TPersistent; const ItemClass: TCollectionItemClass; const AOwnerItem: TCollectionItem = nil);
    procedure DoButtonClickEvent(AIndex: Integer);
    function Add: TThumbBarButtonBase;
    function GetButtonArray: TThumButtonArray;
    property OwnerItem: TCollectionItem read FOwnerItem;
    property ButtonsAdded: Boolean read FButtonsAdded write FButtonsAdded;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
  end;

  TTaskbarBase = class(TTaskbarHandler)
  private
    FTaskBar: TWinTaskbar;
    FProgressState: TProgressState;
    FPreviewClipRegion: TPreviewClipRegion;
    FOverlayHint: string;
    FTabProperties: TThumbTabProperties;
    FToolTip: string;
    FChangesNeedsToBeApplied: Boolean;
    FTaskbarIsAvailable: Boolean;
    FRegistered: Boolean;
    procedure SetProgressValue(const Value: Int64);
    procedure SetProgressMaxValue(const Value: Int64);
    procedure SetPreviewClipRegion(const Value: TPreviewClipRegion);
    function GetProgressMaxValue: Int64;
    function GetProgressState: TTaskBarProgressState;
    function GetProgressValue: Int64;
    procedure SetOverlayHint(const Value: string);
    procedure SetProgressState(const Value: TTaskBarProgressState);
    procedure SetTabProperties(const Value: TThumbTabProperties);
    procedure SetToolTip(const Value: string);
    function HasTaskbar: Boolean;
    function CanApply: Boolean;
    function FormWindow(out Handle: HWND): Boolean;
  protected
    function GetOwner: TPersistent; override;
    function GetFormHandle: HWND; virtual; abstract;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
    procedure Initialize; override;
    procedure InvalidateThumbPreview;
    procedure UpdateClipRegion(const ATaskbar: TWinTaskbar);
    procedure UpdateTab;
    procedure CheckApplyChanges; override;
    procedure ApplyChanges;
    procedure ApplyOverlayChanges;
    procedure ApplyProgressChanges;
    procedure ApplyButtonsChanges; virtual; abstract;
    procedure ApplyTabsChanges;
    procedure ApplyClipAreaChanges;
    procedure ClearClipArea;
    procedure UnregisterTab; override;
    function GetMainWindowHwnd: HWND; virtual; abstract;
    function GetOverlayHIcon: HICON; virtual; abstract;
    property TaskbarIsAvailable: Boolean read FTaskbarIsAvailable;
    property PreviewClipRegion: TPreviewClipRegion read FPreviewClipRegion write SetPreviewClipRegion;
    property ProgressState: TTaskBarProgressState read GetProgressState write SetProgressState default TTaskBarProgressState.none;
    property ProgressMaxValue: Int64 read GetProgressMaxValue write SetProgressMaxValue  default 0;
    property ProgressValue: Int64 read GetProgressValue write SetProgressValue  default 0;
    property OverlayHint: string read FOverlayHint write SetOverlayHint;
    property TabProperties: TThumbTabProperties read FTabProperties write SetTabProperties;
    property ToolTip: string read FToolTip write SetToolTip;
    property TaskBar: TWinTaskbar read FTaskBar;
  end;

implementation

uses
  Winapi.DwmApi, System.RTLConsts;

const
  { Each progress state's TBPF_ flag, for ITaskbarList3.SetProgressState. }
  ProgressFlags: array[TTaskBarProgressState] of Integer = (TBPF_NOPROGRESS, TBPF_INDETERMINATE, TBPF_NORMAL, TBPF_ERROR,
    TBPF_PAUSED);
  { Each tab property's STPF_ flag, for ITaskbarList4.SetTabProperties; a customized preview is DWM's, not a flag. }
  TabFlags: array[TThumbTabProperty] of Integer = (STPF_USEAPPTHUMBNAILALWAYS, STPF_USEAPPTHUMBNAILWHENACTIVE,
    STPF_USEAPPPEEKALWAYS, STPF_USEAPPPEEKWHENACTIVE, 0);
  { The longest tooltip a THUMBBUTTON holds: szTip's 260 characters, its #0 among them. }
  MaxTip = 259;

{ TPreviewClipRegion }

function TPreviewClipRegion.GetConstraints(Index: Integer): Integer;
begin
  case Index of
    0: Result := FBounds.Left;
    1: Result := FBounds.Top;
    2: Result := FBounds.Bottom - FBounds.Top;
  else
    Result := FBounds.Right - FBounds.Left;
  end;
end;

{ Left and Top move that side alone; Height and Width move the bottom and the right side from the top and the left. }
procedure TPreviewClipRegion.SetConstraints(Index: Integer; Value: Integer);
begin
  if Value = GetConstraints(Index) then
    Exit;
  case Index of
    0: FBounds.Left := Value;
    1: FBounds.Top := Value;
    2: FBounds.Bottom := FBounds.Top + Value;
  else
    FBounds.Right := FBounds.Left + Value;
  end;
  Change;
end;

procedure TPreviewClipRegion.Change;
begin
  if Assigned(FOnChange) then
    FOnChange(Self);
end;

{ Another region takes these bounds; this one's OnChange is told, as Delphi 13's is. }
procedure TPreviewClipRegion.AssignTo(Dest: TPersistent);
begin
  if Dest is TPreviewClipRegion then
  begin
    TPreviewClipRegion(Dest).FBounds := FBounds;
    Change;
  end
  else
    inherited AssignTo(Dest);
end;

{ TThumbButtonActionLink }

procedure TThumbButtonActionLink.AssignClient(AClient: TObject);
begin
  FClient := AClient as TThumbBarButtonBase;
end;

procedure TThumbButtonActionLink.SetVisible(Value: Boolean);
begin
  if IsVisibleLinked then
    FClient.SetActionVisible(Value);
end;

procedure TThumbButtonActionLink.SetEnabled(Value: Boolean);
begin
  if IsEnabledLinked then
    FClient.SetActionEnabled(Value);
end;

procedure TThumbButtonActionLink.SetHint(const Value: string);
begin
  if IsHintLinked then
    FClient.SetActionHint(Value);
end;

procedure TThumbButtonActionLink.SetImageIndex(Value: Integer);
begin
  if IsImageIndexLinked then
    FClient.SetActionImageIndex(Value);
end;

{ TThumbBarButtonBase }

{ A button shows its icon and its flags; a collection holds at most MAX_BUTTON_COUNT, one more (by TCollection.Insert,
  which Add does not check) leaving it again with the exception. }
constructor TThumbBarButtonBase.Create(Collection: TCollection);
begin
  inherited Create(Collection);
  FButton.dwMask := THB_ICON or THB_FLAGS;
  ButtonState := [TThumbButtonState.Enabled];
  if (Collection <> nil) and (Collection.Count > MAX_BUTTON_COUNT) then
    raise ETaskbarException.CreateFmt(SButtonsLimitException, [MAX_BUTTON_COUNT]);
end;

destructor TThumbBarButtonBase.Destroy;
begin
  FActionLink.Free;
  FActionLink := nil;
  inherited Destroy;
end;

{ The state's THBF_ flags: disabled unless Enabled, and one flag for each other state. }
procedure TThumbBarButtonBase.UpdateButtonStatus;
var
  Flags: Integer;
begin
  Flags := THBF_ENABLED;
  if not (TThumbButtonState.Enabled in FButtonState) then
    Flags := Flags or THBF_DISABLED;
  if TThumbButtonState.DismissOnClick in FButtonState then
    Flags := Flags or THBF_DISMISSONCLICK;
  if TThumbButtonState.NoBackground in FButtonState then
    Flags := Flags or THBF_NOBACKGROUND;
  if TThumbButtonState.Hidden in FButtonState then
    Flags := Flags or THBF_HIDDEN;
  if TThumbButtonState.NonInteractive in FButtonState then
    Flags := Flags or THBF_NONINTERACTIVE;
  FButton.dwFlags := Flags;
end;

procedure TThumbBarButtonBase.SetButtonState(const Value: TThumbButtonStates);
begin
  FButtonState := Value;
  UpdateButtonStatus;
  Changed(False);
end;

{ The hint is the button's tooltip, cut to what THUMBBUTTON holds; read back from it, up to a #0. }
procedure TThumbBarButtonBase.SetHint(const Value: string);
var
  Count, I: Integer;
begin
  Count := Length(Value);
  if Count > MaxTip then
    Count := MaxTip;
  for I := 0 to Count - 1 do
    FButton.szTip[I] := Value[I + 1];
  FButton.szTip[Count] := #0;
  FButton.dwMask := FButton.dwMask or THB_TOOLTIP;
  Changed(False);
end;

function TThumbBarButtonBase.ReadHint: string;
begin
  Result := PWideChar(@FButton.szTip[0]);
end;

function TThumbBarButtonBase.GetButton: THUMBBUTTON;
begin
  FButton.hIcon := GetHIcon;
  Result := FButton;
end;

function TThumbBarButtonBase.GetNamePath: string;
begin
  Result := inherited GetNamePath;
end;

procedure TThumbBarButtonBase.SetActionImageIndex(Value: Integer);
begin
end;

{ An action's visibility shows at once in the flags; its enabled state is kept in ButtonState only, for the flags the
  next change of the state or the visibility writes, as Delphi 13's does. }
procedure TThumbBarButtonBase.SetActionVisible(Value: Boolean);
begin
  if Value then
    Exclude(FButtonState, TThumbButtonState.Hidden)
  else
    Include(FButtonState, TThumbButtonState.Hidden);
  UpdateButtonStatus;
end;

procedure TThumbBarButtonBase.SetActionEnabled(Value: Boolean);
begin
  if Value then
    Include(FButtonState, TThumbButtonState.Enabled)
  else
    Exclude(FButtonState, TThumbButtonState.Enabled);
end;

procedure TThumbBarButtonBase.SetActionHint(const Value: string);
begin
  Hint := Value;
end;

function TThumbBarButtonBase.GetAction: TBasicAction;
begin
  if FActionLink <> nil then
    Result := FActionLink.Action
  else
    Result := nil;
end;

{ Another action (or none) linked; the descendant's OnActionChange is given it, then the collection is told. }
procedure TThumbBarButtonBase.SetAction(const Value: TBasicAction);
begin
  if Value = GetAction then
    Exit;
  if Value = nil then
  begin
    FActionLink.Free;
    FActionLink := nil;
  end
  else
  begin
    if FActionLink = nil then
      FActionLink := TThumbButtonActionLink.Create(Self);
    FActionLink.Action := Value;
  end;
  OnActionChange(Value);
  Changed(False);
end;

{ The action executed, without a component, where there is one; whether it was. }
function TThumbBarButtonBase.ExecuteButtonAction(const ASender: TObject): Boolean;
begin
  Result := (FActionLink <> nil) and (FActionLink.Action <> nil) and FActionLink.Execute;
end;

{ TThumbBarButtonListBase }

constructor TThumbBarButtonListBase.Create(const AOwner: TPersistent; const ItemClass: TCollectionItemClass; const AOwnerItem: TCollectionItem = nil);
begin
  inherited Create(AOwner, ItemClass);
  FOwnerItem := AOwnerItem;
end;

procedure TThumbBarButtonListBase.Update(Item: TCollectionItem);
begin
  inherited Update(Item);
  if Assigned(FOnChange) then
    FOnChange(Self);
end;

procedure TThumbBarButtonListBase.DoButtonClickEvent(AIndex: Integer);
var
  Button: TThumbBarButtonBase;
begin
  Button := TThumbBarButtonBase(Items[AIndex]);
  Button.ExecuteButtonAction(Button);
end;

function TThumbBarButtonListBase.Add: TThumbBarButtonBase;
begin
  if Count >= MAX_BUTTON_COUNT then
    raise ETaskbarException.CreateFmt(SButtonsLimitException, [MAX_BUTTON_COUNT]);
  Result := TThumbBarButtonBase(inherited Add);
end;

{ The buttons' THUMBBUTTONs, each with its place in the list as its ID. }
function TThumbBarButtonListBase.GetButtonArray: TThumButtonArray;
var
  I: Integer;
begin
  SetLength(Result, Count);
  for I := 0 to Count - 1 do
  begin
    Result[I] := TThumbBarButtonBase(Items[I]).GetButton;
    Result[I].iId := I;
  end;
end;

{ TTaskbarBase }

constructor TTaskbarBase.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FPreviewClipRegion := TPreviewClipRegion.Create;
end;

destructor TTaskbarBase.Destroy;
begin
  FTaskBar.Free;
  FTaskBar := nil;
  FPreviewClipRegion.Free;
  FPreviewClipRegion := nil;
  inherited Destroy;
end;

function TTaskbarBase.GetOwner: TPersistent;
begin
  Result := Owner;
end;

{ The taskbar is there: Initialize made it. }
function TTaskbarBase.HasTaskbar: Boolean;
begin
  Result := FTaskbarIsAvailable and (FTaskBar <> nil);
end;

{ A change can be shown: the taskbar is there and the owner is not designed. }
function TTaskbarBase.CanApply: Boolean;
begin
  Result := HasTaskbar and not ((Owner <> nil) and (csDesigning in Owner.ComponentState));
end;

{ The form's window; where it has none yet, the changes wait for CheckApplyChanges, else they are shown now. }
function TTaskbarBase.FormWindow(out Handle: HWND): Boolean;
begin
  Handle := GetFormHandle;
  Result := Handle <> 0;
  FChangesNeedsToBeApplied := not Result;
end;

procedure TTaskbarBase.Initialize;
begin
  FTaskbarIsAvailable := CheckWin32Version(6, 1);
  if FTaskbarIsAvailable and (FTaskBar = nil) and not ((Owner <> nil) and (csDesigning in Owner.ComponentState)) then
    FTaskBar := TWinTaskbar.Create;
end;

procedure TTaskbarBase.CheckApplyChanges;
begin
  if FChangesNeedsToBeApplied then
  begin
    FChangesNeedsToBeApplied := False;
    ApplyChanges;
  end;
end;

procedure TTaskbarBase.ApplyChanges;
begin
  if not HasTaskbar then
    Exit;
  FTaskBar.MainWindow := GetMainWindowHwnd;
  ApplyOverlayChanges;
  ApplyButtonsChanges;
  ApplyTabsChanges;
  ApplyClipAreaChanges;
  ApplyProgressChanges;
end;

procedure TTaskbarBase.ApplyOverlayChanges;
var
  Handle: HWND;
begin
  if CanApply and FormWindow(Handle) then
    FTaskBar.SetOverlayIcon(GetOverlayHIcon, FOverlayHint);
end;

procedure TTaskbarBase.ApplyProgressChanges;
var
  Handle: HWND;
begin
  if CanApply and FormWindow(Handle) then
  begin
    FTaskBar.SetProgressValue(UInt64(FProgressState.CurrentValue), UInt64(FProgressState.MaxValue));
    FTaskBar.SetProgressState(ProgressFlags[FProgressState.State]);
  end;
end;

{ The tab, its clip and its tooltip; a customized preview asks DWM for the form's iconic thumbnail and peek (Vcl.Forms
  gives them by its handler's DoThumbPreviewRequest and DoWindowPreviewRequest). }
procedure TTaskbarBase.ApplyTabsChanges;
var
  Handle: HWND;
  Iconic: BOOL;
begin
  if CanApply and FormWindow(Handle) then
  begin
    UpdateTab;
    UpdateClipRegion(FTaskBar);
    FTaskBar.SetThumbnailTooltip(GetFormHandle, FToolTip);
    Iconic := TThumbTabProperty.CustomizedPreview in FTabProperties;
    DwmSetWindowAttribute(Handle, DWMWA_FORCE_ICONIC_REPRESENTATION, @Iconic, SizeOf(Iconic));
    DwmSetWindowAttribute(Handle, DWMWA_HAS_ICONIC_BITMAP, @Iconic, SizeOf(Iconic));
  end;
end;

{ The clip region on the form's thumbnail, or none where it has no width or no height (a negative one clips, as Delphi
  13's does, where UpdateClipRegion clips nothing). }
procedure TTaskbarBase.ApplyClipAreaChanges;
var
  Handle: HWND;
begin
  if CanApply and FormWindow(Handle) then
    if (FPreviewClipRegion.Width = 0) or (FPreviewClipRegion.Height = 0) then
      FTaskBar.ClearThumbnailClip(GetFormHandle)
    else
      FTaskBar.SetThumbnailClip(GetFormHandle, FPreviewClipRegion.Bounds);
end;

procedure TTaskbarBase.ClearClipArea;
begin
  if CanApply then
    FTaskBar.ClearThumbnailClip(GetFormHandle);
end;

{ The clip region on the form's thumbnail through ATaskbar, or none where the region is empty (its width or its height
  0 or less). }
procedure TTaskbarBase.UpdateClipRegion(const ATaskbar: TWinTaskbar);
var
  Handle: HWND;
begin
  Handle := GetFormHandle;
  if (FPreviewClipRegion.Width <= 0) or (FPreviewClipRegion.Height <= 0) then
    ATaskbar.ClearThumbnailClip(Handle)
  else
    ATaskbar.SetThumbnailClip(Handle, FPreviewClipRegion.Bounds);
end;

{ The form's tab registered once (its order and its activation given; a failure of those is left), then its properties. }
procedure TTaskbarBase.UpdateTab;
var
  Handle: HWND;
  Flags: Integer;
  Prop: TThumbTabProperty;
begin
  if not HasTaskbar then
    Exit;
  Handle := GetFormHandle;
  if not FRegistered then
  begin
    if not FTaskBar.RegisterTab(Handle) then
      raise ETaskbarException.CreateFmt(SCouldNotRegisterTabException, [FTaskBar.LastError]);
    FTaskBar.SetTabOrder(Handle);
    FTaskBar.SetTabActive(Handle);
    FRegistered := True;
  end;
  Flags := STPF_NONE;
  for Prop := Low(TThumbTabProperty) to High(TThumbTabProperty) do
    if Prop in FTabProperties then
      Flags := Flags or TabFlags[Prop];
  FTaskBar.SetTabProperties(Handle, Flags);
end;

procedure TTaskbarBase.UnregisterTab;
begin
  FRegistered := False;
end;

procedure TTaskbarBase.InvalidateThumbPreview;
begin
  DwmInvalidateIconicBitmaps(GetFormHandle);
end;

function TTaskbarBase.GetProgressMaxValue: Int64;
begin
  Result := FProgressState.MaxValue;
end;

function TTaskbarBase.GetProgressState: TTaskBarProgressState;
begin
  Result := FProgressState.State;
end;

function TTaskbarBase.GetProgressValue: Int64;
begin
  Result := FProgressState.CurrentValue;
end;

{ A value other than the one held is kept from 0 to the maximum and shown (the same value given again shows nothing,
  one beyond the maximum shows it each time). }
procedure TTaskbarBase.SetProgressValue(const Value: Int64);
var
  Kept: Int64;
begin
  if Value = FProgressState.CurrentValue then
    Exit;
  Kept := Value;
  if Kept > FProgressState.MaxValue then
    Kept := FProgressState.MaxValue;
  if Kept < 0 then
    Kept := 0;
  FProgressState.CurrentValue := Kept;
  FChangesNeedsToBeApplied := True;
  ApplyProgressChanges;
end;

{ A maximum other than the one held, at least 0; a value above it comes down to it first. }
procedure TTaskbarBase.SetProgressMaxValue(const Value: Int64);
begin
  if Value = FProgressState.MaxValue then
    Exit;
  if Value < 0 then
    FProgressState.MaxValue := 0
  else
    FProgressState.MaxValue := Value;
  if FProgressState.CurrentValue > FProgressState.MaxValue then
    SetProgressValue(FProgressState.MaxValue);
  FChangesNeedsToBeApplied := True;
  ApplyProgressChanges;
end;

procedure TTaskbarBase.SetProgressState(const Value: TTaskBarProgressState);
begin
  if Value = FProgressState.State then
    Exit;
  FProgressState.State := Value;
  FChangesNeedsToBeApplied := True;
  ApplyProgressChanges;
end;

procedure TTaskbarBase.SetOverlayHint(const Value: string);
begin
  FOverlayHint := Value;
  FChangesNeedsToBeApplied := True;
  ApplyOverlayChanges;
end;

{ Windows takes one of a thumbnail's and one of a peek's two choices: where both are given, the one not held before. }
procedure TTaskbarBase.SetTabProperties(const Value: TThumbTabProperties);
var
  Props: TThumbTabProperties;
begin
  Props := Value;
  if (TThumbTabProperty.AppThumbAlways in Props) and (TThumbTabProperty.AppThumbWhenActive in Props) then
    if TThumbTabProperty.AppThumbAlways in FTabProperties then
      Exclude(Props, TThumbTabProperty.AppThumbAlways)
    else
      Exclude(Props, TThumbTabProperty.AppThumbWhenActive);
  if (TThumbTabProperty.AppPeekAlways in Props) and (TThumbTabProperty.AppPeekWhenActive in Props) then
    if TThumbTabProperty.AppPeekAlways in FTabProperties then
      Exclude(Props, TThumbTabProperty.AppPeekAlways)
    else
      Exclude(Props, TThumbTabProperty.AppPeekWhenActive);
  FTabProperties := Props;
  FChangesNeedsToBeApplied := True;
  ApplyTabsChanges;
end;

procedure TTaskbarBase.SetToolTip(const Value: string);
begin
  if Value = FToolTip then
    Exit;
  FToolTip := Value;
  FChangesNeedsToBeApplied := True;
  ApplyTabsChanges;
end;

procedure TTaskbarBase.SetPreviewClipRegion(const Value: TPreviewClipRegion);
begin
  FPreviewClipRegion.Assign(Value);
  FChangesNeedsToBeApplied := True;
  ApplyClipAreaChanges;
end;

end.
