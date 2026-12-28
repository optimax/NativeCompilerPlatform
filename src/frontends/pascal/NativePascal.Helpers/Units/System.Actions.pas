unit System.Actions;

{ Delphi's System.Actions (TO-DO-PAS "Compile VCL: System.Actions"): the actions that Vcl.ActnList's TCustomAction,
  TCustomActionList and TActionLink derive from. TContainedAction tells each of its links that is a TContainedActionLink
  of a property's new value before it takes it, then calls Change; Checked set in a group above 0 unchecks the others of
  its list's group, and a GroupIndex given that meets a checked action of its list's group unchecks this one. The Caption
  follows the Name where they were equal, unless the action has links or is loading. In a list that is asSuspended,
  Enabled changes nothing else; asSuspendedEnabled keeps each action's Enabled (SavedEnabledState) and enables it, and
  gives it back when the list is asNormal again, where each action is updated. A list frees its actions with it; its
  Actions[I] := X assigns X to the action there. Category's change is the list's Change, which calls each action's. The
  registration of actions is the design time's procedures (EActionError without them); the shortcuts registered are a
  list of their own. Written for Native Pascal from the unit's interface and dcc64 37.0's behaviour: nothing in it is
  copied from Delphi's run-time library. }

interface

uses
  System.SysUtils, System.Classes, System.Generics.Collections, System.UITypes;

type
  EActionError = class(Exception)
  end;

  TStatusAction = (saNone, saTrivial, saDefault, saRequiredEmpty, saRequired, saValid, saInvalid, saWaiting, saWarning,
    saUnused, saCalculated, saError, saOther);

  TContainedActionList = class;
  TContainedActionListClass = class of TContainedActionList;
  TContainedActionLink = class;

  TCustomShortCutList = class(TStringList)
  private
    function GetShortCuts(Index: Integer): System.Classes.TShortCut; inline;
  public
    function IndexOfShortCut(const ShortCut: System.Classes.TShortCut): Integer; overload;
    function IndexOfShortCut(const ShortCut: string): Integer; overload;
    property ShortCuts[Index: Integer]: System.Classes.TShortCut read GetShortCuts;
  end;

  TContainedAction = class(TBasicAction)
  private
    FCategory: string;
    FActionList: TContainedActionList;
    FSavedEnabledState: Boolean;
    FDisableIfNoHandler: Boolean;
    FAutoCheck: Boolean;
    FCaption: string;
    FChecked: Boolean;
    FEnabled: Boolean;
    FGroupIndex: Integer;
    FHelpContext: THelpContext;
    FHelpKeyword: string;
    FHelpType: THelpType;
    FHint: string;
    FVisible: Boolean;
    FShortCut: System.Classes.TShortCut;
    FSecondaryShortCuts: TCustomShortCutList;
    FImageIndex: System.UITypes.TImageIndex;
    FChecking: Boolean;
    FStatusAction: TStatusAction;
    FOnHint: THintEvent;
    function GetIndex: Integer;
    procedure SetIndex(Value: Integer);
    procedure SetCategory(const Value: string);
    function GetSecondaryShortCuts: TCustomShortCutList;
    procedure SetSecondaryShortCuts(const Value: TCustomShortCutList);
    function IsSecondaryShortCutsStored: Boolean;
    function LinkAt(Index: Integer): TContainedActionLink;
    function GroupHasChecked(Group: Integer): Boolean;
  protected
    procedure ReadState(Reader: TReader); override;
    function SecondaryShortCutsCreated: Boolean;
    function CreateShortCutList: TCustomShortCutList; virtual;
    property SavedEnabledState: Boolean read FSavedEnabledState write FSavedEnabledState;
    procedure AssignTo(Dest: TPersistent); override;
    function HandleShortCut: Boolean; virtual;
    procedure SetAutoCheck(Value: Boolean); virtual;
    procedure SetCaption(const Value: string); virtual;
    procedure SetName(const Value: TComponentName); override;
    procedure SetChecked(Value: Boolean); virtual;
    procedure SetEnabled(Value: Boolean); virtual;
    procedure SetGroupIndex(const Value: Integer); virtual;
    procedure SetHelpContext(Value: THelpContext); virtual;
    procedure SetHelpKeyword(const Value: string); virtual;
    procedure SetHelpType(Value: THelpType); virtual;
    procedure SetHint(const Value: string); virtual;
    procedure SetVisible(Value: Boolean); virtual;
    procedure SetShortCut(Value: System.Classes.TShortCut); virtual;
    procedure SetImageIndex(Value: System.UITypes.TImageIndex); virtual;
    procedure SetStatusAction(const Value: TStatusAction); virtual;
    procedure SetActionList(AActionList: TContainedActionList); virtual;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
    function GetParentComponent: TComponent; override;
    function HasParent: Boolean; override;
    procedure SetParentComponent(AParent: TComponent); override;
    property ActionList: TContainedActionList read FActionList write SetActionList;
    function Suspended: Boolean; override;
    property Index: Integer read GetIndex write SetIndex stored False;
    property DisableIfNoHandler: Boolean read FDisableIfNoHandler write FDisableIfNoHandler default True;
    property AutoCheck: Boolean read FAutoCheck write SetAutoCheck default False;
    property Caption: string read FCaption write SetCaption;
    property Checked: Boolean read FChecked write SetChecked default False;
    property Enabled: Boolean read FEnabled write SetEnabled default True;
    property GroupIndex: Integer read FGroupIndex write SetGroupIndex default 0;
    property HelpContext: THelpContext read FHelpContext write SetHelpContext default 0;
    property HelpKeyword: string read FHelpKeyword write SetHelpKeyword;
    property HelpType: THelpType read FHelpType write SetHelpType default htKeyword;
    property Hint: string read FHint write SetHint;
    property Visible: Boolean read FVisible write SetVisible default True;
    property ShortCut: System.Classes.TShortCut read FShortCut write SetShortCut default 0;
    property SecondaryShortCuts: TCustomShortCutList read GetSecondaryShortCuts write SetSecondaryShortCuts
      stored IsSecondaryShortCutsStored;
    property ImageIndex: System.UITypes.TImageIndex read FImageIndex write SetImageIndex default -1;
    function DoHint(var HintStr: string): Boolean; dynamic;
    property OnHint: THintEvent read FOnHint write FOnHint;
    property StatusAction: TStatusAction read FStatusAction write SetStatusAction;
  published
    property Category: string read FCategory write SetCategory;
  end;

  TContainedActionLink = class(TBasicActionLink)
  protected
    procedure DefaultIsLinked(var Result: Boolean); virtual;
    function IsCaptionLinked: Boolean; virtual;
    function IsCheckedLinked: Boolean; virtual;
    function IsEnabledLinked: Boolean; virtual;
    function IsGroupIndexLinked: Boolean; virtual;
    function IsHelpContextLinked: Boolean; virtual;
    function IsHelpLinked: Boolean; virtual;
    function IsHintLinked: Boolean; virtual;
    function IsImageIndexLinked: Boolean; virtual;
    function IsShortCutLinked: Boolean; virtual;
    function IsVisibleLinked: Boolean; virtual;
    function IsStatusActionLinked: Boolean; virtual;
    procedure SetAutoCheck(Value: Boolean); virtual;
    procedure SetCaption(const Value: string); virtual;
    procedure SetChecked(Value: Boolean); virtual;
    procedure SetEnabled(Value: Boolean); virtual;
    procedure SetGroupIndex(Value: Integer); virtual;
    procedure SetHelpContext(Value: THelpContext); virtual;
    procedure SetHelpKeyword(const Value: string); virtual;
    procedure SetHelpType(Value: THelpType); virtual;
    procedure SetHint(const Value: string); virtual;
    procedure SetImageIndex(Value: Integer); virtual;
    procedure SetShortCut(Value: System.Classes.TShortCut); virtual;
    procedure SetVisible(Value: Boolean); virtual;
    procedure SetStatusAction(const Value: TStatusAction); virtual;
  end;

  TContainedActionLinkClass = class of TContainedActionLink;
  TContainedActionClass = class of TContainedAction;

  TActionListState = (asNormal, asSuspended, asSuspendedEnabled);

  TActionListEnumerator = class
  private
    FIndex: Integer;
    FActionList: TContainedActionList;
    function GetCurrent: TContainedAction; inline;
  public
    constructor Create(AActionList: TContainedActionList);
    function MoveNext: Boolean; inline;
    property Current: TContainedAction read GetCurrent;
  end;

  TEnumActionListEvent = procedure(const Action: TContainedAction; var Done: Boolean) of object;
  TEnumActionListRef = reference to procedure(const Action: TContainedAction; var Done: Boolean);

  TContainedActionList = class(TComponent)
  private
    FActions: TList<TContainedAction>;
    FOnChange: TNotifyEvent;
    FOnExecute: TActionEvent;
    FOnUpdate: TActionEvent;
    FState: TActionListState;
    FOnStateChange: TNotifyEvent;
    function GetAction(Index: Integer): TContainedAction;
    procedure SetAction(Index: Integer; Value: TContainedAction);
    function GetActionCount: Integer;
  protected
    function ActionsCreated: Boolean; inline;
    procedure CheckActionsCreated; inline;
    procedure AddAction(const Action: TContainedAction);
    procedure RemoveAction(const Action: TContainedAction);
    procedure Change; virtual;
    procedure Notification(AComponent: TComponent; Operation: TOperation); override;
    procedure SetChildOrder(Component: TComponent; Order: Integer); override;
    procedure SetState(const Value: TActionListState); virtual;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
    property OnExecute: TActionEvent read FOnExecute write FOnExecute;
    property OnUpdate: TActionEvent read FOnUpdate write FOnUpdate;
    function SameCategory(const Source, Dest: string; const IncludeSubCategory: Boolean = True): Boolean;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
    function ExecuteAction(Action: TBasicAction): Boolean; override;
    procedure GetChildren(Proc: TGetChildProc; Root: TComponent); override;
    function GetEnumerator: TActionListEnumerator;
    function UpdateAction(Action: TBasicAction): Boolean; override;
    function EnumByCategory(Proc: TEnumActionListEvent; const Category: string;
      const IncludeSubCategory: Boolean = True): Boolean; overload;
    function EnumByCategory(Proc: TEnumActionListRef; const Category: string;
      const IncludeSubCategory: Boolean = True): Boolean; overload;
    property Actions[Index: Integer]: TContainedAction read GetAction write SetAction; default;
    property ActionCount: Integer read GetActionCount;
    property State: TActionListState read FState write SetState default asNormal;
    property OnStateChange: TNotifyEvent read FOnStateChange write FOnStateChange;
  end;

type
  TEnumActionProcInfo = Pointer;
  TEnumActionProc = procedure(const Category: string; ActionClass: TBasicActionClass; Info: TEnumActionProcInfo) of object;

procedure RegisterActions(const CategoryName: string; const AClasses: array of TBasicActionClass;
  Resource: TComponentClass);
procedure UnRegisterActions(const AClasses: array of TBasicActionClass);
procedure EnumRegisteredActions(Proc: TEnumActionProc; Info: TEnumActionProcInfo; FrameworkType: string = '');
function CreateAction(AOwner: TComponent; ActionClass: TBasicActionClass; FrameworkType: string = ''): TBasicAction;

var
  vDesignAction: Boolean;
  RegisterActionsProc: procedure(const CategoryName: string; const AClasses: array of TBasicActionClass;
    Resource: TComponentClass) = nil;
  UnRegisterActionsProc: procedure(const AClasses: array of TBasicActionClass) = nil;
  EnumRegisteredActionsProc: procedure(Proc: TEnumActionProc; Info: Pointer; const FrameworkType: string) = nil;
  CreateActionProc: function(AOwner: TComponent; ActionClass: TBasicActionClass;
    const FrameworkType: string): TBasicAction = nil;

function RegisterShortCut(ShortCut: TShortCut; Index: Integer = -1): Integer;
function UnregisterShortCut(ShortCut: TShortCut): Boolean;
function RegisteredShortCutCount: Integer;
function RegisteredShortCut(Index: Integer): TShortCut;

implementation

uses
  System.RTLConsts;

{ TCustomShortCutList }

function TCustomShortCutList.GetShortCuts(Index: Integer): System.Classes.TShortCut;
begin
  // A list's shortcut is the number its descendants' Add keeps as the string's object.
  Result := System.Classes.TShortCut(NativeUInt(Pointer(Objects[Index])));
end;

function TCustomShortCutList.IndexOfShortCut(const ShortCut: System.Classes.TShortCut): Integer;
var
  I: Integer;
begin
  for I := 0 to Count - 1 do
    if ShortCuts[I] = ShortCut then
      Exit(I);
  Result := -1;
end;

function TCustomShortCutList.IndexOfShortCut(const ShortCut: string): Integer;
var
  I: Integer;
begin
  // By its text, ASCII's letters of either case, whatever the list's CaseSensitive says.
  for I := 0 to Count - 1 do
    if SameText(Strings[I], ShortCut) then
      Exit(I);
  Result := -1;
end;

{ TContainedAction }

constructor TContainedAction.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FEnabled := True;
  FVisible := True;
  FImageIndex := -1;
end;

destructor TContainedAction.Destroy;
begin
  if FActionList <> nil then
    FActionList.RemoveAction(Self);
  FreeAndNil(FSecondaryShortCuts);
  inherited Destroy;
end;

function TContainedAction.LinkAt(Index: Integer): TContainedActionLink;
begin
  if Clients[Index] is TContainedActionLink then
    Result := TContainedActionLink(Clients[Index])
  else
    Result := nil;
end;

function TContainedAction.GroupHasChecked(Group: Integer): Boolean;
var
  I: Integer;
  Action: TContainedAction;
begin
  Result := False;
  if FActionList = nil then
    Exit;
  for I := 0 to FActionList.ActionCount - 1 do
  begin
    Action := FActionList[I];
    if (Action <> Self) and (Action.FGroupIndex = Group) and Action.FChecked then
      Exit(True);
  end;
end;

function TContainedAction.GetIndex: Integer;
begin
  if FActionList <> nil then
    Result := FActionList.FActions.IndexOf(Self)
  else
    Result := -1;
end;

procedure TContainedAction.SetIndex(Value: Integer);
var
  Current, Count: Integer;
begin
  if FActionList = nil then
    Exit;
  Current := FActionList.FActions.IndexOf(Self);
  Count := FActionList.FActions.Count;
  // An index beyond the list is taken as its nearest end.
  if Value >= Count then
    Value := Count - 1;
  if Value < 0 then
    Value := 0;
  if (Current >= 0) and (Value <> Current) then
    FActionList.FActions.Move(Current, Value);
end;

procedure TContainedAction.SetCategory(const Value: string);
begin
  if Value = FCategory then
    Exit;
  FCategory := Value;
  if FActionList <> nil then
    FActionList.Change;
end;

function TContainedAction.SecondaryShortCutsCreated: Boolean;
begin
  Result := FSecondaryShortCuts <> nil;
end;

function TContainedAction.CreateShortCutList: TCustomShortCutList;
begin
  // A framework's action makes its own list (Vcl.ActnList's TShortCutList); this one has none.
  Result := nil;
end;

function TContainedAction.GetSecondaryShortCuts: TCustomShortCutList;
begin
  if FSecondaryShortCuts = nil then
    FSecondaryShortCuts := CreateShortCutList;
  Result := FSecondaryShortCuts;
end;

procedure TContainedAction.SetSecondaryShortCuts(const Value: TCustomShortCutList);
var
  List: TCustomShortCutList;
begin
  List := GetSecondaryShortCuts;
  if List <> nil then
    List.Assign(Value);
end;

function TContainedAction.IsSecondaryShortCutsStored: Boolean;
begin
  Result := (FSecondaryShortCuts <> nil) and (FSecondaryShortCuts.Count > 0);
end;

procedure TContainedAction.ReadState(Reader: TReader);
begin
  inherited ReadState(Reader);
  if Reader.Parent is TContainedActionList then
    ActionList := TContainedActionList(Reader.Parent);
end;

procedure TContainedAction.AssignTo(Dest: TPersistent);
var
  Target: TContainedAction;
begin
  if not (Dest is TContainedAction) then
  begin
    inherited AssignTo(Dest);
    Exit;
  end;
  // The properties in this order, through their setters; not Category, DisableIfNoHandler or the action list.
  Target := TContainedAction(Dest);
  Target.AutoCheck := AutoCheck;
  Target.Caption := Caption;
  Target.Checked := Checked;
  Target.Enabled := Enabled;
  Target.GroupIndex := GroupIndex;
  Target.HelpContext := HelpContext;
  Target.HelpKeyword := HelpKeyword;
  Target.HelpType := HelpType;
  Target.Hint := Hint;
  Target.Visible := Visible;
  Target.ShortCut := ShortCut;
  // Where the target has a list of secondary shortcuts (made now if it makes one), it takes this one's, made too.
  if Target.SecondaryShortCuts <> nil then
    Target.SecondaryShortCuts.Assign(SecondaryShortCuts);
  Target.ImageIndex := ImageIndex;
  Target.StatusAction := StatusAction;
  Target.OnExecute := OnExecute;
  Target.OnHint := OnHint;
  Target.OnUpdate := OnUpdate;
  Target.Tag := Tag;
end;

function TContainedAction.HandleShortCut: Boolean;
begin
  Result := Execute;
end;

procedure TContainedAction.SetAutoCheck(Value: Boolean);
var
  I: Integer;
begin
  if Value = FAutoCheck then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetAutoCheck(Value);
  FAutoCheck := Value;
  Change;
end;

procedure TContainedAction.SetCaption(const Value: string);
var
  I: Integer;
begin
  if Value = FCaption then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetCaption(Value);
  FCaption := Value;
  Change;
end;

procedure TContainedAction.SetName(const Value: TComponentName);
var
  Follow: Boolean;
begin
  // The caption follows the name where it was the name, the action has no links and it is not being loaded.
  Follow := (Name = FCaption) and (ClientCount = 0) and not (csLoading in ComponentState);
  inherited SetName(Value);
  if Follow then
    Caption := Value;
end;

procedure TContainedAction.SetChecked(Value: Boolean);
var
  I: Integer;
  Action: TContainedAction;
begin
  if FChecking or (Value = FChecked) then
    Exit;
  FChecking := True;
  try
    for I := 0 to ClientCount - 1 do
      if LinkAt(I) <> nil then
        LinkAt(I).SetChecked(Value);
    FChecked := Value;
    // Checked in a group above 0: each other action of the list's group is unchecked, before this one's Change.
    if Value and (FGroupIndex > 0) and (FActionList <> nil) then
      for I := 0 to FActionList.ActionCount - 1 do
      begin
        Action := FActionList[I];
        if (Action <> Self) and (Action.FGroupIndex = FGroupIndex) then
          Action.Checked := False;
      end;
    Change;
  finally
    FChecking := False;
  end;
end;

procedure TContainedAction.SetEnabled(Value: Boolean);
var
  I: Integer;
begin
  if Value = FEnabled then
    Exit;
  if FActionList <> nil then
    case FActionList.State of
      asSuspended:
        begin
          // Taken without telling the links or calling Change.
          FEnabled := Value;
          Exit;
        end;
      asSuspendedEnabled:
        Value := True;
    end;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetEnabled(Value);
  FEnabled := Value;
  Change;
end;

procedure TContainedAction.SetGroupIndex(const Value: Integer);
var
  I: Integer;
  Uncheck: Boolean;
begin
  if Value = FGroupIndex then
    Exit;
  // A checked action moved into a group above 0 where another is checked is unchecked: its links told first.
  Uncheck := FChecked and (Value > 0) and GroupHasChecked(Value);
  if Uncheck then
    for I := 0 to ClientCount - 1 do
      if LinkAt(I) <> nil then
        LinkAt(I).SetChecked(False);
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetGroupIndex(Value);
  FGroupIndex := Value;
  if Uncheck then
    FChecked := False;
  Change;
end;

procedure TContainedAction.SetHelpContext(Value: THelpContext);
var
  I: Integer;
begin
  if Value = FHelpContext then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetHelpContext(Value);
  FHelpContext := Value;
  Change;
end;

procedure TContainedAction.SetHelpKeyword(const Value: string);
var
  I: Integer;
begin
  if Value = FHelpKeyword then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetHelpKeyword(Value);
  FHelpKeyword := Value;
  Change;
end;

procedure TContainedAction.SetHelpType(Value: THelpType);
var
  I: Integer;
begin
  if Value = FHelpType then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetHelpType(Value);
  FHelpType := Value;
  Change;
end;

procedure TContainedAction.SetHint(const Value: string);
var
  I: Integer;
begin
  if Value = FHint then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetHint(Value);
  FHint := Value;
  Change;
end;

procedure TContainedAction.SetVisible(Value: Boolean);
var
  I: Integer;
begin
  if Value = FVisible then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetVisible(Value);
  FVisible := Value;
  Change;
end;

procedure TContainedAction.SetShortCut(Value: System.Classes.TShortCut);
var
  I: Integer;
begin
  if Value = FShortCut then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetShortCut(Value);
  FShortCut := Value;
  Change;
end;

procedure TContainedAction.SetImageIndex(Value: System.UITypes.TImageIndex);
var
  I: Integer;
begin
  if Value = FImageIndex then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetImageIndex(Value);
  FImageIndex := Value;
  Change;
end;

procedure TContainedAction.SetStatusAction(const Value: TStatusAction);
var
  I: Integer;
begin
  if Value = FStatusAction then
    Exit;
  for I := 0 to ClientCount - 1 do
    if LinkAt(I) <> nil then
      LinkAt(I).SetStatusAction(Value);
  FStatusAction := Value;
  Change;
end;

procedure TContainedAction.SetActionList(AActionList: TContainedActionList);
begin
  if AActionList = FActionList then
    Exit;
  if FActionList <> nil then
    FActionList.RemoveAction(Self);
  if AActionList <> nil then
    AActionList.AddAction(Self);
end;

function TContainedAction.GetParentComponent: TComponent;
begin
  if FActionList <> nil then
    Result := FActionList
  else
    Result := inherited GetParentComponent;
end;

function TContainedAction.HasParent: Boolean;
begin
  if FActionList <> nil then
    Result := True
  else
    Result := inherited HasParent;
end;

procedure TContainedAction.SetParentComponent(AParent: TComponent);
begin
  // While it is loaded, ReadState gives it its list; nil and other components leave its list as it is.
  if not (csLoading in ComponentState) and (AParent is TContainedActionList) then
    ActionList := TContainedActionList(AParent);
end;

function TContainedAction.Suspended: Boolean;
begin
  Result := (FActionList <> nil) and (FActionList.State <> asNormal);
end;

function TContainedAction.DoHint(var HintStr: string): Boolean;
begin
  Result := True;
  if Assigned(FOnHint) then
    FOnHint(HintStr, Result);
end;

{ TContainedActionLink }

procedure TContainedActionLink.DefaultIsLinked(var Result: Boolean);
begin
  Result := Action is TContainedAction;
end;

function TContainedActionLink.IsCaptionLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsCheckedLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsEnabledLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsGroupIndexLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsHelpContextLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsHelpLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsHintLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsImageIndexLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsShortCutLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsVisibleLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

function TContainedActionLink.IsStatusActionLinked: Boolean;
begin
  Result := False;
  DefaultIsLinked(Result);
end;

procedure TContainedActionLink.SetAutoCheck(Value: Boolean);
begin
end;

procedure TContainedActionLink.SetCaption(const Value: string);
begin
end;

procedure TContainedActionLink.SetChecked(Value: Boolean);
begin
end;

procedure TContainedActionLink.SetEnabled(Value: Boolean);
begin
end;

procedure TContainedActionLink.SetGroupIndex(Value: Integer);
begin
end;

procedure TContainedActionLink.SetHelpContext(Value: THelpContext);
begin
end;

procedure TContainedActionLink.SetHelpKeyword(const Value: string);
begin
end;

procedure TContainedActionLink.SetHelpType(Value: THelpType);
begin
end;

procedure TContainedActionLink.SetHint(const Value: string);
begin
end;

procedure TContainedActionLink.SetImageIndex(Value: Integer);
begin
end;

procedure TContainedActionLink.SetShortCut(Value: System.Classes.TShortCut);
begin
end;

procedure TContainedActionLink.SetVisible(Value: Boolean);
begin
end;

procedure TContainedActionLink.SetStatusAction(const Value: TStatusAction);
begin
end;

{ TActionListEnumerator }

constructor TActionListEnumerator.Create(AActionList: TContainedActionList);
begin
  inherited Create;
  FIndex := -1;
  FActionList := AActionList;
end;

function TActionListEnumerator.GetCurrent: TContainedAction;
begin
  Result := FActionList[FIndex];
end;

function TActionListEnumerator.MoveNext: Boolean;
begin
  Result := FIndex < FActionList.ActionCount - 1;
  if Result then
    Inc(FIndex);
end;

{ TContainedActionList }

constructor TContainedActionList.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FActions := TList<TContainedAction>.Create;
end;

destructor TContainedActionList.Destroy;
begin
  // The list frees its actions, the last first, whoever owns them; each leaves the list as it goes.
  if FActions <> nil then
  begin
    while FActions.Count > 0 do
      FActions.Last.Free;
    FreeAndNil(FActions);
  end;
  inherited Destroy;
end;

function TContainedActionList.ActionsCreated: Boolean;
begin
  Result := FActions <> nil;
end;

procedure TContainedActionList.CheckActionsCreated;
begin
  if FActions = nil then
    FActions := TList<TContainedAction>.Create;
end;

function TContainedActionList.GetAction(Index: Integer): TContainedAction;
begin
  Result := FActions[Index];
end;

procedure TContainedActionList.SetAction(Index: Integer; Value: TContainedAction);
begin
  // The action at Index takes Value's properties; the list keeps its actions.
  FActions[Index].Assign(Value);
end;

function TContainedActionList.GetActionCount: Integer;
begin
  if FActions = nil then
    Result := 0
  else
    Result := FActions.Count;
end;

procedure TContainedActionList.AddAction(const Action: TContainedAction);
begin
  if Action = nil then
    Exit;
  CheckActionsCreated;
  if FActions.IndexOf(Action) < 0 then
    FActions.Add(Action);
  Action.FActionList := Self;
  Action.FreeNotification(Self);
end;

procedure TContainedActionList.RemoveAction(const Action: TContainedAction);
begin
  if (Action = nil) or (FActions = nil) then
    Exit;
  if FActions.Remove(Action) >= 0 then
  begin
    Action.FActionList := nil;
    Action.RemoveFreeNotification(Self);
  end;
end;

procedure TContainedActionList.Change;
var
  I: Integer;
begin
  if Assigned(FOnChange) then
    FOnChange(Self);
  for I := 0 to ActionCount - 1 do
    FActions[I].Change;
end;

procedure TContainedActionList.Notification(AComponent: TComponent; Operation: TOperation);
begin
  inherited Notification(AComponent, Operation);
  if (Operation = opRemove) and (AComponent is TContainedAction) then
    RemoveAction(TContainedAction(AComponent));
end;

procedure TContainedActionList.SetChildOrder(Component: TComponent; Order: Integer);
begin
  if (Component is TContainedAction) and (TContainedAction(Component).FActionList = Self) then
    TContainedAction(Component).Index := Order;
end;

procedure TContainedActionList.SetState(const Value: TActionListState);
var
  I: Integer;
  OldState: TActionListState;
  Action: TContainedAction;
begin
  if Value = FState then
    Exit;
  OldState := FState;
  FState := Value;
  case Value of
    asSuspendedEnabled:
      for I := 0 to ActionCount - 1 do
      begin
        Action := FActions[I];
        Action.SavedEnabledState := Action.Enabled;
        Action.Enabled := True;
      end;
    asNormal:
      // Each action given back its Enabled where the list was asSuspendedEnabled, then updated.
      for I := 0 to ActionCount - 1 do
      begin
        Action := FActions[I];
        if OldState = asSuspendedEnabled then
          Action.Enabled := Action.SavedEnabledState;
        Action.Update;
      end;
  end;
  if Assigned(FOnStateChange) then
    FOnStateChange(Self);
end;

function TContainedActionList.SameCategory(const Source, Dest: string; const IncludeSubCategory: Boolean): Boolean;
var
  Len: Integer;
begin
  // The same name but for its letters' case (AnsiSameText), or with IncludeSubCategory one of its subcategories (Source,
  // a point, more).
  Result := AnsiSameText(Source, Dest);
  if Result or not IncludeSubCategory or (Source = '') then
    Exit;
  Len := Length(Source);
  Result := (Length(Dest) > Len) and (Dest[Len + 1] = '.') and AnsiSameText(Source, Copy(Dest, 1, Len));
end;

function TContainedActionList.ExecuteAction(Action: TBasicAction): Boolean;
begin
  Result := False;
  if Assigned(FOnExecute) then
    FOnExecute(Action, Result);
end;

function TContainedActionList.UpdateAction(Action: TBasicAction): Boolean;
begin
  Result := False;
  if Assigned(FOnUpdate) then
    FOnUpdate(Action, Result);
end;

procedure TContainedActionList.GetChildren(Proc: TGetChildProc; Root: TComponent);
var
  I: Integer;
begin
  for I := 0 to ActionCount - 1 do
    if FActions[I].Owner = Root then
      Proc(FActions[I]);
end;

function TContainedActionList.GetEnumerator: TActionListEnumerator;
begin
  Result := TActionListEnumerator.Create(Self);
end;

function TContainedActionList.EnumByCategory(Proc: TEnumActionListEvent; const Category: string;
  const IncludeSubCategory: Boolean): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 0 to ActionCount - 1 do
    if SameCategory(Category, FActions[I].Category, IncludeSubCategory) then
    begin
      Proc(FActions[I], Result);
      if Result then
        Exit;
    end;
end;

function TContainedActionList.EnumByCategory(Proc: TEnumActionListRef; const Category: string;
  const IncludeSubCategory: Boolean): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 0 to ActionCount - 1 do
    if SameCategory(Category, FActions[I].Category, IncludeSubCategory) then
    begin
      Proc(FActions[I], Result);
      if Result then
        Exit;
    end;
end;

{ The registration of actions: the design time's procedures where it sets them. }

procedure RegisterActions(const CategoryName: string; const AClasses: array of TBasicActionClass;
  Resource: TComponentClass);
begin
  if not Assigned(RegisterActionsProc) then
    raise EActionError.Create(SInvalidActionRegistration);
  RegisterActionsProc(CategoryName, AClasses, Resource);
end;

procedure UnRegisterActions(const AClasses: array of TBasicActionClass);
begin
  if not Assigned(UnRegisterActionsProc) then
    raise EActionError.Create(SInvalidActionUnregistration);
  UnRegisterActionsProc(AClasses);
end;

procedure EnumRegisteredActions(Proc: TEnumActionProc; Info: TEnumActionProcInfo; FrameworkType: string);
begin
  if not Assigned(EnumRegisteredActionsProc) then
    raise EActionError.Create(SInvalidActionEnumeration);
  EnumRegisteredActionsProc(Proc, Info, FrameworkType);
end;

function CreateAction(AOwner: TComponent; ActionClass: TBasicActionClass; FrameworkType: string): TBasicAction;
begin
  if not Assigned(CreateActionProc) then
    raise EActionError.Create(SInvalidActionCreation);
  Result := CreateActionProc(AOwner, ActionClass, FrameworkType);
end;

{ The shortcuts registered: each once, never 0, at the index given or else at the end. }

var
  ShortCutList: TList<TShortCut>;

function RegisterShortCut(ShortCut: TShortCut; Index: Integer): Integer;
begin
  if ShortCutList = nil then
    ShortCutList := TList<TShortCut>.Create;
  if (ShortCut = 0) or (ShortCutList.IndexOf(ShortCut) >= 0) then
    Exit(-1);
  if (Index < 0) or (Index > ShortCutList.Count) then
    Index := ShortCutList.Count;
  ShortCutList.Insert(Index, ShortCut);
  Result := Index;
end;

function UnregisterShortCut(ShortCut: TShortCut): Boolean;
begin
  Result := (ShortCutList <> nil) and (ShortCutList.Remove(ShortCut) >= 0);
end;

function RegisteredShortCutCount: Integer;
begin
  if ShortCutList = nil then
    Result := 0
  else
    Result := ShortCutList.Count;
end;

function RegisteredShortCut(Index: Integer): TShortCut;
begin
  if (Index < 0) or (Index >= RegisteredShortCutCount) then
    raise ERangeError.CreateFmt(SListIndexError, [Index]);
  Result := ShortCutList[Index];
end;

initialization

finalization
  FreeAndNil(ShortCutList);

end.
